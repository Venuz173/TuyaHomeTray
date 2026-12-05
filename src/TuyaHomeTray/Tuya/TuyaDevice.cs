using System.Text.Json;

namespace TuyaHomeTray.Tuya;

/// <summary>A device as returned by the Tuya Cloud API, with its current status values.</summary>
public sealed class TuyaDevice
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Category { get; init; } = "";
    public bool Online { get; init; }

    /// <summary>Status values by code, e.g. "switch_1" = true, "bright_value_v2" = 500.</summary>
    public Dictionary<string, JsonElement> Status { get; init; } = new();

    // Codes Tuya uses for the main power switch, in order of preference
    private static readonly string[] PreferredSwitchCodes = { "switch_led", "switch_1", "switch" };

    /// <summary>The status code that turns this device on/off, or null if it has none.</summary>
    public string? SwitchCode
    {
        get
        {
            foreach (var code in PreferredSwitchCodes)
                if (Status.TryGetValue(code, out var v) && IsBool(v)) return code;

            return Status.FirstOrDefault(s => s.Key.StartsWith("switch") && IsBool(s.Value)).Key;
        }
    }

    /// <summary>True/false when the device has a power switch, null otherwise.</summary>
    public bool? IsOn => SwitchCode is { } code ? Status[code].GetBoolean() : null;

    private static bool IsBool(JsonElement v) =>
        v.ValueKind is JsonValueKind.True or JsonValueKind.False;

    public static TuyaDevice FromJson(JsonElement json)
    {
        var status = new Dictionary<string, JsonElement>();
        if (json.TryGetProperty("status", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in list.EnumerateArray())
            {
                if (item.TryGetProperty("code", out var code) && item.TryGetProperty("value", out var value))
                    status[code.GetString() ?? ""] = value.Clone();
            }
        }

        return new TuyaDevice
        {
            Id = GetString(json, "id"),
            Name = GetString(json, "name"),
            Category = GetString(json, "category"),
            Online = json.TryGetProperty("online", out var online) && online.ValueKind == JsonValueKind.True,
            Status = status,
        };
    }

    private static string GetString(JsonElement json, string name) =>
        json.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
