using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace PR_3_6_7_8.Services
{
    public static class HashPasswords
    {
        /// <summary>
        /// Возвращает SHA-256 хеш строки в виде HEX (UPPERCASE).
        /// Пример: Hash.GetHash("Passw0rd") → "A1B2C3..." (64 символа).
        /// </summary>
        public static string GetHash(string password)
        {
            if (password == null)
                throw new ArgumentNullException(nameof(password));

            using (var sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] hash = sha.ComputeHash(bytes);
                return ToHexUpper(hash);
            }
        }

        /// <summary>
        /// Проверяет, соответствует ли пароль сохранённому хешу.
        /// Сравнение регистронезависимое (на случай, если хеш в БД в нижнем регистре).
        /// </summary>
        public static bool Verify(string password, string storedHash)
        {
            if (password == null || storedHash == null) return false;
            string computed = GetHash(password);
            return string.Equals(computed, storedHash.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static string ToHexUpper(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
                sb.Append(b.ToString("X2")); // X2 = 2 hex-символа, верхний регистр
            return sb.ToString();
        }
    }
}
