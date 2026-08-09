# AdventureGame

A console-based "choose your own adventure" engine written in C#. This README documents how the project is organized, why it's structured that way, and how the pieces fit together — mainly so the architecture is easy to hold in your head, not just the syntax.

## TL;DR: how it flows

```
Program.cs
   │
   ├── builds a story (Stories/SampleAdventure.cs)
   │       → produces an Adventure (a graph of StoryNode + Choice)
   │
   ├── picks a renderer (Renderers/SpectreConsoleAdventureRenderer.cs)
   │       → implements IAdventureRenderer
   │
   └── adventure.Run(renderer)
           → Adventure owns the loop: render node → get choice → move to next node → repeat
```

The core idea: **the story data knows nothing about how it's displayed**, and **the display code knows nothing about story content**. `Adventure` sits in the middle and only knows how to walk a graph.

## Project layout

```
AdventureGame.csproj          the game itself (exe)
AdventureGame.Tests/          xUnit test project, references the game project

Program.cs                    composition root — wires everything together, runs it

StoryNode.cs                  domain model: a single "page" of the story
Choice.cs                     domain model: one option a player can pick
Adventure.cs                  domain model + engine: holds all nodes, runs the game loop

IAdventureRenderer.cs         the contract between engine and presentation
Renderers/
  ConsoleAdventureRenderer.cs         renders with plain System.Console (no dependencies)
  SpectreConsoleAdventureRenderer.cs  renders with the Spectre.Console package (currently used by Program.cs)

Builder/
  AdventureBuilder.cs         fluent API for constructing an Adventure
  NodeBuilder.cs               "        "        "  for constructing a StoryNode
  ChoiceBuilder.cs             "        "        "  for constructing a Choice

Stories/
  SimplePrototype.cs          the "before" — a throwaway, hardcoded version of the game
  SampleAdventure.cs          the "after" — same story, built two ways (see below)
```

## The domain model

Three plain classes describe a story, independent of how it's played or displayed:

- **`StoryNode`** — an id, some text (lines to display), and zero or more `Choice`s. A node with no choices is an ending.
- **`Choice`** — text shown to the player, lines to show *when chosen* (`WhenChosen`), and the id of the node it leads to (`NextNodeId`).
- **`Adventure`** — holds every `StoryNode` in an `ImmutableDictionary<string, StoryNode>` keyed by id, tracks `CurrentNode`, and exposes `GetNode(id)` to resolve a `Choice.NextNodeId` into the next node.

This is a plain **graph**: nodes are vertices, choices are directed edges. `Adventure` doesn't store a tree or a list — it stores a dictionary and follows `NextNodeId` references, so the "story" can branch, loop back on itself, or converge multiple paths into one node. `ChoiceBuilder.ThatLeadsToStart()` is a good example — it deliberately creates a cycle back to `Adventure.StartNodeId`.

Why `ImmutableDictionary`? Once built, a story shouldn't be mutated mid-game — only `CurrentNode` changes as you play, everything else is fixed. That intent is enforced by the type, not just a comment.

## The engine loop (`Adventure.Run`)

```csharp
while (CurrentNode is not null)
{
  renderer.Render(CurrentNode);
  if (CurrentNode.Choices.Length == 0)
    CurrentNode = null;              // no choices = ending, stop
  else
  {
    Choice choice = renderer.GetChoice(CurrentNode);
    choice.Execute(this, renderer);  // moves CurrentNode forward
  }
}
```

This is the entire game: render the current node, ask the renderer for a choice, execute it, repeat until you hit a node with no choices. `Choice.Execute` is what actually advances `adv.CurrentNode`, so the "move to the next page" logic lives on `Choice`, not on `Adventure` — each choice knows how to apply itself.

## The renderer boundary — Strategy pattern

`IAdventureRenderer` is the seam between game logic and presentation:

```csharp
public interface IAdventureRenderer
{
  void Render(StoryNode node);       // show the node's text
  Choice GetChoice(StoryNode node);  // ask the player to pick one, return it
  void RenderChoiceAction(Choice choice); // show what happens after picking
}
```

`Adventure` only ever talks to this interface — it never knows whether it's printing to a plain console, Spectre.Console, a GUI, or (as in the tests) nothing at all. This is the **Strategy pattern**: the algorithm (`Adventure.Run`'s loop) is fixed, but the behavior it delegates to (how to render, how to get input) is swappable.

Three implementations exist, each showing a different reason to implement the interface:

