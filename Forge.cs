using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Collections.Generic;



class Forge : Pack {
 Forge(byte[] b):base(b){}
 static int[] sizes={32,48,64};
 static Color accent;
 static Point[] custom;
 static Point Hot(int i){
  if(custom!=null)return custom[i];
  if(i<3)return new Point(4,4);
  if(i==6)return new Point(5,26);
  if(i==13)return new Point(16,4);
  if(i==14)return new Point(11,4);
  if(i==15)return new Point(16,28);
  return new Point(16,16);
 }
 static PointF[] Points(params float[] xy){
  var p=new PointF[xy.Length/2];
  for(int j=0;j<p.Length;j++)p[j]=new PointF(xy[j*2],xy[j*2+1]);
  return p;
 }
 static void Shape(Graphics g,Color c,params float[] xy){
  var p=Points(xy);
  using(var a=new Pen(Color.FromArgb(15,22,42),3))
  using(var b=new Pen(Color.White,1.35f))
  using(var f=new SolidBrush(c)){
   a.LineJoin=b.LineJoin=LineJoin.Round;
   g.FillPolygon(f,p);g.DrawPolygon(a,p);g.DrawPolygon(b,p);
  }
 }
 static void Ring(Graphics g,float x,float y,float d,int t){
  using(var a=new Pen(Color.FromArgb(15,22,42),5))
  using(var b=new Pen(Color.White,3))
  using(var c=new Pen(accent,2)){
   g.DrawEllipse(a,x,y,d,d);g.DrawEllipse(b,x,y,d,d);g.DrawArc(c,x,y,d,d,45*t,140);
  }
 }
 static Bitmap Art(int i,int t){
  var b=new Bitmap(256,256);
  using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(8,8);
   Color c=Color.FromArgb(accent.R+(255-accent.R)*Math.Min(t,8-t)/8,accent.G+(255-accent.G)*Math.Min(t,8-t)/8,accent.B+(255-accent.B)*Math.Min(t,8-t)/8);
   if(i<=2){
    Shape(g,c,4,4,21,18,14,18,19,26,14,28,10,20,5,25);
    if(i==1){
     using(var p=new Pen(Color.FromArgb(15,22,42),4))
     using(var q=new Pen(Color.White,2)){
      foreach(var s in new[]{p,q}){g.DrawLines(s,Points(19,7,21,4,26,4,28,7,24,11,24,12));g.DrawLine(s,24,14,24,16);}
     }
    }
    if(i==2)Ring(g,18,4,9,t);
   }
   if(i==3)Ring(g,6,6,20,t);
   if(i==4||i==12){
    for(int j=0;j<4;j++){
     if(i==4)Shape(g,c,14,4,18,4,18,12,14,12);
     else Shape(g,c,16,4,22,10,18,10,18,14,14,14,14,10,10,10);
     g.TranslateTransform(32,0);g.RotateTransform(90);
    }
   }
   if(i==5)Shape(g,c,10,4,22,4,22,7,18,7,18,25,22,25,22,28,10,28,10,25,14,25,14,7,10,7);
   if(i==6)Shape(g,c,5,26,7,19,22,4,27,9,12,24);
   if(i==7){Ring(g,6,6,20,t);Shape(g,c,8,10,10,8,24,22,22,24);}
   if(i>=8&&i<=11){
    g.TranslateTransform(16,16);g.RotateTransform(new[]{0,90,-45,45}[i-8]);
    Shape(g,c,0,-12,7,-5,2,-5,2,5,7,5,0,12,-7,5,-2,5,-2,-5,-7,-5);
   }
   if(i==13)Shape(g,c,16,4,26,15,19,15,19,27,13,27,13,15,6,15);
   if(i==14)Shape(g,c,11,4,14,5,14,13,17,11,20,13,23,13,26,16,24,27,12,27,4,16,6,14,10,17);
   if(i==15){Shape(g,c,16,28,7,15,7,9,12,4,20,4,25,9,25,15);g.FillEllipse(Brushes.White,12,8,8,8);}
   if(i==16){Ring(g,12,6,8,t);Shape(g,c,5,27,7,21,12,18,20,18,25,21,27,27);}
  }return b;
 }
 static void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
 static byte[] Cur(Bitmap src,int i){
  var m=new MemoryStream();var w=new BinaryWriter(m);
  w.Write((short)0);w.Write((short)2);w.Write((short)sizes.Length);
  int off=6+16*sizes.Length;
  foreach(int s in sizes){
   var p=Hot(i);int len=40+s*s*4+s*((s+31)/32)*4;
   w.Write((byte)s);w.Write((byte)s);w.Write((short)0);
   w.Write((short)(p.X*s/32));w.Write((short)(p.Y*s/32));w.Write(len);w.Write(off);off+=len;
  }
  foreach(int s in sizes)using(var b=new Bitmap(s,s)){
   using(var g=Graphics.FromImage(b)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(src,0,0,s,s);
   }
   w.Write(40);w.Write(s);w.Write(2*s);w.Write((short)1);w.Write((short)32);w.Write(0);w.Write(4*s*s);w.Write(new byte[16]);
   int stride=(s+31)/32*4,light=0,dark=0,clear=0;
   byte[] mask=new byte[stride*s];
   for(int y=s-1;y>=0;y--)for(int x=0;x<s;x++){
    Color c=b.GetPixel(x,y);w.Write(c.ToArgb());
    if(c.A==0){mask[(s-1-y)*stride+x/8]|=(byte)(128>>(x%8));clear++;}
    if(x==0||y==0||x==s-1||y==s-1)Check(c.A<=8,Names[i]+" 边缘裁切");
    if(c.A>=180){int v=(c.R*3+c.G*6+c.B)/10;if(v>175)light++;if(v<95)dark++;}
   }
   Check(clear>s*s/5&&light>=3&&dark>=3,Names[i]+" 透明或明暗对比不足 "+s+" "+light+"/"+dark);
   w.Write(mask);
  }
  Check(m.Length==off,"CUR length");return m.ToArray();
 }
 static byte[] Chunk(string name,byte[] data){
  var m=new MemoryStream();var w=new BinaryWriter(m);w.Write(Encoding.ASCII.GetBytes(name));w.Write(data.Length);w.Write(data);if(data.Length%2!=0)w.Write((byte)0);return m.ToArray();
 }
 static byte[] Ani(List<byte[]> frames){
  var f=new MemoryStream();var w=new BinaryWriter(f);w.Write(Encoding.ASCII.GetBytes("fram"));
  foreach(var b in frames)w.Write(Chunk("icon",b));
  var a=new MemoryStream();w=new BinaryWriter(a);w.Write(Encoding.ASCII.GetBytes("ACON"));
  var h=new MemoryStream();var hw=new BinaryWriter(h);
  foreach(int x in new[]{36,frames.Count,frames.Count,0,0,0,0,6,1})hw.Write(x);
  w.Write(Chunk("anih",h.ToArray()));w.Write(Chunk("LIST",f.ToArray()));return Chunk("RIFF",a.ToArray());
 }
 static void Verify(byte[] data,int i,int count){
  using(var r=new BinaryReader(new MemoryStream(data))){
   if(count>1){
    Check(r.ReadInt32()==0x46464952&&r.ReadInt32()==data.Length-8&&r.ReadInt32()==0x4e4f4341,"RIFF");
    r.BaseStream.Position=24;Check(r.ReadInt32()==count&&r.ReadInt32()==count,"frames");
    r.BaseStream.Position=56;Check(r.ReadInt32()==0x5453494c&&r.ReadInt32()==data.Length-64&&r.ReadInt32()==0x6d617266,"LIST");
   }
   var seen=new HashSet<string>();
   for(int j=0;j<count;j++){
    if(count>1)Check(r.ReadInt32()==0x6e6f6369,"icon");
    byte[] frame=count==1?data:Read(r);seen.Add(Hash(frame));
    using(var q=new BinaryReader(new MemoryStream(frame))){
     Check(q.ReadInt32()==131072&&q.ReadInt16()==3,"CUR");
     int end=54;
     foreach(int s in sizes){
      var p=Hot(i);
      Check(q.ReadByte()==s&&q.ReadByte()==s&&q.ReadInt16()==0&&q.ReadInt16()==p.X*s/32&&q.ReadInt16()==p.Y*s/32,"hotspot");
      int len=q.ReadInt32();Check(q.ReadInt32()==end,"offset");
      long pos=q.BaseStream.Position;q.BaseStream.Position=end;
      Check(q.ReadInt32()==40&&q.ReadInt32()==s&&q.ReadInt32()==s*2&&q.ReadInt32()==0x200001,"DIB");
      q.BaseStream.Position=pos;end+=len;
     }Check(end==frame.Length,"size");
    }
   }
   if(count>1)Check(seen.Count>1&&r.BaseStream.Position==data.Length,Names[i]+" 静止或帧数错误");
  }
 }
 static Color Palette(string style){
  if(style.StartsWith("#")&&style.Length==7)return ColorTranslator.FromHtml(style);
  if(style.Contains("紫"))return Color.MediumPurple;
  if(style.Contains("火"))return Color.Coral;
  if(style.Contains("冰"))return Color.DeepSkyBlue;
  return Color.FromArgb(16,201,169);
 }
 static void Main(string[] args){
  try{Run(args);}catch(Exception e){Console.Error.WriteLine(e.Message);Environment.ExitCode=1;}
 }
 static void Run(string[] a){
  Check(a.Length>=2,"Forge static|mixed|animated 风格 [参考图或-] [成品目录或-] [单项名]");
  string mode=a[0],style=a[1],folder=a.Length>3?a[3]:"-",retry=a.Length>4?a[4]:"-";
  Check(mode=="static"||mode=="mixed"||mode=="animated","mode");
  Check(retry=="-"||Array.IndexOf(Names,retry)>=0,"role");
  Check(folder=="-"||Directory.Exists(folder),"找不到成品目录");
  bool strict=a.Length>5&&a[5]=="strict";
  string config=mode+" | "+style;
  if(strict){
   Check(folder!="-"&&retry=="-","strict requires complete input");
   string path=Path.Combine(folder,"hotspots.txt");
   string[] lines=File.ReadAllLines(path);Check(lines.Length==Names.Length,"hotspot count");
   custom=new Point[Names.Length];
   for(int i=0;i<Names.Length;i++){
    string[] xy=lines[i].Split(' ');Check(xy.Length==3&&xy[0]==Names[i],"hotspot role");
    int x=int.Parse(xy[1]),y=int.Parse(xy[2]);Check(x>0&&y>0&&x<32&&y<32,"hotspot range");
    custom[i]=new Point(x,y);
   }
   config+=" | strict "+Hash(File.ReadAllBytes(path));
  }
  accent=Palette(style);
  if(a.Length>2&&a[2]!="-"){
   byte[] img=File.ReadAllBytes(a[2]);config+=" | "+a[2]+" "+Hash(img);
      using(var stream=new MemoryStream(img))using(var b=new Bitmap(stream)){
    var histogram=new Dictionary<int,int>();int best=0;
    for(int y=0;y<b.Height;y+=Math.Max(1,b.Height/128))
     for(int x=0;x<b.Width;x+=Math.Max(1,b.Width/128)){
      var c=b.GetPixel(x,y);if(c.A<128)continue;
      int key=c.ToArgb()&0xf0f0f0,score;
      histogram.TryGetValue(key,out score);
      score+=c.GetSaturation()>.4&&c.GetBrightness()>.2?5:1;
      histogram[key]=score;
      if(score>best){best=score;accent=Color.FromArgb(255,c);}
     }
    Check(best>0,"参考图未采到可见像素");
   }
  }
  config+=" | "+accent.Name;
  string dir="draft/"+mode+"/";Directory.CreateDirectory(dir);
  if(retry!="-")Check(File.ReadAllText(dir+"config.txt")==config,"重试需沿用原参数");
  var log=new StringBuilder(config+"\r\n");
  var assets=new List<byte[]>();var flags=new List<bool>();
  var updates=new Dictionary<string,byte[]>();
  using(var sheet=new Bitmap(760,17*60+40))
  using(var g=Graphics.FromImage(sheet))
  using(var font=new Font(FontFamily.GenericSansSerif,10)){
   g.Clear(Color.FromArgb(19,28,48));
   g.DrawString("CURSOR FOUNDRY    /    "+mode.ToUpper()+"     32   48   64 px      |      HOTSPOT @32      /      FRAMES",font,Brushes.White,12,10);
   for(int i=0;i<Names.Length;i++){
    string n=Names[i];bool ani=mode=="animated"||mode=="mixed"&&(i==2||i==3);
    int y=40+i*60;var p=Hot(i);
    g.DrawString(n+"   "+p.X+","+p.Y,font,Brushes.White,12,y+17);
    if(folder!="-"&&(retry=="-"||retry==n)){
     int supplied=Directory.GetFiles(folder,n+"-*.png").Length;
     Check(!strict||supplied>0,"missing:"+n);
     Check(supplied==0||supplied==(ani?8:1),n+" 外部帧数不符");
     if(supplied>0)for(int j=0;j<supplied;j++)Check(File.Exists(Path.Combine(folder,n+"-"+j+".png")),n+" 缺帧");
    }
    var frames=new List<byte[]>();
    for(int t=0;t<(ani?8:1);t++){
     string name=n+"-"+t+".png",path=dir+name;
     string input=folder=="-"?null:Path.Combine(folder,name);
     byte[] raw;string origin;
     if(retry!="-"&&retry!=n){
      raw=File.ReadAllBytes(path);origin=File.ReadAllText(path+".txt");
      Check(origin.EndsWith(Hash(raw)),"缓存变动 "+name);
     }else{
      if(input!=null&&File.Exists(input)){raw=File.ReadAllBytes(input);origin="external "+input;}
      else{
       Check(!strict,"missing:"+name);
       Check(folder=="-"||!File.Exists(Path.Combine(folder,n+"-0.png")),"缺帧 "+name);
       using(var b=Art(i,t))using(var stream=new MemoryStream()){b.Save(stream,ImageFormat.Png);raw=stream.ToArray();}
       origin="geometry";
      }
      origin+=" "+Hash(raw);updates[path]=raw;updates[path+".txt"]=Encoding.UTF8.GetBytes(origin);
     }
     log.AppendLine(name+" "+origin);
     using(var stream=new MemoryStream(raw))using(var b=new Bitmap(stream)){
      Check(b.Width==b.Height&&b.Width>=64&&b.Width<=2048&&b.RawFormat.Guid==ImageFormat.Png.Guid,"PNG "+name);
      frames.Add(Cur(b,i));
      for(int j=0;j<(t==0?2:1);j++){
       int k=t==0?j:t+1,x=182+k*63;
       g.FillRectangle(k%2==0?Brushes.White:Brushes.Black,x,y,58,56);
       g.DrawImage(b,x+5,y+4,48,48);
      }
     }
    }
    byte[] data=ani?Ani(frames):frames[0];Verify(data,i,frames.Count);
    flags.Add(ani);assets.Add(data);updates[dir+n+(ani?".ani":".cur")]=data;
    log.AppendLine(n+" "+p.X+","+p.Y+" "+Hash(data));
   }
   using(var png=new MemoryStream())using(var output=new MemoryStream()){
    sheet.Save(png,ImageFormat.Png);var w=new BinaryWriter(output);Blob(w,png.ToArray());
    for(int i=0;i<assets.Count;i++){w.Write(flags[i]);Blob(w,assets[i]);}
    foreach(var kv in updates)File.WriteAllBytes(kv.Key,kv.Value);
    File.WriteAllText(dir+"config.txt",config);File.WriteAllText(dir+"sources.txt",log.ToString());
    File.WriteAllBytes(dir+"preview.png",png.ToArray());File.WriteAllBytes(dir+"theme.bin",output.ToArray());
    File.WriteAllBytes(dir+"uninstall.idx",new Pack(output.ToArray()).Index());
    Console.WriteLine(mode+" PASS 17 roles "+Hash(output.ToArray()));
   }
  }
 }
}