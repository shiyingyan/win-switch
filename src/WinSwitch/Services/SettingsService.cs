using System.IO;
using System.Text.Json;
using WinSwitch.Core.Models;

namespace WinSwitch.Services;

/// <summary>
/// Loads and saves <see cref="AppSettings"/> as JSON in %LocalAppData%\WinSwitch\settings.json.
/// </summary>
public sealed class SettingsService
{
    private readonly string _settingsDir;
    private readonly string _settingsPath;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public SettingsService(string? directory = null)
    {
        _settingsDir = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WinSwitch");
        _settingsPath = Path.Combine(_settingsDir, "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsPath)) return new AppSettings();
            var json = File.ReadAllText(_settingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOpts);
            return settings ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(_settingsDir);
            var json = JsonSerializer.Serialize(settings, JsonOpts);
            File.WriteAllText(_settingsPath, json);
        }
        catch { }
    }
}
