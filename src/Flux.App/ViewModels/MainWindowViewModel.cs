// Main (settings) window: left navigation + current page.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flux.App.Services;
using Flux.App.ViewModels.Pages;
using Flux.Core.Localization;
using Flux.Core.Platform;
using Flux.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flux.App.ViewModels;

/// <summary>Navigation entry. <see cref="Title"/> follows the UI language.</summary>
public sealed partial class NavItem(string key, string titleKey, string iconKey, Type pageType) : ObservableObject
{
    public string Key { get; } = key;
    public string TitleKey { get; } = titleKey;
    public Geometry? Icon { get; } = Application.Current?.FindResource(iconKey) as Geometry;
    public Type PageType { get; } = pageType;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Tip))]
    private string _title = "";

    /// <summary>The navigation is collapsed to icons: the title is hidden and shown as a tooltip instead.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Tip), nameof(ShowTitle))]
    private bool _collapsed;

    public bool ShowTitle => !Collapsed;

    /// <summary>The tooltip: the title while collapsed (no text is shown then), else none.</summary>
    public string? Tip => Collapsed ? Title : null;

    /// <summary>The navigation entry this page is a tab of; empty for an entry of its own.</summary>
    public string Parent { get; init; } = "";

    /// <summary>The label on the page's tab, when it differs from the navigation's title.</summary>
    public string TabKey { get; init; } = "";

    [ObservableProperty] private string _tabTitle = "";

    /// <summary>False for pages reached from another page.</summary>
    public bool IsListed { get; init; } = true;

    public void Refresh(ILocalizer loc)
    {
        Title = loc[TitleKey];
        TabTitle = loc[TabKey.Length > 0 ? TabKey : TitleKey];
    }
}

