using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Widgets.Views;

/// <summary>
/// Draws the background colour palette of the widgets page with MAUI's own graphics (no extra drawing library): a horizontal hue gradient from red through every
/// hue and back to red, darkened towards black from top to bottom, plus a ring at the selected colour. The geometry matches <see cref="PurePaletteColor"/>, which
/// turns touch positions into colours and colours into marker positions, so what is drawn is exactly what a tap selects.
/// </summary>
public sealed class PaletteDrawable : IDrawable
{
    private static readonly Color[] HueStops =
        [Color.FromArgb("#FF0000"), Color.FromArgb("#FFFF00"), Color.FromArgb("#00FF00"), Color.FromArgb("#00FFFF"), Color.FromArgb("#0000FF"), Color.FromArgb("#FF00FF"), Color.FromArgb("#FF0000")];

    /// <summary>The selected colour as <c>#RRGGBB</c>; the ring is drawn at its palette position.</summary>
    public string SelectedColorHex { get; set; } = "#1E1E1E";

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF rect)
    {
        var hue = new LinearGradientPaint(new Point(0, 0), new Point(1, 0))
        {
            GradientStops = HueStops.Select((color, index) => new PaintGradientStop(index / (float)(HueStops.Length - 1), color)).ToArray(),
        };
        canvas.SetFillPaint(hue, rect);
        canvas.FillRectangle(rect);

        var shade = new LinearGradientPaint(new Point(0, 0), new Point(0, 1))
        {
            GradientStops = [new PaintGradientStop(0f, Colors.Transparent), new PaintGradientStop(1f, Colors.Black)],
        };
        canvas.SetFillPaint(shade, rect);
        canvas.FillRectangle(rect);

        var (x, y) = PurePaletteColor.ToPosition(SelectedColorHex);
        var centreX = rect.Left + (float)x * rect.Width;
        var centreY = rect.Top + (float)y * rect.Height;
        canvas.StrokeColor = Colors.Black;
        canvas.StrokeSize = 4;
        canvas.DrawCircle(centreX, centreY, 9);
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 2;
        canvas.DrawCircle(centreX, centreY, 9);
    }
}
