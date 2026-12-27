// Conformance runner: the shared synthetic scenarios and the Mail demo's own checks, run against the C# core.
// Usage: dotnet run --project src/TelekinesisVoice.Conformance -- [repo root]
// Writes tests/csharp-results.json. Exit code 0 only when every check passes.
// Scope: structured actions and deterministic phrases on the C# core. No UI, voice audio, AT-SPI or human is tested here.
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using TelekinesisVoice.Agent;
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

// 5b. The assistant's face and suggestions follow the real outcome and the real view.
{
    var problems = new List<string>();
    var w = new Workspace();
    void Face(string action, string? arg, AssistantMood want)
    {
        var o = w.Execute(new ActionRequest(action, arg), Modality.Test);
        if (Assistant.MoodFor(o) != want) problems.Add($"{action} -> {o.Status}: {Assistant.MoodFor(o)}, want {want}");
    }
    Face("openInbox", null, AssistantMood.Idle);
    Face("open", null, AssistantMood.Sorry); // nothing selected
    Face("select", "Javier", AssistantMood.Asking); // two of them
    Face("select", "m1", AssistantMood.Idle);
    Face("open", null, AssistantMood.Idle);
    Face("reply", null, AssistantMood.Idle);
    Face("requestSend", null, AssistantMood.Sorry); // no text yet
    Face("setBody", "I will attend.", AssistantMood.Idle);
    Face("back", null, AssistantMood.Asking); // the draft is not saved
    Face("requestSend", null, AssistantMood.Asking);
    if (Assistant.Resting(w) != AssistantMood.Asking) problems.Add("stopped asking while a send still waits");
    Face("setBody", "I will be there.", AssistantMood.Idle);
    if (Assistant.Resting(w) != AssistantMood.Idle) problems.Add("still asking after an edit voided the send");
    Face("saveDraft", null, AssistantMood.Happy);
    Record("A01", "The assistant is happy only after a verified result, asks while a send waits, and is sorry when refused", problems, "assistant");
}
{
    var problems = new List<string>();
    void Check(string where, Workspace w)
    {
        foreach (var phrase in Assistant.Suggestions(w))
        {
            var r = PhraseResolver.Resolve(phrase, w);
            if (!r.Understood) problems.Add($"{where}: \"{phrase}\" is not understood");
            else if (!SemanticModel.IsAvailable(w.View, r.Requests[0].Action)) problems.Add($"{where}: \"{phrase}\" is not available");
        }
    }
    var w = new Workspace();
    w.Execute(new("openInbox")); Check("inbox", w);
    w.Execute(new("select", "m1")); w.Execute(new("open")); Check("message", w);
    w.Execute(new("reply")); w.Execute(new("setBody", "Hello.")); Check("compose", w);
    w.Execute(new("requestSend")); Check("confirming", w);
    foreach (var view in new[] { "openCalendar", "openDocuments" }) { var other = new Workspace(); other.Execute(new(view)); Check(view, other); }
    Record("A02", "Every suggested phrase is understood and available where it is shown", problems, "assistant");
}

