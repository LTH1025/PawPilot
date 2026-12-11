using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace PawPilot.Models;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private static string? _folder;

    public static string FolderPath => _folder ??= FindWritableFolder();

    public static string FilePath => Path.Combine(FolderPath, "settings.json");

    public static AppSettings Load()
    {
        foreach (var candidate in CandidateFolders())
        {
            try
            {
                var file = Path.Combine(candidate, "settings.json");
                if (!File.Exists(file))
                {
                    continue;
                }

                var json = File.ReadAllText(file);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.Scale = Math.Clamp(loaded.Scale, 0.8, 1.35);
                    loaded.GamepadDeadzone = Math.Clamp(loaded.GamepadDeadzone, 0.15, 0.6);
                    _folder = candidate;
                    return loaded;
                }
            }
            catch
            {
                // Try the next location.
            }
        }

        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        foreach (var candidate in CandidateFolders())
        {
            try
            {
                Directory.CreateDirectory(candidate);
                File.WriteAllText(Path.Combine(candidate, "settings.json"), json);
                _folder = candidate;
                return;
            }
            catch
            {
                // Try the next location.
            }
        }
    }

    public static void ApplyStartup(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            if (key is null)
            {
                return;
            }

            if (enabled)
            {
                var exe = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exe))
                {
                    key.SetValue("PawPilot", $"\"{exe}\"");
                }
            }
            else
            {
                key.DeleteValue("PawPilot", throwOnMissingValue: false);
            }
        }
        catch
        {
            // Ignore registry policy restrictions.
        }
    }

    private static IEnumerable<string> CandidateFolders()
    {
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PawPilot");
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PawPilot");
        yield return Path.Combine(AppContext.BaseDirectory, "settings");
        yield return Path.Combine(Path.GetTempPath(), "PawPilot");
    }

    private static string FindWritableFolder()
    {
        foreach (var candidate in CandidateFolders())
        {
            try
            {
                Directory.CreateDirectory(candidate);
                var probe = Path.Combine(candidate, ".write-test");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return candidate;
            }
            catch
            {
                // Try the next location.
            }
        }

        return Path.Combine(Path.GetTempPath(), "PawPilot");
    }
}
