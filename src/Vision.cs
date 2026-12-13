using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

// Independent image reader. All measurements are in a 1080p working space.
// Only the final rectangles are mapped back to the original client pixels.
public sealed class Vision
{
    const int W = 1920, H = 1080;
    readonly int width, height;
    readonly int[] rgb = new int[W*H];
    readonly List<Box> lines = new List<Box>();
    readonly List<Box> units = new List<Box>();
    readonly List<Box> cards = new List<Box>();
    readonly Dictionary<string,bool> pacts = new Dictionary<string,bool>();
    readonly List<string> banned = new List<string>();
    readonly HashSet<string> training = new HashSet<string>();
    string scene="unknown", boss="", map="";
    int? round, level, money, upgrade;

    sealed class Names {
        public string[] ops {get;set;}
        public string[] gear {get;set;}
        public string[] bosses {get;set;}
        public string[] maps {get;set;}
        public string[] enemies {get;set;}
        public string[] covenants {get;set;}
        public Dictionary<string,int?> cost {get;set;}
    }
    static T Read<T>(string name) {
        var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"vision",name+".json");
        return new JavaScriptSerializer {MaxJsonLength=5000000}.Deserialize<T>(File.ReadAllText(path));
    }
    static readonly Lazy<Names> vocabulary = new Lazy<Names>(()=>Read<Names>("names"));
    static Names db {get{return vocabulary.Value;}}
    sealed class Box
    {
        public string text,kind;
        public int x,y,w,h,slot;
        public int? price;
        public int cx {get{return x+w/2;}}
        public int cy {get{return y+h/2;}}
        public Box(string name,int a,int b,int c,int d) {text=name;x=a;y=b;w=c;h=d;}
    }

    // WinRT is exposed by Windows 10/11. Late binding keeps the .NET Framework
    // build independent of a particular Windows SDK and any external OCR DLL.
    static class Ocr
    {
        static Type Win(string name) {
            return Type.GetType("Windows."+name+", Windows, ContentType=WindowsRuntime",true);
        }
        static Type Runtime(string name) {
            return Type.GetType(name+", System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089",true);
        }
        static object Prop(object obj,string name) {
            return obj.GetType().GetProperty(name).GetValue(obj,null);
        }
        static readonly MethodInfo asTask = Runtime("System.WindowsRuntimeSystemExtensions").GetMethods()
            .First(x=>x.Name=="AsTask"&&x.GetGenericArguments().Length==1&&x.GetParameters().Length==1&&
                x.GetParameters()[0].ParameterType.Name=="IAsyncOperation`1");
        static object Wait(object action,Type kind) {
            var task=(Task)asTask.MakeGenericMethod(kind).Invoke(null,new[]{action});
            if(!task.Wait(12000)) throw new TimeoutException("Windows 文字识别超时。");
            return Prop(task,"Result");
        }
        static readonly Lazy<object> engine = new Lazy<object>(()=>Win("Media.Ocr.OcrEngine")
            .GetMethod("TryCreateFromLanguage").Invoke(null,new[]{Activator.CreateInstance(Win("Globalization.Language"),"zh-Hans")}));
        public static List<Box> Words(Bitmap bitmap) {
            var words=new List<Box>();
            if(engine.Value==null) throw new InvalidOperationException("Windows 缺少简体中文 OCR 语言包，请在系统可选功能中添加。");
            using(var stream=new MemoryStream()) {
                bitmap.Save(stream,ImageFormat.Bmp);
                stream.Position=0;
                using(var source=(IDisposable)Runtime("System.IO.WindowsRuntimeStreamExtensions")
                    .GetMethod("AsRandomAccessStream").Invoke(null,new object[]{stream})) {
                    var decoderType=Win("Graphics.Imaging.BitmapDecoder");
                    var decoder=Wait(decoderType.GetMethods().First(x=>x.Name=="CreateAsync"&&x.GetParameters().Length==1)
                        .Invoke(null,new object[]{source}),decoderType);
                    using(var image=(IDisposable)Wait(decoderType.GetMethod("GetSoftwareBitmapAsync",Type.EmptyTypes)
                        .Invoke(decoder,null),Win("Graphics.Imaging.SoftwareBitmap"))) {
                        var result=Wait(Win("Media.Ocr.OcrEngine").GetMethod("RecognizeAsync")
                            .Invoke(engine.Value,new object[]{image}),Win("Media.Ocr.OcrResult"));
                        foreach(var line in (IEnumerable)Prop(result,"Lines")) {
                            Box last=null;
                            foreach(var word in (IEnumerable)Prop(line,"Words")) {
                                var bounds=Prop(word,"BoundingRect");
                                int x=Convert.ToInt32(Prop(bounds,"X")), y=Convert.ToInt32(Prop(bounds,"Y"));
                                int w=Convert.ToInt32(Prop(bounds,"Width")), h=Convert.ToInt32(Prop(bounds,"Height"));
                                string s=(string)Prop(word,"Text");
                                if(last!=null && x-last.x-last.w < Math.Max(12,Math.Max(h,last.h)*.8) && x>=last.x) {
                                    last.w=x+w-last.x;
                                    last.h=Math.Max(last.y+last.h,y+h)-Math.Min(y,last.y);
                                    last.y=Math.Min(y,last.y);
                                    last.text+=s;
                                } else {last=new Box(s,x,y,w,h);words.Add(last);}
                            }
                        }
                    }
                }
            }
            return words;
        }
    }

    Vision(Bitmap source) {
        width=source.Width;height=source.Height;
        using(var image=new Bitmap(W,H,PixelFormat.Format32bppRgb)) {
            using(var g=Graphics.FromImage(image)) {
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(source,new Rectangle(0,0,W,H),new Rectangle(0,0,width,height),GraphicsUnit.Pixel);
            }
            var data=image.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            try {Marshal.Copy(data.Scan0,rgb,0,rgb.Length);} finally {image.UnlockBits(data);}
            if(!ReadShop()) {
                lines.AddRange(Ocr.Words(image));
                Classify();
            }
        }
    }
    int Pixel(int x,int y) {return x<0||x>=W||y<0||y>=H?0:rgb[y*W+x];}
    static int R(int c){return (c>>16)&255;}
    static int G(int c){return (c>>8)&255;}
    static int B(int c){return c&255;}
    static int Gray(int c){return (R(c)*3+G(c)*6+B(c))/10;}
    static int I(double d){return (int)Math.Round(d);}
    int X(int x){return I((double)x*width/W);}
    int Y(int y){return I((double)y*height/H);}
    static string Clean(string s){return Regex.Replace(s,@"[^\u3400-\u9fffA-Za-z0-9]","");}
    static string Resolve(string value, IEnumerable<string> options) {
        string s=Clean(value);
        List<string> possible=new List<string>();
        foreach(string candidate in options) {
            string n=Clean(candidate);
            if(n.Equals(s,StringComparison.OrdinalIgnoreCase)) return candidate;
            if(s.Length>=3 && s.Length==n.Length && s.Where((ch,i)=>ch!=n[i]).Count()==1)
                possible.Add(candidate);
        }
        return possible.Count==1?possible[0]:null;
    }
    int? Numeric(string pattern,int max) {
        foreach(var b in lines) {
            var match=Regex.Match(b.text,pattern,RegexOptions.IgnoreCase);
            int n;
            if(match.Success && int.TryParse(match.Groups[1].Value,out n) && n<=max) return n;
        }
        return null;
    }
    void Classify() {
        var text=String.Join("|",lines.Select(q=>q.text));
        bool opening=Regex.IsMatch(text,"确认本局|核心[明盟]约|附加[明盟]约|特训敌人|禁用干员|敌方领袖|对局详情");
        scene=opening?"opening":Regex.IsMatch(text,"商店|刷新|冻结|收起")?"shop":
            Regex.IsMatch(text,"回合|剩余可放置|准备就绪|休息一下|战斗中|整备区")?"board":"unknown";
        round=Numeric(@"(?:第|回合)[：:]?(\d{1,2})",20);
        level=Numeric(@"(?:调度中心|商店等级|终端等级|LEVEL|LV)\D{0,3}(\d)",6);
        money=Numeric(@"(?:资金|金币|持有金)[：:]?(\d{1,4})",9999);
        foreach(var line in lines) {
            var clean=Clean(line.text);
            if(line.x>1170 || clean.Contains("领袖")) {
                foreach(var b in db.bosses) if(clean.Contains(Clean(b))) boss=b;
                foreach(var t in db.enemies) if(clean.Contains(t)&&(clean.Contains("特训")||clean==t)) training.Add("特训敌人·"+t);
            }
            foreach(var m in db.maps) if(clean.Contains(Clean(m))) map=m;
            if(opening && line.cx<1340) {
                string pact=Resolve(line.text,db.covenants);
                if(pact!=null) {
                    int count=0;
                    int offset=I(line.h*3.45);
                    for(int dy=-25;dy<=25;dy+=3) for(int dx=-28;dx<=28;dx+=3) {
                        int c=Pixel(line.cx+dx,line.cy-offset+dy);
                        if(G(c)>110 && G(c)>R(c)+56 && B(c)>R(c)+30) count++;
                    }
                    pacts[pact]=count<13;
                }
            }
            if(opening && clean.StartsWith("禁用") && !clean.Contains("干员阵容"))
                foreach(var name in db.ops) if(clean.Substring(2)==name) banned.Add(name);
            if(!opening) {
                var name=Resolve(Regex.Replace(clean,"^(?:干员|装备|整备区|场上)",""),db.ops.Concat(db.gear));
                if(name==null || clean.Length<2)continue;
                if(line.y>800 && scene=="shop") {
                    cards.Add(new Box(name,Math.Max(0,line.x-38),Math.Max(0,line.y-210),210,255) {
                        kind=db.cost.ContainsKey(name)&&db.gear.Contains(name)?"equipment":"operator",
                        price=db.cost[name]});
                }
                else if(scene=="board" && db.ops.Contains(name)) units.Add(line);
            }
        }
        if(opening) ReadOpening();
        else if(scene=="board"||scene=="shop") ReadBoard();
        cards.Sort((a,b)=>a.x-b.x);
        for(int i=0;i<cards.Count;i++) cards[i].slot=i;
    }

    // Matching uses a small normalized color descriptor, ignoring the two
    // corners obscured by the prohibition and tier badges.
    class Portrait {
        public string name;
        public float[] features;
        public bool leader;
    }
    static readonly Lazy<List<Portrait>> pictures=new Lazy<List<Portrait>>(()=>
        Read<Dictionary<string,string[]>>("portraits").SelectMany(p=>p.Value.Select(v=>new Portrait{
            name=p.Key,leader=db.bosses.Contains(p.Key),features=Descriptor(Convert.FromBase64String(v))})).ToList());
    static float[] Descriptor(byte[] values) {
        var v=new List<float>();
        for(int y=1;y<15;y++) {
            var avg=new float[3];
            for(int x=1;x<15;x++)for(int c=0;c<3;c++)avg[c]+=values[(y*16+x)*3+c]*(.75f/14);
            for(int x=1;x<15;x++) {
                if((x<5&&y>=11)||(x>=11&&y<5))continue;
                int i=(y*16+x)*3;
                for(int c=0;c<3;c++)v.Add(values[i+c]-avg[c]);
            }
        }
        float mean=v.Average();
        var length=Math.Sqrt(v.Sum(x=>(x-mean)*(x-mean)))+.001;
        return v.Select(x=>(float)((x-mean)/length)).ToArray();
    }
    string PortraitName(int cx,int cy,double size,bool leader) {
        byte[] sample=new byte[768];
        for(int i=0;i<256;i++) {
            int red=0,green=0,blue=0;
            for(int j=0;j<16;j++){
                int c=Pixel(cx+I(((i%16+(j%4+.5)/4)/16-.5)*size),cy+I(((i/16+(j/4+.5)/4)/16-.5)*size));
                red+=R(c);green+=G(c);blue+=B(c);
            }
            sample[i*3]=(byte)(red/16);sample[i*3+1]=(byte)(green/16);sample[i*3+2]=(byte)(blue/16);
        }
        float[] features=Descriptor(sample);
        string found=null;
        float best=0,second=0;
        foreach(var icon in pictures.Value) {
            if(icon.leader!=leader)continue;
            float score=0;
            for(int i=0;i<features.Length;i++)score+=features[i]*icon.features[i];
            if(score>best) {
                if(found!=icon.name)second=best;
                best=score; found=icon.name;
            } else if(icon.name!=found&&score>second)second=score;
        }
        return best>(leader?.52:.58)&&best-second>.045?found:null;
    }
    void ReadOpening() {
        var headline=lines.FirstOrDefault(q=>q.text.Contains("敌方领袖")||q.text.Contains("假想敌"));
        double scale=headline!=null&&headline.x>1530&&headline.text.Contains("假想敌")?1.111:
            lines.Any(q=>q.text.Contains("核心盟约")&&q.x<110)?1.111:1;
        if(pacts.Count>=4 && pacts.Count<26) SupplementLabels(scale);
        if(boss=="") {
            foreach(double trial in new[]{scale,1.0,1.111,.944,.89}) {
                foreach(int y in new[]{524,510}) {
                    boss=PortraitName(I(960+459*trial),I(y*trial),116*trial,true)??"";
                    if(boss!="")break;
                }
                if(boss!="")break;
            }
        }
        // Scan the repeated red upper-right badge, allowing rows at any
        // vertical offset after scrolling through the prohibited operators.
        int max=0;
        List<Point> centers=new List<Point>();
        foreach(double u in new[]{1.0,1.111,.944,.89}) {
            var batch=new List<Point>();
            for(int i=0;i<7;i++){
                int x=I(960+(-570+i*136.5)*u),mark=x+I(46*u);
                int run=0;
                for(int y=125;y<985;y++) {
                    int hits=0;
                    for(int dx=-7;dx<=7;dx++) {
                        var c=Pixel(mark+dx,y);
                        if(R(c)>65&&R(c)>G(c)*1.7&&R(c)>B(c)*1.28&&B(c)>G(c)-10)hits++;
                    }
                    if(hits>=9)run++;
                    else {
                        if(run>=I(10*u)&&run<=I(58*u)&&y-run+112*u<1005)
                            batch.Add(new Point(x,y-run+I(58*u)));
                        run=0;
                    }
                }
            }
            if(batch.Count>max) {max=batch.Count;centers=batch;scale=u;}
        }
        foreach(var center in centers.OrderBy(p=>p.Y/40).ThenBy(p=>p.X).Take(48)) {
            var name=PortraitName(center.X,center.Y,116*scale,false);
            if(name!=null&&!banned.Contains(name)) banned.Add(name);
        }
    }
    void SupplementLabels(double u) {
        // Densely rendered icons can hide a word from full-image text detection.
        // Re-read only the name rows, with icons excluded and a 2x text scale.
        var centers=new[]{399,682,878};
        if(lines.Any(x=>x.text.Contains("核心盟约")&&x.cy>=222))u=1.111;
        foreach(int rowY in centers) {
            for(int k=0;k<10;k++) {
                int x=I(960+(-784.5+116.15*k)*u), y=I(rowY*u);
                if(y>=1040)continue;
                int bright=0,dull=0;
                for(int j=-25;j<=25;j+=3)for(int i=-28;i<=28;i+=3){
                    int c=Pixel(x+i,y-I(73*u)+j);
                    if(G(c)>110&&G(c)>R(c)+56&&B(c)>R(c)+30)bright++;
                    if(Gray(c)>110)dull++;
                }
                if(bright<13&&dull<8)continue;
                string name=Label(x-I(53*u),y,u,106,db.covenants,false);
                if(name!=null&&!pacts.ContainsKey(name)) {
                    pacts[name]=bright<13;
                    lines.Add(new Box(name,x-I(11*u*name.Length),y-I(11*u),I(22*u*name.Length),I(22*u)));
                }
            }
        }
        if(pacts.Count==26)return;
        using(var crop=new Bitmap(2330,240)) {
            using(var source=new Bitmap(W,H,PixelFormat.Format32bppRgb)){
                var b=source.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);
                try {Marshal.Copy(rgb,0,b.Scan0,rgb.Length);} finally {source.UnlockBits(b);}
                using(var g=Graphics.FromImage(crop)) {
                    g.Clear(Color.White);
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    for(int r=0;r<centers.Length;r++) {
                        int y=I(centers[r]*u);
                        if(y+18>H)continue;
                        var m=new ColorMatrix();
                        m.Matrix00=m.Matrix11=m.Matrix22=-3;
                        m.Matrix40=m.Matrix41=m.Matrix42=1.45f;
                        using(var attr=new ImageAttributes()) {
                            attr.SetColorMatrix(m);
                            g.DrawImage(source,new Rectangle(10,80*r+8,2310,64),I(960-842*u),y-I(16*u),I(1155*u),I(32*u),GraphicsUnit.Pixel,attr);
                        }
                    }
                }
            }
            foreach(var word in Ocr.Words(crop)){
                string name=Resolve(word.text,db.covenants);
                if(name==null||pacts.ContainsKey(name))continue;
                int row=Math.Min(2,word.cy/80);
                int x=I(960+((word.cx-10)/2.0-842)*u), y=I(centers[row]*u);
                int total=0;
                for(int j=-25;j<=25;j+=3)for(int i=-28;i<=28;i+=3){
                    int c=Pixel(x+i,y-I(73*u)+j);
                    if(G(c)>110&&G(c)>R(c)+56&&B(c)>R(c)+30)total++;
                }
                pacts[name]=total<13;
                lines.Add(new Box(name,x-word.w/4,y-I(11*u),I(word.w/2.0*u),I(22*u)));
            }
        }
    }
    sealed class Pattern {
        public string name;
        public bool[,] bits;
    }
    static int[] ReadPixels(Bitmap image) {
        int[] pixels=new int[image.Width*image.Height];
        var bits=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
        try {Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);} finally {image.UnlockBits(bits);}
        return pixels;
    }
    // Compare normalized strokes with local system fonts when OCR omits a
    // two-character label. No training screenshots are bundled in this model.
    static readonly Lazy<List<Pattern>> labels=new Lazy<List<Pattern>>(()=>{
        var templates=new List<Pattern>();
        using(var font=new Font("Microsoft YaHei",24,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var tile=new Bitmap(260,48))
        using(var g=Graphics.FromImage(tile)){
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            foreach(string name in db.covenants.Concat(db.ops).Concat(db.gear)) {
                if(!Regex.IsMatch(name,@"^[\u3400-\u9fff]{1,8}$"))continue;
                g.Clear(Color.Black);g.DrawString(name,font,Brushes.White,0,0);
                var raw=new bool[24*name.Length+12,48];
                var pixels=ReadPixels(tile);
                for(int x=0;x<raw.GetLength(0);x++)for(int y=0;y<48;y++)raw[x,y]=R(pixels[y*260+x])>100;
                var shape=Normalize(raw);
                if(shape!=null)templates.Add(new Pattern{name=name,bits=shape});
            }
        }
        return templates;
    });
    static bool[,] Normalize(bool[,] raw) {
        int minx=raw.GetLength(0),maxx=-1,miny=raw.GetLength(1),maxy=-1;
        for(int x=0;x<raw.GetLength(0);x++){
            if(maxx>=0&&x-maxx>6)break;
            for(int y=0;y<raw.GetLength(1);y++)if(raw[x,y]){
                minx=Math.Min(x,minx);maxx=x;miny=Math.Min(y,miny);maxy=Math.Max(y,maxy);
            }
        }
        int w=maxx-minx+1,h=maxy-miny+1;
        if(w<10||h<11)return null;
        int len=I((double)w/h);
        if(len<1||len>8)return null;
        int cols=len*16;
        var bits=new bool[cols,16];
        for(int x=0;x<cols;x++)for(int y=0;y<16;y++)bits[x,y]=raw[minx+(2*x+1)*w/(cols*2),miny+(2*y+1)*h/32];
        return bits;
    }
    string Label(int left,int cy,double scale,int cols,string[] options,bool dark) {
        int[,] tone=new int[cols,25];
        int[] hist=new int[256];
        for(int col=0;col<cols;col++)for(int row=0;row<25;row++){
            int value=Gray(Pixel(left+I(col*scale),cy+I((row-12)*scale)));
            if(dark)value=255-value;
            hist[value]++;tone[col,row]=value;
        }
        int sum=0,low=0,high=0;
        for(int i=0;i<256;i++) {
            sum+=hist[i];
            if(sum<cols*12)low=i;
            if(sum<cols*24.5)high=i;
        }
        if(high-low<28)return null;
        bool[,] raw=new bool[cols,25];
        for(int col=0;col<cols;col++)for(int row=0;row<25;row++)raw[col,row]=tone[col,row]>low+(high-low)*.43;
        var bits=Normalize(raw);
        if(bits==null)return null;
        int width=bits.GetLength(0);
        double best=1,second=1;
        string found=null;
        foreach(var item in labels.Value) {
            if(item.bits.GetLength(0)!=width||!options.Contains(item.name))continue;
            int cost=0;
            for(int col=0;col<width;col+=16) {
                int min=256;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
                    int misses=0;
                    for(int x=col+1;x<col+15;x++)for(int y=1;y<15;y++)if(bits[x,y]!=item.bits[x+dx,y+dy])misses++;
                    min=Math.Min(min,misses);
                }
                cost+=min;
            }
            double loss=cost*16.0/(196*width);
            if(loss<best){second=best;best=loss;found=item.name;}else if(loss<second)second=loss;
        }
        return best<.34&&second-best>.025?found:null;
    }

    // Gold currency emblem acts as the scale anchor. Both it and the shop
    // are attached to the lower-right corner, even when the HUD scale changes.
    bool Gold(int c){return R(c)>180 && G(c)>105 && G(c)<239 && B(c)<110 && R(c)>G(c)+28;}
    double HudScale() {
        int best=0;
        double selected=0;
        for(int t=15;t<=23;t++){
            double u=t/18.0;
            int score=0;
            for(int dy=-11;dy<=11;dy+=2) for(int dx=-12;dx<=12;dx+=2) {
                int color=Pixel(W-I((150-dx)*u),H-I((259-dy)*u));
                if(Gold(color)) score++;
            }
            for(int dy=-11;dy<=11;dy+=2)foreach(int dx in new[]{-22,-17,16,18}) {
                if(Gold(Pixel(W-I((150-dx)*u),H-I((259-dy)*u))))score-=3;
            }
            if(score>best){best=score;selected=u;}
        }
        return best>=29?selected:0;
    }
    // Price badges have a dark interior with a gold or grey hexagonal rim.
    int Badge(int cx,int cy,double u) {
        int total=0;
        foreach(int side in new[]{-1,1}) for(int i=-10;i<=10;i+=2) {
            int x=cx+I(i*u);
            int a=Pixel(x,cy+I(side*12*u));
            int peak=0;
            for(int d=15;d<=19;d++) {
                int b=Pixel(x,cy+I(side*d*u));
                peak=Math.Max(peak,R(b)+G(b));
            }
            if(peak>200 && peak-R(a)-G(a)>75) total++;
        }
        return total;
    }
    // Isolate the text band of each occupied shop card and send a single
    // contact sheet to Windows OCR. Artwork, shop animation and aliases on
    // other lines cannot shift one card's text into a different slot.
    List<string> CardNames(double u,bool terminal) {
        const int stride=100;
        var names=Enumerable.Repeat("",6).ToList();
        using(var page=new Bitmap(500,stride*6,PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(page))g.Clear(Color.White);
            for(int k=0;k<6;k++) {
                int left=W-I(((terminal?425:411)+218.5*k)*u);
                int y=H-I((terminal?47:59)*u);
                if(left<0)continue;
                int columns=terminal?157:142;
                int[,] data=new int[columns,26];
                var hist=new int[256];
                for(int r=0;r<26;r++)for(int j=0;j<columns;j++){
                    int c=Pixel(left+I(j*u),y+I((r-13)*u));
                    int value=Gray(c);
                    data[j,r]=value;
                    hist[value]++;
                }
                int low=0,med=0,high=0,sum=0;
                for(int i=0;i<256;i++) {
                    sum+=hist[i]; if(sum<columns*.85)low=i;
                    if(sum<columns*13)med=i;
                    if(sum<columns*25.15)high=i;
                }
                if(high-low<28)continue;
                bool dark=(med-low>high-med) && !terminal;
                int threshold=dark?I(low*.47+med*.53):I(high*.47+med*.53);
                using(var tile=new Bitmap(columns,26)){
                    for(int r=0;r<26;r++)for(int j=0;j<columns;j++){
                        bool inside=dark?data[j,r]<threshold:data[j,r]>threshold;
                        tile.SetPixel(j,r,inside?Color.Black:Color.White);
                    }
                    using(var g=Graphics.FromImage(page)){
                        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode=PixelOffsetMode.Half;
                        g.DrawImage(tile,12,k*stride+11,columns*3,78);
                    }
                }
            }
            foreach(var word in Ocr.Words(page).OrderBy(w=>w.x)){
                int k=word.cy/stride;
                if(k<6 && word.h>=12)names[k]+=word.text;
            }
        }
        return names;
    }
    static string ShopName(string s) {
        var cleaned=Clean(s);
        var all=db.ops.Concat(db.gear);
        var exact=Resolve(cleaned,all);
        if(exact!=null)return exact;
        var subset=all.Where(x=>x.Length>1&&cleaned.Contains(Clean(x))).OrderByDescending(x=>x.Length);
        return subset.FirstOrDefault();
    }
    bool ReadShop() {
        double u=HudScale();
        if(u==0)return false;
        int centered=0,right=0;
        for(int i=0;i<6;i++) {
            centered+=Badge(W-I((359+218.5*i)*u),H-I(253*u),u);
            right+=Badge(W-I((311+218.5*i)*u),H-I(259*u),u);
        }
        if(Math.Max(centered,right)<10)return false;
        bool terminal=centered>right;
        var names=CardNames(u,terminal);
        int count=0;
        for(int k=0;k<6;k++) {
            int cx=W-I((359+218.5*k)*u), left=cx-I(104*u);
            int priceX=W-I(((terminal?359:311)+218.5*k)*u);
            int priceY=H-I((terminal?253:259)*u);
            if(left<0)continue;
            string name=ShopName(names[k]);
            if(name==null && Badge(priceX,priceY,u)>=17) {
                int tx=W-I(((terminal?425:411)+218.5*k)*u);
                int ty=H-I((terminal?47:59)*u);
                var options=db.ops.Concat(db.gear).ToArray();
                name=Label(tx,ty,u,terminal?152:139,options,!terminal&&Gray(Pixel(tx+I(100*u),ty))>95);
            }
            if(names[k]!="")lines.Add(new Box(names[k],left+I(40*u),H-I((terminal?60:72)*u),I(150*u),I(26*u)));
            if(name!=null||Badge(priceX,priceY,u)>=17)count=k+1;
            if(name==null)continue;
            cards.Add(new Box(name,left,H-I((terminal?267:270)*u),I(208*u),I(255*u)) {
                kind=db.gear.Contains(name)?"equipment":"operator",slot=k,
                price=Digits(priceX,priceY,11,12,u,false)??db.cost[name]
            });
        }
        if(cards.Count==0)return false;
        scene="shop";
        count=Math.Max(4,count);
        if(count<6 && (Gray(Pixel(W-I((332+218.5*6)*u),H-I(171*u)))>75)
            && Badge(W-I((332+218.5*count)*u),H-I(252*u),u)<9 && Badge(W-I((332+218.5*count)*u),H-I(259*u),u)<9)
            count=6;
        cards.Reverse();
        foreach(var b in cards)b.slot=count-1-b.slot;
        ReadHud(u,terminal,count);
        ReadBoard();
        return true;
    }
    // Match bounded numeric fields against masks rendered from Windows fonts.
    sealed class Glyph {
        public int digit;
        public double aspect;
        public bool[] bits;
    }
    static Glyph Shape(bool[,] mask,int from,int to) {
        int top=mask.GetLength(1),bottom=-1;
        for(int x=from;x<=to;x++)for(int y=0;y<mask.GetLength(1);y++)if(mask[x,y]){
            top=Math.Min(top,y);bottom=Math.Max(bottom,y);
        }
        var shape=new Glyph{aspect=(double)(to-from+1)/(bottom-top+1),bits=new bool[180]};
        for(int i=0;i<180;i++)shape.bits[i]=mask[from+(2*(i%12)+1)*(to-from+1)/24,top+(2*(i/12)+1)*(bottom-top+1)/30];
        return shape;
    }
    static readonly Lazy<List<Glyph>> glyphs=new Lazy<List<Glyph>>(()=>{
        var result=new List<Glyph>();
        foreach(var family in new[]{"Arial","Microsoft YaHei","Segoe UI"})foreach(var style in new[]{FontStyle.Regular,FontStyle.Bold}){
            using(var font=new Font(family,32,style,GraphicsUnit.Pixel))
            using(var tile=new Bitmap(56,56))
            using(var g=Graphics.FromImage(tile)) {
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                for(int d=0;d<=9;d++){
                    g.Clear(Color.Black);g.DrawString(d.ToString(),font,Brushes.White,4,1);
                    bool[,] mask=new bool[56,56];
                    int a=56,b=-1;
                    var pixels=ReadPixels(tile);
                    for(int x=0;x<56;x++)for(int y=0;y<56;y++)if(R(pixels[y*56+x])>130){
                        mask[x,y]=true;a=Math.Min(a,x);b=Math.Max(b,x);
                    }
                    var glyph=Shape(mask,a,b);glyph.digit=d;result.Add(glyph);
                }
            }
        }
        return result;
    });
    int? Digits(int cx,int cy,int rx,int ry,double u,bool inverted) {
        int cols=rx*2+1,rows=ry*2+1;
        int[,] tone=new int[cols,rows];
        int min=255,max=0;
        for(int x=0;x<cols;x++)for(int y=0;y<rows;y++){
            int c=Pixel(cx+I((x-rx)*u),cy+I((y-ry)*u));
            int v=inverted?255-Gray(c):R(c);
            min=Math.Min(v,min);max=Math.Max(v,max);tone[x,y]=v;
        }
        if(max-min<65)return null;
        bool[,] marks=new bool[cols,rows];
        int? n=null;
        int start=-1;
        for(int x=0;x<=cols;x++){
            int fill=0;
            if(x<cols)for(int y=0;y<rows;y++)if(tone[x,y]>min+(max-min)*.51){marks[x,y]=true;fill++;}
            if(fill>=2) {
                if(start<0)start=x;
            } else if(start>=0) {
                if(x-start>=3) {
                    Glyph glyph=Shape(marks,start,x-1);
                    double best=1;int digit=-1;
                    foreach(var item in glyphs.Value){
                        int misses=0;
                        for(int i=0;i<180;i++)if(item.bits[i]!=glyph.bits[i])misses++;
                        double score=misses/180.0+.23*Math.Abs(item.aspect-glyph.aspect);
                        if(score<best){best=score;digit=item.digit;}
                    }
                    if(best>.29)return null;
                    n=n.GetValueOrDefault()*10+digit;
                }
                start=-1;
            }
        }
        return n;
    }
    void ReadHud(double u,bool terminal,int count){
        money=Digits(W-I(110*u),H-I(259*u),22,13,u,false);
        round=RoundAt(u);
        level=RomanLevel(u,count);
        if(level.HasValue && level.Value>0 && level.Value<6) {
            int center=W-I((333+218.5*count)*u);
            int y=H-I((terminal?252:259)*u);
            // The upgrade badge is shifted vertically on the Closure theme.
            // Require the rim and the same reading at two different crop sizes.
            foreach(int off in new[]{0,6}) {
                int cx=center+I((off==0?1:4)*u), by=y+I(off*u);
                if(Badge(cx,by,u)<18)continue;
                int? value=Digits(cx,by,14,10,u,false);
                if(value>0 && value<=40 && value==Digits(cx,by,10,11,u,false)) {
                    upgrade=value;
                    break;
                }
            }
        }
    }
    int? RoundAt(double u) {
        foreach(int off in new[]{191,194,212}) {
            int x=960-I(off*u),y=I(45*u);
            if(Gray(Pixel(x-I(16*u),y))<100||Gray(Pixel(x+I(16*u),y))<100)continue;
            int? n=Digits(x,y,16,10,u,true);
            if(n>0&&n<=20)return n;
        }
        return null;
    }
    int? RomanLevel(double u,int count) {
        for(int k=Math.Max(count,4);k<=6;k++){
            int cx=W-I((333+218.5*k)*u);
            if(cx<30)continue;
            foreach(int offset in new[]{156,170,178}) {
                int cy=H-I(offset*u);
                int min=255,max=0;
                for(int x=-36;x<=36;x++){
                    int c=Gray(Pixel(cx+I(x*u),cy));min=Math.Min(c,min);max=Math.Max(c,max);
                }
                if(max-min<72)continue;
                bool dark=Gray(Pixel(cx-I(34*u),cy))>145;
                Func<int,int,bool> ink=(x,y)=>(Gray(Pixel(cx+I(x*u),cy+I(y*u)))>(min+max)/2)!=dark;
                int bars=0,slanted=0,left=99,right=-99;
                for(int x=-36;x<=36;x++)if(ink(x,0)){
                    left=Math.Min(left,x);right=Math.Max(right,x);
                    if(!ink(x-1,0))bars++;
                    if(!ink(x,-9)||!ink(x,9))slanted++;
                }
                if(Math.Abs(left+right)>16||left<=-35||right>=35||bars==0||bars>4||right-left<6)continue;
                if(right-left<=22 && bars==1)return 1;
                if(right-left<=40&&slanted<=9)return bars;
                if(right-left<36)return 5;
                if(dark && ink(right-4,-8)) return 6;
                return ink(left+4,-9)&&ink(left+4,9)?4:6;
            }
        }
        return null;
    }
    void ReadBoard() {
        if(round==null)round=RoundAt(1)??RoundAt(1.111);
        if(money==null) {
            double u=HudScale();
            if(u>0) money=Digits(W-I(110*u),H-I(259*u),22,13,u,false);
        }
    }
    object Output(){
        return new {
            width,height,scene,round,money,level,upgrade,boss,map,enemies=training.ToArray(),
            covenants=pacts.Select(p=>new {name=p.Key,incomplete=p.Value}).ToArray(),
            banned=banned.Distinct().ToArray(),
            shop=cards.Select(b=>new {name=b.text,b.kind,b.slot,x=X(b.x),y=Y(b.y),w=X(b.w),h=Y(b.h),b.price}).ToArray(),
            units=units.Select(b=>new {name=b.text,x=X(b.x),y=Y(b.y),w=X(b.w),h=Y(b.h)}).ToArray(),
            lines=lines.Take(220).Select(b=>new {b.text,x=X(b.x),y=Y(b.y),w=X(b.w),h=Y(b.h)}).ToArray()
        };
    }
    public static object Run(string path) {
        if(!File.Exists(path))throw new FileNotFoundException("截图文件已不存在。");
        using(var file=File.OpenRead(path)) {
            if(file.Length==0||file.Length>48*1024*1024)throw new InvalidDataException("请选择 48 MB 以内的 PNG 或 JPEG 图片。");
            using(var image=new Bitmap(file)) {
                if((long)image.Width*image.Height>36000000||image.Width<320||image.Height<180)
                    throw new InvalidDataException("请使用游戏的完整截图，推荐 1920×1080。");
                return new Vision(image).Output();
            }
        }
    }
}
