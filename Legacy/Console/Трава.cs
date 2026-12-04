namespace ZooDirector;

public sealed class Трава : Корм
{
    public Трава() : base(25) { }
    public override int NutritionFor(Животное animal) => animal switch { Слон => 60, Обезьяна => 25, _ => 0 };
}
