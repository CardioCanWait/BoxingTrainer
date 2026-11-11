namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Widgets.Views;

/// <summary>Draws the light and dark chequerboard that sits behind the semi-transparent colour preview, so the user can see how much of the background shows through.</summary>
public sealed class TransparencyGridDrawable : IDrawable
{
    /// <summary>The edge length of one square, in device-independent units.</summary>
    public float CellSize { get; set; } = 8f;

    /// <summary>The colour of the even squares.</summary>
    public Color LightColor { get; set; } = Colors.White;

    /// <summary>The colour of the odd squares.</summary>
    public Color DarkColor { get; set; } = Colors.Black.WithAlpha(0.2f);

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var size = Math.Max(2f, CellSize);
        var columns = (int)Math.Ceiling(dirtyRect.Width / size);
        var rows = (int)Math.Ceiling(dirtyRect.Height / size);
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                canvas.FillColor = (row + column) % 2 == 0 ? LightColor : DarkColor;
                canvas.FillRectangle(dirtyRect.Left + column * size, dirtyRect.Top + row * size, size, size);
            }
        }
    }
}
