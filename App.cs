using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

class WindowsBackend : Backend {
 const string Key=@"Control Panel\Cursors";
 public static string RegistryName(string role){return role=="Cross"?"Crosshair":role;}
 public Value Get(string n){
  n=RegistryName(n);
  using(var k=Registry.CurrentUser.OpenSubKey(Key)){
   if(k==null)throw new IOException("当前用户光标键不存在");
   if(!Array.Exists(k.GetValueNames(),x=>String.Equals(x,n,StringComparison.OrdinalIgnoreCase)))return new Value(null,RegistryValueKind.Unknown);
   var kind=k.GetValueKind(n);
   object data=k.GetValue(n,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
   if(data==null||kind==RegistryValueKind.Unknown)throw new IOException("不支持的值 "+n);
   return new Value(data,kind);
  }
 }
 public void Set(string n,Value v){
  n=RegistryName(n);
  using(var k=Registry.CurrentUser.OpenSubKey(Key,true)){
   if(v.Data==null)k.DeleteValue(n,false);else k.SetValue(n,v.Data,v.Kind);
  }
 }
 [DllImport("user32.dll",SetLastError=true)]
 static extern bool SystemParametersInfoW(uint action,uint param,IntPtr value,uint flags);
 public void Refresh(){if(!SystemParametersInfoW(0x57,0,IntPtr.Zero,0))throw new IOException("刷新失败");}
 public string Resource(Value v){
  string s=v.Data as string;if(String.IsNullOrEmpty(s))return null;
  if(v.Kind==RegistryValueKind.ExpandString)s=Environment.ExpandEnvironmentVariables(s);
  Engine.Safe(s);
  string ext=Path.GetExtension(s).ToLowerInvariant();
  if((ext!=".ani"&&ext!=".cur")||new FileInfo(s).Length>16777216)throw new IOException("无法安全备份原光标");
  return s;
 }
}
class App {
 [STAThread] static void Main(){
#if RESTORE
  bool restore=true;
#else
  bool restore=false;
#endif
  try{
   Pack p;
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("theme"))
   using(var r=new BinaryReader(s)){
    byte[] data=r.ReadBytes((int)s.Length);
    p=restore?Pack.FromIndex(data):new Pack(data);
   }
   Application.EnableVisualStyles();
   if(restore){
    if(MessageBox.Show("将卸载当前主题，恢复 Windows 默认鼠标指针。不会重新启用安装前的自定义主题。安装前的备份将保留。",
        "CursorFoundry · 卸载 · "+p.Id.Substring(0,10),MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
   }else using(var form=new Form())
   using(var ms=new MemoryStream(p.Preview))
   using(var picture=new Bitmap(ms)){
    form.Text="CursorFoundry · 仅当前用户 · "+p.Id.Substring(0,10);
    form.ClientSize=new Size(Math.Min(800,Screen.PrimaryScreen.WorkingArea.Width-40),Math.Min(780,Screen.PrimaryScreen.WorkingArea.Height-100));
    form.StartPosition=FormStartPosition.CenterScreen;
    var panel=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
    panel.Controls.Add(new PictureBox{Image=picture,Size=picture.Size});
    form.Controls.Add(panel);
    form.Controls.Add(new Button{Dock=DockStyle.Bottom,Height=52,Text="确认备份并安装以上 17 项光标",DialogResult=DialogResult.OK});
    if(form.ShowDialog()!=DialogResult.OK)return;
   }
   string home=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   if(String.IsNullOrEmpty(home))throw new IOException("缺少本地目录");
   var engine=new Engine(Path.Combine(home,"CursorFoundry"),p,new WindowsBackend());
   if(restore)engine.Uninstall();else engine.Run(false);
   MessageBox.Show(restore?("已恢复 Windows 默认指针。安装前的备份已保留。"+(engine.CleanupPending?"部分旧主题文件未能清理。":"")):"已安装，请保留配套卸载程序");
  }catch(Exception e){MessageBox.Show(e.Message,"操作中止");Environment.ExitCode=1;}
 }
}