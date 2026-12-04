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
    private Зоопарк zoo = new();
    private Директор director;
    private readonly Bitmap atlas;
    private readonly IImage[] sprites;
    private readonly Canvas habitat = new() { ClipToBounds = true };
    private readonly StackPanel shop = new() { Spacing = 14, Margin = new Thickness(18) };
    private readonly TextBlock status = new() { FontSize = 17, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock notice = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button next = ActionButton("Следующий день →");
    private readonly DispatcherTimer movement = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private double phase;

    public MainWindow()
    {
        Title = "Директор зоопарка";
        Width = 1140; Height = 780; MinWidth = 1030; MinHeight = 710;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brush.Parse("#F8F6EF"); Foreground = Brush.Parse("#243B2C");
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://ZooDirectorMac/Assets/lion.ico")));
        atlas = new Bitmap(AssetLoader.Open(new Uri("avares://ZooDirectorMac/Assets/animals.png")));
        // Границы силуэтов на атласе: хобот слона выходит за ровную треть.
        var regions = new[] { new PixelRect(0, 0, 704, 724), new PixelRect(704, 0, 815, 724), new PixelRect(1525, 0, 647, 724) };
        sprites = regions.Select(region => (IImage)new CroppedBitmap(atlas, region)).ToArray();
        director = new Директор("Директор", 1000, zoo);
        var layout = new Grid { RowDefinitions = new RowDefinitions("90,*,70"), ColumnDefinitions = new ColumnDefinitions("*,290"), Margin = new Thickness(20) };
        Content = layout;
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("310,*") };
        header.Children.Add(new TextBlock { Text = "Директор зоопарка", FontSize = 26, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(status, 1); header.Children.Add(status); Grid.SetColumnSpan(header, 2); layout.Children.Add(header);
        var enclosure = new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative), GradientStops = new GradientStops { new GradientStop(Color.Parse("#E7EDD0"), 0), new GradientStop(Color.Parse("#B8D2A1"), 1) } },
            BorderBrush = Brush.Parse("#AB9B74"), BorderThickness = new Thickness(4), CornerRadius = new CornerRadius(18), Margin = new Thickness(0, 0, 16, 0) };
        var ground = new Grid { RowDefinitions = new RowDefinitions("45,*") };
        ground.Children.Add(new TextBlock { Text = "ОБЩИЙ ВОЛЬЕР · нажмите на животное", Margin = new Thickness(18, 12), Foreground = Brush.Parse("#405630") });
        Grid.SetRow(habitat, 1); ground.Children.Add(habitat); enclosure.Child = ground;
        Grid.SetRow(enclosure, 1); layout.Children.Add(enclosure);
        var store = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(18), Child = new ScrollViewer { Content = shop } };
        Grid.SetRow(store, 1); Grid.SetColumn(store, 1); layout.Children.Add(store);
        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,195,170"), Margin = new Thickness(0, 12, 0, 0) };
        footer.Children.Add(notice); Grid.SetColumn(next, 1); footer.Children.Add(next);
        var restart = ActionButton("Начать заново"); Grid.SetColumn(restart, 2); footer.Children.Add(restart);
        Grid.SetRow(footer, 2); Grid.SetColumnSpan(footer, 2); layout.Children.Add(footer);
        next.Click += (_, _) => { zoo.NextDay(); Refresh("Наступил следующий день. Проверьте сытость животных."); };
        restart.Click += (_, _) => { zoo = new Зоопарк(); director = new Директор("Директор", 1000, zoo); Refresh("Новая игра. Купите корм в магазине."); };
        habitat.SizeChanged += (_, _) => PlaceAnimals();
        movement.Tick += (_, _) => { if (!zoo.Finished) { phase += .025; PlaceAnimals(); } };
        Closed += (_, _) => { movement.Stop(); atlas.Dispose(); };
        Refresh("Купите корм справа, затем нажмите на животное.");
        movement.Start();
    }

    private static Button ActionButton(string text) => new()
    {
        Content = text, Background = Brush.Parse("#346941"), Foreground = Brushes.White,
        HorizontalContentAlignment = HorizontalAlignment.Center, Padding = new Thickness(12), Margin = new Thickness(4), CornerRadius = new CornerRadius(9)
    };
    private IImage Sprite(Животное animal) => sprites[animal switch { Лев => 0, Слон => 1, _ => 2 }];

    private void Refresh(string text)
    {
        status.Text = $"День {Math.Min(zoo.Day, 10)} / 10     •     {director.Money} монет\nСытость зоопарка: {zoo.GetAverageSatiety():F1} очков";
        notice.Text = zoo.Finished ? zoo.Animals.Count == 0 ? "Все животные погибли. Начните заново." : "Победа! Вы продержались 10 дней." : text;
        next.IsEnabled = !zoo.Finished;
        habitat.Children.Clear();
        foreach (var animal in zoo.Animals)
        {
            var details = new StackPanel { Spacing = 3 };
            details.Children.Add(new Image { Source = Sprite(animal), Height = 145, Stretch = Stretch.Uniform });
            details.Children.Add(new TextBlock { Text = animal.Name, FontSize = 16, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center });
            details.Children.Add(new ProgressBar { Value = animal.SatietyRatio * 100, Maximum = 100, Height = 7, Foreground = Brush.Parse(animal.SatietyRatio < .3 ? "#BF6339" : "#437742"), Background = Brush.Parse("#A1B58D") });
            details.Children.Add(new TextBlock { Text = $"Сытость {animal.SatietyRatio:P0}", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center });
            var button = new Button { Content = details, Width = 185, Padding = new Thickness(8), Background = Brushes.Transparent, BorderThickness = new Thickness(0), IsEnabled = !zoo.Finished };
            button.Click += async (_, _) => await ChooseFood(animal);
            habitat.Children.Add(button);
        }
        PlaceAnimals();
        BuildShop();
    }
    private void PlaceAnimals()
    {
        double width = Math.Max(580, habitat.Bounds.Width);
        double height = Math.Max(460, habitat.Bounds.Height);
        for (int i = 0; i < habitat.Children.Count; i++)
        {
            Canvas.SetLeft(habitat.Children[i], i % 3 * width / 3 + (width / 3 - 185) / 2 + Math.Sin(phase + i * 2) * 6);
            Canvas.SetTop(habitat.Children[i], i / 3 * height / 2 + 8 + Math.Cos(phase * .7 + i) * 4);
        }
    }
    private void BuildShop()
    {
        shop.Children.Clear();
        shop.Children.Add(new TextBlock { Text = "Магазин корма", FontSize = 22, FontWeight = FontWeight.Bold });
        foreach (var food in zoo.FoodStock)
        {
            var content = new StackPanel { Spacing = 8 };
            content.Children.Add(new TextBlock { Text = $"{food.GetType().Name} · {food.UnitPrice} монет / порция", FontSize = 15, FontWeight = FontWeight.SemiBold });
            content.Children.Add(new TextBlock { Text = $"На складе: {food.Amount} порц." });
            var amount = new NumericUpDown { Minimum = 1, Maximum = 1000, Value = 1, FormatString = "0" };
            content.Children.Add(amount);
            var buy = ActionButton($"Купить · {food.UnitPrice}"); buy.IsEnabled = !zoo.Finished;
            amount.ValueChanged += (_, _) => buy.Content = $"Купить · {(int)(amount.Value ?? 1) * food.UnitPrice}";
            buy.Click += (_, _) => Refresh(director.BuyFood(food, (int)(amount.Value ?? 1)) ? "Корм куплен и добавлен на склад." : "Для этой покупки не хватает монет.");
            content.Children.Add(buy);
            shop.Children.Add(new Border { Child = content, Padding = new Thickness(12), CornerRadius = new CornerRadius(12), Background = Brush.Parse("#F5F6EF") });
        }
    }
    private async Task ChooseFood(Животное animal)
    {
        if (zoo.Finished) return;
        var dialog = new Window { Title = $"Покормить: {animal.Name}", Width = 540, Height = 400, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Background, Foreground = Foreground, RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light, Icon = Icon };
        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("170,*"), Margin = new Thickness(18) };
        layout.Children.Add(new Image { Source = Sprite(animal), Stretch = Stretch.Uniform });
        var choices = new StackPanel { Spacing = 12 }; Grid.SetColumn(choices, 1); layout.Children.Add(choices);
        choices.Children.Add(new TextBlock { Text = animal.ToString(), TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.Bold });
        foreach (var food in zoo.FoodStock)
        {
            bool suitable = food.NutritionFor(animal) > 0;
            string reason = !suitable ? "Не подходит" : animal.IsFull ? "Уже сыт" : food.Amount == 0 ? "Нет на складе" : $"+{food.NutritionFor(animal)} сытости";
            var button = ActionButton($"{food.GetType().Name} · {food.Amount} порц.\n{reason}");
            button.IsEnabled = suitable && !animal.IsFull && food.Amount > 0;
            if (!button.IsEnabled) button.Background = Brush.Parse("#DADCD5");
            button.Click += (_, _) => { bool ate = zoo.FeedAnimal(animal, food); Refresh(ate ? $"{animal.Name} поел. Списана одна порция." : "Кормление недоступно."); dialog.Close(); };
            choices.Children.Add(button);
        }
        dialog.Content = layout;
        await dialog.ShowDialog(this);
    }
}
