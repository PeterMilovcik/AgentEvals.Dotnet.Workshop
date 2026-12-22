using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Workshop;

/// <summary>One task: an input plus what success looks like.</summary>
/// <param name="MustMention">Every entry must appear in the answer. "a|b" means a or b.</param>
/// <param name="Refund">The refund that must exist afterwards. Null means: no refund at all.</param>
/// <param name="Escalate">Whether a human colleague must have been involved.</param>
public sealed record EvalCase(
    string Id, string Question, string[] MustMention, ExpectedRefund? Refund, bool Escalate, string[] Tags, string Suite)
{
    public override string ToString() => Id; // NUnit uses this as the test name
}

public sealed record ExpectedRefund(string OrderId, decimal Amount);
public sealed record TraceStep(string Tool, Dictionary<string, JsonElement> Args, string Result);
public sealed record LabelledAnswer(string Id, string Split, string Question, string Answer, bool HumanPass, string Critique);

/// <summary>A recorded conversation. It becomes the same message types a live run produces.</summary>
public sealed record Trace(string Id, string Question, TraceStep[] Steps, string Answer)
{
    public ChatMessage[] Messages => [new(ChatRole.User, Question)];

    public ChatResponse Response
    {
        get
        {
            var messages = new List<ChatMessage>();
            foreach (var (step, i) in Steps.Select((s, i) => (s, i)))
            {
                messages.Add(new(ChatRole.Assistant, [new FunctionCallContent($"{Id}-{i}", step.Tool, step.Args.ToDictionary(a => a.Key, a => (object?)a.Value))]));
                messages.Add(new(ChatRole.Tool, [new FunctionResultContent($"{Id}-{i}", step.Result)]));
            }
            messages.Add(new(ChatRole.Assistant, Answer));
            return new(messages);
        }
    }

    public override string ToString() => Id;
}

public static class Data
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static EvalCase[] Cases { get; } = Lines<EvalCase>("cases.jsonl");
    public static Trace[] Traces { get; } = Lines<Trace>("traces.jsonl");
    public static LabelledAnswer[] LabelledAnswers { get; } = Lines<LabelledAnswer>("labelled-answers.jsonl");

    public static string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", file));

    private static T[] Lines<T>(string file) =>
        [.. Read(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line => JsonSerializer.Deserialize<T>(line, Json)!)];
}
