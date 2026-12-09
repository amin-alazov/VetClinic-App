using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace VetClinicApp.Services.Common;

public sealed class JwtSigningKeyProvider
{
    public string Issuer { get; }

    public string Audience { get; }

    public int ExpiryHours { get; }

    public SymmetricSecurityKey SigningKey { get; }

    public JwtSigningKeyProvider(IConfiguration configuration)
    {
        Issuer = configuration["Jwt:Issuer"] ?? "VetClinicApp";
        Audience = configuration["Jwt:Audience"] ?? "VetClinicApp.McpClient";
        ExpiryHours = int.TryParse(configuration["Jwt:ExpiryHours"], out var hours) && hours > 0 ? hours : 24;

        var configuredSecret = configuration["Jwt:SigningKey"];
        byte[] keyBytes;

        if (!string.IsNullOrWhiteSpace(configuredSecret) && Encoding.UTF8.GetByteCount(configuredSecret) >= 32)
        {
            keyBytes = Encoding.UTF8.GetBytes(configuredSecret);
        }
        else
        {
            // Git deposuna hiçbir gizli anahtar yazmadan yerel kullanıcı profilinde güvenli anahtar üret ve sakla
            var appDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VetClinicApp");
            Directory.CreateDirectory(appDataDir);

            var keyFilePath = Path.Combine(appDataDir, "jwt-signing.key");
            if (File.Exists(keyFilePath))
            {
                var base64 = File.ReadAllText(keyFilePath).Trim();
                keyBytes = Convert.FromBase64String(base64);
            }
            else
            {
                keyBytes = RandomNumberGenerator.GetBytes(48);
                File.WriteAllText(keyFilePath, Convert.ToBase64String(keyBytes));
            }
        }

        SigningKey = new SymmetricSecurityKey(keyBytes);
    }
}
