namespace BioLab;

internal class Application : IDisposable
{
    private static readonly string[] MenuItems =
    {
        "Показати всі віруси (прямий порядок)",
        "Показати всі віруси (зворотний порядок)",
        "Показати вірус за номером",
        "Показати за кількістю тих, хто вижив",
        "Фільтр за ознаками",
        "Додати вірус",
        "Видалити вірус",
        "Змінити параметри вірусу",
        "Про автора",
        "Вихід"
    };

    private readonly VirusList _list = new();
    private bool _isRunning;
    private int _menuIndex;

    public Application()
    {
        UI.Init();
        Console.CursorVisible = false;
    }

    // ---------- життєвий цикл ----------
    private void Initialize()
    {
        Console.Clear();
        UI.Title("БІОЛАБОРАТОРІЯ");
        Console.WriteLine();

        string path = Path.Combine(AppContext.BaseDirectory, "Source/Spreads.txt");
        if (!Virus.LoadSpreads(path))
            UI.Warn("Файл Spreads.txt не знайдено або він порожній — використано стандартні способи поширення.");

        Virus.SetPopulation(UI.ReadLong(
            $"Населення (1 – {UI.Num(Virus.MaxPopulation)}): ", 1, Virus.MaxPopulation));

        int n = UI.ReadInt($"Початкова кількість вірусів (0 – {VirusList.MaxSize}): ", 0, VirusList.MaxSize);
        for (int i = 0; i < n; i++) _list.Add(new Virus());

        _isRunning = true;
    }

    private void Update()
    {
        switch (Console.ReadKey(true).Key)
        {
            case ConsoleKey.UpArrow:
                _menuIndex = (_menuIndex - 1 + MenuItems.Length) % MenuItems.Length;
                break;
            case ConsoleKey.DownArrow:
                _menuIndex = (_menuIndex + 1) % MenuItems.Length;
                break;
            case ConsoleKey.Enter:
                Execute(_menuIndex);
                break;
            case ConsoleKey.Escape:
                if (UI.Confirm("Вийти з програми?")) _isRunning = false;
                break;
        }
    }

    private void Render()
    {
        UI.DrawMenu("БІОЛАБОРАТОРІЯ", MenuItems, _menuIndex,
            $"Вірусів: {Virus.Count}/{VirusList.MaxSize}   Населення: {UI.Num(Virus.Population)}");
    }

    private void Quit()
    {
        _list.Clear();
        Console.Clear();
        UI.Ok("Роботу завершено. До побачення!");
    }

    public void run()
    {
        Initialize();

        while (_isRunning)
        {
            Render();
            Update();
        }

        Quit();
    }

    public void Dispose()
    {
        Console.CursorVisible = true;
        Console.ResetColor();
    }

    // ---------- дії меню ----------
    private void Execute(int index)
    {
        if (index == 9)   // Вихід
        {
            if (UI.Confirm("Вийти з програми?")) _isRunning = false;
            return;
        }

        Console.Clear();
        try
        {
            switch (index)
            {
                case 0: ShowAll(reverse: false); break;
                case 1: ShowAll(reverse: true); break;
                case 2: ShowOne(); break;
                case 3: ShowSorted(); break;
                case 4: Filter(); break;
                case 5: Add(); break;
                case 6: Remove(); break;
                case 7: Edit(); break;
                case 8: About(); break;
            }
        }
        catch (ArgumentException ex) { UI.Error(ex.Message); }
        catch (InvalidOperationException ex) { UI.Error(ex.Message); }

        UI.Pause();
    }

    private void ShowAll(bool reverse)
    {
        UI.Title(reverse ? "Усі віруси (зворотний порядок)" : "Усі віруси (прямий порядок)");
        Console.WriteLine();
        UI.Table(reverse ? _list.Backward() : _list.Forward());
    }

    private void ShowSorted()
    {
        UI.Title("Віруси за кількістю тих, хто вижив");
        Console.WriteLine();
        UI.Table(_list.SortedBySurvivors());
    }

    /// <summary>Питає номер вірусу; повертає його позицію у списку або null.</summary>
    private int? AskVirusIndex()
    {
        if (_list.Count == 0)
        {
            UI.Warn("Список порожній.");
            return null;
        }

        UI.Info("Доступні номери: " + string.Join(", ", _list.Select(v => v.Id)));
        int id = UI.ReadInt("Номер вірусу: ", 1, int.MaxValue);
        int index = _list.IndexOf(id);
        if (index < 0)
        {
            UI.Error($"Вірусу з номером {id} немає в списку.");
            return null;
        }
        return index;
    }

    private void ShowOne()
    {
        UI.Title("Вірус за номером");
        Console.WriteLine();
        if (AskVirusIndex() is not int index) return;
        Console.WriteLine();
        _list[index].Print();
    }

