using System.Security.Cryptography;
using System.Text;

namespace BookVerse.App.Services;

/// <summary>
/// Saltad SHA-256, samma beräkning som i SQL-skriptet:
///     HASHBYTES('SHA2_256', Salt + CAST(N'lösenord' AS varbinary(max)))
/// nvarchar lagras som UTF-16 (little endian) – därför Encoding.Unicode här.
/// </summary>
public static class PasswordHasher
{
    public static byte[] Hash(string password, byte[] salt)
    {
        var passwordBytes = Encoding.Unicode.GetBytes(password);
        var data = new byte[salt.Length + passwordBytes.Length];
        salt.CopyTo(data, 0);
        passwordBytes.CopyTo(data, salt.Length);
        return SHA256.HashData(data);
    }

    /// <summary>Jämför i konstant tid så att svarstiden inte avslöjar hur många byte som stämde.</summary>
    public static bool Verify(string password, byte[] salt, byte[] expectedHash) =>
        CryptographicOperations.FixedTimeEquals(Hash(password, salt), expectedHash);

    public static byte[] NewSalt() => RandomNumberGenerator.GetBytes(16);
}
