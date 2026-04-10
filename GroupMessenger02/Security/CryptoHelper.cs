using System.Security.Cryptography;
using System.Text;

namespace GroupMessenger02.Security
{
    /// <summary>
    /// Класс для хеширования паролей и шифрования сообщений
    /// </summary>
    public static class CryptoHelper
    {
        private const int SaltSize = 16; // 128 бит
        private const int KeySize = 32;  // 256 бит
        private const int Iterations = 10000;

        /// <summary>
        /// Хеширование пароля с использованием PBKDF2 и SHA256
        /// </summary>
        /// <param name="password">Пароль пользователя</param>
        /// <returns>Строка формата "iterations:salt:hash"</returns>
        public static string HashPassword(string password)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[SaltSize];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(KeySize);

            return $"{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Проверка пароля против сохранённого хеша
        /// </summary>
        /// <param name="password">Введённый пароль</param>
        /// <param name="storedHash">Сохранённый хеш в формате "iterations:salt:hash"</param>
        /// <returns>true если пароль верный</returns>
        public static bool VerifyPassword(string password, string storedHash)
        {
            var parts = storedHash.Split(':');
            if (parts.Length != 3)
                return false;

            var iterations = int.Parse(parts[0]);
            var salt = Convert.FromBase64String(parts[1]);
            var storedHashValue = Convert.FromBase64String(parts[2]);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(KeySize);

            return CryptographicOperations.FixedTimeEquals(storedHashValue, hash);
        }

        /// <summary>
        /// Генерация уникального идентификатора пользователя (UID)
        /// </summary>
        public static string GenerateUid()
        {
            using var rng = RandomNumberGenerator.Create();
            var bytes = new byte[16];
            rng.GetBytes(bytes);
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        /// <summary>
        /// Шифрование сообщения с использованием AES-256-GCM
        /// </summary>
        /// <param name="plainText">Исходный текст</param>
        /// <param name="key">Ключ шифрования (32 байта)</param>
        /// <returns>Зашифрованные данные в формате "iv:tag:ciphertext" (base64)</returns>
        public static string EncryptMessage(string plainText, byte[] key)
        {
            if (key.Length != KeySize)
                throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));

            using var aes = new AesGcm(key);
            var nonce = new byte[AesGcm.NonceByteSizes.MaxSize];
            var tag = new byte[AesGcm.TagByteSizes.MaxSize];
            
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(nonce);

            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var cipherBytes = new byte[plainBytes.Length];

            aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

            var ivBase64 = Convert.ToBase64String(nonce);
            var tagBase64 = Convert.ToBase64String(tag);
            var cipherBase64 = Convert.ToBase64String(cipherBytes);

            return $"{ivBase64}:{tagBase64}:{cipherBase64}";
        }

        /// <summary>
        /// Расшифровка сообщения с использованием AES-256-GCM
        /// </summary>
        /// <param name="encryptedData">Зашифрованные данные в формате "iv:tag:ciphertext"</param>
        /// <param name="key">Ключ расшифровки (32 байта)</param>
        /// <returns>Расшифрованный текст</returns>
        public static string DecryptMessage(string encryptedData, byte[] key)
        {
            if (key.Length != KeySize)
                throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));

            var parts = encryptedData.Split(':');
            if (parts.Length != 3)
                throw new FormatException("Invalid encrypted data format");

            var nonce = Convert.FromBase64String(parts[0]);
            var tag = Convert.FromBase64String(parts[1]);
            var cipherBytes = Convert.FromBase64String(parts[2]);

            using var aes = new AesGcm(key);
            var plainBytes = new byte[cipherBytes.Length];

            try
            {
                aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
            }
            catch (CryptographicException)
            {
                throw new CryptographicException("Decryption failed. Data may be tampered or key is wrong.");
            }

            return Encoding.UTF8.GetString(plainBytes);
        }

        /// <summary>
        /// Генерация ключа шифрования из мастер-пароля
        /// </summary>
        /// <param name="masterPassword">Мастер-пароль</param>
        /// <param name="salt">Соль (может быть UID пользователя)</param>
        /// <returns>32-байтовый ключ</returns>
        public static byte[] DeriveKeyFromPassword(string masterPassword, string salt)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(
                masterPassword, 
                Encoding.UTF8.GetBytes(salt), 
                Iterations, 
                HashAlgorithmName.SHA256);
            return pbkdf2.GetBytes(KeySize);
        }
    }
}
