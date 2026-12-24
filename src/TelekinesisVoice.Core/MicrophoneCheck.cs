namespace TelekinesisVoice.Core;

/// <summary>What the open microphone is really giving: nothing yet, a live but quiet room, a voice, or no sound at all.</summary>
public enum MicrophoneState { Checking, Ready, Hearing, Silent }

/// <summary>
/// Judges the microphone from its own sound while it is open, so "I can hear you" is a measurement and never a guess.
/// Once a voice was heard it stays heard: pauses between words are normal.
/// </summary>
public sealed class MicrophoneCheck
{
    private static readonly TimeSpan ReadyAfter = TimeSpan.FromMilliseconds(400), SilentAfter = TimeSpan.FromSeconds(3);
    private const double Dead = -75, AboveRoom = 8, FullMeter = 24;
    private double _room = double.MaxValue;
    private int _voiced;

    public MicrophoneState State { get; private set; }
    /// <summary>0 to 1, for a meter: how far above the room's own noise. A loud fan alone does not move it.</summary>
    public double Level { get; private set; }

    /// <param name="rms">Loudness of the newest 50 ms, where 1 is full scale.</param>
    /// <param name="open">How long the microphone has been giving sound.</param>
    public MicrophoneState Add(double rms, TimeSpan open)
    {
        var db = 20 * Math.Log10(Math.Max(rms, 1e-6));
        // The room is the quietest moment so far, so starting to talk at once is corrected by the first pause.
        _room = Math.Min(_room, db);
        Level = db < Dead ? 0 : Math.Clamp((db - _room - 2) / FullMeter, 0, 1);
        // Two chunks in a row, clearly louder than the quietest moment so far: a click or a key press is shorter.
        _voiced = db > Dead && db > _room + AboveRoom ? _voiced + 1 : 0;
        if (_voiced >= 2) State = MicrophoneState.Hearing;
        else if (State != MicrophoneState.Hearing) State = open >= SilentAfter ? MicrophoneState.Silent : open >= ReadyAfter ? MicrophoneState.Ready : MicrophoneState.Checking;
        return State;
    }
}
