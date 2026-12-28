using Flux.App.Services;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Flux.App.Controls;

namespace Flux.App.Views.Pages;

public partial class ThemePage : UserControl
{
    public ThemePage()
    {
        InitializeComponent();
        AddReduceEffects();
    }

    /// <summary>Plays the donut's open animation so the "reduce animations" setting can be felt right away.</summary>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        PreviewDonut.PlayOpenAnimation();
    }

    /// <summary>The sample Save button shows the same tick as the real Save buttons, but saves nothing.</summary>
    private void OnPreviewSaveClick(object? sender, RoutedEventArgs e)
    {
        PreviewSaveFeedback.Result = SaveResult.None; // So a second click plays it again.
        PreviewSaveFeedback.Result = SaveResult.Succeeded;
    }

    private void AddReduceEffects()
    {
        var store = AppHost.Get<Flux.Core.Settings.UserDataStore>();
        ReduceEffectsBox.IsChecked = store.Settings.Theme.ReduceEffects;
        ReduceEffectsBox.IsCheckedChanged += (_, _) =>
        {
            store.Settings.Theme.ReduceEffects = ReduceEffectsBox.IsChecked == true;
            LiquidGlass.ReducedEffects = store.Settings.Theme.ReduceEffects;
            store.SaveSettings();
        };
    }
}
