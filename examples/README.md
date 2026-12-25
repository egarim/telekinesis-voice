# Bakery: names in a new Uno app

A small Uno app with a naming check in its build. It is the app of the film "Names, please".

```
dotnet add package Telekinesis.AccessCheck --prerelease
dotnet build
```

The check found three buttons that show only an icon: search, cart, and the "+" on each bread. The repair is one attribute
each. The "+" also says what it adds: six buttons called "Add" would leave a listener guessing.

```xml
<Button Click="OnCart" … AutomationProperties.Name="Cart">
<Button Click="OnAdd" … AutomationProperties.Name="{x:Bind AddName}">   <!-- "Add Croissant" -->
```

`Bakery.csproj` turns ACCESS001 and ACCESS002 into errors, so the next nameless button stops the build.

Until the package is on NuGet, make it with `scripts/pack-access-check.sh` in a checkout of
[telekinesis](https://github.com/egarim/telekinesis) beside this repository; `bakery/nuget.config` points there.

The bread pictures are drawn with [Noto Emoji](https://github.com/googlefonts/noto-emoji) by Google.

Licence of the examples: [Apache-2.0](LICENSE). Copy from them freely.
