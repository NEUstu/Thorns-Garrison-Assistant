using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

static class Game {
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string klass,string title);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point pt);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rectangle rc);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h,uint mode);
    public static IntPtr Window { get{return FindWindow(null,"明日方舟");} }
    public static Rectangle Area(bool front) {
        var h=Window;
        Rectangle rect;Point origin=Point.Empty;
        if(h==IntPtr.Zero || IsIconic(h)||!IsWindowVisible(h)||(front&&h!=GetForegroundWindow())
           ||!GetClientRect(h,out rect)||!ClientToScreen(h,ref origin))return Rectangle.Empty;
        return new Rectangle(origin,rect.Size);
    }
    public static void Capture(string path,Rectangle r){
        if(r.Width<640||r.Height<360||(long)r.Width*r.Height>36000000||!SystemInformation.VirtualScreen.Contains(r)||r!=Area(true))
            throw new InvalidOperationException("请在前台完整显示明日方舟窗口，建议使用窗口化或无边框。");
        using(var bmp=new Bitmap(r.Width,r.Height)){
            using(var gfx=Graphics.FromImage(bmp))gfx.CopyFromScreen(r.Location,Point.Empty,r.Size);
            if(r!=Area(true))throw new InvalidOperationException("窗口已变化，本次画面已丢弃。");
            bmp.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
class Mark {
    public double x {get;set;}
    public double y {get;set;}
    public double w {get;set;}
    public double h {get;set;}
    public string text {get;set;}
    public bool key {get;set;}
}
class Point01 {public double x {get;set;} public double y {get;set;}}
class PaintData {
    public Mark[] boxes {get;set;}
    public Point01[][] paths {get;set;}
    public bool board {get;set;}
}
sealed class HUD:Form {
    PaintData data;
    DateTime expires;
    public HUD(){
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;ShowIcon=false;TopMost=true;
        BackColor=Color.Magenta;TransparencyKey=BackColor;
        StartPosition=FormStartPosition.Manual;DoubleBuffered=true;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams { get{var cp=base.CreateParams;cp.ExStyle|=0x080800a0;return cp;} }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Game.SetWindowDisplayAffinity(Handle,0x11);}
    public void UpdateData(PaintData next){
        data=next;
        expires=DateTime.UtcNow.AddSeconds(next.board?28:5);
        RefreshArea();Invalidate();
    }
    public void Clear(){data=null;Hide();}
    public void RefreshArea(){
        var r=Game.Area(true);
        if(data==null||DateTime.UtcNow>=expires||r.IsEmpty){if(Visible)Hide();return;}
        if(Bounds!=r)Bounds=r;
        if(!Visible)Show();
    }
    protected override void OnPaint(PaintEventArgs e){
        if(data==null)return;
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        float t=Math.Max(0.7f,ClientSize.Width/1800f);
        using(var b=new SolidBrush(Color.FromArgb(15,46,42)))
        using(var text=new Font("Microsoft YaHei UI",16*t,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var line=new Pen(Color.FromArgb(255,202,82),3*t)){
            if(data.paths!=null)foreach(var path in data.paths){
                if(path==null||path.Length<2)continue;
                line.DashStyle=DashStyle.Dash;
                for(int i=1;i<path.Length;i++)
                    g.DrawLine(line,(float)path[i-1].x*Width,(float)path[i-1].y*Height,(float)path[i].x*Width,(float)path[i].y*Height);
            }
            line.DashStyle=DashStyle.Solid;
            if(data.boxes==null)return;
            foreach(var mark in data.boxes){
                float x=(float)mark.x*Width,y=(float)mark.y*Height,w=(float)mark.w*Width,h=(float)mark.h*Height;
                line.Color=mark.key?Color.FromArgb(255,196,69):Color.FromArgb(87,255,185);
                g.DrawRectangle(line,x,y,w,h);
                var size=g.MeasureString(mark.text,text);
                var rect=new RectangleF(x,Math.Max(0,y-size.Height-7),size.Width+12,size.Height+6);
                g.FillRectangle(b,rect);
                g.DrawString(mark.text,text,line.Brush,rect.X+6,rect.Y+3);
            }
        }
    }
}
