# The words of the longer films

`long-own-voice.mp4` has the app's own sound and no narrator, for your voice: these are the words, say them your own way.
Your camera goes into the empty box of the two camera versions: left 1216, top 689, 624x351, in a 1920x1080 picture.

## The long film (long.mp4, long-camera.mp4, long-own-voice.mp4), 3:46

| Time | Chapter | Say |
| --- | --- | --- |
| 0:00 | Who is your app for? | Most apps are made for people who can see the screen and hold a mouse. Our moms deserve better. So we built an app once, with Uno, and asked one question. Can everyone use it? By sight, by voice, or by agent? |
| 0:14 | Answering Mom | *(let the film talk)* |
| 0:53 | The X-ray | There is no secret door into that mail app. The assistant reads the accessibility tree: the same names and places that a screen reader gets. Ask what it sees, and it shows you. We call it the X-ray. |
| 1:06 | One line in Uno | In Uno, that description is one line of markup. Give a button a name, and three things can find it. A screen reader, a voice, and an agent. |
| 1:17 | By agent | So here is an agent. No voice, no mouse, no private API. It finds Reply by its name, and writes the answer. But sending is marked as something only a person decides. So when the agent presses Confirm, the answer is no. |
| 1:34 | Somebody else’s app | Then we tried it on somebody else's app. This is Uno Chefs, a beautiful open source sample. And like most apps, it had a problem nobody could see. To an agent, the recipes were pictures without a name. Only six of eleven controls had one. |
| 1:51 | The repair | So we built repair tools. A check for the running app. Build warnings that suggest the missing name. And a skill that teaches a coding agent how to fix it. Only the markup changed. |
| 2:02 | Same app, same look | Same app. Same look. Now thirty five of thirty five controls have a name, and an agent can open a recipe by asking for it. |
| 2:11 | The potato incident | It was not always this clever. Once, we asked for the Back button. It opened the Hasselback Potatoes. Because, well. Hassel-back. That is fixed now. We kept the recipe. |
| 2:22 | From one app to another | Real jobs move between apps. So the assistant saves the photo, opens a file explorer, also made with Uno, pastes the path, and checks that the file is really there. |
| 2:35 | From one app to another | *(let the film talk)* |
| 2:48 | Allowed to be fun | And because software is allowed to be fun, you can ask it to change its look. |
| 2:54 | Allowed to be fun | *(let the film talk)* |
| 3:20 | Try it | This is an early preview, and we want to be honest about it. It runs on Linux. The mail is sample mail, and nothing is really sent. Testing with a real screen reader comes next. It installs like any .NET tool, with one command. |
| 3:36 | The end | Build it once with Uno. Everyone can use it. And if your mom can use it by voice, an agent can use it too. |

## Names, please (names.mp4), 1:53

| Time | Chapter | Say |
| --- | --- | --- |
| 0:00 | A button without a name | Some buttons have no words on them, only a picture. You see a shopping cart. A screen reader says: button. An agent says: button. Nobody knows what it does. So we made a small check that finds them while you build. |
| 0:13 | A new app | Start with a new app. This is a bakery, made with Uno, five minutes old. One command adds the check. |
| 0:21 | The build says it | Now build. Three warnings, with the file, the line, and a suggestion. This one looks like Cart. That one looks like Search. |
| 0:31 | The same app in the X-ray | Here is the same app in the X-ray. Red means that nobody can ask for it. |
| 0:39 | One attribute each | The repair is one attribute. But look at the last one. Every bread has a plus button. So the name says which one it is. Add Croissant. |
| 0:48 | And it stays that way | Build again. Zero warnings. And one more line turns them into errors, so the next button without a name does not get in. |
| 0:57 | An agent goes shopping | And now an agent can go shopping. It asks for Add Croissant, by name. Then Add Pretzel. Then the cart. Excellent taste. |
| 1:08 | An app that exists already | But most apps are not five minutes old. This is Uno Chefs, an app that somebody else wrote. The same command. Twenty warnings. |
| 1:17 | A skill does the typing | You do not have to repair them by hand. The package also brings a skill: a text that teaches a coding agent how to do it. The agent writes, and you read every name. Because these are words that people will hear. |
| 1:31 | Same app, same look | Before, six of eleven controls on this page had a name. After, it is thirty five of thirty five. The cards became real buttons, too. And it still looks the same. |
| 1:43 | The end | New app or old app, the words cost you one line each. Build it once with Uno. Everyone can use it. |

