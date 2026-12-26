// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScrambledNet.Server;

/// <summary>
/// The key that Google gives to a program. It signs a request, and receives a token for one hour.
/// </summary>
public sealed class ServiceAccount
{
    const string TokenAddress = "https://oauth2.googleapis.com/token";
    const string Scope = "https://www.googleapis.com/auth/datastore";

    [JsonPropertyName("project_id")] public required string ProjectId { get; init; }
    [JsonPropertyName("client_email")] public required string Email { get; init; }
    [JsonPropertyName("private_key")] public required string PrivateKey { get; init; }

    public static ServiceAccount Read(string path)
    {
        return JsonSerializer.Deserialize<ServiceAccount>(File.ReadAllText(path))!;
    }

    public string GetToken(HttpClient http, DateTimeOffset now)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, TokenAddress);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
            ["assertion"] = CreateAssertion(now)
        });
        using HttpResponseMessage response = http.Send(request);
        response.EnsureSuccessStatusCode();
        using JsonDocument answer = JsonDocument.Parse(response.Content.ReadAsStream());
        return answer.RootElement.GetProperty("access_token").GetString()!;
    }

    public string CreateAssertion(DateTimeOffset now)
    {
        string header = Encode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "RS256", typ = "JWT" }));
        string claims = Encode(JsonSerializer.SerializeToUtf8Bytes(new
        {
            iss = Email, scope = Scope, aud = TokenAddress,
            iat = now.ToUnixTimeSeconds(), exp = now.AddMinutes(10).ToUnixTimeSeconds()
        }));
        using var key = RSA.Create();
        key.ImportFromPem(PrivateKey);
        byte[] signature = key.SignData(Encoding.ASCII.GetBytes($"{header}.{claims}"),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{header}.{claims}.{Encode(signature)}";
    }

    static string Encode(byte[] data)
    {
        return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
