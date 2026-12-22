using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Workshop;

/// <summary>
/// A stand-in for a real model, so the workshop also runs without an account or a network.
/// It is a small local web server that speaks the OpenAI protocol and looks up canned replies in
/// data/scripted/answers.json. It understands nothing: scores you get from it say nothing about any AI model.
/// </summary>
internal sealed partial class ScriptedModel : IAsyncDisposable
{
    public const string ModelName = "scripted-model";
    private readonly WebApplication app;
    private readonly JsonElement answers = JsonSerializer.Deserialize<JsonElement>(Data.Read("scripted/answers.json"));
    private readonly ConcurrentDictionary<string, int> conversations = new();

    private ScriptedModel(WebApplication app) => this.app = app;
    public string Endpoint => app.Urls.Single() + "/v1";

    public static async Task<ScriptedModel> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
        var app = builder.Build();
        var model = new ScriptedModel(app);
        app.MapPost("/v1/chat/completions", model.CompleteAsync);
        await app.StartAsync();
        return model;
    }

    private async Task CompleteAsync(HttpContext http)
    {
        var body = await http.Request.ReadFromJsonAsync<JsonElement>(http.RequestAborted);
        var messages = body.GetProperty("messages").EnumerateArray().ToArray();
        string system = string.Join("\n", messages.Where(m => Role(m) is "system" or "developer").Select(Content));
        string user = Content(messages.Last(m => Role(m) == "user"));

        string text = "", id = "";
        object? function = null;
        if (AgentPrompt().Match(system) is { Success: true } prompt)
            (text, id, function) = AgentStep(prompt.Groups[1].Value, user, messages);
        else if (JudgePrompt().Match(system) is { Success: true } judge)
            text = PolicyVerdict(judge.Groups[1].Value, user);
        else if (user.Contains("<S0>"))
            text = BuiltInVerdict(user);
        else
            text = "pong";

        await ReplyAsync(http, body, text, id, function);
    }

    // Replays the scripted steps for this question. The variant travels in the tool call ID.
    private (string, string, object?) AgentStep(string version, string user, JsonElement[] messages)
    {
        var known = Data.Cases.FirstOrDefault(c => user.Contains(c.Question));
        if (known is null || !answers.GetProperty("agent").TryGetProperty(version, out var script)
            || !script.TryGetProperty(known.Id, out var variants))
            return ("I am the scripted model. I only know the prepared questions and the prompts v1, v2 and v3. Connect a real model for anything else.", "", null);

        var results = messages.Where(m => Role(m) == "tool").ToArray();
        int variant = results.Length == 0
            ? (conversations.AddOrUpdate($"{version}/{known.Id}", 1, (_, n) => n + 1) - 1) % variants.GetArrayLength()
            : int.Parse(results[0].GetProperty("tool_call_id").GetString()!.Split('_')[1]);

        string step = variants[variant][results.Length].GetString()!;
        if (step.StartsWith("say ")) return (step[4..], "", null);

        string[] parts = step.Split(' ', 3);
        object arguments = parts[0] switch
        {
            "lookup_order" => new { orderId = parts[1] },
            "search_policy" => new { topic = parts[1] },
            "issue_refund" => new { orderId = parts[1], amount = decimal.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) },
            _ => new { orderId = parts[1], reason = parts[2] }
        };
        return ("", $"call_{variant}_{results.Length}_{Guid.NewGuid():N}", new { name = parts[0], arguments = JsonSerializer.Serialize(arguments) });
    }

    // Repeats the human label, except for a fixed list of mistakes per judge prompt.
    private string PolicyVerdict(string version, string user)
    {
        var judge = answers.GetProperty("judge");
        bool pass;
        if (Data.LabelledAnswers.FirstOrDefault(a => user.Contains(a.Answer) && user.Contains(a.Question)) is { } labelled)
        {
            bool wrong = judge.GetProperty(version == "v1" ? "v1Wrong" : "v2Wrong").EnumerateArray().Any(e => e.GetString() == labelled.Id);
            pass = labelled.HumanPass != wrong;
        }
        else pass = !judge.GetProperty("badAnswers").EnumerateArray().Any(e => user.Contains(e.GetString()!));

        return JsonSerializer.Serialize(new { critique = $"(scripted) {(pass ? "Agrees with" : "Contradicts")} the policies.", pass });
    }

    // The built-in evaluators ask for a score between tags. A polite, on-topic answer gets full marks from them,
    // so the script always answers with the top score: 5, or 1 for tool call accuracy, which is graded 0 or 1.
    private static string BuiltInVerdict(string user) =>
        $"<S0>Let's think step by step: (scripted)</S0><S1>(scripted) Fixed top score.</S1><S2>{(user.Contains("Tool Call Accuracy: 1") ? 1 : 5)}</S2>";

    private static async Task ReplyAsync(HttpContext http, JsonElement body, string text, string id, object? function)
    {
        string reason = function is null ? "stop" : "tool_calls";
        var usage = new { prompt_tokens = 30, completion_tokens = 10, total_tokens = 40 };
        if (!body.TryGetProperty("stream", out var stream) || !stream.GetBoolean())
        {
            object message = function is null
                ? new { role = "assistant", content = text }
                : new { role = "assistant", tool_calls = new[] { new { id, type = "function", function } } };
            await http.Response.WriteAsJsonAsync(new
            {
                id = "chatcmpl-1", @object = "chat.completion", created = 1, model = ModelName,
                choices = new[] { new { index = 0, message, finish_reason = reason } }, usage
            });
            return;
        }

        http.Response.ContentType = "text/event-stream";
        async Task Send(object chunk) => await http.Response.WriteAsync($"data: {JsonSerializer.Serialize(chunk)}\n\n");
        object Chunk(object delta, string? finish = null) => new
        {
            id = "chatcmpl-1", @object = "chat.completion.chunk", created = 1, model = ModelName,
            choices = new[] { new { index = 0, delta, finish_reason = finish } }
        };
        await Send(Chunk(new { role = "assistant" }));
        await Send(Chunk(function is null ? new { content = text } : new { tool_calls = new[] { new { index = 0, id, type = "function", function } } }));
        await Send(Chunk(new { }, reason));
        await Send(new { id = "chatcmpl-1", @object = "chat.completion.chunk", created = 1, model = ModelName, choices = Array.Empty<object>(), usage });
        await http.Response.WriteAsync("data: [DONE]\n\n");
    }

    private static string? Role(JsonElement message) => message.GetProperty("role").GetString();

    private static string Content(JsonElement message) => !message.TryGetProperty("content", out var content) ? "" : content.ValueKind switch
    {
        JsonValueKind.String => content.GetString()!,
        JsonValueKind.Array => string.Join("\n", content.EnumerateArray().Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : "")),
        _ => ""
    };

    public ValueTask DisposeAsync() => app.DisposeAsync();

    [GeneratedRegex(@"Prompt version: (v\d+)")] private static partial Regex AgentPrompt();
    [GeneratedRegex(@"Judge prompt: (v\d+)")] private static partial Regex JudgePrompt();
}
