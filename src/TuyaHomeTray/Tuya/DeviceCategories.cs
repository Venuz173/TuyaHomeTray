namespace TuyaHomeTray.Tuya;

/// <summary>Readable English names for Tuya's short category codes (e.g. "cz" = Socket).</summary>
public static class DeviceCategories
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        // Power
        ["cz"] = "Socket",
        ["pc"] = "Power Strip",
        ["kg"] = "Switch",
        ["tdq"] = "Switch",
        ["tgkg"] = "Dimmer Switch",
        ["tgq"] = "Dimmer",
        ["dlq"] = "Circuit Breaker",
        ["clkg"] = "Curtain Switch",

        // Lighting
        ["dj"] = "Light",
        ["dd"] = "Light Strip",
        ["xdd"] = "Ceiling Light",
        ["fwd"] = "Ambient Light",
        ["dc"] = "String Lights",
        ["fsd"] = "Ceiling Fan Light",

        // Climate and appliances
        ["kt"] = "Air Conditioner",
        ["fs"] = "Fan",
        ["qn"] = "Heater",
        ["rs"] = "Water Heater",
        ["cs"] = "Dehumidifier",
        ["jsq"] = "Humidifier",
        ["kj"] = "Air Purifier",
        ["sd"] = "Robot Vacuum",
        ["bh"] = "Kettle",
        ["cwwsq"] = "Pet Feeder",
        ["cl"] = "Curtain",
        ["ckmkzq"] = "Garage Door",

        // Security and sensors
        ["sp"] = "Camera",
        ["ms"] = "Smart Lock",
        ["mcs"] = "Door Sensor",
        ["pir"] = "Motion Sensor",
        ["wsdcg"] = "Temp & Humidity Sensor",
        ["ywbj"] = "Smoke Detector",
        ["rqbj"] = "Gas Detector",
        ["sj"] = "Water Leak Sensor",
        ["sgbj"] = "Siren",
        ["mal"] = "Alarm Panel",

        // Hubs and infrared
        ["wg2"] = "Gateway",
        ["wfcon"] = "Gateway",
        ["wnykq"] = "Smart IR Remote",
        ["infrared_tv"] = "TV (IR)",
        ["infrared_ac"] = "Air Conditioner (IR)",
        ["infrared_fan"] = "Fan (IR)",
        ["infrared_stb"] = "Set-top Box (IR)",
    };

    /// <summary>English name for a category code; unknown codes are shown as-is.</summary>
    public static string ToName(string code) =>
        string.IsNullOrEmpty(code) ? "-" : Names.TryGetValue(code, out var name) ? name : code;
}
