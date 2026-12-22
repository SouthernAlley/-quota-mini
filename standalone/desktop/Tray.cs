using System;
using System.IO;
using System.Windows;
using Forms=System.Windows.Forms;
using Draw=System.Drawing;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace QuotaMini {
  public partial class QuotaWindow {
    Forms.NotifyIcon tray;
    Forms.ContextMenuStrip menu;
    Draw.Icon icon;
    const string AutoKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AutoName="QuotaMiniBeta";
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
    // A tray popup can remain non-activating on the WPF dispatcher. While it
    // is open, also dismiss on outside presses without capturing the mouse.
    readonly System.Windows.Threading.DispatcherTimer outsidePress =
      new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromMilliseconds(15) };
    void CheckOutsidePress(object sender,EventArgs args){
      if(menu.Visible && Forms.Control.MouseButtons!=Forms.MouseButtons.None &&
         !menu.Bounds.Contains(Forms.Cursor.Position) &&
         !(accounts!=null && accounts.DropDown.Visible && accounts.DropDown.Bounds.Contains(Forms.Cursor.Position)))
        menu.Close(Forms.ToolStripDropDownCloseReason.AppClicked);
    }
    static Draw.Icon MakeIcon(){
      using(var bmp=new Draw.Bitmap(32,32))
      using(var g=Draw.Graphics.FromImage(bmp))
      using(var pen=new Draw.Pen(Draw.Color.FromArgb(133,230,191),3.2f))
      using(var dark=new Draw.SolidBrush(Draw.Color.FromArgb(25,44,37))){
        g.SmoothingMode=Draw.Drawing2D.SmoothingMode.AntiAlias;
        g.FillEllipse(dark,0,0,31,31);g.DrawArc(pen,5,5,21,21,65,325);g.DrawLine(pen,17,17,26,26);
        IntPtr h=bmp.GetHicon();
        try{using(var borrowed=Draw.Icon.FromHandle(h))return (Draw.Icon)borrowed.Clone();}
        finally{DestroyIcon(h);}
      }
    }
    void StartTray(){
      menu=new Forms.ContextMenuStrip{AutoClose=true};
      TrayRenderer.Style(menu);
      menu.Font=new Draw.Font("Microsoft YaHei UI",9.5f);
      icon=MakeIcon();
      outsidePress.Tick+=CheckOutsidePress;
      menu.Opened+=delegate{outsidePress.Start();};
      menu.Closed+=delegate{outsidePress.Stop();};
      menu.Closing+=delegate(object o,Forms.ToolStripDropDownClosingEventArgs e){
        var item=menu.GetItemAt(menu.PointToClient(Forms.Cursor.Position));
        if(e.CloseReason==Forms.ToolStripDropDownCloseReason.ItemClicked && item!=null && item.Tag as string=="keep")e.Cancel=true;
      };
      tray=new Forms.NotifyIcon{Icon=icon,Text="Quota Mini · 0.3 Beta",Visible=true};
      tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs e){
        if(e.Button==Forms.MouseButtons.Left||e.Button==Forms.MouseButtons.Right)ShowMenu();
      };
    }
    Forms.ToolStripMenuItem accounts;
    void OpenAccount(bool signout,bool login){
      if(signout){
        if(Forms.MessageBox.Show("将停止 Gemini 查询，并在专用窗口退出其中的 Google 账号。继续吗？",
            "退出登录",Forms.MessageBoxButtons.YesNo,Forms.MessageBoxIcon.Question,Forms.MessageBoxDefaultButton.Button2)!=Forms.DialogResult.Yes)return;
        if(On(1))ToggleItem(1);
      }
      Notify(signout?"signout":login?"login":"usage");
    }
    void BrowserResult(string code){
      if(code=="waiting"){tray.ShowBalloonTip(5000,"Quota Mini","正在结束后台查询，随后会打开 Gemini 专用窗口。",Forms.ToolTipIcon.Info);return;}
      if(code=="login"){
        if(!On(1))ToggleItem(1);
        tray.ShowBalloonTip(5000,"Quota Mini","登录后关闭专用窗口，小窗会自动读取。",Forms.ToolTipIcon.Info);
        return;
      }
      string hint=code=="noBrowser"?"找不到 Chrome 或 Edge。请安装其中一个浏览器后重试。":
        code=="missingChrome"?"原登录使用 Chrome，请恢复 Chrome 安装后重试。":
        code=="missingEdge"?"原登录使用 Edge，请恢复 Edge 安装后重试。":
        "无法打开 Gemini 专用窗口，请检查浏览器、系统策略和目录权限。";
      Forms.MessageBox.Show(hint+"\\n错误代码："+code,"Quota Mini · Gemini",Forms.MessageBoxButtons.OK,Forms.MessageBoxIcon.Warning);
    }
    void DisposeTray(){
      if(agGuide!=null)agGuide.Close();
      outsidePress.Stop();outsidePress.Tick-=CheckOutsidePress;
      if(tray!=null){tray.Visible=false;tray.Dispose();}if(menu!=null)menu.Dispose();if(icon!=null)icon.Dispose();
    }
    Forms.ToolStripMenuItem Item(string label,bool check,Action run){
      var item=new Forms.ToolStripMenuItem(label){Checked=check,ForeColor=check?Draw.Color.FromArgb(135,226,191):menu.ForeColor};
      item.Click+=delegate{run();};menu.Items.Add(item);return item;
    }
    void SpaceRow(Forms.ToolStripItem row){
      if(!(row is Forms.ToolStripSeparator))row.Padding=new Forms.Padding(6,4,12,4);
    }
    void ToggleItem(int i){
      preferences.Mask^=1<<i;
      preferences.Hidden=false;
      RefreshLayout();SyncVisible();SavePosition();Notify("selection");
    }
    void ShowMenu(){
      if(menu.Visible){menu.Close();return;}
      BuildMenu();
      menu.Show(Forms.Cursor.Position);
      SetForegroundWindow(menu.Handle);
    }
    void BuildMenu(){
      while(menu.Items.Count!=0){
        var old=menu.Items[0];menu.Items.RemoveAt(0);old.Dispose();
      }
      menu.Items.Add(new Forms.ToolStripLabel("显示项目"){AutoSize=false,Width=155,Height=28,TextAlign=Draw.ContentAlignment.MiddleLeft,ForeColor=Draw.Color.FromArgb(171,192,181)});
      for(int i=0;i<4;i++){
        int index=i;
        Item(Names[i],On(i),delegate{
          if(index>=2 && !On(index) && !HasAgCli()){
            menu.Close();
            OpenAgGuide(1<<index);
            return;
          }
          ToggleItem(index);
          if(menu.Visible)UpdateChecks();
        }).Tag="keep";
      }
      menu.Items.Add(new Forms.ToolStripSeparator());
      Item("横向排列",!preferences.Vertical,delegate{SetVertical(false);});
      Item("竖向排列",preferences.Vertical,delegate{SetVertical(true);});
      Item("窗口设置",false,delegate{SetHidden(false);OpenSettings();}).Enabled=preferences.Mask!=0;
      menu.Items.Add(new Forms.ToolStripSeparator());
      accounts=Item("Gemini 账号管理",false,delegate{});
      var sub=(Forms.ToolStripDropDownMenu)accounts.DropDown;
      sub.Font=menu.Font;
      TrayRenderer.Style(sub);
      sub.Items.Add("登录 / 更换账号",null,delegate{OpenAccount(false,true);});
      sub.Items.Add("退出登录",null,delegate{OpenAccount(true,false);});
      sub.Items.Add(new Forms.ToolStripSeparator());
      sub.Items.Add("查看官方用量页",null,delegate{OpenAccount(false,false);});
      foreach(Forms.ToolStripItem row in sub.Items)SpaceRow(row);
      Item("AG 安装与登录",false,delegate{OpenAgGuide(0);});
      try{Item("开机启动",AutoEnabled(),ToggleAuto);}
      catch(System.Security.SecurityException){Item("开机启动不可用",false,delegate{}).Enabled=false;}
      catch(UnauthorizedAccessException){Item("开机启动不可用",false,delegate{}).Enabled=false;}
      menu.Items.Add(new Forms.ToolStripSeparator());
      Item(IsVisible?"隐藏小窗":"显示小窗",false,delegate{SetHidden(IsVisible);}).Enabled=preferences.Mask!=0;
      Item("退出小窗",false,delegate{Close();});
      foreach(Forms.ToolStripItem row in menu.Items)SpaceRow(row);
    }
    void UpdateChecks(){
      foreach(Forms.ToolStripItem raw in menu.Items){
        var item=raw as Forms.ToolStripMenuItem;
        if(item==null)continue;
        int i=Array.IndexOf(Names,item.Text);
        if(i>=0){
          item.Checked=On(i);item.ForeColor=On(i)?Draw.Color.FromArgb(135,226,191):menu.ForeColor;
        }
        if(item.Text=="窗口设置")item.Enabled=preferences.Mask!=0;
        if(item.Text=="隐藏小窗"||item.Text=="显示小窗"){
          item.Enabled=preferences.Mask!=0;item.Text=IsVisible?"隐藏小窗":"显示小窗";
        }
      }
    }
    bool AutoEnabled(){
      using(var key=Registry.CurrentUser.OpenSubKey(AutoKey))return key!=null && key.GetValue(AutoName)!=null;
    }
    void ToggleAuto(){
      try{
        var file=Environment.GetEnvironmentVariable("QM_LAUNCHER");
        if(!File.Exists(file))throw new IOException();
        using(var key=Registry.CurrentUser.CreateSubKey(AutoKey)){
          if(AutoEnabled())key.DeleteValue(AutoName,false);
          else key.SetValue(AutoName,"\""+file+"\"");
        }
      }catch(Exception){tray.ShowBalloonTip(3000,"Quota Mini","无法更改开机启动设置。",Forms.ToolTipIcon.Warning);}
    }
    void SyncVisible(){
      if(preferences.Hidden||preferences.Mask==0){if(settingsWindow!=null)settingsWindow.Close();Hide();}
      else{if(!IsVisible)Show();ApplyAppearance();}
    }
    void SetHidden(bool hidden){
      preferences.Hidden=hidden;SyncVisible();SavePosition();Notify("selection");
    }
    void Notify(string type){
      int active=preferences.Hidden?0:preferences.Mask;
      Console.Out.WriteLine(json.Serialize(new{type=type,mask=active}));Console.Out.Flush();
    }
  }
}