    private void Filter()
    {
        string[] names = { "Заразність", "Смертність", "Повторне зараження", "Тривалість хвороби" };
        int c = UI.Choose("Фільтр: за якою ознакою?", names);
        if (c < 0) { UI.Warn("Скасовано."); return; }

        (int min, int max, Func<Virus, int> sel) = c switch
        {
            0 => (Virus.MinInfect, Virus.MaxInfect, (Func<Virus, int>)(v => v.Infect)),
            1 => (Virus.MinPercent, Virus.MaxPercent, (Func<Virus, int>)(v => v.Mortality)),
            2 => (Virus.MinPercent, Virus.MaxPercent, (Func<Virus, int>)(v => v.Reinfect)),
            _ => (Virus.MinDuration, Virus.MaxDuration, (Func<Virus, int>)(v => v.Duration)),
        };

        UI.Title("Фільтр: " + names[c]);
        Console.WriteLine();
        int from = UI.ReadInt($"Від ({min}–{max}): ", min, max);
        int to = UI.ReadInt($"До ({from}–{max}): ", from, max);
        Console.WriteLine();
        UI.Table(_list.Filter(v => sel(v) >= from && sel(v) <= to));
    }

    private void Add()
    {
        if (_list.Count >= VirusList.MaxSize)
        {
            UI.Warn($"Досягнуто максимуму: {VirusList.MaxSize} вірусів.");
            return;
        }

        int mode = UI.Choose("Додавання вірусу",
            new[] { "Випадкові параметри", "Ввести параметри вручну" });
        if (mode < 0) { UI.Warn("Скасовано."); return; }

        Virus virus;
        if (mode == 0)
        {
            virus = new Virus();
        }
        else
        {
            int s = UI.Choose("Спосіб поширення", Virus.Spreads);
            if (s < 0) { UI.Warn("Скасовано."); return; }

            UI.Title("Ручне введення (Enter — згенерувати випадково)");
            Console.WriteLine();
            int? infect = UI.ReadOptionalInt($"Заразність {Virus.MinInfect}–{Virus.MaxInfect}: ", Virus.MinInfect, Virus.MaxInfect);
            int? mort = UI.ReadOptionalInt("Смертність 0–100: ", 0, 100);
            int? reinf = UI.ReadOptionalInt("Повторне зараження 0–100: ", 0, 100);
            int? dur = UI.ReadOptionalInt($"Тривалість хвороби {Virus.MinDuration}–{Virus.MaxDuration}: ", Virus.MinDuration, Virus.MaxDuration);

            virus = new Virus(Virus.Spreads[s], infect, mort, reinf, dur);
        }

        _list.Add(virus);
        Console.WriteLine();
        UI.Ok("Вірус додано.");
        virus.Print();
    }

    private void Remove()
    {
        UI.Title("Видалення вірусу");
        Console.WriteLine();
        if (AskVirusIndex() is not int index) return;

        Virus v = _list[index];
        if (!UI.Confirm($"Видалити вірус #{v.Id} ({v.Name})?"))
        {
            Console.Clear();
            UI.Warn("Скасовано.");
            return;
        }

        _list.RemoveAt(index);
        Console.Clear();
        UI.Ok($"Вірус #{v.Id} ({v.Name}) видалено.");
    }

    private void Edit()
    {
        UI.Title("Зміна параметрів вірусу");
        Console.WriteLine();
        if (AskVirusIndex() is not int index) return;

        Virus v = _list[index];
        string[] fields =
        {
            "Спосіб поширення", "Заразність", "Смертність",
            "Повторне зараження", "Тривалість хвороби"
        };
        int f = UI.Choose($"Вірус #{v.Id} {v.Name}: що змінити?", fields);
        if (f < 0) { Console.Clear(); UI.Warn("Скасовано."); return; }

        Console.Clear();
        UI.Title($"Вірус #{v.Id} {v.Name}: {fields[f].ToLower()}");
        Console.WriteLine();

        switch (f)
        {
            case 0:
                {
                    int s = UI.Choose("Новий спосіб поширення", Virus.Spreads);
                    if (s < 0) { Console.Clear(); UI.Warn("Скасовано."); return; }
                    v.SetSpread(Virus.Spreads[s]);
                    break;
                }
            case 1: v.SetInfect(UI.ReadInt("Нова заразність (50–100): ", Virus.MinInfect, Virus.MaxInfect)); break;
            case 2: v.SetMortality(UI.ReadInt("Нова смертність (0–100): ", 0, 100)); break;
            case 3: v.SetReinfect(UI.ReadInt("Нова імовірність повторного зараження (0–100): ", 0, 100)); break;
            case 4: v.SetDuration(UI.ReadInt("Нова тривалість хвороби (5–14): ", Virus.MinDuration, Virus.MaxDuration)); break;
        }

        Console.Clear();
        UI.Ok("Збережено, залежні дані перераховано.");
        Console.WriteLine();
        v.Print();
    }

    private static void About()
    {
        UI.Title("Про автора");
        Console.WriteLine();
        UI.Field("Автор", "ПІБ студента");
        UI.Field("Група", "XX-00");
        UI.Field("Робота", "Курсова робота, варіант №42");
        UI.Field("Тема", "Список «Біолабораторія»");
        UI.Field("Мова", "C# (.NET 8)");
    }
}