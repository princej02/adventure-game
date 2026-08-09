using AdventureGame;
using AdventureGame.Builder;
using AdventureGame.Stories;

namespace AdventureGame.Tests;

public class ChoiceTests
{
  [Fact]
  public void MakingAChoiceShouldAdvanceTheStory()
  {
    // Arrange
    Adventure story = SampleAdventure.BuildAdventure();
    StoryNode startNode = story.CurrentNode!;
    Choice firstChoice = startNode.Choices.First();
    TestAdventureRenderer renderer = new();

    // Act
    firstChoice.Execute(story, renderer);

    // Assert
    Assert.NotEqual(startNode, story.CurrentNode);
  }
}