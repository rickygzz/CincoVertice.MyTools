using CincoVertice.Common.Application.Calculator.Setup;
using CincoVertice.Common.Application.Scripting;
using CincoVertice.Common.Application.Scripting.Services;
using CincoVertice.Common.Application.Setup;
using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.MyTools.Ui.Calculator.Interfaces;
using CincoVertice.MyTools.Ui.Calculator.Services;
using CincoVertice.MyTools.Ui.Calculator.Views;
using CincoVertice.Common.Application.CodeStandard.Models;
using CincoVertice.MyTools.Ui.CodeReview.Interfaces;
using CincoVertice.MyTools.Ui.CodeReview.Services;
using CincoVertice.MyTools.Ui.CodeReview.Views;
using CincoVertice.MyTools.Ui.ConfigEditor.Interfaces;
using CincoVertice.MyTools.Ui.ConfigEditor.Services;
using CincoVertice.MyTools.Ui.Diagramming.Interfaces;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Help.Interfaces;
using CincoVertice.MyTools.Ui.Help.Services;
using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.SettingsBackup.Presenters;
using CincoVertice.MyTools.Ui.SettingsBackup.Services;
using CincoVertice.MyTools.Ui.Setup;
using CincoVertice.MyTools.Ui.Shell.Interfaces;
using CincoVertice.MyTools.Ui.Shell.Presenters;
using CincoVertice.MyTools.Ui.Shell.Services;
using CincoVertice.MyTools.Ui.Shell.Views;
using CincoVertice.MyTools.Ui.Snipping.Interfaces;
using CincoVertice.MyTools.Ui.Snipping.Services;
using CincoVertice.MyTools.Ui.Spotlight.Presenters;
using CincoVertice.MyTools.Ui.Spotlight.Views;
using CincoVertice.MyTools.Ui.Win.Calculator;
using CincoVertice.MyTools.Ui.Win.Calculator.Actions;
using CincoVertice.MyTools.Ui.Win.ColorPicker.Actions;
using CincoVertice.MyTools.Ui.Win.ColorPicker.Services;
using CincoVertice.MyTools.Ui.Win.CodeReview;
using CincoVertice.MyTools.Ui.Win.CodeReview.Actions;
using CincoVertice.MyTools.Ui.Win.CodeReview.Services;
using CincoVertice.MyTools.Ui.Win.ConfigEditor.Services;
using CincoVertice.MyTools.Ui.Win.Diagramming.Actions;
using CincoVertice.MyTools.Ui.Win.Diagramming.Services;
using CincoVertice.MyTools.Ui.Win.Diff.Actions;
using CincoVertice.MyTools.Ui.Win.Help.Actions;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.HotkeyEditor.Actions;
using CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.Win.Hotstrings.Services;
using CincoVertice.MyTools.Ui.Win.JsonEditor.Actions;
using CincoVertice.MyTools.Ui.Win.Keyboard.Actions;
using CincoVertice.MyTools.Ui.Win.Keyboard.Services;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Actions;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Notes.Actions;
using CincoVertice.MyTools.Ui.Win.Notes.Services;
using CincoVertice.MyTools.Ui.Win.RegexTester.Actions;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Actions;
using CincoVertice.MyTools.Ui.Win.VideoEditor.Services;
using CincoVertice.MyTools.Ui.Win.Scripting.Actions;
using CincoVertice.MyTools.Ui.Win.Scripting.Services;
using CincoVertice.MyTools.Ui.Win.SettingsBackup.Actions;
using CincoVertice.MyTools.Ui.Win.SettingsBackup.Services;
using CincoVertice.MyTools.Ui.Win.Shell;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using CincoVertice.MyTools.Ui.Win.Shell.Services.Config;
using CincoVertice.MyTools.Ui.Win.Snipping.Actions;
using CincoVertice.MyTools.Ui.Win.Snipping.Services;
using CincoVertice.MyTools.Ui.Win.Spotlight;
using CincoVertice.MyTools.Ui.Win.Spotlight.Actions;
using CincoVertice.MyTools.Ui.Win.Spotlight.Services;
using CincoVertice.MyTools.Ui.Win.TextTransform.Actions;
using CincoVertice.MyTools.Ui.Win.Zones;
using CincoVertice.MyTools.Ui.Win.Zones.Actions;
using CincoVertice.MyTools.Ui.Win.Zones.Services;
using CincoVertice.MyTools.Ui.Zones.Interfaces;
using CincoVertice.MyTools.Ui.Zones.Models;
using CincoVertice.MyTools.Ui.Zones.Presenters;
using CincoVertice.MyTools.Ui.Zones.Services;
using CincoVertice.MyTools.Ui.Zones.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CincoVertice.MyTools.Ui.Win.Setup;

