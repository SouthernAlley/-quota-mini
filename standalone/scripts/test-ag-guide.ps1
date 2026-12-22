param([string]$Stage,[string]$Output)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Web.Extensions,System.Windows.Forms,System.Drawing
[void][Reflection.Assembly]::LoadFrom((Join-Path $Stage 'QuotaWindow.exe'))
$env:QUOTA_MINI_SMOKE='1'
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$raise=New-Object Threading.EventWaitHandle($false,[Threading.EventResetMode]::AutoReset)
$close=New-Object Threading.EventWaitHandle($false,[Threading.EventResetMode]::AutoReset)
$root=Join-Path $Output ([guid]::NewGuid().ToString())
$env:LOCALAPPDATA=$root
$window=New-Object QuotaMini.QuotaWindow($raise,$close)
function Get-PreviewField($name){$window.GetType().GetField($name,$flags).GetValue($window)}
function Invoke-PreviewMethod($name){$window.GetType().GetMethod($name,$flags).Invoke($window,@())}
(Get-PreviewField timer).Stop()
(Get-PreviewField saveTimer).Stop()
Invoke-PreviewMethod StartTray
function Invoke-GuideClick($button){
 $button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
}
try{
 Invoke-PreviewMethod BuildMenu
 $menu=Get-PreviewField menu
 $prefs=Get-PreviewField preferences
 $menu.Items[3].PerformClick()
 $dialog=Get-PreviewField agGuide
 if(!$dialog -or $prefs.Mask -ne 0 -or (Get-PreviewField pendingAg) -ne 4){throw 'missing AG'}
 $panel=$dialog.Content.Content
 $buttons=$panel.Children[4].Children
 if($buttons[0].ToolTip -ne 'https://antigravity.google/docs/getting-started/?tab=cli'){throw 'official URL'}
 Invoke-GuideClick $buttons[1]
 if($panel.Children[3].Visibility -ne 'Visible'){throw 'steps'}
 $panel.Background=$dialog.Background
 $panel.Measure([Windows.Size]::new(424,900))
 $size=[Windows.Size]::new(424,$panel.DesiredSize.Height)
 $panel.Arrange([Windows.Rect]::new($size))
 $panel.UpdateLayout()
 $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(424,[int]$size.Height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bitmap.Render($panel)
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $stream=[IO.File]::Create((Join-Path $Output 'ag-guide.png'))
 try{$encoder.Save($stream)}finally{$stream.Dispose()}
 Invoke-GuideClick $buttons[2]
 if(!(Get-PreviewField agHint).Text.Contains('仍未找到')){throw 'retry'}
 Invoke-GuideClick $buttons[3]
 if((Get-PreviewField agGuide) -or $prefs.Mask -ne 0){throw 'cancel'}
 $menu.Items[4].PerformClick()
 if((Get-PreviewField pendingAg) -ne 8){throw 'second group'}
 $prefs.Mask=1
 New-Item -ItemType Directory -Path "$root/agy/bin" -Force | Out-Null
 New-Item -ItemType File -Path "$root/agy/bin/agy.exe" | Out-Null
 Invoke-PreviewMethod CheckAgAgain
 if($prefs.Mask -ne 9 -or (Get-PreviewField agGuide)){throw 'retry success'}
 $menu.Items[3].PerformClick()
 if($prefs.Mask -ne 13 -or (Get-PreviewField agGuide)){throw 'installed'}
 $menu.Items[3].PerformClick()
 if($prefs.Mask -ne 9){throw 'deselect'}
 ($menu.Items | Where-Object Text -eq 'AG 安装与登录').PerformClick()
 if(!(Get-PreviewField agTitle).Text.Contains('已找到')){throw 'manual entry'}
 Invoke-PreviewMethod CheckAgAgain
 if($prefs.Mask -ne 9){throw 'manual selection'}
 'AG guide checks passed'
}finally{
 Invoke-PreviewMethod DisposeTray
 $window.Close()
 $raise.Dispose();$close.Dispose()
}

