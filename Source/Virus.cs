namespace BioLab;

/// <summary>
/// Вірус. Усі поля приховані (інкапсуляція): зовні їх можна лише читати,
/// а змінювати через методи Set*, які перевіряють значення та перераховують залежні дані.
/// </summary>
internal class Virus
{
    // ---------- статичні дані (спільні для всіх вірусів) ----------
    public const int MinInfect = 50, MaxInfect = 100;
    public const int MinPercent = 0, MaxPercent = 100;
    public const int MinDuration = 5, MaxDuration = 14;
    public const long MaxPopulation = 100_000_000_000;
    private const int MaxPandemicDays = 3650;

    private static readonly Random Rnd = new();
    private static int _count;                 // лічильник екземплярів
    private static int _lastId;                // для автонумерації
    private static long _population = 1_000_000;
    private static List<string> _spreads = new()
    {
        "Повітряно-крапельний", "Контактний", "Через воду"
    };

    public static int Count => _count;
    public static long Population => _population;
    public static IReadOnlyList<string> Spreads => _spreads;

    // ---------- статичні методи ----------
    public static void SetPopulation(long value)
    {
        if (value < 1 || value > MaxPopulation)
            throw new ArgumentException($"Населення має бути від 1 до {UI.Num(MaxPopulation)}.");
        _population = value;
    }

    /// <returns>true, якщо способи поширення зчитано з файлу</returns>
    public static bool LoadSpreads(string path)
    {
        try
        {
            if (!File.Exists(path)) return false;
            var lines = File.ReadAllLines(path)
                            .Select(l => l.Trim())
                            .Where(l => l.Length > 0)
                            .ToList();
            if (lines.Count == 0) return false;
            _spreads = lines;
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    // викликається списком при видаленні екземпляра
    internal static void Release() => _count--;

    private static int Check(int value, int min, int max, string what)
    {
        if (value < min || value > max)
            throw new ArgumentException($"{what}: допустимо від {min} до {max}.");
        return value;
    }

    // ---------- поля екземпляра (лише читання зовні) ----------
    public int Id { get; }
    public string Name { get; }
    public string Spread { get; private set; }
    public int Infect { get; private set; }
    public int Mortality { get; private set; }
    public int Reinfect { get; private set; }
    public int Duration { get; private set; }
    public int PandemicDays { get; private set; }   // обчислюване
    public long Survivors { get; private set; }     // обчислюване

    /// <summary>
    /// Без аргументів: повністю автоматична ініціалізація.
    /// Із аргументами: ручна ініціалізація необчислюваних полів (null = згенерувати).
    /// </summary>
    public Virus(string? spread = null, int? infect = null, int? mortality = null,
                 int? reinfect = null, int? duration = null)
    {
        // спочатку перевірки, щоб невдале створення не збільшило лічильник
        if (spread != null && string.IsNullOrWhiteSpace(spread))
            throw new ArgumentException("Спосіб поширення не може бути порожнім.");

        Spread = spread?.Trim() ?? _spreads[Rnd.Next(_spreads.Count)];

        Infect = infect is { } i
            ? Check(i, MinInfect, MaxInfect, "Заразність")
            : Rnd.Next(MinInfect, MaxInfect + 1);

        // sqrt зміщує розподіл до 1 -> високий відсоток імовірніший
        Mortality = mortality is { } m
            ? Check(m, MinPercent, MaxPercent, "Смертність")
            : (int)Math.Round(100 * Math.Sqrt(Rnd.NextDouble()));

        // добуток двох випадкових зміщує до 0 -> низький відсоток імовірніший
        Reinfect = reinfect is { } r
            ? Check(r, MinPercent, MaxPercent, "Повторне зараження")
            : (int)Math.Round(100 * Rnd.NextDouble() * Rnd.NextDouble());

        Duration = duration is { } d
            ? Check(d, MinDuration, MaxDuration, "Тривалість хвороби")
            : Rnd.Next(MinDuration, MaxDuration + 1);

        Name = $"H{Rnd.Next(1, 19)}N{Rnd.Next(1, 12)}";
        Id = ++_lastId;
        _count++;

        Recalculate();
    }

    // ---------- ручна зміна полів з перерахунком ----------
    public void SetSpread(string spread)
    {
        if (string.IsNullOrWhiteSpace(spread))
            throw new ArgumentException("Спосіб поширення не може бути порожнім.");
        Spread = spread.Trim();
        Recalculate();
    }

    public void SetInfect(int value)
    {
        Infect = Check(value, MinInfect, MaxInfect, "Заразність");
        Recalculate();
    }

    public void SetMortality(int value)
    {
        Mortality = Check(value, MinPercent, MaxPercent, "Смертність");
        Recalculate();
    }

    public void SetReinfect(int value)
    {
        Reinfect = Check(value, MinPercent, MaxPercent, "Повторне зараження");
        Recalculate();
    }

    public void SetDuration(int value)
    {
        Duration = Check(value, MinDuration, MaxDuration, "Тривалість хвороби");
        Recalculate();
    }

    /// <summary>
    /// Спрощена модель. Хворі зберігаються "когортами" за днем хвороби.
    /// Щодня: заражається частка вразливих (залежить від заразності), а ті, хто
    /// дохворів Duration днів, помирають (Mortality%) або одужують; частина
    /// одужалих (Reinfect%) знову стає вразливою. Кінець - коли хворих не лишилось.
    /// </summary>
    private void Recalculate()
    {
        long pop = _population;
        var cohorts = new long[Duration];
        long susceptible = pop - 1, dead = 0, total = 1;
        cohorts[0] = 1;
        int day = 0;

        while (total > 0 && day < MaxPandemicDays)
        {
            day++;
            long finished = cohorts[^1];
            Array.Copy(cohorts, 0, cohorts, 1, cohorts.Length - 1);

            long died = (long)(finished * Mortality / 100.0);
            long recovered = finished - died;
            dead += died;
            susceptible += (long)(recovered * Reinfect / 100.0);

            long infected = (long)(total * 3.0 * Infect / 100.0 * susceptible / pop);
            infected = Math.Min(infected, susceptible);
            susceptible -= infected;

            cohorts[0] = infected;
            total += infected - finished;
        }

        PandemicDays = day;
        Survivors = pop - dead;
    }

    // ---------- виведення ----------
    public void Print()
    {
        UI.Field("Номер", $"#{Id}");
        UI.Field("Назва вірусу", Name);
        UI.Field("Спосіб поширення", Spread);
        UI.Field("Заразність", $"{Infect}%");
        UI.Field("Смертність", $"{Mortality}%");
        UI.Field("Повторне зараження", $"{Reinfect}%");
        UI.Field("Тривалість хвороби", $"{Duration} дн.");
        UI.Field("Населення", UI.Num(_population));
        UI.Field("Тривалість пандемії", $"{PandemicDays} дн.");
        UI.Field("Вижило", $"{UI.Num(Survivors)} ({Survivors * 100.0 / _population:0.##}%)");
        UI.Field("Вірусів у лабораторії", Count.ToString(CultureInfo.InvariantCulture));
    }
}