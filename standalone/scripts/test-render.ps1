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
$p=Get-PreviewField preferences
if($p.Mask -ne 0){throw 'wrong default'}
$p.Mask=15
$p.Hidden=$false
$p.Compact=$false
Invoke-PreviewMethod RefreshLayout
$apply=$window.GetType().GetMethod('Apply',$flags)
$i=0
foreach($id in 'codex','gemini','agG','agC'){
 $d=[Collections.Generic.Dictionary[string,object]]::new()
 $d['id']=$id;$d['status']='ok';$d['source']='direct';$d['updatedAt']=[datetime]::UtcNow.ToString('o')
 foreach($key in 'short','weekly'){
  $part=[Collections.Generic.Dictionary[string,object]]::new()
  $part['windowMinutes']=if($key -eq 'short'){300}else{10080}
  $part['remainingPercent']=if($key -eq 'short'){@(78,39,14,92)[$i]}else{@(84,75,62,97)[$i]}
  $d[$key]=$part
 }
 $apply.Invoke($window,@($d))
 $i++
}
$cards=Get-PreviewField cards
if(($cards.mini.Text -join ',') -ne '78%,39%,14%,92%'){throw 'tile values'}
foreach($view in 'large','small'){
 $p.Compact=($view -eq 'small')
 Invoke-PreviewMethod ApplyAppearance
 $control=Get-PreviewField $view
 $size=[Windows.Size]::new($window.Width,$window.Height)
 $control.Measure($size)
 $control.Arrange([Windows.Rect]::new($size))
 $control.UpdateLayout()
 $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new([int]$size.Width*2,[int]$size.Height*2,192,192,[Windows.Media.PixelFormats]::Pbgra32)
 $bmp.Render($control)
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $stream=[IO.File]::Create((Join-Path $Output "$view.png"))
 try{$encoder.Save($stream)}finally{$stream.Dispose()}
 "$view "+$size
}
$failure=[Collections.Generic.Dictionary[string,object]]::new()
$failure['id']='gemini'
$failure['status']='error'
$failure['code']='login'
$apply.Invoke($window,@($failure))
if(!$cards[1].error -or $cards[1].note -ne '请从托盘打开 Gemini 账号管理并登录'){throw 'login hint'}
'Gemini login hint OK'
$raise.Dispose();$close.Dispose()
