using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using YappyBirthday.Secret;

namespace YappyBirthday.Tests;

/// <summary>
/// The encrypted message file format (P5b item 1). Codes and messages are made up. Iterations are the 100,000 minimum
/// everywhere except the 2,000,000 round trip and the 600,000 legacy-file and layout cases, to keep the run short.
/// </summary>
public class SecretMessageFileTests
{
    private const string Code = "4071";
    private const string Message = "LFirst line-CMiddle-RRight edge-L-CThe End";
    private const string NonAscii = "CÜnïcödé ✓";
    private const int Fast = 100000;

    private static readonly byte[] Salt = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();
    private static readonly byte[] Nonce = Enumerable.Range(101, 12).Select(i => (byte)i).ToArray();

    private static byte[] Fixed(string message = Message, int iterations = Fast) =>
        SecretMessageFile.Encrypt(message, Code, iterations, Salt, Nonce);

    [Fact]
    public void AesGcm_IsSupported() => Assert.True(AesGcm.IsSupported);

    [Fact]
    public void DefaultIterations_Is2000000() => Assert.Equal(2000000, SecretMessageFile.DefaultIterations);

    [Fact]
    public void RoundTrip_2000000_IncludingNonAscii()
    {
        foreach (var message in new[] { Message, NonAscii })
        {
            var file = SecretMessageFile.Encrypt(message, Code);
            Assert.Equal(2000000u, BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(9, 4)));
            var opened = Assert.IsType<SecretMessageFile.Opened>(SecretMessageFile.Open(file, Code));
            Assert.Equal(message, opened.Message);
            if (message == Message)
            {
                Assert.IsType<SecretMessageFile.WrongCode>(SecretMessageFile.Open(file, "4072"));
            }
        }
    }

    [Fact]
    public void Legacy600000File_StillOpens()
    {
        // A file written before the default moved to 2,000,000: read with the count in its header.
        foreach (var message in new[] { Message, NonAscii })
        {
            var file = Fixed(message, 600000);
            Assert.Equal(600000u, BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(9, 4)));
            var opened = Assert.IsType<SecretMessageFile.Opened>(SecretMessageFile.Open(file, Code));
            Assert.Equal(message, opened.Message);
        }
    }

    [Fact]
    public void WrongCode_GivesWrongCode()
    {
        var file = Fixed();
        Assert.IsType<SecretMessageFile.WrongCode>(SecretMessageFile.Open(file, "4072"));
        Assert.IsType<SecretMessageFile.WrongCode>(SecretMessageFile.Open(file, ""));
        Assert.IsType<SecretMessageFile.WrongCode>(SecretMessageFile.Open(file, "4071 "));
    }

    [Theory]
    [InlineData(57)] // first ciphertext byte
    [InlineData(41)] // tag
    [InlineData(56)] // tag, last byte
    [InlineData(13)] // salt
    [InlineData(29)] // nonce
    public void OneFlippedBit_GivesWrongCode(int offset)
    {
        var file = Fixed();
        Assert.IsType<SecretMessageFile.Opened>(SecretMessageFile.Open(file, Code));
        file[offset] ^= 0x01;
        Assert.IsType<SecretMessageFile.WrongCode>(SecretMessageFile.Open(file, Code));
    }

    [Fact]
    public void BadHeader_GivesDamaged()
    {
        var magic = Fixed();
        magic[0] = (byte)'X';
        Assert.IsType<SecretMessageFile.Damaged>(SecretMessageFile.Open(magic, Code));

        var version = Fixed();
        version[8] = 2;
        Assert.IsType<SecretMessageFile.Damaged>(SecretMessageFile.Open(version, Code));

        foreach (var iterations in new uint[] { 0, 20000000 })
        {
            var file = Fixed();
            BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(9, 4), iterations);
            Assert.False(SecretMessageFile.HasValidHeader(file));
            Assert.IsType<SecretMessageFile.Damaged>(SecretMessageFile.Open(file, Code));
        }

        var shortFile = Fixed()[..56];
        Assert.Equal(56, shortFile.Length);
        Assert.IsType<SecretMessageFile.Damaged>(SecretMessageFile.Open(shortFile, Code));
        Assert.IsType<SecretMessageFile.Damaged>(SecretMessageFile.Open([], Code));

        Assert.True(SecretMessageFile.HasValidHeader(Fixed()));
    }

    [Fact]
    public void InvalidUtf8_AfterGoodTag_GivesDamaged()
    {
        // Built here with BCL calls: a valid header and tag over bytes that aren't UTF-8.
        var file = new byte[57 + 2];
        "YAPPYMSG"u8.CopyTo(file);
        file[8] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(9, 4), Fast);
        Salt.CopyTo(file, 13);
        Nonce.CopyTo(file, 29);
        var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(Code), Salt, Fast, HashAlgorithmName.SHA256, 32);
        using (var aes = new AesGcm(key, 16))
        {
            aes.Encrypt(Nonce, new byte[] { 0xC3, 0x28 }, file.AsSpan(57, 2), file.AsSpan(41, 16), file.AsSpan(0, 41));
        }

        Assert.IsType<SecretMessageFile.Damaged>(SecretMessageFile.Open(file, Code));
    }

    [Fact]
    public void Layout_MatchesTable()
    {
        foreach (var message in new[] { Message, NonAscii })
        {
            var file = Fixed(message, 600000);
            Assert.Equal(57 + Encoding.UTF8.GetByteCount(message), file.Length);
            Assert.Equal("YAPPYMSG"u8.ToArray(), file[..8]);
            Assert.Equal((byte)1, file[8]);
            Assert.Equal(new byte[] { 0xC0, 0x27, 0x09, 0x00 }, file[9..13]);
            Assert.Equal(600000u, BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(9, 4)));
            Assert.Equal(Salt, file[13..29]);
            Assert.Equal(Nonce, file[29..41]);
        }
    }

    [Fact]
    public void IndependentDecrypt_OpensLibraryFile()
    {
        var file = SecretMessageFile.Encrypt(NonAscii, Code, Fast);

        // From the table only: magic 0..8, version 8, iterations 9..13 (LE), salt 13..29, nonce 29..41, tag 41..57,
        // ciphertext 57.., associated data 0..41.
        var iterations = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(9, 4));
        var salt = file.AsSpan(13, 16).ToArray();
        var nonce = file.AsSpan(29, 12);
        var tag = file.AsSpan(41, 16);
        var ciphertext = file.AsSpan(57);
        var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(Code), salt, iterations, HashAlgorithmName.SHA256, 32);
        var plaintext = new byte[ciphertext.Length];
        using (var aes = new AesGcm(key, 16))
        {
            aes.Decrypt(nonce, ciphertext, tag, plaintext, file.AsSpan(0, 41));
        }

        Assert.Equal(Encoding.UTF8.GetBytes(NonAscii), plaintext);
        Assert.Equal(NonAscii, Encoding.UTF8.GetString(plaintext));
    }

    [Fact]
    public void TwoEncryptions_Differ()
    {
        var a = SecretMessageFile.Encrypt(Message, Code, Fast);
        var b = SecretMessageFile.Encrypt(Message, Code, Fast);
        Assert.NotEqual(a, b);
        Assert.NotEqual(a[13..29], b[13..29]);
        Assert.NotEqual(a[29..41], b[29..41]);
    }

    [Fact]
    public void FixedSaltAndNonce_AreDeterministic_AndLengthsChecked()
    {
        Assert.Equal(Fixed(), Fixed());
        var e = Assert.Throws<ArgumentException>(() => SecretMessageFile.Encrypt(Message, Code, Fast, new byte[15], Nonce));
        Assert.Equal("salt", e.ParamName);
        Assert.DoesNotContain(Code, e.Message);
        Assert.DoesNotContain(Message, e.Message);
        e = Assert.Throws<ArgumentException>(() => SecretMessageFile.Encrypt(Message, Code, Fast, Salt, new byte[11]));
        Assert.Equal("nonce", e.ParamName);
    }
}
