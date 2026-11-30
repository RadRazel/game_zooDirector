using ZooDirector;

Console.Write("Имя директора: ");
var zoo = new Зоопарк();
var director = new Директор(Console.ReadLine() ?? "", 1000, zoo);
while (!zoo.Finished)
{
    Console.WriteLine($"День {zoo.Day}/10. {director.GetName()}: {director.Money} монет. Средняя сытость: {zoo.GetAverageSatiety():F1}");
    Show(zoo.Animals);
    Show(zoo.FoodStock);
    Console.WriteLine("1 — кормить животное, 2 — купить корм, 3 — следующий день, 0 — выход");
    switch (Console.ReadLine()?.Trim())
    {
        case null or "0": return;
        case "1":
            int animal = ReadNumber("Номер животного");
            int selectedFood = ReadNumber("Номер корма");
            Console.WriteLine(animal >= 1 && animal <= zoo.Animals.Count && selectedFood >= 1 && selectedFood <= zoo.FoodStock.Count && zoo.FeedAnimal(zoo.Animals[animal-1], zoo.FoodStock[selectedFood-1])
                ? "Животное поело." : "Проверьте выбор, сытость и запасы.");
            break;
        case "2":
            int food = ReadNumber("Номер корма");
            int count = ReadNumber("Количество порций");
            Console.WriteLine(food >= 1 && food <= zoo.FoodStock.Count && director.BuyFood(zoo.FoodStock[food-1], count)
                ? "Запас пополнен." : "Покупка не удалась.");
            break;
        case "3": zoo.NextDay(); break;
    }
}
Console.WriteLine(zoo.Animals.Count == 0 ? "Все животные погибли." : "Победа! Прошло 10 дней.");

static int ReadNumber(string prompt)
{
    Console.Write(prompt + ": ");
    return int.TryParse(Console.ReadLine(), out int value) ? value : 0;
}
static void Show<T>(IReadOnlyList<T> items)
{
    for (int i = 0; i < items.Count; i++) Console.WriteLine($"{i+1}. {items[i]}");
}