public static class UiWinSetupExtensions
{
    // At sign-in, the network may not be up yet
    private static readonly TimeSpan UpdateCheckStartDelay = TimeSpan.FromMinutes(1);

    private static string UpdateSettingsFilePath { get; } =
        Path.Combine(AppContext.BaseDirectory, "config", "updates.json");

    /// <summary>
    ///     Where the app's releases are: the csproj's &lt;RepositoryUrl&gt;, which the build writes in it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The csproj has none.</exception>
    public static string RepositoryUrl =>
        AppVersion.RepositoryUrlOf(typeof(TrayApplicationContext).Assembly)
        ?? throw new InvalidOperationException("The app was built without a <RepositoryUrl> in its csproj.");

    public static IServiceCollection AddMyToolsUiWinLayer(this IServiceCollection services)
    {
        services.AddSingleton<TrayApplicationContext>();
        services.AddSingleton<ITrayView>(sp => sp.GetRequiredService<TrayApplicationContext>());

        services.AddSingleton<MainForm>();
        services.AddSingleton(sp =>
        {
            var calculator = new CalculatorForm();
            sp.GetRequiredService<HelpWindowService>().OpenOnF1(calculator, () => HelpTopics.Calculator);

            return calculator;
        });
        services.AddSingleton<ICalculatorView>(sp => sp.GetRequiredService<CalculatorForm>());

        // The lines entered, which Up brings back, kept from one run to the next in config\calculator.json
        services.AddSingleton<ICalculatorRecallStore>(_ => new JsonFileCalculatorRecallStore(
            Path.Combine(AppContext.BaseDirectory, "config", "calculator.json")));

        services.AddSingleton<GlobalHotkeyService>();
        services.AddSingleton<IHotkeyRegistrar>(sp => sp.GetRequiredService<GlobalHotkeyService>());
        services.AddSingleton<IHotkeyPause>(sp => sp.GetRequiredService<GlobalHotkeyService>());
        services.AddSingleton<IStartWithWindows>(_ => StartWithWindowsService.ForCurrentUser());

        // Releases are on GitHub, in the csproj's <RepositoryUrl>; looking at start is a setting, off until turned on
        services.AddSingleton<IUpdatesView>(sp => sp.GetRequiredService<TrayApplicationContext>());
        services.AddSingleton<IReleaseSource>(_ => new GitHubReleaseSource(
            new HttpClient { Timeout = TimeSpan.FromSeconds(15) },
            RepositoryUrl,
            AppVersion.Of(typeof(TrayApplicationContext).Assembly)));
        services.AddSingleton<IUpdateSettingsStore>(_ => new JsonFileUpdateSettingsStore(UpdateSettingsFilePath));
        services.AddSingleton(sp => new UpdatesPresenter(
            sp.GetRequiredService<IUpdatesView>(),
            sp.GetRequiredService<IReleaseSource>(),
            sp.GetRequiredService<IUpdateSettingsStore>(),
            AppVersion.Of(typeof(TrayApplicationContext).Assembly),
            UpdateCheckStartDelay));
        services.AddSingleton<AppIconService>();
        services.AddSingleton<MouseMoveSimulator>();
        services.AddSingleton<AwakeKeeper>();
        services.AddSingleton<CodeReviewWindowService>();
        services.AddSingleton<CheckFolderAction>();
        services.AddSingleton<FixFolderAction>();

        // Which fixers Fix folder runs, chosen in the tray menu
        services.AddSingleton<IFixerSelectionStore>(_ => new JsonFileFixerSelectionStore(
            Path.Combine(AppContext.BaseDirectory, "config", "fixers.json")));
        services.AddSingleton(sp => new FixerSelection(
            sp.GetRequiredService<IFixerSelectionStore>(),
            CodeLanguageModel.All));
        services.AddSingleton<ShowCalculatorAction>();
        services.AddSingleton<ToggleActivityAction>();
        // Whether keeping awake was on, turned on again at start: config\keepawake.json
        services.AddSingleton<IKeepAwakeStore>(_ =>
            new JsonFileKeepAwakeStore(Path.Combine(AppContext.BaseDirectory, "config", "keepawake.json")));
        services.AddSingleton<ToggleKeepAwakeAction>();
        services.AddSingleton<EditHotkeysAction>();

        // The hotkeys window; the actions and the hotkeys asked when it opens, as both read the catalog that holds it
        services.AddSingleton(sp => new HotkeyEditorWindowService(
            () => sp.GetRequiredService<AppActionCatalog>().GetActions().ToList(),
            sp.GetRequiredService<HotkeyConfigService>(),
            () => sp.GetRequiredService<IHotkeyPause>(),
            sp.GetRequiredService<ConfigEditorWindowService>(),
            sp.GetRequiredService<AppIconService>(),
            sp.GetRequiredService<HelpWindowService>()));
        services.AddSingleton<OpenHotkeyEditorAction>();
        services.AddSingleton<EditActivitySettingsAction>();
        services.AddSingleton<OpenScriptsFolderAction>();
        services.AddSingleton<EditScriptsAction>();

        // The actions are read when they're needed, because some of them open this editor
        services.AddSingleton<IEditableFileStore, EditableFileStore>();
        services.AddSingleton<IEditableFileCatalog>(sp => new EditableFileCatalog(
            sp.GetRequiredService<HotkeyConfigService>(),
            sp.GetRequiredService<ActivitySettingsService>(),
            sp.GetRequiredService<StartupConfigService>(),
            sp.GetRequiredService<ZonesConfigService>(),
            sp.GetRequiredService<RecordingSettingsService>(),
            sp.GetRequiredService<HotstringsConfigService>(),
            () => sp.GetRequiredService<AppActionCatalog>().GetActions().ToList(),
            ScriptCatalog.FolderPath));
        services.AddSingleton<IEditableFileLanguage>(sp => new EditableFileLanguage(
            () => sp.GetRequiredService<AppActionCatalog>().GetActions().Select(action => action.Name).ToList(),
            () => MostZones(sp.GetRequiredService<ZonesConfigService>().LoadResult().Layouts),
            () =>
            [
                .. ScriptCatalog.GetScriptFiles(ScriptCatalog.FolderPath)
                    .Where(ScriptCatalog.IsLibrary)
                    .Select(Path.GetFileNameWithoutExtension)
                    .OfType<string>(),
            ],
            () => [.. sp.GetRequiredService<IZoneDesktop>().GetMonitors().Select(monitor => monitor.Bounds)]));
        // The hotkeys window asked for when its button is clicked: it takes this service, for its Edit as text
        services.AddSingleton(sp => new ConfigEditorWindowService(
            sp.GetRequiredService<IEditableFileCatalog>(),
            sp.GetRequiredService<IEditableFileStore>(),
            sp.GetRequiredService<IEditableFileLanguage>(),
            sp.GetRequiredService<AppIconService>(),
            sp.GetRequiredService<HelpWindowService>(),
            () => sp.GetRequiredService<HotkeyEditorWindowService>().Open()));
        services.AddSingleton<ScreenSnipper>();
        services.AddSingleton<ITextRecognizer, WindowsTextRecognizer>();
        services.AddSingleton<ISnipEditorSettingsStore>(_ =>
            new JsonFileSnipEditorSettingsStore(SnipAndEditAction.SettingsFilePath));
        // The area snipped last, which an adjusted snip starts at: config\snipping.json
        services.AddSingleton<ISnipAreaStore>(_ =>
            new JsonFileSnipAreaStore(Path.Combine(AppContext.BaseDirectory, "config", "snipping.json")));
        services.AddSingleton<SnipEditorWindowService>();
        services.AddSingleton<SnipRegionAction>();
        services.AddSingleton<SnipAndEditAction>();
        services.AddSingleton<SnipTextAction>();
        services.AddSingleton(_ => new RecordingSettingsService(RecordingSettingsService.DefaultFilePath));
        services.AddSingleton<RecordScreenAction>();
        services.AddSingleton<ScreenColorPicker>();
        services.AddSingleton<ColorWindowService>();
        services.AddSingleton<PickColorAction>();
        services.AddSingleton<IDiagramFileStore, SvgDiagramFileStore>();
        services.AddSingleton<IDiagramTextOutliner, GdiTextOutliner>();
        services.AddSingleton<IDiagramImageRasterizer, Direct2DImageRasterizer>();
        services.AddSingleton<IDiagramImageCatalog>(_ =>
            new FolderDiagramImageCatalog(OpenDiagramEditorAction.ImagesFolder, OpenDiagramEditorAction.LibraryFolder));
        services.AddSingleton<IDiagramPdfExporter, PdfDiagramExporter>();
        services.AddSingleton<IDiagramPngExporter, PngDiagramExporter>();
        services.AddSingleton<IDiagramEditorSettingsStore>(_ =>
            new JsonFileDiagramEditorSettingsStore(
                OpenDiagramEditorAction.SettingsFilePath,
                OpenDiagramEditorAction.DefaultsFilePath));
        services.AddSingleton<IDiagramRecoveryStore>(_ =>
            new FolderDiagramRecoveryStore(OpenDiagramEditorAction.RecoveryFolder));
        services.AddSingleton(_ => RobotoFontInstaller.ForCurrentUser());
        services.AddSingleton<OpenDiagramEditorAction>();

        // Window zones: the drag watcher is started on the UI thread by Program
        services.AddSingleton(sp => new ZonesConfigService(
            ZonesConfigService.DefaultFilePath,
            sp.GetRequiredService<TrayNotificationService>()));
        services.AddSingleton<IZoneLayoutSource>(sp => sp.GetRequiredService<ZonesConfigService>());
        services.AddSingleton<IZoneLayoutStore>(sp => sp.GetRequiredService<ZonesConfigService>());
        services.AddSingleton<ZoneEditorWindowService>();
        services.AddSingleton<IZoneDesktop, DesktopZones>();
        services.AddSingleton<WindowDragWatcher>();
        services.AddSingleton<IWindowDragSource>(sp => sp.GetRequiredService<WindowDragWatcher>());
        services.AddSingleton<ZoneOverlayForm>();
        services.AddSingleton<IZoneOverlayView>(sp => sp.GetRequiredService<ZoneOverlayForm>());
        services.AddSingleton<ZoneDragPresenter>();
        services.AddSingleton<ZoneMover>();
        services.AddSingleton<MoveToZoneAction>();
        services.AddSingleton<MoveToNextZoneAction>();
        services.AddSingleton<MoveToPreviousZoneAction>();
        services.AddSingleton<EditZonesAction>();
        services.AddSingleton<ToggleAlwaysOnTopAction>();

        // Text transforms: the selection in any program, transformed from a menu at the mouse pointer
        services.AddSingleton<TransformTextAction>();

        // Compare files: a new window each time
        services.AddSingleton<CompareFilesAction>();
        services.AddSingleton<OpenJsonEditorAction>();
        services.AddSingleton<OpenRegexTesterAction>();
        services.AddSingleton<VideoDrawingEditor>();
        services.AddSingleton<OpenVideoEditorAction>();

        // The keyboard window: the hotkeys on a drawn keyboard, or what the layout types
        // The actions when read, not at creation: the catalog holds ShowKeyboard, which needs this
        services.AddSingleton<IKeyboardHotkeySource>(sp => new ConfiguredHotkeySource(
            () => sp.GetRequiredService<AppActionCatalog>().GetActions().ToList(),
            sp.GetRequiredService<HotkeyConfigService>()));
        services.AddSingleton<KeyboardWindowService>();
        services.AddSingleton<ShowKeyboardAction>();
        services.AddSingleton<NotesWindowService>();
        services.AddSingleton<OpenNotesAction>();
        services.AddSingleton<OpenNewNotesAction>();
        services.AddSingleton<FileExplorerWindowService>();
        services.AddSingleton<OpenFileExplorerAction>();

        // Settings backup: the config folder to a zip and back; before a restore, the settings go to backups
        services.AddSingleton(_ => new SettingsBackupService(
            Path.Combine(AppContext.BaseDirectory, "config"),
            Path.Combine(AppContext.BaseDirectory, "backups")));
        services.AddSingleton<DesktopSettingsBackupView>();
        services.AddSingleton(sp => new SettingsBackupPresenter(
            sp.GetRequiredService<DesktopSettingsBackupView>(),
            sp.GetRequiredService<SettingsBackupService>()));
        services.AddSingleton<BackUpSettingsAction>();
        services.AddSingleton<RestoreSettingsAction>();

        // The mouse spotlight, shown by tapping Left Ctrl twice or by its action
        services.AddSingleton<SpotlightForm>();
        services.AddSingleton<ISpotlightView>(sp => sp.GetRequiredService<SpotlightForm>());
        services.AddSingleton(sp =>
            new SpotlightPresenter(sp.GetRequiredService<ISpotlightView>(), TimeProvider.System));

        // The app spotlight, by tapping Right Ctrl twice or by its action: a spotlight window of its own
        services.AddSingleton<IAppSpotlightView>(_ => new SpotlightForm());
        services.AddSingleton(sp =>
            new AppSpotlightPresenter(sp.GetRequiredService<IAppSpotlightView>(), TimeProvider.System));
        services.AddSingleton<SpotlightWatcher>();
        services.AddSingleton<ShowMouseSpotlightAction>();
        services.AddSingleton<ShowAppSpotlightAction>();

        // The user guide, docs\user-guide next to the exe
        services.AddSingleton<IHelpPageStore>(_ => new HelpPageStore(HelpPageStore.DefaultFolder));
        services.AddSingleton<IHelpSettingsStore>(_ =>
            new JsonFileHelpSettingsStore(HelpWindowService.SettingsFilePath));
        services.AddSingleton<HelpWindowService>();
        services.AddSingleton<ShowHelpAction>();

        // Every action can be bound to a shortcut in hotkeys.cfg; same instances as above
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ShowCalculatorAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ToggleActivityAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ToggleKeepAwakeAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<CheckFolderAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<FixFolderAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<EditHotkeysAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenHotkeyEditorAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<EditActivitySettingsAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenScriptsFolderAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<EditScriptsAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<SnipRegionAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<SnipAndEditAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<SnipTextAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<RecordScreenAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<PickColorAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<MoveToZoneAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<MoveToNextZoneAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<MoveToPreviousZoneAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<EditZonesAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ToggleAlwaysOnTopAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<TransformTextAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ShowMouseSpotlightAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ShowAppSpotlightAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<CompareFilesAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenJsonEditorAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenRegexTesterAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenVideoEditorAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ShowKeyboardAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenNotesAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenNewNotesAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenFileExplorerAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<BackUpSettingsAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<RestoreSettingsAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<OpenDiagramEditorAction>());
        services.AddSingleton<IAppAction>(sp => sp.GetRequiredService<ShowHelpAction>());

