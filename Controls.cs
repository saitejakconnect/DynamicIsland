using System.Drawing.Drawing2D;

namespace DynamicIsland;

public static class Theme
{
    public static readonly Color Window = Color.FromArgb(24, 24, 27);
    public static readonly Color Border = Color.FromArgb(62, 61, 68);
    public static readonly Color Track = Color.FromArgb(58, 58, 64);
    public static readonly Color Text = Color.White;
    public static readonly Color Accent = Color.FromArgb(255, 20, 20);

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        float d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>Horizontal slider with a grey track, red fill and red thumb. Value is 0-100.</summary>
public class DarkSlider : Control
{
    private const int Pad = 10;
    private int _value;

    public event EventHandler? ValueChanged;

    public bool Dragging { get; private set; }

    public int Value
    {
        get => _value;
        set
        {
            value = Math.Clamp(value, 0, 100);
            if (value == _value) return;
            _value = value;
            Invalidate();
        }
    }

    public DarkSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
        Height = 28;
    }

    private void SetFromUser(int value)
    {
        value = Math.Clamp(value, 0, 100);
        if (value == _value) return;
        _value = value;
        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Dragging = true;
        Capture = true;
        SetFromUser(XToValue(e.X));
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (Dragging) SetFromUser(XToValue(e.X));
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        Dragging = false;
        Capture = false;
        base.OnMouseUp(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        SetFromUser(_value + Math.Sign(e.Delta) * 5);
        base.OnMouseWheel(e);
    }

    private int XToValue(int x) =>
        (int)Math.Round((x - Pad) * 100.0 / Math.Max(1, Width - 2 * Pad));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Window);

        float cy = Height / 2f;
        float width = Width - 2 * Pad;
        float x = Pad + width * _value / 100f;

        using var track = new SolidBrush(Theme.Track);
        using var fill = new SolidBrush(Theme.Accent);
        using var ring = new Pen(Color.FromArgb(120, 0, 0), 2);

        g.FillPath(track, Theme.Round(new RectangleF(Pad, cy - 3, width, 6), 3));
        if (x > Pad) g.FillPath(fill, Theme.Round(new RectangleF(Pad, cy - 3, x - Pad, 6), 3));
        g.FillEllipse(fill, x - 8, cy - 8, 16, 16);
        g.DrawEllipse(ring, x - 8, cy - 8, 16, 16);
    }
}
