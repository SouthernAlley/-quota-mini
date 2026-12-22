$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot)
$cache=Join-Path (Split-Path $PWD.Path) 'QuotaMini-build'
$fw=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$stage=Join-Path $cache ('stage-'+[guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $stage,"$stage\runtime","$stage\node_modules\playwright-core","$stage\desktop" | Out-Null
if((Get-FileHash "$cache\node.zip").Hash -ne '97cde0e6f2bfc44422cdb37ea507ca06f257b8bd70852ee532d44684e46561fc'){throw 'Node checksum'}
if([Convert]::ToBase64String([Security.Cryptography.SHA512]::Create().ComputeHash([IO.File]::ReadAllBytes("$cache\pw.tgz"))) -cne 'wPYSwEBJY9GHraISXqyqtx0na0LpO3XEX7jNDhntbex7tzUS7kLnZsOlFruFJB4Hi/rhDMjXGqHewDZ68nYZVw=='){throw 'Playwright checksum'}
tar.exe -xf "$cache\node.zip" -C "$stage\runtime" --strip-components 1 node-v24.24.0-win-x64/node.exe node-v24.24.0-win-x64/LICENSE
if($LASTEXITCODE){throw 'Node extraction'}
tar.exe -xf "$cache\pw.tgz" -C "$stage\node_modules\playwright-core" --strip-components 1
if($LASTEXITCODE){throw 'Playwright extraction'}
New-Item -ItemType Directory -Path "$stage/lib","$stage/docs" | Out-Null
foreach($name in 'antigravity','browser','codex-quota','desktop','gemini-data','gemini-direct','gemini-session','gemini','sources'){
  Copy-Item -LiteralPath "lib/$name.mjs" "$stage/lib"
}
Copy-Item desktop/launch.mjs,desktop/runner.mjs "$stage/desktop"
Copy-Item docs/small.png,docs/large.png,docs/BUILD.md,docs/RELEASE.md "$stage/docs"
Copy-Item LICENSE,package.json,README.md,PRIVACY.md,README.en.md $stage
$common=@('/nologo','/target:winexe','/platform:x64','/optimize+','/win32icon:assets\QuotaMini.ico','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
& "$fw\csc.exe" @common "/out:$stage\QuotaMini.exe" installer\Launcher.cs
if($LASTEXITCODE){throw 'launcher compilation'}
& "$fw\csc.exe" @common "/out:$stage\QuotaWindow.exe" "/lib:$fw\WPF" '/r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.Extensions.dll' installer\Host.cs desktop\AgGuide.cs desktop\Cards.cs desktop\QuotaWindow.cs desktop\Tray.cs desktop\TrayRenderer.cs desktop\Updates.cs
if($LASTEXITCODE){throw 'WPF compilation'}
& "$fw\csc.exe" @common "/out:$cache\卸载 Quota Mini Beta-$((Get-Content package.json -Raw | ConvertFrom-Json).version).exe" installer\Uninstall.cs
if($LASTEXITCODE){throw 'uninstaller compilation'}
Push-Location $stage
try {
  & .\runtime\node.exe --input-type=module -e "import {runtime} from './lib/gemini-session.mjs';import './lib/sources.mjs';if(!runtime().chromium)process.exit(1);console.log(process.version)"
  if($LASTEXITCODE){throw 'dependency smoke'}
} finally { Pop-Location }
Set-Content "$cache\stage.txt" $stage -Encoding utf8
& "$cache\compiler\ISCC.exe" /Q "/DSourceDir=$stage" "/O$cache" installer\Setup.iss
if($LASTEXITCODE){throw 'setup compilation'}