| Implementation | Where | Purpose |
|---|---|---|
| `ConsoleAdventureRenderer` | `Renderers/` | Renders using the plain BCL `System.Console` (`Console.WriteLine`/`ReadLine`, numbered-list input). No third-party dependency — this is the "just the .NET standard library" option. |
| `SpectreConsoleAdventureRenderer` | `Renderers/` | Renders using the [Spectre.Console](https://spectreconsole.net/) package — an arrow-key `SelectionPrompt` menu instead of typed numbers, plus markup (`[bold]`, `[yellow]`, etc.) for color/style. This is what `Program.cs` currently runs. |
| `TestAdventureRenderer` | `AdventureGame.Tests/` | A no-op renderer that auto-picks the first choice. Exists purely so tests can drive `Adventure`/`Choice` without touching the real console — a **test double** (fake), not a mock. |

`ConsoleAdventureRenderer` and `SpectreConsoleAdventureRenderer` are two complete, independent implementations of the same contract — one dependency-free, one richer via a NuGet package — and `IAdventureRenderer` is exactly what makes that swap possible. `Adventure` and `Choice` only ever depend on the interface, never on a concrete renderer, so switching which one `Program.cs` instantiates is a one-line change, and testing `Choice.Execute` doesn't require a real console at all. That's Dependency Inversion in practice, and also why this is a textbook use of the **Strategy pattern**: same algorithm (`Adventure.Run`'s loop), swappable rendering/input behavior.

## Two ways to build a story — object initializers vs. Builder pattern

`Stories/SampleAdventure.cs` builds the *exact same* three-node story twice, to show two different construction styles:

**1. `BuildAdventure()` — direct object construction**

```csharp
StoryNode start = new("Start")
{
  Text = [ ... ],
  Choices = [
    new Choice("Turn it on") { WhenChosen = [...], NextNodeId = stranded.Id },
    ...
  ]
};
Adventure adventure = new([start, stranded, destroy]);
```

Straightforward, but every node has to reference the *id* of every node it points to as a raw string (`stranded.Id`, `destroy.Id`), and there's no validation — a typo in a `NextNodeId` would only surface as a `KeyNotFoundException` at runtime, when a player actually reaches that choice.

**2. `BuildMinimalAdventureUsingBuilder()` — the Builder pattern**

```csharp
Adventure adventure = new AdventureBuilder()
  .WithStartNode(n =>
  {
    n.HasText("Your time machine is ready to go.", "Do you dare turn it on?");
    n.HasChoice("Turn it on")
      .WithText("You are now adrift in space...")
      .ThatLeadsTo("Stranded");
    ...
  })
  .WithNode("Stranded", n => n.HasText(...))
  .Build();
```

`AdventureBuilder` → `NodeBuilder` → `ChoiceBuilder` form a chain of fluent builders, one per level of the object graph. `Action<NodeBuilder> configure` is the key trick: instead of returning a builder and hoping the caller calls `.Build()` correctly, `WithNode` hands you a builder inside a callback and builds it for you afterward. That's what gives you the nested, readable block structure above instead of a flat chain of `.AddNode().AddChoice()...` calls.

The real payoff is `AdventureBuilder.Validate()`, called from `Build()`:
- every node must have an id and text (`NodeBuilder.Validate()`)
- every choice must have a target (`ChoiceBuilder.Build()` throws if `ThatLeadsTo` was never called)
- every `NextNodeId` must reference a node that actually exists in the builder — checked *before* the `Adventure` is ever constructed

So instead of finding out about a broken link when a player stumbles into it mid-game, `.Build()` throws immediately, at story-definition time. This is the main architectural argument for the Builder pattern here: it's not just about nicer syntax, it's about moving validation earlier.

Only `Program.cs` decides which of these two to actually run (currently `SampleAdventure.BuildAdventure()`); both exist to compare the two approaches, and both produce a valid `Adventure`.

## `SimplePrototype.cs` — the "before" picture

This is deliberately primitive: a static method with hardcoded `Console.WriteLine`/`ReadLine` calls and an `if`/`else if` chain. It's not used anywhere (`Program.cs` doesn't call it) — it's a snapshot of what the *same two-choice story* looks like with no data model, no renderer abstraction, and no builder. Worth keeping around as a reference point for *why* the rest of the project is structured the way it is: every additional layer (`StoryNode`/`Choice`/`Adventure`, `IAdventureRenderer`, the `Builder/` classes) exists to solve a specific limitation of this version:

| Limitation of `SimplePrototype` | Solved by |
|---|---|
| Story content is hardcoded into control flow — can't add a node without writing more `if/else` | `StoryNode`/`Choice`/`Adventure` (data-driven graph) |
| Directly calls `Console.WriteLine`/`ReadLine` — can't test, can't swap presentation | `IAdventureRenderer` + implementations |
| No structure for defining multiple nodes/choices, no validation | `Builder/` classes |

## Tests

`AdventureGame.Tests` is a standard xUnit project referencing the main `.csproj`. The one existing test (`ChoiceTests.MakingAChoiceShouldAdvanceTheStory`) demonstrates the payoff of the renderer abstraction: it builds a real `Adventure` from `SampleAdventure`, executes the first choice against a `TestAdventureRenderer` (no real console I/O), and asserts `CurrentNode` changed. Because `Choice.Execute` only depends on `IAdventureRenderer`, this works without any console mocking gymnastics.

Run tests with:
```
dotnet test
```

## Running the game

```
dotnet run --project AdventureGame.csproj
```

`Program.cs` is the composition root: it's the one place that decides *which* story (`SampleAdventure.BuildAdventure()`) and *which* renderer (`SpectreConsoleAdventureRenderer`) get plugged into `Adventure.Run`. Everything else in the project is written to not care about that decision.

## Design patterns at a glance

- **Strategy** — `IAdventureRenderer`: swap presentation/input behavior without touching `Adventure`.
- **Builder** — `AdventureBuilder`/`NodeBuilder`/`ChoiceBuilder`: construct a validated object graph step by step, with a `.Build()` step that fails fast on bad data.
- **Composition root** — `Program.cs`: the only place concrete types (`SampleAdventure`, `SpectreConsoleAdventureRenderer`) are chosen and wired together.
- **Test double (fake)** — `TestAdventureRenderer`: a minimal stand-in implementation of `IAdventureRenderer` used only in tests.
- **Immutable domain model** — `ImmutableDictionary` in `Adventure`, `record` for `Choice`: once a story is built, its structure can't be accidentally mutated during play; only `CurrentNode` moves.
