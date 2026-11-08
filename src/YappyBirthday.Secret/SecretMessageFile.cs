using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace YappyBirthday.Secret;

/// <summary>
/// The encrypted secret message file (decision 12824c9b), the one place its format lives. All integers little-endian:
/// <code>
/// offset size field
///  0      8   magic, ASCII "YAPPYMSG"
///  8      1   version, 1
///  9      4   PBKDF2-SHA256 iterations, uint32 (the tool writes 2,000,000)
/// 13     16   salt, random per file
/// 29     12   AES-GCM nonce, random per file
/// 41     16   AES-GCM tag (128-bit)
/// 57      n   ciphertext, n = UTF-8 byte length of the message
/// </code>
/// Key = PBKDF2-SHA256(UTF-8 code, salt, iterations, 32 bytes); AES-256-GCM with bytes 0–40 as associated data.
/// Nothing here logs, prints or throws with the code or the message in the text.
/// </summary>
public static class SecretMessageFile
{
    public const int MagicOffset = 0;
    public const int VersionOffset = 8;
    public const int IterationsOffset = 9;
    public const int SaltOffset = 13;
    public const int NonceOffset = 29;
    public const int TagOffset = 41;
    public const int CiphertextOffset = 57;

    public const int HeaderLength = 57;
    public const int AadLength = 41;

    public const byte Version = 1;
    public const int SaltLength = 16;
    public const int NonceLength = 12;
    public const int TagLength = 16;
    public const int KeyLength = 32;

    public const int DefaultIterations = 2000000;
    public const int MinIterations = 100000;
    public const int MaxIterations = 10000000;

    private static ReadOnlySpan<byte> Magic => "YAPPYMSG"u8;

    /// <summary>Writes a new file: random salt and nonce.</summary>
    public static byte[] Encrypt(string message, string code, int iterations = DefaultIterations) =>
        Encrypt(message, code, iterations, RandomNumberGenerator.GetBytes(SaltLength),
            RandomNumberGenerator.GetBytes(NonceLength));

    /// <summary>Writes a new file with the given salt and nonce (tests).</summary>
    internal static byte[] Encrypt(
        string message, string code, int iterations, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> nonce)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(code);
        if (iterations < MinIterations || iterations > MaxIterations)
        {
            throw new ArgumentOutOfRangeException(nameof(iterations));
        }

        if (salt.Length != SaltLength)
        {
            throw new ArgumentException("wrong length", nameof(salt));
        }

        if (nonce.Length != NonceLength)
        {
            throw new ArgumentException("wrong length", nameof(nonce));
        }

        var plaintext = new UTF8Encoding(false).GetBytes(message);
        var file = new byte[HeaderLength + plaintext.Length];
        Magic.CopyTo(file.AsSpan(MagicOffset, 8));
        file[VersionOffset] = Version;
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(IterationsOffset, 4), (uint)iterations);
        salt.CopyTo(file.AsSpan(SaltOffset, SaltLength));
        nonce.CopyTo(file.AsSpan(NonceOffset, NonceLength));

        var key = DeriveKey(code, salt.ToArray(), iterations);
        try
        {
            using var aes = new AesGcm(key, TagLength);
            aes.Encrypt(
                file.AsSpan(NonceOffset, NonceLength),
                plaintext,
                file.AsSpan(CiphertextOffset, plaintext.Length),
                file.AsSpan(TagOffset, TagLength),
                file.AsSpan(0, AadLength));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintext);
        }

        return file;
    }

    /// <summary>
    /// True when the header can be opened: at least 57 bytes, magic "YAPPYMSG", version 1 and iterations within
    /// 100,000..10,000,000. Derives no key.
    /// </summary>
    public static bool HasValidHeader(ReadOnlySpan<byte> file)
    {
        if (file.Length < HeaderLength)
        {
            return false;
        }

        if (!file.Slice(MagicOffset, 8).SequenceEqual(Magic))
        {
            return false;
        }

        if (file[VersionOffset] != Version)
        {
            return false;
        }

        var iterations = BinaryPrimitives.ReadUInt32LittleEndian(file.Slice(IterationsOffset, 4));
        return iterations >= MinIterations && iterations <= MaxIterations;
    }

    /// <summary>Opens <paramref name="file"/> with <paramref name="code"/>, exactly as typed.</summary>
    public static OpenResult Open(ReadOnlySpan<byte> file, string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        if (!HasValidHeader(file))
        {
            return new Damaged();
        }

        var iterations = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.Slice(IterationsOffset, 4));
        var ciphertext = file[CiphertextOffset..];
        var plaintext = new byte[ciphertext.Length];
        var key = DeriveKey(code, file.Slice(SaltOffset, SaltLength).ToArray(), iterations);
        try
        {
            using var aes = new AesGcm(key, TagLength);
            try
            {
                aes.Decrypt(
                    file.Slice(NonceOffset, NonceLength),
                    ciphertext,
                    file.Slice(TagOffset, TagLength),
                    plaintext,
                    file[..AadLength]);
            }
            catch (AuthenticationTagMismatchException)
            {
                return new WrongCode();
            }

            try
            {
                return new Opened(new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(plaintext));
            }
            catch (DecoderFallbackException)
            {
                return new Damaged();
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private static byte[] DeriveKey(string code, byte[] salt, int iterations)
    {
        var password = Encoding.UTF8.GetBytes(code);
        try
        {
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeyLength);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(password);
        }
    }

    /// <summary>The outcome of <see cref="Open"/>.</summary>
    public abstract record OpenResult;

    /// <summary>The tag checked and the plaintext is valid UTF-8.</summary>
    public sealed record Opened(string Message) : OpenResult
    {
        // Keep the message out of record ToString output.
        public override string ToString() => nameof(Opened);
    }

    /// <summary>The tag did not check: a wrong code, or a changed body (GCM can't tell them apart).</summary>
    public sealed record WrongCode : OpenResult;

    /// <summary>A bad header, or a good tag over plaintext that isn't UTF-8.</summary>
    public sealed record Damaged : OpenResult;
}
