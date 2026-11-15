namespace Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.Views;

/// <summary>
/// A circular progress ring drawn with MAUI's own graphics (no extra drawing library): a dim full-circle track with a bright arc over it that grows clockwise from the
/// top as <see cref="Progress"/> goes from 0 to 1, with a soft wider glow under the arc. It is a plain <see cref="GraphicsView"/> that draws itself, so the Active
/// workout page places the clock text over it in a Grid. Colours and thickness are bindable so the page takes them from the shared style tokens and switches the arc
/// colour with the pace tone; the ring itself never reads a view model.
/// </summary>
public sealed class TimerRing : GraphicsView, IDrawable
{
    /// <summary>Bindable property behind <see cref="Progress"/>.</summary>
    public static readonly BindableProperty ProgressProperty =
        BindableProperty.Create(nameof(Progress), typeof(double), typeof(TimerRing), 0d, propertyChanged: OnAppearanceChanged);

    /// <summary>Bindable property behind <see cref="RingColor"/>.</summary>
    public static readonly BindableProperty RingColorProperty =
        BindableProperty.Create(nameof(RingColor), typeof(Color), typeof(TimerRing), Colors.White, propertyChanged: OnAppearanceChanged);

    /// <summary>Bindable property behind <see cref="TrackColor"/>.</summary>
    public static readonly BindableProperty TrackColorProperty =
        BindableProperty.Create(nameof(TrackColor), typeof(Color), typeof(TimerRing), Colors.Gray, propertyChanged: OnAppearanceChanged);

    /// <summary>Bindable property behind <see cref="Thickness"/>.</summary>
    public static readonly BindableProperty ThicknessProperty =
        BindableProperty.Create(nameof(Thickness), typeof(double), typeof(TimerRing), 12d, propertyChanged: OnAppearanceChanged);

    /// <summary>Creates the ring; it draws itself.</summary>
    public TimerRing()
    {
        Drawable = this;
    }

    /// <summary>How much of the ring is filled, from 0 (empty) to 1 (full); values outside that range are clamped.</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>The colour of the growing arc.</summary>
    public Color RingColor
    {
        get => (Color)GetValue(RingColorProperty);
        set => SetValue(RingColorProperty, value);
    }

    /// <summary>The colour of the full-circle track under the arc.</summary>
    public Color TrackColor
    {
        get => (Color)GetValue(TrackColorProperty);
        set => SetValue(TrackColorProperty, value);
    }

    /// <summary>The stroke width of the track and the arc, in device-independent units.</summary>
    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF rect)
    {
        var stroke = (float)Thickness;
        var glow = stroke * 2.2f;
        var diameter = Math.Min(rect.Width, rect.Height) - glow;
        if (diameter <= 0)
        {
            return;
        }

        var x = rect.Left + (rect.Width - diameter) / 2f;
        var y = rect.Top + (rect.Height - diameter) / 2f;

        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeSize = stroke;
        canvas.StrokeColor = TrackColor;
        canvas.DrawEllipse(x, y, diameter, diameter);

        var progress = (float)Math.Clamp(Progress, 0d, 1d);
        if (progress <= 0f)
        {
            return;
        }

        // Angles run counter-clockwise from 3 o'clock; start at 12 o'clock (90) and sweep clockwise.
        var endAngle = 90f - 360f * progress;
        canvas.StrokeSize = glow;
        canvas.StrokeColor = RingColor.WithAlpha(0.18f);
        canvas.DrawArc(x, y, diameter, diameter, 90f, endAngle, true, false);
        canvas.StrokeSize = stroke;
        canvas.StrokeColor = RingColor;
        canvas.DrawArc(x, y, diameter, diameter, 90f, endAngle, true, false);
    }

    private static void OnAppearanceChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((TimerRing)bindable).Invalidate();
}
