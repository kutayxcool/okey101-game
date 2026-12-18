using System;
using System.Collections.Generic;

namespace Okey.Game.Updating
{
    public enum ReleaseQueryStatus
    {
        Found,
        Empty,
        AuthRequired,
        Error
    }

    public sealed class ReleaseQueryOutcome
    {
        public ReleaseQueryStatus Status { get; }
        public ReleaseInfo Release { get; }
        public string ErrorMessage { get; }

        ReleaseQueryOutcome(ReleaseQueryStatus status, ReleaseInfo release, string errorMessage)
        {
            Status = status;
            Release = release;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public static ReleaseQueryOutcome Found(ReleaseInfo release) => new(ReleaseQueryStatus.Found, release, null);
        public static ReleaseQueryOutcome Empty() => new(ReleaseQueryStatus.Empty, null, null);
        public static ReleaseQueryOutcome AuthRequired(string detail = null) => new(ReleaseQueryStatus.AuthRequired, null, detail);
        public static ReleaseQueryOutcome Failed(string error) => new(ReleaseQueryStatus.Error, null, error);
    }

    public interface IReleaseClient
    {
        void FetchLatestRelease(string token, Action<ReleaseQueryOutcome> onCompleted);
    }

    public sealed class GitHubReleaseClient : IReleaseClient
    {
        const string UserAgent = "Okey101-Kahvehane-Updater/1.0";
        const string ApiVersion = "2022-11-28";

        readonly RepositoryCoordinates repository;
        readonly IHttpTransport transport;

        public GitHubReleaseClient(RepositoryCoordinates repository, IHttpTransport transport)
        {
            this.repository = repository;
            this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        public void FetchLatestRelease(string token, Action<ReleaseQueryOutcome> onCompleted)
        {
            bool hasToken = !string.IsNullOrWhiteSpace(token);
            var headers = BuildJsonHeaders(hasToken ? token : null);

            transport.Get(repository.ReleasesApiUrl, headers, response =>
            {
                // If a stale local token returned 401/403, retry once unauthenticated in case the repo became Public.
                if (hasToken && (response.StatusCode == 401 || response.StatusCode == 403))
                {
                    transport.Get(repository.ReleasesApiUrl, BuildJsonHeaders(null), fallback =>
                    {
                        if (fallback.StatusCode >= 200 && fallback.StatusCode < 300)
                        {
                            HandleSuccessBody(fallback.Body, onCompleted);
                            return;
                        }
                        onCompleted?.Invoke(ReleaseQueryOutcome.AuthRequired(
                            "GitHub erişim anahtarı geçersiz veya süresi dolmuş. Lütfen yeni bir anahtar girin."));
                    });
                    return;
                }

                if (response.StatusCode >= 200 && response.StatusCode < 300)
                {
                    HandleSuccessBody(response.Body, onCompleted);
                    return;
                }

                if (response.StatusCode == 401 || response.StatusCode == 403 || response.StatusCode == 404)
                {
                    string reason = hasToken
                        ? "Depoya erişim reddedildi (404/403). Anahtarınızın 'repo' (Contents: Read) yetkisi olduğundan emin olun."
                        : "Depo gizli (Private). Güncellemeleri kontrol etmek için GitHub erişim anahtarı girin veya gh auth login yapın.";
                    onCompleted?.Invoke(ReleaseQueryOutcome.AuthRequired(reason));
                    return;
                }

                string err = string.IsNullOrWhiteSpace(response.Error)
                    ? $"GitHub sunucusu yanıt vermedi (HTTP {response.StatusCode})."
                    : $"Bağlantı kurulamadı: {response.Error}";
                onCompleted?.Invoke(ReleaseQueryOutcome.Failed(err));
            });
        }

        static void HandleSuccessBody(string body, Action<ReleaseQueryOutcome> onCompleted)
        {
            if (GitHubReleaseParser.TryParseLatest(body, out var latest))
            {
                onCompleted?.Invoke(ReleaseQueryOutcome.Found(latest));
                return;
            }
            onCompleted?.Invoke(ReleaseQueryOutcome.Empty());
        }

        public static Dictionary<string, string> BuildJsonHeaders(string token)
        {
            var headers = new Dictionary<string, string>
            {
                ["Accept"] = "application/vnd.github+json",
                ["User-Agent"] = UserAgent,
                ["X-GitHub-Api-Version"] = ApiVersion
            };
            if (!string.IsNullOrWhiteSpace(token))
                headers["Authorization"] = "Bearer " + token.Trim();
            return headers;
        }

        public static Dictionary<string, string> BuildBinaryDownloadHeaders(string token)
        {
            var headers = new Dictionary<string, string>
            {
                ["Accept"] = "application/octet-stream",
                ["User-Agent"] = UserAgent,
                ["X-GitHub-Api-Version"] = ApiVersion
            };
            if (!string.IsNullOrWhiteSpace(token))
                headers["Authorization"] = "Bearer " + token.Trim();
            return headers;
        }
    }
}
