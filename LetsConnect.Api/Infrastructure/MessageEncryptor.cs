using System.Security.Cryptography;
using System.Text;

namespace LetsConnect.Api.Infrastructure;

public sealed record EncryptedPayload(byte[] CipherText, byte[] Nonce, byte[] Tag);

public interface IMessageEncryptor
{
    EncryptedPayload Encrypt(string plainText);
    string Decrypt(EncryptedPayload payload);
}

public sealed class MessageEncryptor(IConfiguration configuration) : IMessageEncryptor
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly byte[] _key = Convert.FromBase64String(configuration["Encryption:MessageKey"]!);

    public EncryptedPayload Encrypt(string plainText)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var tag = new byte[TagSize];
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherText = new byte[plainBytes.Length];

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipherText, tag);

        return new EncryptedPayload(cipherText, nonce, tag);
    }

    public string Decrypt(EncryptedPayload payload)
    {
        var plainBytes = new byte[payload.CipherText.Length];

        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(payload.Nonce, payload.CipherText, payload.Tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }
}
