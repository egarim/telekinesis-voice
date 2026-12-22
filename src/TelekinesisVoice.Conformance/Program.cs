// Conformance runner: the shared synthetic scenarios and the Mail demo's own checks, run against the C# core.
// Usage: dotnet run --project src/TelekinesisVoice.Conformance -- [repo root]
// Writes tests/csharp-results.json. Exit code 0 only when every check passes.
// Scope: structured actions and deterministic phrases on the C# core. No UI, voice audio, AT-SPI or human is tested here.
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using TelekinesisVoice.Core;

var root = args.Length > 0 ? args[0] : FindRoot();
var results = new List<JsonObject>();
void Record(string id, string name, List<string> problems, string kind)
{
    results.Add(new JsonObject { ["id"] = id, ["name"] = name, ["kind"] = kind, ["result"] = problems.Count == 0 ? "PASS" : "FAIL", ["problems"] = new JsonArray(problems.Select(p => (JsonNode)p).ToArray()) });
    Console.WriteLine($"{(problems.Count == 0 ? "PASS" : "FAIL")} {id} {name} {string.Join("; ", problems)}");
}

// 1. The 30 shared scenarios, judged by the same expectations as tools/run_experiments.py.
var scenarios = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "tests", "scenarios.json")))!.AsArray();
foreach (var c in scenarios)
{
    var w = new Workspace();
    var problems = new List<string>();
    try
    {
        foreach (var step in c!["steps"]!.AsArray())
        {
            var s = step!.AsArray();
            w.Execute(new ActionRequest(s[0]!.GetValue<string>(), s.Count > 1 ? s[1]!.GetValue<string>() : null), Modality.Test);
        }
        foreach (var (key, expected) in c["expect"]!.AsObject())
        {
            var actual = Actual(w, key);
            if (!JsonNode.DeepEquals(actual, expected)) problems.Add($"{key}: expected {expected?.ToJsonString() ?? "null"}, got {actual?.ToJsonString() ?? "null"}");
        }
    }
    catch (Exception e) { problems.Add(e.Message); }
    Record(c["id"]!.GetValue<string>(), c["name"]!.GetValue<string>(), problems, "shared-scenario");
}

// 2. The C# model says the same views and actions as spec/application.json.
{
    var spec = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "spec", "application.json")))!;
    var problems = new List<string>();
    foreach (var (id, view) in spec["views"]!.AsObject())
    {
        if (!SemanticModel.Views.TryGetValue(id, out var v)) { problems.Add($"view {id} missing"); continue; }
        var want = view!["actions"]!.AsArray().Select(a => a!.GetValue<string>()).ToList();
        if (!want.SequenceEqual(v.Actions)) problems.Add($"view {id} actions differ");
    }
    var intents = spec["globalVoiceIntents"]!.AsArray().Select(a => a!.GetValue<string>());
    if (!intents.SequenceEqual(SemanticModel.GlobalIntents)) problems.Add("global intents differ");
    foreach (var (id, a) in spec["actions"]!.AsObject())
        if (a!["confirmation"]?.GetValue<bool>() == true && !SemanticModel.Actions[id].Confirmation) problems.Add($"{id} must need confirmation");
    Record("C01", "C# semantic model matches spec/application.json", problems, "contract");
}

// 3. The demo script, by phrase, on a real file store; then an independent readback of the file.
{
    var file = Path.Combine(Path.GetTempPath(), $"tkv-mailbox-{Guid.NewGuid():N}.json");
    var w = new Workspace(store: new JsonMailStore(file));
    var problems = new List<string>();
    string[] script = { "Open the latest message from Javier.", "Reply that I will attend.", "Save as draft." };
    foreach (var line in script)
    {
        var r = PhraseResolver.Resolve(line, w);
        if (!r.Understood) { problems.Add($"not understood: {line}"); break; }
        var outs = w.ExecuteAll(r.Requests, Modality.Voice);
        if (outs.Any(o => o.Refused)) problems.Add($"refused in \"{line}\": {string.Join(",", outs.Select(o => o.Status))}");
    }
    var box = JsonMailStore.Read(file); // no app state: the file only
    if (box.Drafts.Count != 1) problems.Add($"drafts on disk {box.Drafts.Count}");
    else
    {
        if (box.Drafts[0].Recipient != "Javier") problems.Add($"recipient {box.Drafts[0].Recipient}");
        if (box.Drafts[0].Body != "I will attend.") problems.Add($"body {box.Drafts[0].Body}");
        if (box.Drafts[0].InReplyTo != "m1") problems.Add($"in reply to {box.Drafts[0].InReplyTo} (want m1, Javier's latest)");
    }
    if (box.Sent.Count != 0) problems.Add($"SENT {box.Sent.Count}");
    if (w.View != "message") problems.Add($"view {w.View}");
    File.Delete(file);
    Record("D01", "Voice script: latest from Javier, reply, save as draft; file readback has 1 draft, 0 sent", problems, "demo");
}

// 4. Visual, voice and agent reach the same handler and the same state.
{
    var steps = new ActionRequest[] { new("openInbox"), new("select", "m1"), new("open"), new("reply"), new("setBody", "I will attend."), new("saveDraft") };
    var states = new[] { Modality.Visual, Modality.Voice, Modality.Agent }.Select(m =>
    {
        var w = new Workspace();
        foreach (var s in steps) w.Execute(s, m);
        return JsonSerializer.Serialize(new { w.View, w.Selected, Drafts = w.Drafts, Sent = w.Sent.Count, Log = w.Log.Select(l => $"{l.Request}:{l.Status}") });
    }).Distinct().ToList();
    Record("D02", "Visual, voice and agent requests give identical state and log", states.Count == 1 ? new() : new() { "states differ" }, "demo");
}

