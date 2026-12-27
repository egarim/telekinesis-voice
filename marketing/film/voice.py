"""Speak lines with a natural voice into WAV files: voice.py <folder> <voice> [rate] [language] < lines ("name|text").

Uses the speech account the app itself uses, read at run time and never shown. A file that exists is kept.
"""
import http.client, pathlib, subprocess, sys, time, urllib.request
from xml.sax.saxutils import escape

out, voice, rate = pathlib.Path(sys.argv[1]), sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "0%"
lang = sys.argv[4] if len(sys.argv) > 4 else "en-US"
conf = pathlib.Path.home() / ".config/telekinesis-voice/azure-speech.env"
env = dict(l.strip().split("=", 1) for l in conf.read_text().splitlines() if "=" in l and not l.startswith("#"))
key, region = (env[k].strip("\"'") for k in ("AZURE_SPEECH_KEY", "AZURE_SPEECH_REGION"))
out.mkdir(parents=True, exist_ok=True)
for line in sys.stdin:
    if "|" not in line: continue
    name, text = line.rstrip("\n").split("|", 1)
    file = out / f"{name}.wav"
    if file.exists(): continue
    ssml = f"<speak version='1.0' xml:lang='{lang}'><voice name='{voice}'><lang xml:lang='{lang}'><prosody rate='{rate}'>{escape(text)}</prosody></lang></voice></speak>"
    req = urllib.request.Request(f"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1", ssml.encode(),
        {"Ocp-Apim-Subscription-Key": key, "X-Microsoft-OutputFormat": "audio-24khz-160kbitrate-mono-mp3", "Content-Type": "application/ssml+xml", "User-Agent": "film"})
    for attempt in range(6): # a cut-off answer raises: only whole sentences are kept
        try: sound = urllib.request.urlopen(req, timeout=60).read(); break
        except (OSError, http.client.HTTPException) as problem:
            if attempt == 5: raise
            print("again:", type(problem).__name__); time.sleep(2)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", "-", "-ar", "24000", "-ac", "1", str(file)], input=sound, check=True) # sent small: big answers get cut off
    print(name, round(file.stat().st_size / 48000, 1), "s")
