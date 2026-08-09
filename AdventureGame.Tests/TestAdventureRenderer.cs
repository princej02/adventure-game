namespace AdventureGame.Tests;

public class TestAdventureRenderer : IAdventureRenderer
{
  public void Render(StoryNode node)
  {
    // No Action needed
  }

  public Choice GetChoice(StoryNode node)
  {
    return node.Choices.First();
  }

  public void RenderChoiceAction(Choice choice)
  {
    
  }
}