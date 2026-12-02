using System.Drawing.Drawing2D;

namespace ZooDirector;

public class ГлавнаяФорма : Form
{
    private static readonly Color Ink = Color.FromArgb(36, 59, 44);
    private static readonly Color Green = Color.FromArgb(52, 105, 65);
    private Зоопарк zoo = new();
    private Директор director;
    private readonly Habitat habitat;
    private readonly Label budget = new() { AutoSize = true };
    private readonly Label day = new() { AutoSize = true };
    private readonly Label average = new() { AutoSize = true };
    private readonly Label notice = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly FlowLayoutPanel shop = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(20) };
    private readonly Button next;
    private readonly System.Windows.Forms.Timer movement = new() { Interval = 40 };
    private readonly Image[] sprites;

    public ГлавнаяФорма()
    {
        Text = "Директор зоопарка";
        Font = new Font("Segoe UI", 10);
        ForeColor = Ink;
        BackColor = Color.FromArgb(248, 246, 239);
        ClientSize = new Size(1160, 760);
        MinimumSize = new Size(1060, 720);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        using (var stream = typeof(ГлавнаяФорма).Assembly.GetManifestResourceStream("ZooDirector.Assets.lion.ico")!)
            Icon = new Icon(stream);
        sprites = LoadSprites();
        director = new Директор("Директор", 1000, zoo);
        habitat = new Habitat(sprites) { Dock = DockStyle.Fill };
        habitat.AnimalClicked += ChooseFood;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(20) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
        Controls.Add(layout);
        var header = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        var title = new Label { Text = "Директор\nзоопарка", Font = new Font("Segoe UI", 22, FontStyle.Bold), Size = new Size(290, 85) };
        header.Controls.Add(title);
        foreach (var label in new[] { day, budget, average })
        {
            label.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            label.Margin = new Padding(20, 22, 20, 0);
            header.Controls.Add(label);
        }
        layout.Controls.Add(header, 0, 0);
        layout.SetColumnSpan(header, 2);
        layout.Controls.Add(habitat, 0, 1);
        shop.BackColor = Color.White;
        layout.Controls.Add(shop, 1, 1);
        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(0, 12, 0, 0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        next = MakeButton("Следующий день →", Green);
        var restart = MakeButton("Начать заново", Color.FromArgb(112, 125, 104));
        next.Click += (_, _) => { zoo.NextDay(); RefreshState("Наступил новый день. Проверьте сытость животных."); };
        restart.Click += (_, _) => { zoo = new Зоопарк(); director = new Директор("Директор", 1000, zoo); RefreshState("Выберите животное, чтобы покормить."); };
        footer.Controls.Add(notice, 0, 0);
        footer.Controls.Add(next, 1, 0);
        footer.Controls.Add(restart, 2, 0);
        layout.Controls.Add(footer, 0, 2);
        layout.SetColumnSpan(footer, 2);
        RefreshState("Купите корм в магазине справа, затем выберите животное.");
        movement.Tick += (_, _) => { if (!zoo.Finished) habitat.Advance(); };
        movement.Start();
    }

    private static Image[] LoadSprites()
    {
        using var stream = typeof(ГлавнаяФорма).Assembly.GetManifestResourceStream("ZooDirector.Assets.animals.png")!;
        using var atlas = new Bitmap(stream);
        return Enumerable.Range(0, 3).Select(i => (Image)atlas.Clone(
            new Rectangle(i * atlas.Width / 3, 0, atlas.Width / 3, atlas.Height), atlas.PixelFormat)).ToArray();
    }

    private static Button MakeButton(string text, Color color) => new()
    {
        Text = text, Dock = DockStyle.Fill, BackColor = color, ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10, FontStyle.Bold),
        Margin = new Padding(5), FlatAppearance = { BorderSize = 0 }
    };

    private void RefreshState(string text)
    {
        day.Text = $"ДЕНЬ {Math.Min(zoo.Day, 10)} / 10";
        budget.Text = $"{director.Money} монет";
        average.Text = $"Сытость зоопарка\n{zoo.GetAverageSatiety():F1} очков";
        notice.Text = zoo.Finished ? zoo.Animals.Count == 0 ? "Все животные погибли. Начните заново." : "Победа! Вы продержались 10 дней." : text;
        next.Enabled = !zoo.Finished;
        habitat.SetAnimals(zoo.Animals, zoo.Finished);
        BuildShop();
    }

    private void BuildShop()
    {
        while (shop.Controls.Count > 0) shop.Controls[0].Dispose();
        shop.Controls.Add(new Label { Text = "Магазин корма", Font = new Font("Segoe UI", 18, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 20) });
        foreach (var food in zoo.FoodStock)
        {
            var card = new Panel { Width = 245, Height = 135, Margin = new Padding(0, 0, 0, 15), BackColor = Color.FromArgb(245, 246, 239) };
            var label = new Label { Text = $"{food.GetType().Name} · {food.UnitPrice} монет / порция\nНа складе: {food.Amount} порц.", Location = new Point(12, 10), Size = new Size(225, 48) };
            var amount = new NumericUpDown { Minimum = 1, Maximum = 1000, Value = 1, Location = new Point(12, 75), Width = 65 };
            var buy = MakeButton("", Green);
            buy.Dock = DockStyle.None; buy.SetBounds(88, 68, 145, 40);
            void UpdatePrice() => buy.Text = $"Купить · {amount.Value * food.UnitPrice}";
            amount.ValueChanged += (_, _) => UpdatePrice();
            UpdatePrice(); buy.Enabled = !zoo.Finished;
            buy.Click += (_, _) => RefreshState(director.BuyFood(food, (int)amount.Value) ? "Корм куплен и добавлен на склад." : "Для этой покупки не хватает монет.");
            card.Controls.AddRange(new Control[] { label, amount, buy });
            shop.Controls.Add(card);
        }
    }

    private void ChooseFood(Животное animal)
    {
        if (zoo.Finished) return;
        using var dialog = new Form { Text = $"Покормить: {animal.Name}", ClientSize = new Size(530, 350), BackColor = BackColor, Font = Font, ForeColor = Ink, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Icon = Icon };
        var portrait = new PictureBox { Image = sprites[Habitat.Species(animal)], SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(12, 25), Size = new Size(165, 220) };
        dialog.Controls.Add(portrait);
        dialog.Controls.Add(new Label { Text = animal.ToString(), Location = new Point(185, 18), Size = new Size(330, 40), Font = new Font(Font, FontStyle.Bold) });
        int y = 65;
        foreach (var food in zoo.FoodStock)
        {
            bool fits = food.NutritionFor(animal) > 0;
            string detail = !fits ? "Не подходит" : animal.IsFull ? "Уже сыт" : food.Amount == 0 ? "Нет на складе" : $"+{food.NutritionFor(animal)} сытости";
            var button = MakeButton($"{food.GetType().Name} · {food.Amount} порц.\n{detail}", Green);
            button.Dock = DockStyle.None; button.SetBounds(185, y, 325, 75); y += 85;
            button.Enabled = fits && !animal.IsFull && food.Amount > 0;
            if (!button.Enabled) button.BackColor = Color.FromArgb(218, 220, 213);
            button.Click += (_, _) => { bool ate = zoo.FeedAnimal(animal, food); RefreshState(ate ? $"{animal.Name} поел. Со склада списана одна порция." : "Кормление недоступно."); dialog.Close(); };
            dialog.Controls.Add(button);
        }
        dialog.ShowDialog(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { movement.Dispose(); foreach (var image in sprites) image.Dispose(); }
        base.Dispose(disposing);
    }
}

