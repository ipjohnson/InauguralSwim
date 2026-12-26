---
layout: home

hero:
  name: InauguralSwim
  tagline: InauguralSwim writes a TypeScript, a Dart and a Java package from a C# library, and each package gives .NET's results.
  image:
    src: /logo.png
    alt: The InauguralSwim logo, a swimmer over water with an eye
  actions:
    - theme: brand
      text: Get started
      link: /guide/getting-started
    - theme: alt
      text: Read the reference
      link: /reference/subset

features:
  - title: A documented subset
    details: It accepts a documented subset of C# and refuses every other construct with its file, its line and a rule, and then writes nothing.
    link: /reference/subset
    linkText: The subset
  - title: Packages each language builds
    details: dotnet build -t:SwimBuild writes each target that swim.json lists as a package of npm and tsc, dart pub, or Maven.
    link: /reference/config
    linkText: swim.json and the command
  - title: Escape hatches
    details: What does not port stays in C#. [Bind], [Native], [DotNetOnly] and [TargetName] bind it, write it by hand, keep it in .NET or rename it.
    link: /reference/escape-hatches
    linkText: The escape hatches
---
