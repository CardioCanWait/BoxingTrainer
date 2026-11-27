using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// The coach choices shared by the setup tour and the training settings page: whether moves are called by name or by punch number (saved at once through
/// <see cref="VoiceCueStyleService"/>), the coach voice (<see cref="VoiceSelectionService"/>), a short sample of both (<see cref="VoiceSampleService"/>) and the
/// punch guide pop-up opened through <see cref="IAppNavigationService"/>.
/// </summary>
public partial class CoachSetupViewModel(
    VoiceCueStyleService style,
    VoiceSelectionService voices,
    VoiceSampleService samples,
    IAppNavigationService navigation,
    IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "CoachSetup";

    private TechniqueCueStyle _cueStyle = style.Handle(new GetVoiceCueStyleQuery());
    private string _selectedVoiceId = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<VoiceOption> voiceOptions = [];

    [ObservableProperty]
    private bool hasSaveFailed;

    /// <summary>Whether moves are called by name; setting it to <see langword="true"/> chooses names.</summary>
    public bool IsNames
    {
        get => _cueStyle == TechniqueCueStyle.Names;
        set
        {
            if (value)
            {
                Choose(TechniqueCueStyle.Names);
            }
        }
    }

    /// <summary>Whether the six standard punches are called by number; setting it to <see langword="true"/> chooses numbers.</summary>
    public bool IsNumbers
    {
        get => _cueStyle == TechniqueCueStyle.Numbers;
        set
        {
            if (value)
            {
                Choose(TechniqueCueStyle.Numbers);
            }
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        HasSaveFailed = false;
        Show(style.Handle(new GetVoiceCueStyleQuery()));
        try
        {
            var choices = await voices.Handle(new GetVoicesQuery(), CancellationToken.None);
            _selectedVoiceId = choices.SelectedVoiceId;
            VoiceOptions = [.. choices.Voices.Select(v => new VoiceOption(v.VoiceId, v.Speaker, v.VoiceId == _selectedVoiceId))];
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading the coach voices failed.", exception);
            VoiceOptions = [];
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SelectVoiceAsync(VoiceOption? option)
    {
        if (option is null || option.VoiceId == _selectedVoiceId)
        {
            return;
        }

        logger.Info(LogCategory, "UserAction: SelectVoice");
        HasSaveFailed = false;
        try
        {
            await voices.Handle(new SelectVoiceCommand(option.VoiceId), CancellationToken.None);
            _selectedVoiceId = option.VoiceId;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Saving the coach voice failed.", exception);
            HasSaveFailed = true;
        }

        foreach (var offered in VoiceOptions)
        {
            offered.IsSelected = offered.VoiceId == _selectedVoiceId;
        }
    }

    /// <summary>Plays the sample; tapping again replaces the one still playing.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task PlaySampleAsync()
    {
        logger.Info(LogCategory, "UserAction: PlayVoiceSample");
        try
        {
            await samples.Handle(new PlayVoiceSampleCommand(), CancellationToken.None);
        }
        catch (OperationCanceledException exception)
        {
            logger.Info(LogCategory, $"The voice sample was replaced: {exception.Message}");
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Playing the voice sample failed.", exception);
        }
    }

    [RelayCommand]
    private Task OpenGuideAsync()
    {
        logger.Info(LogCategory, "UserAction: OpenPunchGuide");
        return navigation.ShowPunchGuideAsync();
    }

    private void Choose(TechniqueCueStyle chosen)
    {
        if (chosen == _cueStyle)
        {
            return;
        }

        logger.Info(LogCategory, $"UserAction: ChooseCueStyle {chosen}");
        HasSaveFailed = false;
        try
        {
            Show(style.Handle(new SaveVoiceCueStyleCommand(chosen)));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Saving the way the coach calls moves failed.", exception);
            HasSaveFailed = true;
            Show(_cueStyle);
        }
    }

    private void Show(TechniqueCueStyle shown)
    {
        _cueStyle = shown;
        OnPropertyChanged(nameof(IsNames));
        OnPropertyChanged(nameof(IsNumbers));
    }
}
