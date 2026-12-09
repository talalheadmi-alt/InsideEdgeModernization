namespace Acuative.InsideEdge.Application.Interfaces.Identity;

public interface IPasswordCipher
{
    string Encrypt(string plainText);

    bool Matches(string plainText, string? storedCipherText);
}
