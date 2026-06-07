using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using PasswordVault.Core.Services;
using PasswordVault.Core.Models;

namespace PasswordVault.App
{
    class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length > 0)
                return RunCli(args).GetAwaiter().GetResult();
            else
                return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();

        private static async Task<int> RunCli(string[] args)
        {
            var root = new RootCommand("Password Keeper CLI");
            
            var addCmd = new Command("add", "Add entry");
            addCmd.AddOption(new Option<string>("--title") { IsRequired = true });
            addCmd.AddOption(new Option<string>("--login"));
            addCmd.AddOption(new Option<string>("--password"));
            addCmd.AddOption(new Option<string>("--url"));
            addCmd.SetHandler(async (string title, string login, string password, string url) =>
            {
                Console.Write("Master password: ");
                var mp = ReadPassword();
                var crypto = new CryptographyService();
                var repo = new FileVaultRepository(GetVaultPath(), crypto);
                var vm = new VaultManager(repo, crypto);
                if (await vm.Unlock(mp))
                {
                    var entry = new VaultEntry { Title = title, Username = login, EncryptedPassword = password, Url = url };
                    await vm.AddEntry(entry);
                    Console.WriteLine($"Entry '{title}' added.");
                }
                else Console.WriteLine("Unlock failed.");
            }, 
            (Option<string>)addCmd.Options.First(o => o.Name == "title"),
            (Option<string>)addCmd.Options.First(o => o.Name == "login"),
            (Option<string>)addCmd.Options.First(o => o.Name == "password"),
            (Option<string>)addCmd.Options.First(o => o.Name == "url"));
            root.AddCommand(addCmd);

            var listCmd = new Command("list", "List entries");
            listCmd.SetHandler(async () =>
            {
                Console.Write("Master password: ");
                var mp = ReadPassword();
                var crypto = new CryptographyService();
                var repo = new FileVaultRepository(GetVaultPath(), crypto);
                var vm = new VaultManager(repo, crypto);
                if (await vm.Unlock(mp))
                {
                    foreach (var e in vm.GetAllEntries())
                        Console.WriteLine($"{e.Title} | {e.Username} | {e.Url}");
                }
                else Console.WriteLine("Unlock failed.");
            });
            root.AddCommand(listCmd);

            var genCmd = new Command("generate", "Generate password");
            var lenOpt = new Option<int>("--length", () => 12);
            genCmd.AddOption(lenOpt);
            genCmd.SetHandler((int len) =>
            {
                var gen = new PasswordGenerator();
                Console.WriteLine(gen.Generate(len, true, true, true, true));
            }, lenOpt);
            root.AddCommand(genCmd);

            return await root.InvokeAsync(args);
        }

        private static string ReadPassword()
        {
            string pwd = "";
            ConsoleKeyInfo key;
            do
            {
                key = Console.ReadKey(true);
                if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
                {
                    pwd += key.KeyChar;
                    Console.Write("*");
                }
                else if (key.Key == ConsoleKey.Backspace && pwd.Length > 0)
                {
                    pwd = pwd[0..^1];
                    Console.Write("\b \b");
                }
            } while (key.Key != ConsoleKey.Enter);
            Console.WriteLine();
            return pwd;
        }

        private static string GetVaultPath()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PasswordKeeper");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "vault.dat");
        }
    }
}
