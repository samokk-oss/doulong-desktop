# Registers only the current Windows user's community build. No network calls.
[CmdletBinding()]
param(
    [Parameter(Mandatory,ParameterSetName='Register')][ValidatePattern('^[a-p]{32}$')][string]$ExtensionId,
    [Parameter(Mandatory,ParameterSetName='Register')][uri]$DotUrl,
    [Parameter(Mandatory,ParameterSetName='Remove')][switch]$Unregister
)
$ErrorActionPreference = 'Stop'
$name = 'com.doulong.community_bubble'
$keyName = "Software\Microsoft\Edge\NativeMessagingHosts\$name"
$folder = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'DoulongCommunityWebBubble'
$manifest = Join-Path $folder 'edge-host.json'
$binding = Join-Path $folder 'binding.json'
if (Test-Path -LiteralPath $folder) {
    $item = Get-Item -LiteralPath $folder -Force
    if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unexpected configuration directory.' }
}
foreach ($file in @($manifest, $binding)) {
    if (Test-Path -LiteralPath $file) {
        $item = Get-Item -LiteralPath $file -Force
        if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unexpected configuration file.' }
    }
}
$reg = [Microsoft.Win32.Registry]::CurrentUser
$existing = $reg.OpenSubKey($keyName)
if ($existing) {
    try { if ($existing.GetValue('') -ne $manifest) { throw 'Another host owns this registration.' } }
    finally { $existing.Dispose() }
}
if ($Unregister) {
    if ($existing) { $reg.DeleteSubKey($keyName, $false) }
    foreach ($file in @($binding, $manifest)) {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    }
    Write-Output 'Unregistered the community bubble host.'
    return
}
if (!$DotUrl.IsAbsoluteUri -or $DotUrl.Scheme -ne 'https' -or $DotUrl.Host -ne 'chatgpt.com' -or !$DotUrl.IsDefaultPort -or $DotUrl.UserInfo -or $DotUrl.Fragment) {
    throw 'Provide a ChatGPT Dot conversation URL, not a credential.'
}
$path = $DotUrl.AbsolutePath.TrimEnd('/')
$ids = @($DotUrl.Query.TrimStart('?').Split('&') | Where-Object { $_ -cmatch '^id=' })
if ($path -cmatch '^/dots/([^/]+)$' -and $ids.Count -eq 0) { $room = [Uri]::UnescapeDataString($Matches[1]) }
elseif ($path -ceq '/dots' -and $ids.Count -eq 1) { $room = [Uri]::UnescapeDataString($ids[0].Substring(3)) }
else { throw 'Open your Dot conversation and copy its address.' }
if ($room -cnotmatch '^[A-Za-z0-9_~-]{6,180}$') { throw 'Unrecognized Dot conversation address.' }
$exe = Join-Path $PSScriptRoot 'Host\bin\Release\net10.0-windows\DoulongCommunityBrowserHost.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build Host\Host.csproj in Release first.' }
if (!(Test-Path -LiteralPath $folder)) { [void][IO.Directory]::CreateDirectory($folder) }
$origin = "chrome-extension://$ExtensionId/"
$utf8 = [Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText($manifest, (@{ name=$name; description='Doulong community: local bubble only'; path=$exe; type='stdio'; allowed_origins=@($origin) } | ConvertTo-Json -Compress), $utf8)
[IO.File]::WriteAllText($binding, (@{ Room=$room; ExtensionOrigin=$origin } | ConvertTo-Json -Compress), $utf8)
$write = $reg.CreateSubKey($keyName)
try { $write.SetValue('', $manifest, [Microsoft.Win32.RegistryValueKind]::String) }
finally { $write.Dispose() }
Write-Output 'Registered the community bubble host for this Windows user. Reopen the community game.'
