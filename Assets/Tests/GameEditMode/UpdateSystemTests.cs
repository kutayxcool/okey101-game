using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;
using Okey.Game.Updating;

namespace Okey.Tests
{
    public class UpdateSystemTests
    {
        sealed class StubTokenSource : IGitHubTokenSource
        {
            readonly string value;
            public StubTokenSource(string value) => this.value = value;
            public string TryGetToken() => value;
        }

        sealed class MemoryTokenStore : IGitHubTokenSource, ITokenStore
        {
            string stored;
            public string LoadToken() => stored;
            public void SaveToken(string token) => stored = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
            public string TryGetToken() => stored;
        }

        sealed class FakeHttpTransport : IHttpTransport
        {
            public readonly Queue<HttpResponse> responses = new();
            public readonly List<IReadOnlyDictionary<string, string>> capturedHeaders = new();
            public readonly List<string> capturedUrls = new();

            public void Get(string url, IReadOnlyDictionary<string, string> headers, Action<HttpResponse> onCompleted)
            {
                capturedUrls.Add(url);
                capturedHeaders.Add(headers != null ? new Dictionary<string, string>(headers) : new Dictionary<string, string>());
                var resp = responses.Count > 0 ? responses.Dequeue() : new HttpResponse(500, "", "No stubbed response");
                onCompleted(resp);
            }

            public void DownloadFile(string url, IReadOnlyDictionary<string, string> headers, string destinationPath,
                Action<float, long, long> onProgress, Action<HttpResponse> onCompleted)
            {
                capturedUrls.Add(url);
                capturedHeaders.Add(headers != null ? new Dictionary<string, string>(headers) : new Dictionary<string, string>());
                onProgress?.Invoke(0.5f, 50, 100);
                var resp = responses.Count > 0 ? responses.Dequeue() : new HttpResponse(200, destinationPath);
                onCompleted(resp);
            }
        }

        sealed class FakeInstaller : IUpdateInstaller
        {
            public bool CanSelfInstall { get; set; } = true;
            public string LastArchivePath { get; private set; }
            public string LastTag { get; private set; }
            public bool Succeed { get; set; } = false; // false in unit test to avoid calling Application.Quit()

            public bool TryStageAndLaunchInstaller(string archivePath, string tagName, out string message)
            {
                LastArchivePath = archivePath;
                LastTag = tagName;
                message = Succeed ? "OK" : "Simulated dry-run";
                return Succeed;
            }
        }

        [Test]
        public void SemanticVersionParsesAndComparesAccurately()
        {
            Assert.True(SemanticVersion.TryParse("1.0", out var unityDefault));
            Assert.True(SemanticVersion.TryParse("v1.0.0", out var taggedV1));
            Assert.AreEqual(unityDefault, taggedV1);
            Assert.AreEqual("v1.0.0", unityDefault.ToTagString());

            Assert.True(SemanticVersion.TryParse("V1.2.0-beta.1+sha99", out var beta));
            Assert.True(SemanticVersion.TryParse("1.2.0", out var stable));
            Assert.Less(beta, stable);
            Assert.Greater(stable, taggedV1);
            Assert.True(beta < stable);
            Assert.True(stable > taggedV1);

            Assert.False(SemanticVersion.TryParse("", out _));
            Assert.False(SemanticVersion.TryParse("vabc.1.0", out _));
        }

