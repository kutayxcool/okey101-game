using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Okey.Game.Updating
{
    public interface IUpdateInstaller
    {
        bool CanSelfInstall { get; }
        bool TryStageAndLaunchInstaller(string archivePath, string tagName, out string message);
    }

    /// <summary>
    /// Validates a downloaded Windows .zip update package, extracts it into a staging directory,
    /// and launches an external UTF-8-BOM PowerShell updater after the game exits.
    /// </summary>
    public sealed class WindowsZipUpdateInstaller : IUpdateInstaller
    {
        const string DefaultExeName = "Kiraathane.exe";
        const string LegacyExeName = "Okey101.exe";

        public bool CanSelfInstall =>
            !Application.isEditor && Application.platform == RuntimePlatform.WindowsPlayer;

        public bool TryStageAndLaunchInstaller(string archivePath, string tagName, out string message)
        {
            if (!CanSelfInstall)
            {
                message = "Editör modunda otomatik dosya değişimi yapılmaz; sürüm sayfasını tarayıcıdan açabilirsiniz.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(archivePath) || !File.Exists(archivePath))
            {
                message = "İndirilen güncelleme paketi bulunamadı.";
                return false;
            }

            try
            {
                string stagingRoot = Path.GetDirectoryName(archivePath)
                    ?? Path.Combine(Path.GetTempPath(), "Kiraathane_Update");
                string extractDir = Path.Combine(stagingRoot, "extracted");

                if (!TryExtractAndLocatePayload(archivePath, extractDir, DefaultExeName, out string payloadDir, out message))
                    return false;

                string currentExePath = Process.GetCurrentProcess().MainModule?.FileName;
                string installDir = !string.IsNullOrEmpty(currentExePath)
                    ? Path.GetDirectoryName(currentExePath)
                    : Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string exeFileName = !string.IsNullOrEmpty(currentExePath)
                    ? Path.GetFileName(currentExePath)
                    : DefaultExeName;

                if (string.IsNullOrWhiteSpace(installDir) || !Directory.Exists(installDir))
                {
                    message = "Mevcut oyun kurulum klasörü belirlenemedi.";
                    return false;
                }

                string targetExe = Path.Combine(installDir, exeFileName);
                if (File.Exists(Path.Combine(payloadDir, DefaultExeName)))
                    targetExe = Path.Combine(installDir, DefaultExeName);
                else if (!File.Exists(Path.Combine(payloadDir, exeFileName)) && File.Exists(Path.Combine(payloadDir, LegacyExeName)))
                    targetExe = Path.Combine(installDir, LegacyExeName);

                string scriptPath = Path.Combine(stagingRoot, "apply_update.ps1");
                string script = BuildPowerShellUpdaterScript(
                    Process.GetCurrentProcess().Id,
                    payloadDir,
                    installDir,
                    targetExe,
                    stagingRoot);

                File.WriteAllText(scriptPath, script, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetTempPath()
                };
                Process.Start(psi);

                message = $"Güncelleme ({tagName}) kuruluyor, oyun yeniden başlatılacak…";
                return true;
            }
            catch (Exception ex)
            {
                message = "Güncelleme paketi hazırlanırken hata oluştu: " + ex.Message;
                return false;
            }
        }

        public static bool TryExtractAndLocatePayload(string archivePath, string extractDir, string expectedExeName,
            out string payloadDir, out string error)
        {
            payloadDir = null;
            error = null;
            try
            {
                if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true);
                Directory.CreateDirectory(extractDir);
                ZipFile.ExtractToDirectory(archivePath, extractDir);

                if (IsValidUnityWindowsPayload(extractDir, expectedExeName))
                {
                    payloadDir = extractDir;
                    return true;
                }

                string[] subDirs = Directory.GetDirectories(extractDir);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    if (IsValidUnityWindowsPayload(subDirs[i], expectedExeName))
                    {
                        payloadDir = subDirs[i];
                        return true;
                    }
                }

                error = $"İndirilen arşiv geçerli bir oyun paketi değil ({expectedExeName} veya UnityPlayer.dll eksik).";
                return false;
            }
            catch (Exception ex)
            {
                error = "Arşiv çıkartılamadı: " + ex.Message;
                return false;
            }
        }

        static bool IsValidUnityWindowsPayload(string directory, string expectedExeName)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory)) return false;
            bool hasExe = File.Exists(Path.Combine(directory, expectedExeName)) ||
                          File.Exists(Path.Combine(directory, DefaultExeName)) ||
                          File.Exists(Path.Combine(directory, LegacyExeName));
            bool hasPlayerDll = File.Exists(Path.Combine(directory, "UnityPlayer.dll"));
            return hasExe && hasPlayerDll;
        }

        public static string BuildPowerShellUpdaterScript(int waitPid, string sourceDir, string targetDir,
            string targetExe, string stagingRoot)
        {
            static string EscapePsSingleQuoted(string s) => (s ?? string.Empty).Replace("'", "''");

            var sb = new StringBuilder();
            sb.AppendLine("$ErrorActionPreference = 'Stop'");
            sb.AppendLine($"$waitPid = {waitPid}");
            sb.AppendLine($"$source = '{EscapePsSingleQuoted(sourceDir)}'");
            sb.AppendLine($"$target = '{EscapePsSingleQuoted(targetDir)}'");
            sb.AppendLine($"$exe = '{EscapePsSingleQuoted(targetExe)}'");
            sb.AppendLine($"$staging = '{EscapePsSingleQuoted(stagingRoot)}'");
            sb.AppendLine("Wait-Process -Id $waitPid -Timeout 25 -ErrorAction SilentlyContinue");
            sb.AppendLine("Start-Sleep -Milliseconds 650");
            sb.AppendLine("for ($attempt = 1; $attempt -le 6; $attempt++) {");
            sb.AppendLine("    try {");
            sb.AppendLine("        Get-ChildItem -LiteralPath $source -Force | ForEach-Object {");
            sb.AppendLine("            Copy-Item -LiteralPath $_.FullName -Destination $target -Recurse -Force");
            sb.AppendLine("        }");
            sb.AppendLine("        break");
            sb.AppendLine("    } catch {");
            sb.AppendLine("        if ($attempt -eq 6) { throw }");
            sb.AppendLine("        Start-Sleep -Milliseconds 600");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            sb.AppendLine("if (Test-Path -LiteralPath $exe) {");
            sb.AppendLine("    Start-Process -FilePath $exe -WorkingDirectory $target");
            sb.AppendLine("}");
            sb.AppendLine("Start-Sleep -Seconds 1");
            sb.AppendLine("Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue");
            return sb.ToString();
        }
    }
}
