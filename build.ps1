# Builds HallowVault.exe with the C# compiler that ships with Windows (.NET Framework 4.8) - nothing to install.
#   .\build.ps1          the app
#   .\build.ps1 -Tests   also tests\VaultTests.exe (v1.18). The tests use made-up games and saves in a scratch folder only - never your
#                        vault, settings, saves, registry, network or tray. Run tests\VaultTests.exe afterwards: 0 = all passed.
param([switch]$Tests)
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
$src = Join-Path $PSScriptRoot 'src'
$out = Join-Path $PSScriptRoot 'HallowVault.exe'
# Test (v1.17.3): every question and message uses Vault's own window (src\Ask.cs) - the build fails if a plain Windows message box comes
# back into src. The only allowed one is a line marked "last-resort" (a crash before any window exists).
$plain = @(Select-String -Path (Join-Path $src '*.cs') -Pattern 'MessageBox\.Show' | Where-Object { $_.Line -notmatch 'last-resort' })
if ($plain.Count -gt 0) { $plain | ForEach-Object { "MessageBox.Show in src\$($_.Filename):$($_.LineNumber)" }; throw "Use Vault's own question window (Ask / Tell in src\Ask.cs) instead of MessageBox.Show" }
"Test passed: no MessageBox.Show in src"
$refs = "$wpf\PresentationFramework.dll", "$wpf\PresentationCore.dll", "$wpf\WindowsBase.dll", "$wpf\UIAutomationProvider.dll", "$wpf\UIAutomationTypes.dll", "$fw\System.Xaml.dll",
    "$fw\System.Windows.Forms.dll", "$fw\System.Drawing.dll", "$fw\System.Runtime.Serialization.dll", "$fw\System.Core.dll", "$fw\System.IO.Compression.dll", "$fw\System.IO.Compression.FileSystem.dll", "$fw\System.Web.Extensions.dll", "$fw\System.Xml.dll", "$fw\System.Xml.Linq.dll", "$fw\System.Security.dll", "$fw\System.Runtime.dll"
$args = @('/nologo', '/target:winexe', '/optimize+', "/out:$out", "/win32icon:$src\hallow.ico", "/resource:$src\Theme.xaml,HallowVault.Theme.xaml") +
    ($refs | ForEach-Object { "/reference:$_" }) + (Get-ChildItem $src -Filter *.cs | ForEach-Object FullName)
& "$fw\csc.exe" @args
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"Built $out ($([math]::Round((Get-Item $out).Length / 1KB)) KB)"
if ($Tests) {
    $t = Join-Path $PSScriptRoot 'tests\VaultTests.exe'
    $targs = @('/nologo', '/target:exe', '/optimize+', "/out:$t", '/main:HallowVault.Tests.Run', "/resource:$src\Theme.xaml,HallowVault.Theme.xaml") +
        ($refs | ForEach-Object { "/reference:$_" }) + (Get-ChildItem $src -Filter *.cs | ForEach-Object FullName) + (Get-ChildItem (Join-Path $PSScriptRoot 'tests') -Filter *.cs | ForEach-Object FullName)
    & "$fw\csc.exe" @targs
    if ($LASTEXITCODE -ne 0) { throw "Test build failed" }
    "Built $t"
}
