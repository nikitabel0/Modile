using System;
using System.Text;
using PasswordVault.Core.Interfaces;

namespace PasswordVault.Core.Services
{
    public class PasswordGenerator : IPasswordGenerator
    {
        private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
        private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string Digits = "0123456789";
        private const string Special = "!@#$%^&*()_+-=[]{};:<>?,./";

        public string Generate(int length, bool useLowercase, bool useUppercase, bool useDigits, bool useSpecial)
        {
            if (length <= 0) throw new ArgumentException("Length must be positive");
            var charPool = new StringBuilder();
            if (useLowercase) charPool.Append(Lowercase);
            if (useUppercase) charPool.Append(Uppercase);
            if (useDigits) charPool.Append(Digits);
            if (useSpecial) charPool.Append(Special);

            if (charPool.Length == 0) throw new InvalidOperationException("At least one character set must be selected");

            var random = new Random();
            var result = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                result.Append(charPool[random.Next(charPool.Length)]);
            }
            return result.ToString();
        }
    }
}
