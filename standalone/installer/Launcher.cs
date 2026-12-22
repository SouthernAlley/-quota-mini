using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyVersion("0.3.0.3")]
[assembly:AssemblyInformationalVersion("0.3.0-beta.3")]
[assembly:AssemblyProduct("Quota Mini")]
class Launcher {
  [STAThread] static int Main(string[] args) {
    string root=AppDomain.CurrentDomain.BaseDirectory;
    bool stop=args.Length==1 && args[0]=="close";
    try {
      var info=new ProcessStartInfo(Path.Combine(root,"runtime","node.exe"),"desktop/launch.mjs "+(stop?"close":"open")){
        WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
      info.EnvironmentVariables.Remove("NODE_OPTIONS");
      info.EnvironmentVariables.Remove("NODE_PATH");
      using(var child=Process.Start(info)){
        if(child.WaitForExit(28000)&&child.ExitCode==0)return 0;
      }
    }catch(Exception){}
    if(!stop && args.Length==0)MessageBox.Show("无法启动，请重新安装完整的 Quota Mini。","Quota Mini",MessageBoxButtons.OK,MessageBoxIcon.Error);
    return 1;
  }
}

