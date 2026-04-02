using Spectre.Console;

namespace GDLauncherSync.ConsoleUi;

public sealed class ConsoleMenu
{
    public string? Select(string title, IReadOnlyList<string> items)
    {
        return Select(title, items, static item => item);
    }

    public T? Select<T>(
        string title,
        IReadOnlyList<T> items,
        Func<T, string> formatter)
    {
        if (items.Count == 0)
        {
            return default;
        }

        var selectedIndex = 0;
        var typedDigits = string.Empty;

        while (true)
        {
            Render(title, items, formatter, selectedIndex, typedDigits);
            var key = Console.ReadKey(intercept: true);

            if (key.Key == ConsoleKey.UpArrow)
            {
                typedDigits = string.Empty;
                selectedIndex = selectedIndex == 0 ? items.Count - 1 : selectedIndex - 1;
                continue;
            }

            if (key.Key == ConsoleKey.DownArrow)
            {
                typedDigits = string.Empty;
                selectedIndex = selectedIndex == items.Count - 1 ? 0 : selectedIndex + 1;
                continue;
            }

            if (key.Key == ConsoleKey.Enter)
            {
                if (TryParseSelection(typedDigits, items.Count, out var typedIndex))
                {
                    return items[typedIndex];
                }

                return items[selectedIndex];
            }

            if (key.Key == ConsoleKey.Escape)
            {
                AnsiConsole.Clear();
                return default;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (typedDigits.Length > 0)
                {
                    typedDigits = typedDigits[..^1];
                }

                continue;
            }

            if (!char.IsDigit(key.KeyChar) || key.KeyChar == '0')
            {
                continue;
            }

            typedDigits += key.KeyChar;
            if (!CanStillMatchSelection(typedDigits, items.Count))
            {
                typedDigits = key.KeyChar.ToString();
            }

            if (ShouldCommitSelection(typedDigits, items.Count, out var selectedByNumber))
            {
                return items[selectedByNumber];
            }
        }
    }

    public void WaitForAnyKey(string message = "Press any key to continue...")
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(message)}[/]");
        Console.ReadKey(intercept: true);
    }

    private static void Render<T>(
        string title,
        IReadOnlyList<T> items,
        Func<T, string> formatter,
        int selectedIndex,
        string typedDigits)
    {
        AnsiConsole.Clear();
        AnsiConsole.MarkupLine($"[cyan]{Markup.Escape(title)}[/]");
        AnsiConsole.WriteLine();

        for (var index = 0; index < items.Count; index++)
        {
            var label = Markup.Escape(formatter(items[index]));
            if (index == selectedIndex)
            {
                AnsiConsole.MarkupLine($"> [black on green]{index + 1,2}. {label}[/]");
                continue;
            }

            AnsiConsole.MarkupLine($"  [grey]{index + 1,2}.[/] {label}");
        }

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[grey]Use Up/Down to move, Enter to select, Esc to go back.[/]");
        AnsiConsole.MarkupLine("[grey]Type the item number to select it directly.[/]");

        if (!string.IsNullOrWhiteSpace(typedDigits))
        {
            AnsiConsole.MarkupLine($"[grey]Typed number: {Markup.Escape(typedDigits)}[/]");
        }
    }

    private static bool TryParseSelection(string typedDigits, int itemCount, out int selectedIndex)
    {
        if (int.TryParse(typedDigits, out var numericValue) && numericValue >= 1 && numericValue <= itemCount)
        {
            selectedIndex = numericValue - 1;
            return true;
        }

        selectedIndex = -1;
        return false;
    }

    private static bool CanStillMatchSelection(string typedDigits, int itemCount)
    {
        return Enumerable.Range(1, itemCount)
            .Any(itemNumber => itemNumber.ToString().StartsWith(typedDigits, StringComparison.Ordinal));
    }

    private static bool ShouldCommitSelection(string typedDigits, int itemCount, out int selectedIndex)
    {
        if (!TryParseSelection(typedDigits, itemCount, out selectedIndex))
        {
            return false;
        }

        var typedNumber = selectedIndex + 1;
        var hasLongerMatch = Enumerable.Range(1, itemCount)
            .Any(itemNumber =>
                itemNumber != typedNumber &&
                itemNumber.ToString().StartsWith(typedDigits, StringComparison.Ordinal));

        return !hasLongerMatch;
    }
}
