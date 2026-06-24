using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GipLock.Domain.Interfaces;
using Microsoft.Extensions.Configuration;

namespace GipLock.Infrastructure.Tuya;

public class TuyaRestClient : ITuyaClient
{
    private readonly HttpClient _httpClient;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _baseUrl;

    public TuyaRestClient(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _clientId = configuration["Tuya:ClientId"] ?? throw new InvalidOperationException("Tuya ClientId not configured");
        _clientSecret = configuration["Tuya:ClientSecret"] ?? throw new InvalidOperationException("Tuya ClientSecret not configured");
        _baseUrl = configuration["Tuya:BaseUrl"] ?? "https://openapi.tuyaus.com";
    }

    public async Task<bool> UnlockDeviceAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        var url = $"/v1.0/devices/{deviceId}/commands";
        var payload = new
        {
            commands = new[]
            {
                new
                {
                    code = "unlock_fingerprint",
                    value = true
                }
            }
        };

        var response = await SendRequestAsync(HttpMethod.Post, url, payload, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<TuyaDeviceStatus> GetDeviceStatusAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        var url = $"/v1.0/devices/{deviceId}/status";
        var response = await SendRequestAsync(HttpMethod.Get, url, null, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new TuyaDeviceStatus(false, null, null);
        }

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var data = JsonSerializer.Deserialize<JsonElement>(content);

        int? batteryLevel = null;
        bool isOnline = false;

        if (data.TryGetProperty("result", out var result))
        {
            foreach (var item in result.EnumerateArray())
            {
                if (item.TryGetProperty("code", out var code))
                {
                    if (code.GetString() == "battery_percentage" && item.TryGetProperty("value", out var value))
                    {
                        batteryLevel = value.GetInt32();
                    }
                }
            }
        }

        if (data.TryGetProperty("success", out var success))
        {
            isOnline = success.GetBoolean();
        }

        return new TuyaDeviceStatus(isOnline, batteryLevel, isOnline ? DateTime.UtcNow : null);
    }

    public async Task<string> CreateGuestPassAsync(string deviceId, DateTime validFrom, DateTime validTo, CancellationToken cancellationToken = default)
    {
        var url = $"/v1.0/devices/{deviceId}/door-lock/temp-password";
        var payload = new
        {
            password = GenerateRandomPassword(),
            effective_time = new DateTimeOffset(validFrom).ToUnixTimeSeconds(),
            invalid_time = new DateTimeOffset(validTo).ToUnixTimeSeconds(),
            name = "GuestPass"
        };

        var response = await SendRequestAsync(HttpMethod.Post, url, payload, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var data = JsonSerializer.Deserialize<JsonElement>(content);

        if (data.TryGetProperty("result", out var result) && result.TryGetProperty("password", out var password))
        {
            return password.GetString() ?? throw new InvalidOperationException("Failed to create guest pass");
        }

        throw new InvalidOperationException("Failed to create guest pass");
    }

    private async Task<HttpResponseMessage> SendRequestAsync(HttpMethod method, string url, object? payload, CancellationToken cancellationToken)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        var accessToken = await GetAccessTokenAsync(cancellationToken);

        var fullUrl = $"{_baseUrl}{url}";
        var request = new HttpRequestMessage(method, fullUrl);

        string bodyString = string.Empty;
        if (payload != null)
        {
            bodyString = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(bodyString, Encoding.UTF8, "application/json");
        }

        var stringToSign = $"{_clientId}{accessToken}{timestamp}{method.Method.ToUpper()}\n\n\n{url}";
        var sign = ComputeHmacSha256(stringToSign, _clientSecret);

        request.Headers.Add("client_id", _clientId);
        request.Headers.Add("access_token", accessToken);
        request.Headers.Add("t", timestamp);
        request.Headers.Add("sign", sign);
        request.Headers.Add("sign_method", "HMAC-SHA256");

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        var stringToSign = $"{_clientId}{timestamp}";
        var sign = ComputeHmacSha256(stringToSign, _clientSecret);

        var request = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/v1.0/token?grant_type=1");
        request.Headers.Add("client_id", _clientId);
        request.Headers.Add("t", timestamp);
        request.Headers.Add("sign", sign);
        request.Headers.Add("sign_method", "HMAC-SHA256");

        var response = await _httpClient.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var data = JsonSerializer.Deserialize<JsonElement>(content);

        if (data.TryGetProperty("result", out var result) && result.TryGetProperty("access_token", out var token))
        {
            return token.GetString() ?? throw new InvalidOperationException("Failed to get access token");
        }

        throw new InvalidOperationException("Failed to get access token");
    }

    private static string ComputeHmacSha256(string message, string secret)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var messageBytes = Encoding.UTF8.GetBytes(message);

        using var hmac = new HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(messageBytes);
        return Convert.ToHexString(hashBytes).ToUpperInvariant();
    }

    private static string GenerateRandomPassword()
    {
        return Random.Shared.Next(100000, 999999).ToString();
    }
}
