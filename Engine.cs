using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Win32;

class Value {
 public RegistryValueKind Kind;
 public object Data;
 public Value(object v,RegistryValueKind k){Data=v;Kind=k;}
 public static Value PathValue(string path){return new Value(path,RegistryValueKind.String);}
 public void Save(BinaryWriter w){
  w.Write((int)Kind);
  switch(Kind){
   case RegistryValueKind.Unknown: if(Data!=null)throw new InvalidDataException();break;
   case RegistryValueKind.String:case RegistryValueKind.ExpandString:w.Write((string)Data);break;
   case RegistryValueKind.DWord:w.Write((int)Data);break;
   case RegistryValueKind.QWord:w.Write((long)Data);break;
   case RegistryValueKind.Binary:case RegistryValueKind.None:Pack.Blob(w,(byte[])Data);break;
   case RegistryValueKind.MultiString:
    var ss=(string[])Data;if(ss.Length>65536)throw new InvalidDataException();w.Write(ss.Length);foreach(string s in ss)w.Write(s);break;
   default:throw new InvalidDataException();
  }
 }
 public static Value Load(BinaryReader r){
  var k=(RegistryValueKind)r.ReadInt32();object v=null;
  switch(k){
   case RegistryValueKind.Unknown:break;
   case RegistryValueKind.String:case RegistryValueKind.ExpandString:v=r.ReadString();break;
   case RegistryValueKind.DWord:v=r.ReadInt32();break;
   case RegistryValueKind.QWord:v=r.ReadInt64();break;
   case RegistryValueKind.Binary:case RegistryValueKind.None:v=Pack.Read(r);break;
   case RegistryValueKind.MultiString:
    int n=r.ReadInt32();if(n<0||n>65536)throw new InvalidDataException();
    var ss=new string[n];for(int i=0;i<n;i++)ss[i]=r.ReadString();v=ss;break;
   default:throw new InvalidDataException();
  }return new Value(v,k);
 }
 public string Digest(){
  using(var m=new MemoryStream()){Save(new BinaryWriter(m));return Pack.Hash(m.ToArray());}
 }
}
interface Backend {
 Value Get(string name);
 void Set(string name,Value v);
 void Refresh();
 string Resource(Value v);
}
class Engine {
 readonly Pack pack;
 readonly Backend db;
 readonly string root,live;
 public Engine(string dir,Pack p,Backend b){
  root=Path.GetFullPath(dir);live=Path.Combine(root,"active");pack=p;db=b;
 }
 public static void Safe(string path){
  if(path.Length<3||!Char.IsLetter(path[0])||path[1]!=':'||path[2]!='\\'||path.Substring(2).Contains(":")||path.Contains("/")||
    Array.Exists(path.Split('\\'),s=>s.EndsWith(".")||s.EndsWith(" "))||
    new DriveInfo(path.Substring(0,3)).DriveType!=DriveType.Fixed)throw new IOException("仅允许本地固定盘规范路径");
  var parents=new Stack<string>();
  for(string parent=path;parent!=null;parent=Path.GetDirectoryName(parent))parents.Push(parent);
  foreach(string p in parents){
   try{if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("拒绝重解析点");}
   catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
  }
 }
 string Local(string leaf){
  if(Path.GetFileName(leaf)!=leaf||leaf==".."||leaf==".")throw new IOException("非法文件名");
  string p=Path.Combine(live,leaf);Safe(p);return p;
 }
 static void Require(bool ok){if(!ok)throw new IOException("备份、主题文件或当前光标归属不匹配，已停止");}
 public static readonly string[] Keys=new List<string>(Pack.Names){"","Scheme Source"}.ToArray();
 public static Dictionary<string,Value> Defaults(){
  // Windows Aero: blank Crosshair/IBeam select Windows' built-in shapes.
  var files="arrow.cur helpsel.cur working.ani busy.ani - - pen.cur unavail.cur ns.cur ew.cur nwse.cur nesw.cur move.cur up.cur link.cur pin.cur person.cur".Split();
  var map=new Dictionary<string,Value>();
  for(int i=0;i<Pack.Names.Length;i++){
   string name=files[i];string path=name=="-"?"":@"%SystemRoot%\cursors\aero_"+name;
   if(path!=""&&!File.Exists(Environment.ExpandEnvironmentVariables(path)))throw new IOException("缺少 Windows 默认指针："+path);
   map.Add(Pack.Names[i],new Value(path,RegistryValueKind.ExpandString));
  }
  map.Add("",Value.PathValue("Windows Aero"));map.Add("Scheme Source",new Value(2,RegistryValueKind.DWord));
  return map;
 }
 public void Uninstall(){Apply(true,true);}
 public void Run(bool restore){Apply(restore,false);}
 void Apply(bool restore,bool defaults){
  if(!restore&&pack.Preview==null)throw new IOException("缺少安装资源");
  Safe(root);Directory.CreateDirectory(root);
  string gate=Path.Combine(root,"lock");Safe(gate);
  using(File.Open(gate,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   Safe(live);
   if(!restore)Defaults(); // Do not install if this system cannot restore its default resources.
   if(!restore&&Directory.Exists(live))throw new IOException("请先使用上一套主题随附的卸载程序。若上次安装中断，请保留 active 备份。");
   if(restore&&!Directory.Exists(live))throw new IOException("没有活动备份");
   var before=new Dictionary<string,Value>();var target=new Dictionary<string,Value>();
   foreach(var file in pack.Files){
    string n=Path.GetFileNameWithoutExtension(file.Key),path=Local(file.Key);
    Value current=db.Get(n);before.Add(n,current);
    target.Add(n,Value.PathValue(path));
    if(restore){
     Require(current.Digest()==target[n].Digest());
     Require(pack.Matches(file.Key,File.ReadAllBytes(path)));
    }
   }
   before.Add("",db.Get(""));before.Add("Scheme Source",db.Get("Scheme Source"));
   target.Add("",Value.PathValue(""));target.Add("Scheme Source",new Value(0,RegistryValueKind.DWord));
   if(restore){
    foreach(string meta in new[]{"","Scheme Source"})Require(before[meta].Digest()==target[meta].Digest());
    byte[] raw=File.ReadAllBytes(Local("backup"));
    Require(Pack.Hash(raw)==File.ReadAllText(Local("checksum")));
    using(var r=new BinaryReader(new MemoryStream(raw))){
     Require(r.ReadString()=="CF2:"+pack.Id);
     foreach(string n in Keys){
      target[n]=Value.Load(r);
      string hash=r.ReadString();
      if(hash!=""){
       Require(Pack.Hash(File.ReadAllBytes(Local(n+".original")))==hash);
       if(defaults)continue;
       string original=db.Resource(target[n]);
       if(original==null||Pack.Hash(File.ReadAllBytes(original))!=hash)throw new IOException(n+" 原资源缺失或已变化，请先人工核对备份");
      }
     }
     Require(r.BaseStream.Position==raw.Length);
    }
    if(defaults)target=Defaults();
   }else{
    Directory.CreateDirectory(live);
    try{
     using(var m=new MemoryStream()){
      var w=new BinaryWriter(m);w.Write("CF2:"+pack.Id);
      foreach(string n in Keys){
       Value old=before[n];old.Save(w);
       string path=Array.IndexOf(Pack.Names,n)<0?null:db.Resource(old);
       if(path==null)w.Write("");
       else{
        Require(!path.StartsWith(live+"\\",StringComparison.OrdinalIgnoreCase));
        byte[] data=File.ReadAllBytes(path);File.WriteAllBytes(Local(n+".original"),data);w.Write(Pack.Hash(data));
        Require(Pack.Hash(File.ReadAllBytes(Local(n+".original")))==Pack.Hash(data));
       }
      }
      File.WriteAllBytes(Local("backup"),m.ToArray());File.WriteAllText(Local("checksum"),Pack.Hash(m.ToArray()));
     }
     foreach(var file in pack.Files){
      File.WriteAllBytes(Local(file.Key),file.Value);
      Require(pack.Matches(file.Key,File.ReadAllBytes(Local(file.Key))));
     }
     Require(Pack.Hash(File.ReadAllBytes(Local("backup")))==File.ReadAllText(Local("checksum")));
    }catch{Archive();throw;}
   }
   string archived=null;
   var changed=new List<string>();
   try{
    foreach(string n in Keys){
     Require(db.Get(n).Digest()==before[n].Digest());
     changed.Add(n);db.Set(n,target[n]);Require(db.Get(n).Digest()==target[n].Digest());
    }
    db.Refresh();if(restore)archived=Archive();
   }catch(Exception failure){
    bool ok=true;
    changed.Reverse();
    foreach(string n in changed)try{
     string now=db.Get(n).Digest();
     if(now==before[n].Digest())continue;
     Require(now==target[n].Digest());db.Set(n,before[n]);Require(db.Get(n).Digest()==before[n].Digest());
    }catch{ok=false;}
    try{db.Refresh();}catch{ok=false;}
    if(!ok)throw new IOException("回滚未完全成功，请保留备份 "+live,failure);
    if(!restore)Archive();throw;
   }
   // Only after commit. Keep the user's backup, remove only verified theme resources.
   if(defaults&&archived!=null){
    foreach(var file in pack.Files){
     string path=Path.Combine(archived,file.Key);
     try{Safe(path);if(pack.Matches(file.Key,File.ReadAllBytes(path)))File.Delete(path);}
     catch(IOException){CleanupPending=true;}catch(UnauthorizedAccessException){CleanupPending=true;}
    }
   }
  }
 }
 public bool CleanupPending;
 string Archive(){string dest=Path.Combine(root,"history-"+Guid.NewGuid().ToString("N"));Directory.Move(live,dest);return dest;}
}