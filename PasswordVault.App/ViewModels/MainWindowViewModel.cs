using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Threading;
using PasswordVault.Core.Models;
using PasswordVault.Core.Services;

namespace PasswordVault.App.ViewModels
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private VaultManager? _vaultManager;
        private string _searchText = "";
        private ObservableCollection<VaultEntry> _entries = new();
        private ObservableCollection<VaultEntry> _filteredEntries = new();
        private VaultEntry? _selectedEntry;
        
        private string _editTitle = "";
        private string _editUsername = "";
        private string _editPassword = "";
        private string _editUrl = "";
        
        public ICommand LockCommand { get; }
        public ICommand ExitCommand { get; }
        public ICommand AboutCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand AddEntryCommand { get; }
        public ICommand UpdateEntryCommand { get; }
        public ICommand DeleteEntryCommand { get; }
        public ICommand ClearFormCommand { get; }
        public ICommand GeneratePasswordCommand { get; }
        public ICommand CopyPasswordCommand { get; }
        public ICommand ShowPasswordCommand { get; }
        
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); Search(); }
        }
        
        public ObservableCollection<VaultEntry> FilteredEntries
        {
            get => _filteredEntries;
            set { _filteredEntries = value; OnPropertyChanged(); }
        }
        
        public VaultEntry? SelectedEntry
        {
            get => _selectedEntry;
            set 
            { 
                _selectedEntry = value; 
                OnPropertyChanged();
                if (value != null)
                {
                    EditTitle = value.Title;
                    EditUsername = value.Username;
                    EditPassword = "";
                    EditUrl = value.Url;
                }
            }
        }
        
        public string EditTitle { get => _editTitle; set { _editTitle = value; OnPropertyChanged(); } }
        public string EditUsername { get => _editUsername; set { _editUsername = value; OnPropertyChanged(); } }
        public string EditPassword { get => _editPassword; set { _editPassword = value; OnPropertyChanged(); } }
        public string EditUrl { get => _editUrl; set { _editUrl = value; OnPropertyChanged(); } }
        
        private Window _owner;
        
        public MainWindowViewModel(Window owner)
        {
            _owner = owner;
            LockCommand = new RelayCommand(async _ => await LockAsync());
            ExitCommand = new RelayCommand(_ => Exit());
            AboutCommand = new RelayCommand(_ => ShowAbout());
            SearchCommand = new RelayCommand(_ => Search());
            AddEntryCommand = new RelayCommand(async _ => await AddEntryAsync());
            UpdateEntryCommand = new RelayCommand(async _ => await UpdateEntryAsync());
            DeleteEntryCommand = new RelayCommand(async _ => await DeleteEntryAsync());
            ClearFormCommand = new RelayCommand(_ => ClearForm());
            GeneratePasswordCommand = new RelayCommand(_ => GeneratePassword());
            CopyPasswordCommand = new RelayCommand(async param => await CopyPasswordAsync(param as VaultEntry));
            ShowPasswordCommand = new RelayCommand(async param => await ShowPasswordAsync(param as VaultEntry));
            
            _owner.Opened += async (s, e) => await InitializeAsync();
        }
        
        private async Task InitializeAsync()
        {
            var crypto = new CryptographyService();
            var vaultPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PasswordKeeper",
                "vault.dat");
            var repo = new FileVaultRepository(vaultPath, crypto);
            _vaultManager = new VaultManager(repo, crypto);
            
            var masterPassword = await ShowInputDialog("Master Password", "Enter master password:");
            if (string.IsNullOrEmpty(masterPassword))
            {
                Exit();
                return;
            }
            var success = await _vaultManager.Unlock(masterPassword);
            if (!success)
            {
                await ShowMessage("Invalid master password.");
                Exit();
                return;
            }
            RefreshEntries();
        }
        
        private async Task<string?> ShowInputDialog(string title, string prompt)
        {
            var tcs = new TaskCompletionSource<string?>();
            var dialog = new Window
            {
                Title = title,
                Width = 400,
                Height = 160,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var stack = new StackPanel { Margin = new Avalonia.Thickness(20) };
            var textBlock = new TextBlock { Text = prompt, Margin = new Avalonia.Thickness(0,0,0,10) };
            var inputBox = new TextBox { PasswordChar = '*' };
            var button = new Button { Content = "OK", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Width = 80, Margin = new Avalonia.Thickness(0,10,0,0) };
            button.Click += (s, e) => { tcs.SetResult(inputBox.Text); dialog.Close(); };
            stack.Children.Add(textBlock);
            stack.Children.Add(inputBox);
            stack.Children.Add(button);
            dialog.Content = stack;
            await dialog.ShowDialog(_owner);
            return await tcs.Task;
        }
        
        private async Task ShowMessage(string message)
        {
            var tcs = new TaskCompletionSource<bool>();
            var dialog = new Window
            {
                Title = "Information",
                Width = 300,
                Height = 150,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var stack = new StackPanel { Margin = new Avalonia.Thickness(20) };
            var textBlock = new TextBlock { Text = message, Margin = new Avalonia.Thickness(0,0,0,10) };
            var button = new Button { Content = "OK", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Width = 80 };
            button.Click += (s, e) => { tcs.SetResult(true); dialog.Close(); };
            stack.Children.Add(textBlock);
            stack.Children.Add(button);
            dialog.Content = stack;
            await dialog.ShowDialog(_owner);
            await tcs.Task;
        }
        
        private void RefreshEntries()
        {
            if (_vaultManager == null) return;
            _entries.Clear();
            foreach (var e in _vaultManager.GetAllEntries())
                _entries.Add(e);
            Search();
        }
        
        private void Search()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                FilteredEntries = new ObservableCollection<VaultEntry>(_entries);
            }
            else
            {
                var filtered = _entries.Where(e => e.Title.Contains(SearchText, StringComparison.InvariantCultureIgnoreCase) ||
                                                   e.Username.Contains(SearchText, StringComparison.InvariantCultureIgnoreCase) ||
                                                   e.Url.Contains(SearchText, StringComparison.InvariantCultureIgnoreCase));
                FilteredEntries = new ObservableCollection<VaultEntry>(filtered);
            }
        }
        
        private async Task LockAsync()
        {
            if (_vaultManager == null) return;
            _vaultManager.Lock();
            await ShowMessage("Vault locked.");
            await InitializeAsync();
        }
        
        private void Exit() => Environment.Exit(0);
        
        private async void ShowAbout() => await ShowMessage("Password Keeper v2 - No modal dialogs");
        
        private async Task AddEntryAsync()
        {
            if (_vaultManager == null) return;
            if (string.IsNullOrWhiteSpace(EditTitle) || string.IsNullOrWhiteSpace(EditPassword))
            {
                await ShowMessage("Title and Password required.");
                return;
            }
            var entry = new VaultEntry
            {
                Title = EditTitle,
                Username = EditUsername,
                EncryptedPassword = EditPassword,
                Url = EditUrl
            };
            await _vaultManager.AddEntry(entry);
            RefreshEntries();
            ClearForm();
        }
        
        private async Task UpdateEntryAsync()
        {
            if (_vaultManager == null || SelectedEntry == null)
            {
                await ShowMessage("Select entry to update.");
                return;
            }
            SelectedEntry.Title = EditTitle;
            SelectedEntry.Username = EditUsername;
            if (!string.IsNullOrWhiteSpace(EditPassword))
                SelectedEntry.EncryptedPassword = EditPassword;
            SelectedEntry.Url = EditUrl;
            await _vaultManager.UpdateEntry(SelectedEntry);
            RefreshEntries();
            ClearForm();
        }
        
        private async Task DeleteEntryAsync()
        {
            if (_vaultManager == null || SelectedEntry == null)
            {
                await ShowMessage("Select entry to delete.");
                return;
            }
            await _vaultManager.DeleteEntry(SelectedEntry.Id);
            RefreshEntries();
            ClearForm();
        }
        
        private void ClearForm()
        {
            EditTitle = "";
            EditUsername = "";
            EditPassword = "";
            EditUrl = "";
            SelectedEntry = null;
        }
        
        private async void GeneratePassword()
        {
            var gen = new PasswordGenerator();
            var password = gen.Generate(12, true, true, true, true);
            EditPassword = password;
            await ShowMessage("Password generated and inserted.");
        }
        
        private async Task CopyPasswordAsync(VaultEntry? entry)
        {
            if (entry == null || _vaultManager == null) return;
            var password = _vaultManager.DecryptPassword(entry);
            if (_owner.Clipboard != null)
                await _owner.Clipboard.SetTextAsync(password);
            await ShowMessage("Password copied.");
        }
        
        private async Task ShowPasswordAsync(VaultEntry? entry)
        {
            if (entry == null || _vaultManager == null) return;
            var password = _vaultManager.DecryptPassword(entry);
            await ShowMessage($"Password: {password}");
        }
        
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
    
    public class RelayCommand : ICommand
    {
        private readonly Func<object?, Task>? _asyncExecute;
        private readonly Action<object?>? _syncExecute;
        private readonly Func<object?, bool>? _canExecute;
        
        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _syncExecute = execute;
            _canExecute = canExecute;
        }
        
        public RelayCommand(Func<object?, Task> asyncExecute, Func<object?, bool>? canExecute = null)
        {
            _asyncExecute = asyncExecute;
            _canExecute = canExecute;
        }
        
        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
        public async void Execute(object? parameter)
        {
            if (_asyncExecute != null)
                await _asyncExecute(parameter);
            else
                _syncExecute?.Invoke(parameter);
        }
        public event EventHandler? CanExecuteChanged;
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
