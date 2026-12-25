"""The sound at the end of every film: three notes, by sight, by voice, by agent, and the chord they make. Our own.
   python3 chime.py chime.wav"""
import math, struct, sys, wave
RATE, LEN = 48000, 3.0
# start, frequency, loudness: G5, C6, E6, then all of them with a low C.
NOTES = [(0.00, 783.99, .30), (0.17, 1046.50, .30), (0.34, 1318.51, .34), (0.56, 523.25, .20), (0.56, 783.99, .13), (0.56, 1046.50, .13), (0.56, 1567.98, .10)]
PARTIALS = [(1, 1.0, 1.0), (2.0, .28, .55), (3.01, .10, .35), (4.2, .05, .18)]  # a soft bell: bright at first, then round
def at(t, shift):
    s = 0.0
    for start, f, loud in NOTES:
        x = t - start - shift
        if x < 0: continue
        for mult, amp, ring in PARTIALS:
            s += loud * amp * min(1, x / .006) * math.exp(-x / (.62 * ring)) * math.sin(2 * math.pi * f * mult * x)
    return s * min(1, (LEN - t) / .35)
def both(t):  # a small room: a few quiet echoes, a little different left and right
    l, r = at(t, 0), at(t, .004)
    for d, g in ((.083, .22), (.151, .14), (.233, .08)): l += g * at(t, d); r += g * at(t, d + .017)
    return l, r
frames = [both(i / RATE) for i in range(int(RATE * LEN))]
top = max(max(abs(l), abs(r)) for l, r in frames)
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE)
    w.writeframes(b''.join(struct.pack('<hh', *(int(v / top * .5 * 32767) for v in f)) for f in frames))
