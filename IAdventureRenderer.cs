namespace AdventureGame;

public interface IAdventureRenderer
{
  void Render(StoryNode node);
  Choice GetChoice(StoryNode node);
  void RenderChoiceAction(Choice choice);
}