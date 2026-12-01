using CommandLine;

namespace Trizbort.Domain.Application;

public class CommandLineOptions
{
  [Value(0)] public string Executable { get; set; }

  [Value(1)] public string FileName { get; set; }

  [Option('a', "loadlastproject", HelpText = nameof(CommandLineHelp.LoadLastProject), ResourceType = typeof(CommandLineHelp))]
  public bool LoadLastProject { get; set; }

  [Option('m', "automap", HelpText = nameof(CommandLineHelp.Transcript), ResourceType = typeof(CommandLineHelp))]
  public string Transcript { get; set; }

  [Option('q', "quicksave", HelpText = nameof(CommandLineHelp.QuickSave), ResourceType = typeof(CommandLineHelp))]
  public string QuickSave { get; set; }

  [Option('s', "smartsave", HelpText = nameof(CommandLineHelp.SmartSave), ResourceType = typeof(CommandLineHelp))]
  public bool SmartSave { get; set; }

  [Option('n', "name", HelpText = nameof(CommandLineHelp.Name), ResourceType = typeof(CommandLineHelp))]
  public string Name { get; set; }

  [Option('x', "exit", HelpText = nameof(CommandLineHelp.Exit), ResourceType = typeof(CommandLineHelp))]
  public bool Exit { get; set; }

  [Option("inform6", HelpText = nameof(CommandLineHelp.I6), ResourceType = typeof(CommandLineHelp))]
  public string I6 { get; set; }

  [Option("inform7", HelpText = nameof(CommandLineHelp.I7), ResourceType = typeof(CommandLineHelp))]
  public string I7 { get; set; }

  [Option("tads", HelpText = nameof(CommandLineHelp.Tads), ResourceType = typeof(CommandLineHelp))]
  public string Tads { get; set; }

  [Option("alan", HelpText = nameof(CommandLineHelp.Alan), ResourceType = typeof(CommandLineHelp))]
  public string Alan { get; set; }

  [Option("hugo", HelpText = nameof(CommandLineHelp.Hugo), ResourceType = typeof(CommandLineHelp))]
  public string Hugo { get; set; }

  [Option("zil", HelpText = nameof(CommandLineHelp.Zil), ResourceType = typeof(CommandLineHelp))]
  public string Zil { get; set; }

  [Option("quest", HelpText = nameof(CommandLineHelp.Quest), ResourceType = typeof(CommandLineHelp))]
  public string Quest { get; set; }

  [Option("questrooms", HelpText = nameof(CommandLineHelp.QuestRooms), ResourceType = typeof(CommandLineHelp))]
  public string QuestRooms { get; set; }

  [Option("adventuron", HelpText = nameof(CommandLineHelp.Adventuron), ResourceType = typeof(CommandLineHelp))]
  public string Adventuron { get; set; }

  [Option("debug", HelpText = nameof(CommandLineHelp.Debug), ResourceType = typeof(CommandLineHelp))]
  public bool Debug { get; set; }

  [Option("config-dir", HelpText = nameof(CommandLineHelp.ConfigDir), ResourceType = typeof(CommandLineHelp))]
  public string ConfigDir { get; set; }
}

/// <summary>
///   The options' help, in the app's language (the command line parser reads these by name). Core has no text: it asks
///   the app for the words (<see cref="UiText.Words" />).
/// </summary>
public static class CommandLineHelp
{
  public static string LoadLastProject => new UiText("cli.help.loadLastProject").InWords();
  public static string Transcript => new UiText("cli.help.transcript").InWords();
  public static string QuickSave => new UiText("cli.help.quickSave").InWords();
  public static string SmartSave => new UiText("cli.help.smartSave").InWords();
  public static string Name => new UiText("cli.help.name").InWords();
  public static string Exit => new UiText("cli.help.exit").InWords();
  public static string I6 => new UiText("cli.help.i6").InWords();
  public static string I7 => new UiText("cli.help.i7").InWords();
  public static string Tads => new UiText("cli.help.tads").InWords();
  public static string Alan => new UiText("cli.help.alan").InWords();
  public static string Hugo => new UiText("cli.help.hugo").InWords();
  public static string Zil => new UiText("cli.help.zil").InWords();
  public static string Quest => new UiText("cli.help.quest").InWords();
  public static string QuestRooms => new UiText("cli.help.questRooms").InWords();
  public static string Adventuron => new UiText("cli.help.adventuron").InWords();
  public static string Debug => new UiText("cli.help.debug").InWords();
  public static string ConfigDir => new UiText("cli.help.configDir").InWords();
}
