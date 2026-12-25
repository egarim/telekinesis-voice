using System.Text.Json;
using Microsoft.Extensions.AI;
using OllamaSharp;
using TelekinesisVoice.Core;

namespace TelekinesisVoice.Agent;

/// <summary>
/// The part of the agent that understands loose sentences, on Microsoft.Extensions.AI: any <see cref="IChatClient"/>
/// will do, on this computer or elsewhere. The model gets no tools and calls nothing. It fills in one small form, and
/// the core decides what that form may do.
/// </summary>
public sealed class ChatUnderstanding(IChatClient chat, string name) : IUnderstanding, IDisposable
{
    public string Name => name;

    /// <summary>A model on this computer, through Ollama. Nothing that is said leaves it.</summary>
    public static ChatUnderstanding Local(string model, string address = "http://localhost:11434")
    {
        var http = new HttpClient { BaseAddress = new Uri(address), Timeout = Timeout.InfiniteTimeSpan }; // the caller sets the limit
        return new(new OllamaApiClient(http, model), model);
    }

    /// <summary>The form. Its list of intents is only what makes sense on this screen, so another answer is not possible.</summary>
    private static JsonElement Form(Workspace w) => JsonSerializer.SerializeToElement(new
    {
        type = "object", required = new[] { "intent", "person", "about", "number", "text" },
        properties = new { intent = new { type = "string", @enum = Meanings.On(w) }, person = new { type = "string" }, about = new { type = "string" }, number = new { type = "integer" }, text = new { type = "string" } },
    });

    public async Task<Meaning?> ReadAsync(string phrase, Workspace w, CancellationToken stop)
    {
        // The instructions and the list come first and stay the same, so the model has read them already the next time.
        ChatMessage[] messages =
        [
            new(ChatRole.System, $"{Briefing.Instructions}\nMessages:\n{Briefing.List(w)}"),
            new(ChatRole.User, $"On screen: {Briefing.Screen(w)}\nThey said: {phrase}"),
        ];
        var options = new ChatOptions
        {
            Temperature = 0, MaxOutputTokens = 120, ResponseFormat = ChatResponseFormat.ForJsonSchema(Form(w), "meaning"),
            // For Ollama: a short memory is fast, and the model stays loaded between two sentences. Others ignore this.
            RawRepresentationFactory = c => c is OllamaApiClient ? new OllamaSharp.Models.Chat.ChatRequest { Think = false, KeepAlive = "30m", Options = new() { NumCtx = 2048 } } : null,
        };
        try
        {
            var answer = await chat.GetResponseAsync(messages, options, stop);
            return JsonSerializer.Deserialize<Meaning>(answer.Text) is { } m && Meanings.Intents.Contains(m.Intent) ? m : null;
        }
        // No model, a wrong name, or an answer that is not the form: the rules carry on alone.
        catch (Exception e) when (e is not OperationCanceledException || !stop.IsCancellationRequested) { return null; }
    }

    /// <summary>Loads the model and lets it read the instructions, so the first question is not the slow one.</summary>
    public Task WarmAsync(Workspace w, CancellationToken stop) => ReadAsync("hello", w, stop);

    public void Dispose() => chat.Dispose();
}
