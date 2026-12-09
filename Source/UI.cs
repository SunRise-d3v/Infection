namespace BioLab;

/// <summary>Оформлення консолі: рамки, кольори, меню на стрілках, безпечне введення.</summary>
internal static class UI
{
    private const ConsoleColor Border = ConsoleColor.DarkGray;
    private const ConsoleColor Accent = ConsoleColor.Cyan;

    public static void Init()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Console.Title = "Біолабораторія";
    }

    public static string Num(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

    // ---------- повідомлення ----------
    private static void Say(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }

    public static void Error(string text) => Say("✖ " + text, ConsoleColor.Red);
    public static void Warn(string text) => Say("! " + text, ConsoleColor.Yellow);
    public static void Ok(string text) => Say("✔ " + text, ConsoleColor.Green);
    public static void Info(string text) => Say(text, ConsoleColor.Gray);

    public static void Pause()
    {
        Console.WriteLine();
        Say("Натисніть будь-яку клавішу, щоб продовжити...", ConsoleColor.DarkGray);
        Console.ReadKey(true);
    }

    public static void Title(string text)
    {
        int w = Math.Max(text.Length + 10, 46);
        int left = (w - text.Length) / 2;
        Console.ForegroundColor = Accent;
        Console.WriteLine("╔" + new string('═', w) + "╗");
        Console.WriteLine("║" + new string(' ', left) + text + new string(' ', w - left - text.Length) + "║");
        Console.WriteLine("╚" + new string('═', w) + "╝");
        Console.ResetColor();
    }

    public static void Field(string label, string value)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write($"  {label,-24}");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine(value);
        Console.ResetColor();
    }

    // ---------- меню на стрілках ----------
    public static void DrawMenu(string title, IReadOnlyList<string> options, int current, string? footer = null)
    {
        Console.Clear();
        Title(title);
        Console.WriteLine();

        for (int i = 0; i < options.Count; i++)
        {
            if (i == current)
            {
                Console.BackgroundColor = ConsoleColor.Cyan;
                Console.ForegroundColor = ConsoleColor.Black;
                Console.Write($"  ► {options[i],-44}");
                Console.ResetColor();
                Console.WriteLine();
            }
            else
            {
                Console.WriteLine($"    {options[i]}");
            }
        }

        Console.WriteLine();
        if (footer != null) Say("  " + footer, ConsoleColor.DarkGray);
        Say("  ↑/↓ — вибір   Enter — підтвердити   Esc — назад", ConsoleColor.DarkGray);
    }

    /// <returns>індекс вибраного пункту або -1 при Esc</returns>
    public static int Choose(string title, IReadOnlyList<string> options, int start = 0)
    {
        int cur = start;
        while (true)
        {
            DrawMenu(title, options, cur);
            switch (Console.ReadKey(true).Key)
            {
                case ConsoleKey.UpArrow: cur = (cur - 1 + options.Count) % options.Count; break;
                case ConsoleKey.DownArrow: cur = (cur + 1) % options.Count; break;
                case ConsoleKey.Enter: return cur;
                case ConsoleKey.Escape: return -1;
            }
        }
    }

    public static bool Confirm(string question) =>
        Choose(question, new[] { "Так", "Ні" }, 1) == 0;

    // ---------- безпечне введення ----------
    private static string? ReadLine(string prompt)
    {
        Console.ForegroundColor = Accent;
        Console.Write(prompt);
        Console.ResetColor();
        Console.CursorVisible = true;
        string? s = Console.ReadLine();
        Console.CursorVisible = false;
        if (s == null) Environment.Exit(0);   // кінець введення (Ctrl+Z / Ctrl+D)
        return s.Trim();
    }

    public static long ReadLong(string prompt, long min, long max)
    {
        while (true)
        {
            string s = ReadLine(prompt)!.Replace(" ", "").Replace("_", "");
            if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long v))
            {
                if (v >= min && v <= max) return v;
                Error($"Число має бути від {Num(min)} до {Num(max)}.");
            }
            else Error("Це не число. Спробуйте ще раз.");
        }
    }

    public static int ReadInt(string prompt, int min, int max) => (int)ReadLong(prompt, min, max);

    /// <returns>null, якщо користувач просто натиснув Enter</returns>
    public static int? ReadOptionalInt(string prompt, int min, int max)
    {
        while (true)
        {
            string s = ReadLine(prompt)!;
            if (s.Length == 0) return null;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
            {
                if (v >= min && v <= max) return v;
                Error($"Число має бути від {min} до {max}.");
            }
            else Error("Це не число. Спробуйте ще раз (або Enter).");
        }
    }

    // ---------- таблиця вірусів ----------
    private static readonly int[] Widths = { 5, 7, 22, 7, 7, 7, 5, 9, 15 };
    private static readonly string[] Headers =
        { "№", "Назва", "Поширення", "Зараж.%", "Смерт.%", "Повт.%", "Днів", "Пандемія", "Вижили" };
    private static readonly bool[] LeftAlign =
        { false, true, true, false, false, false, false, false, false };

    private static void HLine(char left, char mid, char right)
    {
        Console.ForegroundColor = Border;
        Console.WriteLine(left + string.Join(mid, Widths.Select(w => new string('─', w + 2))) + right);
        Console.ResetColor();
    }

    private static string Fit(string s, int width) =>
        s.Length <= width ? s : s[..(width - 1)] + "…";

    private static void Row(string[] cells, ConsoleColor?[] colors)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            Console.ForegroundColor = Border;
            Console.Write("│");
            Console.ForegroundColor = colors[i] ?? ConsoleColor.Gray;
            string t = Fit(cells[i], Widths[i]);
            Console.Write(" " + (LeftAlign[i] ? t.PadRight(Widths[i]) : t.PadLeft(Widths[i])) + " ");
        }
        Console.ForegroundColor = Border;
        Console.WriteLine("│");
        Console.ResetColor();
    }

    public static void Table(IEnumerable<Virus> viruses)
    {
        var list = viruses.ToList();
        if (list.Count == 0)
        {
            Warn("Нічого показувати: підходящих вірусів немає.");
            return;
        }

        HLine('┌', '┬', '┐');
        Row(Headers, Enumerable.Repeat<ConsoleColor?>(Accent, Headers.Length).ToArray());
        HLine('├', '┼', '┤');

        foreach (var v in list)
        {
            var cells = new[]
            {
                "#" + v.Id, v.Name, v.Spread, v.Infect.ToString(), v.Mortality.ToString(),
                v.Reinfect.ToString(), v.Duration.ToString(), v.PandemicDays.ToString(), Num(v.Survivors)
            };
            var colors = new ConsoleColor?[]
            {
                ConsoleColor.White, ConsoleColor.White, null, null,
                v.Mortality >= 70 ? ConsoleColor.Red : v.Mortality >= 40 ? ConsoleColor.Yellow : ConsoleColor.Green,
                v.Reinfect >= 50 ? ConsoleColor.Red : v.Reinfect >= 25 ? ConsoleColor.Yellow : ConsoleColor.Green,
                null, null, ConsoleColor.White
            };
            Row(cells, colors);
        }

        HLine('└', '┴', '┘');
        Info($"Показано вірусів: {list.Count}   |   Населення: {Num(Virus.Population)}");
    }
}