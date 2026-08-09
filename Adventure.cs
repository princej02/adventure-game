using System.Collections.Immutable;
using AdventureGame;
using AdventureGame.Renderers;
using Spectre.Console;

namespace AdventureGame;

public class Adventure
{
  public const string StartNodeId = "Start";
  public StoryNode? CurrentNode { get; internal set; }
  private readonly ImmutableDictionary<string, StoryNode> _nodes;
  public StoryNode GetNode(string id) => _nodes[id];

  public Adventure(IEnumerable<StoryNode> nodes, string startNodeId = "Start")
  {
    var comparison = StringComparer.OrdinalIgnoreCase;
    _nodes = nodes.ToImmutableDictionary(n => n.Id, comparison);
    CurrentNode = _nodes[startNodeId];
  }

  public void Run(IAdventureRenderer renderer)
  {
    while (CurrentNode is not null)
    {
      renderer.Render(CurrentNode);
      if (CurrentNode.Choices.Length == 0)
      {
        CurrentNode = null;
      } else
      {
        Choice choice = renderer.GetChoice(CurrentNode);
        choice.Execute(this, renderer);
      }
    }
  }
}