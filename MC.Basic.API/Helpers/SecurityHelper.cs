using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace MC.Basic.API.Helpers
{
    public static class SecurityHelper
    {
        private const string PasswordKey = "b14ca5898a4e4133bbce2ea2315a1917";

        // Expose key if needed
        public static string GetPasswordKey() => PasswordKey;

        // Generate a random password
        public static string GenerateRandomPassword(int length)
        {
            const string validChars = "ABCDEFGHJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*?";
            char[] chars = validChars.ToCharArray();
            ShuffleArray(chars);

            Random random = new Random();
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        // Helper to shuffle chars
        private static void ShuffleArray(char[] array)
        {
            Random random = new Random();
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                char temp = array[i];
                array[i] = array[j];
                array[j] = temp;
            }
        }

        // Encrypt a string using AES
        public static string EncryptString(string plainText)
        {
            byte[] iv = new byte[16];
            byte[] array;

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(PasswordKey);
                aes.IV = iv;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream memoryStream = new MemoryStream())
                {
                    using (CryptoStream cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
                    using (StreamWriter streamWriter = new StreamWriter(cryptoStream))
                    {
                        streamWriter.Write(plainText);
                    }
                    array = memoryStream.ToArray();
                }
            }

            return Convert.ToBase64String(array);
        }
    }
}
