# Telekinesis Voice

Build it once with Uno. Everyone can use it. By sight, by voice, or by agent.

A small animated assistant floats on your desktop. Hold **F, J and Space** together and talk, or type.
It uses apps through the same description a screen reader reads, with no private door into them.

```bash
dotnet tool install -g TelekinesisVoice --prerelease
telekinesis-voice doctor
telekinesis-voice
```

Try: "open the message from Carlos", "save the photo and show it to me", "x-ray", "be the cat".

**Needs:** Linux with an X11 desktop and .NET 10 (with ASP.NET Core, as in the SDK). For speech, your own Azure
Speech key; `telekinesis-voice doctor` says where it goes. Without one, you type.

**Privacy:** the mail is sample mail and nothing is ever sent. Your voice goes to the speech service you
set up, only while you hold the keys. Phrases it did not understand are kept in a file on your computer.

**This is a preview.** It has not been tested with a screen reader, on Wayland, on Windows or on macOS, and it is
not a certified accessibility product.

Contains the Telekinesis engine (AGPL-3.0, or commercial: https://github.com/egarim/telekinesis) in `engine/`.
