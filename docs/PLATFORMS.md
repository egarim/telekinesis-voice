# One app, more places: Windows, macOS and the web

"Apps you can use with your eyes closed" should not mean "only on Linux". Uno already runs in these places. What has to move is the
part around it: the keys, the microphone, the floating window, and the program that reads the screen.

## Where it stands, December 25, 2026

| | Linux (X11) | Web | Windows | macOS |
| --- | --- | --- | --- | --- |
| Mail app, by mouse and keyboard | Works | [Online](https://egarim.github.io/telekinesis-voice/app/). In Chrome: open, answer, yes, sent | Builds, starts and shows its window, on a GitHub computer | The same |
| Typed sentences, the mascot, own rules | Works | Runs | Not tried | Not tried |
| X-ray and under the hood | Through Telekinesis, from outside | Runs. Reads the page elements that Uno makes for screen readers | Telekinesis reads Windows apps already | Telekinesis has the code, not tested live |
| Voice | Works, with your Azure key | No: a key does not belong in a web page | To do: microphone and sound | To do: microphone and sound |
| Three keys, from anywhere | Works | No: nothing to talk to without a voice | To do | To do, needs a permission from the person |
| Floating assistant | Works | No: it stays in the page | To do: see-through window | To do: see-through window |
| File explorer, "show it to me" | Works | No: it says so | To try | To try |

"Runs" means that we saw it. It does not mean tested by anybody else.

## The order, and why

1. **Web, first.** Nobody has to install anything, so judges and visitors can try it. The page also proves the point: the
   same XAML, and Uno tells the browser every name and place. Goal: a live demo behind the button on the landing page.
2. **Windows, second.** Most of Uno's audience is there, and Telekinesis has been used on it. In steps that can be shown
   one by one: the app and the X-ray, then voice, then the three keys, then the floating window.
3. **macOS, third.** The same steps. Reading other apps and seeing keys needs a permission that only the person can give,
   so it needs somebody at a Mac.

| When | What | How we know it is done |
| --- | --- | --- |
| Until December 29 | Web demo | Open Mom's message, answer, say yes, X-ray, cat. In Chrome, Edge and Firefox |
| Until January 4 | Windows: app, X-ray, voice | The live check of Linux passes there. Pictures from a real computer |
| Until January 9 | Windows: keys and floating window. macOS: app and X-ray | The same, on both |
| Until January 14 | macOS: voice and keys. One session with a screen reader on each | Written down as it went, also the bad parts |
| Until January 18 | Film "One app, four places", new collage, texts | Under 90 seconds |
| January 19 | Final mail | |

If time runs out, cut from the bottom. A good web demo and a plain Windows app are worth more than four half versions.

## How the code is cut

The core and the model part know no platform. What differs sits in five files of `src/TelekinesisVoice`:

| File | Linux today | Others |
| --- | --- | --- |
| `Voice/TalkKeys.cs` | asks X11 which keys are down | Windows: a keyboard hook. macOS: an event tap |
| `Voice/Voice.cs` | small Linux programs record and play | one audio library for Windows and macOS, to choose |
| `DesktopWindow.cs` | X11 calls for a see-through window on top | the same few calls for each system |
| `TelekinesisEyes.cs` | starts Telekinesis | the same program on Windows and macOS. Web: `WebTree.cs` |
| `Explorer.cs` | opens Pathfinder | the same on Windows and macOS |

In the browser the hood lies on the page it reads, so its own words are hidden from screen readers there; on a desktop it
is a window like any other.

Where a part is missing the app says so, and typing always works.

## Try the web version

```bash
dotnet workload install wasm-tools
tools/pages.sh artifacts/pages                 # the landing page, and the app under app/
python3 -m http.server -d artifacts/pages 8080 # then open http://localhost:8080/app/
```
