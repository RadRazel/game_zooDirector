namespace ZooDirector;

public class ГлавнаяФорма : Form
{
    private Зоопарк zoo = new();
    private Директор director;
    private readonly TextBox name = new() { Text = "Директор", Width = 160 };
    private readonly Panel residents = new() { Width = 610, Height = 260, BackColor = Color.Honeydew };
    private readonly System.Windows.Forms.Timer movement = new() { Interval = 800 };
    private readonly ComboBox foods = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 235 };
    private readonly NumericUpDown amount = new() { Minimum = 1, Maximum = 1000, Width = 70 };
    private readonly Label status = new() { AutoSize = true };
    private readonly Label message = new() { AutoSize = true };
    private readonly Button buy = new() { Text = "Купить", AutoSize = true };
    private readonly Button next = new() { Text = "Следующий день", AutoSize = true };

    public ГлавнаяФорма()
    {
        Text = "Директор зоопарка";
        ClientSize = new Size(670, 580);
        AutoScroll = true;
        director = new Директор(name.Text, 1000, zoo);
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
        Controls.Add(panel);
        var restart = new Button { Text = "Начать заново", AutoSize = true };
        restart.Click += (_, _) => {
            zoo = new Зоопарк();
            director = new Директор(name.Text, 1000, zoo);
            RefreshState("Купите корм и нажмите на животное.");
        };
        panel.Controls.Add(Row(new Label { Text = "Имя директора", AutoSize = true }, name, restart));
        panel.Controls.Add(status);
        panel.Controls.Add(new Label { Text = "Нажмите на животное, чтобы покормить", AutoSize = true });
        panel.Controls.Add(residents);
        panel.Controls.Add(new Label { Text = "Магазин — запас корма и цена одной порции", AutoSize = true });
        panel.Controls.Add(Row(foods, amount, buy));
        panel.Controls.Add(next);
        panel.Controls.Add(message);
        buy.Click += (_, _) => RefreshState(foods.SelectedItem is Корм food && director.BuyFood(food, (int)amount.Value)
            ? "Запас пополнен." : "Не хватает денег.");
        next.Click += (_, _) => { zoo.NextDay(); RefreshState("Прошёл день."); };
        RefreshState("Купите корм и нажмите на животное.");
        movement.Tick += (_, _) => {
            if (zoo.Finished) return;
            int index = 0;
            foreach (Control button in residents.Controls)
            {
                button.Location = new Point((index % 2) * 300 + Random.Shared.Next(0, 10),
                    (index / 2) * 80 + Random.Shared.Next(0, 15));
                index++;
            }
        };
        movement.Start();
    }
    private static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        row.Controls.AddRange(controls);
        return row;
    }
    private void RefreshState(string text)
    {
        status.Text = $"День {Math.Min(zoo.Day, Зоопарк.LastDay)}/10. {director.GetName()}: {director.Money} монет. Средняя сытость: {zoo.GetAverageSatiety():F1}";
        int selected = Math.Max(0, foods.SelectedIndex);
        foods.Items.Clear();
        foods.Items.AddRange(zoo.FoodStock.Cast<object>().ToArray());
        foods.SelectedIndex = selected;
        while (residents.Controls.Count > 0) residents.Controls[0].Dispose();
        foreach (var animal in zoo.Animals)
        {
            int index = residents.Controls.Count;
            var button = new Button { Text = animal.ToString(), Size = new Size(285, 65),
                Location = new Point(index % 2 * 300, index / 2 * 80), Enabled = !zoo.Finished };
            button.Click += (_, _) => ChooseFood(animal);
            residents.Controls.Add(button);
        }
        buy.Enabled = next.Enabled = !zoo.Finished;
        message.Text = zoo.Finished ? (zoo.Animals.Count == 0 ? "Все животные погибли." : "Победа! Прошло 10 дней.") : text;
    }

    private void ChooseFood(Животное animal)
    {
        using var dialog = new Form { Text = animal.ToString(), ClientSize = new Size(480, 240), StartPosition = FormStartPosition.CenterParent };
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(12) };
        dialog.Controls.Add(panel);
        foreach (var food in zoo.FoodStock)
        {
            bool suitable = food.NutritionFor(animal) > 0;
            string reason = !suitable ? "не подходит" : animal.IsFull ? "животное сыто" : food.Amount == 0 ? "нет в запасе" : "покормить";
            var button = new Button { Width = 445, Height = 55,
                Text = $"{food.GetType().Name} — {food.Amount} порц. • {reason}",
                Enabled = suitable && !animal.IsFull && food.Amount > 0 && !zoo.Finished };
            button.Click += (_, _) => {
                bool success = zoo.FeedAnimal(animal, food);
                RefreshState(success ? "Животное поело." : "Кормление не удалось.");
                dialog.Close();
            };
            panel.Controls.Add(button);
        }
        dialog.ShowDialog(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) movement.Dispose();
        base.Dispose(disposing);
    }
}