/// <summary>
/// One per main window (<see cref="WindowService.ShowMain"/>); disposed with it, which drops its subscriptions on the
/// long-lived services and the current page.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly ILocalizer _loc;
    private readonly UserDataStore _store;
    private readonly ILogger _log;
    private readonly Func<Type, ObservableObject> _createPage;
    private bool _disposed;

    /// <summary>Width of the navigation with its titles, and collapsed to icons.</summary>
    private const double NavExpandedWidth = 264;
    private const double NavCollapsedWidth = 68;

    /// <summary>The repository, for the GitHub button above the version.</summary>
    public string RepositoryUrl => UpdateService.RepositoryUrl;

    public MainWindowViewModel(IServiceProvider services, ILocalizer loc, UpdateService updates, UserDataStore store)
        : this(services, loc, updates, store, services.GetService<ILogger<MainWindowViewModel>>() ?? (ILogger)NullLogger.Instance,
            type => (ObservableObject)ActivatorUtilities.CreateInstance(services, type))
    {
    }

    /// <summary><paramref name="createPage"/> builds a page's view model from its type (tests pass one that throws).</summary>
    internal MainWindowViewModel(IServiceProvider services, ILocalizer loc, UpdateService updates, UserDataStore store,
        ILogger log, Func<Type, ObservableObject> createPage)
    {
        _loc = loc;
        _store = store;
        _log = log;
        _createPage = createPage;
        _isNavCollapsed = store.Settings.NavCollapsed;
        Updates = updates;
        updates.PropertyChanged += OnUpdatesChanged;
        RefreshVersionTexts();
        Items =
        [
            new("home", "nav.home", "Icon.Home", typeof(HomePageViewModel)),
            new("convert", "flux.nav.tools", "Icon.Refresh", typeof(ConvertPageViewModel)) { TabKey = "flux.nav.convert" },
            new("compress", "flux.nav.compress", "Icon.Minus", typeof(CompressPageViewModel)) { Parent = "convert", IsListed = false },
            new("pdf", "flux.nav.pdf", "Icon.File", typeof(PdfToolsPageViewModel)) { Parent = "convert", IsListed = false },
            new("toolbar", "flux.nav.donut", "Icon.Donut", typeof(ToolbarPageViewModel)) { TabKey = "flux.tab.toolbar" },
            new("presets", "nav.presets", "Icon.Tune", typeof(PresetsPageViewModel)) { Parent = "toolbar", IsListed = false },
            new("triggers", "flux.tab.shortcuts", "Icon.Keyboard", typeof(TriggersPageViewModel)) { Parent = "toolbar", IsListed = false },
            // Hidden by the administrator policy that turns AI off (#1592): nothing can be downloaded or set up there.
            .. AiPolicy.DisablesAi ? Array.Empty<NavItem>() : [new NavItem("engines", "nav.engines", "Icon.Engine", typeof(EnginesPageViewModel))],
            new("general", "flux.nav.settings", "Icon.Settings", typeof(GeneralPageViewModel)) { TabKey = "flux.tab.general" },
            new("theme", "flux.tab.appearance", "Icon.Palette", typeof(ThemePageViewModel)) { Parent = "general", IsListed = false },
            new("about", "nav.about", "Icon.Info", typeof(AboutPageViewModel)),
            // Reached from Home and Settings, not listed in the navigation.
            new("history", "flux.nav.history", "Icon.Undo", typeof(HistoryPageViewModel)) { IsListed = false },
            new("fields", "nav.fields", "Icon.Shapes", typeof(FieldsPageViewModel)) { IsListed = false },
        ];
        foreach (var item in Items)
        {
            item.Refresh(loc);
            item.Collapsed = _isNavCollapsed;
        }
        _groups = Items.Where(i => i.Parent.Length == 0).ToDictionary(
            head => head.Key, head => (IReadOnlyList<NavItem>)Items.Where(i => i == head || i.Parent == head.Key).ToList());
        loc.LanguageChanged += OnLanguageChanged;
        _selectedItem = Items[0];
        _currentPage = CreatePage(Items[0]);
    }

    public IReadOnlyList<NavItem> Items { get; }

    private readonly Dictionary<string, IReadOnlyList<NavItem>> _groups;

    /// <summary>The navigation entry to highlight: the selected page's own, or the one it is a tab of.</summary>
    public NavItem? NavSelection
    {
        get => Items.First(i => i.Key == HeadKey(SelectedItem));
        set
        {
            if (value is not null && value.Key != HeadKey(SelectedItem))
                SelectedItem = value;
        }
    }

    /// <summary>The pages that share the selected navigation entry, shown as tabs above the page.</summary>
    public IReadOnlyList<NavItem> Tabs => _groups.GetValueOrDefault(HeadKey(SelectedItem)) ?? [];

    public bool HasTabs => Tabs.Count > 1;

    private static string HeadKey(NavItem item) => item.Parent.Length > 0 ? item.Parent : item.Key;

    /// <summary>The navigation shows only icons (with tooltips), as the user left it (<see cref="AppSettings.NavCollapsed"/>).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NavWidth), nameof(NavPadding), nameof(NavToggleTip))]
    private bool _isNavCollapsed;

    public double NavWidth => IsNavCollapsed ? NavCollapsedWidth : NavExpandedWidth;

    /// <summary>Room around the navigation's content; less when collapsed, so an icon fits the rail.</summary>
    public Thickness NavPadding => new(IsNavCollapsed ? 10 : 14, 16);

    /// <summary>Tooltip and screen-reader name of the button that collapses or expands the navigation.</summary>
    public string NavToggleTip => _loc[IsNavCollapsed ? "nav.expand" : "nav.collapse"];

    [RelayCommand]
    private void SetTheme(string mode)
    {
        _store.Settings.Theme.Mode = Enum.Parse<ThemeMode>(mode);
        _store.SaveSettings(); // applies the theme app-wide
    }

    [RelayCommand]
    private void ToggleNav() => IsNavCollapsed = !IsNavCollapsed;

    partial void OnIsNavCollapsedChanged(bool value)
    {
        foreach (var item in Items)
            item.Collapsed = value;
        _store.SaveNavCollapsed(value);
    }

    /// <summary>Update state for the bottom of the navigation (version, "update available" button).</summary>
    public UpdateService Updates { get; }

    [ObservableProperty] private NavItem _selectedItem;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageScroll))]
    private ObservableObject _currentPage;

    /// <summary>
    /// Pages scroll as a whole, except pages that fit the window height and scroll their own parts
    /// (<see cref="IFitsWindowHeight"/>, e.g. the presets list and editor).
    /// </summary>
    public ScrollBarVisibility PageScroll => CurrentPage is IFitsWindowHeight ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
    [ObservableProperty] private string _versionText = "";
    [ObservableProperty] private string _updateText = "";
    [ObservableProperty] private string _updateTip = "";

    /// <summary>Downloads and runs the new installer (or opens the download page in a portable copy).</summary>
    [RelayCommand]
    private Task DownloadUpdate() => AppHost.Get<WindowService>().StartUpdateAsync(Updates);

    private void OnUpdatesChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (UpdateTexts.Affects(e.PropertyName))
            RefreshVersionTexts();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        foreach (var item in Items)
            item.Refresh(_loc);
        OnPropertyChanged(nameof(NavToggleTip));
        RefreshVersionTexts();
        CurrentPage = CreatePage(SelectedItem); // rebuild so code-generated labels update too
    }

    private void RefreshVersionTexts()
    {
        VersionText = _loc.Format("about.version", UpdateService.CurrentVersion);
        UpdateText = UpdateTexts.Short(Updates, _loc);
        var changes = UpdateTexts.Changes(Updates, _loc);
        UpdateTip = UpdateTexts.Status(Updates, _loc)
                    ?? $"{_loc[$"update.level.{Updates.Level}"]}{Environment.NewLine}{(changes.Length > 0 ? changes + Environment.NewLine : "")}{_loc[UpdateTexts.HowKey]}";
    }

    public void Navigate(string key)
    {
        var item = Items.FirstOrDefault(i => i.Key == key);
        if (item is not null)
            SelectedItem = item;
    }

    // Pages are recreated on every visit so they always reflect the latest settings. A navigation list that loses its
    // selection keeps the open page (Choices.Restore).
    partial void OnSelectedItemChanged(NavItem? oldValue, NavItem newValue)
    {
        if (Choices.Restore(oldValue, newValue, v => SelectedItem = v))
            return;
        OnPropertyChanged(nameof(Tabs));
        OnPropertyChanged(nameof(HasTabs));
        OnPropertyChanged(nameof(NavSelection));
        CurrentPage = CreatePage(newValue);
    }

    // Old pages may hold event subscriptions on long-lived services.
    partial void OnCurrentPageChanged(ObservableObject? oldValue, ObservableObject newValue) => (oldValue as IDisposable)?.Dispose();

    // A page that throws while it is built (its view model here, its view in ViewLocator) would otherwise be lost inside
    // the navigation's binding: the old page stayed on screen and the log said nothing (#1327).
    private ObservableObject CreatePage(NavItem item)
    {
        try
        {
            return _createPage(item.PageType);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Could not open the {Page} page", item.Key);
            return new ErrorPageViewModel(item.Title);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Updates.PropertyChanged -= OnUpdatesChanged;
        _loc.LanguageChanged -= OnLanguageChanged;
        (CurrentPage as IDisposable)?.Dispose();
    }
}
