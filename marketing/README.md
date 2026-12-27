# How the films are made

Marketing only; nothing here ships with the app. Takes and films are too big for git, so they live in `artifacts/`,
**on one computer only: back it up**. Everything can be filmed and rendered again with the scripts here.

```bash
cd marketing/film
python3 voice.py lines/person en-US-BrianMultilingualNeural -6% < scenes/mail.lines   # once per .lines file
./stage.sh scenes/mail.sh ../../artifacts/takes/mail                                  # also looks, agent, hood, setup
BAKERY=<folder of a bakery build> ./stage.sh scenes/bakery-before.sh ../../artifacts/takes/bakery-before   # and -after
CHEFS=<folder of a Chefs build> ./stage.sh scenes/chefs-after.sh ../../artifacts/takes/chefs-after
BAKERY=<folder> GAP=2.5 ./stage.sh scenes/orca.sh ../../artifacts/takes/orca-after    # the real screen reader; also -before, GAP=1.3
./orca_voice.sh ../../artifacts/takes/orca-after
cd ../videos && npm ci && node music.mjs ../../artifacts/takes
python3 ../film/voice.py ../../artifacts/takes/narration en-US-AndrewMultilingualNeural < narration.lines
./render.sh            # all films into artifacts/films, or name some: ./render.sh movie short-mom
node script.mjs        # script.md and the YouTube chapters
```

- **The studio** (`film/stage.sh`) is a hidden screen with its own session, home folder, microphone and speakers.
  Nothing shows or sounds on the real desktop.
- **What is real:** the app, the keys, speech recognition, the answers and their voice, the accessibility tree, every
  press. **What is not:** the person is a computer voice, played straight into the app instead of a microphone.
- **Orca:** its words and times come from its own log. Its voice is made afterwards, so that filming stays silent.
- **Cuts:** waiting time is cut out, nothing is sped up. The films say so; keep it that way.
- **Uno Chefs without names:** a build of our own copy with every `AutomationProperties.Name` taken out, filmed with
  `chefs-before.sh` into the take `chefs-cleared`. The films say that we removed the names ourselves; keep it that way.
- A new take changes the times in `videos/src/`. The app writes what it says into `captions` in the take, and `timeline.mjs`
  puts words and sounds together. The mail take is cut by its sounds, so it can be filmed again without new times.
- **Keys and settings:** the studio sees only the file with the speech key, never the rest of your settings.
- The bakery before its repair: build it without the `AutomationProperties.Name` attributes and without
  `WarningsAsErrors`.
- `collage.html` makes `docs/media/collage.png` from stills of the takes in `artifacts/collage/`.

The space for a camera in `long-camera.mp4`: left 1216, top 689, 624x351. Say [these words](videos/script.md), or your own.

Remotion is free for people and companies of up to three; larger companies need a licence.
Azure voices: check that the speech plan allows the use before posting (see `docs/LICENSING.md`).
