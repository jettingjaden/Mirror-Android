using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;

class MirrorMcp {
 const string PipeName="MirrorStudio.Control.v8";
 static readonly JavaScriptSerializer json=new JavaScriptSerializer();
 static readonly object empty=new Dictionary<string,object>();
 static object Tool(string name,string description,object properties,string[] required){return new {name=name,description=description,inputSchema=new {type="object",properties=properties,required=required}};}
 static object Tools(){return new {
   tools=new object[]{
     Tool("mirror_status","查询映窗状态和当前投屏设备",empty,new string[0]),
     Tool("mirror_devices","扫描本机已连接的 Android 设备",empty,new string[0]),
     Tool("mirror_connect","通过已建立的无线调试或 VPN IPv4 地址连接手机",new {host=new {type="string",description="手机的 IPv4 地址和 ADB 连接端口，例如 192.168.1.20:38451"}},new[]{"host"}),
     Tool("mirror_start","启动所选 Android 设备的投屏",new {device=new {type="string",description="可选的设备序列号；不填时使用映窗已选择的设备"}},new string[0]),
     Tool("mirror_stop","停止当前投屏",empty,new string[0]),
     Tool("mirror_screenshot","保存当前手机的截图到图片目录",empty,new string[0])
   }
 };}
 static Dictionary<string,object> Dict(object value){return value as Dictionary<string,object>??new Dictionary<string,object>();}
 static string Get(Dictionary<string,object> d,string key){return d.ContainsKey(key)&&d[key]!=null?Convert.ToString(d[key]):"";}
 static object Bridge(string cmd,Dictionary<string,object> args){
   try{
     using(var pipe=new NamedPipeClientStream(".",PipeName,PipeDirection.InOut)){
       pipe.Connect(2000);
       using(var reader=new StreamReader(pipe,Encoding.UTF8,false,4096,true))
       using(var writer=new StreamWriter(pipe,new UTF8Encoding(false),4096,true){AutoFlush=true}){
         var msg=new Dictionary<string,object>(args);msg["cmd"]=cmd;writer.WriteLine(json.Serialize(msg));
         string line=reader.ReadLine();if(line==null)throw new Exception("映窗控制通道已关闭。");
         return json.Deserialize<Dictionary<string,object>>(line);
       }
     }
   }catch(TimeoutException){return new Dictionary<string,object>{{"ok",false},{"error","映窗尚未运行。请先打开 Mirror.exe。"}};}
   catch(Exception ex){return new Dictionary<string,object>{{"ok",false},{"error",ex.Message}};}
 }
 static object Call(string name,Dictionary<string,object> args){
   string cmd=name=="mirror_status"?"status":name=="mirror_devices"?"scan":name=="mirror_connect"?"connect":name=="mirror_start"?"start":name=="mirror_stop"?"stop":name=="mirror_screenshot"?"screenshot":null;
   if(cmd==null)return new {content=new[]{new {type="text",text="未知工具："+name}},isError=true};
   var result=Dict(Bridge(cmd,args));
   bool ok=result.ContainsKey("ok")&&Convert.ToBoolean(result["ok"]);
   string text=ok?json.Serialize(result.ContainsKey("data")?result["data"]:null):Get(result,"error");
   return new {content=new[]{new {type="text",text=text}},isError=!ok};
 }
 static object Process(Dictionary<string,object> msg){
   string method=Get(msg,"method");var p=Dict(msg.ContainsKey("params")?msg["params"]:null);
   if(method=="initialize")return new {protocolVersion="2025-06-18",capabilities=new {tools=empty},serverInfo=new {name="mirror",version="1.0.0"}};
   if(method=="ping")return empty;
   if(method=="tools/list")return Tools();
   if(method=="tools/call")return Call(Get(p,"name"),Dict(p.ContainsKey("arguments")?p["arguments"]:null));
   if(method=="server/discover")return new {protocolVersion="2025-06-18",capabilities=new {tools=empty},serverInfo=new {name="mirror",version="1.0.0"}};
   throw new Exception("未知 MCP 方法："+method);
 }
 static void Main(){
   Console.InputEncoding=new UTF8Encoding(false);Console.OutputEncoding=new UTF8Encoding(false);
   string line;while((line=Console.ReadLine())!=null){
     try{
       var msg=json.Deserialize<Dictionary<string,object>>(line);if(!msg.ContainsKey("id"))continue;
       object id=msg["id"],result=Process(msg);
       Console.WriteLine(json.Serialize(new {jsonrpc="2.0",id=id,result=result}));
     }catch(Exception ex){
       try{var msg=json.Deserialize<Dictionary<string,object>>(line);if(msg.ContainsKey("id"))Console.WriteLine(json.Serialize(new {jsonrpc="2.0",id=msg["id"],error=new {code=-32603,message=ex.Message}}));}catch{}
     }
   }
 }
}
