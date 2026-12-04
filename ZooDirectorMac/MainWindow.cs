using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace ZooDirector;

public sealed class MainWindow : Window
{
    private static readonly IBrush Ink = Brush.Parse("#26372B");
    private static readonly IBrush Green = Brush.Parse("#315D42");
    private Зоопарк zoo = new();
    private Директор director;
    private readonly Bitmap atlas;
    private readonly Bitmap scenery;
    private readonly IImage[] sprites;
    private readonly Grid root = new();
    private readonly Canvas habitat = new() { ClipToBounds = true };
    private readonly StackPanel sidebar = new() { Spacing = 12, Margin = new Thickness(16) };
    private readonly TextBlock clock = new() { FontSize = 23, FontWeight = FontWeight.Bold };
    private readonly TextBlock budget = new() { FontSize = 20, FontWeight = FontWeight.Bold };
    private readonly TextBlock health = new() { FontSize = 16 };
    private readonly TextBlock notice = new() { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
    private readonly TextBlock dayEvent = new() { TextWrapping = TextWrapping.Wrap, FontSize = 14 };
    private readonly Button feedAll = Button("Покормить всех");
    private readonly DispatcherTimer frame = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly Stopwatch watch = new();
    private readonly Dictionary<Животное, AnimalActor> actors = new();
    private readonly Dictionary<Корм, decimal> quantities = new();
    private Border? overlay;
    private Животное? selected;
    private double previousTime;
    private bool running;

    public MainWindow()
    {
        Title = "Директор зоопарка";
        Width = 1220; Height = 850; MinWidth = 1100; MinHeight = 760;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brush.Parse("#F1EDE3"); Foreground = Ink;
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        Icon = new WindowIcon(AssetLoader.Open(Asset("lion.ico")));
        atlas = new Bitmap(AssetLoader.Open(Asset("animals.png")));
        scenery = new Bitmap(AssetLoader.Open(Asset("habitat.png")));
        sprites = new[] { new PixelRect(0, 0, 704, 724), new PixelRect(704, 0, 815, 724), new PixelRect(1525, 0, 647, 724) }
            .Select(r => (IImage)new CroppedBitmap(atlas, r)).ToArray();
        director = new Директор("Директор", 1000, zoo);
        Content = root;
        BuildGame();
        ShowWelcome();
        frame.Tick += (_, _) => Tick();
        frame.Start();
        Closed += (_, _) => { running = false; frame.Stop(); watch.Stop(); atlas.Dispose(); scenery.Dispose(); };
    }
    private static Uri Asset(string name) => new($"avares://ZooDirectorDesktop/Assets/{name}");
    private static TextBlock Text(string text, double size = 14, bool bold = false) => new()
    { Text = text, FontSize = size, FontWeight = bold ? FontWeight.Bold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap };
    private static Button Button(string text) => new()
    {
        Content = text, Background = Green, Foreground = Brushes.White, Padding = new Thickness(14, 10),
        HorizontalContentAlignment = HorizontalAlignment.Center, CornerRadius = new CornerRadius(10)
    };
    private IImage Sprite(Животное animal) => sprites[animal switch { Лев => 0, Слон => 1, _ => 2 }];

    private void BuildGame()
    {
        var layout = new Grid { RowDefinitions = new RowDefinitions("100,*,95"), ColumnDefinitions = new ColumnDefinitions("*,310"), Margin = new Thickness(20) };
        root.Children.Add(layout);
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,170,150,220") };
        header.Children.Add(Text("Директор\nзоопарка", 26, true));
        Grid.SetColumn(clock, 1); header.Children.Add(clock);
        Grid.SetColumn(budget, 2); header.Children.Add(budget);
        Grid.SetColumn(health, 3); header.Children.Add(health);
        Grid.SetColumnSpan(header, 2); layout.Children.Add(header);
        var enclosure = new Grid { ClipToBounds = true, Margin = new Thickness(0, 0, 16, 0) };
        enclosure.Children.Add(new Image { Source = scenery, Stretch = Stretch.Fill });
        enclosure.Children.Add(habitat);
        Grid.SetRow(enclosure, 1); layout.Children.Add(enclosure);
        var side = new Border { Background = Brush.Parse("#FCFAF5"), CornerRadius = new CornerRadius(18), Child = new ScrollViewer { Content = sidebar, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled } };
        Grid.SetRow(side, 1); Grid.SetColumn(side, 1); layout.Children.Add(side);
        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,190,155"), Margin = new Thickness(0, 12, 0, 0) };
        var messages = new StackPanel { Spacing = 5, Margin = new Thickness(0, 0, 12, 0) };
        messages.Children.Add(dayEvent); messages.Children.Add(notice); footer.Children.Add(messages);
        feedAll.Click += (_, _) => { if (running) { int count = zoo.FeedAll(); Refresh($"Накормлено: {count}. Сначала едят самые голодные; расходуется корм со склада."); } };
        Grid.SetColumn(feedAll, 1); footer.Children.Add(feedAll);
        var restart = Button("Новая игра");
        restart.Margin = new Thickness(10, 0, 0, 0);
        restart.Click += (_, _) => { running = false; watch.Stop(); ShowWelcome(); };
        Grid.SetColumn(restart, 2); footer.Children.Add(restart);
        Grid.SetRow(footer, 2); Grid.SetColumnSpan(footer, 2); layout.Children.Add(footer);
        habitat.SizeChanged += (_, _) => PlaceActors();
        Refresh("Готовы открыть зоопарк?");
    }

    private void ShowWelcome()
    {
        var content = new StackPanel { Spacing = 16, MaxWidth = 580, HorizontalAlignment = HorizontalAlignment.Center };
        content.Children.Add(new Image { Source = sprites[0], Height = 125 });
        content.Children.Add(Text("Добро пожаловать\nв ваш зоопарк", 34, true));
        content.Children.Add(Text("12 животных. 10 дней. Один внимательный директор.", 18));
        content.Children.Add(Text("День длится 3 минуты. Каждую минуту сытость падает на 8–14 очков. В жару — ещё на 3. Таймер идёт и при выборе еды."));
        content.Children.Add(Text("Нажмите на животное и выберите корм. Львы едят мясо, слоны — траву, обезьяны — всё. «Покормить всех» расходует общий запас, начиная с голодных."));
        content.Children.Add(Text("Старт: 1000 монет и по 3 порции каждого корма. В конце дня посетители приносят 100 монет + 12 за каждого зверя с сытостью не ниже 45%. Следите за ценами и событиями."));
        content.Children.Add(Text("Победа — сохранить хотя бы 8 из 12 животных к концу 10-го дня. Если погибнут все, игра закончится раньше.", 16, true));
        var start = Button("Открыть зоопарк →"); start.HorizontalAlignment = HorizontalAlignment.Stretch;
        start.Click += (_, _) => StartGame(); content.Children.Add(start);
        ShowOverlay(content);
    }
    private void ShowOverlay(Control content)
    {
        if (overlay != null) root.Children.Remove(overlay);
        var card = new Border { Child = new ScrollViewer { Content = content }, Padding = new Thickness(32), Background = Brush.Parse("#FCFAF4"), CornerRadius = new CornerRadius(24), Margin = new Thickness(24), MaxWidth = 720, MaxHeight = 800, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        overlay = new Border { Background = Brush.Parse("#D923392B"), Child = card };
        root.Children.Add(overlay);
    }
    private void StartGame()
    {
        if (overlay != null) root.Children.Remove(overlay);
        overlay = null; selected = null; zoo = new Зоопарк(); director = new Директор("Директор", 1000, zoo);
        actors.Clear(); habitat.Children.Clear(); quantities.Clear();
        previousTime = 0; running = true; watch.Restart();
        Refresh("Зоопарк открыт. Следующая потеря сытости — через минуту.");
    }
    private void Tick()
    {
        if (!running) return;
        double now = watch.Elapsed.TotalSeconds;
        double elapsed = now - previousTime; previousTime = now;
        int oldDay = zoo.Day, oldTicks = zoo.HungerTicks;
        zoo.AdvanceTime(TimeSpan.FromSeconds(elapsed));
        if (oldTicks != zoo.HungerTicks || zoo.Finished)
            Refresh(oldDay != zoo.Day ? $"День {zoo.Day}. Доход от посетителей: +{zoo.LastIncome} монет." : "Прошла минута. Животные проголодались.");
        else UpdateHeader();
        if (zoo.Finished) { ShowResult(); return; }
        foreach (var actor in actors.Values) actor.Move(Math.Min(elapsed, .1), actors.Values);
        PlaceActors();
    }
    private void UpdateHeader()
    {
        int seconds = zoo.SecondsLeft;
        clock.Text = $"День {zoo.Day} / 10\n{seconds / 60:00}:{seconds % 60:00}";
        budget.Text = $"{director.Money}\nмонет";
        health.Text = $"Сытость: {zoo.GetAverageSatietyRatio():P0}\nЖивы: {zoo.Animals.Count} / 12\nЦель: минимум 8";
    }
    private void Refresh(string message)
    {
        UpdateHeader(); notice.Text = message; dayEvent.Text = zoo.DayEvent;
        feedAll.IsEnabled = running && !zoo.Finished;
        foreach (var dead in actors.Keys.Where(a => !zoo.Animals.Contains(a)).ToArray())
        { habitat.Children.Remove(actors[dead].Button); actors.Remove(dead); }
        foreach (var animal in zoo.Animals)
        {
            if (!actors.TryGetValue(animal, out var actor))
            {
                actor = new AnimalActor(animal, Sprite(animal), actors.Count);
                actor.Button.Click += (_, _) => { if (running) { selected = animal; BuildSidebar(); } };
                actors.Add(animal, actor); habitat.Children.Add(actor.Button);
            }
            actor.Update(running && !zoo.Finished);
        }
        if (selected != null && !zoo.Animals.Contains(selected)) selected = null;
        BuildSidebar(); PlaceActors();
    }
    private void PlaceActors()
    {
        double width = habitat.Bounds.Width, height = habitat.Bounds.Height;
        foreach (var actor in actors.Values)
        {
            Canvas.SetLeft(actor.Button, Math.Max(0, actor.X * Math.Max(1, width - 108)));
            Canvas.SetTop(actor.Button, Math.Max(0, actor.Y * Math.Max(1, height - 140)));
            actor.Button.ZIndex = (int)(actor.Y * 1000);
        }
    }
    private void BuildSidebar()
    {
        sidebar.Children.Clear();
        if (selected is { } animal)
        {
            sidebar.Children.Add(Text($"Кормим: {animal.Name}", 21, true));
            sidebar.Children.Add(Text($"Сытость {animal.SatietyRatio:P0} · время продолжает идти", 12));
            foreach (var food in zoo.FoodStock)
            {
                bool fits = food.NutritionFor(animal) > 0;
                string reason = !fits ? "Не подходит" : animal.IsFull ? "Уже сыт" : food.Amount == 0 ? "Нет на складе" : $"+{food.NutritionFor(animal)} сытости";
                var choice = Button("");
                choice.Content = new TextBlock { Text = $"{food.GetType().Name} · {food.Amount} порц.\n{reason}", TextWrapping = TextWrapping.Wrap, MaxWidth = 230, FontSize = 13 };
                choice.FontSize = 12; choice.HorizontalAlignment = HorizontalAlignment.Stretch;
                choice.IsEnabled = running && !zoo.Finished && fits && !animal.IsFull && food.Amount > 0;
                if (!choice.IsEnabled) choice.Background = Brush.Parse("#DADDD4");
                choice.Click += (_, _) => { bool ate = zoo.FeedAnimal(animal, food); Refresh(ate ? $"{animal.Name} поел. Списана одна порция." : "Кормление недоступно."); };
                sidebar.Children.Add(choice);
            }
            var close = new Button { Content = "Закрыть выбор", HorizontalAlignment = HorizontalAlignment.Stretch };
            close.Click += (_, _) => { selected = null; BuildSidebar(); }; sidebar.Children.Add(close);
            sidebar.Children.Add(new Separator());
        }
        else sidebar.Children.Add(Text("Нажмите на животное,\nчтобы выбрать еду", 17, true));
        sidebar.Children.Add(Text("Магазин", 23, true));
        foreach (var food in zoo.FoodStock)
        {
            var card = new StackPanel { Spacing = 6 };
            card.Children.Add(Text($"{food.GetType().Name} · {food.UnitPrice} монет", 16, true));
            card.Children.Add(Text($"Запас: {food.Amount} порц.", 13));
            var amount = new NumericUpDown { Minimum = 1, Maximum = 100, Value = quantities.GetValueOrDefault(food, 1), FormatString = "0", Height = 34 };
            var buy = Button("Купить"); buy.IsEnabled = running && !zoo.Finished;
            void Price() => buy.Content = $"Купить за {(int)(amount.Value ?? 1) * food.UnitPrice}";
            amount.ValueChanged += (_, _) => { quantities[food] = amount.Value ?? 1; Price(); };
            Price();
            buy.Click += (_, _) => Refresh(director.BuyFood(food, (int)(amount.Value ?? 1)) ? "Запас пополнен." : "Не хватает денег.");
            card.Children.Add(amount); card.Children.Add(buy);
            sidebar.Children.Add(new Border { Child = card, Padding = new Thickness(12), CornerRadius = new CornerRadius(12), Background = Brush.Parse("#ECEDE3") });
        }
    }
    private void ShowResult()
    {
        running = false; watch.Stop();
        var card = new StackPanel { Spacing = 20, MaxWidth = 560 };
        card.Children.Add(new Image { Source = sprites[zoo.Won ? 0 : 1], Height = 150 });
        card.Children.Add(Text(zoo.Won ? "Зоопарк спасён!" : "Вы проиграли", 44, true));
        card.Children.Add(Text(zoo.Won ? "Вы продержались десять дней и сохранили зоопарк." : zoo.Animals.Count == 0 ? "Все животные погибли от голода." : "Десять дней прошли, но удалось сохранить меньше восьми животных.", 20));
        card.Children.Add(Text($"Выжили: {zoo.Animals.Count} / 12\nОсталось денег: {director.Money}\nСредняя сытость: {zoo.GetAverageSatietyRatio():P0}", 18));
        var again = Button("Попробовать ещё раз"); again.Click += (_, _) => StartGame(); card.Children.Add(again);
        ShowOverlay(card);
    }
}

internal sealed class AnimalActor
{
    public Животное Animal { get; }
    public Button Button { get; }
    private readonly Image picture;
    private readonly ProgressBar bar;
    private readonly TextBlock caption;
    private double targetX, targetY;
    private readonly double speed = Random.Shared.NextDouble() * .018 + .025;
    public double X { get; private set; }
    public double Y { get; private set; }
    public AnimalActor(Животное animal, IImage image, int index)
    {
        Animal = animal; X = .12 + index % 4 * .22; Y = .24 + index / 4 * .23;
        NewTarget();
        picture = new Image { Source = image, Height = 85, Stretch = Stretch.Uniform, RenderTransformOrigin = RelativePoint.Center };
        bar = new ProgressBar { Maximum = 100, Height = 5, Background = Brush.Parse("#CBD4B5") };
        caption = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#223A28") };
        var body = new StackPanel { Spacing = 2, Width = 92 };
        body.Children.Add(picture); body.Children.Add(caption); body.Children.Add(bar);
        Button = new Button { Content = body, Padding = new Thickness(5), Background = Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(12) };
    }
    public void Update(bool enabled)
    {
        bar.Value = Animal.SatietyRatio * 100;
        bar.Foreground = Brush.Parse(Animal.SatietyRatio < .3 ? "#C5653F" : "#467A46");
        caption.Text = $"{Animal.Name} · {Animal.SatietyRatio:P0}"; Button.IsEnabled = enabled;
    }
    private void NewTarget() { targetX = .08 + Random.Shared.NextDouble() * .84; targetY = .1 + Random.Shared.NextDouble() * .8; }
    public void Move(double dt, IEnumerable<AnimalActor> all)
    {
        if (Button.IsPointerOver) return;
        double dx = targetX - X, dy = targetY - Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < .025) { NewTarget(); return; }
        double vx = dx / distance * speed, vy = dy / distance * speed;
        foreach (var other in all)
        {
            if (other == this) continue;
            double ox = X - other.X, oy = Y - other.Y, square = ox * ox + oy * oy;
            if (square > .0001 && square < .04) { vx += ox / square * .004; vy += oy / square * .004; }
        }
        double nextX = Math.Clamp(X + vx * dt, .04, .96), nextY = Math.Clamp(Y + vy * dt, .08, .92);
        if (nextX > .7 && nextY < .22) { targetX = .6; targetY = .35; return; }
        X = nextX; Y = nextY;
        picture.RenderTransform = new ScaleTransform(vx < 0 ? -1 : 1, 1);
    }
}
