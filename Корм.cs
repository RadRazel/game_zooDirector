namespace ZooDirector;

public abstract class Корм
{
    public int Amount { get; private set; }
    private readonly int basePrice;
    public int UnitPrice { get; private set; }
    protected Корм(int price) => UnitPrice = basePrice = price;
    public void UpdatePrice(int percent) => UnitPrice = Math.Max(1, basePrice * percent / 100);
    public abstract int NutritionFor(Животное animal);
    public void Add(int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Amount = checked(Amount + amount);
    }
    public bool TakeOne()
    {
        if (Amount == 0) return false;
        Amount--;
        return true;
    }
    public override string ToString() => $"{GetType().Name}: {Amount} порц., цена {UnitPrice}";
}
