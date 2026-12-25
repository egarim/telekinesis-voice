# From 6 of 11 to 35 of 35: making an existing app usable by everyone

*Practical article. About 900 words. Pictures: `docs/media/chefs-before.png`, `docs/media/chefs-after.png`,
`docs/media/names.webp`.*

Our own app was easy to make accessible. We wrote it days ago. The interesting question is what to do with the app you
already have, with five hundred controls and no time.

We took one we did not write: Uno Chefs, the open source recipe app from the Uno team. It is a good app with good code.
That is why it is a fair test.

## 1. Look

```text
$ telekinesis check --app Chefs
Chefs: 6 of 11 controls have a name. 5 errors, 24 warnings.
  error   no-name            push button
  error   no-name            toggle button near "Avocado Toast"
  warning picture-no-name    picture near "Fresh Salad Thaid"
  warning card-not-a-control 4 x cards near "Avocado Toast, Fresh Salad Thaid, …"
```

Read the last line twice. The recipe cards are the main thing on the page, and they are not controls at all. They react
to a tap, so a mouse can open them. To everything else they are decoration. That is why the count says eleven controls,
on a page full of recipes.

## 2. Find it in the source

A running app shows the page in front of you. The build sees all of them. Our analyzer plugs into an existing project
from the command line, without changing it, and gave 20 warnings with file and line:

```text
Views/FavoriteRecipesPage.xaml(190,6): warning ACCESS001: AppBarButton has no accessible name:
nobody can ask for it by name; it looks like "Profile"
```

The suggestion is a guess from the navigation target. Often it is right. A person should still read it.

Why does it not simply write the fix? A C# source generator can only add C# files. It cannot rewrite your XAML, and we
think it should not try: these are words that people will hear, so they belong in your code, in a change you review.

## 3. Repair

For an icon button it is one line:

```diff
- <AppBarButton uen:Navigation.Request="!Profile">
+ <AppBarButton uen:Navigation.Request="!Profile"
+               AutomationProperties.Name="Profile">
```

For a card, make the root of the template a real button. A style without decoration keeps the look, and the navigation
moves from the list to the button:

```diff
  <DataTemplate x:Key="HomeLargeItemTemplate">
+   <Button Style="{StaticResource CardButtonStyle}"
+           AutomationProperties.Name="{Binding Name}"
+           uen:Navigation.Request="RecipeDetails"
+           uen:Navigation.Data="{Binding}">
```

Inside a repeated item, put the item in the name. "Favorite: Avocado Toast" is useful. Ten times "Favorite" is not.

We wrote these steps down as a skill for coding agents, `usable-by-everyone`, so you can ask one to do the boring part.

## 4. Prove it

A clean build does not show that a card still opens. So press it, by name:

```text
$ telekinesis invoke "Button:Hasselback Potatoes" --app Chefs --enable-actions
$ telekinesis check --app Chefs
Chefs: 35 of 35 controls have a name. 0 errors, 4 warnings.
```

The build went from 20 warnings to none. We opened a recipe, a category, a cookbook, a profile, the reviews and the
search this way. The home page looks the same as before.

## What is left

Four recipes appear twice on the home page with the same name, so asking for one is a guess. One recipe picture still has
no name. And we did not go through it with the Tab key or with a real screen reader yet. "35 of 35" says that everything
has a name. Whether they are good names is a question for people.

## If the app is new, start with the check

An old app needs a repair. A new one needs a rule. We made a small bakery app the usual way: a search icon, a cart icon,
and a "+" on every bread. Then we added the check, as a package:

```bash
dotnet add package Telekinesis.AccessCheck --prerelease   # once it is on NuGet; until then see examples/README.md
dotnet build
```

Three warnings. On the running page that was 8 buttons, and 8 without a name, because the "+" repeats. With one attribute
each, an agent can order a croissant by name. Then we turned the warning into an error, so the next button without a name
stops the build:

```xml
<WarningsAsErrors>$(WarningsAsErrors);ACCESS001;ACCESS002</WarningsAsErrors>
```

The bakery is in [`examples`](../../examples/README.md).

## Do it to your app

1. `telekinesis check --app "Your app"` on your most used page.
2. Fix the red ones. It is mostly one attribute.
3. Press them by name.
4. Turn the build warning on, so it stays fixed.

Start with one page. At the end, a screen reader, a voice and an agent can all use the same page. You only
built it once.