        [Test]
        public void ReleaseParserPicksHighestNonDraftWindowsAsset()
        {
            const string json = @"[
              {
                ""tag_name"": ""v1.0.0"",
                ""name"": ""Okey 101 v1.0.0"",
                ""body"": ""## İlk Sürüm\n- LAN desteği"",
                ""html_url"": ""https://github.com/kutayxcool/okey101-game/releases/tag/v1.0.0"",
                ""draft"": false,
                ""prerelease"": false,
                ""assets"": [
                  { ""id"": 10, ""name"": ""Okey101-v1.0.0-win64.zip"", ""url"": ""https://api.github.com/assets/10"", ""browser_download_url"": ""https://github.com/dl/10.zip"", ""size"": 77000000 }
                ]
              },
              {
                ""tag_name"": ""v1.3.0"",
                ""name"": ""Taslak"",
                ""draft"": true,
                ""prerelease"": false,
                ""assets"": []
              },
              {
                ""tag_name"": ""v1.2.0"",
                ""name"": ""Okey 101 v1.2.0"",
                ""body"": ""### Yenilikler\n- Otomatik güncelleme"",
                ""html_url"": ""https://github.com/kutayxcool/okey101-game/releases/tag/v1.2.0"",
                ""draft"": false,
                ""prerelease"": false,
                ""assets"": [
                  { ""id"": 21, ""name"": ""Okey101-linux.zip"", ""url"": ""https://api.github.com/assets/21"", ""browser_download_url"": ""https://github.com/dl/21.zip"", ""size"": 50000000 },
                  { ""id"": 22, ""name"": ""Okey101-v1.2.0-win64.zip"", ""url"": ""https://api.github.com/assets/22"", ""browser_download_url"": ""https://github.com/dl/22.zip"", ""size"": 78500000 }
                ]
              }
            ]";

            Assert.True(GitHubReleaseParser.TryParseLatest(json, out var latest));
            Assert.AreEqual(new SemanticVersion(1, 2, 0), latest.Version);
            Assert.NotNull(latest.PrimaryAsset);
            Assert.AreEqual(22, latest.PrimaryAsset.Id);
            Assert.AreEqual("Okey101-v1.2.0-win64.zip", latest.PrimaryAsset.Name);
            StringAssert.Contains("• Otomatik güncelleme", latest.Notes);
        }

        [Test]
        public void CompositeTokenSourceFollowsPriorityOrder()
        {
            var source = new CompositeTokenSource(
                new StubTokenSource("   "),
                new StubTokenSource("ghp_primary"),
                new StubTokenSource("ghp_fallback"));
            Assert.AreEqual("ghp_primary", source.TryGetToken());
        }

        [Test]
        public void ClientHandlesPrivate404AndStaleTokenFallbackToPublic()
        {
            var http = new FakeHttpTransport();
            var client = new GitHubReleaseClient(RepositoryCoordinates.Default, http);

            // Private 404 without token -> AuthRequired
            http.responses.Enqueue(new HttpResponse(404, "{\"message\":\"Not Found\"}", "HTTP 404"));
            ReleaseQueryOutcome outcome = null;
            client.FetchLatestRelease(null, r => outcome = r);
            Assert.AreEqual(ReleaseQueryStatus.AuthRequired, outcome.Status);

            // Stale token 401 -> retries without token and succeeds if repository became public
            http.responses.Enqueue(new HttpResponse(401, "{\"message\":\"Bad credentials\"}", "HTTP 401"));
            http.responses.Enqueue(new HttpResponse(200,
                "{\"tag_name\":\"v1.1.0\",\"name\":\"v1.1.0\",\"draft\":false,\"prerelease\":false,\"assets\":[]}"));
            client.FetchLatestRelease("expired_token", r => outcome = r);
            Assert.AreEqual(ReleaseQueryStatus.Found, outcome.Status);
            Assert.AreEqual(new SemanticVersion(1, 1, 0), outcome.Release.Version);
            Assert.True(http.capturedHeaders[1].ContainsKey("Authorization"));
            Assert.False(http.capturedHeaders[2].ContainsKey("Authorization"));
        }

        [Test]
        public void GameUpdateServiceDetectsNewerVersionAndUsesPrivateApiAssetUrl()
        {
            var http = new FakeHttpTransport();
            var store = new MemoryTokenStore();
            store.SaveToken("gho_collab_token");
            var client = new GitHubReleaseClient(RepositoryCoordinates.Default, http);
            var installer = new FakeInstaller { CanSelfInstall = true, Succeed = false };
            var service = new GameUpdateService(RepositoryCoordinates.Default, "1.0.0", client, store, store, http, installer);

            http.responses.Enqueue(new HttpResponse(200, @"{
                ""tag_name"": ""v1.1.0"",
                ""name"": ""Güncel Sürüm"",
                ""html_url"": ""https://github.com/kutayxcool/okey101-game/releases/tag/v1.1.0"",
                ""draft"": false,
                ""prerelease"": false,
                ""assets"": [{
                    ""id"": 99,
                    ""name"": ""Okey101-v1.1.0-win64.zip"",
                    ""url"": ""https://api.github.com/repos/kutayxcool/okey101-game/releases/assets/99"",
                    ""browser_download_url"": ""https://github.com/kutayxcool/okey101-game/releases/download/v1.1.0/Okey101-v1.1.0-win64.zip"",
                    ""size"": 10485760
                }]
            }"));

            UpdateCheckResult check = null;
            service.CheckForUpdates(r => check = r);
            Assert.NotNull(check);
            Assert.AreEqual(UpdateCheckStatus.UpdateAvailable, check.Status);
            Assert.AreEqual(new SemanticVersion(1, 1, 0), check.LatestRelease.Version);

            http.responses.Enqueue(new HttpResponse(200, "ok"));
            service.DownloadAndApply(check.LatestRelease, null, (_, _) => { });
            Assert.AreEqual("https://api.github.com/repos/kutayxcool/okey101-game/releases/assets/99", http.capturedUrls[1]);
            Assert.AreEqual("application/octet-stream", http.capturedHeaders[1]["Accept"]);
            Assert.AreEqual("Bearer gho_collab_token", http.capturedHeaders[1]["Authorization"]);
            Assert.AreEqual("v1.1.0", installer.LastTag);
        }

        [Test]
        public void ZipPayloadValidatorAcceptsNestedAndRejectsIncompleteArchives()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "OkeyUpdateTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                // Valid nested archive (e.g. Okey101/Okey101.exe + UnityPlayer.dll)
                string srcValid = Path.Combine(tempRoot, "src_valid", "Okey101");
                Directory.CreateDirectory(srcValid);
                File.WriteAllText(Path.Combine(srcValid, "Okey101.exe"), "stub");
                File.WriteAllText(Path.Combine(srcValid, "UnityPlayer.dll"), "stub");
                string validZip = Path.Combine(tempRoot, "valid.zip");
                ZipFile.CreateFromDirectory(Path.Combine(tempRoot, "src_valid"), validZip);

                bool ok = WindowsZipUpdateInstaller.TryExtractAndLocatePayload(
                    validZip, Path.Combine(tempRoot, "out_valid"), "Okey101.exe", out string payloadDir, out string err);
                Assert.True(ok, err);
                Assert.True(File.Exists(Path.Combine(payloadDir, "Okey101.exe")));

                // Incomplete archive missing UnityPlayer.dll -> rejected
                string srcBad = Path.Combine(tempRoot, "src_bad");
                Directory.CreateDirectory(srcBad);
                File.WriteAllText(Path.Combine(srcBad, "Okey101.exe"), "stub");
                string badZip = Path.Combine(tempRoot, "bad.zip");
                ZipFile.CreateFromDirectory(srcBad, badZip);

                bool badOk = WindowsZipUpdateInstaller.TryExtractAndLocatePayload(
                    badZip, Path.Combine(tempRoot, "out_bad"), "Okey101.exe", out _, out string badErr);
                Assert.False(badOk);
                StringAssert.Contains("UnityPlayer.dll", badErr);
            }
            finally
            {
                if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
            }
        }
    }
}
