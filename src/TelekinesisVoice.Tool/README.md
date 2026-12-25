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

Try: "open the message from Carlos", "save the photo and show it to me", "x-ray", "be the cat".

**Needs:** Linux with an X11 desktop and .NET 10 (with ASP.NET Core, as in the SDK). For speech, your own Azure
Speech key; `telekinesis-voice doctor` says where it goes. Without one, you type.

**Privacy:** the mail is sample mail and nothing is ever sent. Your voice goes to the speech service you
set up, only while you hold the keys. Phrases it did not understand are kept in a file on your computer.

**This is a preview.** It has not been tested by people who are blind, on Wayland, on Windows or on macOS, and it is
not a certified accessibility product.

**Licence:** AGPL-3.0, or
[commercial](https://github.com/egarim/telekinesis-voice/blob/main/COMMERCIAL.md). Copyright (C) 2026 Jose Ojeda.
Contains the Telekinesis engine (AGPL-3.0, or commercial: https://github.com/egarim/telekinesis) in `engine/`.