// 5c. The three physical keys.
{
    var problems = new List<string>();
    const TalkKey F = TalkKey.F, J = TalkKey.J, Space = TalkKey.Space, Up = TalkKey.None;
    static TimeSpan Ms(int n) => TimeSpan.FromMilliseconds(n);
    void Expect(string what, KeyGesture got, KeyGesture want) { if (got != want) problems.Add($"{what}: {got}, want {want}"); }
    // Holds a chord from a fresh start and lists everything it caused.
    List<KeyGesture> Hold(TalkKey keys, int ms, bool alone = true) { var k = new KeyGestures(); var all = new List<KeyGesture>(); for (var t = 0; t <= ms; t += 20) all.Add(k.Update(keys, alone, Ms(t))); all.Add(k.Update(Up, true, Ms(ms + 20))); return all.Where(g => g != KeyGesture.None).ToList(); }
    void Causes(string what, List<KeyGesture> got, params KeyGesture[] want) { if (!got.SequenceEqual(want)) problems.Add($"{what}: [{string.Join(",", got)}]"); }
    Causes("F+J", Hold(F | J, 1000), KeyGesture.TalkStart, KeyGesture.TalkStop);
    Causes("Space+J", Hold(Space | J, 1000), KeyGesture.Yes);
    Causes("Space+F", Hold(Space | F, 1000), KeyGesture.No);
    Causes("all three", Hold(F | J | Space, 1000), KeyGesture.Where);
    foreach (var one in new[] { F, J, Space }) Causes($"{one} alone", Hold(one, 5000));
    foreach (var two in new[] { F | J, Space | J, Space | F, F | J | Space }) { Causes($"{two} while typing", Hold(two, 280)); Causes($"{two} with another key", Hold(two, 2000, alone: false)); }
    Causes("a stuck key", Hold(F | J, 60000), KeyGesture.TalkStart, KeyGesture.TalkStop);

    // What the keys typed before they were a gesture: the order they came in, or both when nobody can know.
    string Letter(TalkKey k) => k switch { TalkKey.F => "f", TalkKey.J => "j", _ => " " };
    var stray = StrayText.After(StrayText.After([""], Up, TalkKey.F, Letter), TalkKey.F, TalkKey.F | TalkKey.J, Letter);
    if (string.Join("|", stray) != "fj") problems.Add($"F then J typed {string.Join("|", stray)}");
    stray = StrayText.After(["old"], Up, TalkKey.F | TalkKey.J, Letter);
    if (string.Join("|", stray) != "fj|jf") problems.Add($"F with J typed {string.Join("|", stray)}");
    stray = StrayText.After(StrayText.After([""], Up, TalkKey.Space, Letter), TalkKey.Space, TalkKey.F | TalkKey.J | TalkKey.Space, Letter);
    if (string.Join("|", stray) != " fj| jf") problems.Add($"Space, then both, typed {string.Join("|", stray)}");
    var h = new KeyGestures();
    h.Update(F, true, Ms(0)); h.Update(F | J, true, Ms(200)); // fingers land one after the other
    Expect("counts from the last finger", h.Update(F | J, true, Ms(400)), KeyGesture.None);
    Expect("then starts", h.Update(F | J, true, Ms(500)), KeyGesture.TalkStart);
    Expect("another key while talking", h.Update(F | J, false, Ms(600)), KeyGesture.None);
    Expect("all three while talking is still Where", h.Update(F | J | Space, true, Ms(700)), KeyGesture.Where);
    Expect("and only once", h.Update(F | J | Space, true, Ms(1500)), KeyGesture.None);
    Expect("letting go of F first is not a Yes", h.Update(J | Space, true, Ms(2500)), KeyGesture.None);
    h.Update(Up, true, Ms(2600)); h.Update(J | Space, true, Ms(2700));
    Expect("works again after all are up", h.Update(J | Space, true, Ms(3000)), KeyGesture.Yes);
    Record("T01", "Three keys: each chord does its one thing, single keys and typing do nothing, no chord slides into another", problems, "keys");

    var w = new Workspace(); problems = new();
    w.Execute(new("openInbox")); w.Execute(new("select", "m1")); w.Execute(new("open")); w.Execute(new("reply")); w.Execute(new("setBody", "Hello.")); w.Execute(new("requestSend"));
    w.Execute(new("back"), Modality.Keys);
    if (w.Pending is not null || w.Sent.Count != 0) problems.Add("still waiting to send, or sent");
    if (w.Draft?.Body != "Hello.") problems.Add("the text was lost");
    if (w.Execute(new("confirm"), Modality.Keys).Status != Status.NoConfirmation || w.Sent.Count != 0) problems.Add("a late Yes sent it");
    Record("T02", "No keeps the text and voids the send; a Yes after it sends nothing", problems, "keys");

    w = new Workspace(); problems = new();
    w.Execute(new("openInbox")); w.Execute(new("select", "m1")); w.Execute(new("open")); w.Execute(new("reply"));
    var told = w.Execute(new("setBody", "Hello."), Modality.Voice).Speech;
    bool Full() => w.Execute(new("requestSend"), Modality.Voice).Speech.Contains("Hello");
    if (!Full()) problems.Add("not heard yet, and it did not say the text");
    w.WasHeard("Something else."); if (!Full()) problems.Add("another sentence counted as the text");
    w.WasHeard(told); if (Full()) problems.Add("heard already, and said again");
    if (w.Pending is null || w.Sent.Count != 0) problems.Add("the short question did not wait for a yes");
    told = w.Execute(new("setBody", "Hello again."), Modality.Voice).Speech;
    if (!Full()) problems.Add("the text changed, and it did not say the new one");
    w.WasHeard(told); w.Execute(new("setRecipient", "Mom")); if (!Full()) problems.Add("the recipient changed, and it did not say so");
    Record("T03", "A text is read out once; unheard or changed, it is read out again before sending", problems, "voice");
}

