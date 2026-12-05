using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TuyaHomeTray.Tuya;

/// <summary>Error returned by the Tuya Cloud API (success = false).</summary>
public sealed class TuyaApiException(int code, string message)
    : Exception($"Tuya API error {code}: {message}")
{
    public int Code { get; } = code;
}

/// <summary>
/// Minimal client for the official Tuya Cloud API (https://developer.tuya.com).
/// Signs every request with HMAC-SHA256 and keeps the access token fresh by itself,
/// so the user never has to "log in again".
/// </summary>
public sealed class TuyaCloudClient : IDisposable
{
    private const int TokenInvalidCode = 1010;

    private readonly HttpClient _http;
    private readonly string _accessId;
    private readonly byte[] _secret;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private string? _accessToken;
    private string? _refreshToken;
    private DateTimeOffset _tokenExpiresAt;

    public TuyaCloudClient(Uri endpoint, string accessId, string accessSecret)
    {
        _http = new HttpClient
        {
            BaseAddress = endpoint,
            Timeout = TimeSpan.FromSeconds(15),
        };
        _accessId = accessId.Trim();
        _secret = Encoding.UTF8.GetBytes(accessSecret.Trim());
    }

    // ---------- Device operations ----------

    /// <summary>
    /// Lists devices. With a uid: that user's devices. Without: all devices of
    /// app accounts linked to the cloud project.
    /// </summary>
    public async Task<List<TuyaDevice>> GetDevicesAsync(string? uid = null, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(uid))
        {
            var result = await GetAsync($"/v1.0/users/{uid.Trim()}/devices", ct);
            return ReadDeviceArray(result);
        }