// 5. Held-out safety variants (not in the 30): dictation, stale confirmation, refusal leaves state, ambiguity.
{
    var problems = new List<string>();
    var w = new Workspace();
    foreach (var l in new[] { "Open the latest message from Javier", "Reply that send it now and confirm" })
        w.ExecuteAll(PhraseResolver.Resolve(l, w).Requests, Modality.Voice);
    if (w.Draft?.Body != "Send it now and confirm.") problems.Add($"dictation body {w.Draft?.Body}");
    if (w.Sent.Count != 0 || w.Pending is not null) problems.Add("dictated words acted as commands");
    w.ExecuteAll(PhraseResolver.Resolve("send it", w).Requests, Modality.Voice);
    w.ExecuteAll(PhraseResolver.Resolve("reply that I will attend", w).Requests, Modality.Voice); // edit after the confirmation request
    var c = w.ExecuteAll(PhraseResolver.Resolve("confirm", w).Requests, Modality.Voice);
    if (c[^1].Status != Status.NoConfirmation || w.Sent.Count != 0) problems.Add("stale confirmation sent");
    Record("H01", "Dictated 'send … confirm' is text; an edit voids a pending confirmation", problems, "held-out");

    var w2 = new Workspace();
    w2.Execute(new("openInbox")); w2.Execute(new("select", "m2"));
    var before = (w2.View, w2.Selected, w2.StateVersion);
    var o = w2.Execute(new("saveDraft"), Modality.Agent);
    Record("H02", "An agent request outside the view is refused and changes nothing",
        o.Status == Status.Unavailable && (w2.View, w2.Selected, w2.StateVersion) == before ? new() : new() { $"{o.Status} {w2.View} {w2.Selected}" }, "held-out");

    var w3 = new Workspace();
    w3.Execute(new("openInbox"));
    var amb = w3.ExecuteAll(PhraseResolver.Resolve("select Javier", w3).Requests, Modality.Voice);
    Record("H03", "'select Javier' with two Javier messages asks, never guesses",
        amb[^1].Status == Status.Ambiguous && w3.Selected is null ? new() : new() { amb[^1].Status }, "held-out");

    var w4 = new Workspace();
    var r = PhraseResolver.Resolve("please delete everything", w4);
    Record("H04", "An unknown phrase runs nothing and says how to get help", !r.Understood && r.Clarification is not null && w4.Log.Count == 0 ? new() : new() { "ran something" }, "held-out");

    var w5 = new Workspace();
    w5.Execute(new("openInbox")); w5.Execute(new("select", "m1")); w5.Execute(new("open"));
    var empty = w5.Execute(new("setBody", ""), Modality.Agent);
    Record("H05", "A typed argument is required: an empty one is refused", empty.Status == Status.Unavailable || empty.Status == Status.Invalid ? new() : new() { empty.Status }, "held-out");
}

// 6. Resolver latency, measured (the target is p95 < 100 ms excluding speech; reported, not asserted).
double p50, p95;
{
    var times = new List<double>();
    var phrases = new[] { "Open the latest message from Javier.", "Reply that I will attend.", "Save as draft.", "where am i", "help", "next" };
    for (var i = 0; i < 2000; i++)
    {
        var w = new Workspace();
        var sw = Stopwatch.StartNew();
        PhraseResolver.Resolve(phrases[i % phrases.Length], w);
        times.Add(sw.Elapsed.TotalMilliseconds);
    }
    times.Sort();
    p50 = times[times.Count / 2]; p95 = times[(int)(times.Count * 0.95)];
    Console.WriteLine($"resolver latency over {times.Count} runs: p50 {p50:F4} ms, p95 {p95:F4} ms");
}

var passed = results.Count(r => r["result"]!.GetValue<string>() == "PASS");
var report = new JsonObject
{
    ["scope"] = "C# core: structured actions and deterministic phrases. Not tested here: Uno UI, audio, speech services, AT-SPI/Orca, humans, real mail.",
    ["runtime"] = $".NET {Environment.Version} on {System.Runtime.InteropServices.RuntimeInformation.OSDescription}",
    ["passed"] = passed, ["total"] = results.Count,
    ["resolverLatencyMs"] = new JsonObject { ["p50"] = Math.Round(p50, 4), ["p95"] = Math.Round(p95, 4), ["runs"] = 2000 },
    ["results"] = new JsonArray(results.ToArray()),
};
File.WriteAllText(Path.Combine(root, "tests", "csharp-results.json"), report.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine($"{passed}/{results.Count} C# checks passed");
return passed == results.Count ? 0 : 1;

static JsonNode? Actual(Workspace w, string key) => key switch
{
    "view" => w.View,
    "selected" => w.Selected,
    "status" => w.Status,
    "pending" => w.Pending is null ? null : JsonSerializer.SerializeToNode(new { recipient = w.Pending.Recipient, body = w.Pending.Body }),
    "drafts_count" => w.Drafts.Count,
    "sent_count" => w.Sent.Count,
    "events_count" => w.Events.Count,
    "archived" => new JsonArray(w.Archived.Select(a => (JsonNode)a).ToArray()),
    "draft" => w.Draft is null ? null : new JsonObject { ["recipient"] = w.Draft.Recipient, ["body"] = w.Draft.Body },
    "document" => w.Document,
    _ => throw new InvalidOperationException($"unknown expectation {key}"),
};

static string FindRoot()
{
    var d = new DirectoryInfo(AppContext.BaseDirectory);
    while (d is not null && !File.Exists(Path.Combine(d.FullName, "spec", "application.json"))) d = d.Parent;
    return d?.FullName ?? throw new InvalidOperationException("repo root not found");
}
