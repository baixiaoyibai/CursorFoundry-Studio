using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Win32;
class Fake : Backend {
 public Dictionary<string,Value> map=new Dictionary<string,Value>();
 public int fail=-1;
 public bool refresh;
 public string original;
 public Value Get(string n){return map[n];}
 public void Set(string n,Value v){map[n]=v;if(--fail==0)throw new IOException("injected");}
 public void Refresh(){if(refresh){refresh=false;throw new IOException("refresh");}}
 public string Resource(Value v){return (v.Data as string)=="%BASE%\\test.cur"?original:null;}
 public string Snapshot(){string s="";foreach(string n in Engine.Keys)s+=Get(n).Digest();return s;}
}
class Tests {
 static void Assert(bool ok){if(!ok)throw new Exception("assert");}
 static void Reject(Action a){try{a();}catch(IOException){return;}throw new Exception("未阻止");}
 static void Main(string[] args){
  foreach(int count in new[]{65536,65537}){
   var strings=new string[count];for(int i=0;i<count;i++)strings[i]="x";
   using(var buffer=new MemoryStream()){
    try{new Value(strings,RegistryValueKind.MultiString).Save(new BinaryWriter(buffer));}
    catch(InvalidDataException){Assert(count==65537);continue;}
    Assert(count==65536);buffer.Position=0;
    Assert(((string[])Value.Load(new BinaryReader(buffer)).Data).Length==count);
   }
  }
  Console.WriteLine("PASS MultiString 65536/65537");
  var p=new Pack(File.ReadAllBytes(args[0]));
  string dir=Path.GetFullPath("build/sim-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  var f=new Fake();f.original=Path.Combine(dir,"test.cur");File.WriteAllText(f.original,"original");
  foreach(string n in Engine.Keys)f.map[n]=new Value(null,RegistryValueKind.Unknown);
  f.map[""]=Value.PathValue("prior scheme");f.map["Scheme Source"]=new Value(1,RegistryValueKind.DWord);
  Assert(WindowsBackend.RegistryName("Cross")=="Crosshair" && WindowsBackend.RegistryName("Hand")=="Hand");
  f.map["Arrow"]=new Value(@"%BASE%\test.cur",RegistryValueKind.ExpandString);
  f.map["Help"]=Value.PathValue("");
  f.map["Hand"]=new Value(42,RegistryValueKind.DWord);
  f.map["Wait"]=new Value(new byte[]{1,2},RegistryValueKind.Binary);
  f.map["Cross"]=new Value(new string[]{"one","two"},RegistryValueKind.MultiString);
  var e=new Engine(dir,p,f);string old=f.Snapshot();
  Action install=()=>e.Run(false),undo=()=>e.Run(true);
  Reject(undo);f.fail=7;Reject(install);Assert(f.Snapshot()==old);
  f.refresh=true;Reject(install);Assert(f.Snapshot()==old);
  install();string installed=f.Snapshot();Assert(installed!=old);
  string backup=Path.Combine(dir,"active","backup");
  var bytes=File.ReadAllBytes(backup);Reject(install);Assert(Pack.Hash(bytes)==Pack.Hash(File.ReadAllBytes(backup)));
  var other=new Pack(File.ReadAllBytes(args[0]));other.Id="different";
  Reject(()=>new Engine(dir,other,f).Run(true));Assert(f.Snapshot()==installed);
  f.fail=4;Reject(undo);Assert(f.Snapshot()==installed);
  f.refresh=true;Reject(undo);Assert(f.Snapshot()==installed);
  Value saved=f.Get("Help");f.map["Help"]=Value.PathValue("foreign.cur");
  string foreign=f.Snapshot();Reject(undo);Assert(f.Snapshot()==foreign);f.map["Help"]=saved;
  string path=(string)saved.Data;byte[] data=File.ReadAllBytes(path);
  File.WriteAllText(path,"foreign");Reject(undo);Assert(File.ReadAllText(path)=="foreign");File.WriteAllBytes(path,data);
  File.WriteAllText(backup,"corrupt");Reject(undo);File.WriteAllBytes(backup,bytes);
  File.WriteAllText(f.original,"new");Reject(undo);File.WriteAllText(f.original,"original");
  Assert(f.Snapshot()==installed);undo();Assert(f.Snapshot()==old);Reject(undo);
  install();undo();Assert(f.Snapshot()==old);
  var defaults=Engine.Defaults();Assert(defaults.Count==19);
  Assert((string)defaults["Arrow"].Data==@"%SystemRoot%\cursors\aero_arrow.cur");
  Assert((string)defaults["Cross"].Data==""&&(string)defaults["IBeam"].Data=="");
  Assert((int)defaults["Scheme Source"].Data==2);
  install();installed=f.Snapshot();
  Reject(()=>new Engine(dir,other,f).Uninstall());
  f.fail=19;Reject(e.Uninstall);Assert(f.Snapshot()==installed);
  f.refresh=true;Reject(e.Uninstall);Assert(f.Snapshot()==installed);
  f.map["Help"]=Value.PathValue("foreign.cur");Reject(e.Uninstall);Assert((string)f.map["Help"].Data=="foreign.cur");f.map["Help"]=saved;
  var prior=f.map["Scheme Source"];f.map["Scheme Source"]=new Value(2,RegistryValueKind.DWord);
  Reject(e.Uninstall);f.map["Scheme Source"]=prior;Assert(f.Snapshot()==installed);
  File.WriteAllText(f.original,"changed since install");
  var thin=Pack.FromIndex(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(args[0]),"uninstall.idx")));
  Assert(thin.Id==p.Id&&thin.Files.Count==p.Files.Count&&thin.Preview==null);
  foreach(var file in p.Files)Assert(thin.Matches(file.Key,file.Value)&&!thin.Matches(file.Key,new byte[]{1}));
  var uninstaller=new Engine(dir,thin,f);Reject(()=>uninstaller.Run(false));
  f.refresh=true;Reject(uninstaller.Uninstall);Assert(f.Snapshot()==installed);
  uninstaller.Uninstall();Console.WriteLine("PASS compact uninstaller");
  foreach(string n in Engine.Keys)Assert(f.Get(n).Digest()==defaults[n].Digest());
  Assert(f.Snapshot()!=old&&!Directory.Exists(Path.Combine(dir,"active")));Reject(e.Uninstall);
  Console.WriteLine("PASS uninstall to Windows Aero: 17 roles, scheme name/source, foreign protection, metadata + refresh rollback");
  Reject(()=>Engine.Safe(dir+@"\..\escape"));Reject(()=>Engine.Safe(@"\\server\share\bad"));
  Console.WriteLine("PASS mock: missing, types, duplicate, install/restore write and refresh faults, foreign value/file, backup corruption, original change, reinstall, traversal");
 }
}