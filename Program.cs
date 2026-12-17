using System;
using System.Security;

namespace WebPublisher;

public class Program
{
    private const string DEFAULT_CONFIGURATION = "DEV";
    private const string DEFAULT_USER = "DLeinweber";
    private const string DEFAULT_PROJECT_PATH = @"C:\DEV\Web\Web.csproj";

    private static int Main(string[] args)
    {
        try
        {
            string? suffix = null;
            var dryRun = false;
            var configuration = DEFAULT_CONFIGURATION;
            var user = DEFAULT_USER;
            var projectPath = DEFAULT_PROJECT_PATH;

            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (
                    arg.Equals("--Configuration", StringComparison.OrdinalIgnoreCase)
                    || arg.Equals("-c", StringComparison.OrdinalIgnoreCase)
                )
                {
                    if (i + 1 >= args.Length || args[i + 1].StartsWith('-'))
                    {
                        Console.Error.WriteLine("ERROR: Missing value for -Configuration.");
                        return 1;
                    }

                    configuration = args[++i];
                    continue;
                }

                if (
                    arg.Equals("--User", StringComparison.OrdinalIgnoreCase)
                    || arg.Equals("-u", StringComparison.OrdinalIgnoreCase)
                )
                {
                    if (i + 1 >= args.Length || args[i + 1].StartsWith('-'))
                    {
                        Console.Error.WriteLine("ERROR: Missing value for -User.");
                        return 1;
                    }

                    user = args[++i];
                    continue;
                }

                if (
                    arg.Equals("--ProjectDir", StringComparison.OrdinalIgnoreCase)
                    || arg.Equals("-p", StringComparison.OrdinalIgnoreCase)
                )
                {
                    if (i + 1 >= args.Length || args[i + 1].StartsWith('-'))
                    {
                        Console.Error.WriteLine("ERROR: Missing value for -ProjectDir.");
                        return 1;
                    }

                    projectPath = args[++i];
                    continue;
                }

                if (arg.Equals("--db-suffix", StringComparison.OrdinalIgnoreCase))
                {
                    if (suffix != null || i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Supply --db-suffix exactly once with its value.");
                    }

                    suffix = args[++i];
                    continue;
                }

                if (arg.Equals("--dry-run", StringComparison.OrdinalIgnoreCase))
                {
                    dryRun = true;
                    continue;
                }

                ShowUsageAndExit();
            }

            var command = Publisher.CreateCommand(configuration, suffix, user, projectPath);
            if (dryRun)
            {
                Console.WriteLine("dotnet " + string.Join(" ", command.ArgumentList));
                return 0;
            }

            using var password = ReadPassword($"Enter password for user '{user}': ");
            if (password.Length == 0)
            {
                Console.Error.WriteLine("ERROR: Password cannot be empty.");
                return 1;
            }

            Publisher.Publish(command, password);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            return 1;
        }
    }

    private static SecureString ReadPassword(string prompt)
    {
        Console.Write(prompt);
        var securePassword = new SecureString();
        while (true)
        {
            var keyInfo = Console.ReadKey(intercept: true);
            if (keyInfo.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                break;
            }

            if (keyInfo.Key == ConsoleKey.Backspace)
            {
                if (securePassword.Length > 0)
                {
                    securePassword.RemoveAt(securePassword.Length - 1);
                    Console.Write("\b \b");
                }

                continue;
            }

            securePassword.AppendChar(keyInfo.KeyChar);
            Console.Write('*');
        }

        securePassword.MakeReadOnly();
        return securePassword;
    }

    private static void ShowUsageAndExit()
    {
        var usage = $"""
            Usage:
                Publish-Web.exe [--Configuration | -c <DEV|PROD|Test1..Test5>] [--db-suffix <digits>] [--dry-run] [--User | -u <username>] [--ProjectDir | -p <path>]

                --Configuration | -c  : Optional; default is "DEV". Valid values: DEV, PROD or Test1 through Test5 (case-insensitive).
                --db-suffix          : Required for tests only (1-80 ASCII digits).
                --dry-run            : Preview without prompting or publishing.
                --User          | -u  : Optional; default is "DLeinweber".
                --ProjectDir    | -p  : Optional; default is "{DEFAULT_PROJECT_PATH}".

                At runtime, you will be prompted to enter the password securely.
            """;

        Console.WriteLine(usage);
        Environment.Exit(1);
    }
}
