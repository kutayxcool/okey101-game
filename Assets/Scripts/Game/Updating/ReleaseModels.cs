using System;

namespace Okey.Game.Updating
{
    public readonly struct RepositoryCoordinates
    {
        public static readonly RepositoryCoordinates Default = new("kutayxcool", "okey101-game");

        public string Owner { get; }
        public string Repo { get; }

        public RepositoryCoordinates(string owner, string repo)
        {
            if (string.IsNullOrWhiteSpace(owner)) throw new ArgumentException("Owner boş olamaz.", nameof(owner));
            if (string.IsNullOrWhiteSpace(repo)) throw new ArgumentException("Repo boş olamaz.", nameof(repo));
            Owner = owner.Trim();
            Repo = repo.Trim();
        }

        public string ReleasesApiUrl => $"https://api.github.com/repos/{Owner}/{Repo}/releases?per_page=10";
        public string ReleasesWebUrl => $"https://github.com/{Owner}/{Repo}/releases";
        public override string ToString() => $"{Owner}/{Repo}";
    }

    public sealed class ReleaseAssetInfo
    {
        public long Id { get; }
        public string Name { get; }
        public string ApiUrl { get; }
        public string BrowserDownloadUrl { get; }
        public long SizeBytes { get; }
        public string ContentType { get; }
        public double SizeMegabytes => SizeBytes / (1024d * 1024d);
        public bool IsZipArchive => Name != null && Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);

        public ReleaseAssetInfo(long id, string name, string apiUrl, string browserDownloadUrl, long sizeBytes, string contentType)
        {
            Id = id;
            Name = name ?? string.Empty;
            ApiUrl = apiUrl ?? string.Empty;
            BrowserDownloadUrl = browserDownloadUrl ?? string.Empty;
            SizeBytes = Math.Max(0, sizeBytes);
            ContentType = contentType ?? string.Empty;
        }
    }

    public sealed class ReleaseInfo
    {
        public string TagName { get; }
        public SemanticVersion Version { get; }
        public string Title { get; }
        public string Notes { get; }
        public string HtmlUrl { get; }
        public bool IsPrerelease { get; }
        public ReleaseAssetInfo PrimaryAsset { get; }

        public ReleaseInfo(string tagName, SemanticVersion version, string title, string notes,
            string htmlUrl, bool isPrerelease, ReleaseAssetInfo primaryAsset)
        {
            TagName = tagName ?? version.ToTagString();
            Version = version;
            Title = string.IsNullOrWhiteSpace(title) ? TagName : title.Trim();
            Notes = notes ?? string.Empty;
            HtmlUrl = htmlUrl ?? string.Empty;
            IsPrerelease = isPrerelease;
            PrimaryAsset = primaryAsset;
        }
    }

    public enum UpdateCheckStatus
    {
        UpToDate,
        UpdateAvailable,
        NoReleaseFound,
        AuthRequired,
        Error
    }

    public sealed class UpdateCheckResult
    {
        public UpdateCheckStatus Status { get; }
        public SemanticVersion CurrentVersion { get; }
        public ReleaseInfo LatestRelease { get; }
        public string Message { get; }

        UpdateCheckResult(UpdateCheckStatus status, SemanticVersion currentVersion, ReleaseInfo latestRelease, string message)
        {
            Status = status;
            CurrentVersion = currentVersion;
            LatestRelease = latestRelease;
            Message = message ?? string.Empty;
        }

        public static UpdateCheckResult UpToDate(SemanticVersion current, ReleaseInfo latest) =>
            new(UpdateCheckStatus.UpToDate, current, latest,
                $"Oyununuz güncel ({current.ToTagString()}). Yayınlanan son sürüm: {latest.Version.ToTagString()}.");

        public static UpdateCheckResult Available(SemanticVersion current, ReleaseInfo latest) =>
            new(UpdateCheckStatus.UpdateAvailable, current, latest,
                $"Yeni güncelleme mevcut: {latest.Version.ToTagString()} (Mevcut: {current.ToTagString()}).");

        public static UpdateCheckResult NoRelease(SemanticVersion current) =>
            new(UpdateCheckStatus.NoReleaseFound, current, null,
                "GitHub Releases üzerinde henüz yayınlanmış bir sürüm bulunamadı.");

        public static UpdateCheckResult AuthRequired(SemanticVersion current, string detail = null) =>
            new(UpdateCheckStatus.AuthRequired, current, null,
                string.IsNullOrWhiteSpace(detail)
                    ? "Depo gizli (Private). Güncellemeleri denetlemek için GitHub erişim anahtarı girin veya gh auth login yapın."
                    : detail);

        public static UpdateCheckResult Failed(SemanticVersion current, string error) =>
            new(UpdateCheckStatus.Error, current, null,
                string.IsNullOrWhiteSpace(error) ? "Güncelleme kontrolü sırasında bağlantı hatası oluştu." : error);
    }
}
