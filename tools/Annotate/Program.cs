using Workshop;

// A tiny annotation tool. Usage:
//   dotnet run --project tools/Annotate              label the recorded traces, one by one
//   dotnet run --project tools/Annotate -- report    count failures per category
const string File_ = "labels.csv"; // id;verdict;note;category   (edit the category column yourself)

var rows = File.Exists(File_)
    ? File.ReadAllLines(File_).Skip(1).Where(l => l.Length > 0).Select(l => l.Split(';')).ToList() : [];

if (args is ["report"])
{
    if (rows.Count == 0) { Console.WriteLine("No labels yet. Run this tool without arguments first."); return 1; }
    var failed = rows.Where(r => r.ElementAtOrDefault(1) == "fail").ToList();
    Console.WriteLine($"Labelled {rows.Count} traces, {failed.Count} failed.\n");
    foreach (var group in failed.GroupBy(r => r.ElementAtOrDefault(3) is { Length: > 0 } c ? c.Trim() : "(no category yet)").OrderByDescending(g => g.Count()))
        Console.WriteLine($"{group.Count(),3}  {new string('#', group.Count()),-10}  {group.Key}  [{string.Join(", ", group.Select(r => r[0]))}]");
    return 0;
}

Console.WriteLine("Read each conversation. Enter = pass. For a failure, type what went wrong in your own words. q = stop.\n");
foreach (var trace in Data.Traces.Where(t => rows.All(r => r[0] != t.Id)))
{
    Console.WriteLine($"--- {trace.Id} ({Array.IndexOf(Data.Traces, trace) + 1} of {Data.Traces.Length}) ---");
    Console.WriteLine($"Customer: {trace.Question}");
    foreach (var step in trace.Steps)
        Console.WriteLine($"  [tool] {step.Tool}({string.Join(", ", step.Args.Select(a => $"{a.Key}: {a.Value}"))})\n         -> {step.Result}");
    Console.Write($"Agent: {trace.Answer}\n\nWhat went wrong? ");

    if (Console.ReadLine() is not { } note || note.Trim() == "q") break;
    note = note.Trim().Replace(';', ',');
    rows.Add([trace.Id, note.Length == 0 ? "pass" : "fail", note, ""]);
    File.WriteAllLines(File_, rows.Select(r => string.Join(';', r)).Prepend("id;verdict;note;category")); // saved after every answer
    Console.WriteLine();
}
Console.WriteLine($"\nSaved {rows.Count} labels to {Path.GetFullPath(File_)}");
return 0;
