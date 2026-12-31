using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

class Video { public int size {get;set;} public int fps {get;set;} public int bitrate {get;set;} public int videoBuffer {get;set;} public int audioBuffer {get;set;} public Video(){size=1920;fps=60;bitrate=8;videoBuffer=0;audioBuffer=50;} }
class Settings { public int quality {get;set;} public string audio {get;set;} public int input {get;set;} public bool screenOff {get;set;} public bool top {get;set;} public Video video {get;set;} public Settings(){quality=1;audio="computer";input=0;video=new Video();} }
class Theme { public string accent {get;set;} public int dim {get;set;} public Theme(){accent="blue";dim=56;} }
class Config { public Settings settings {get;set;} public Theme theme {get;set;} public string wallpaperPath {get;set;} public string wallpaperName {get;set;} }
class Phone { public string id {get;set;} public string name {get;set;} }

class MirrorWeb : Form {
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string engine=Path.Combine(root,"engine");
 static readonly string dataDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MirrorStudio");
 static readonly string wallpaperDir=Path.Combine(dataDir,"Wallpapers");
 const string PipeName="MirrorStudio.Control.v8";
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 readonly WebView2 view=new WebView2();
 readonly System.Windows.Forms.Timer scanTimer=new System.Windows.Forms.Timer{Interval=5000};
 readonly List<Phone> phones=new List<Phone>();
 Settings settings=new Settings(); Theme theme=new Theme();
 string selected="",message="正在查找设备…",wallpaperPath="",wallpaperName="";
 Process live; bool scanning,closing,pipeReady,webReady,pseudoMax;
 Rectangle restoreBounds;
 Point dragStartLocation;
 MirrorWeb(){
   Text="映窗  ·  Android 投屏工作台";FormBorderStyle=FormBorderStyle.None;Padding=new Padding(6);MinimumSize=new Size(1020,660);Size=new Size(1180,800);
   StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(7,37,73);
   try{Icon=new Icon(Path.Combine(root,"Mirror.ico"));}catch{}
   Directory.CreateDirectory(dataDir);Directory.CreateDirectory(wallpaperDir);LoadConfig();
   view.Dock=DockStyle.Fill;Controls.Add(view);
   Shown+=async (s,e)=>{await InitWeb();};
   scanTimer.Tick+=async (s,e)=>{if(!closing&&!scanning&&live==null)await Scan();};
   FormClosing+=(s,e)=>{closing=true;scanTimer.Stop();StopLive();};
 }
 protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ClassStyle|=0x20000;return cp;}}
 protected override void WndProc(ref Message m){
   if(m.Msg==0x84&&!pseudoMax&&WindowState==FormWindowState.Normal){
     base.WndProc(ref m);
     long point=m.LParam.ToInt64();int x=(short)(point&0xffff)-Left,y=(short)((point>>16)&0xffff)-Top;
     int g=8;bool left=x<g,right=x>=Width-g,top=y<g,bottom=y>=Height-g;
     if(left&&top)m.Result=(IntPtr)13;else if(right&&top)m.Result=(IntPtr)14;
     else if(left&&bottom)m.Result=(IntPtr)16;else if(right&&bottom)m.Result=(IntPtr)17;
     else if(left)m.Result=(IntPtr)10;else if(right)m.Result=(IntPtr)11;
     else if(top)m.Result=(IntPtr)12;else if(bottom)m.Result=(IntPtr)15;
     return;
   }
   base.WndProc(ref m);
 }
 void ToggleWindowMax(){
   if(!pseudoMax){restoreBounds=Bounds;Bounds=Screen.FromControl(this).WorkingArea;pseudoMax=true;Padding=Padding.Empty;}
   else{pseudoMax=false;Bounds=restoreBounds;Padding=new Padding(6);}
   PushWindowState();
 }
 void PushWindowState(){if(webReady&&view.CoreWebView2!=null)view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {@event="windowState",maximized=pseudoMax}));}
 async Task InitWeb(){
   try{
     var environment=await CoreWebView2Environment.CreateAsync(null,Path.Combine(dataDir,"WebView2"));
     await view.EnsureCoreWebView2Async(environment);
     var core=view.CoreWebView2;
     core.Settings.AreDevToolsEnabled=false;
     core.Settings.AreDefaultContextMenusEnabled=false;
     core.SetVirtualHostNameToFolderMapping("mirror.app",Path.Combine(root,"web"),CoreWebView2HostResourceAccessKind.Allow);
     core.SetVirtualHostNameToFolderMapping("mirror-wallpaper.local",wallpaperDir,CoreWebView2HostResourceAccessKind.Allow);
     core.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith("https://mirror.app/",StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
     core.WebMessageReceived+=async (s,e)=>{
       int id=0;
       try{
         var msg=json.Deserialize<Dictionary<string,object>>(e.TryGetWebMessageAsString());
         id=Convert.ToInt32(msg["id"]);string cmd=Convert.ToString(msg["cmd"]);
         object result=await HandleCommand(cmd,msg);
         Reply(id,true,result,null);
       }catch(Exception ex){Reply(id,false,null,ex.Message);}
     };
     core.NavigationCompleted+=(s,e)=>{webReady=e.IsSuccess;if(webReady)PushState();};
     StartPipe();
     view.Source=new Uri("https://mirror.app/index.html");
     scanTimer.Start();
   }catch(Exception ex){MessageBox.Show("界面启动失败："+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Error);}
 }
 void Reply(int id,bool ok,object data,string error){if(view.CoreWebView2==null)return;view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new {id=id,ok=ok,data=data,error=error}));}
 void PushState(){if(!webReady||view.CoreWebView2==null||closing)return;view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new { @event="status",data=Snapshot()}));}
 void Toast(string text){if(!webReady||closing)return;view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new { @event="toast",message=text}));}
 object Snapshot(){return new {devices=phones.ToArray(),selected=selected,running=live!=null&&!live.HasExited,message=message,settings=settings,theme=theme,wallpaper=WallpaperInfo(),mcpReady=pipeReady&&File.Exists(Path.Combine(root,"MirrorMcp.exe")),mcpConfig=McpConfig()};}
 object WallpaperInfo(){if(String.IsNullOrEmpty(wallpaperPath)||!File.Exists(wallpaperPath))return null;return new {url="https://mirror-wallpaper.local/"+Uri.EscapeDataString(Path.GetFileName(wallpaperPath)),name=wallpaperName,type=Path.GetExtension(wallpaperPath).Equals(".gif",StringComparison.OrdinalIgnoreCase)?"gif":"video"};}
 string McpConfig(){return "[mcp_servers.mirror]\r\ncommand = \""+Path.Combine(root,"MirrorMcp.exe").Replace("\\","\\\\")+"\"\r\n";}
 void LoadConfig(){try{var path=Path.Combine(dataDir,"settings.json");if(!File.Exists(path))return;var c=json.Deserialize<Config>(File.ReadAllText(path,Encoding.UTF8));if(c.settings!=null)settings=c.settings;if(c.theme!=null)theme=c.theme;wallpaperPath=c.wallpaperPath??"";wallpaperName=c.wallpaperName??"";}catch{}}
 void SaveConfig(){try{File.WriteAllText(Path.Combine(dataDir,"settings.json"),json.Serialize(new Config{settings=settings,theme=theme,wallpaperPath=wallpaperPath,wallpaperName=wallpaperName}),Encoding.UTF8);}catch{}}
 static string GetString(Dictionary<string,object> msg,string key){return msg.ContainsKey(key)&&msg[key]!=null?Convert.ToString(msg[key]):"";}
 T GetObject<T>(Dictionary<string,object> msg,string key){if(!msg.ContainsKey(key))throw new Exception("缺少参数："+key);return json.Deserialize<T>(json.Serialize(msg[key]));}
 static bool Address(string s){IPAddress ip;int port;var a=s.Split(':');return Regex.IsMatch(s,@"^\d{1,3}(\.\d{1,3}){3}:\d{1,5}$")&&IPAddress.TryParse(a[0],out ip)&&int.TryParse(a[1],out port)&&port>0&&port<=65535;}
 static Process NewProcess(string name,string args){
   var si=new ProcessStartInfo(Path.Combine(engine,name+".exe"),args){WorkingDirectory=engine,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,RedirectStandardInput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   si.EnvironmentVariables["ADB"]=Path.Combine(engine,"adb.exe");
   return new Process{StartInfo=si};
 }
 static async Task<string> Adb(string args,string pin=null){
   using(var p=NewProcess("adb",args)){
     p.Start();var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();
     if(pin!=null)p.StandardInput.WriteLine(pin);p.StandardInput.Close();
     if(!await Task.Run(()=>p.WaitForExit(16000))){p.Kill();throw new Exception("等待超时，请检查连接或 VPN 网络。");}
     return (await o+"\n"+await e).Trim();
   }
 }
 static Phone[] Parse(string raw){
   return Regex.Matches(raw,@"(?m)^([a-zA-Z0-9_.:\-\[\]]+)\s+device\b(.*)$").Cast<Match>().Select(m=>{
     string model=Regex.Match(m.Groups[2].Value,@"model:(\S+)").Groups[1].Value;
     return new Phone{id=m.Groups[1].Value,name=model==""?"Android":model.Replace('_',' ')};
   }).ToArray();
 }
 async Task Scan(){
   if(scanning||closing)return;scanning=true;
   try{var raw=await Adb("devices -l");phones.Clear();phones.AddRange(Parse(raw));if(!phones.Any(x=>x.id==selected))selected=phones.Count>0?phones[0].id:"";
     message=phones.Count>0?"已就绪 · 选择设备后开始投屏":raw.Contains("unauthorized")?"请解锁手机并允许 USB 调试。":raw.Contains("offline")?"设备离线，请重新连接。":"未检测到手机，请连接数据线或使用无线 / VPN 连接。";
   }catch(Exception ex){message=ex.Message;}finally{scanning=false;PushState();}
 }
 static Video Profile(Settings s){if(s.quality==3&&s.video!=null)return s.video;if(s.quality==0)return new Video{size=1280,fps=30,bitrate=4,videoBuffer=0,audioBuffer=50};if(s.quality==2)return new Video{size=0,fps=60,bitrate=16,videoBuffer=0,audioBuffer=50};return new Video();}
 static string Args(string id,Settings s){
   var v=Profile(s);string[] inputs={"--keyboard=uhid --mouse=sdk","--keyboard=uhid --mouse=uhid","--keyboard=sdk --mouse=sdk","--no-control"};
   var a=new StringBuilder("--pause-on-exit=false --serial="+id+" --window-title=Mirror");
   if(v.size>0)a.Append(" --max-size=").Append(v.size);if(v.fps>0)a.Append(" --max-fps=").Append(v.fps);
   a.Append(" --video-bit-rate=").Append(v.bitrate).Append("M --video-buffer=").Append(v.videoBuffer);
   a.Append(" ").Append(inputs[s.input]);
   if(s.audio=="phone")a.Append(" --no-audio");else if(s.audio=="both")a.Append(" --audio-source=playback --audio-dup");else a.Append(" --audio-source=output");
   if(s.audio!="phone")a.Append(" --audio-buffer=").Append(v.audioBuffer);
   if(s.screenOff&&s.input!=3)a.Append(" --turn-screen-off --keep-active");if(s.top)a.Append(" --always-on-top");
   return a.ToString();
 }
 static void Validate(Settings s){
   if(s==null||s.quality<0||s.quality>3||s.input<0||s.input>3||!new[]{"computer","phone","both"}.Contains(s.audio))throw new Exception("投屏设置无效。");
   var v=Profile(s);
   if(!new[]{0,1280,1920}.Contains(v.size)||!new[]{0,30,60,90,120}.Contains(v.fps)||!new[]{4,8,16,24}.Contains(v.bitrate)||!new[]{0,100,200}.Contains(v.videoBuffer)||!new[]{50,100,200}.Contains(v.audioBuffer))throw new Exception("高级画面参数无效。");
 }
 void StartLive(){
   if(live!=null&&!live.HasExited)throw new Exception("投屏已经在运行。");
   var p=NewProcess("scrcpy",Args(selected,settings));
   p.Start();p.StandardInput.Close();live=p;message="正在运行投屏程序。";PushState();
   var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
   Task.Run(async()=>{
     try{
       await Task.Run(()=>p.WaitForExit());
       string log=(await output+"\n"+await error).Trim();
       if(!closing&&IsHandleCreated)BeginInvoke(new Action(()=>{
         if(live==p){live=null;message=p.ExitCode==0?"投屏已结束。":"投屏异常结束，请检查设备连接。";PushState();if(p.ExitCode!=0)Toast(log.Length>0?log.Substring(Math.Max(0,log.Length-260)):"投屏异常结束。");}
       }));
     }catch{}finally{p.Dispose();}
   });
 }
 void StopLive(){try{if(live!=null&&!live.HasExited&&!live.CloseMainWindow())live.Kill();}catch{}live=null;message="投屏已停止。";PushState();}
 static string RecentPath(){return Path.Combine(dataDir,"recent-connections.txt");}
 static string FavoritesPath(){return Path.Combine(dataDir,"favorite-connections.txt");}
 static string[] ReadAddresses(string path){try{return File.Exists(path)?File.ReadAllLines(path,Encoding.UTF8).Select(x=>x.Trim()).Where(Address).Distinct().Take(12).ToArray():new string[0];}catch{return new string[0];}}
 static void SaveRecent(string host){try{File.WriteAllLines(RecentPath(),(new[]{host}).Concat(ReadAddresses(RecentPath()).Where(x=>x!=host)).Take(12).ToArray(),Encoding.UTF8);}catch{}}
 object History(){var fav=ReadAddresses(FavoritesPath());return ReadAddresses(RecentPath()).Select(x=>new {host=x,favorite=fav.Contains(x)}).ToArray();}
 void Favorite(string host){if(!Address(host))throw new Exception("地址无效。");var fav=ReadAddresses(FavoritesPath());File.WriteAllLines(FavoritesPath(),fav.Contains(host)?fav.Where(x=>x!=host).ToArray():(new[]{host}).Concat(fav).Take(12).ToArray(),Encoding.UTF8);}
 async Task<string> Screenshot(){
   if(String.IsNullOrEmpty(selected))throw new Exception("请先连接并选择手机。");
   string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Mirror");
   Directory.CreateDirectory(dir);string path=Path.Combine(dir,"Mirror-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png");
   using(var p=NewProcess("adb","-s "+selected+" exec-out screencap -p")){
     p.Start();p.StandardInput.Close();var err=p.StandardError.ReadToEndAsync();
     using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))await p.StandardOutput.BaseStream.CopyToAsync(file);
     if(!await Task.Run(()=>p.WaitForExit(16000))){p.Kill();throw new Exception("截图超时。");}
     if(p.ExitCode!=0){try{File.Delete(path);}catch{}throw new Exception((await err).Trim());}
   }
   return path;
 }
 async Task<object> HandleCommand(string cmd,Dictionary<string,object> msg){
   switch(cmd){
     case "windowMinimize":WindowState=FormWindowState.Minimized;return true;
     case "windowToggleMax":ToggleWindowMax();return true;
     case "windowClose":Close();return true;
     case "windowDragStart":dragStartLocation=Location;return true;
     case "windowMove":{if(!pseudoMax){int dx=Convert.ToInt32(msg["dx"]),dy=Convert.ToInt32(msg["dy"]);if(Math.Abs(dx)<5000&&Math.Abs(dy)<5000)Location=new Point(dragStartLocation.X+dx,dragStartLocation.Y+dy);}return true;}
     case "init":await Scan();return Snapshot();
     case "scan":await Scan();return Snapshot();
     case "select":{
       var id=GetString(msg,"device");if(id!=""&&!phones.Any(x=>x.id==id))throw new Exception("设备不在当前列表中。");
       selected=id;PushState();return Snapshot();
     }
     case "settings":{
       var next=GetObject<Settings>(msg,"settings");Validate(next);settings=next;SaveConfig();PushState();return Snapshot();
     }
     case "start":{
       string id=GetString(msg,"device");if(id!=""&&!phones.Any(x=>x.id==id))throw new Exception("设备尚未连接。");
       if(id!="")selected=id;
       if(!phones.Any(x=>x.id==selected))throw new Exception("请先连接并选择手机。");
       Validate(settings);
       if(settings.audio=="both"){
         string version=await Adb("-s "+selected+" shell getprop ro.build.version.sdk");
         var m=Regex.Match(version,@"(?m)^\s*(\d+)\s*$");int sdk;
         if(m.Success&&Int32.TryParse(m.Groups[1].Value,out sdk)&&sdk<33)throw new Exception("双端声音播放需要 Android 13 或更新版本。");
       }
       StartLive();return Snapshot();
     }
     case "stop":StopLive();return Snapshot();
     case "pair":{
       var host=GetString(msg,"host");var code=GetString(msg,"code");
       if(!Address(host)||!Regex.IsMatch(code,@"^\d{6}$"))throw new Exception("请检查 IPv4 地址、端口和六位配对码。");
       return new {message=await Adb("pair "+host,code)};
     }
     case "connect":{
       var host=GetString(msg,"host");if(!Address(host))throw new Exception("请输入有效的 IPv4 地址和端口。");
       string result=await Adb("connect "+host);bool connected=Regex.IsMatch(result,@"(?m)^(already )?connected to");
       if(connected){SaveRecent(host);await Scan();}
       return new {message=result,connected=connected};
     }
     case "openCompanion":{
       var raw=GetString(msg,"url");Uri uri;
       if(!Uri.TryCreate(raw,UriKind.Absolute,out uri)||uri.Scheme!="http"||uri.Port!=8848||uri.AbsolutePath!="/"||!Regex.IsMatch(uri.Query,@"^\?key=[0-9a-f]{32}$"))throw new Exception("请粘贴手机端显示的完整连接地址。");
       Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});return true;
     }
     case "history":return History();
     case "favorite":Favorite(GetString(msg,"host"));return History();
     case "diagnostics":{
       var raw=await Adb("devices -l");var list=Parse(raw);
       var report="检测到 "+list.Length+" 台设备\n\n"+raw;
       if(raw.Contains("unauthorized"))report+="\n\n建议：解锁手机并允许 USB 调试授权。";
       else if(raw.Contains("offline"))report+="\n\n建议：重新插拔数据线或重启无线调试。";
       else if(list.Length==0)report+="\n\n建议：检查数据线、USB 驱动、VPN 地址与端口。";
       return new {report=report};
     }
     case "wallpaperImport":{
       using(var dialog=new OpenFileDialog{Title="导入动态壁纸",Filter="视频或 GIF|*.mp4;*.webm;*.gif|MP4 视频|*.mp4|WebM 视频|*.webm|GIF 动图|*.gif",CheckFileExists=true}){
         if(dialog.ShowDialog(this)!=DialogResult.OK)return null;
         string source=dialog.FileName,ext=Path.GetExtension(source).ToLowerInvariant();
         if(!new[]{".mp4",".webm",".gif"}.Contains(ext))throw new Exception("不支持的壁纸格式。");
         string dest=Path.Combine(wallpaperDir,"wallpaper-"+Guid.NewGuid().ToString("N")+ext);
         await Task.Run(()=>File.Copy(source,dest));
         wallpaperPath=dest;wallpaperName=Path.GetFileName(source);SaveConfig();PushState();return WallpaperInfo();
       }
     }
     case "wallpaperClear":wallpaperPath="";wallpaperName="";SaveConfig();PushState();return true;
     case "theme":{
       var next=GetObject<Theme>(msg,"theme");if(!new[]{"blue","cyan","violet","coral"}.Contains(next.accent)||next.dim<25||next.dim>85)throw new Exception("主题设置无效。");
       theme=next;SaveConfig();PushState();return true;
     }
     case "mcpStatus":return new {ready=pipeReady&&File.Exists(Path.Combine(root,"MirrorMcp.exe")),config=McpConfig()};
     case "status":return Snapshot();
     case "screenshot":return new {path=await Screenshot()};
     default:throw new Exception("未知操作："+cmd);
   }
 }
 void StartPipe(){
   var thread=new Thread(()=>{
     while(!closing){
       try{
         var security=new PipeSecurity();
         security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
         using(var pipe=new NamedPipeServerStream(PipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.None,0,0,security)){
           pipeReady=true;pipe.WaitForConnection();
           using(var reader=new StreamReader(pipe,Encoding.UTF8,false,4096,true))
           using(var writer=new StreamWriter(pipe,new UTF8Encoding(false),4096,true){AutoFlush=true}){
             string line=reader.ReadLine();if(line==null)continue;
             var promise=new TaskCompletionSource<object>();
             BeginInvoke(new Action(async ()=>{
               try{var message=json.Deserialize<Dictionary<string,object>>(line);var command=GetString(message,"cmd");promise.SetResult(new {ok=true,data=await HandleCommand(command,message)});}
               catch(Exception ex){promise.SetResult(new {ok=false,error=ex.Message});}
             }));
             writer.WriteLine(new JavaScriptSerializer().Serialize(promise.Task.GetAwaiter().GetResult()));
           }
         }
       }catch{if(!closing)Thread.Sleep(500);}
     }
   });thread.IsBackground=true;thread.Name="Mirror MCP bridge";thread.Start();
 }
 [STAThread] static void Main(string[] args){
   if(args.Contains("--test-args")){
     var s=new Settings();if(!Args("test",s).Contains("--audio-source=output"))Environment.Exit(2);
     s.audio="both";if(!Args("test",s).Contains("--audio-source=playback --audio-dup"))Environment.Exit(3);
     s.audio="phone";if(!Args("test",s).Contains("--no-audio"))Environment.Exit(4);return;
   }
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new MirrorWeb());
 }
}
