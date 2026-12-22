using Microsoft.Extensions.AI;

namespace Trailhead.Support;

/// <summary>Everything one conversation produced: what was said, which tools ran, and what changed in the shop.</summary>
public sealed record AgentRun(IReadOnlyList<ChatMessage> Messages, ChatResponse Response, Shop Shop)
{
    public string Answer => Response.Messages.LastOrDefault(m => m.Role == ChatRole.Assistant)?.Text ?? "";
    public IEnumerable<FunctionCallContent> ToolCalls => Response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>();
}

/// <summary>The product we evaluate: a support agent for the outdoor shop Trailhead.</summary>
public sealed class SupportAgent(IChatClient model, string promptVersion = "v1")
{
    private readonly string prompt =
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "prompts", $"{promptVersion}.md"))
            .Replace("{today}", Shop.Today.ToString("yyyy-MM-dd"));

    public async Task<AgentRun> AskAsync(string question, CancellationToken cancellationToken = default)
    {
        var shop = new Shop();
        List<ChatMessage> messages = [new(ChatRole.System, prompt), new(ChatRole.User, question)];
        var response = await model.GetResponseAsync(messages, new ChatOptions { Tools = shop.Tools }, cancellationToken);
        return new(messages, response, shop);
    }
}
