using System;

namespace PasswordVault.Core.Interfaces
{
    public interface ICryptographyService
    {
        string Encrypt(string plainText, string masterPassword);
        string Decrypt(string cipherText, string masterPassword);
        bool VerifyMasterPassword(string masterPassword, string hash);
        string HashMasterPassword(string masterPassword);
    }
}
