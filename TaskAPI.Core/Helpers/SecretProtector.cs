using System.Security.Cryptography;
using System.Text;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Core.Helpers
{
    // GitHub erişim anahtarı gibi sırlar AES-GCM ile şifrelenir. Anahtar, şifre "pepper"ından türetilir;
    // pepper zaten hiç değişmemesi gereken bir ayar olduğu için ek bir sır tanımlamak gerekmez.
    public class SecretProtector(IPepperKeyProvider keyProvider) : ISecretProtector
    {
        private const string Version = "v1:";
        private static readonly byte[] Purpose = Encoding.UTF8.GetBytes("TaskAPI.SourceSecrets");

        public string Protect(string value)
        {
            var plain = Encoding.UTF8.GetBytes(value);
            var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
            var cipher = new byte[plain.Length];
            var tag = new byte[AesGcm.TagByteSizes.MaxSize];

            using (var aes = new AesGcm(Key(), tag.Length))
                aes.Encrypt(nonce, plain, cipher, tag);

            return Version + Convert.ToBase64String([.. nonce, .. cipher, .. tag]);
        }

        public string Unprotect(string value)
        {
            if (!value.StartsWith(Version, StringComparison.Ordinal))
                throw new CryptographicException("Unknown secret format.");

            var data = Convert.FromBase64String(value[Version.Length..]);
            var nonceSize = AesGcm.NonceByteSizes.MaxSize;
            var tagSize = AesGcm.TagByteSizes.MaxSize;
            var nonce = data.AsSpan(0, nonceSize);
            var tag = data.AsSpan(data.Length - tagSize);
            var cipher = data.AsSpan(nonceSize, data.Length - nonceSize - tagSize);
            var plain = new byte[cipher.Length];

            using (var aes = new AesGcm(Key(), tagSize))
                aes.Decrypt(nonce, cipher, tag, plain);

            return Encoding.UTF8.GetString(plain);
        }

        private byte[] Key() => HKDF.DeriveKey(HashAlgorithmName.SHA256, keyProvider.GetKey("key"), 32, info: Purpose);
    }
}
