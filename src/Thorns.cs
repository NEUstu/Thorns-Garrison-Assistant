using System;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly:System.Reflection.AssemblyTitle("棘刺是一直在C的")]
[assembly:System.Reflection.AssemblyProduct("棘刺是一直在C的")]
[assembly:System.Reflection.AssemblyVersion("2.0.0.0")]
class Request {
    public string text {get;set;}
    public string action {get;set;}
    public PaintData overlay {get;set;}
    public bool enabled {get;set;}
    public int delay {get;set;}
    public int hideKey {get;set;}
    public int scanKey {get;set;}
    public int zoom {get;set;}
}
class ThornsWindow:Form {
    const string Title="棘刺是一直在C的", Origin="https://thorns.local/";
    readonly string root=AppDomain.CurrentDomain.BaseDirectory;
    readonly string local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ThornsC");
    readonly WebView2 surface=new WebView2();
    readonly HUD hud=new HUD();
    readonly Timer tick=new Timer{Interval=200};
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=8000000};
    bool reviewing,continuous,busy,compact,pinned,ready,hideOK,scanOK,boardVisible;
    int interval=2400,epoch=0,hideCode=83,scanCode=66;
    DateTime nextRead,lastMark;
    Rectangle expanded,anchor;
    FormWindowState saved;
    string lastStatus="";
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,int modifiers,int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string k,string title);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [STAThread] static void Main(string[] args){
        try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool check=args.Contains("--verify"),owner;
        using(var guard=new System.Threading.Mutex(true,@"Local\ThornsC_v2"+(check?"_QA":""),out owner)){
            if(!owner){var h=FindWindow(null,Title);ShowWindow(h,9);SetForegroundWindow(h);return;}
            Application.Run(new ThornsWindow(check));
        }
    }
    int D(int n){using(var g=CreateGraphics())return (int)Math.Round(n*g.DpiX/96);}
    ThornsWindow(bool check){
        reviewing=check;
        Text=Title;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Color.FromArgb(235,243,237);
        MinimumSize=new Size(D(355),D(440));
        StartPosition=FormStartPosition.CenterScreen;
        var max=Screen.PrimaryScreen.WorkingArea;
        ClientSize=new Size(Math.Min(D(1330),max.Width-36),Math.Min(D(853),max.Height-70));
        if(check){
            Directory.CreateDirectory(Path.Combine(root,"cache"));
            StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;Location=new Point(-11000,-11000);
            ClientSize=new Size(D(1320),D(880));
        }
        surface.DefaultBackgroundColor=BackColor;surface.Dock=DockStyle.Fill;Controls.Add(surface);
        Shown+=Boot;
        tick.Tick+=(o,e)=>Pulse();
        FormClosed+=delegate{
            tick.Stop();epoch++;hud.Dispose();
            if(hideOK)UnregisterHotKey(Handle,1);
            if(scanOK)UnregisterHotKey(Handle,2);
        };
    }
    void KeysFor(int hide,int scan){
        if(reviewing)return;
        if(hideOK)UnregisterHotKey(Handle,1);
        if(scanOK)UnregisterHotKey(Handle,2);
        hideCode=Math.Max(65,Math.Min(90,hide));scanCode=Math.Max(65,Math.Min(90,scan));
        hideOK=RegisterHotKey(Handle,1,0x4001,hideCode);
        scanOK=RegisterHotKey(Handle,2,0x4003,scanCode);
        Status(true);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312){
            if(m.WParam.ToInt32()==1){
                if(WindowState==FormWindowState.Minimized){WindowState=FormWindowState.Normal;Activate();}
                else WindowState=FormWindowState.Minimized;
            }
            if(m.WParam.ToInt32()==2)Read("scan");
        }
        base.WndProc(ref m);
    }
    async void Boot(object sender,EventArgs args){
        try{
            await Task.Run(()=>Gallery.Restore(root));
            var env=await CoreWebView2Environment.CreateAsync(null,reviewing?Path.Combine(root,"cache","profile"):local);
            await surface.EnsureCoreWebView2Async(env);
            var w=surface.CoreWebView2;
            w.Settings.AreDefaultContextMenusEnabled=false;
            w.Settings.AreDevToolsEnabled=false;w.Settings.IsStatusBarEnabled=false;
            w.Settings.IsWebMessageEnabled=true;
            w.SetVirtualHostNameToFolderMapping("thorns.local",root,CoreWebView2HostResourceAccessKind.Deny);
            w.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            w.WebResourceRequested+=(s,e)=>{
                var address=e.Request.Uri;
                if(address.StartsWith("blob:")||address.StartsWith("data:"))return;
                if(address.StartsWith(Origin,StringComparison.Ordinal)){
                    var path=Uri.UnescapeDataString(new Uri(address).AbsolutePath);
                    if(!path.Contains("..")&&!path.Contains("\\")&&!path.Contains(":")&&
                      (path.StartsWith("/web/")||path.StartsWith("/assets/")||path.StartsWith("/data/")||
                       (reviewing&&path=="/tests/ui.js")))return;
                }
                e.Response=env.CreateWebResourceResponse(null,403,"Blocked","");
            };
            w.NavigationStarting+=(s,e)=>{e.Cancel=e.Uri.Split('#')[0]!=Origin+"web/index.html";};
            w.NewWindowRequested+=(s,e)=>{
                e.Handled=true;Uri u;
                if(reviewing||!e.IsUserInitiated||!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!="https")return;
                if(new[]{"prts.wiki","soillayer.github.io","www.lubiao.wiki","github.com","game.skland.com"}.Contains(u.Host)){
                    try{Process.Start(new ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});}catch(Exception ex){Emit("error",ex.Message);}
                }
            };
            w.WebMessageReceived+=Receive;
            w.Navigate(Origin+"web/index.html");
            if(reviewing)await Verify();
            else {KeysFor(83,66);Game.SetWindowDisplayAffinity(Handle,0x11);tick.Start();}
        }catch(Exception ex){
            if(reviewing)File.WriteAllText(Path.Combine(root,"cache","report.json"),ex.ToString());
            else MessageBox.Show("无法启动，请检查 WebView2 运行库及文件是否齐全。\n"+ex.Message,Title);
            Environment.ExitCode=1;Close();
        }
    }
    void Emit(string kind,object data){
        if(!IsDisposed&&!surface.IsDisposed&&surface.CoreWebView2!=null)surface.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {kind,data}));
    }
    void Status(bool force){
        if(!ready)return;
        var s=new {game=!reviewing&&!Game.Area(false).IsEmpty,front=!reviewing&&!Game.Area(true).IsEmpty,continuous,compact,busy,top=TopMost,hideOK,scanOK,hideCode,scanCode,interval,reviewing};
        var hash=json.Serialize(s);
        if(force||hash!=lastStatus)Emit("status",s);
        lastStatus=hash;
    }
    void DockTo(Rectangle game){
        if(reviewing)return;
        var area=game.IsEmpty?Screen.FromControl(this).WorkingArea:Screen.FromRectangle(game).WorkingArea;
        int width=Math.Min(area.Width,D(409)),height=Math.Min(area.Height,game.IsEmpty?D(810):Math.Max(D(500),game.Height));
        int x=game.IsEmpty?area.Right-width:game.Right+width<=area.Right?game.Right:game.Left-width>=area.Left?game.Left-width:game.Left;
        Bounds=new Rectangle(Math.Max(area.Left,Math.Min(area.Right-width,x)),Math.Max(area.Top,Math.Min(area.Bottom-height,game.Top)),width,height);
        anchor=game;
    }
    void ToggleDock(){
        if(!compact){
            saved=WindowState;WindowState=FormWindowState.Normal;expanded=Bounds;
            pinned=TopMost;TopMost=true;DockTo(Game.Area(false));
        }else{
            TopMost=pinned;Bounds=expanded;WindowState=saved;
        }
        compact=!compact;Status(true);
    }
    void Pulse(){
        if(!ready||IsDisposed)return;
        var area=Game.Area(false);
        if(compact&&!area.IsEmpty&&area!=anchor&&WindowState!=FormWindowState.Minimized)DockTo(area);
        bool visible=!Game.Area(true).IsEmpty;
        if(visible&&!boardVisible&&GetAsyncKeyState(0x44)<0)hud.Clear();
        hud.RefreshArea();
        if(boardVisible&&DateTime.UtcNow>lastMark.AddSeconds(28))boardVisible=false;
        if(visible&&continuous&&!busy&&DateTime.UtcNow>=nextRead)Read("auto");
        Status(false);
    }
    async void Receive(object sender,CoreWebView2WebMessageReceivedEventArgs e){
        if(e.Source.Split('#')[0]!=Origin+"web/index.html")return;
        try{
            var r=json.Deserialize<Request>(e.WebMessageAsJson);
            if(r.action=="ready"){ready=true;Status(true);return;}
            if(r.action=="example"){Read("example");return;}
            if(reviewing&&r.action=="checkField"){Read("checkField");return;}
            if(reviewing)return;
            switch(r.action){
                case "guide":
                    var guide=await Task.Run(()=>Guide.Fetch(r.text));
                    Emit("guide",guide);break;
                case "toggle":ToggleDock();break;
                case "pin":TopMost=!TopMost;Status(true);break;
                case "watch":continuous=r.enabled;interval=Math.Min(15000,Math.Max(1100,r.delay));epoch++;nextRead=DateTime.MinValue;hud.Clear();boardVisible=false;Status(true);break;
                case "scan":case "file":Read(r.action);break;
                case "keys":KeysFor(r.hideKey,r.scanKey);break;
                case "zoom":surface.ZoomFactor=Math.Min(1.5,Math.Max(.75,r.zoom/100.0));break;
                case "clear":hud.Clear();boardVisible=false;break;
                case "overlay":
                    if(r.overlay==null)return;
                    if(!r.overlay.board&&boardVisible)return;
                    boardVisible=r.overlay.board;lastMark=DateTime.UtcNow;
                    hud.UpdateData(r.overlay);break;
            }
        }catch(Exception ex){Emit("error",ex.Message);}
    }
    object Analyze(string file){
        var result=json.Deserialize<Dictionary<string,object>>(json.Serialize(Vision.Run(file)));
        var scene=(string)result["scene"];
        if(scene=="shop"||scene=="board"){
            using(var shot=new Bitmap(file)){
                var notes=new List<string>();
                try{
                    var m=MapReader.Identify(shot);
                    if(!String.IsNullOrEmpty(m))result["map"]=m;
                }catch(Exception){notes.Add("地图识别不可用，请手动选择地图");}
                try{result["counts"]=LayerReader.Identify(shot);}
                catch(Exception){notes.Add("无法读取顶栏层数");}
                try{
                    var units=FieldReader.Identify(shot,scene=="shop");
                    if(units.Count>0)result["units"]=units;
                }catch(Exception err){notes.Add("场上模型无法运行，"+err.GetBaseException().Message);}
                result["notes"]=notes;
            }
        }
        return result;
    }
    async void Read(string source){
        if(busy){if(source!="auto")Emit("error","正在识别上一帧。");return;}
        int ticket=epoch;
        string temp=null,input="";
        busy=true;Status(true);
        try{
            if(source=="file"){
                using(var dlg=new OpenFileDialog{Filter="游戏截图|*.png;*.jpg;*.jpeg;*.bmp"}){
                    if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                    input=dlg.FileName;
                }
            }else if(source=="example")input=Path.Combine(root,"data","opening.png");
            else if(source=="checkField"&&reviewing)input=Path.Combine(root,"tests","Vision-field-411-m06-duplicates.png");
            else{
                if(source=="scan"&&Game.Area(true).IsEmpty){Emit("notice","请在 3 秒内切回游戏前台。");await Task.Delay(3000);}
                if(ticket!=epoch||IsDisposed)return;
                var r=Game.Area(true);
                if(r.IsEmpty)throw new InvalidOperationException("请在前台打开明日方舟的游戏窗口。");
                temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".png");
                input=temp;
                Game.Capture(input,r);
            }
            var result=await Task.Run(()=>Analyze(input));
            if(ticket==epoch&&(source!="auto"||!Game.Area(true).IsEmpty))Emit("result",new {source,result});
        }catch(Exception ex){
            if(source=="auto")continuous=false;
            Emit("error","识别未完成。"+ex.GetBaseException().Message);
        }finally{
            if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            nextRead=DateTime.UtcNow.AddMilliseconds(interval);busy=false;
            if(!IsDisposed)Status(false);
        }
    }
    async Task Verify(){
        var w=surface.CoreWebView2;
        for(int n=0;n<100&&!ready;n++)await Task.Delay(100);
        var f=Path.Combine(root,"cache");
        await w.ExecuteScriptAsync("var qa=document.createElement('script');qa.src='/tests/ui.js';document.body.append(qa)");
        string report="null";
        for(int n=0;n<400&&report=="null";n++){await Task.Delay(200);report=await w.ExecuteScriptAsync("window.resultQA||null");}
        if(report=="null")report=await w.ExecuteScriptAsync("document.body.innerText.slice(0,900)");
        File.WriteAllText(Path.Combine(f,"report.json"),report);
        foreach(string name in new[]{"home","tide","board","plan","damage","library","training","mini"}){
            if(name=="mini")ClientSize=new Size(D(392),D(795));
            await w.ExecuteScriptAsync("window.displayQA?.('"+name+"')");
            await Task.Delay(480);
            using(var png=File.Create(Path.Combine(f,name+".png")))await w.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,png);
        }
        Environment.ExitCode=report.Contains("\"ok\":true")?0:1;
        Close();
    }
}
