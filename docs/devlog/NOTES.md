# The making of: notes for the episodes

One entry per episode: the joke, the facts, the material. The pictures are in `artifacts/devlog/<n>/raw/` on the machine
that filmed them. Format as in the other devlog: code beside the result, an empty box for the camera, a short script.

## 1. "The all looks extremely ugly"

- **Joke:** the first review of the first working version, word for word.
- **Facts:** built December 22, dark, three messages, a voice like a parking machine. Redesigned December 24: new
  layout, a character with moods, natural voices only.
- **Show:** `docs/media/first-screen.png`. **Commits:** `279e54e`, then `556befc`.

## 2. Two keys and a microphone that listened to itself

- **Joke:** the "default microphone" was a recording of the computer's own speakers.
- **Facts:** F and J have bumps, so those are the only keys you need to find. The laptop microphone starts with 0.6 seconds
  of electric thump, so the assistant waits before it says "speak". A recorder left behind kept the microphone busy.
- **Show:** the red "I can hear you" mood. **Commit:** `556befc`. **More:** [LESSONS.md](../LESSONS.md).

## 3. We removed the secret door

- **Joke:** we built an API for agents, admired it, and deleted it.
- **Facts:** agents now use the screen like everybody else. That found three real bugs: hidden buttons that still worked,
  a list that said "done" and did nothing, automation ids that never arrive on Linux.
- **Show:** `docs/media/agent-refused.png`. **Commit:** `d110700`.

## 4. The model wrote to Mom

- **Joke:** nobody said it, the model did, and it was quite charming.
- **Facts:** a small local model helps with odd phrases. It invented a reply. Now every word must have been said, and it
  can never give the "yes" for sending. Rules first, model second.
- **Numbers, 32 phrases, laptop with a 4 GB graphics card:** Granite 4 3B 26 right, 0.7 s. Qwen 3.5 4B 28, 5.2 s. Qwen 3.5
  2B 24, 5.9 s. Llama 3.2 3B 23. Qwen 2.5 3B 29, 0.6 s, but its licence is for research only. The computer was busy during
  some of these runs, so compare the times with care. Ministral 3 3B did not download; it has no result.
- **Commits:** `2dc290a`, `be23cfb`. The wrong answers are what makes this episode.

## 5. X-ray

- **Joke:** superman, but for buttons.
- **Facts:** read from the running app each time, not prepared. Red means that nobody can ask for it by name.
- **Show:** `docs/media/xray.png`, `short-xray`. **Commit:** `b543814`.

## 6. The potato incident

- **Joke:** Hassel*back*.
- **Facts:** the engine matched part of a word, on a page that was covered by another one, and reported success. Three
  bugs in one press. Also in this episode: Uno Chefs from 6 of 11 to 35 of 35.
- **Show:** `short-potatoes`, `short-chefs`, `docs/media/chefs-before.png` and `-after.png`.
- **Commits:** Telekinesis `97c69a6`, `570fa66`, `00879c9`; Chefs copy `f4a1f35`, `6a05ecb` (all local).

## 7. Save it, show it, be the cat

- **Joke:** the toast wears a chef's hat and has an egg on its stomach.
- **Facts:** two apps, no shared code for it: the assistant pastes a path and presses Go, then checks that the file is in
  the list. Five looks. Install as a .NET tool.
- **Commits:** `8bc7be7`, `c03db82`.

## 8. How to film a voice app without a microphone

- **Joke:** the actor in our film is a WAV file, and the first one could not say "Mom". The app heard "a message from all".
- **Facts:** a hidden screen with its own keys, microphone and speakers. The line is played into the app's real listening
  path. The speech service understood "Mom" from two of the three computer voices we tried.
- **Show:** `marketing/film/stage.sh`, the first bad take in the list of things we never used.
