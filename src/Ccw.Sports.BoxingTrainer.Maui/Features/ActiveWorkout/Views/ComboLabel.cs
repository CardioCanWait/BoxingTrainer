using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.Views;

/// <summary>
/// The combination on the workout screen: a <see cref="Label"/> that writes the moves of <see cref="Parts"/> one after another and colours each by its state, so the
/// move the coach is saying stands out, karaoke style. Colours are bindable so the page takes them from the shared style tokens; size and font come from the label
/// itself. It only paints what it is given; which move is current is decided by <see cref="PureComboDisplay"/>.
/// </summary>
public sealed class ComboLabel : Label
{
    /// <summary>Bindable property behind <see cref="Parts"/>.</summary>
    public static readonly BindableProperty PartsProperty =
        BindableProperty.Create(nameof(Parts), typeof(IReadOnlyList<ComboPart>), typeof(ComboLabel), null, propertyChanged: OnLookChanged);

    /// <summary>Bindable property behind <see cref="IdleColor"/>.</summary>
    public static readonly BindableProperty IdleColorProperty =
        BindableProperty.Create(nameof(IdleColor), typeof(Color), typeof(ComboLabel), Colors.White, propertyChanged: OnLookChanged);

    /// <summary>Bindable property behind <see cref="SpokenColor"/>.</summary>
    public static readonly BindableProperty SpokenColorProperty =
        BindableProperty.Create(nameof(SpokenColor), typeof(Color), typeof(ComboLabel), Colors.White, propertyChanged: OnLookChanged);

    /// <summary>Bindable property behind <see cref="CurrentColor"/>.</summary>
    public static readonly BindableProperty CurrentColorProperty =
        BindableProperty.Create(nameof(CurrentColor), typeof(Color), typeof(ComboLabel), Colors.White, propertyChanged: OnLookChanged);

    /// <summary>Bindable property behind <see cref="UpcomingColor"/>.</summary>
    public static readonly BindableProperty UpcomingColorProperty =
        BindableProperty.Create(nameof(UpcomingColor), typeof(Color), typeof(ComboLabel), Colors.Gray, propertyChanged: OnLookChanged);

    /// <summary>The moves to show.</summary>
    public IReadOnlyList<ComboPart>? Parts
    {
        get => (IReadOnlyList<ComboPart>?)GetValue(PartsProperty);
        set => SetValue(PartsProperty, value);
    }

    /// <summary>The colour of every move while the combination is not being said.</summary>
    public Color IdleColor
    {
        get => (Color)GetValue(IdleColorProperty);
        set => SetValue(IdleColorProperty, value);
    }

    /// <summary>The colour of a move already said.</summary>
    public Color SpokenColor
    {
        get => (Color)GetValue(SpokenColorProperty);
        set => SetValue(SpokenColorProperty, value);
    }

    /// <summary>The colour of the move being said.</summary>
    public Color CurrentColor
    {
        get => (Color)GetValue(CurrentColorProperty);
        set => SetValue(CurrentColorProperty, value);
    }

    /// <summary>The colour of a move still to come.</summary>
    public Color UpcomingColor
    {
        get => (Color)GetValue(UpcomingColorProperty);
        set => SetValue(UpcomingColorProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        // The spans carry their own font, so they are written again when the label's font changes.
        if (propertyName == FontSizeProperty.PropertyName || propertyName == FontFamilyProperty.PropertyName || propertyName == CharacterSpacingProperty.PropertyName)
        {
            Write();
        }
    }

    private static void OnLookChanged(BindableObject bindable, object oldValue, object newValue) => ((ComboLabel)bindable).Write();

    private void Write()
    {
        var text = new FormattedString();
        foreach (var part in Parts ?? [])
        {
            if (text.Spans.Count > 0)
            {
                // A separator belongs to the moves already said unless the move after it is still to come.
                text.Spans.Add(NewSpan(PureComboDisplay.Separator, part.State == ComboPartState.Current ? SpokenColor : ColorOf(part.State)));
            }

            text.Spans.Add(NewSpan(part.Text, ColorOf(part.State)));
        }

        FormattedText = text;
    }

    private Span NewSpan(string text, Color color) =>
        new() { Text = text, TextColor = color, FontSize = FontSize, FontFamily = FontFamily, CharacterSpacing = CharacterSpacing };

    private Color ColorOf(ComboPartState state) => state switch
    {
        ComboPartState.Spoken => SpokenColor,
        ComboPartState.Current => CurrentColor,
        ComboPartState.Upcoming => UpcomingColor,
        _ => IdleColor,
    };
}
