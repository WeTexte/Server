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
        //
        return null;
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