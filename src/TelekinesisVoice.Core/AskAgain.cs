namespace TelekinesisVoice.Core;

/// <summary>
/// For a service that usually answers in a second but sometimes stops in the middle: when no complete answer is there
/// after a short wait, ask once more beside the first question, and take whichever is complete first.
/// </summary>
public static class AskAgain
{
    /// <param name="ask">One question. An <see cref="IOException"/> or <see cref="HttpRequestException"/> is a broken connection and is asked again; anything else (a refused key) ends it.</param>
    /// <param name="after">How long to wait before the next question.</param>
    /// <param name="most">How many questions at most.</param>
    /// <param name="limit">When to give up, with a <see cref="TimeoutException"/>.</param>
    public static async Task<T> FirstAsync<T>(Func<CancellationToken, Task<T>> ask, TimeSpan after, int most, TimeSpan limit, CancellationToken cancel)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var end = Task.Delay(limit, stop.Token);
        var open = new List<Task<T>>();
        try
        {
            for (var asked = 0; ;)
            {
                if (asked < most) { open.Add(ask(stop.Token)); asked++; }
                else if (open.Count == 0) throw new TimeoutException("no complete answer.");
                var next = asked < most ? Task.Delay(after, stop.Token) : end;
                while (true)
                {
                    var done = await Task.WhenAny([.. open, next, end]);
                    cancel.ThrowIfCancellationRequested();
                    if (done is Task<T> answer)
                    {
                        open.Remove(answer);
                        try { return await answer; }
                        catch (Exception e) when (e is IOException or HttpRequestException) { }
                        if (open.Count == 0 && asked == most) break;
                        continue;
                    }
                    if (end.IsCompleted) throw new TimeoutException("no complete answer in time.");
                    break;
                }
            }
        }
        finally
        {
            stop.Cancel(); // the slower questions
            foreach (var late in open) _ = late.ContinueWith(t => t.Exception, TaskScheduler.Default);
        }
    }
}
