using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace QuotaMini {
  public partial class QuotaWindow {
    const string AgInstallUrl="https://antigravity.google/docs/getting-started/?tab=cli";
    readonly string agExe=Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA")??"", "agy","bin","agy.exe");
    Window agGuide;
    TextBlock agTitle,agHint;
    int pendingAg;
    bool HasAgCli(){return Path.IsPathRooted(agExe)&&File.Exists(agExe);}

    void ShowAgStatus(bool found){
      agTitle.Text=found?"已找到 Antigravity CLI":"未检测到 Antigravity CLI";
      agTitle.Foreground=found?Accent:Warning;
      agHint.Text=found?"文件已找到。请确认已登录，额度以实际查询为准。":
        "仅 AG 两项需要此组件。安装并登录后，点击「重新检测」。";
      if(pendingAg!=0)agHint.Text+="\n检测成功后将启用 "+
        (pendingAg==12?"两个 AG 项目":Names[pendingAg==4?2:3])+"。";
    }
    void CheckAgAgain(){
      bool found=HasAgCli();
      ShowAgStatus(found);
      if(!found){
        agHint.Text="仍未找到 agy.exe，请核对下方路径。其他服务可继续使用。";
        return;
      }
      if(pendingAg!=0){
        preferences.Mask|=pendingAg;
        preferences.Hidden=false;
        agGuide.Close();
        RefreshLayout();SyncVisible();SavePosition();Notify("selection");
        if(menu!=null&&menu.Visible)UpdateChecks();
      }else if(!preferences.Hidden && (preferences.Mask&12)!=0){
        Notify("retry-ag");
      }
    }
    void OpenAgGuide(int mask){
      pendingAg|=mask;
      if(agGuide!=null){ShowAgStatus(HasAgCli());agGuide.Activate();return;}
      var dialog=new Window{Title="Quota Mini · AG 安装与登录",Width=480,
        WindowStartupLocation=WindowStartupLocation.CenterScreen,SizeToContent=SizeToContent.Height,
        ResizeMode=ResizeMode.NoResize,Background=Surface,Foreground=Ink,FontFamily=FontFamily};
      agGuide=dialog;
      dialog.Closed+=delegate{agGuide=null;agTitle=null;agHint=null;pendingAg=0;};
      var panel=new StackPanel{Margin=new Thickness(20)};
      dialog.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
        MaxHeight=Math.Max(190,SystemParameters.WorkArea.Height-80)};
      agTitle=Text("",18,Accent);
      agHint=Text("",13,Ink);
      agHint.TextWrapping=TextWrapping.Wrap;
      agHint.Margin=new Thickness(0,10,0,8);
      panel.Children.Add(agTitle);panel.Children.Add(agHint);
      var path=Text(@"%LOCALAPPDATA%\agy\bin\agy.exe",12,Muted);
      panel.Children.Add(path);
      var steps=Text("1. 点击「前往官方安装」，在 Google 页面选择 CLI → Windows (PowerShell)，按官网说明安装。\n\n"+
        "2. 重新打开 PowerShell，运行 agy --version 检查版本。运行 agy login，在 Google 页面完成登录。\n\n"+
        "3. 运行 agy usage --json 确认能看到额度，再点「重新检测」。请勿分享原始输出。",13,Ink);
      steps.TextWrapping=TextWrapping.Wrap;steps.LineHeight=20;
      steps.Margin=new Thickness(0,14,0,0);steps.Visibility=Visibility.Collapsed;
      panel.Children.Add(steps);
      var row=new WrapPanel{Margin=new Thickness(0,16,0,0)};
      panel.Children.Add(row);
      var site=ActionButton("前往官方安装","AgInstall",true);
      site.ToolTip=AgInstallUrl;
      site.Click+=delegate{
        try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(AgInstallUrl){UseShellExecute=true});}
        catch(System.ComponentModel.Win32Exception){agHint.Text="请在浏览器打开 "+AgInstallUrl;}
        catch(InvalidOperationException){agHint.Text="请在浏览器打开 "+AgInstallUrl;}
      };
      var help=ActionButton("查看安装教程","AgSteps",false);
      help.Click+=delegate{
        bool expand=steps.Visibility!=Visibility.Visible;
        steps.Visibility=expand?Visibility.Visible:Visibility.Collapsed;
        help.Content=expand?"收起安装教程":"查看安装教程";
      };
      var retry=ActionButton("重新检测","AgRetry",true);
      retry.Click+=delegate{CheckAgAgain();};
      var cancel=ActionButton("取消","AgCancel",false);
      cancel.Click+=delegate{dialog.Close();};
      dialog.PreviewKeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
        if(e.Key==System.Windows.Input.Key.Escape)dialog.Close();
      };
      foreach(var button in new[]{site,help,retry,cancel}){
        button.Margin=new Thickness(0,4,6,0);row.Children.Add(button);
      }
      ShowAgStatus(HasAgCli());
      if(!smoke)dialog.Show();
    }
  }
}

