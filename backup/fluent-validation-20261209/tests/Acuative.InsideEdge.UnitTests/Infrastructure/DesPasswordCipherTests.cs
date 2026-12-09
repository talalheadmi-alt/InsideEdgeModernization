using Acuative.InsideEdge.Infrastructure.Identity;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

public sealed class DesPasswordCipherTests
{
    // Test values only; the real passphrase and IV come from configuration.
    private readonly DesPasswordCipher _cipher = new(Options.Create(new LegacyPasswordOptions
    {
        Passphrase = "TestKey1-not-the-real-one",
        InitializationVector = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
    }));

    [Fact]
    public void Same_input_gives_the_same_base64_output()
    {
        var first = _cipher.Encrypt("Secret1!");

        Assert.Equal(first, _cipher.Encrypt("Secret1!"));
        Assert.Equal(16, Convert.FromBase64String(first).Length); // 8 characters + PKCS7 padding = 2 DES blocks
    }

    [Fact]
    public void Different_inputs_give_different_outputs() =>
        Assert.NotEqual(_cipher.Encrypt("Secret1!"), _cipher.Encrypt("Secret2!"));

    [Fact]
    public void Matches_compares_against_stored_cipher_text()
    {
        var stored = _cipher.Encrypt("Secret1!") + "   "; // char columns can be space-padded

        Assert.True(_cipher.Matches("Secret1!", stored));
        Assert.False(_cipher.Matches("secret1!", stored));
        Assert.False(_cipher.Matches("Secret1!", null));
    }

    [Fact]
    public void A_key_shorter_than_eight_characters_is_rejected() =>
        Assert.ThrowsAny<Exception>(() => new DesPasswordCipher(Options.Create(new LegacyPasswordOptions
        {
            Passphrase = "short",
            InitializationVector = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        })));
}
