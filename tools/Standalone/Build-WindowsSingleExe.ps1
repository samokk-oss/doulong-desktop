
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
$repo=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
$dest=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $dest){throw 'Pick a new output directory.'}
[void](New-Item -ItemType Directory -Path $dest)
foreach($item in 'app','host-staging'){[void](New-Item -ItemType Directory -Path (Join-Path $dest $item))}
$app=Join-Path $dest 'app'
$hostOut=Join-Path $dest 'host-staging'
$desktop=Join-Path $repo 'src\Doulong.Desktop.csproj'
$hostProject=Join-Path $repo 'tools\WebBubbleSync\Host\Host.csproj'
dotnet publish $desktop -c Release -r win-x64 --self-contained true --ignore-failed-sources -o $app
if($LASTEXITCODE){exit $LASTEXITCODE}
dotnet publish $hostProject -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true --ignore-failed-sources -o $hostOut
if($LASTEXITCODE){exit $LASTEXITCODE}
$hostDir=Join-Path $app 'DotSubscription\host'
foreach($folder in $app,$hostDir){if((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link in staging'}}
foreach($n in 'DoulongCommunityBrowserHost.exe','DoulongCommunityBrowserHost.dll','DoulongCommunityBrowserHost.deps.json','DoulongCommunityBrowserHost.runtimeconfig.json','DoulongCommunityBrowserHost.pdb'){
 foreach($folder in $app,$hostDir){
  $old=Join-Path $folder $n
  if(Test-Path -LiteralPath $old -PathType Leaf){Remove-Item -LiteralPath $old}
 }
}
Copy-Item -LiteralPath (Join-Path $hostOut 'DoulongCommunityBrowserHost.exe') -Destination $hostDir
Copy-Item -LiteralPath (Join-Path $repo 'LICENSE'),(Join-Path $repo 'ART-LICENSE.md') -Destination $app
$files=@(Get-ChildItem -LiteralPath $app -Recurse -File)
if($files.Count -lt 100 -or (Get-ChildItem -LiteralPath $app -Recurse -Force -Attributes ReparsePoint | Select-Object -First 1)){throw 'Unexpected package directory'}
$bad=@($files | Where-Object {$_.FullName -match '(?i)(^|[\\/])(ChatPair|DoulongDesktopCommunity|one-shot-edge|PrivateBridge|\.git)([\\/]|$)' -or $_.Name -match '(?i)^(binding\.json|edge-host\.json|room\.json|farm\.v1\.json|memo.*\.json|browserhost\.config|Doulong\.LocalBubble\.dll)$'})
if($bad.Count){throw 'Potential private data or private relay excluded from distribution.'}
foreach($check in '--check-dot-subscription-setup','--check-chatgpt-banners','--check-community-integration','--check-added-travel','--check-work-shift','--check-notebook-store','--check-friend-visit'){
 $test=Start-Process -FilePath (Join-Path $app 'Doulong.exe') -ArgumentList $check -WindowStyle Hidden -Wait -PassThru -WorkingDirectory $app
 "$check : $($test.ExitCode)"
 if($test.ExitCode){exit $test.ExitCode}
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipFile=Join-Path $dest 'bundle.zip'
$f=[IO.File]::Open($zipFile,[IO.FileMode]::CreateNew)
try {
 $z=[IO.Compression.ZipArchive]::new($f,[IO.Compression.ZipArchiveMode]::Create,$true)
 try{
  foreach($file in $files){
   $rel=[IO.Path]::GetRelativePath($app,$file.FullName).Replace('\','/')
   [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,$file.FullName,"app/$rel",[IO.Compression.CompressionLevel]::Fastest)
  }
 }finally{$z.Dispose()}
}finally{$f.Dispose()}
$fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $fw 'csc.exe'
$launcher=Join-Path $PSScriptRoot 'Launcher.cs'
$exe=Join-Path $dest 'Doulong-Desktop-Windows-x64.exe'
$ico=Join-Path $repo 'src\Doulong-Desktop.ico'
$refs=@('System.IO.Compression.dll','System.Windows.Forms.dll','System.dll','System.Core.dll')|ForEach-Object {'/r:'+(Join-Path $fw $_)}
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$exe" "/win32icon:$ico" "/resource:$zipFile,Doulong.Payload" @refs $launcher
if($LASTEXITCODE){exit $LASTEXITCODE}
$verify=Start-Process -FilePath $exe -ArgumentList '--verify-package' -WindowStyle Hidden -Wait -PassThru -WorkingDirectory $dest
if($verify.ExitCode){throw "EXE verification failed: $($verify.ExitCode)"}
Add-Type -AssemblyName System.Drawing
$icon=[System.Drawing.Icon]::ExtractAssociatedIcon($exe)
if($null -eq $icon){throw 'Missing embedded icon'}
$icon.Dispose()
$sha=(Get-FileHash -LiteralPath $exe).Hash
[IO.File]::WriteAllText((Join-Path $dest 'SHA256.txt'),"$sha  Doulong-Desktop-Windows-x64.exe"+[Environment]::NewLine)
[pscustomobject]@{Executable=$exe;Size=(Get-Item -LiteralPath $exe).Length;Sha256=$sha;EmbeddedIcon=$true;Entries=$files.Count}|ConvertTo-Json -Compress
