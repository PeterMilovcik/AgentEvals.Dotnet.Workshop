using Microsoft.Extensions.AI;
using Trailhead.Support;
using Workshop;

Console.WriteLine("Module 00 - Preflight\n");
try
{
    if (args is ["models"])
    {
        Console.WriteLine($"Copilot models: {string.Join(", ", await Models.ListCopilotModelsAsync())}");
        return 0;
    }

    Console.WriteLine($"Agent model: {ModelSettings.ForAgent()}");
    Console.WriteLine($"Judge model: {ModelSettings.ForJudge()}\n");

    var judge = await Models.JudgeAsync();
    var ping = await judge.GetResponseAsync([new ChatMessage(ChatRole.User, "Reply with the single word: pong")]);
    Console.WriteLine($"[ok] The judge model answers: {ping.Text}");

    var run = await new SupportAgent(await Models.AgentAsync()).AskAsync("Where is my order T-1006?");
    Console.WriteLine($"[{(run.ToolCalls.Any() ? "ok" : "!!")}] The agent called: {string.Join(", ", run.ToolCalls.Select(c => c.Name)).DefaultIfEmpty("no tools")}");
    Console.WriteLine($"[ok] The agent answers: {run.Answer}\n");

    if (!run.ToolCalls.Any())
    {
        Console.WriteLine("This model did not call a tool. Pick a model with tool support, or run the preflight again.");
        return 1;
    }
    Console.WriteLine("You are ready for module 01.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"[failed] {ex.Message}\nSee docs/setup.md.");
    return 1;
}
finally { await Models.ShutdownAsync(); }

static class Extensions
{
    public static string DefaultIfEmpty(this string text, string fallback) => text.Length > 0 ? text : fallback;
}
