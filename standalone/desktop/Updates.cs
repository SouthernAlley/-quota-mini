using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Globalization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaMini {
  public partial class QuotaWindow {
    void Tick(object sender,EventArgs e){
      if(inputEnded||closeSignal.WaitOne(0)){Close();return;}
      if(raiseSignal.WaitOne(0)&&!smoke){
        if(preferences.Mask==0)ShowMenu();
        else{SetHidden(false);Topmost=false;Topmost=true;}
      }
      string line;
      while(incoming.TryDequeue(out line)){
        try{Apply(json.Deserialize<Map>(line));}
        catch(ArgumentException){status.Text="无法读取本次结果";}
        catch(InvalidOperationException){status.Text="本次更新失败";}
      }
      if(++ticks%10==0)PaintStatus();
    }
    static object Get(Map d,string k){object o;return d!=null&&d.TryGetValue(k,out o)?o:null;}
    static double Number(Map d,string k){
      double n;return Double.TryParse(Convert.ToString(Get(d,k),CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out n)?n:double.NaN;
    }
    static string Reset(Map d){
      double sec=Number(d,"resetsAt");if(!(sec>0&&sec<253402300799))return "—";
      var t=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(sec).ToLocalTime();
      return t<=DateTime.Now?"等待刷新":t.ToString(t.Date==DateTime.Today?"HH:mm":"MM/dd HH:mm");
    }
    void Apply(Map d){
      if(Get(d,"id") as string=="browser"){BrowserResult(Get(d,"code") as string);return;}
      int i=Array.IndexOf(new[]{"codex","gemini","agG","agC"},Get(d,"id") as string);
      if(i<0||!On(i))return;
      Card c=cards[i];
      var ok=Get(d,"status") as string=="ok";
      if(ok){
        DateTime ts;
        if(!DateTime.TryParse(Get(d,"updatedAt") as string,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out ts))return;
        c.updated=ts.ToUniversalTime();
        for(int j=0;j<2;j++){
          var window=Get(d,j==0?"short":"weekly") as Map;
          var n=Number(window,"remainingPercent");
          bool valid=n>=0&&n<=100&&Number(window,"windowMinutes")== (j==0?300:10080);
          var value=c.values[j];var bar=c.bars[j];
          value.Text=valid?n.ToString("0.#",CultureInfo.InvariantCulture)+"%":"—";
          value.Foreground=bar.Foreground=!valid?Muted:n<15?Danger:n<40?LowQuota:Accent;
          bar.Value=valid?n:0;c.resets[j]=valid?(Get(window,"resetLabel") as string??Reset(window)):"—";
        }
      }
      c.error=!ok;
      var code=Get(d,"code") as string;
      if(i==1){
        var source=Get(d,"source") as string;
        c.note=ok?(source=="direct"?"独立 HTTP":"独立会话快照"):
          code=="cooldown"?"查询暂停，稍后自动重试":
          code=="login"?"请从托盘打开 Gemini 账号管理并登录":
          code=="noBrowser"?"未找到 Chrome 或 Edge":
          code=="missingChrome"?"请恢复 Chrome 安装":
          code=="missingEdge"?"请恢复 Edge 安装":
          code=="busy"?"请关闭专用窗口，稍后自动重试":
          code=="limited"?"Google 限制了请求，请稍后再试":
          "暂时无法读取，请检查 Gemini 账号和网络";
      }else c.note=ok?"":i==0?"检查 Codex 登录或网络":code=="missing"?"请安装 AG CLI，查看安装目录 README":"请检查 AG 登录、网络或额度格式";
      PaintStatus();
    }
    void PaintStatus(){
      int problems=0;
      for(int i=0;i<4;i++){
        if(!On(i))continue;
        var c=cards[i];
        bool old=c.error||(DateTime.UtcNow-c.updated).TotalMinutes>=2;
        if(old)problems++;
        var when=c.updated==default(DateTime)?"":"上次 "+c.updated.ToLocalTime().ToString("HH:mm");
        c.mini.Text=old?"—":c.values[0].Text;c.mini.Foreground=old?Muted:c.values[0].Foreground;
        var text=old?(c.note.Length==0?"暂未更新":c.note):"5 小时 "+c.resets[0]+"   ·   每周 "+c.resets[1]+" 重置";
        if(i==1&&!old)text+="\n"+c.note+" · "+when+" 读取";
        c.detail.Text=text;
        c.row.Opacity=old?0.65:1;
        c.row.ToolTip=text+"  "+when;
        if(old&&c.updated!=default(DateTime))c.detail.Text=when+" · "+text;
        ((ToolTip)c.tile.ToolTip).Content=Names[i]+" · "+(old?c.detail.Text:"5 小时剩余 "+c.mini.Text+"  "+c.resets[0]+(i==1?"\n"+c.note:""))+"\n左键展开 · 右键横竖切换 · 拖动移动 · 滚轮缩放";
        AutomationProperties.SetName(c.tile,Names[i]+" "+c.mini.Text);
      }
      status.Text=problems>0?problems+" 项暂未更新 · 点击对应行查看":"每分钟刷新 · 点击行查看重置时间";
      status.Foreground=problems>0?Warning:Muted;
      if(IsLoaded&&!preferences.Compact&&IsVisible)ApplyAppearance();
    }
  }
}

