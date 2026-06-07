namespace PasswordVault.Core.Interfaces
{
    public interface IPasswordGenerator
    {
        string Generate(int length, bool useLowercase, bool useUppercase, bool useDigits, bool useSpecial);
    }
}
