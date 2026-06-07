using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using PasswordVault.Core.Interfaces;
using PasswordVault.Core.Models;

namespace PasswordVault.Core.Services
{
    public class FileVaultRepository : IVaultRepository
    {
        private readonly string _filePath;
        private readonly ICryptographyService _crypto;

        public FileVaultRepository(string filePath, ICryptographyService crypto)
        {
            _filePath = filePath;
            _crypto = crypto;
        }

        public bool Exists() => File.Exists(_filePath);

        public async Task SaveAsync(IEnumerable<VaultEntry> entries, string masterPassword)
        {
            var json = JsonSerializer.Serialize(entries);
            var encrypted = _crypto.Encrypt(json, masterPassword);
            await File.WriteAllTextAsync(_filePath, encrypted);
        }

        public async Task<IEnumerable<VaultEntry>> LoadAsync(string masterPassword)
        {
            if (!Exists())
                return new List<VaultEntry>();
            var encrypted = await File.ReadAllTextAsync(_filePath);
            var json = _crypto.Decrypt(encrypted, masterPassword);
            return JsonSerializer.Deserialize<List<VaultEntry>>(json) ?? new List<VaultEntry>();
        }
    }
}