## Three keys (keys.mp4), 1:57

| Time | Chapter | Say |
| --- | --- | --- |
| 0:00 | Start with your fingers | How do you use a computer without looking at it? Start with your fingers. Put them on the keyboard. Do you feel two small bumps? That is F, and J. Almost every keyboard has them. |
| 0:11 | Three keys | Your thumb is already on the space bar. And that is the whole remote control. Three keys, and nothing to look for. |
| 0:19 | What they mean | F and J together: talk. Hold them while you speak, then let go. Space and J, the right hand: yes. Space and F, the left hand: no. It also means stop, and go back. And all three, at any time: where am I, and what can I say? |
| 0:37 | The setup: a voice | The first time you start it, the assistant takes you through it. First, its voice. You bring your own key for the speech service. It is tried before it is saved, and it stays on your computer. No key? Then you type. |
| 0:51 | The setup: the keys | Then you try the keys, until your fingers know them. Nothing can go wrong here. |
| 0:56 | The setup: the keys | *(let the film talk)* |
| 1:11 | The setup: the microphone | Then the microphone. Say something, and it tells you what it heard. |
| 1:16 | The setup: the microphone | *(let the film talk)* |
| 1:25 | Who should I be? | And then the most important question. Who should I be? There are five of them. But you can also bring your own. Make a folder, and put one picture in it. We made an avocado. The assistant brings its own face. |
| 1:38 | Who should I be? | *(let the film talk)* |
| 1:47 | The end | Three keys, one voice, and maybe an avocado. Build it once with Uno. Everyone can use it. |

## Under the hood (built.mp4), 2:26

| Time | Chapter | Say |
| --- | --- | --- |
| 0:00 | Under the hood | How does it work? There is not much magic in it, and most of the parts already existed. So let us look under the hood. |
| 0:07 | From sound to words | You talk, and Azure Speech turns it into text. Then comes a surprise. For simple sentences, no language model is needed. Plain C# rules know what to do, and they answer at once. |
| 0:20 | A small model, for the rest | Everything else goes to a small language model on this computer. We call it through Microsoft Extensions AI. No Semantic Kernel, and no agent framework, because this model gets no tools. It only fills in a small form. What do you want, who is it about, and what should be written. |
| 0:38 | The model proposes, the code decides | Our own code decides what that form may do. That is why the model can never send your mail by itself. There is no word for confirm in the form. The yes has to come from you. |
| 0:48 | The way of one sentence | *(let the film talk)* |
| 0:59 | A picture is silent | Now the other half. How does anything know what is on the screen? Uno draws every pixel by itself. So on Linux, an Uno app was only a picture to every other program. Beautiful, and silent. |
| 1:12 | So we wrote it for Uno | So we wrote the missing part, and offered it to Uno. Four thousand lines, thirty six commits, and a lot of good review from the Uno team, who also tried it with a real screen reader. It was merged in November. |
| 1:25 | The way of a name | Now the name you give a button in the markup travels. From Uno, to the accessibility bus of the desktop, and to anyone who listens. A screen reader listens there. So do we. |
| 1:38 | Telekinesis listens | We listen with Telekinesis, an engine we made before this project. It reads the tree, finds a button by its name, and presses it. In any app that describes itself, not only in ours. |
| 1:51 | The tree, live | And here is that tree, live. Open a message, and the new lines light up. This is everything an agent gets. No screenshots. |
| 2:00 | Medium says what is dangerous | The last piece is called Medium. It is a small file beside the app, that says which button is dangerous. That is how the engine knows that Confirm needs a person. |
| 2:10 | The end | So nothing here is a big invention. Uno, the accessibility tree, a small model, and an engine that we already had. We only put them together. Build it once with Uno. Everyone can use it. |
