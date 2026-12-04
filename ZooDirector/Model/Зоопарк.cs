namespace ZooDirector;

public class Зоопарк
{
    public const int LastDay = 10;
    public const int DaySeconds = 180;
    public const int TargetSurvivors = 8;
    private readonly List<Животное> animals = new()
    {
        new Лев("Симба"), new Лев("Нала"), new Лев("Лео"), new Лев("Астра"),
        new Слон("Дамбо"), new Слон("Тара"), new Слон("Балу"),
        new Обезьяна("Чичи"), new Обезьяна("Бонго"), new Обезьяна("Кики"),
        new Обезьяна("Мико"), new Обезьяна("Лулу")
    };
    private readonly List<Корм> foodStock = new() { new Мясо(), new Трава(), new Фрукты() };
    private double elapsedSeconds;
    public IReadOnlyList<Животное> Animals => animals.AsReadOnly();
    public IReadOnlyList<Корм> FoodStock => foodStock.AsReadOnly();
    public int Day { get; private set; } = 1;
    public int SecondsLeft => Finished ? 0 : DaySeconds - (int)(elapsedSeconds % DaySeconds);
    public bool Finished => elapsedSeconds >= LastDay * DaySeconds || animals.Count == 0;
    public bool Won => Finished && animals.Count >= TargetSurvivors;
    public int LastIncome { get; private set; }
    public int HungerTicks { get; private set; }
    public string DayEvent => Day switch
    {
        3 or 7 => "Жара: каждую минуту животные теряют ещё 3 очка сытости.",
        4 or 8 => "Задержка поставки: корм сегодня дороже на 25%.",
        5 or 9 => "Оптовая ярмарка: корм сегодня дешевле на 20%.",
        _ => "Спокойный день. Доход зависит от числа сытых животных."
    };
    public event Action<int>? DailyIncomeEarned;

    public Зоопарк()
    {
        foreach (var food in foodStock) food.Add(3);
    }

    public bool FeedAnimal(Животное target, Корм food)
    {
        if (Finished || !animals.Contains(target) || !foodStock.Contains(food)) return false;
        if (!target.Eat(food)) return false;
        return food.TakeOne();
    }

    public int FeedAll()
    {
        int fed = 0;
        foreach (var animal in animals.OrderBy(a => a.SatietyRatio))
        {
            var food = foodStock.Where(f => f.Amount > 0 && f.NutritionFor(animal) > 0)
                .OrderBy(f => (double)f.UnitPrice / f.NutritionFor(animal)).FirstOrDefault();
            if (food != null && FeedAnimal(animal, food)) fed++;
        }
        return fed;
    }

    // Обрабатываем все прошедшие минуты, даже если окно было в фоне.
    public void AdvanceTime(TimeSpan elapsed)
    {
        if (Finished || elapsed <= TimeSpan.Zero) return;
        AdvanceTo(Math.Min(LastDay * DaySeconds, elapsedSeconds + elapsed.TotalSeconds));
    }

    private void AdvanceTo(double destination)
    {
        while (!Finished)
        {
            double boundary = (Math.Floor(elapsedSeconds / 60) + 1) * 60;
            if (boundary > destination) break;
            elapsedSeconds = boundary;
            HungerTicks++;
            foreach (var animal in animals) animal.DecreaseSatiety(Day is 3 or 7 ? 3 : 0);
            animals.RemoveAll(a => a.GetSatiety() == 0);
            if (animals.Count == 0) return;
            if ((int)boundary % DaySeconds == 0 && boundary < LastDay * DaySeconds)
            {
                LastIncome = 100 + animals.Count(a => a.SatietyRatio >= .45) * 12;
                DailyIncomeEarned?.Invoke(LastIncome);
                Day++;
                int pricePercent = Day is 4 or 8 ? 125 : Day is 5 or 9 ? 80 : 100;
                foreach (var food in foodStock) food.UpdatePrice(pricePercent);
            }
        }
        if (animals.Count > 0) elapsedSeconds = destination;
    }

    // Совместимость с консольной версией: проводит оставшееся время дня.
    public void NextDay()
    {
        if (!Finished) AdvanceTo(Math.Min(LastDay * DaySeconds, (Math.Floor(elapsedSeconds / DaySeconds) + 1) * DaySeconds));
    }
    public double GetAverageSatiety() => animals.Count == 0 ? 0 : animals.Average(a => a.GetSatiety());
    public double GetAverageSatietyRatio() => animals.Count == 0 ? 0 : animals.Average(a => a.SatietyRatio);
}
