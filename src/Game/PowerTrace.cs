using Godot;

public partial class PowerTrace : Control
{
    private readonly Queue<(ulong Second, double? Watts)> points = new();
    private ulong? last;
    public void Reset() { points.Clear(); last = null; QueueRedraw(); }

    public void Observe(double? watts)
    {
        ulong now = Time.GetTicksMsec() / 1000;
        if (last == now) return;
        last = now;
        points.Enqueue((now, watts));
        while (points.Count > 0 && now - points.Peek().Second >= 120) points.Dequeue();
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#11272e"));
        double scale = Math.Max(100, Math.Ceiling(points.Select(p => p.Watts ?? 0).DefaultIfEmpty().Max() / 50) * 50);
        for (int i = 1; i < 4; i++)
        {
            float y = Size.Y * i / 4;
            DrawLine(new(0, y), new(Size.X, y), new Color("#244049"));
        }
        (ulong Second, Vector2 P)? prev = null;
        foreach (var point in points)
        {
            if (point.Watts is not {} watts) { prev = null; continue; }
            float x = Size.X * (119 - (last!.Value - point.Second)) / 119f;
            float y = (Size.Y - 4) * (1 - (float)Math.Clamp(watts / scale, 0, 1)) + 2;
            Vector2 pos = new(x, y);
            if (prev is {} p && point.Second == p.Second + 1)
                DrawLine(p.P, pos, new Color("#66dfbc"), 3, true);
            else DrawCircle(pos, 2, new Color("#66dfbc"));
            prev = (point.Second, pos);
        }
    }
}
