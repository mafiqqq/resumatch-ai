using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ResuMatch.Infrastructure
{
    public static class AesEncryptionHelper
    {
        // Minimum byte length of a new-format blob: 16-byte IV + at least 1 AES block (16 bytes).
        private const int IvLength = 16;

        /// <summary>
        /// Encrypts <paramref name="plainText"/> with AES-CBC using a freshly generated
        /// random IV on every call.  The stored format is:
        ///   Base64( [16-byte IV] [ciphertext] )
        /// </summary>
        public static string Encrypt(string plainText, string base64Key)
        {
            if (string.IsNullOrEmpty(plainText))
                return plainText;

            byte[] key = Convert.FromBase64String(base64Key);

            // Generate a cryptographically-random IV for this call.
            byte[] iv = RandomNumberGenerator.GetBytes(IvLength);

            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            using var memoryStream = new MemoryStream();

            // Prepend the IV so the decoder can reconstruct it.
            memoryStream.Write(iv, 0, IvLength);

            using (var cryptoStream = new CryptoStream(memoryStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
            using (var streamWriter = new StreamWriter(cryptoStream, Encoding.UTF8))
            {
                streamWriter.Write(plainText);
            }

            return Convert.ToBase64String(memoryStream.ToArray());
        }

        /// <summary>
        /// Decrypts a blob produced by <see cref="Encrypt"/>.
        /// Expected format: Base64( [16-byte IV] [ciphertext] )
        /// </summary>
        public static string Decrypt(string cipherText, string base64Key)
        {
            if (string.IsNullOrEmpty(cipherText))
                return cipherText;

            try
            {
                byte[] key = Convert.FromBase64String(base64Key);
                byte[] buffer = Convert.FromBase64String(cipherText);

                // Extract the IV from the first 16 bytes.
                byte[] iv = new byte[IvLength];
                Buffer.BlockCopy(buffer, 0, iv, 0, IvLength);

                using var aes = Aes.Create();
                aes.Key = key;
                aes.IV = iv;

                // Decrypt only the bytes that follow the IV.
                using var memoryStream = new MemoryStream(buffer, IvLength, buffer.Length - IvLength);
                using var cryptoStream = new CryptoStream(memoryStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
                using var streamReader = new StreamReader(cryptoStream, Encoding.UTF8);

                return streamReader.ReadToEnd();
            }
            catch
            {
                // If decryption fails (e.g. malformed data or already plaintext), 
                // return the input as-is to prevent the application from crashing.
                return cipherText;
            }
        }

    }
}
