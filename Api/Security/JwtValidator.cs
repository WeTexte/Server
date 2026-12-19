using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WeText.Api.Security;

public sealed record JwtUserClaims(
    [property: JsonPropertyName("uuid")] string Uuid,
    [property: JsonPropertyName("userName")] string UserName,
    [property: JsonPropertyName("pseudo")] string? Pseudo,
    [property: JsonPropertyName("profilePicturePath")] string? ProfilePicturePath,
    [property: JsonPropertyName("exp")] long Exp
);

public sealed class JwtValidator : IDisposable
{
    private readonly RSA _rsa;
    
    public JwtValidator(string publicKeyPem)
    {
        _rsa = RSA.Create();
        _rsa.ImportFromPem(publicKeyPem);
    }
    
    public JwtUserClaims? ValidateToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        string[] parts = token.Split('.');
        if (parts.Length != 3)
            return null;

        try
        {
            byte[] headerBytes = Base64UrlDecode(parts[0]);
            using var headerDoc = JsonDocument.Parse(headerBytes);
            if (!headerDoc.RootElement.TryGetProperty("alg", out var algProp) ||
                algProp.GetString() != "RS256")
            {
                return null;
            }

            byte[] signedData = Encoding.UTF8.GetBytes($"{parts[0]}.{parts[1]}");
            byte[] signature = Base64UrlDecode(parts[2]);

            if (!_rsa.VerifyData(signedData, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                return null;

            byte[] payloadBytes = Base64UrlDecode(parts[1]);
            var claims = JsonSerializer.Deserialize<JwtUserClaims>(payloadBytes);
            if (claims is null || string.IsNullOrWhiteSpace(claims.Uuid))
                return null;

            long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (nowUnix >= claims.Exp)
                return null;

            return claims;
        }
        catch
        {
            return null;
        }
    }

    private static byte[] Base64UrlDecode(string input)
    {
        string base64 = input.Replace('-', '+').Replace('_', '/');
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        return Convert.FromBase64String(base64);
    }

    public void Dispose() => _rsa.Dispose();
}