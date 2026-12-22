using System;
using System.Text;
using System.Reflection;
[assembly:AssemblyVersion("0.3.0.3")]
[assembly:AssemblyInformationalVersion("0.3.0-beta.3")]
namespace QuotaMini {
  static class Host {
    [STAThread] static void Main(string[] args) {
      if(args.Length!=1 || (args[0]!="open" && args[0]!="close"))return;
      Console.SetIn(new System.IO.StreamReader(Console.OpenStandardInput(),new UTF8Encoding(false)));
      Console.SetOut(new System.IO.StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
      DesktopHost.Run(args[0]);
    }
  }
}