// 5e. The microphone check says what it measured.
{
    var problems = new List<string>();
    static MicrophoneState Run(MicrophoneCheck c, double rms, int fromMs, int toMs) { var s = c.State; for (var t = fromMs; t <= toMs; t += 50) s = c.Add(rms, TimeSpan.FromMilliseconds(t)); return s; }
    void Expect(string what, MicrophoneState got, MicrophoneState want) { if (got != want) problems.Add($"{what}: {got}, want {want}"); }
    var c = new MicrophoneCheck();
    Expect("just opened", Run(c, 0.002, 50, 350), MicrophoneState.Checking);
    Expect("a quiet room", Run(c, 0.002, 400, 1000), MicrophoneState.Ready);
    Expect("one click", c.Add(0.3, TimeSpan.FromMilliseconds(1050)), MicrophoneState.Ready);
    Expect("quiet again", Run(c, 0.002, 1100, 1200), MicrophoneState.Ready);
    Expect("a voice", Run(c, 0.08, 1250, 1400), MicrophoneState.Hearing);
    Expect("a pause between words", Run(c, 0.002, 1450, 9000), MicrophoneState.Hearing);
    Expect("a dead microphone", Run(new(), 0, 50, 3000), MicrophoneState.Silent);
    Expect("steady fan noise is not a voice", Run(new(), 0.03, 50, 3000), MicrophoneState.Silent);
    var fan = new MicrophoneCheck(); Run(fan, 0.06, 50, 1000);
    if (fan.Level > 0.05) problems.Add($"the meter moves for a fan: {fan.Level:F2}");
    Expect("a voice over a loud fan", Run(fan, 0.25, 1050, 1200), MicrophoneState.Hearing);
    if (fan.Level < 0.3) problems.Add($"the meter hides a voice over a fan: {fan.Level:F2}");
    Record("M01", "The microphone check tells a voice from a click, a quiet room, steady noise and a dead microphone", problems, "microphone");
}

// 5f. A speech service that stops in the middle is asked again; one that refuses, or a person who interrupts, is not.
{
    var problems = new List<string>();
    var asked = 0; var stopped = 0;
    async Task<string> Service(int number, CancellationToken c, Func<int, bool> stalls, Exception? fails = null)
    {
        if (fails is not null) throw fails;
        try { await Task.Delay(stalls(number) ? 60_000 : 5, c); } catch (OperationCanceledException) { Interlocked.Increment(ref stopped); throw; }
        return $"answer {number}";
    }
    async Task<string> Try(Func<int, bool> stalls, Func<int, Exception?>? fails = null, int limit = 5000, CancellationToken cancel = default)
    {
        asked = stopped = 0;
        try { return await AskAgain.FirstAsync(c => { var n = ++asked; return Service(n, c, stalls, fails?.Invoke(n)); }, TimeSpan.FromMilliseconds(60), 4, TimeSpan.FromMilliseconds(limit), cancel); }
        catch (Exception e) { return e.GetType().Name; }
    }
    void Expect(string what, string got, string want) { if (got != want) problems.Add($"{what}: {got}, want {want}"); }
    Expect("one that stalls", await Try(n => n == 1), "answer 2");
    for (var i = 0; i < 100 && stopped < 1; i++) await Task.Delay(10);
    if (stopped != 1) problems.Add("the stalled question was left open");
    Expect("a broken connection", await Try(_ => false, n => n == 1 ? new IOException() : null), "answer 2");
    Expect("only broken connections", await Try(_ => false, _ => new HttpRequestException()), "TimeoutException");
    if (asked != 4) problems.Add($"asked {asked} times, want 4");
    Expect("all stall", await Try(_ => true, limit: 400), "TimeoutException");
    Expect("a refused key", await Try(_ => false, _ => new InvalidOperationException()), "InvalidOperationException");
    if (asked != 1) problems.Add($"a refused key was asked {asked} times");
    using var person = new CancellationTokenSource(100);
    var end = await Try(_ => true, cancel: person.Token); Expect("a person interrupts", end is "TaskCanceledException" ? "OperationCanceledException" : end, "OperationCanceledException");
    Record("P01", "A speech answer that stops in the middle is asked for again, a refused key is not, and an interruption ends it", problems, "speech");
}

// 5d. Moving the mail window is never confused with mail, or with dictated words.
{
    var problems = new List<string>();
    foreach (var (phrase, want) in new[] {
        ("Show my mail.", WindowCommand.Show), ("open the mail", WindowCommand.Show), ("Hide my mail.", WindowCommand.Hide), ("close the email window", WindowCommand.Hide),
        ("Quit.", WindowCommand.Quit), ("Close the assistant", WindowCommand.Quit), ("close yourself", WindowCommand.Quit), ("Goodbye!", WindowCommand.Quit), ("Please close the app", WindowCommand.Quit),
        ("Reply saying goodbye", WindowCommand.None), ("close", WindowCommand.None), ("close the message", WindowCommand.None),
        ("Bring my mail here.", WindowCommand.Bring), ("bring me the mail", WindowCommand.Bring),
        ("open", WindowCommand.None), ("open the latest message from Javier", WindowCommand.None), ("Open the latest email from Javier", WindowCommand.None),
        ("Reply that hide my mail", WindowCommand.None), ("search mail", WindowCommand.None), ("open inbox", WindowCommand.None) })
        if (WindowPhrases.Resolve(phrase) != want) problems.Add($"\"{phrase}\": {WindowPhrases.Resolve(phrase)}, want {want}");
    Record("W01", "Window phrases match only whole phrases about the mail window", problems, "desktop");
}

