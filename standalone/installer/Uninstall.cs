using Microsoft.Win32;
using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("0.3.0.3")]
class Uninstall {
  const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SouthernAlley.QuotaMini.Beta_is1";
  public static string Resolve(){
    using(var key=Registry.CurrentUser.OpenSubKey(Key)){
      if(key==null)return null;
      string path=(key.GetValue("UninstallString") as string??"").Trim().Trim('"');
      string root=key.GetValue("InstallLocation") as string??"";
      if(path.Length<4||path[1]!=':'||path[2]!='\\'||root.Length<3||
         !String.Equals(Path.GetDirectoryName(path),root.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)||
         !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(path),@"^unins[0-9]{3}\.exe$")||
         !File.Exists(path)||!File.Exists(Path.ChangeExtension(path,"dat")))throw new IOException();
      return path;
    }
  }
  [STAThread] static void Main(){
    const string title="卸载 Quota Mini Beta";
    try{
      string path=Resolve();
      if(path==null){MessageBox.Show("当前 Windows 用户未安装 Quota Mini Beta，或已卸载。",title);return;}
      if(MessageBox.Show("卸载将保留偏好和专用浏览器登录资料。\n如需注销 Gemini，请先取消并在托盘 Q 中退出登录。\n\n请先从托盘退出小窗。继续打开卸载向导吗？",title,MessageBoxButtons.OKCancel,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)==DialogResult.OK)
        Process.Start(new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)});
    }catch{MessageBox.Show("无法打开卸载向导。请在 Windows 设置 → 应用中查找 Quota Mini Beta，或重新安装后再卸载。",title);}
  }
}
