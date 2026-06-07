using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using PasswordVault.Core.Interfaces;

namespace PasswordVault.Core.Services
{
    public class CryptographyService : ICryptographyService
    {
        private const int Iterations = 10000;
        private const int KeySize = 256;
        private const int SaltSize = 16;

        public string Encrypt(string plainText, string masterPassword)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(
                masterPassword, salt, Iterations, HashAlgorithmName.SHA256, KeySize / 8);
            byte[] iv = RandomNumberGenerator.GetBytes(16);

            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            using var ms = new MemoryStream();
            ms.Write(salt, 0, salt.Length);
            ms.Write(iv, 0, iv.Length);

            using var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write);
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            cs.Write(plainBytes, 0, plainBytes.Length);
            cs.FlushFinalBlock();

            return Convert.ToBase64String(ms.ToArray());
        }

        public string Decrypt(string cipherText, string masterPassword)
        {
            byte[] fullCipher = Convert.FromBase64String(cipherText);
            byte[] salt = new byte[SaltSize];
            byte[] iv = new byte[16];
            byte[] cipher = new byte[fullCipher.Length - SaltSize - 16];

            Buffer.BlockCopy(fullCipher, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(fullCipher, SaltSize, iv, 0, 16);
            Buffer.BlockCopy(fullCipher, SaltSize + 16, cipher, 0, cipher.Length);

            byte[] key = Rfc2898DeriveBytes.Pbkdf2(
                masterPassword, salt, Iterations, HashAlgorithmName.SHA256, KeySize / 8);

            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            using var ms = new MemoryStream(cipher);
            using var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
            using var sr = new StreamReader(cs, Encoding.UTF8);
            return sr.ReadToEnd();
        }

        public string HashMasterPassword(string masterPassword)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                masterPassword, salt, Iterations, HashAlgorithmName.SHA256, 32);
            byte[] hashWithSalt = new byte[SaltSize + 32];
            Buffer.BlockCopy(salt, 0, hashWithSalt, 0, SaltSize);
            Buffer.BlockCopy(hash, 0, hashWithSalt, SaltSize, 32);
            return Convert.ToBase64String(hashWithSalt);
        }

        public bool VerifyMasterPassword(string masterPassword, string storedHash)
        {
            byte[] hashWithSalt = Convert.FromBase64String(storedHash);
            byte[] salt = new byte[SaltSize];
            Buffer.BlockCopy(hashWithSalt, 0, salt, 0, SaltSize);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                masterPassword, salt, Iterations, HashAlgorithmName.SHA256, 32);

            for (int i = 0; i < 32; i++)
            {
                if (hashWithSalt[SaltSize + i] != hash[i])
                    return false;
            }
            return true;
        }
    }
}