        // The built-in actions above, plus one per script in config\scripts, read again on every hotkey reload
        services.AddSingleton(_ => new ScriptEngine(
            new JsonFileVariableStore(ScriptCatalog.GlobalVariablesFilePath)));
        services.AddSingleton<TrayNotificationService>();
        services.AddSingleton(sp => new AppActionCatalog(
            sp.GetServices<IAppAction>(),
            sp.GetRequiredService<ScriptEngine>(),
            sp.GetRequiredService<TrayNotificationService>(),
            sp.GetRequiredService<ZoneMover>(),
            ScriptCatalog.FolderPath));

        services.AddSingleton(_ => new HotkeyConfigService(HotkeyConfigService.DefaultFilePath));
        services.AddSingleton(_ => new ActivitySettingsService(ActivitySettingsService.DefaultFilePath));
        services.AddSingleton(_ => new StartupConfigService(StartupConfigService.DefaultFilePath));
        services.AddSingleton(_ => new HotstringsConfigService(HotstringsConfigService.DefaultFilePath));
        services.AddSingleton<HotstringWatcher>();
        services.AddSingleton(sp => new StartupActionsService(
            sp.GetRequiredService<StartupConfigService>(),
            () => sp.GetRequiredService<AppActionCatalog>().GetActions().ToList(),
            sp.GetRequiredService<TrayNotificationService>()));
        services.AddSingleton(_ => new HotkeyFilesWatcher(
            HotkeyConfigService.DefaultFilePath,
            ScriptCatalog.FolderPath));

        services.AddScoped<CodeReviewForm>();
        services.AddScoped<ICodeReviewView>(sp => sp.GetRequiredService<CodeReviewForm>());

        UiSetupExtensions.AddMyToolsUiLayer(services);
        ApplicationSetup.AddApplicationLayer(services);
        CalculatorSetup.AddApplcationCalculatorLayer(services);

        return services;
    }

    public static IConfigurationBuilder AddMyToolsConfigurationProviders(
        this IConfigurationBuilder configurationBuilder)
    {
        configurationBuilder
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);

        return configurationBuilder;
    }

    // The most zones a monitor's layout has, for MoveToZone's value
    private static int MostZones(ZoneLayoutsModel layouts) =>
        layouts.Monitors
            .Select(monitor => monitor.Layout.Zones.Count)
            .Append(layouts.DefaultLayout.Zones.Count)
            .Max();
}
