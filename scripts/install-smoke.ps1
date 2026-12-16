$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') {
    throw 'Run this installer test on an isolated GitHub Windows runner.'
}
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'validation\installer'
New-Item -ItemType Directory -Force -Path $report | Out-Null
$installers = @(Get-ChildItem (Join-Path $root 'Releases') -Filter '*Setup.exe')
if ($installers.Count -ne 1) { throw 'Expected exactly one generated Setup.exe.' }
$installRoot = Join-Path $env:TEMP ('UCapture-install-' + [Guid]::NewGuid().ToString('N'))
$log = Join-Path $report 'install.log'
$setup = Start-Process -FilePath $installers[0].FullName -ArgumentList @(
    '--silent', '--installto', ('"{0}"' -f $installRoot), '--log', ('"{0}"' -f $log)
) -PassThru
if (-not $setup.WaitForExit(120000)) {
    $setup.Kill()
    throw 'Installer test timed out.'
}
if ($setup.ExitCode -ne 0) { throw "Installer failed: exit $($setup.ExitCode)." }
$exe = Join-Path $installRoot 'current\UCapture.exe'
if (-not (Test-Path $exe)) { throw 'Installed executable was not found.' }
$desktop = [Environment]::GetFolderPath('DesktopDirectory')
$programs = [Environment]::GetFolderPath('Programs')
# Use the Unicode shell-link API; WScript.Shell can return an empty path
# when a shortcut target contains characters outside the runner's ANSI code page.
Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public static class UCaptureShellLink {
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink {}
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, IntPtr data, uint flags);
    }
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern uint GetLongPathName(string path, StringBuilder buffer, uint length);
    public static string Target(string path) {
        object link=new ShellLink();
        try {
            ((IPersistFile)link).Load(path,0);
            var value=new StringBuilder(32768);
            ((IShellLinkW)link).GetPath(value,value.Capacity,IntPtr.Zero,0);
            return value.ToString();
        } finally { Marshal.FinalReleaseComObject(link); }
    }
    public static string Canonical(string path) {
        var value=new StringBuilder(32768);
        uint length=GetLongPathName(path,value,(uint)value.Capacity);
        if(length==0 || length>=value.Capacity)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return value.ToString();
    }
}
'@
$canonicalRoot = [UCaptureShellLink]::Canonical($installRoot).TrimEnd([char]92) + [char]92
foreach ($folder in @($desktop, $programs)) {
    $path = Join-Path $folder 'u캡처.lnk'
    if (-not (Test-Path $path)) { throw "Installer did not create shortcut: $path" }
    Copy-Item -LiteralPath $path -Destination (Join-Path $report ((Split-Path $folder -Leaf) + '.lnk'))
    $target = [UCaptureShellLink]::Target($path)
    Write-Host "Shortcut target: $target"
    if (-not (Test-Path -LiteralPath $target -PathType Leaf)) { throw "Shortcut target does not exist: $target" }
    $canonicalTarget = [UCaptureShellLink]::Canonical($target)
    if (-not $canonicalTarget.StartsWith($canonicalRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Shortcut points outside the test installation: $path -> $target"
    }
}
@{ Install = 'passed'; DesktopShortcut = 'passed'; StartMenuShortcut = 'passed' } |
    ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $report 'installer-results.json')
& (Join-Path $PSScriptRoot 'ui-smoke.ps1') -Executable $exe -ReportName 'installed-runtime'
