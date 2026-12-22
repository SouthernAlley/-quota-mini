using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace QuotaMini {
  public static class QuotaDisplay {
    public static string ShortLabel(double minutes) {
      if (Double.IsNaN(minutes) || Double.IsInfinity(minutes) || minutes <= 0) return "短时";
      return minutes >= 60 ? (minutes / 60).ToString("0.#", CultureInfo.InvariantCulture) + " 小时"
        : minutes.ToString("0.#", CultureInfo.InvariantCulture) + " 分钟";
    }
  }

  public class WindowPreferences {
    public double Scale = 1;
    public double Transparency = 0;
    public bool Compact = false;
    public double CompactScale = 1;
    public int Mask = 0;
    public bool Vertical, Hidden;
    public double? Left;
    public double? Top;
    public double Opacity { get { return 1 - Transparency / 100; } }
    public static double Bound(double value, double minimum, double maximum, double fallback) {
      return Double.IsNaN(value) || Double.IsInfinity(value) ? fallback : Math.Max(minimum, Math.Min(maximum, value));
    }
    public void SetAppearance(double scale, double transparency) {
      Scale = Bound(scale, 0.75, 1.60, 1);
      Transparency = Bound(transparency, 0, 70, 0);
    }
    public void SetCompactScale(double value) { CompactScale = Bound(value, 0.60, 2.00, 1); }
    public static WindowPreferences Parse(string text) {
      var result = new WindowPreferences();
      try {
        var saved = new JavaScriptSerializer().Deserialize<Dictionary<string, double>>(text);
        if (saved == null) return result;
        double scale, transparency, left, top, compact, compactScale, n;
        if (saved.TryGetValue("mask",out n) && n >= 0 && n <= 15 && n == Math.Floor(n)) result.Mask=(int)n;
        result.Vertical = saved.TryGetValue("vertical",out n) && n==1;
        result.Hidden = saved.TryGetValue("hidden",out n) && n==1;
        result.SetAppearance(saved.TryGetValue("scale", out scale) ? scale : 1, saved.TryGetValue("transparency", out transparency) ? transparency : 0);
        if (saved.TryGetValue("left", out left) && !Double.IsNaN(left) && !Double.IsInfinity(left)) result.Left = left;
        if (saved.TryGetValue("top", out top) && !Double.IsNaN(top) && !Double.IsInfinity(top)) result.Top = top;
        result.Compact = saved.TryGetValue("compact", out compact) && compact == 1;
        result.SetCompactScale(saved.TryGetValue("compactScale", out compactScale) ? compactScale : result.Scale);
      } catch (Exception) { }
      return result;
    }
    public string Serialize() {
      return new JavaScriptSerializer().Serialize(new { mask=Mask, vertical=Vertical?1:0, hidden=Hidden?1:0, left = Left, top = Top, scale = Scale, transparency = Transparency, compact = Compact ? 1 : 0, compactScale = CompactScale });
    }
  }

  public static class DesktopHost {
    const string MutexName = "Local\\QuotaMini.Desktop.Beta03";
    const string RaiseName = "Local\\QuotaMini.Raise.Beta03";
    const string CloseName = "Local\\QuotaMini.Close.Beta03";
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    public static void Emit(string type) {
      Console.Out.WriteLine(Json.Serialize(new { type = type }));
      Console.Out.Flush();
    }
    public static void Run(string action) {
      if (action == "close") {
        try { using (var signal = EventWaitHandle.OpenExisting(CloseName)) signal.Set(); Emit("closed"); }
        catch (WaitHandleCannotBeOpenedException) { Emit("not-open"); }
        return;
      }
      bool created;
      using (var mutex = new Mutex(true, MutexName, out created)) {
        if (!created) {
          try { using (var signal = EventWaitHandle.OpenExisting(RaiseName)) signal.Set(); }
          catch (WaitHandleCannotBeOpenedException) { }
          Emit("already-open"); return;
        }
        try {
          using (var raise = new EventWaitHandle(false, EventResetMode.AutoReset, RaiseName))
          using (var close = new EventWaitHandle(false, EventResetMode.AutoReset, CloseName)) {
            var window = new QuotaWindow(raise, close);
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.Run(window);
          }
        } finally { mutex.ReleaseMutex(); }
      }
    }
  }

  public partial class QuotaWindow : Window {
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
    readonly DispatcherTimer timer;
    readonly EventWaitHandle raiseSignal, closeSignal;
    readonly string positionPath;
    readonly bool smoke = Environment.GetEnvironmentVariable("QUOTA_MINI_SMOKE")=="1";
    readonly WindowPreferences preferences;
    readonly DispatcherTimer saveTimer;
    Window settingsWindow;
    TextBlock settingsStatus;
    volatile bool inputEnded;
    static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(237, 243, 239));
    static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(151, 167, 158));
    static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(124, 211, 176));
    static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(234, 189, 112));
    static readonly Brush Surface = new SolidColorBrush(Color.FromRgb(36, 42, 38));
    static readonly Brush Outline = new SolidColorBrush(Color.FromRgb(67, 79, 71));
    static readonly ControlTemplate DarkButtonTemplate = (ControlTemplate)XamlReader.Parse(@"
      <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type Button}'>
        <Border x:Name='Surface' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
                BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='7' Padding='{TemplateBinding Padding}'>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='Surface' Property='Background' Value='#35463C'/>
            <Setter Property='Foreground' Value='#EDF3EF'/>
          </Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='Surface' Property='Background' Value='#40584A'/></Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Surface' Property='BorderBrush' Value='#7CD3B0'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Surface' Property='Opacity' Value='0.35'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>");
    static readonly ControlTemplate DarkSliderTemplate = (ControlTemplate)XamlReader.Parse(@"
      <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type Slider}'>
        <Grid Height='26' Background='Transparent'>
          <Border Height='4' Background='#39463E' CornerRadius='2' VerticalAlignment='Center'/>
          <Track x:Name='PART_Track' Height='18' VerticalAlignment='Center'
                 Minimum='{TemplateBinding Minimum}' Maximum='{TemplateBinding Maximum}'
                 IsDirectionReversed='{TemplateBinding IsDirectionReversed}'
                 Value='{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}'>
            <Track.DecreaseRepeatButton>
              <RepeatButton Command='{x:Static Slider.DecreaseLarge}' Focusable='False' IsTabStop='False'>
                <RepeatButton.Template><ControlTemplate TargetType='{x:Type RepeatButton}'>
                  <Grid Background='Transparent'><Border Height='4' Background='#7CD3B0' CornerRadius='2' VerticalAlignment='Center'/></Grid>
                </ControlTemplate></RepeatButton.Template>
              </RepeatButton>
            </Track.DecreaseRepeatButton>
            <Track.Thumb>
              <Thumb Width='14' Height='14' Cursor='Hand'>
                <Thumb.Template><ControlTemplate TargetType='{x:Type Thumb}'>
                  <Border x:Name='Knob' Background='#7CD3B0' CornerRadius='7' BorderBrush='#A7E8CB' BorderThickness='1'/>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Knob' Property='Background' Value='#A7E8CB'/></Trigger>
                    <Trigger Property='IsDragging' Value='True'><Setter TargetName='Knob' Property='Background' Value='#B5F1D7'/></Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate></Thumb.Template>
              </Thumb>
            </Track.Thumb>
            <Track.IncreaseRepeatButton>
              <RepeatButton Command='{x:Static Slider.IncreaseLarge}' Focusable='False' IsTabStop='False'>
                <RepeatButton.Template><ControlTemplate TargetType='{x:Type RepeatButton}'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template>
              </RepeatButton>
            </Track.IncreaseRepeatButton>
          </Track>
          <Border x:Name='FocusRing' BorderBrush='Transparent' BorderThickness='1' CornerRadius='6' IsHitTestVisible='False'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='FocusRing' Property='BorderBrush' Value='#527662'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>");

    public QuotaWindow(EventWaitHandle raise, EventWaitHandle close) {
      raiseSignal = raise; closeSignal = close;
      Title = "Quota Mini · 0.3 Beta";
      ResizeMode = ResizeMode.NoResize;
      WindowStyle = WindowStyle.None; AllowsTransparency = true;
      Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false;
      ShowActivated = false; UseLayoutRounding = true;
      FontFamily = new FontFamily("Segoe UI, Microsoft YaHei"); FontSize = 12;
      positionPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuotaMiniBeta", "window.json");
      if(smoke)preferences=new WindowPreferences{Mask=0,Hidden=true,Compact=true};
      else try { preferences = WindowPreferences.Parse(File.ReadAllText(positionPath)); }
      catch (Exception) { preferences = new WindowPreferences { Compact=true }; }
      BuildCards(); ApplyAppearance(); RestorePosition();
      Loaded += delegate { if (tray==null) { if(!smoke)StartTray(); SyncVisible(); Notify("ready"); if(!smoke&&preferences.Mask==0)ShowMenu(); } };
      timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
      timer.Tick += Tick; timer.Start();
      saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
      saveTimer.Tick += delegate { saveTimer.Stop(); SavePosition(); };
      Closed += delegate { timer.Stop(); saveTimer.Stop(); SavePosition(); DisposeTray(); DesktopHost.Emit("window-closed"); };
      Task.Run(() => {
        try { string line; while ((line = Console.In.ReadLine()) != null) { if (line.Length <= 8192) incoming.Enqueue(line); } }
        catch (IOException) { }
        finally { inputEnded = true; }
      });
    }
    static TextBlock Text(string value, double size, Brush color) {
      return new TextBlock { Text = value, FontSize = size, Foreground = color };
    }
    static Button IconButton(string icon, string tooltip, string id) {
      var data = icon == "settings" ? "M3,7 H8 M12,7 H21 M10,4 V10 M3,17 H14 M18,17 H21 M16,14 V20"
        : icon == "refresh" ? "M20,10 A8,8 0 1 0 20,15 M20,4 V10 H14" : icon == "minimize" ? "M5,17 H19" : "M6,6 L18,18 M18,6 L6,18";
      var path = new System.Windows.Shapes.Path { Data = Geometry.Parse(data), StrokeThickness = 1.6,
        StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
      path.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new Binding("Foreground") {
        RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
      var canvas = new Canvas { Width = 24, Height = 24 }; canvas.Children.Add(path);
      var button = new Button { Content = new Viewbox { Width = 15, Height = 15, Child = canvas }, ToolTip = tooltip, Width = 24, Height = 24,
        Foreground = Muted, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Cursor = Cursors.Hand,
        Padding = new Thickness(0), Focusable = false, Template = DarkButtonTemplate, FocusVisualStyle = null };
      AutomationProperties.SetAutomationId(button, id);
      AutomationProperties.SetName(button, tooltip);
      return button;
    }
    static Button ActionButton(string text, string id, bool primary) {
      var button = new Button { Content = text, MinWidth = 74, Height = 32,
        Padding = new Thickness(13, 0, 13, 0), FontSize = 11, Cursor = Cursors.Hand,
        Foreground = primary ? Accent : Muted, Background = primary ? new SolidColorBrush(Color.FromRgb(47, 66, 55)) : Brushes.Transparent,
        BorderBrush = primary ? new SolidColorBrush(Color.FromRgb(74, 106, 86)) : Outline,
        BorderThickness = new Thickness(1), Template = DarkButtonTemplate, FocusVisualStyle = null };
      AutomationProperties.SetAutomationId(button, id);
      return button;
    }
    static ProgressBar Bar() {
      return new ProgressBar { Minimum = 0, Maximum = 100, Height = 3, Foreground = Accent,
        Background = new SolidColorBrush(Color.FromRgb(60, 75, 65)), BorderThickness = new Thickness(0),
        Margin = new Thickness(0, 3, 0, 4) };
    }
    static Slider SettingSlider(double minimum, double maximum, double value, double step, string name, string id) {
      var slider = new Slider { Minimum = minimum, Maximum = maximum, Value = value,
        TickFrequency = step, SmallChange = step, LargeChange = step * 2, IsSnapToTickEnabled = true,
        Margin = new Thickness(0, 6, 0, 14), Foreground = Accent, IsMoveToPointEnabled = true,
        Template = DarkSliderTemplate, FocusVisualStyle = null };
      AutomationProperties.SetAutomationId(slider, id); AutomationProperties.SetName(slider, name);
      return slider;
    }
    void OpenSettings() {
      if (settingsWindow != null) { settingsWindow.Activate(); return; }
      var dialog = new Window { Title = "额度小窗设置", Width = 304, SizeToContent = SizeToContent.Height,
        ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.None, AllowsTransparency = true, Owner = this,
        ShowInTaskbar = false, Topmost = true, Background = Brushes.Transparent,
        BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(0), UseLayoutRounding = true, SnapsToDevicePixels = true,
        Foreground = Ink, FontFamily = FontFamily, FontSize = 12, WindowStartupLocation = WindowStartupLocation.Manual };
      settingsWindow = dialog;
      // A separate, fully opaque settings window remains usable even at high transparency.
      var area = WorkArea();
      dialog.Left = Math.Max(area.Left, Math.Min(area.Right - dialog.Width, Left - dialog.Width - 10));
      dialog.Top = Math.Max(area.Top, Math.Min(area.Bottom - 320, Top));
      var panel = new StackPanel { Margin = new Thickness(18, 12, 18, 18) };
      dialog.Content = new Border { Background = Surface, BorderBrush = Outline, BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(14), Child = panel };
      var header = new DockPanel { LastChildFill = true, Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 18), Cursor = Cursors.SizeAll };
      var close = IconButton("close", "关闭设置", "QuotaSettingsClose"); close.Click += delegate { dialog.Close(); };
      DockPanel.SetDock(close, Dock.Right); header.Children.Add(close);
      var heading = Text("窗口设置", 12, Ink); heading.VerticalAlignment = VerticalAlignment.Center; header.Children.Add(heading);
      header.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e) {
        DependencyObject current = e.OriginalSource as DependencyObject;
        while (current != null && current != header) { if (current is ButtonBase) return; current = VisualTreeHelper.GetParent(current); }
        try { dialog.DragMove(); } catch (InvalidOperationException) { }
      };
      panel.Children.Add(header);
      var sizeLabel = Text("", 12, Accent); var opacityLabel = Text("", 12, Accent);
      var size = SettingSlider(preferences.Compact?60:75, preferences.Compact?200:160, (preferences.Compact?preferences.CompactScale:preferences.Scale) * 100, 5, "窗口大小", "QuotaSize");
      var transparency = SettingSlider(0, 70, preferences.Transparency, 5, "窗口透明度", "QuotaTransparency");
      Action updateLabels = delegate {
        sizeLabel.Text = size.Value.ToString("0") + "%";
        opacityLabel.Text = transparency.Value.ToString("0") + "%";
      };
      Action apply = delegate {
        if (preferences.Compact) preferences.SetCompactScale(size.Value / 100); preferences.SetAppearance(preferences.Compact?preferences.Scale:size.Value / 100, transparency.Value); ApplyAppearance(); updateLabels();
        settingsStatus.Text = "实时预览 · 自动保存"; saveTimer.Stop(); saveTimer.Start();
      };
      size.ValueChanged += delegate { apply(); }; transparency.ValueChanged += delegate { apply(); };
      updateLabels(); panel.Children.Add(SettingHeading("窗口大小", sizeLabel)); panel.Children.Add(size);
      panel.Children.Add(SettingHeading("透明度", opacityLabel)); panel.Children.Add(transparency);
      panel.Children.Add(Text("0% 为完全不透明，数值越大越透明", 10, Muted));
      settingsStatus = Text("调整后立即生效，并自动保存", 10, Muted); settingsStatus.Margin = new Thickness(0, 10, 0, 14);
      AutomationProperties.SetAutomationId(settingsStatus, "QuotaSettingsStatus");
      panel.Children.Add(settingsStatus);
      var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
      var reset = ActionButton("恢复默认", "QuotaDefaults", false); reset.Margin = new Thickness(0, 0, 8, 0);
      reset.Click += delegate { size.Value = 100; transparency.Value = 0; apply(); };
      var done = ActionButton("完成", "QuotaSettingsDone", true); done.IsDefault = true;
      done.Click += delegate { dialog.Close(); };
      buttons.Children.Add(reset); buttons.Children.Add(done); panel.Children.Add(buttons);
      dialog.Closed += delegate { SavePosition(); settingsWindow = null; settingsStatus = null; };
      dialog.Show();
    }
    static DockPanel SettingHeading(string name, TextBlock value) {
      var row = new DockPanel { LastChildFill = true };
      DockPanel.SetDock(value, Dock.Right); row.Children.Add(value); row.Children.Add(Text(name, 12, Ink));
      return row;
    }
    void SavePosition() {
      if(smoke)return;
      try {
        preferences.Left = Left; preferences.Top = Top;
        Directory.CreateDirectory(Path.GetDirectoryName(positionPath));
        var temporary = positionPath + ".tmp";
        var serialized = preferences.Serialize();
        File.WriteAllText(temporary, serialized);
        try {
          if (File.Exists(positionPath)) File.Replace(temporary, positionPath, null);
          else File.Move(temporary, positionPath);
        } catch (Exception replacementError) {
          if (!(replacementError is IOException) && !(replacementError is UnauthorizedAccessException) && !(replacementError is ArgumentException)) throw;
          // Some redirected/reparse-point profile files do not support Replace.
          File.WriteAllText(positionPath, serialized);
          try { File.Delete(temporary); } catch (IOException) { }
        }
        if (settingsStatus != null) { settingsStatus.Text = "已自动保存"; settingsStatus.ToolTip = null; }
      } catch (Exception error) {
        if (settingsStatus != null) { settingsStatus.Text = "本次已生效，暂未保存"; settingsStatus.ToolTip = "保存错误类型：" + error.GetType().Name; }
      }
    }
  }
}

