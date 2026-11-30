using System.Security.Cryptography;
using System.Text;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Core.Helpers
{
    public class PasswordHasher(IPepperKeyProvider pepperKeyProvider) : IPasswordHasher
    {
        public const string Version = "v1";
        public const int Iterations = 600_000;
        public const int SaltSize = 16;
        public const int HashSize = 32;

        public string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

            byte[] pepperedPassword = PepperPassword(password);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                pepperedPassword,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return $"{Version}.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        public bool Verify(string password, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(storedHash))
                throw new FormatException("Stored password hash is empty.");

            var parts = storedHash.Split('.');

            if (parts.Length != 4)
                throw new FormatException("Stored password hash format is invalid.");

            if (parts[0] != Version)
                throw new FormatException("Stored password hash version is unsupported.");

            if (!int.TryParse(parts[1], out var iterations) || iterations <= 0)
                throw new FormatException("Stored password hash iteration count is invalid.");

            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expectedHash = Convert.FromBase64String(parts[3]);

            if (salt.Length != SaltSize)
                throw new FormatException("Stored password hash salt length is invalid.");

            if (expectedHash.Length != HashSize)
                throw new FormatException("Stored password hash length is invalid.");

            byte[] pepperedPassword = PepperPassword(password);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                pepperedPassword,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        private byte[] PepperPassword(string password)
        {
            return HMACSHA256.HashData(
                pepperKeyProvider.GetKey("key"),
                Encoding.UTF8.GetBytes(password));
        }
    }
}