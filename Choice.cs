using AdventureGame.Renderers;

namespace AdventureGame;
public record Choice(string Text)
{
  public string[] WhenChosen { get; init; } = [];
  public required string NextNodeId { get; init; }

  public void Execute(Adventure adv, IAdventureRenderer renderer)
  {
    renderer.RenderChoiceAction(this);
    if (string.IsNullOrWhiteSpace(NextNodeId))
    {
      adv.CurrentNode = null;
    } else
    {
      adv.CurrentNode = adv.GetNode(NextNodeId);
    }
  }
}