using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;

class Pack {
 public static string[] Names="Arrow Help AppStarting Wait Cross IBeam NWPen No SizeNS SizeWE SizeNWSE SizeNESW SizeAll UpArrow Hand Pin Person".Split();
 public static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","");}
 public byte[] Preview;
 public string Id;
 public Dictionary<string,byte[]> Files=new Dictionary<string,byte[]>();
 public readonly Dictionary<string,string> Hashes=new Dictionary<string,string>();
 public bool Matches(string name,byte[] data){return Hashes[name]==Hash(data);}
 public byte[] Index(){
  using(var m=new MemoryStream()){
   var w=new BinaryWriter(m);w.Write("CF2-index");w.Write(Id);
   foreach(string n in Names){string k=n+(Files.ContainsKey(n+".ani")?".ani":".cur");w.Write(k);w.Write(Hashes[k]);}
   w.Flush();return m.ToArray();
  }
 }
 public static Pack FromIndex(byte[] data){
  var p=new Pack();using(var r=new BinaryReader(new MemoryStream(data))){
   if(r.ReadString()!="CF2-index")throw new InvalidDataException();
   p.Id=r.ReadString();if(p.Id.Length!=64)throw new InvalidDataException();
   foreach(string n in Names){
    string key=r.ReadString(),hash=r.ReadString();
    if((key!=n+".cur"&&key!=n+".ani")||hash.Length!=64)throw new InvalidDataException();
    p.Files.Add(key,null);p.Hashes.Add(key,hash);
   }
   if(r.BaseStream.Position!=data.Length)throw new InvalidDataException();
  }return p;
 }
 private Pack(){}
 public Pack(byte[] data){
  Id=Hash(data);
  using(var r=new BinaryReader(new MemoryStream(data))){
   Preview=Read(r);
   foreach(string n in Names){
    string k=n+(r.ReadBoolean()?".ani":".cur");byte[] b=Read(r);
    Files.Add(k,b);Hashes.Add(k,Hash(b));
   }
   if(r.BaseStream.Position!=data.Length)throw new InvalidDataException();
  }
 }
 public static byte[] Read(BinaryReader r){
  int size=r.ReadInt32();
  if(size<0||size>r.BaseStream.Length-r.BaseStream.Position)throw new InvalidDataException();
  return r.ReadBytes(size);
 }
 public static void Blob(BinaryWriter w,byte[] b){w.Write(b.Length);w.Write(b);}
}