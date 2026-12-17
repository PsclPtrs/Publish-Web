# Publish-Web

CLI tool to publish a .NET Web project with a predefined configuration.

<!--toc:start-->
- [Publish-Web](#publish-web)
  - [Usage](#usage)
    - [Build executable](#build-executable)
    - [Publish](#publish)
    - [Run the executable](#run-the-executable)
<!--toc:end-->

## Usage

### Build executable

In the project directory, run:

```bash
dotnet build -c Release
```

### Publish

**Windows:**

```powershell
dotnet publish -r win-x64 -p:PublishSingleFile=true --self-contained true
```

**Linux:**

```bash
dotnet publish -r linux-x64 -p:PublishSingleFile=true --self-contained true
```

### Run the executable

**Windows:**

```powershell
Publish-Web.exe --configuration <DEV | PROD> --user <UserName> --projectDir <PathToTheFruVaWebProject>
```

**Linux:**

```powershell
./Publish-Web --configuration <DEV | PROD> --user <UserName> --projectDir <PathToTheFruVaWebProject>
```

### Numbered test sites

Select the IIS profile and database separately. The following preview selects
the Test3 profile in Debug with database environment `Test_0042`.

```powershell
.\Publish-Web.exe -c Test3 --db-suffix 0042 -u "$env:USERDOMAIN\$env:USERNAME" -p .\Web.csproj --dry-run
```

Check the preview, then remove `--dry-run` to enter the deployment password and
publish. The preview only shows arguments. It does not check the project, IIS
site, certificate or database. Use an existing project with matching profiles
and support for the `FruVaDatabaseEnvironment` MSBuild property.

| Configuration | Build | --db-suffix |
| --- | --- | --- |
| Dev (default) | Debug | Omit |
| Prod | Release | Omit |
| Test1 through Test5 | Debug | Required, 1–80 ASCII digits |

Test1 through Test5 pass `--disable-build-servers -m:1` to `dotnet publish`
to avoid reusing build servers and limit MSBuild to one worker. Dev and Prod
keep their default build settings.

Names are case-insensitive. Pass digits only, including any leading zeros.
The tool passes the password to the child process via its environment.
Use trusted projects and deployment endpoints. The existing publish command
permits untrusted certificates.

Run `dotnet build -c Release` followed by `.\Test-PublishWeb.ps1` on Windows
to check the CLI without credentials or network deployments.
