using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace QuotaMini {
  public partial class QuotaWindow {
    static readonly string[] Names={"Work / Codex","Gemini 应用","AG · Gemini","AG · Claude/GPT"};
    static readonly string[] Labels={"Codex","Gemini","AG · G","AG · C/G"};
    static readonly Brush Danger=new SolidColorBrush(Color.FromRgb(255,102,102));
    static readonly Brush LowQuota=new SolidColorBrush(Color.FromRgb(255,165,64));
    readonly StackPanel tiles=new StackPanel(), rows=new StackPanel();
    readonly TextBlock status=Text("",10,Muted);
    readonly Viewbox small=new Viewbox(), large=new Viewbox();
    readonly Card[] cards=new Card[4];
    int ticks;
    class Card {
      public Button tile, row;
      public TextBlock mini=Text("—",17,Ink), detail=Text("",10,Muted);
      public TextBlock[] values={Text("—",14,Ink),Text("—",14,Ink)};
      public ProgressBar[] bars={Bar(),Bar()};
      public StackPanel panel=new StackPanel();
      public DateTime updated;
      public bool error=true;
      public string note="正在读取…";
      public string[] resets={"—","—"};
    }
    bool On(int i){return (preferences.Mask & (1<<i))!=0;}
    void BuildCards(){
      small.Child=tiles;
      var stack=new StackPanel();
      large.Child=new Border{Width=308,Background=Surface,BorderBrush=Outline,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15),Padding=new Thickness(14,9,14,12),Child=stack};
      var heading=new DockPanel{Background=Brushes.Transparent};
      var buttons=new StackPanel{Orientation=Orientation.Horizontal};
      var minimize=IconButton("minimize","缩成小方块","QuotaMinimize");
      var settings=IconButton("settings","窗口设置","QuotaSettings");
      var refresh=IconButton("refresh","刷新额度","QuotaRefresh");
      var hide=IconButton("close","隐藏到系统托盘","QuotaHide");
      minimize.Click+=delegate{SetCompact(true);};
      settings.Click+=delegate{OpenSettings();};
      refresh.Click+=delegate{Notify("refresh");};
      hide.Click+=delegate{SetHidden(true);};
      foreach(var b in new[]{minimize,settings,refresh,hide})buttons.Children.Add(b);
      DockPanel.SetDock(buttons,Dock.Right);heading.Children.Add(buttons);
      var title=Text("●  剩余额度",12,Accent);title.VerticalAlignment=VerticalAlignment.Center;
      heading.Children.Add(title);stack.Children.Add(heading);
      var cols=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,6,0,2)};
      foreach(var s in new[]{"显示项目","5 小时","每周"}){
        var t=Text(s,10,Muted);t.Width=cols.Children.Count==0?132:72;
        if(cols.Children.Count>0)t.TextAlignment=TextAlignment.Right;
        cols.Children.Add(t);
      }
      stack.Children.Add(cols);stack.Children.Add(rows);status.Margin=new Thickness(0,7,0,0);stack.Children.Add(status);
      AutomationProperties.SetAutomationId(status,"QuotaStatus");
      heading.MouseLeftButtonDown+=delegate{try{DragMove();Snap();}catch(InvalidOperationException){}};
      for(int i=0;i<4;i++) AddCard(i);
      RefreshLayout();
    }
    void AddCard(int i){
      var card=cards[i]=new Card();
      var content=new StackPanel();
      var label=Text(Labels[i],10,Ink);label.TextAlignment=TextAlignment.Center;
      card.mini.TextAlignment=TextAlignment.Center;card.mini.FontWeight=FontWeights.SemiBold;
      content.Children.Add(label);
      content.Children.Add(new Viewbox{Height=24,Width=51,StretchDirection=System.Windows.Controls.StretchDirection.DownOnly,Child=card.mini});
      card.tile=new Button{Width=59,Height=59,Background=Surface,BorderBrush=Outline,BorderThickness=new Thickness(1),
        Content=content,Template=DarkButtonTemplate,Foreground=Ink,FocusVisualStyle=null};
      AutomationProperties.SetAutomationId(card.tile,"QuotaTile"+i);
      AutomationProperties.SetAutomationId(card.mini,"QuotaValue"+i);
      var tip=new ToolTip{Background=Surface,Foreground=Ink,BorderBrush=Outline};
      card.tile.ToolTip=tip;
      AttachGestures(card.tile);
      var line=new StackPanel{Orientation=Orientation.Horizontal};
      var name=Text(Names[i],12,Ink);name.Width=132;name.VerticalAlignment=VerticalAlignment.Center;
      line.Children.Add(name);
      for(int j=0;j<2;j++){
        var cell=new StackPanel{Width=60,Margin=new Thickness(12,0,0,0)};
        card.values[j].TextAlignment=TextAlignment.Right;
        cell.Children.Add(card.values[j]);cell.Children.Add(card.bars[j]);line.Children.Add(cell);
      }
      card.row=new Button{Content=line,Template=DarkButtonTemplate,Background=Brushes.Transparent,BorderThickness=new Thickness(0),
        Cursor=Cursors.Hand,Padding=new Thickness(0,5,0,3)};
      AutomationProperties.SetAutomationId(card.row,"QuotaRow"+i);
      card.detail.Visibility=Visibility.Collapsed;card.detail.TextWrapping=TextWrapping.Wrap;card.detail.Width=276;
      card.row.Click+=delegate{card.detail.Visibility=card.detail.IsVisible?Visibility.Collapsed:Visibility.Visible;ApplyAppearance();};
      card.panel.Children.Add(card.row);card.panel.Children.Add(card.detail);
    }
    void AttachGestures(Button tile){
      bool down=false,drag=false;Point start=new Point();double x=0,y=0;
      tile.Click+=delegate{SetCompact(false);};
      tile.PreviewMouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
        e.Handled=true;if(!down)SetVertical(!preferences.Vertical);
      };
      tile.PreviewMouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
        e.Handled=true;start=PointToScreen(e.GetPosition(this));x=Left;y=Top;drag=false;down=tile.CaptureMouse();
      };
      tile.PreviewMouseMove+=delegate(object o,MouseEventArgs e){
        if(!down || e.LeftButton!=MouseButtonState.Pressed)return;
        var d=PointToScreen(e.GetPosition(this))-start;
        var source=PresentationSource.FromVisual(this);
        if(source!=null && source.CompositionTarget!=null)d=source.CompositionTarget.TransformFromDevice.Transform(d);
        drag=drag||Math.Abs(d.X)>=SystemParameters.MinimumHorizontalDragDistance||Math.Abs(d.Y)>=SystemParameters.MinimumVerticalDragDistance;
        if(drag){Left=x+d.X;Top=y+d.Y;}e.Handled=true;
      };
      tile.PreviewMouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
        e.Handled=true;if(!down)return;
        down=false;tile.ReleaseMouseCapture();if(drag)Snap();else SetCompact(false);
      };
      tile.LostMouseCapture+=delegate{down=false;};
      tile.PreviewMouseWheel+=delegate(object o,MouseWheelEventArgs e){
        preferences.SetCompactScale(preferences.CompactScale+e.Delta/120.0*0.10);
        ApplyAppearance();saveTimer.Stop();saveTimer.Start();e.Handled=true;
      };
    }
    void RefreshLayout(){
      tiles.Children.Clear();rows.Children.Clear();
      tiles.Orientation=preferences.Vertical?Orientation.Vertical:Orientation.Horizontal;
      for(int i=0;i<4;i++)if(On(i)){
        var c=cards[i];int gap=tiles.Children.Count==0?0:4;
        c.tile.Margin=preferences.Vertical?new Thickness(0,gap,0,0):new Thickness(gap,0,0,0);
        tiles.Children.Add(c.tile);rows.Children.Add(c.panel);
      }
      PaintStatus();
    }
    void SetVertical(bool vertical){
      preferences.Vertical=vertical;RefreshLayout();ApplyAppearance();SavePosition();
    }
    void SetCompact(bool compact){
      if(settingsWindow!=null)settingsWindow.Close();
      preferences.Compact=compact;ApplyAppearance();SavePosition();
    }
    Rect WorkArea(){
      var source=PresentationSource.FromVisual(this);
      if(source==null||source.CompositionTarget==null||Double.IsNaN(Left))return SystemParameters.WorkArea;
      var target=source.CompositionTarget;
      var p=target.TransformToDevice.Transform(new Point(Left+Width/2,Top+Height/2));
      var area=Forms.Screen.FromPoint(new System.Drawing.Point((int)p.X,(int)p.Y)).WorkingArea;
      return new Rect(target.TransformFromDevice.Transform(new Point(area.Left,area.Top)),target.TransformFromDevice.Transform(new Point(area.Right,area.Bottom)));
    }
    void RestorePosition(){
      var area=SystemParameters.WorkArea;
      Left=preferences.Left??(area.Right-Width-22);Top=preferences.Top??(area.Top+82);
    }
    void Fit(Rect a){
      Left=Math.Max(a.Left,Math.Min(a.Right-Width,Left));Top=Math.Max(a.Top,Math.Min(a.Bottom-Height,Top));
    }
    void Snap(){
      var a=WorkArea();Fit(a);
      if(Left-a.Left<10)Left=a.Left;else if(a.Right-Width-Left<10)Left=a.Right-Width;
      if(Top-a.Top<10)Top=a.Top;else if(a.Bottom-Height-Top<10)Top=a.Bottom-Height;
      SavePosition();
    }
    void ApplyAppearance(){
      var area=WorkArea();
      bool right=IsLoaded&&Math.Abs(Left+Width-area.Right)<2,bottom=IsLoaded&&Math.Abs(Top+Height-area.Bottom)<2;
      var box=preferences.Compact?small:large;
      if(Content!=box)Content=box;
      box.Child.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
      var d=box.Child.DesiredSize;
      double scale=preferences.Compact?preferences.CompactScale:preferences.Scale;
      scale=Math.Min(scale,Math.Min(area.Width/Math.Max(1,d.Width),area.Height/Math.Max(1,d.Height)));
      Width=Math.Max(1,Math.Ceiling(d.Width*scale));Height=Math.Max(1,Math.Ceiling(d.Height*scale));Opacity=preferences.Opacity;
      if(IsLoaded){if(right)Left=area.Right-Width;if(bottom)Top=area.Bottom-Height;Fit(area);}
    }
  }
}
