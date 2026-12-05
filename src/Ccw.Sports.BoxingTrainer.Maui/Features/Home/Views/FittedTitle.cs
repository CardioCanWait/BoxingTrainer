using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Home.Views;

/// <summary>
/// The workout title on the recommended card: it shows the whole <see cref="Text"/>, wrapped over as many lines as it needs, and makes the letters smaller only
/// when a word is too wide for the line, so long words in any language are not split. A hidden label with the same style measures the words; the size itself is
/// decided by <see cref="PureTitleFit"/>. <see cref="LargestFontSize"/> and <see cref="SmallestFontSize"/> come from the page's style tokens.
/// </summary>
public sealed class FittedTitle : ContentView
{
    /// <summary>Bindable property behind <see cref="Text"/>.</summary>
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(FittedTitle), string.Empty, propertyChanged: OnFitInputChanged);

    /// <summary>Bindable property behind <see cref="TitleStyle"/>.</summary>
    public static readonly BindableProperty TitleStyleProperty =
        BindableProperty.Create(nameof(TitleStyle), typeof(Style), typeof(FittedTitle), null, propertyChanged: OnFitInputChanged);

    /// <summary>Bindable property behind <see cref="LargestFontSize"/>.</summary>
    public static readonly BindableProperty LargestFontSizeProperty =
        BindableProperty.Create(nameof(LargestFontSize), typeof(double), typeof(FittedTitle), 0d, propertyChanged: OnFitInputChanged);

    /// <summary>Bindable property behind <see cref="SmallestFontSize"/>.</summary>
    public static readonly BindableProperty SmallestFontSizeProperty =
        BindableProperty.Create(nameof(SmallestFontSize), typeof(double), typeof(FittedTitle), 0d, propertyChanged: OnFitInputChanged);

    private readonly Label _title = new() { LineBreakMode = LineBreakMode.WordWrap };

    // Takes no room and is never seen or read out; it only measures one word at a time.
    private readonly Label _ruler = new()
    {
        LineBreakMode = LineBreakMode.NoWrap,
        HeightRequest = 0,
        Opacity = 0,
        InputTransparent = true,
        HorizontalOptions = LayoutOptions.Start,
        VerticalOptions = LayoutOptions.Start,
    };

    /// <summary>Creates the title with its hidden measuring label.</summary>
    public FittedTitle()
    {
        AutomationProperties.SetIsInAccessibleTree(_ruler, false);
        Content = new Grid { Children = { _ruler, _title } };
        _ruler.HandlerChanged += (_, _) => Fit();
    }

    /// <summary>The title to show.</summary>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The look of the title (font and case); its size is replaced by the fitted one.</summary>
    public Style? TitleStyle
    {
        get => (Style?)GetValue(TitleStyleProperty);
        set => SetValue(TitleStyleProperty, value);
    }

    /// <summary>The size used while every word fits the line.</summary>
    public double LargestFontSize
    {
        get => (double)GetValue(LargestFontSizeProperty);
        set => SetValue(LargestFontSizeProperty, value);
    }

    /// <summary>The size the title never goes below.</summary>
    public double SmallestFontSize
    {
        get => (double)GetValue(SmallestFontSizeProperty);
        set => SetValue(SmallestFontSizeProperty, value);
    }

    /// <inheritdoc />
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        Fit();
    }

    private static void OnFitInputChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var title = (FittedTitle)bindable;
        title._title.Style = title.TitleStyle;
        title._ruler.Style = title.TitleStyle;
        title._title.Text = title.Text;
        title.Fit();
    }

    private void Fit()
    {
        if (LargestFontSize <= 0)
        {
            return;
        }

        var widest = 0d;
        _ruler.FontSize = LargestFontSize;
        foreach (var word in PureTitleFit.Words(Text ?? string.Empty))
        {
            _ruler.Text = word;
            widest = Math.Max(widest, _ruler.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
        }

        _ruler.Text = string.Empty;
        _title.FontSize = PureTitleFit.FontSize(LargestFontSize, SmallestFontSize, widest, Width);
    }
}
