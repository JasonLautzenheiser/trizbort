using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Trizbort.Automap;
using Trizbort.Avalonia.Services;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Avalonia.Views;
using AutomapEngine = Trizbort.Automap.Automap;

namespace Trizbort.Avalonia;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    /// <summary>Process exit code: 0 = ok, 1 = a command-line action failed (ticket 105).</summary>
    public static int ExitCode { get; set; }

    /// <summary>Opens files the OS activates us with while running (macOS); null elsewhere.</summary>
    public static FileActivationHandler? FileActivation { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Trizbort.Export.ImageExportPlanner.LineHeightMeasurer = Trizbort.Avalonia.Drawing.DrawingAdapters.MeasureLineHeight;
        UseChosenLanguage();
        var services = ConfigureServices();
        Services = services;

        var dialogService = services.GetRequiredService<IDialogService>();
        var prompts = WireAutomapPrompts(() => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindowViewModel = services.GetRequiredService<MainWindowViewModel>();
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainWindowViewModel
            };
            var session = mainWindowViewModel.CommandService.Session;
            session.Prompts = prompts;
            session.DebugEnabled = AppOptions.Debug;
            session.Clipboard = new AvaloniaClipboard(() => desktop.MainWindow);
            if (OperatingSystem.IsMacOS())
            {
                // not verifiable without a Mac
                var lifetime = TryGetFeature(typeof(global::Avalonia.Controls.ApplicationLifetimes.IActivatableLifetime))
                    as global::Avalonia.Controls.ApplicationLifetimes.IActivatableLifetime;
                if (lifetime != null)
                {
                    FileActivation = new FileActivationHandler(path => StartupActions.OpenAsync(mainWindowViewModel, path));
                    FileActivation.Attach(new AvaloniaFileActivationSource(lifetime));
                }
            }
            InstallCrashSafety(desktop, session, dialogService);
            InstallUpdates(desktop, mainWindowViewModel, prompts);
            KeepFileAssociation();
            FileWatcherWiring.Wire(dialogService, () => desktop.MainWindow, mainWindowViewModel.UpdateState,
                mainWindowViewModel.CommandService.Session);
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    ///   The language chosen in App Settings, before any window or menu is made (language packs, Lee 29 Nov 2026). A
    ///   pack downloaded for another version is fetched again in the background, for the next start, so its text
    ///   matches the app's.
    /// </summary>
    private static void UseChosenLanguage()
    {
        var code = Trizbort.Domain.AppSettings.ApplicationSettingsController.AppSettings.Language;
        var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0";
        if (!Trizbort.Avalonia.Localisation.LanguagePacks.UseChosen(code, version, out _)) return;
        _ = Task.Run(async () =>
        {
            try
            {
                using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                client.DefaultRequestHeaders.UserAgent.ParseAdd("TrizbortRecast/" + version.Split('+')[0]);
                await Trizbort.Avalonia.Localisation.LanguagePacks.DownloadAsync(code, version, client);
            }
            catch (Exception)
            {
                // offline, or no pack for this version yet: the one there is still works
            }
        });
    }

    /// <summary>
    ///   Recast updating itself (Lee, 26 Nov 2026): the bar under the toolbar, a look for a new version shortly after
    ///   start-up, and installing a downloaded update as Recast closes when the user asked (or chose Install updates automatically).
    /// </summary>
    private static void InstallUpdates(
        IClassicDesktopStyleApplicationLifetime desktop,
        MainWindowViewModel viewModel,
        Trizbort.Editor.IEditorPrompts prompts)
    {
        try
        {
            var updates = new Trizbort.Updates.UpdateCoordinator(
                new VelopackUpdater(),
                () => Trizbort.Domain.AppSettings.ApplicationSettingsController.AppSettings.Updates,
                () => Trizbort.Domain.AppSettings.ApplicationSettingsController.AppSettings.TestVersions);
            Trizbort.Updates.UpdateCoordinator.Current = updates;
            viewModel.Updates = new UpdateBarViewModel(updates, uri => prompts.OpenUriAsync(uri),
                () => desktop.MainWindow?.Close());
            desktop.Exit += (_, _) => updates.OnClosing();
            if (desktop.MainWindow != null)
                desktop.MainWindow.Opened += async (_, _) =>
                {
                    try
                    {
                        // out of the way of opening the map
                        await Task.Delay(TimeSpan.FromSeconds(8));
                        await updates.StartAsync();
                    }
                    catch (Exception)
                    {
                        // never trouble the user about a check they didn't ask for
                    }
                };
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Updates could not start: {ex.Message}");
        }
    }

    /// <summary>
    ///   Open .trizbort files with Recast (App Settings, on by default; Lee, 26 Nov 2026): set again at each start, so
    ///   it follows this copy if it moved. Not from a development build, which would take it over from the real one.
    /// </summary>
    private static void KeepFileAssociation()
    {
#if !DEBUG
        if (!Trizbort.Domain.AppSettings.ApplicationSettingsController.AppSettings.OpenTrizbortFiles) return;
        _ = Task.Run(() => FileAssociation.Apply(true));
#endif
    }

    /// <summary>Recovery copy of unsaved work and the global error handlers (ticket 135).</summary>
    private static void InstallCrashSafety(
        IClassicDesktopStyleApplicationLifetime desktop,
        Trizbort.Editor.EditorSession session,
        IDialogService dialogService)
    {
        try
        {
            var version = typeof(App).Assembly
                              .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion
                          ?? typeof(App).Assembly.GetName().Version?.ToString()
                          ?? string.Empty;
            var recovery = new RecoveryService(
                session,
                Trizbort.Domain.Recovery.RecoveryStore.CreateDefault(),
                () => Trizbort.Domain.AppSettings.ApplicationSettingsController.AppSettings.KeepRecoveryCopy,
                version);
            RecoveryService.Current = recovery;
            // a normal exit removes this instance's copy and releases its lock
            desktop.Exit += (_, _) => recovery.Dispose();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Recovery service could not start: {ex.Message}");
        }

        CrashReporter.Install(dialogService, () => desktop.MainWindow);
    }

    public static Trizbort.Editor.IEditorPrompts WireAutomapPrompts(Func<Window?> getOwner)
    {
        var prompts = new AvaloniaEditorPrompts(getOwner, App.Services?.GetService<IDialogService>());
        AutomapEngine.Instance.Prompts = prompts;
        return prompts;
    }

    public static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        // Application services
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IStorageService, StorageService>();
        services.AddSingleton<ICommandService, CommandService>();
        services.AddSingleton<IRecentFilesService, RecentFilesService>();
        services.AddSingleton<IAutomapCanvas>(
            sp => new AvaloniaAutomapCanvas(session: sp.GetRequiredService<ICommandService>().Session));

        // Root ViewModels
        services.AddSingleton<MainWindowViewModel>();

        // Menus, toolbar, context menu and key bindings are generated from this catalogue
        services.AddSingleton<Trizbort.Editor.Commands.CommandCatalogue>(
            sp => AppCommands.CreateCatalogue(sp.GetRequiredService<MainWindowViewModel>()));

        // Scoped Dialog ViewModels (resolved in child IServiceScope)
        services.AddTransient<RoomPropertiesViewModel>();
        services.AddTransient<ConnectionPropertiesViewModel>();
        services.AddTransient<MapLabelPropertiesViewModel>();
        services.AddTransient<BackgroundPropertiesViewModel>();
        services.AddTransient<MapSettingsViewModel>();
        services.AddTransient<MapThemeViewModel>();
        services.AddTransient<AppSettingsViewModel>();
        services.AddTransient<AutomapSettingsViewModel>();

        return services.BuildServiceProvider();
    }
}
