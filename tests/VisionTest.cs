using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Diagnostics;
using System.Web.Script.Serialization;
class VisionTest {
    static Dictionary<string,string> cases=new Dictionary<string,string> {
        {"Vision-shop-frontier-tier4-gray-glow.png","0,4,-,0,伊比利亚骨刺刀 卡涅利安 极光 艾雅法拉 瑕光 云迹,12"},
        {"Vision-shop-terminal-tier2-duplicates.png","2,2,-,0,源石溶剂 地灵 陨星 褐果 地灵,8"},
        {"Vision-shop-terminal-ui100-2000x1125.png","4,1,1,0,随身身份牌 深靛 陨星 慕斯,5"},
        {"Vision-shop-tier6-frozen.png","0,6,-,2,奥斯塔 拉普兰德 斥罪 鸿雪,-"},
        {"Vision-shop-ui100-2000x1125.png","4,1,1,0,盟约之币 深靛 深靛 深靛,5"},
        {"Vision-shop-ursus-ui100-2000x1125.png","4,1,1,0,虹彩活血饮料 灰喉 陨星 慕斯,5"},
        {"Vision-field-411-m06-duplicates.png","6,3,7,0,歌利亚头盔 夏栎 空弦 凯瑟琳 摆渡人,9"}
    };
    class Named {public string name{get;set;} public bool incomplete{get;set;} public int slot{get;set;} public int x{get;set;} public int w{get;set;}}
    class Reading {
        public int width{get;set;}
        public int? round{get;set;}
        public int? level{get;set;}
        public int? upgrade{get;set;}
        public int? money{get;set;}
        public string scene{get;set;}
        public string boss{get;set;}
        public string[] banned{get;set;}
        public string[] enemies{get;set;}
        public Named[] shop{get;set;}
        public Named[] covenants{get;set;}
    }
    static void Require(bool condition,string note) {
        if(!condition)throw new Exception("Mismatch: "+note);
    }
    static void Check(string path, bool synthetic) {
        var clock=Stopwatch.StartNew();
        var serializer=new JavaScriptSerializer();
        var output=serializer.Serialize(Vision.Run(path));
        var r=serializer.Deserialize<Reading>(output);
        var name=Path.GetFileName(path);
        Console.WriteLine("{0} {1}ms {2}, {3} cards, r={4} m={5} l={6} up={7}",name,clock.ElapsedMilliseconds,r.scene,r.shop.Length,r.round,r.money,r.level,r.upgrade);
        if(synthetic){
            Require(r.scene=="shop"&&r.round==7&&r.money==23&&r.level==3&&r.shop.Select(x=>x.name).SequenceEqual(new[]{"逻各斯","地灵","源石溶剂"}),output);
        }else if(cases.ContainsKey(name)){
            string[] e=cases[name].Split(',');
            Require(r.scene=="shop"&&r.money==int.Parse(e[0])&&r.level==int.Parse(e[1])&&(e[2]=="-"?r.round==null:r.round==int.Parse(e[2])),output);
            Require(String.Join(" ",r.shop.Select(x=>x.name))==e[4],output);
            Require(e[5]=="-"?r.upgrade==null:r.upgrade==int.Parse(e[5]),output);
            int slot=int.Parse(e[3]);
            foreach(var x in r.shop) Require(x.slot==slot++&&x.x>=0&&x.w>0&&x.x+x.w<=r.width,output);
        }else if(name=="opening.png"||name=="Vision-info-420-85.png"){
            Require(r.covenants.Length==26&&r.covenants.Count(c=>c.incomplete)==10&&r.boss=="假想敌：鳍"&&r.enemies.Length==3,output);
        }else if(name=="Vision-user-ban-4-1920x1080.png"){
            var roster="真言 佩佩 鸿雪 森蚺 异客 至简 泡泡 莎草 艾丝黛尔 锏 圣聆初雪 凛御银灰 灵知 极光 耶拉 初雪 雪猎 角峰".Split(' ');
            Require(r.banned.OrderBy(n=>n).SequenceEqual(roster.OrderBy(n=>n)),output);
        }else if(name=="Vision-user-ban-1-1920x1080.png"){
            Require(r.covenants.Length==18&&r.covenants.Count(c=>c.incomplete)==2&&r.boss=="假想敌：铳",output);
        }else if(name=="Vision-prep-ready-1920x1080.png"){
            Require(r.scene=="board"&&r.money==0&&r.round==7,output);
        }
    }
    static void Synthetic(){
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".png");
        try {
            using(var pic=new Bitmap(1920,1080))
            using(var g=Graphics.FromImage(pic))
            using(var font=new Font("Microsoft YaHei",32,GraphicsUnit.Pixel)){
                g.Clear(Color.FromArgb(25,28,32));
                g.DrawString("商店",font,Brushes.White,90,140);
                g.DrawString("回合7",font,Brushes.White,340,140);
                g.DrawString("资金23",font,Brushes.White,690,140);
                g.DrawString("商店等级3",font,Brushes.White,1180,140);
                for(int i=0;i<3;i++)g.DrawString(new[]{"干员：逻各斯","干员：地灵","装备：源石溶剂"}[i],font,Brushes.White,320+480*i,940);
                pic.Save(path,ImageFormat.Png);
            }
            Check(path,true);
        } finally {File.Delete(path);}
    }
    public static int Main(string[] args){
        if(args.Length==0)return 1;
        if(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')).Name=="Thorns"){
            var setup=new AppDomainSetup{ApplicationBase=Path.GetFullPath("Thorns"),PrivateBinPath="tests"};
            return AppDomain.CreateDomain("Runner",null,setup).ExecuteAssembly(typeof(VisionTest).Assembly.Location,args);
        }
        try {
            foreach(var path in args) if(path=="--synthetic") Synthetic(); else Check(path,false);
            return 0;
        } catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