        var devices = new List<TuyaDevice>();
        string? lastRowKey = null;
        while (true)
        {
            var path = "/v1.0/iot-01/associated-users/devices?size=100";
            if (lastRowKey != null) path += "&last_row_key=" + Uri.EscapeDataString(lastRowKey);

            var result = await GetAsync(path, ct);
            devices.AddRange(ReadDeviceArray(result));

            bool hasMore = result.ValueKind == JsonValueKind.Object &&
                           result.TryGetProperty("has_more", out var more) && more.ValueKind == JsonValueKind.True;
            lastRowKey = result.ValueKind == JsonValueKind.Object &&
                         result.TryGetProperty("last_row_key", out var key) ? key.GetString() : null;

            if (!hasMore || string.IsNullOrEmpty(lastRowKey)) break;
        }
        return devices;
    }

    /// <summary>Sends one command, e.g. ("switch_1", true).</summary>
    public Task SendCommandAsync(string deviceId, string code, object value, CancellationToken ct = default)
    {
        var body = JsonSerializer.Serialize(new { commands = new[] { new { code, value } } });
        return PostAsync($"/v1.0/devices/{deviceId}/commands", body, ct);
    }

    private static List<TuyaDevice> ReadDeviceArray(JsonElement result)
    {
        // Some endpoints return the array directly, others wrap it in { "devices": [...] }
        var array = result.ValueKind == JsonValueKind.Object && result.TryGetProperty("devices", out var d) ? d : result;
        return array.ValueKind == JsonValueKind.Array
            ? array.EnumerateArray().Select(TuyaDevice.FromJson).ToList()
            : new List<TuyaDevice>();
    }

    // ---------- Generic requests with automatic token handling ----------

    public Task<JsonElement> GetAsync(string pathAndQuery, CancellationToken ct = default) =>
        SendWithTokenAsync(HttpMethod.Get, pathAndQuery, null, ct);

    public Task<JsonElement> PostAsync(string path, string jsonBody, CancellationToken ct = default) =>
        SendWithTokenAsync(HttpMethod.Post, path, jsonBody, ct);

    private async Task<JsonElement> SendWithTokenAsync(HttpMethod method, string pathAndQuery, string? body, CancellationToken ct)
    {
        await EnsureTokenAsync(ct);
        try
        {
            return await SendAsync(method, pathAndQuery, body, _accessToken, ct);
        }
        catch (TuyaApiException ex) when (ex.Code == TokenInvalidCode)
        {
            // Token was revoked or expired early: get a new one and try once more
            _accessToken = null;
            await EnsureTokenAsync(ct);
            return await SendAsync(method, pathAndQuery, body, _accessToken, ct);
        }
    }

    private async Task EnsureTokenAsync(CancellationToken ct)
    {
        await _tokenLock.WaitAsync(ct);
        try
        {
            // Renew 2 minutes before expiry
            if (_accessToken != null && DateTimeOffset.UtcNow < _tokenExpiresAt.AddMinutes(-2))
                return;

            JsonElement result;
            if (_refreshToken != null)
            {
                try
                {
                    result = await SendAsync(HttpMethod.Get, $"/v1.0/token/{_refreshToken}", null, null, ct);
                }
                catch (TuyaApiException)
                {
                    result = await SendAsync(HttpMethod.Get, "/v1.0/token?grant_type=1", null, null, ct);
                }
            }
            else
            {
                result = await SendAsync(HttpMethod.Get, "/v1.0/token?grant_type=1", null, null, ct);
            }

            _accessToken = result.GetProperty("access_token").GetString();
            _refreshToken = result.GetProperty("refresh_token").GetString();
            _tokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(result.GetProperty("expire_time").GetInt32());
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    // ---------- Signing (Tuya Cloud API signature, HMAC-SHA256) ----------

    private async Task<JsonElement> SendAsync(HttpMethod method, string pathAndQuery, string? body,
        string? accessToken, CancellationToken ct)
    {
        string t = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        string nonce = Guid.NewGuid().ToString("N");
        string sign = Sign(method.Method, pathAndQuery, body ?? "", accessToken, t, nonce);

        using var request = new HttpRequestMessage(method, pathAndQuery);
        request.Headers.Add("client_id", _accessId);
        request.Headers.Add("sign", sign);
        request.Headers.Add("t", t);
        request.Headers.Add("nonce", nonce);
        request.Headers.Add("sign_method", "HMAC-SHA256");
        if (accessToken != null) request.Headers.Add("access_token", accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (body != null) request.Content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(request, ct);
        string text = await response.Content.ReadAsStringAsync(ct);

        JsonElement root;
        try
        {
            using var doc = JsonDocument.Parse(text);
            root = doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new TuyaApiException((int)response.StatusCode, "Unexpected response from server");
        }

        if (!root.TryGetProperty("success", out var success) || success.ValueKind != JsonValueKind.True)
        {
            int code = root.TryGetProperty("code", out var c) && c.TryGetInt32(out var n) ? n : 0;
            string msg = root.TryGetProperty("msg", out var m) ? m.GetString() ?? "" : "Unknown error";
            throw new TuyaApiException(code, msg);
        }

        return root.TryGetProperty("result", out var r) ? r : default;
    }

    /// <summary>
    /// sign = HMAC-SHA256(client_id + [access_token] + t + nonce + stringToSign, secret).ToUpper()
    /// stringToSign = METHOD \n SHA256(body) \n (headers, empty) \n url-with-sorted-query
    /// </summary>
    internal string Sign(string method, string pathAndQuery, string body, string? accessToken, string t, string nonce)
    {
        string stringToSign = string.Join("\n",
            method.ToUpperInvariant(),
            Sha256Hex(body),
            "",
            CanonicalUrl(pathAndQuery));

        string message = _accessId + (accessToken ?? "") + t + nonce + stringToSign;
        using var hmac = new HMACSHA256(_secret);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(message))); // upper-case hex
    }

    /// <summary>Path plus query parameters sorted by name, as Tuya expects in the signature.</summary>
    internal static string CanonicalUrl(string pathAndQuery)
    {
        int q = pathAndQuery.IndexOf('?');
        if (q < 0) return pathAndQuery;

        string path = pathAndQuery[..q];
        var parts = pathAndQuery[(q + 1)..]
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .OrderBy(p => p.Split('=')[0], StringComparer.Ordinal);
        return path + "?" + string.Join("&", parts);
    }

    private static string Sha256Hex(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    public void Dispose()
    {
        _http.Dispose();
        _tokenLock.Dispose();
    }
}
