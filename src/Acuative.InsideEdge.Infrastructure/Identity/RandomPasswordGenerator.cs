using System.Security.Cryptography;
using Acuative.InsideEdge.Application.Interfaces.Identity;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class RandomPasswordGenerator : IPasswordGenerator
{
    private const int Length = 12;
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!#$%*+-=?@";
    private const string All = Upper + Lower + Digits + Symbols;

    public string GenerateTemporaryPassword()
    {
        var chars = new char[Length];
        chars[0] = Pick(Upper);
        chars[1] = Pick(Lower);
        chars[2] = Pick(Digits);
        chars[3] = Pick(Symbols);

        for (var i = 4; i < chars.Length; i++)
        {
            chars[i] = Pick(All);
        }

        RandomNumberGenerator.Shuffle(chars.AsSpan());
        return new string(chars);
    }

    private static char Pick(string set) => set[RandomNumberGenerator.GetInt32(set.Length)];
}
