using System.Security.Cryptography;
using System.Text;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class DesPasswordCipher : IPasswordCipher
{
    private readonly byte[] _key;
    private readonly byte[] _iv;

    public DesPasswordCipher(IOptions<LegacyPasswordOptions> options)
    {
        var settings = options.Value;
        _key = Encoding.UTF8.GetBytes(settings.Passphrase[..8]);
        _iv = Convert.FromBase64String(settings.InitializationVector);

        if (_key.Length != 8 || _iv.Length != 8)
        {
            throw new InvalidOperationException("The legacy password key and IV must both be 8 bytes.");
        }
    }

    public string Encrypt(string plainText)
    {
        ArgumentNullException.ThrowIfNull(plainText);

#pragma warning disable CA5351 // Legacy compatibility: the stored passwords use DES.
        using var des = DES.Create();
#pragma warning restore CA5351
        des.Key = _key;
        var cipherBytes = des.EncryptCbc(Encoding.UTF8.GetBytes(plainText), _iv, PaddingMode.PKCS7);
        return Convert.ToBase64String(cipherBytes);
    }

    public bool Matches(string plainText, string? storedCipherText)
    {
        if (string.IsNullOrWhiteSpace(storedCipherText))
        {
            return false;
        }

        var computed = Encoding.UTF8.GetBytes(Encrypt(plainText));
        var stored = Encoding.UTF8.GetBytes(storedCipherText.Trim());
        return CryptographicOperations.FixedTimeEquals(computed, stored);
    }
}
