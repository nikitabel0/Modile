using System.Collections.Generic;
using System.Threading.Tasks;
using PasswordVault.Core.Models;

namespace PasswordVault.Core.Interfaces
{
    public interface IVaultRepository
    {
        Task SaveAsync(IEnumerable<VaultEntry> entries, string masterPassword);
        Task<IEnumerable<VaultEntry>> LoadAsync(string masterPassword);
        bool Exists();
    }
}
