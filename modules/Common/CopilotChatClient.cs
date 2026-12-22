using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Copilot;
using Microsoft.Extensions.AI;
using PermissionDecision = Microsoft.Copilot.Rpc.PermissionDecision;

namespace Workshop;

/// <summary>
/// Adapts the Copilot SDK to <see cref="IChatClient"/>, the interface that every evaluator in
/// Microsoft.Extensions.AI.Evaluation expects. Each call gets a fresh session, so no test case
/// can see another one's conversation.
/// </summary>
/// <remarks>
/// The Copilot runtime runs the tool loop itself, so the returned <see cref="ChatResponse"/> already
/// holds the tool calls, their results and the final answer. The SDK has no temperature setting:
/// <see cref="ChatOptions.Temperature"/> is ignored.
/// </remarks>
public sealed class CopilotChatClient(CopilotClient client, ModelSettings settings, string? endpoint) : IChatClient
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(120);
    private readonly ChatClientMetadata metadata = new(settings.Provider, endpoint is null ? null : new Uri(endpoint), settings.Model);

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var all = messages.ToList();
        string system = string.Join("\n\n", all.Where(m => m.Role == ChatRole.System).Select(m => m.Text));
        var turns = all.Where(m => m.Role != ChatRole.System).ToList();
        if (turns is not [{ } user] || user.Role != ChatRole.User)
            throw new NotSupportedException("The workshop adapter supports one user message plus optional system messages.");

        var tools = options?.Tools?.OfType<AIFunction>().ToArray() ?? [];
        var produced = new List<ChatMessage>();
        var usage = new UsageDetails();
        string? failure = null;

        await using var session = await client.CreateSessionAsync(NewSession(system, tools), cancellationToken);
        using var subscription = session.On<SessionEvent>(e =>
        {
            lock (produced)
            {
                switch (e)
                {
                    case ToolExecutionStartEvent start:
                        produced.Add(new(ChatRole.Assistant,
                            [new FunctionCallContent(start.Data.ToolCallId, start.Data.ToolName, Arguments(start.Data.Arguments))]));
                        break;
                    case ToolExecutionCompleteEvent done:
                        produced.Add(new(ChatRole.Tool,
                            [new FunctionResultContent(done.Data.ToolCallId, done.Data.Result?.Content ?? done.Data.Error?.Message)]));
                        break;
                    case AssistantUsageEvent used:
                        usage.Add(new()
                        {
                            InputTokenCount = used.Data.InputTokens, OutputTokenCount = used.Data.OutputTokens,
                            TotalTokenCount = (used.Data.InputTokens ?? 0) + (used.Data.OutputTokens ?? 0)
                        });
                        break;
                    case ModelCallFailureEvent failed:
                        failure = $"HTTP {failed.Data.StatusCode}: {failed.Data.ErrorMessage}";
                        break;
                }
            }
        });

        var message = new MessageOptions { Prompt = user.Text };
        if (options?.ResponseFormat is ChatResponseFormatJson { Schema: { } schema })
            message.ResponseSchema = schema;

        AssistantMessageEvent? answer;
        try
        {
            answer = await session.SendAndWaitAsync(message, Timeout, cancellationToken);
        }
        catch (Exception ex) when (failure is not null && !cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException($"Model call to {settings.Label} failed. {failure}", ex);
        }

        // A missing answer is an infrastructure problem, not a bad answer. Never score it.
        if (string.IsNullOrWhiteSpace(answer?.Data.Content))
            throw new InvalidOperationException($"No answer from {settings.Label}. {failure}");

        lock (produced)
        {
            produced.Add(new(ChatRole.Assistant, answer.Data.Content.Trim()));
            return new ChatResponse([.. produced]) { ModelId = settings.Model, Usage = usage, FinishReason = ChatFinishReason.Stop };
        }
    }

    private CreateSessionOptions NewSession(string system, AIFunction[] tools)
    {
        var allowed = tools.Select(t => t.Name).ToHashSet();
        var session = new CreateSessionOptions
        {
            Model = settings.IsCopilot ? settings.Model : "selected",
            EnableConfigDiscovery = false,
            // Replace, not append: we evaluate our prompt, not the default coding-agent prompt.
            SystemMessage = new() { Mode = SystemMessageMode.Replace, Content = system.Length > 0 ? system : "Follow the user's instructions exactly." },
            Tools = new() { Definitions = [.. tools], AvailableTools = [.. allowed.Select(name => $"custom:{name}")] },
        };
        session.GitHub.TelemetryEnabled = false;
        session.State.EnableCrossSessionStore = false;
        session.Execution.MaxToolTurns = tools.Length > 0 ? 10u : 1u;

        // Only the shop's own tools may run. Shell, file and web access are always refused.
        session.Permissions.OnRequest = (request, _) => Task.FromResult(
            request is PermissionRequestCustomTool custom && allowed.Contains(custom.ToolName)
                ? PermissionDecision.ApproveOnce() : PermissionDecision.Reject());

        session.GitHub.Capi = new() { Enabled = settings.IsCopilot };
        if (!settings.IsCopilot)
        {
            session.GitHub.FetchManagedSettings = false;
            session.Inference.DefaultProvider = "workshop";
            session.Inference.Providers =
            [
                new NamedProviderConfig
                {
                    Name = "workshop", Type = settings.Provider == "anthropic" ? "anthropic" : "openai",
                    BaseUrl = endpoint!, ApiKey = settings.ApiKey, WireApi = settings.WireApi, AllowRequestRewrites = false
                }
            ];
            session.Inference.Models =
                [new ProviderModelConfig { Id = "selected", Provider = "workshop", ModelId = settings.Model, WireModel = settings.Model }];
        }
        return session;
    }

    private static Dictionary<string, object?>? Arguments(JsonElement? json) =>
        json is { ValueKind: JsonValueKind.Object } value
            ? value.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone()) : null;

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates()) yield return update;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is not null ? null
        : serviceType == typeof(ChatClientMetadata) ? metadata   // the response cache uses this as part of its key
        : serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { } // The shared CopilotClient belongs to Models.
}