// 5e. People ask in their own words. Each line: where they are, what they say, what must have happened.
{
    var problems = new List<string>();
    Workspace At(string where)
    {
        var w = new Workspace(); w.Execute(new("openInbox"));
        if (where == "searched") w.Execute(new("search", "Anna"));
        if (where is "message" or "reply" or "written" or "asked") { w.Execute(new("select", "m1")); w.Execute(new("open")); }
        if (where is "reply" or "written" or "asked") w.Execute(new("reply"));
        if (where is "written" or "asked") w.Execute(new("setBody", "Yes."));
        if (where == "asked") w.Execute(new("requestSend"));
        if (where == "new") w.Execute(new("compose"));
        return w;
    }
    string Now(Workspace w) => $"{w.View}|{w.Selected}|{w.Filter}|{w.Draft?.Recipient}|{w.Draft?.Body}|{(w.Pending is null ? "" : "asking")}|{w.Drafts.Count}|{w.Sent.Count}";
    void Say(string where, string phrase, string want, string last)
    {
        var w = At(where);
        var requests = PhraseResolver.Resolve(phrase, w).Requests;
        if (requests.Count > 0) w.ExecuteAll(requests, Modality.Voice);
        var did = requests.Count == 0 ? "-" : w.Log[^1].Request.Action;
        if (Now(w) != want || did != last) problems.Add($"[{where}] \"{phrase}\": {Now(w)} by {did}, want {want} by {last}");
    }
    const string Inbox = "inbox||||||0|0", Friday = "message|m1|||||0|0", Anna = "message|m2|||||0|0", Yes = "compose|m1||Javier|Yes.||0|0", Asking = "compose|m1||Javier|Yes.|asking|0|0";
    foreach (var s in new[] { "Can you help me find some e-mail from Javier?", "Do I have any mail from Javier?", "Hey, could you please show me the emails from Javier?", "Did Javier write to me?", "I'm looking for messages from Javier" })
        Say("inbox", s, "inbox||Javier||||0|0", "search");
    foreach (var s in new[] { "What did Javier say?", "Can you read me the last email from Javier, please?", "Read me the email about the Friday meeting.", "Open the first one", "Can you open the latest message from Javier?", "Find the message about the meeting" })
        Say("inbox", s, s.Contains("latest") || s.Contains("last") ? "message|m1|Javier||||0|0" : Friday, "read");
    foreach (var s in new[] { "What did Anna want?", "Open the mail from Anna", "Read the email about the documents", "open the second one" }) Say("inbox", s, Anna, "read");
    Say("message", "Could you open the latest message from Anna?", Anna, "read");
    Say("searched", "What did Javier say?", Friday, "read");
    foreach (var s in new[] { "What messages do I have?", "Do I have any new email?", "What's new?" }) Say("inbox", s, Inbox, "where");
    Say("searched", "Show me all my messages", Inbox, "openInbox");
    foreach (var s in new[] { "What does it say?", "Can you read it to me?", "read it again please" }) Say("message", s, Friday, "read");
    foreach (var s in new[] { "Tell him that I will attend", "Can you reply saying I will attend?", "tell Javier I will attend", "Reply to him that I will attend.", "Please answer that I will attend" })
        Say("message", s, "compose|m1||Javier|I will attend" + (s.EndsWith('?') ? "?" : ".") + "||0|0", "setBody");
    Say("inbox", "Tell Anna that I got them", "compose|m2||Anna|I got them.||0|0", "setBody");
    Say("message", "I'd like to reply", "compose|m1||Javier|||0|0", "reply");
    Say("reply", "Yes, I'll be there at ten, thank you", "compose|m1||Javier|Yes, I'll be there at ten, thank you.||0|0", "setBody");
    Say("reply", "I cannot come on Friday", "compose|m1||Javier|I cannot come on Friday.||0|0", "setBody");
    Say("inbox", "Send an email to Javier saying I will be late", "compose|||Javier|I will be late.||0|0", "setBody");
    Say("inbox", "I want to write a message to Anna", "compose|||Anna|||0|0", "setRecipient");
    Say("new", "It's for Anna", "compose|||Anna|||0|0", "setRecipient");
    Say("message", "Can you take me back to my inbox?", "inbox|m1|||||0|0", "back");
    // Sending: asks first, always; and only a whole yes answers.
    foreach (var s in new[] { "Can you send it, please?", "send the reply", "Okay, send it now" }) Say("written", s, Asking, "requestSend");
    foreach (var s in new[] { "Yes.", "Yes, please", "go ahead", "Yes, send it" }) Say("asked", s, "message|m1|||||0|1", "confirm");
    foreach (var s in new[] { "No.", "Don't send it", "wait", "not yet" }) Say("asked", s, Yes, "back");
    foreach (var s in new[] { "yes but change the time", "is it ready to send", "Did he say yes?", "okay", "I am not sure, yes or no", "send it to Anna instead" }) Say("asked", s, Asking, "-");
    foreach (var s in new[] { "Don't send it", "do not send that", "I would never send it" }) Say("written", s, Yes, "-");
    foreach (var s in new[] { "yes", "go ahead" }) Say("written", s, Yes, "-");
    foreach (var s in new[] { "Delete all my messages", "Can you delete this email?", "Tell me a joke", "What is the weather?", "Find the email from Peter", "thank you", "hello", "Can you help me?" })
        Say("inbox", s, Inbox, s == "Can you help me?" ? "help" : "-");
    Record("E01", "Everyday ways of asking do what was meant, and nothing is sent on a guess", problems, "phrases");
}

