using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PasswordVault.Core.Interfaces;
using PasswordVault.Core.Models;

namespace PasswordVault.Core.Services
{
    public class VaultManager
    {
        private readonly IVaultRepository _repository;
        private readonly ICryptographyService _crypto;
        private List<VaultEntry> _entries = new();
        private string _currentMasterPassword = null;

        public event EventHandler<VaultEntry> EntryAdded;
        public event EventHandler<VaultEntry> EntryUpdated;
        public event EventHandler<Guid> EntryDeleted;

        public VaultManager(IVaultRepository repository, ICryptographyService crypto)
        {
            _repository = repository;
            _crypto = crypto;
        }

        public bool IsUnlocked => _currentMasterPassword != null;

        public async Task<bool> CreateNewVault(string masterPassword)
        {
            if (string.IsNullOrWhiteSpace(masterPassword))
                return false;
            _currentMasterPassword = masterPassword;
            _entries.Clear();
            await SaveAsync();
            return true;
        }

        public async Task<bool> Unlock(string masterPassword)
        {
            if (!_repository.Exists())
                return await CreateNewVault(masterPassword);

            try
            {
                _entries = (await _repository.LoadAsync(masterPassword)).ToList();
                _currentMasterPassword = masterPassword;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Lock()
        {
            _currentMasterPassword = null;
            _entries.Clear();
        }

        public async Task AddEntry(VaultEntry entry)
        {
            if (!IsUnlocked) throw new InvalidOperationException("Vault is locked");
            entry.EncryptedPassword = _crypto.Encrypt(entry.EncryptedPassword, _currentMasterPassword);
            _entries.Add(entry);
            EntryAdded?.Invoke(this, entry);
            await SaveAsync();
        }

        public async Task UpdateEntry(VaultEntry entry)
        {
            if (!IsUnlocked) throw new InvalidOperationException("Vault is locked");
            var existing = _entries.FirstOrDefault(e => e.Id == entry.Id);
            if (existing != null)
            {
                entry.EncryptedPassword = _crypto.Encrypt(entry.EncryptedPassword, _currentMasterPassword);
                existing.Title = entry.Title;
                existing.Username = entry.Username;
                existing.EncryptedPassword = entry.EncryptedPassword;
                existing.Url = entry.Url;
                existing.Notes = entry.Notes;
                existing.ModifiedAt = DateTime.UtcNow;
                EntryUpdated?.Invoke(this, existing);
                await SaveAsync();
            }
        }

        public async Task DeleteEntry(Guid id)
        {
            if (!IsUnlocked) throw new InvalidOperationException("Vault is locked");
            var entry = _entries.FirstOrDefault(e => e.Id == id);
            if (entry != null)
            {
                _entries.Remove(entry);
                EntryDeleted?.Invoke(this, id);
                await SaveAsync();
            }
        }

        public IEnumerable<VaultEntry> GetAllEntries() => IsUnlocked ? _entries : Enumerable.Empty<VaultEntry>();

        public string DecryptPassword(VaultEntry entry)
        {
            if (!IsUnlocked) throw new InvalidOperationException("Vault is locked");
            return _crypto.Decrypt(entry.EncryptedPassword, _currentMasterPassword);
        }

        private async Task SaveAsync()
        {
            if (IsUnlocked && _repository.Exists() || _entries.Any())
                await _repository.SaveAsync(_entries, _currentMasterPassword);
        }
    }
}
