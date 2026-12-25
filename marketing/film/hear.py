"""What the speech service hears in WAV files (16 kHz): hear.py file... Used to choose lines that are understood."""
import http.client, json, pathlib, sys, time, urllib.request
conf = pathlib.Path.home() / ".config/telekinesis-voice/azure-speech.env"
env = dict(l.strip().split("=", 1) for l in conf.read_text().splitlines() if "=" in l and not l.startswith("#"))
key, region = (env[k].strip("\"'") for k in ("AZURE_SPEECH_KEY", "AZURE_SPEECH_REGION"))
for file in sys.argv[1:]:
    req = urllib.request.Request(f"https://{region}.stt.speech.microsoft.com/speech/recognition/conversation/cognitiveservices/v1?language=en-US&format=simple",
        pathlib.Path(file).read_bytes(), {"Ocp-Apim-Subscription-Key": key, "Content-Type": "audio/wav; codecs=audio/pcm; samplerate=16000"})
    for attempt in range(6):
        try: print(file, "->", json.loads(urllib.request.urlopen(req, timeout=40).read()).get("DisplayText")); break
        except (OSError, http.client.HTTPException, ValueError) as p: time.sleep(1)
