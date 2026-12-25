using System;
using System.IO;
using UnityEngine;

namespace Okey.Game.Updating
{
    /// <summary>
    /// High-level application service coordinating GitHub Releases checks, local token management,
    /// package download, and self-installation.
    /// </summary>
    public sealed class GameUpdateService
    {
        readonly RepositoryCoordinates repository;
        readonly IReleaseClient releaseClient;
        readonly IGitHubTokenSource tokenSource;
        readonly ITokenStore tokenStore;
        readonly IHttpTransport transport;
        readonly IUpdateInstaller installer;

        public SemanticVersion CurrentVersion { get; }
        public RepositoryCoordinates Repository => repository;
        public bool IsBusy { get; private set; }
        public bool HasSavedManualToken => !string.IsNullOrWhiteSpace(tokenStore?.LoadToken());
        public bool CanSelfInstall => installer != null && installer.CanSelfInstall;

        public GameUpdateService(
            RepositoryCoordinates repository,
            string currentVersionString,
            IReleaseClient releaseClient,
            IGitHubTokenSource tokenSource,
            ITokenStore tokenStore,
            IHttpTransport transport,
            IUpdateInstaller installer)
        {
            this.repository = repository;
            CurrentVersion = SemanticVersion.TryParse(currentVersionString, out var parsed)
                ? parsed
                : new SemanticVersion(1, 0, 0);
            this.releaseClient = releaseClient ?? throw new ArgumentNullException(nameof(releaseClient));
            this.tokenSource = tokenSource ?? throw new ArgumentNullException(nameof(tokenSource));
            this.tokenStore = tokenStore;
            this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
            this.installer = installer ?? throw new ArgumentNullException(nameof(installer));
        }

        public static GameUpdateService CreateDefault(MonoBehaviour runner)
        {
            var repo = RepositoryCoordinates.Default;
            var prefsToken = new PlayerPrefsTokenStore();
            var compositeTokens = new CompositeTokenSource(
                prefsToken,
                new EnvironmentTokenSource(),
                new GhCliTokenSource());
            var http = new UnityWebRequestTransport(runner);
            var client = new GitHubReleaseClient(repo, http);
            var zipInstaller = new WindowsZipUpdateInstaller();
            return new GameUpdateService(repo, Application.version, client, compositeTokens, prefsToken, http, zipInstaller);
        }

        public void SaveManualToken(string token) => tokenStore?.SaveToken(token);

        public void CheckForUpdates(Action<UpdateCheckResult> onCompleted)
        {
            if (IsBusy) return;
            IsBusy = true;

            string token = tokenSource.TryGetToken();
            releaseClient.FetchLatestRelease(token, outcome =>
            {
                IsBusy = false;
                UpdateCheckResult result = outcome.Status switch
                {
                    ReleaseQueryStatus.Found => outcome.Release.Version > CurrentVersion
                        ? UpdateCheckResult.Available(CurrentVersion, outcome.Release)
                        : UpdateCheckResult.UpToDate(CurrentVersion, outcome.Release),
                    ReleaseQueryStatus.Empty => UpdateCheckResult.NoRelease(CurrentVersion),
                    ReleaseQueryStatus.AuthRequired => UpdateCheckResult.AuthRequired(CurrentVersion, outcome.ErrorMessage),
                    _ => UpdateCheckResult.Failed(CurrentVersion, outcome.ErrorMessage)
                };
                onCompleted?.Invoke(result);
            });
        }

        public void DownloadAndApply(ReleaseInfo release, Action<float, string> onProgress, Action<bool, string> onCompleted)
        {
            if (IsBusy) return;
            if (release == null)
            {
                onCompleted?.Invoke(false, "Geçerli sürüm bilgisi bulunamadı.");
                return;
            }

            if (release.PrimaryAsset == null || !release.PrimaryAsset.IsZipArchive)
            {
                if (!string.IsNullOrWhiteSpace(release.HtmlUrl)) Application.OpenURL(release.HtmlUrl);
                onCompleted?.Invoke(false, "Bu sürümde otomatik kurulabilir .zip paketi yok; GitHub sayfası açıldı.");
                return;
            }

            if (!installer.CanSelfInstall)
            {
                if (!string.IsNullOrWhiteSpace(release.HtmlUrl)) Application.OpenURL(release.HtmlUrl);
                onCompleted?.Invoke(false, "Unity Editör içinde otomatik kurulum yapılmaz; indirme sayfası tarayıcıda açıldı.");
                return;
            }

            IsBusy = true;
            var asset = release.PrimaryAsset;
            string token = tokenSource.TryGetToken();
            bool useApiAssetEndpoint = !string.IsNullOrWhiteSpace(token) && !string.IsNullOrWhiteSpace(asset.ApiUrl);
            string downloadUrl = useApiAssetEndpoint ? asset.ApiUrl : asset.BrowserDownloadUrl;
            var headers = GitHubReleaseClient.BuildBinaryDownloadHeaders(useApiAssetEndpoint ? token : null);

            string safeTag = SanitizeSegment(release.TagName);
            string safeName = SanitizeSegment(asset.Name);
            string destPath = Path.Combine(Path.GetTempPath(), "Kiraathane_Update", safeTag, safeName);

            onProgress?.Invoke(0f, "İndirme başlatılıyor…");
            transport.DownloadFile(downloadUrl, headers, destPath,
                (progress, downloadedBytes, totalBytes) =>
                {
                    long effectiveTotal = totalBytes > 0 ? totalBytes : asset.SizeBytes;
                    float ratio = effectiveTotal > 0
                        ? Mathf.Clamp01((float)((double)downloadedBytes / effectiveTotal))
                        : Mathf.Clamp01(progress);
                    double dlMb = downloadedBytes / (1024d * 1024d);
                    double totMb = effectiveTotal / (1024d * 1024d);
                    string label = effectiveTotal > 0
                        ? $"İndiriliyor… %{Mathf.RoundToInt(ratio * 100)}  ({dlMb:F1} / {totMb:F1} MB)"
                        : $"İndiriliyor… {dlMb:F1} MB";
                    onProgress?.Invoke(ratio, label);
                },
                response =>
                {
                    if (!response.IsSuccess)
                    {
                        IsBusy = false;
                        string err = string.IsNullOrWhiteSpace(response.Error)
                            ? $"Paket indirilemedi (HTTP {response.StatusCode})."
                            : $"İndirme hatası: {response.Error}";
                        onCompleted?.Invoke(false, err);
                        return;
                    }

                    onProgress?.Invoke(1f, "Paket doğrulanıyor ve çıkartılıyor…");
                    bool ok = installer.TryStageAndLaunchInstaller(destPath, release.TagName, out string msg);
                    IsBusy = false;
                    onCompleted?.Invoke(ok, msg);
                    if (ok) Application.Quit();
                });
        }

        static string SanitizeSegment(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "release";
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = value.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (Array.IndexOf(invalid, chars[i]) >= 0) chars[i] = '_';
            return new string(chars);
        }
    }
}
