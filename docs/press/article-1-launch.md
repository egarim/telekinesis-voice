# If your mom can use it by voice, an agent can use it too

*Launch article. For the project blog, dev.to or LinkedIn. About 700 words. Cover: `docs/media/collage.png`.*

My favourite test for an app is not a unit test. It is this: could our moms answer an email with it, without looking
for the button?

Most apps fail. The information is on the screen, but only as a picture. You need to see it, understand the layout, and
hit a small target with a mouse. If you cannot do one of those things, you need help, or you give up.

Now there is a second visitor with exactly the same problem: the AI agent. It cannot see the way we do either. So the
industry is busy building it private doors. An API here, a special server there. Those doors work, for the agent. They
do nothing for mom.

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

## Then we pointed it at another app

Uno Chefs is a lovely open source recipe app, made by the Uno team to show what the platform can do. We turned the
X-ray on. Six of the eleven controls on its home page had a name. The recipes themselves were pictures that only a mouse
or a finger could open.

This is not a story about one app. It is what almost every app looks like from this side, ours included when we started.

We gave the cards names and made them real buttons. The page looks the same as before. Now it is 35 of 35, and an agent
can open the Hasselback Potatoes by asking for them. The tools we used to find and fix the gaps are part of the project.

## What it is not

It is a preview, and we would rather tell you now:

- It runs on Linux, on an X11 desktop. Uno runs in many more places. The assistant has not been tried there.
- The mail is sample mail. Nothing is really sent.
- We have not tested it yet with people who use a screen reader every day. We only ran one ourselves. That is the next step, and the
  most important one. It is not a certified accessibility product.
- Talking needs your own speech service key. Typing does not.

## Try it

```bash
dotnet tool install -g TelekinesisVoice --prerelease
telekinesis-voice
```

Say "open the message from Carlos". Then "save the photo and show it to me". Then "be the cat", because software is
allowed to be fun.

**Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent.**

*Telekinesis Voice is our entry for UNO TANK 2027. It was written with the help of AI tools, all listed in the
repository: https://github.com/egarim/telekinesis-voice*
