param([string]$Executable = "$PSScriptRoot\bin\Release\net9.0\win-x64\Publish-Web.exe")
$ErrorActionPreference = 'Stop'
foreach ($site in 1..5) {
    $preview = & $Executable --dry-run -c "tEsT$site" --db-suffix 0042 -p 'Example Project.csproj'
    if ($LASTEXITCODE -ne 0 -or $preview -cnotlike "*-c Debug /p:PublishProfile=Test$site * /p:FruVaDatabaseEnvironment=Test_0042" -or
        $preview -notmatch ' --disable-build-servers ' -or $preview -notmatch ' -m:1 ') {
        throw "Unexpected Test$site preview: $preview"
    }
}
foreach ($profile in 'Dev', 'Prod') {
    $build = if ($profile -eq 'Dev') { 'Debug' } else { 'Release' }
    $preview = & $Executable --dry-run --configuration $profile
    if ($LASTEXITCODE -ne 0 -or $preview -cnotlike "*-c $build /p:PublishProfile=$profile *" -or
        $preview -match 'FruVaDatabaseEnvironment|--disable-build-servers|-m:1') {
        throw "Unexpected $profile preview: $preview"
    }
}
$digits = '9' * 80
& $Executable --dry-run -c Test2 --db-suffix $digits
if ($LASTEXITCODE -ne 0) { throw 'Expected 80 digits to be accepted' }
foreach ($case in @(
    @('-c','Test1'), @('-c','Test6','--db-suffix','1'),
    @('-c','Prod','--db-suffix','1'), @('--db-suffix','1'),
    @('-c','Test2','--db-suffix','12x'), @('-c','Test3','--db-suffix',($digits + '1')),
    @('-c','Test5','--db-suffix','1','--db-suffix','2')
)) {
    & $Executable --dry-run @case
    if ($LASTEXITCODE -eq 0) { throw "Expected rejection for $case" }
}
Write-Host 'All publish previews and invalid input checks passed.'
exit 0
