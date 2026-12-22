using Forms=System.Windows.Forms;
using Draw=System.Drawing;

namespace QuotaMini {
  sealed class TrayRenderer:Forms.ToolStripRenderer {
    static Draw.Color Color(int rgb){return Draw.Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
    public static readonly Draw.Color Base=Color(0x202824), Ink=Color(0xEDF5F0);
    static readonly Draw.Color Hover=Color(0x365448), Mint=Color(0x8AE6BF), Line=Color(0x41544B), Muted=Color(0xAEC1B7);
    public static void Style(Forms.ToolStripDropDownMenu strip){
      strip.ShowCheckMargin=true;strip.ShowImageMargin=false;
      strip.BackColor=Base;strip.ForeColor=Ink;
      strip.Renderer=new TrayRenderer();
      strip.Padding=new Forms.Padding(1,5,1,5);
    }
    protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e){e.Graphics.Clear(Base);}
    protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e){}
    protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e){
      using(var p=new Draw.Pen(Line))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
    }
    protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e){
      using(var p=new Draw.Pen(Line))e.Graphics.DrawLine(p,12,e.Item.Height/2,e.Item.Width-12,e.Item.Height/2);
    }
    protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e){
      var i=e.Item;
      if(!i.Enabled||!(i.Selected||i.Pressed))return;
      var r=new Draw.Rectangle(5,1,e.ToolStrip.Width-10,i.Height-2);
      using(var b=new Draw.SolidBrush(Hover))
      using(var path=new Draw.Drawing2D.GraphicsPath()){
        const int d=10;
        path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();
        var state=e.Graphics.Save();
        e.Graphics.SmoothingMode=Draw.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.FillPath(b,path);e.Graphics.Restore(state);
      }
    }
    protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e){
      var g=e.Graphics;var state=g.Save();
      g.SmoothingMode=Draw.Drawing2D.SmoothingMode.AntiAlias;
      int x=e.ImageRectangle.Left+e.ImageRectangle.Width/2+2,y=e.Item.Height/2;
      using(var p=new Draw.Pen(Mint,2)){
        p.StartCap=p.EndCap=Draw.Drawing2D.LineCap.Round;
        g.DrawLines(p,new[]{new Draw.Point(x-5,y),new Draw.Point(x-2,y+3),new Draw.Point(x+5,y-4)});
      }
      g.Restore(state);
    }
    protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e){
      var i=e.Item as Forms.ToolStripMenuItem;
      var color=i==null||!i.Enabled?Muted:i.Selected||i.Pressed?Draw.Color.White:i.Checked?Mint:Ink;
      var r=new Draw.Rectangle(32-e.Item.Bounds.Left,0,e.Item.Width-47,e.Item.Height);
      Forms.TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,r,color,
        Forms.TextFormatFlags.VerticalCenter|Forms.TextFormatFlags.SingleLine|Forms.TextFormatFlags.NoPrefix);
    }
    protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e){
      e.ArrowColor=e.Item.Selected?Draw.Color.White:Muted;base.OnRenderArrow(e);
    }
  }
}

