param([string]$Stage,[string]$Output)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Web.Extensions,System.Windows.Forms,System.Drawing
[void][Reflection.Assembly]::LoadFrom((Join-Path $Stage 'QuotaWindow.exe'))
$env:QUOTA_MINI_SMOKE='1'
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$raise=New-Object Threading.EventWaitHandle($false,[Threading.EventResetMode]::AutoReset)
$close=New-Object Threading.EventWaitHandle($false,[Threading.EventResetMode]::AutoReset)
$window=New-Object QuotaMini.QuotaWindow($raise,$close)
function Get-PreviewField($name){$window.GetType().GetField($name,$flags).GetValue($window)}
function Invoke-PreviewMethod($name){$window.GetType().GetMethod($name,$flags).Invoke($window,@())}
(Get-PreviewField timer).Stop()
(Get-PreviewField saveTimer).Stop()
Invoke-PreviewMethod StartTray
try{
 Invoke-PreviewMethod BuildMenu
 $items=(Get-PreviewField accounts).DropDownItems
 $items[0].PerformClick()
 $items[3].PerformClick()
}finally{Invoke-PreviewMethod DisposeTray}
