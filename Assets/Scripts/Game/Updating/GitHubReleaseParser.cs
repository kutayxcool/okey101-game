using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Okey.Game.Updating
{
    /// <summary>
    /// Parses GitHub REST API release payloads (either single release object or release list array)
    /// and selects the most appropriate Windows release asset.
    /// </summary>
    public static class GitHubReleaseParser
    {
        [Serializable]
        sealed class ReleaseListDto
        {
            public ReleaseDto[] items;
        }

        [Serializable]
        sealed class ReleaseDto
        {
            public string tag_name;
            public string name;
            public string body;
            public string html_url;
            public bool draft;
            public bool prerelease;
            public AssetDto[] assets;
        }

        [Serializable]
        sealed class AssetDto
        {
            public long id;
            public string name;
            public string url;
            public string browser_download_url;
            public long size;
            public string content_type;
        }

        public static bool TryParseLatest(string json, out ReleaseInfo latest, bool includePrereleases = false)
        {
            latest = null;
            if (string.IsNullOrWhiteSpace(json)) return false;

            string trimmed = json.Trim();
            ReleaseDto[] candidates;
            try
            {
                if (trimmed.StartsWith("[", StringComparison.Ordinal))
                {
                    var list = JsonUtility.FromJson<ReleaseListDto>("{\"items\":" + trimmed + "}");
                    candidates = list?.items ?? Array.Empty<ReleaseDto>();
                }
                else if (trimmed.StartsWith("{", StringComparison.Ordinal))
                {
                    var single = JsonUtility.FromJson<ReleaseDto>(trimmed);
                    candidates = single != null && !string.IsNullOrWhiteSpace(single.tag_name)
                        ? new[] { single }
                        : Array.Empty<ReleaseDto>();
                }
                else
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            ReleaseInfo best = null;
            for (int i = 0; i < candidates.Length; i++)
            {
                var dto = candidates[i];
                if (dto == null || dto.draft) continue;
                if (dto.prerelease && !includePrereleases) continue;
                if (!SemanticVersion.TryParse(dto.tag_name, out var version)) continue;

                var asset = SelectWindowsAsset(dto.assets);
                var info = new ReleaseInfo(
                    dto.tag_name.Trim(),
                    version,
                    dto.name,
                    FormatReleaseNotes(dto.body),
                    dto.html_url,
                    dto.prerelease,
                    asset);

                if (best == null || info.Version > best.Version)
                    best = info;
            }

            latest = best;
            return latest != null;
        }

        static ReleaseAssetInfo SelectWindowsAsset(AssetDto[] assets)
        {
            if (assets == null || assets.Length == 0) return null;

            AssetDto chosen = null;
            int bestScore = -1;
            for (int i = 0; i < assets.Length; i++)
            {
                var a = assets[i];
                if (a == null || string.IsNullOrWhiteSpace(a.name)) continue;
                int score = ScoreAssetName(a.name);
                if (score > bestScore)
                {
                    bestScore = score;
                    chosen = a;
                }
            }

            if (chosen == null || bestScore <= 0) return null;
            return new ReleaseAssetInfo(chosen.id, chosen.name, chosen.url, chosen.browser_download_url, chosen.size, chosen.content_type);
        }

        static int ScoreAssetName(string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            if (lower.Contains("macos") || lower.Contains("osx") || lower.Contains("linux")) return 0;

            bool isZip = lower.EndsWith(".zip", StringComparison.Ordinal);
            bool isExe = lower.EndsWith(".exe", StringComparison.Ordinal);
            if (!isZip && !isExe) return 0;

            int score = isZip ? 20 : 10;
            if (lower.Contains("win")) score += 10;
            if (lower.Contains("64")) score += 4;
            if (lower.Contains("okey")) score += 2;
            return score;
        }

        public static string FormatReleaseNotes(string rawMarkdown, int maxLines = 8)
        {
            if (string.IsNullOrWhiteSpace(rawMarkdown)) return "Sürüm notu eklenmemiş.";

            string normalized = rawMarkdown.Replace("\r\n", "\n").Replace('\r', '\n').Replace("`", "");
            string[] lines = normalized.Split('\n');
            var clean = new List<string>(maxLines);
            for (int i = 0; i < lines.Length && clean.Count < maxLines; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                while (line.StartsWith("#", StringComparison.Ordinal))
                    line = line.Substring(1).TrimStart();
                if (line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal))
                    line = "• " + line.Substring(2).Trim();
                line = line.Replace("**", "");
                if (line.Length > 0) clean.Add(line);
            }

            if (clean.Count == 0) return "Sürüm notu eklenmemiş.";
            var sb = new StringBuilder();
            for (int i = 0; i < clean.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(clean[i]);
            }
            return sb.ToString();
        }
    }
}