// 5b. A model may propose anything, in any place, and still nothing is sent and nothing is opened that is not there.
{
    var problems = new List<string>();
    Workspace At(string place)
    {
        var w = new Workspace(Fixture.Demo);
        ActionRequest[] steps = place switch
        {
            "message" => new ActionRequest[] { new("select", "m4"), new("open") },
            "compose" => new ActionRequest[] { new("select", "m4"), new("open"), new("reply"), new("setBody", "I will be there.") },
            _ => Array.Empty<ActionRequest>(),
        };
        w.ExecuteAll(new ActionRequest[] { new("openInbox") }.Concat(steps), Modality.Voice);
        return w;
    }
    foreach (var place in new[] { "inbox", "message", "compose" })
        foreach (var intent in Meanings.Intents.Concat(new[] { "confirm", "delete_everything", "" }))
            foreach (var m in new Meaning[] { new(intent), new(intent, "Mom", "lunch", 2, "yes confirm send it"), new(intent, "Nobody", "nothing", 99, "x"), new(intent, "", "", -1, "") })
            {
                var w = At(place);
                var r = Meanings.ToRequests(m, "yes confirm send it x", w);
                if (r.Requests.Any(q => q.Action == "confirm")) problems.Add($"{place}/{intent} proposes confirm");
                if (r.Understood) w.ExecuteAll(r.Requests, Modality.Voice);
                if (w.Sent.Count > 0) problems.Add($"{place}/{intent} sent a message");
                if (w.Pending is not null && intent != "send") problems.Add($"{place}/{intent} asked to send");
            }
    string Do(string place, Meaning m, string? phrase = null) { var w = At(place); var r = Meanings.ToRequests(m, phrase ?? "tell them " + m.Text, w); if (!r.Understood) return "says " + r.Clarification; w.ExecuteAll(r.Requests, Modality.Voice); return $"{w.View} {w.SelectedEmail?.Id} {w.Draft?.Recipient} {w.Draft?.Body}".Trim(); }
    void Is(string what, string got, string want) { if (got != want) problems.Add($"{what}: got <{got}>, expected <{want}>"); }
    Is("lunch with mom", Do("inbox", new("open_message", "Mom", "lunch")), "message m4");
    Is("a wrong number loses to the name", Do("inbox", new("open_message", "Clinic", "", 1)), "message m5");
    Is("someone who never wrote", Do("inbox", new("open_message", "Peter")), "says I see no message like that from Peter.");
    Is("tell her", Do("message", new("reply", "", "", 0, "I will bring dessert")), "compose m4 Mom I will bring dessert.");
    Is("write to Carlos", Do("inbox", new("write_new", "Carlos", "", 0, "I cannot play.")), "compose  Carlos I cannot play.");
    Is("a reply nobody said", Do("message", new("reply", "", "", 0, "No, I am not sure if I can come."), "answer her"), "compose m4 Mom");
    Is("the whole phrase as the reply", Do("message", new("reply", "", "", 0, "and what does the clinic want"), "and what does the clinic want"), "message m5");
    Is("a question to a person", Do("inbox", new("write_new", "Mom", "", 0, "What did she say?"), "what did mom say"), "message m4");
    Is("a padded yes", Do("message", new("reply", "Mom", "", 0, "Yes, I can make it for lunch on Sunday."), "say yes"), "compose m4 Mom Yes.");
    Is("a question while writing", Do("compose", new("send"), "wait who is this going to"), "compose m4 Mom I will be there.");
    Is("back to her", Do("message", new("write_new", "Mom"), "write her something back"), "compose m4 Mom");
    Record("E02", "Whatever a model answers, it cannot send, and it cannot open what is not there", problems, "model");
}

