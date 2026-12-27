# If you can use it by voice, an agent can use it too

*Launch article. For the project blog, dev.to or LinkedIn. About 700 words. Cover: `docs/media/collage.png`.*

My favourite test for an app is not a unit test. It is this: can you answer an email with it, with your eyes
closed?

Most apps fail. The information is on the screen, but only as a picture. You need to see it, understand the layout, and
hit a small target with a mouse. If you cannot do one of those things, you need help, or you give up.

Now there is a second visitor with exactly the same problem: the AI agent. It cannot see the way we do either. So the
industry is busy building it private doors. An API here, a special server there. Those doors work, for the agent. They
do nothing for people.

We tried the opposite. **Build the app once with Uno, and let everyone use the same front door.** By sight, by voice, or
by agent.

## What it looks like

Telekinesis Voice is a small character that floats on your desktop. You hold two keys, F and J, the ones with the bumps
that you can find without looking. Then you talk.

> "Open the message from Mom."
>
> *From Mom. Lunch on Sunday. I am making your favourite soup. Will you come at one?*
>
> "Tell her that I will be there at one, and I will bring the dessert."

It writes the reply and reads it back. You say "send it", and it asks if you are sure. Only a yes from a person sends
anything. That was a real take, by the way: real keys, real speech recognition, real app. The person's voice in our film
is a computer voice, and we cut the waiting time.

## There is no trick

The assistant has no secret connection to the mail app. Every desktop already has something called the accessibility
tree: a live description of what is on screen, with names and places. Screen readers use it. Uno publishes it for you.
Our assistant reads and presses things through it, and so can any agent.

You can see it for yourself. Say "show me what you see" and the app turns into an X-ray: every button, box and row, with
the name it gives to the world. If something has no name, it turns red. Red means that nobody can ask for it.

## Then we made an experiment

Uno Chefs is a lovely open source recipe app, made by the Uno team to show what the platform can do. We took a copy and
removed the names from its buttons ourselves, to get what many older apps look like from this side. Then we turned the X-ray
on. Almost everything was red: 6 of 35 controls still had a name.

Then we put the names back. The page looks the same. Now it is 35 of 35, and an agent can open the Hasselback Potatoes by
asking for them.

## What you get

Three packages:

- **Telekinesis Voice**, the assistant. An app that you install and run. Somebody sets it up once; after that, you just talk.
- **Telekinesis**, the engine. A command line tool and MCP server that lets an AI agent use your desktop, by name.
- **Telekinesis.AccessCheck**, for developers. It tells you, while you build, which button has no name.

## What it is not

It is a prototype. The code is public, and it is free for personal use, schools, charities and research. Companies need a
licence. Access Check is open source (MIT). Good to know:

- It runs on Linux, on an X11 desktop. Uno runs in many more places. The assistant has not been tried there.
- The mail is sample mail. Nothing is really sent.
- It is not a certified accessibility product. We went through it with a screen reader ourselves. Testing with people who use
  one every day is the next step.
- Talking needs your own speech service key. Typing does not.

## Try it

```bash
dotnet tool install -g TelekinesisVoice --prerelease
telekinesis-voice
```

Say "open the invoice from Anna". Then "save the invoice, and tell me where it is". Then "be the cat", because software is
allowed to be fun.

**Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent.**

*Telekinesis Voice is our entry for UNO TANK 2027. It was written with the help of AI tools, all listed in the
repository: https://github.com/egarim/telekinesis-voice*
