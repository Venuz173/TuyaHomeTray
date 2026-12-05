using System.Text.Json;
using System.Text.Json.Serialization;

namespace TuyaHomeTray;

/// <summary>
/// User settings, stored in %APPDATA%\TuyaHomeTray\config.json
/// (outside the repository, so the secret is never committed).
/// </summary>
public sealed class AppConfig
{
    /// <summary>API endpoint of the cloud project's data center, e.g. https://openapi.tuyaus.com</summary>
    public string Endpoint { get; set; } = "https://openapi.tuyaus.com";

    /// <summary>Access ID / Client ID from the cloud project overview.</summary>
    public string AccessId { get; set; } = "";

    /// <summary>Access Secret / Client Secret from the cloud project overview.</summary>
    public string AccessSecret { get; set; } = "";

    /// <summary>Optional: Tuya user ID of the linked app account. Leave empty to list all linked devices.</summary>
    public string Uid { get; set; } = "";

    /// <summary>Devices the user chose to hide from the list (they stay in the Tuya account).</summary>
    public List<string> HiddenDeviceIds { get; set; } = new();

    public static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TuyaHomeTray");

    public static string FilePath => Path.Combine(Folder, "config.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// Endpoint as a valid absolute URL ("openapi.tuyaus.com" becomes "https://openapi.tuyaus.com"),
    /// or null when it cannot be understood.
    /// </summary>
    [JsonIgnore]
    public Uri? EndpointUri
    {
        get
        {
            var text = (Endpoint ?? "").Trim().TrimEnd('/');
            if (text.Length == 0) return null;
            if (!text.Contains("://")) text = "https://" + text;
            return Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri : null;
        }
    }

    [JsonIgnore]
    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(Endpoint) &&
        !string.IsNullOrWhiteSpace(AccessId) &&
        !string.IsNullOrWhiteSpace(AccessSecret);

    /// <summary>Loads the config file, or writes an empty template when it does not exist yet.</summary>
    public static AppConfig LoadOrCreate()
    {
        if (File.Exists(FilePath))
        {
            var json = File.ReadAllText(FilePath);
            var loaded = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            loaded.HiddenDeviceIds ??= new List<string>();
            return loaded;
        }

        var config = new AppConfig();
        config.Save();
        return config;
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
    }
}
