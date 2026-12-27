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

## 9. "It is read like four times"

- **Joke:** Mom's email was read aloud so often that we know the soup by heart.
- **Facts:** the owner watched the films and wrote notes. The assistant now reads your answer back once. When it asks for
  the yes, it asks only that. A sound was missing at the end, one film was silent for too long, and one showed the
  assistant twice in the same picture.
- **Commits:** `8df1690`.

## 10. Names, please

- **Joke:** the bakery's cart is empty. So is its heart.
- **Facts:** the check became a package, `Telekinesis.AccessCheck`. First try: "0 gaps", because the build had failed and
  the script did not notice. Now the script fails when the build does. Emoji are drawn as black blobs in Uno on Linux, so
  the breads are pictures.
- **Numbers:** 3 warnings in the source, 8 nameless buttons on the page, 0 after.
- **Show:** `docs/media/names.webp`, `names`, `short-names`. **Commit in Telekinesis:** `ff3b615`.

## 11. A product has a front door

- **Joke:** the setup introduced itself, went silent, and showed a blank page.
- **Facts:** Uno holds on to elements with a name in XAML only weakly. We took the mail page out of the window to show the
  setup, and the garbage collector took the page. Keep your own reference. Also: colours taken from
  `Application.Current.Resources` follow the desktop's theme, not the window's; styles with `ThemeResource` do it right.
- **Also here:** three keys with a meaning for each hand, a key for speech that is checked before it is kept, and an avocado.
- **Show:** `keys`, `short-keys`, `short-own`. **Commit:** `f0e6ab2`.

## 12. Under the hood

- **Joke:** "Is it an agent framework?" It is a form with a nice face.
- **Facts:** the model part moved from hand-written HTTP to Microsoft.Extensions.AI. Same answers, 26 of 32, same 0.7
  seconds. A window shows each sentence on its way, and the tree while it changes.
- **Found on the way, in our own Uno backend:** after a window grows, controls that did not move keep their old "off
  screen" mark in the tree. Seen with Uno 7.0.22. Not reported yet.
- **Show:** `docs/media/hood.webp`, `built`, `short-hood`.

## 13. The cat that was not a cat

- **Joke:** it said "Meow" with the face of a blue robot.
- **Facts:** the assistant's window had stopped drawing for good: `Failed vulkan call. Error: -4`, the graphics device was
  lost. A language model was using the same 4 GB card, which is the likely reason, not a proven one. Twelve tries to
  repeat it failed. Both apps now draw with OpenGL.

## 14. The parts, together

- **Joke:** a landing page about accessibility gets a typeface made for people with low vision. Of course it does.
- **Facts:** each section has the colour of one of the assistant's moods. Half of the first picture is what you see, half is
  what a screen reader gets, and you can drag the line. The three keys work on the page.
- **Show:** `docs/index.html`, `docs/media/landing.png`.

## 15. The same app, in a browser

- **Joke:** the X-ray looked at itself, found itself very interesting, and read itself again. 104 texts, then 244.
- **Facts:** one more target in the project file, and the mail app runs as WebAssembly: about 22 MB to load. In a browser
  Uno builds real page elements for screen readers, with roles, names and places. The X-ray reads those with the same code
  that reads the Linux tree. A typed story works from "open the message from Mom" to "sent" without one click.
- **What broke:** Uno makes those elements again when a page changes, and the text box lost the cursor in the middle of a
  sentence. When that happens the twin of the lost element now gets the focus back.
- **Not there:** a voice (a key does not belong in a web page), the file explorer, the floating assistant.
- **Also here:** publishing to NuGet without a stored key, and [a plan for Windows and macOS](../PLATFORMS.md).

## 16. "Push button"

- **Joke:** our own check refused to build the bad example. It said that nobody could ask for the cart.
- **The question was:** where do we say what the problem is? Nowhere, in 19 films. So now there is one to start with.
- **Facts:** we put the real Orca screen reader into the film studio. In a shop without names it says "push button", "push
  button", "push button". With one line for each button: "Add Croissant", "Search", "Cart". Orca, an Uno app, and the Linux
  part of Uno that we contributed, together for the first time in our hands.
- **Found and repaired:** in our own mail app Orca said the right names, but read out every message at once on entering the
  inbox. We had given the pane a name, and Orca reads all loose text in a pane with a name. More names are not always
  better. It still repeats a few texts in the assistant's part.
- **Also here:** the agent is a ghost now, so nobody takes it for the assistant.
- **Show:** `movie`, `contest`.
- **New slogan:** "Apps you can use with your eyes closed." The film starts with "Close your eyes", so it had to end there.

## 17. Online

- **Facts:** the website is public, and the mail app runs in it. The first builds on Windows and on a Mac start and show the window.
- **Joke:** the app that is made for people who cannot see the screen went online with an invisible inbox. "14 messages",
  and none to see. On a slow connection the fade-in got lost. In a browser the words are now simply there.
- **Lesson:** words must never wait for an animation.

## 18. It would not leave

- **Joke:** the assistant is always there for you. Even when you want to watch a video.
- **What broke:** the X on the mail window only put the mail away, on purpose, and the assistant stayed on top of everything.
  Closing the assistant itself left a program running without a face. And an app made for the voice did not know "quit".
- **Now:** either X ends the program, and so do "quit", "goodbye" and "close the assistant". "Hide my mail" still only hides it.

## 19. A tough reader

- **Joke:** we asked another AI, DeepSeek, to be a judge. It gave us 4 out of 10. As a blind user it gave us 3.
- **It was right about:** two voices. Our assistant and Orca said every answer together, and "send it?" three times in all. Now
  one of them talks. And "fj" stayed behind in whatever you were writing. Now it is taken out again, letter by letter, only if
  it is really there. Telekinesis learned a new command for that: `take-back`.
- **It did not see:** while you hold F and J, Orca said "j, j, j, j", twenty times a second, into the open microphone. We found
  that only by letting Orca listen to a whole conversation.
- **It was wrong about:** the web version (it does start), our automatic checks (they do run), the mascot (already hidden from
  screen readers).
- **Still true, and the most important:** nobody who is blind has tried it.

## 20. The owner watches all the films

- **Joke:** "Save the photo, and show it to me." Said by a person who cannot see. Nobody noticed for five days.
- **What changed:** that person now saves an invoice and asks where it is. Mom writes the mail, she is not the example of
  somebody who needs help. And the films end with what you get: an app, an engine, and a package for developers.
- **The experiment:** the films made Uno's own sample look unfinished. So we took a copy, removed 24 names ourselves, filmed
  that, and put them back. 6 of 35, then 35 of 35.
- **Dropped:** the potato film. If a joke needs a minute of explanation, it is not a joke. We kept the recipe.
- **Lesson:** somebody else sets up the computer. That person was missing in every film.
