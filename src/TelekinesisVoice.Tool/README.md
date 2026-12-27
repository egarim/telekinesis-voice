# Telekinesis Voice

Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent.

A small animated assistant floats on your desktop. Hold **F and J** together and talk, or type.
It uses apps through the same description a screen reader reads, with no private door into them.

```bash
dotnet tool install -g TelekinesisVoice --prerelease
telekinesis-voice doctor
telekinesis-voice
```

The first start opens a setup: a voice, the three keys, the microphone, and who the assistant should be.

| Keys | Mean |
| --- | --- |
| F + J | Talk, while you hold them |
| Space + J | Yes |
| Space + F | No, stop, back |
| All three | Where am I? |

`telekinesis-voice hood` shows what the assistant hears, decides and reads on the screen.
`telekinesis-voice mascot add pizza pizza.png` makes a mascot from your own picture.

Try: "open the message from Carlos", "save the attachment and tell me where it is", "x-ray", "be the cat".

**Needs:** Linux with an X11 desktop and .NET 10 (with ASP.NET Core, as in the SDK). For speech, your own Azure
Speech key; `telekinesis-voice doctor` says where it goes. Without one, you type.

**Privacy:** the mail is sample mail and nothing is ever sent. Your voice goes to the speech service you
set up, only while you hold the keys. Phrases it did not understand are kept in a file on your computer.

**This is a prototype.** The code is public, and it is free for personal use, schools, charities and research. It is made for X11, not yet for
Wayland, Windows or macOS. It is not a certified accessibility product; testing with people who are blind is the next step.

**Licence:** [free](https://github.com/egarim/telekinesis-voice/blob/main/LICENSE) for noncommercial use;
companies need a [commercial licence](https://github.com/egarim/telekinesis-voice/blob/main/COMMERCIAL.md).
No AI training on this code. Copyright (C) 2026 Jose Ojeda. Contains the
[Telekinesis engine](https://github.com/egarim/telekinesis), under the same terms, in `engine/`.
