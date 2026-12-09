using Acuative.InsideEdge.Application.Interfaces.Identity;

namespace Acuative.InsideEdge.UnitTests.Application;

internal sealed class FakePasswordCipher : IPasswordCipher
{
    public string Encrypt(string plainText) => "enc:" + plainText;

    public bool Matches(string plainText, string? storedCipherText) =>
        string.Equals(storedCipherText?.Trim(), Encrypt(plainText), StringComparison.Ordinal);
}
