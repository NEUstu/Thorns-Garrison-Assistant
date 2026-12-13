using System;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
class LayerTest {
    static int Main(){
        var json=new JavaScriptSerializer();
        int errors=0;
        foreach(var file in Directory.GetFiles("tests","Vision-*.png"))using(var frame=new Bitmap(file)){
            var values=LayerReader.Identify(frame);
            Console.WriteLine(file+" "+json.Serialize(values));
            if(file.Contains("-field-")||file.Contains("-prep-"))foreach(int h in new[]{720,900,1440})using(var scaled=new Bitmap(frame,h*16/9,h)){
                var changed=LayerReader.Identify(scaled);
                Console.WriteLine(h+" "+json.Serialize(changed));
                if(values.Count!=changed.Count)errors++;
                foreach(var pair in changed) if(!values.ContainsKey(pair.Key)||pair.Value!=values[pair.Key])errors++;
            }
            if(file.Contains("-field-")) {
                if(values.Count!=6||values["坚守"]!=10||values["助力"]!=5||values["不屈"]!=4||values["伊比利亚"]!=0||values["迅捷"]!=0||values["聚合"]!=0)errors++;
            } else if(file.Contains("-prep-")) {
                if(values.Count!=5||values["灵巧"]!=17||values["奇迹"]!=12||values["不屈"]!=0||values["乌萨斯"]!=0||values["聚合"]!=0)errors++;
            } else if(values.Count>0)errors++;
        }
        return errors;
    }
}