// Один рисуемый вольер: изображения и полоски сытости, без кнопок-прямоугольников.
internal sealed class Habitat : Control
{
    private readonly Image[] sprites;
    private IReadOnlyList<Животное> animals = Array.Empty<Животное>();
    private readonly List<RectangleF> hitAreas = new();
    private bool finished;
    private float phase;
    private int hovered = -1;
    public event Action<Животное>? AnimalClicked;
    public Habitat(Image[] sprites)
    {
        this.sprites = sprites;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(223, 232, 203);
        Margin = new Padding(0, 0, 18, 0);
    }
    public static int Species(Животное animal) => animal switch { Лев => 0, Слон => 1, _ => 2 };
    public void SetAnimals(IReadOnlyList<Животное> value, bool ended) { animals = value; finished = ended; hitAreas.Clear(); hovered = -1; Invalidate(); }
    public void Advance() { phase += 0.025f; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        using var ground = new LinearGradientBrush(ClientRectangle, Color.FromArgb(231, 237, 208), Color.FromArgb(184, 210, 161), 90);
        g.FillRectangle(ground, ClientRectangle);
        using var grass = new SolidBrush(Color.FromArgb(45, 91, 132, 66));
        for (int i = 0; i < 50; i++) g.FillEllipse(grass, (i * 137 + 32) % Math.Max(1, Width), (i * 83 + 65) % Math.Max(1, Height), 8, 3);
        using var fence = new Pen(Color.FromArgb(171, 155, 116), 5);
        g.DrawRectangle(fence, 14, 14, Math.Max(1, Width - 28), Math.Max(1, Height - 28));
        using var titleBrush = new SolidBrush(Color.FromArgb(63, 86, 48));
        using var heading = new Font("Segoe UI", 12, FontStyle.Bold);
        g.DrawString("ОБЩИЙ ВОЛЬЕР", heading, titleBrush, 28, 28);
        hitAreas.Clear();
        float cellWidth = (Width - 48) / 3f;
        float cellHeight = (Height - 100) / 2f;
        for (int i = 0; i < animals.Count; i++)
        {
            var animal = animals[i];
            float x = 24 + i % 3 * cellWidth + (float)Math.Sin(phase + i * 2) * 8;
            float y = 75 + i / 3 * cellHeight + (float)Math.Cos(phase * .7 + i) * 5;
            var area = new RectangleF(x, y, cellWidth - 10, cellHeight - 12);
            hitAreas.Add(area);
            if (hovered == i && !finished)
            {
                using var highlight = new SolidBrush(Color.FromArgb(65, 255, 255, 255));
                g.FillEllipse(highlight, area);
            }
            using var shadow = new SolidBrush(Color.FromArgb(25, 42, 69, 30));
            g.FillEllipse(shadow, x + 20, y + area.Height - 68, area.Width - 40, 15);
            var image = sprites[Species(animal)];
            var bounds = new RectangleF(x + 6, y, area.Width - 12, area.Height - 58);
            float scale = Math.Min(bounds.Width / image.Width, bounds.Height / image.Height);
            float iw = image.Width * scale, ih = image.Height * scale;
            g.DrawImage(image, bounds.X + (bounds.Width - iw) / 2, bounds.Bottom - ih, iw, ih);
            using var textFont = new Font("Segoe UI", 11, FontStyle.Bold);
            using var format = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(animal.Name, textFont, titleBrush, new RectangleF(x, area.Bottom - 53, area.Width, 25), format);
            var bar = new RectangleF(x + 20, area.Bottom - 25, area.Width - 40, 7);
            using var empty = new SolidBrush(Color.FromArgb(161, 181, 141));
            using var fill = new SolidBrush(animal.SatietyRatio < .3 ? Color.FromArgb(191, 99, 57) : Color.FromArgb(67, 119, 66));
            g.FillRectangle(empty, bar);
            g.FillRectangle(fill, bar.X, bar.Y, (float)(bar.Width * animal.SatietyRatio), bar.Height);
            using var small = new Font("Segoe UI", 8);
            g.DrawString($"Сытость {animal.SatietyRatio:P0}", small, titleBrush, new RectangleF(x, area.Bottom - 15, area.Width, 20), format);
        }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        hovered = hitAreas.FindIndex(r => r.Contains(e.Location));
        Cursor = hovered >= 0 && !finished ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = -1; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int index = hitAreas.FindIndex(r => r.Contains(e.Location));
        if (!finished && e.Button == MouseButtons.Left && index >= 0 && index < animals.Count) AnimalClicked?.Invoke(animals[index]);
    }
}