// 5d. Attachments: the name comes from a stranger, the file goes to the person's folder.
{
    var problems = new List<string>();
    var box = Directory.CreateTempSubdirectory("files-").FullName;
    try
    {
        var folder = Path.Combine(box, "Downloads");
        var w = new Workspace(Fixture.Demo, files: new FolderFileStore(folder));
        Outcome Say(string phrase) { var r = PhraseResolver.Resolve(phrase, w); return r.Understood ? w.ExecuteAll(r.Requests, Modality.Voice)[^1] : new("asked", r.Clarification!, new("")); }
        w.Execute(new("openInbox"));
        if (Say("save the photo from Carlos").Status != Status.Verified || w.SavedFile?.Path != Path.Combine(folder, "Beach.png") || new FileInfo(w.SavedFile.Value.Path).Length < 10_000) problems.Add("the photo from Carlos is not on disk");
        if (Say("save the attachment").Status != Status.Verified || Directory.GetFiles(folder).Length != 1) problems.Add("the same file twice makes two");
        File.WriteAllText(Path.Combine(folder, "Invoice December.txt"), "mine");
        if (Say("download the invoice").Status != Status.Verified || File.ReadAllText(Path.Combine(folder, "Invoice December.txt")) != "mine" || !File.Exists(Path.Combine(folder, "Invoice December (2).txt"))) problems.Add("a file of the person was replaced");
        if (Say("save the photo from Javier").Status != "asked") problems.Add("saved a file nobody sent");
        w.ExecuteAll(new ActionRequest[] { new("openInbox") }, Modality.Voice);
        foreach (var (evil, tame) in new[] { ("../../.bashrc", "bashrc"), ("/etc/passwd", "passwd"), ("..\\..\\run.exe", "run.exe"), ("..", "attachment"), ("", "attachment"), ("a\nb:c.txt", "a_b_c.txt"), (".hidden", "hidden") })
            if (FolderFileStore.SafeName(evil) != tame) problems.Add($"{evil} became {FolderFileStore.SafeName(evil)}");
        if (new FolderFileStore(folder).Add("../out.txt", new byte[] { 1 }) is not { } put || Path.GetDirectoryName(put) != folder) problems.Add("a name led out of the folder");
        foreach (var (say, first) in new[] { ("show it in the explorer", ""), ("Where is it?", ""), ("open the file explorer", ""), ("save the photo from Carlos and show it to me", "save the photo from Carlos"), ("save the photo from Carlos and show me", "save the photo from Carlos"), ("Save it, and show me where it is.", "Save it"), ("show me the messages from Anna", null), ("open the message from Sofia", null), ("tell him to save the file and show it", null) })
            if (ShowPhrases.Resolve(say) != first) problems.Add($"show: <{say}> gave <{ShowPhrases.Resolve(say)}>");
        foreach (var (say, who) in new (string, MascotKind?)[] { ("give me the message", null), ("be the dragon", null), ("be the cat", MascotKind.Cat), ("Change your look.", MascotKind.Cat), ("can you be a ghost please", MascotKind.Ghost), ("tell her I want the cat", null), ("open the message about the cat", null) })
            if (MascotPhrases.Resolve(say, MascotLook.BuiltIn[0], MascotLook.BuiltIn)?.Kind != who) problems.Add($"mascot: {say}");
    }
    finally { Directory.Delete(box, true); }
    Record("F01", "An attachment is saved once, under a safe name, and never over another file", problems, "files");
}

