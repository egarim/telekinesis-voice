# Posts and film descriptions

Nothing here has been posted. Every film exists upright (1080x1920) or wide (1920x1080), with subtitles burned in.
Say in every film description: *Computer voices. Waiting time is cut, nothing is sped up. Sample mail.*

## Order

| Day | Film | Where | Words |
| --- | --- | --- | --- |
| 1 | `movie` | YouTube, LinkedIn, the top of the repository | Close your eyes. Your mom just wrote to you. Now, answer her. |
| 1 | `short-mom` | all | Answer Mom. No mouse needed. "Tell her I will be there at one, and I will bring the dessert." |
| 2 | `long` + article 1 | YouTube, blog, LinkedIn | If your mom can use it by voice, an agent can use it too. |
| 3 | `short-xray` | all | This is what your app looks like without the picture. If it has no name, nobody can ask for it. |
| 5 | `short-chefs` + article 3 | all, LinkedIn | We X-rayed a beautiful app. 6 of 11, then 35 of 35. Same look, only markup changed. |
| 7 | `short-no` + article 2 | all, r/dotnet | We let an agent use our mail. It got told no. |
| 8 | `short-potatoes` | all | We asked for "Back". We got potatoes. A true bug, replayed for the camera. |
| 9 | `short-names` | all | This button has no name. So nobody can ask for it. |
| 10 | `names` | YouTube, r/dotnet | Names, please: a check for a new Uno app, and for one you already have. |
| 11 | `short-photo` | all | "Save the photo and show it to me." Two apps, no shared code, one sentence. |
| 12 | `short-keys` | all | Three keys. No looking. |
| 13 | `keys` | YouTube | From install to "hello": the keys, the voice, and your own mascot. |
| 14 | `short-looks` | all | Be the cat. (It did.) |
| 15 | `short-own` | all | What if you want an avocado? |
| 17 | `short-hood` | all, r/dotnet | What happens between "tell her" and the button. |
| 18 | `built` + article 2 | YouTube, LinkedIn | How it is built: Uno, our pull request, Telekinesis, Microsoft.Extensions.AI. |
| 20 | `short-install` | all | One command to try it. |

`long-camera` has an empty space for a camera. `long-own-voice` has no narrator, to speak over.

## Launch post, X / Bluesky / Mastodon

> We built a mail app once, with Uno.
> You can click it. You can talk to it. An agent can use it.
> Same front door for everyone: the accessibility tree.
>
> If your mom can use it by voice, an agent can use it too.
>
> #UnoPlatform #dotnet #a11y

## Launch post, LinkedIn

> Everybody is building private doors for AI agents. A special API, a special server.
>
> We tried something else. We took the description that apps already give to screen readers, made it good, and let the
> agent use that. The same work now helps people who cannot see the screen, people who cannot use a mouse, and software.
>
> In the film: a voice answers an email, an agent does the same and is stopped before it can press "send", and a recipe
> app goes from 6 of 11 named controls to 35 of 35 without changing how it looks.
>
> It is a preview for Linux, with sample mail, and we still have to test it with screen reader users. If you are one and
> would like to tell us what is wrong with it, please write.
>
> Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent.

## r/dotnet

> **We removed the agent API from our Uno app and gave the agent the accessibility tree instead**
>
> Write-up of what worked and what broke: collapsed panels whose buttons still work, a list that says "done" and does
> nothing, and a "Back" that opened Hasselback Potatoes. Includes a checker you can run on your own desktop app on Linux.

## YouTube, the movie

> **Close your eyes and answer your mom: apps for people who cannot see the screen**
>
> At least 2.2 billion people live with a vision impairment (World Health Organization). Many people who are blind use a
> screen reader, and in many apps it can only say: "push button". This film shows the problem, a repair of one line, and
> Telekinesis Voice, an assistant made with Uno Platform that you can just ask.
>
> 0:00 Close your eyes  
> 0:16 What a screen reader says  
> 0:42 The repair  
> 1:06 Telekinesis Voice  
> 1:29 Answering Mom  
> 2:18 How it finds its way  
> 2:25 By agent  
> 2:37 Somebody else’s app  
> 2:49 What comes next
>
> The words of the screen reader are the real words of Orca in our example app; the voice is eSpeak NG. The other voices are
> computer voices too. Waiting time is cut, nothing is sped up. Sample mail, nothing is really sent. An early preview for
> Linux, not yet tested by people who are blind. Uno Chefs is a sample by Uno Platform (Apache 2.0). This project is not
> endorsed by Uno Platform.
>
> Code: https://github.com/egarim/telekinesis-voice

## YouTube, the long film

> **Apps you can use with your eyes closed: Uno, voice and agents through the accessibility tree**
>
> We built a mail app once with Uno Platform and asked: can everyone use it? By sight, by voice, or by agent.
>
> 0:00 Who is your app for?  
> 0:18 Answering Mom  
> 0:58 The X-ray  
> 1:11 One line in Uno  
> 1:22 By agent  
> 1:38 Somebody else’s app  
> 1:55 The repair  
> 2:06 Same app, same look  
> 2:15 The potato incident  
> 2:26 From one app to another  
> 2:54 Allowed to be fun  
> 3:25 Try it
>
> The preview runs on Linux with X11 and uses sample mail. Nothing is really sent. Not yet tested by people who are blind.
> Computer voices. Waiting time is cut, nothing is sped up. The potato bug is replayed for the camera; it is fixed.
> Uno Chefs is an open source sample by Uno Platform (Apache 2.0). This project is not endorsed by Uno Platform.
>
> Code: https://github.com/egarim/telekinesis-voice

## Text for people who cannot see the pictures

- **Mail:** a mail app with a list on the left, a message in the middle and an assistant on the right. A small blue
  character with a headset stands on the desktop beside it.
- **X-ray:** the same window, dark. Every button, box and row is an outline with its name in it.
- **Chefs before:** a recipe page seen by the X-ray. Most outlines are red and say "no name".
- **Chefs after:** the same page. All outlines are blue, and each has the name of a recipe, a category or a person.
- **Bakery:** a small shop with six breads. In the X-ray before the repair, all eight buttons are red and say "no name".
  After it they are blue and say Search, Cart, Add Croissant and so on.
- **Setup:** a keyboard row with F, J and Space in yellow, and a list of what each pair means.
- **Under the hood:** a dark window beside the mail. At the top, five lines from "Heard" to "Said". Below, the
  accessibility tree as text, with new lines marked in green.
