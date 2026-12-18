using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Okey.Game.Updating
{
    public interface IGitHubTokenSource
    {
        string TryGetToken();
    }

    public interface ITokenStore
    {
        string LoadToken();
        void SaveToken(string token);
    }

    /// <summary>
    /// Stores an optional user-supplied Personal Access Token strictly in local PlayerPrefs (never in repo files).
    /// </summary>
    public sealed class PlayerPrefsTokenStore : IGitHubTokenSource, ITokenStore
    {
        const string PrefKey = "okey_github_pat";

        public string LoadToken()
        {
            string value = PlayerPrefs.GetString(PrefKey, string.Empty);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        public void SaveToken(string token)
        {
            string cleaned = token?.Trim() ?? string.Empty;
            if (cleaned.Length == 0) PlayerPrefs.DeleteKey(PrefKey);
            else PlayerPrefs.SetString(PrefKey, cleaned);
            PlayerPrefs.Save();
        }

        public string TryGetToken() => LoadToken();
    }

    /// <summary>
    /// Reads GitHub token from standard local environment variables if defined.
    /// </summary>
    public sealed class EnvironmentTokenSource : IGitHubTokenSource
    {
        static readonly string[] VariableNames = { "OKEY_GITHUB_TOKEN", "GH_TOKEN", "GITHUB_TOKEN" };

        public string TryGetToken()
        {
            for (int i = 0; i < VariableNames.Length; i++)
            {
                string value = Environment.GetEnvironmentVariable(VariableNames[i]);
                if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
            }
            return null;
        }
    }

    /// <summary>
    /// Resolves token automatically from a local authenticated GitHub CLI (`gh auth token`) session on collaborator PCs.
    /// </summary>
    public sealed class GhCliTokenSource : IGitHubTokenSource
    {
        bool queried;
        string cachedToken;

        public string TryGetToken()
        {
            if (queried) return cachedToken;
            queried = true;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "gh",
                    Arguments = "auth token",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using var process = Process.Start(psi);
                if (process == null) return null;
                var readTask = process.StandardOutput.ReadToEndAsync();
                if (!process.WaitForExit(2500))
                {
                    try { process.Kill(); } catch { /* ignore */ }
                    return null;
                }
                if (process.ExitCode != 0) return null;
                string output = readTask.GetAwaiter().GetResult()?.Trim();
                cachedToken = string.IsNullOrWhiteSpace(output) ? null : output;
                return cachedToken;
            }
            catch
            {
                return null;
            }
        }

        public void Invalidate()
        {
            queried = false;
            cachedToken = null;
        }
    }

    /// <summary>
    /// Open/Closed composite token provider evaluating multiple sources in priority order.
    /// </summary>
    public sealed class CompositeTokenSource : IGitHubTokenSource
    {
        readonly IReadOnlyList<IGitHubTokenSource> sources;

        public CompositeTokenSource(params IGitHubTokenSource[] sources)
        {
            this.sources = sources ?? Array.Empty<IGitHubTokenSource>();
        }

        public string TryGetToken()
        {
            for (int i = 0; i < sources.Count; i++)
            {
                string token = sources[i]?.TryGetToken();
                if (!string.IsNullOrWhiteSpace(token)) return token;
            }
            return null;
        }
    }
}