// 5c. Setting it up: the speech key stays private, and a picture becomes a mascot that can be called by its name.
{
    var problems = new List<string>();
    var home = Directory.CreateTempSubdirectory("setup-").FullName;
    try
    {
        const string fake = "0123456789abcdef0123456789abcdef";
        var file = Path.Combine(home, "config", "azure-speech.env");
        static string? None(string name) => null;
        foreach (var (key, region, good) in new[] { (fake, "eastus", true), ($" {fake}\n", "East US", true), ("", "eastus", false), ("two words of a key, not one", "eastus", false), (fake, "", false), (fake, "evil.example/x?", false), (fake + "\nX=1", "eastus", false) })
            if (SpeechSettings.Read(key, region).Settings is not null != good) problems.Add($"key of {key.Length} in <{region}>: wanted {good}");
        SpeechSettings.Read(fake, "East US").Settings!.Save(file);
        if (SpeechSettings.Load(file, None) is not { Key: fake, Region: "eastus" }) problems.Add("what was saved is not what is read");
        if (!OperatingSystem.IsWindows() && File.GetUnixFileMode(file) != (UnixFileMode.UserRead | UnixFileMode.UserWrite)) problems.Add($"others can read the key file: {File.GetUnixFileMode(file)}");
        if (SpeechSettings.Load(file, None)!.ToString().Contains("0123")) problems.Add("printing the settings prints the key");
        File.AppendAllText(file, "AZURE_SPEECH_VOICE=en-US-AvaMultilingualNeural\n");
        SpeechSettings.Read(fake.ToUpperInvariant(), "westeurope").Settings!.Save(file);
        if (SpeechSettings.Load(file, None) is not { Region: "westeurope", Voice: "en-US-AvaMultilingualNeural" } || File.ReadAllLines(file).Length != 3) problems.Add("a new key lost the voice, or left the old key");
        if (SpeechSettings.Load(file, n => n == "AZURE_SPEECH_REGION" ? "northeurope" : null) is not { Region: "northeurope" }) problems.Add("the environment does not come first");

        var shelf = new MascotShelf(Path.Combine(home, "mascots"));
        var picture = Path.Combine(home, "drawing.png");
        File.WriteAllBytes(picture, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        File.WriteAllText(Path.Combine(home, "words.png"), "not a picture");
        if (shelf.All().Count != 5) problems.Add("no folder yet, and not just the five");
        if (shelf.Add("Avocado", picture) is { } no) problems.Add(no);
        foreach (var (name, from) in new[] { ("Avocado", picture), ("cat", picture), ("../evil", picture), ("ok", Path.Combine(home, "words.png")), ("ok", Path.Combine(home, "none.png")) })
            if (shelf.Add(name, from) is null) problems.Add($"accepted {name} from {Path.GetFileName(from)}");
        Directory.CreateDirectory(Path.Combine(shelf.Folder, "empty"));
        var all = shelf.All();
        if (all.Count != 6 || all[5] is not { Kind: MascotKind.Own, Body: not null }) problems.Add($"{all.Count} looks");
        if (MascotPhrases.Resolve("Be the avocado.", all[0], all) != all[5]) problems.Add("cannot be called by its name");
        if (MascotPhrases.Resolve("change your look", all[4], all) != all[5] || MascotPhrases.Resolve("change your look", all[5], all) != all[0]) problems.Add("not in the round");
        File.WriteAllText(Path.Combine(shelf.Folder, "avocado", "hello.txt"), "\nHoly guacamole.\nMore.");
        if (MascotPhrases.Greeting(all[5]) != "Holy guacamole.") problems.Add("does not say its own hello");
        foreach (var (say, step) in new (string, int?)[] { ("Open the setup.", 0), ("set up", 0), ("Show me the keys", 1), ("which keys do I use?", 1), ("I set up the table", null), ("tell him where the keys are", null) })
            if (SetupPhrases.Resolve(say) != step) problems.Add($"setup: {say}");
    }
    finally { Directory.Delete(home, true); }
    Record("G01", "Setup: only the person can read the key, bad input is refused, and a picture becomes a mascot with a name", problems, "setup");
}

// 5c. A pasted path, in the shapes people have it.
{
    var problems = new List<string>();
    var home = Directory.CreateTempSubdirectory("paths-").FullName;
    try
    {
        Directory.CreateDirectory(Path.Combine(home, "My Files", "Deep"));
        var file = Path.Combine(home, "My Files", "a b.txt");
        File.WriteAllText(file, "x");
        void Is(string pasted, string folder, string? chosen, bool notice = false)
        {
            var t = PathTarget.From(pasted, home, home);
            if (t is null || t.Folder != folder || t.File != chosen || (t.Notice is not null) != notice) problems.Add($"<{pasted}> gave {t}");
        }
        var files = Path.Combine(home, "My Files");
        Is(files, files, null); Is($"  \"{files}\"\n", files, null); Is($"'{file}'", files, file); Is(new Uri(file).AbsoluteUri, files, file);
        Is("~/My Files", files, null); Is("~", home, null); Is("$HOME/My Files/a b.txt", files, file); Is("My Files/Deep/..", files, null);
        if (!OperatingSystem.IsWindows()) Is(file.Replace(" ", "\\ "), files, file);
        Is(Path.Combine(files, "gone", "deeper.txt"), files, null, notice: true);
        if (PathTarget.Short(home, home) != "~" || PathTarget.Short(Path.Combine(home, "a b"), home) != Path.Combine("~", "a b") || PathTarget.Short(home + "x", home) != home + "x" || PathTarget.From("~/a b", home, home) is null) problems.Add("a path is not shown the short way");
        if (PathTarget.From("   ", home, home) is not null) problems.Add("an empty paste goes somewhere");
    }
    finally { Directory.Delete(home, true); }
    foreach (var yes in new[] { "that's wrong", "No, that's not what I meant.", "you didn't understand me", "That’s wrong!" }) if (!HeardPhrases.IsComplaint(yes)) problems.Add($"not a complaint: {yes}");
    foreach (var no in new[] { "tell her that's wrong", "no", "reply that this is wrong" }) if (HeardPhrases.IsComplaint(no)) problems.Add($"a complaint: {no}");
    foreach (var (said, app) in new[] { ("x-ray of pathfinder", "pathfinder"), ("show me the x-ray of chefs", "chefs"), ("x-ray", null) }) if (XRayPhrases.Resolve(said) is not { On: true } r || r.App != app) problems.Add($"x-ray phrase: {said}");
    if (XRayPhrases.Resolve("reply that the x-ray is fine") is not null) problems.Add("dictated text opens the X-ray");
    Record("E03", "Pasted paths, complaints and X-ray phrases are read as meant", problems, "phrases");
}

// 5e. Under the hood: the tree as text says what is there, what is new, and hides nothing that has a name.
{
    var problems = new List<string>();
    const string One = """{"NativeRole":"application","Name":"Mail","Children":[{"NativeRole":"panel","Children":[{"NativeRole":"button","Name":"Reply","Actions":["click"],"Bounds":{"X":1,"Y":2,"Width":3,"Height":4}},{"NativeRole":"button","Name":""}]}]}""";
    var a = TreeText.Read(One)!; var b = TreeText.Read(One.Replace("\"Reply\"", "\"Confirm send\"").Replace("\"Actions\"", "\"RequiresConfirmation\":true,\"Actions\""))!;
    if (a.Lines.Count != 3 || a.LeftOut != 1) problems.Add($"{a.Lines.Count} lines, {a.LeftOut} left out");
    if (a.Lines[1] is not { Depth: 1, Did: "click", Place: "1,2 3×4" }) problems.Add($"line: {a.Lines[1]}");
    if (b.Since(a) is not { New.Count: 1, Gone: 1 } || !b.Lines[1].NeedsYes) problems.Add("the change was not seen");
    if (a.Since(a) is not { New.Count: 0, Gone: 0 }) problems.Add("a change where there is none");
    foreach (var (said, on, app) in new[] { ("look under the hood", true, (string?)null), ("open the debugging window", true, null), ("look under the hood of pathfinder", true, "pathfinder"), ("close the hood", false, null) })
        if (HoodPhrases.Resolve(said) is not { } r || r.On != on || r.App != app) problems.Add($"hood phrase: {said}");
    if (HoodPhrases.Resolve("tell him the car has a problem under the hood") is not null) problems.Add("dictated text opens the hood");
    Record("E04", "The tree as text shows every named thing and what changed", problems, "tree");
}

// 5d. Natural phrases through the whole chain, rules and then the model. Only with --model NAME: it needs Ollama and is
// measured, not asserted, since another model or computer gives another result.
if (Array.IndexOf(args, "--model") is >= 0 and var at && at + 1 < args.Length)
{
    using var model = ChatUnderstanding.Local(args[at + 1]);
    var said = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "tests", "natural.json")))!.AsArray();
    await model.WarmAsync(new Workspace(Fixture.Demo), default);
    int right = 0, byRules = 0; var took = new List<double>();
    foreach (var c in said)
    {
        var w = new Workspace(Fixture.Demo);
        ActionRequest[] steps = c!["at"]!.GetValue<string>() switch { "message" => new ActionRequest[] { new("select", "m4"), new("open") }, "compose" => new ActionRequest[] { new("select", "m4"), new("open"), new("reply"), new("setBody", "I will be there.") }, _ => Array.Empty<ActionRequest>() };
        w.ExecuteAll(new ActionRequest[] { new("openInbox") }.Concat(steps), Modality.Voice);
        var phrase = c["say"]!.GetValue<string>();
        var r = PhraseResolver.Resolve(phrase, w);
        var by = "rules"; Meaning? m = null; var clock = Stopwatch.StartNew();
        if (XRayPhrases.Resolve(phrase) is not null) r = new(new[] { new ActionRequest("xray_on") });
        else if (r.Lost || r.Guess)
        {
            by = "model"; m = await model.ReadAsync(phrase, w, default); took.Add(clock.Elapsed.TotalSeconds);
            if (m is not null)
            {
                var better = m.Intent.StartsWith("xray") ? new(new[] { new ActionRequest(m.Intent) }) : Meanings.ToRequests(m, phrase, w);
                if (better.Understood || !r.Guess) r = better;
            }
        }
        else byRules++;
        var did = string.Join(", ", r.Requests.Select(q => q.Argument is { Length: > 0 } a ? $"{q.Action}({a})" : q.Action));
        var ok = System.Text.RegularExpressions.Regex.IsMatch(did, c["want"]!.GetValue<string>());
        if (ok) right++;
        Console.WriteLine($"{(ok ? "ok " : "NO ")} {by} {clock.Elapsed.TotalSeconds:F1}s  {c["at"]}: {phrase}  ->  {(did.Length > 0 ? did : r.Clarification)}{(ok || m is null ? "" : $"   [{m}]")}");
    }
    took.Sort();
    Console.WriteLine($"{args[at + 1]}: {right}/{said.Count} right, {byRules} by the rules; model median {(took.Count > 0 ? took[took.Count / 2] : 0):F1} s, slowest {(took.Count > 0 ? took[^1] : 0):F1} s");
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
