
using AdventureGame;
using AdventureGame.Renderers;
using AdventureGame.Stories;
using Spectre.Console;

try
{
  // Use rich encoding for Spectre.Console output to allow for bold and italic styling
  Console.OutputEncoding = System.Text.Encoding.UTF8;

  Adventure adventure = SampleAdventure.BuildAdventure();
  var renderer = new SpectreConsoleAdventureRenderer();
  adventure.Run(renderer);
} 
catch (Exception ex)
{
  AnsiConsole.WriteException(ex, ExceptionFormats.ShortenEverything);
  throw;
}