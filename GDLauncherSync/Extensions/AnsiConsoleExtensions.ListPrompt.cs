using Spectre.Console.Rendering;

namespace GDLauncherSync.Extensions;

public static class AnsiConsoleExtensions
{
    extension(AnsiConsole)
    {
        public static T? ListPrompt<T>(string title, IReadOnlyList<T> options)
            where T : notnull
        {
            int selectedIndex = 0;

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[cyan]{Markup.Escape(title)}[/]");
            AnsiConsole.WriteLine();

            bool exit = false;
            AnsiConsole.Live(RenderPrompt(selectedIndex, options))
                .Start(ctx =>
                {
                    while (true)
                    {
                        ctx.UpdateTarget(RenderPrompt(selectedIndex, options));

                        var key = Console.ReadKey(true);

                        switch (key.Key)
                        {
                            case ConsoleKey.UpArrow:
                                selectedIndex = Math.Max(0, selectedIndex - 1);
                                break;
                            case ConsoleKey.DownArrow:
                                selectedIndex = Math.Min(options.Count - 1, selectedIndex + 1);
                                break;
                            case ConsoleKey.Enter:
                                return;
                            case ConsoleKey.Escape:
                                exit = true;
                                return;
                            default:
                                if (char.IsDigit(key.KeyChar))
                                {
                                    int digit = key.KeyChar - '0';
                                    if (digit >= 1 && digit <= options.Count)
                                    {
                                        selectedIndex = digit - 1;
                                        return;
                                    }
                                }
                                break;
                        }
                    }
                });

            if (exit)
                return default;

            AnsiConsole.WriteLine();
            return options[selectedIndex];
        }
    }

    private static Rows RenderPrompt<T>(int selectedIndex, IReadOnlyList<T> choices)
            where T : notnull
    {
        var items = new List<IRenderable>();
        for (var i = 0; i < choices.Count; i++)
        {
            string choiceText = choices[i].ToString() ?? string.Empty;

            if (i == selectedIndex)
                items.Add(new Markup($"> [black on green]{i + 1,2}. {Markup.Escape(choiceText)}[/]"));
            else
                items.Add(new Markup($"  [grey]{i + 1,2}.[/] {Markup.Escape(choiceText)}"));
        }

        items.Add(new Text(string.Empty));
        items.Add(new Markup(@"[grey]Use Up/Down to move, Enter to select, Esc to go back.[/]"));
        items.Add(new Markup("[grey]Type the item number to select it directly.[/]"));

        return new Rows(items);
    }
}
