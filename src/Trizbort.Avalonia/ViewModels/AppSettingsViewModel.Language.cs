using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trizbort.Domain.AppSettings;
using Trizbort.Avalonia.Localisation;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   App Settings > General > Language (language packs, Lee 29 Nov 2026): choosing a language downloads its pack (only
///   English (UK) is built in), and Recast is in that language from its next start.
/// </summary>
public partial class AppSettingsViewModel
{
    private static readonly Lazy<HttpClient> _http = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("TrizbortRecast/" + AppVersion);
        return client;
    });

    private bool _loadingLanguage;
    private int _download;

    /// <summary>The languages there are packs for, and any put in the Languages folder by hand.</summary>
    public IReadOnlyList<LanguageInfo> Languages { get; } = LanguagePacks.Choices();

    [ObservableProperty]
    private LanguageInfo? _selectedLanguage;

    /// <summary>Under the list: downloading, ready for the next start, or why the download failed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLanguageStatus))]
    private string _languageStatus = string.Empty;

    public bool HasLanguageStatus => LanguageStatus.Length > 0;

    /// <summary>The download failed: Try Again shows.</summary>
    [ObservableProperty]
    private bool _canRetryLanguage;

    /// <summary>Fetches a pack (tests replace this). By default, from this version's release, else the repository.</summary>
    public Func<string, Task<LanguagePack>> DownloadLanguage { get; set; } =
        code => LanguagePacks.DownloadAsync(code, AppVersion, _http.Value);

    /// <summary>The download started by the last choice (done when there was nothing to download).</summary>
    public Task LanguageDownload { get; private set; } = Task.CompletedTask;

    /// <summary>The chosen language is ready to use (built in, or downloaded): OK saves it.</summary>
    public bool LanguageReady => SelectedLanguage is { } language && LanguagePacks.Installed(language.Code) != null;

    private static string AppVersion =>
        (typeof(AppSettingsViewModel).Assembly
             .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
             .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion
         ?? "0").Split('+')[0];

    private void InitializeLanguage(ApplicationSettings settings)
    {
        _loadingLanguage = true;
        SelectedLanguage = Languages.FirstOrDefault(l => l.Code == settings.Language)
                           ?? Languages.FirstOrDefault(l => l.Code == Strings.SourceLanguage);
        LanguageStatus = string.Empty;
        CanRetryLanguage = false;
        _loadingLanguage = false;
    }

    private void ApplyLanguage(ApplicationSettings settings)
    {
        if (SelectedLanguage is { } language && LanguageReady) settings.Language = language.Code;
    }

    partial void OnSelectedLanguageChanged(LanguageInfo? value)
    {
        if (_loadingLanguage || value == null) return;
        LanguageDownload = ChooseLanguageAsync(value);
    }

    [RelayCommand]
    private Task RetryLanguageAsync()
    {
        return LanguageDownload = SelectedLanguage is { } language ? ChooseLanguageAsync(language) : Task.CompletedTask;
    }

    /// <summary>Downloads the language's pack if it isn't here (or is for another version), and says when it's used.</summary>
    public async Task ChooseLanguageAsync(LanguageInfo language)
    {
        var attempt = ++_download;
        CanRetryLanguage = false;
        var installed = LanguagePacks.Installed(language.Code);
        // (a pack with no version was put there by hand, by a translator: it's used as it is)
        var current = language.Code == Strings.SourceLanguage || installed is { AppVersion: null } ||
                      installed?.AppVersion == AppVersion;
        if (installed == null || !current)
        {
            LanguageStatus = string.Format(Strings.Get("appSettings.languageDownloading", "Downloading {0}…"), language.Display);
            try
            {
                await DownloadLanguage(language.Code);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or FormatException or IOException
                                          or UnauthorizedAccessException)
            {
                if (attempt != _download) return;
                // a pack from before still works: use that
                if (installed == null)
                {
                    LanguageStatus = string.Format(
                        Strings.Get("appSettings.languageDownloadFailed",
                            "Couldn't download {0} ({1}). Check you're online, then try again."),
                        language.Display, e.Message);
                    CanRetryLanguage = true;
                    OnPropertyChanged(nameof(LanguageReady));
                    return;
                }
            }
            if (attempt != _download) return;
        }

        LanguageStatus = language.Code == Strings.Language
            ? string.Empty
            : string.Format(Strings.Get("appSettings.languageNextStart", "Recast will be in {0} the next time it starts."),
                language.Display);
        OnPropertyChanged(nameof(LanguageReady));
    }
}
