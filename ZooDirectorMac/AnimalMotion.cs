namespace ZooDirector;

// Движение отдельно от картинки: разворот зависит от маршрута, а не от
// мелких поправок, которыми животные обходят друг друга.
public sealed class AnimalMotion
{
    private double targetX, targetY, velocityX, velocityY;
    private double sinceTurn = 2;
    private double rest;
    private readonly double speed = .025 + Random.Shared.NextDouble() * .018;
    public double X { get; private set; }
    public double Y { get; private set; }
    public bool FacingLeft { get; private set; }
    public AnimalMotion(int index)
    {
        X = .12 + index % 4 * .22;
        Y = .24 + index / 4 * .23;
        NewTarget();
    }
    private void NewTarget()
    {
        targetX = .1 + Random.Shared.NextDouble() * .8;
        targetY = .13 + Random.Shared.NextDouble() * .72;
    }
    public void Move(double dt, IEnumerable<AnimalMotion> others)
    {
        if (dt <= 0) return;
        sinceTurn += dt;
        if (rest > 0) { rest -= dt; return; }
        double dx = targetX - X, dy = targetY - Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < .035)
        {
            NewTarget(); rest = .6 + Random.Shared.NextDouble() * 1.4;
            velocityX = velocityY = 0; return;
        }
        // Не чаще одного разворота за 1,4 секунды, с мёртвой зоной по X.
        bool desiredFacing = dx < 0;
        if (Math.Abs(dx) > .075 && desiredFacing != FacingLeft && sinceTurn >= 1.4)
        { FacingLeft = desiredFacing; sinceTurn = 0; }
        double vx = dx / distance * speed, vy = dy / distance * speed;
        foreach (var other in others)
        {
            if (other == this) continue;
            double ox = X - other.X, oy = Y - other.Y, square = ox * ox + oy * oy;
            if (square > .0001 && square < .04) { vx += ox / square * .004; vy += oy / square * .004; }
        }
        double length = Math.Sqrt(vx * vx + vy * vy);
        if (length > .065) { vx *= .065 / length; vy *= .065 / length; }
        double smoothing = Math.Min(1, dt * 4);
        velocityX += (vx - velocityX) * smoothing;
        velocityY += (vy - velocityY) * smoothing;
        double nextX = Math.Clamp(X + velocityX * dt, .04, .96);
        double nextY = Math.Clamp(Y + velocityY * dt, .08, .92);
        // Пруд нового фона находится в верхнем левом углу.
        if (nextX < .24 && nextY < .2) { targetX = .4; targetY = .4; return; }
        X = nextX; Y = nextY;
    }
}
