$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot)
$root=Split-Path $PWD.Path
$cache=Join-Path $root 'QuotaMini-build'
$v=(Get-Content package.json -Raw | ConvertFrom-Json).version
if($v -notmatch '^\d+\.\d+\.\d+-beta\.\d+$'){throw 'Invalid version'}
$ver=$v.Replace('-beta.','.')
$setup="QuotaMini-$v-win-x64.exe"
$remove='卸载 Quota Mini Beta.exe'
$zip="$root/QuotaMini-$v-Windows-x64.zip"
if(Test-Path $zip){throw 'Archive already exists. Preserve the previous release.'}
$stage=Get-Content "$cache/stage.txt"
foreach($file in "$cache/$setup","$cache/卸载 Quota Mini Beta-$v.exe","$stage/QuotaMini.exe","$stage/QuotaWindow.exe"){
 if((Get-Item $file).VersionInfo.FileVersion.Trim() -ne $ver){throw "Version mismatch $file"}
}
if(!(Select-String -SimpleMatch $setup -LiteralPath docs/先读我.txt)){throw 'Update instructions'}
$dir=(New-Item -ItemType Directory "$cache/package-$([guid]::NewGuid())").FullName
Copy-Item "$cache/$setup" $dir
Copy-Item "$cache/卸载 Quota Mini Beta-$v.exe" "$dir/$remove"
Copy-Item docs/先读我.txt $dir
Copy-Item PRIVACY.md "$dir/隐私与登录.txt"
@($setup,$remove) | ForEach-Object {
  (Get-FileHash "$dir/$_").Hash.ToLowerInvariant()+'  '+$_
} | Set-Content "$dir/SHA256SUMS.txt" -Encoding utf8
[IO.Compression.ZipFile]::CreateFromDirectory($dir,$zip,[IO.Compression.CompressionLevel]::Optimal,$false,[Text.Encoding]::UTF8)
[IO.Compression.ZipFile]::ExtractToDirectory($zip,"$dir-check")
$entries=Get-ChildItem "$dir-check" -Force
if($entries.Count -ne 5){throw 'Unexpected ZIP contents'}
foreach($f in $entries){
 if((Get-FileHash $f.FullName).Hash -ne (Get-FileHash "$dir/$($f.Name)").Hash){throw 'ZIP mismatch'}
}
(Get-FileHash $zip).Hash.ToLowerInvariant()+'  '+(Split-Path $zip -Leaf) | Set-Content "$zip.sha256" -Encoding ascii
Get-Content "$zip.sha256","$dir/SHA256SUMS.txt"

