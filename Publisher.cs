using System.Diagnostics;
using System.Net;
using System.Security;

namespace WebPublisher;

internal static class Publisher
{
    internal static ProcessStartInfo CreateCommand(
        string configuration,
        string? suffix,
        string userName,
        string projectPath
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);

        var profile = configuration.Trim().ToUpperInvariant() switch
        {
            "DEV" => "Dev",
            "PROD" => "Prod",
            "TEST1" or "TEST2" or "TEST3" or "TEST4" or "TEST5" => "Test" + configuration.Trim()[^1],
            _ => throw new ArgumentException("Choose DEV, PROD or Test1 through Test5."),
        };

        var isTest = profile.StartsWith("Test", StringComparison.Ordinal);
        if (isTest)
        {
            if (suffix is not { Length: >= 1 and <= 80 } || suffix.All(char.IsAsciiDigit) == false)
            {
                throw new ArgumentException("Test profiles require --db-suffix with 1 to 80 ASCII digits.");
            }
        }
        else if (suffix != null)
        {
            throw new ArgumentException("--db-suffix is only valid for Test1 through Test5.");
        }

        var command = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        command.ArgumentList.Add("publish");
        command.ArgumentList.Add(projectPath);
        command.ArgumentList.Add("-c");
        command.ArgumentList.Add(profile == "Prod" ? "Release" : "Debug");
        command.ArgumentList.Add($"/p:PublishProfile={profile}");
        command.ArgumentList.Add($"/p:UserName={userName}");
        command.ArgumentList.Add("/p:AllowUntrustedCertificate=true");
        command.Environment.Remove("FruVaDatabaseEnvironment");
        if (isTest)
        {
            command.ArgumentList.Add("--disable-build-servers");
            command.ArgumentList.Add("-m:1");
            command.ArgumentList.Add($"/p:FruVaDatabaseEnvironment=Test_{suffix}");
        }

        return command;
    }

    internal static void Publish(ProcessStartInfo startInfo, SecureString password)
    {
        startInfo.Environment["Password"] = new NetworkCredential("", password).Password;
        using (var process = new Process { StartInfo = startInfo })
        {
            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                {
                    Console.WriteLine(e.Data);
                }
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                {
                    Console.Error.WriteLine(e.Data);
                }
            };

            var started = process.Start();
            if (started == false)
            {
                throw new InvalidOperationException("Failed to start 'dotnet publish' process.");
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"'dotnet publish' exited with code {process.ExitCode}."
                );
            }
        }
    }
}
