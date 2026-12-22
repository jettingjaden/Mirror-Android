using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Net;

class Mirror : Form {
 enum InputMode { DesktopPointer, ExternalMouse, AndroidTouch, ViewOnly }
 static string root=AppDomain.CurrentDomain.BaseDirectory, engine=Path.Combine(root,"engine");
 static Color blue=Color.FromArgb(38,92,223), ink=Color.FromArgb(24,40,69), gray=Color.FromArgb(80,99,128);
 ComboBox devices,quality,inputMode;
 CheckBox sound,screenOff,top;
 Label status,inputHint;
 Button start;
 Process live;
 bool busy;
 Timer timer=new Timer{Interval=3000};
 static T Put<T>(Control host,T item,int x,int y,int w,int h,string title) where T:Control {
   item.SetBounds(x,y,w,h);item.Text=title;host.Controls.Add(item);return item;
 }
 static Label Caption(Control host,string s,int x,int y,int w,int size,Color color,bool bold=false){
   return Put(host,new Label{Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft},x,y,w,size+16,s);
 }
 static Button Btn(Control host,string s,int x,int y,int w,int h,bool primary=false){
   var b=Put(host,new Button{FlatStyle=FlatStyle.Flat,BackColor=primary?blue:Color.FromArgb(232,240,255),ForeColor=primary?Color.White:blue,Cursor=Cursors.Hand},x,y,w,h,s);
   b.FlatAppearance.BorderSize=0;return b;
 }
 ComboBox List(int x,int y,int w){
   return Put(this,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Standard},x,y,w,32,"");
 }
 Mirror(){
   Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="映窗  ·  Android 投屏";Font=new Font("Microsoft YaHei UI",10);ForeColor=ink;
   BackColor=Color.White;ClientSize=new Size(600,608);StartPosition=FormStartPosition.CenterScreen;
   FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
   var head=Put(this,new Panel{BackColor=Color.FromArgb(20,39,79)},0,0,600,100,"");
   head.Paint+=(s,e)=>{using(var p=new Pen(Color.FromArgb(105,207,255),3)){
     e.Graphics.DrawRectangle(p,34,31,49,32);e.Graphics.DrawLine(p,45,71,66,71);
     using(var brush=new SolidBrush(head.BackColor))e.Graphics.FillRectangle(brush,65,39,25,38);
     e.Graphics.DrawRectangle(Pens.White,69,43,17,31);e.Graphics.FillEllipse(Brushes.White,76,68,3,3);}};
   Caption(head,"映窗",106,14,230,26,Color.White,true);
   Caption(head,"ANDROID   /   手机投屏",108,53,300,13,Color.LightSteelBlue);
   Btn(head,"无线连接",452,30,116,40).Click+=delegate{Wireless();};
   Caption(this,"连接设备",32,115,180,17,ink,true);
   devices=List(32,155,420);
   Btn(this,"刷新",464,153,104,32).Click+=async delegate{await Scan();};
   status=Caption(this,"正在查找设备…",32,189,540,14,gray);
   Put(this,new Panel{BackColor=Color.FromArgb(230,236,246)},32,235,536,1,"");
   Caption(this,"画面与声音",32,248,230,17,ink,true);
   quality=List(32,289,212);
   quality.Items.AddRange(new object[]{"流畅   ·   720p / 30 帧","均衡   ·   1080p / 60 帧","高清   ·   原尺寸 / 60 帧"});quality.SelectedIndex=1;
   sound=Put(this,new CheckBox{Checked=true},267,287,94,32,"传声音");
   screenOff=Put(this,new CheckBox(),365,287,126,32,"手机屏幕熄灭");
   top=Put(this,new CheckBox(),489,287,80,32,"置顶");
   Caption(this,"键鼠",32,330,64,15,ink,true);
   inputMode=List(102,333,466);
   inputMode.Items.AddRange(new object[]{"跟随电脑光标（推荐）","外接鼠标和键盘（兼容模式）","触屏点击与键盘（标准模式）","仅观看"});
   inputHint=Caption(this,"",32,373,536,14,gray);
   inputMode.SelectedIndexChanged+=delegate{
     var mode=(InputMode)inputMode.SelectedIndex;
     screenOff.Enabled=mode!=InputMode.ViewOnly;
     if(!screenOff.Enabled)screenOff.Checked=false;
     switch(mode){
       case InputMode.DesktopPointer:
         inputHint.Text="按电脑光标的位置点击，鼠标可以直接移出投屏窗口。";
         break;
       case InputMode.ExternalMouse:
         inputHint.Text="点击投屏画面后开始操作。按左 Alt 可释放鼠标。";
         break;
       case InputMode.AndroidTouch:
         inputHint.Text="小米手机可能需要开启 USB 调试（安全设置）。";
         break;
       default:
         inputHint.Text="仅观看模式下无法从电脑熄灭手机屏幕。";
         break;
     }
   };
   inputMode.SelectedIndex=0;
   start=Btn(this,"开始投屏",32,430,536,50,true);
   start.Click+=async delegate{await Toggle();};
   var foot=Put(this,new Panel{BackColor=Color.FromArgb(244,248,254)},32,500,536,86,"");
   Caption(foot,"首次使用 USB",15,6,450,14,ink,true);
   Caption(foot,"开启开发者选项和 USB 调试，用数据线连接，解锁手机并允许调试。",15,37,512,14,gray);
   timer.Tick+=async delegate{if(live==null && !devices.DroppedDown)await Scan();};
   Shown+=async delegate{await Scan();timer.Start();};
   FormClosing+=delegate{timer.Stop();Stop();};
 }
 static Process NewProcess(string name,string args){
   var si=new ProcessStartInfo(Path.Combine(engine,name+".exe"),args){
     WorkingDirectory=engine,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,RedirectStandardInput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   si.EnvironmentVariables["ADB"]=Path.Combine(engine,"adb.exe");
   return new Process{StartInfo=si};
 }
 static async Task<string> Adb(string args,string pin=null){
   using(var p=NewProcess("adb",args)){
     p.Start();var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();
     if(pin!=null)p.StandardInput.WriteLine(pin);p.StandardInput.Close();
     if(!await Task.Run(()=>p.WaitForExit(16000))){p.Kill();throw new Exception("等待超时，请检查设备连接。");}
     return (await o+"\n"+await e).Trim();
   }
 }
 class Phone{
   public string id,name;
   public override string ToString(){return name+"    "+id;}
 }
 static Phone[] Parse(string raw){
   return Regex.Matches(raw,@"(?m)^([a-zA-Z0-9_.:\-\[\]]+)\s+device\b(.*)$").Cast<Match>().Select(m=>{
     string model=Regex.Match(m.Groups[2].Value,@"model:(\S+)").Groups[1].Value;
     return new Phone{id=m.Groups[1].Value,name=model==""?"Android":model.Replace('_',' ')};
   }).ToArray();
 }
 async Task Scan(){
   if(busy||live!=null)return;busy=true;
   try{
     string raw=await Adb("devices -l");if(IsDisposed||live!=null)return;
     var old=devices.SelectedItem as Phone;var list=Parse(raw);
     devices.Items.Clear();devices.Items.AddRange(list);
     if(list.Length>0)devices.SelectedIndex=Math.Max(0,Array.FindIndex(list,d=>old!=null&&d.id==old.id));
     else {devices.Items.Add("等待手机连接");devices.SelectedIndex=0;}
     status.Text=list.Length>0?"已就绪   ·   选择设备后开始投屏":raw.Contains("unauthorized")?"请解锁手机，在 USB 调试弹窗中允许这台电脑。":raw.Contains("offline")?"设备离线，请重新连接。":raw.Contains("List of devices")?"未检测到手机，请连接 USB 数据线或选择无线连接。":"ADB 启动失败，请检查驱动和 engine 目录。";
   }catch(Exception ex){status.Text=ex.Message;}finally{busy=false;}
 }
 static string Args(string id,int q,bool sound,InputMode input,bool screenOff,bool top){
   string[] qualityOptions={
     "--max-size=1280 --max-fps=30 --video-bit-rate=4M",
     "--max-size=1920 --max-fps=60 --video-bit-rate=8M",
     "--max-fps=60 --video-bit-rate=16M"
   };
   string[] inputOptions={
     "--keyboard=uhid --mouse=sdk",
     "--keyboard=uhid --mouse=uhid",
     "--keyboard=sdk --mouse=sdk",
     "--no-control"
   };
   var args=new StringBuilder("--pause-on-exit=false --serial="+id+" --window-title=Mirror");
   args.Append(" ").Append(qualityOptions[q]).Append(" ").Append(inputOptions[(int)input]);
   if(!sound)args.Append(" --no-audio");
   if(screenOff&&input!=InputMode.ViewOnly)args.Append(" --turn-screen-off --keep-active");
   if(top)args.Append(" --always-on-top");
   return args.ToString();
 }
 void Stop(){try{if(live!=null&&!live.HasExited&&!live.CloseMainWindow())live.Kill();}catch{}}
 async Task Toggle(){
   if(live!=null){Stop();return;}
   var d=devices.SelectedItem as Phone;
   if(d==null){MessageBox.Show("请先连接手机，在手机上允许调试后再试。",Text);return;}
   try{
     var p=NewProcess("scrcpy",Args(d.id,quality.SelectedIndex,sound.Checked,(InputMode)inputMode.SelectedIndex,screenOff.Checked,top.Checked));
     p.Start();p.StandardInput.Close();live=p;start.Text="停止投屏";status.Text="正在运行投屏程序，关闭镜像窗口即可结束。";
     foreach(Control c in new Control[]{devices,quality,sound,inputMode,screenOff,top})c.Enabled=false;
     var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();
     await Task.Run(()=>p.WaitForExit());string log=(await o+"\n"+await e).Trim();
     if(!IsDisposed&&p.ExitCode!=0)MessageBox.Show("投屏已结束，请检查连接或尝试流畅模式。\n\n"+log.Substring(Math.Max(0,log.Length-750)),Text);
     p.Dispose();
   }catch(Exception ex){MessageBox.Show(ex.Message,Text);}
   finally{live=null;if(!IsDisposed){
     start.Text="开始投屏";
     foreach(Control c in new Control[]{devices,quality,sound,inputMode,top})c.Enabled=true;
     screenOff.Enabled=(InputMode)inputMode.SelectedIndex!=InputMode.ViewOnly;
   }}
   if(!IsDisposed)await Scan();
 }
 static bool Address(string s){
   IPAddress ip;int port;var a=s.Split(':');
   return Regex.IsMatch(s,@"^\d{1,3}(\.\d{1,3}){3}:\d{1,5}$")&&IPAddress.TryParse(a[0],out ip)&&int.TryParse(a[1],out port)&&port>0&&port<=65535;
 }
 void Wireless(){
   using(var f=new Form{Text="无线调试  ·  Android 11 及以上",ClientSize=new Size(530,348),Font=Font,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
     Caption(f,"同一可信 Wi-Fi 下，在手机开发者选项中打开「无线调试」。",22,13,490,15,ink);
     Caption(f,"1   点「使用配对码配对设备」，输入弹窗里的 IP:端口 和配对码",22,61,490,14,ink,true);
     var addr=Put(f,new TextBox(),24,104,220,30,"");
     var code=Put(f,new TextBox{MaxLength=6,UseSystemPasswordChar=true},255,104,110,30,"");
     var pair=Btn(f,"配对",380,100,124,34,true);
     Caption(f,"2   返回无线调试主页，输入主页的 IP:端口（通常与上面不同）",22,153,494,14,ink,true);
     var target=Put(f,new TextBox(),24,196,341,30,"");
     var connect=Btn(f,"连接",380,192,124,34,true);
     var note=Put(f,new Label{ForeColor=gray},24,251,480,85,"地址示例  192.168.1.20:37801\r\n已配对的手机可直接进行第 2 步。用完请关闭无线调试。");
     EventHandler run=async (sender,e)=>{
       bool first=sender==pair;string host=(first?addr:target).Text.Trim();
       if(!Address(host)||first&&!Regex.IsMatch(code.Text,@"^[0-9]{6}$")){note.Text="请检查 IPv4 地址、端口和配对码。";return;}
       pair.Enabled=connect.Enabled=false;note.Text="正在连接…";
       try{
         string result=await Adb((first?"pair ":"connect ")+host,first?code.Text:null);
         code.Clear();
         if(first&&result.Contains("Successfully paired"))note.Text="配对成功，请继续第 2 步。";
         else if(!first&&Regex.IsMatch(result,@"^(already )?connected to"))f.Close();
         else note.Text=result;
       }catch(Exception ex){note.Text=ex.Message;}finally{pair.Enabled=connect.Enabled=true;}
     };
     pair.Click+=run;connect.Click+=run;f.ShowDialog(this);
   }
 }
 [STAThread] static void Main(string[] args){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   var form=new Mirror();
   if(args.Contains("--test")){
     string desktop=Args("test",1,true,InputMode.DesktopPointer,true,false);
     if(!desktop.Contains("--keyboard=uhid --mouse=sdk")||!desktop.Contains("--turn-screen-off")||
        !Args("test",1,true,InputMode.ExternalMouse,false,false).Contains("--mouse=uhid")||
        Args("test",1,true,InputMode.ViewOnly,true,false).Contains("--turn-screen-off"))Environment.Exit(3);
     if(Parse("abc device model:Pixel_7\nxx unauthorized\n192.168.1.2:12345 device\n").Length!=2||!Address("192.168.1.2:4321")||Address("abc:1")||Address("1.1.1.1:65536"))Environment.Exit(2);
     var t=new Timer{Interval=3800};t.Tick+=delegate{using(var bmp=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bmp,form.ClientRectangle);bmp.Save("preview.png");}form.Close();};t.Start();
   }
   Application.Run(form);
 }
}
