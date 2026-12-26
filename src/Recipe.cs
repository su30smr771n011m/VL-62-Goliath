using System;using System.Collections.Generic;using System.IO;using System.Linq;using UnityEngine;
namespace Goliath {
 /// VL62.mesh holds our own shapes, and for every part that began as a piece of the game a recipe instead of the piece:
 /// which triangles to take from the installed game, how to move them, and where we cut or bent them. No game geometry is in the file.
 static class Recipe {
  sealed class Source { public string donor,name; public int points; public int[] indices; public double check; public GameMesh mesh; }
  /// Rotation, size and position: the way a game part gets to its place on the VL-62.
  sealed class Motion {
   readonly Vector3 x,y,z,at,nx,ny,nz;
   public Motion(BinaryReader r){x=V3(r);y=V3(r);z=V3(r);at=V3(r);float d=Vector3.Dot(x,Vector3.Cross(y,z));nx=Vector3.Cross(y,z)/d;ny=Vector3.Cross(z,x)/d;nz=Vector3.Cross(x,y)/d;}
   public Vector3 Point(Vector3 p)=>x*p.x+y*p.y+z*p.z+at;
   public Vector3 Normal(Vector3 n)=>(nx*n.x+ny*n.y+nz*n.z).normalized;
  }
  struct Shift { public Vector3 by,normal; public bool turned; }
  sealed class Shape {
   public readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>(); public readonly List<Vector2> uv=new List<Vector2>(); public readonly List<Color32> c=new List<Color32>(); public readonly List<int> t=new List<int>();
   public int Add(Vector3 p,Vector3 m,Vector2 u,Color32 k){v.Add(p);n.Add(m);uv.Add(u);c.Add(k);return v.Count-1;}
   /// The game shows the side from which a triangle runs clockwise: every triangle follows its normals.
   public Block Done(string name,string mat){
    for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],d=t[i+2];if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[d]-v[a]),n[a]+n[b]+n[d])<0){t[i]=d;t[i+2]=a;}}
    return new Block{name=name,mat=mat,v=v.ToArray(),n=n.ToArray(),uv=uv.ToArray(),c=c.ToArray(),t=t.ToArray()};}
  }
  static readonly Color32 White=new Color32(255,255,255,255);
  static string Text(BinaryReader r){int k=r.ReadUInt16();return System.Text.Encoding.UTF8.GetString(r.ReadBytes(k));}
  static Vector3 V3(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  static Vector2 V2(BinaryReader r)=>new Vector2(r.ReadSingle(),r.ReadSingle());
  static Color32 C4(BinaryReader r)=>new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
  static int[] Ints(BinaryReader r,int n){var a=new int[n];for(int i=0;i<n;i++)a[i]=r.ReadInt32();return a;}

  /// find: the mesh of that name in the prefab of that aircraft, straight from the running game
  public static void Read(string file,Func<string,string,Mesh> find,List<Block> blocks,List<Hull> hulls){
   using(var r=new BinaryReader(new MemoryStream(File.ReadAllBytes(file)))){
    if(new string(r.ReadChars(4))!="VL6R"||r.ReadInt32()!=1)throw new InvalidDataException(Path.GetFileName(file)+" is not readable");
    var sources=new Source[r.ReadInt32()];
    for(int i=0;i<sources.Length;i++){var s=sources[i]=new Source{donor=Text(r),name=Text(r),points=r.ReadInt32()};s.indices=Ints(r,r.ReadByte());s.check=r.ReadSingle();}
    var motions=new Motion[r.ReadInt32()];for(int i=0;i<motions.Length;i++)motions[i]=new Motion(r);
    if(GameMesh.Possible)foreach(var s in sources){
     var m=find(s.donor,s.name);if(!m)throw new InvalidOperationException("the game has no part "+s.name);
     var g=GameMesh.Read(m);
     if(g.v.Length!=s.points||!g.sub.Select(x=>x.Length).SequenceEqual(s.indices)||Math.Abs(g.Check()-s.check)>.02*Math.Max(1,Math.Abs(s.check)*.05))throw new InvalidOperationException("the game's part "+s.name+" has changed, the VL-62 needs an update");
     s.mesh=g;}
    for(int k=r.ReadInt32();k>0;k--)blocks.Add(One(r,sources,motions));
    for(int k=r.ReadInt32();k>0;k--){var h=new Hull{name=Text(r)};int nv=r.ReadInt32(),nt=r.ReadInt32();h.v=new Vector3[nv];for(int i=0;i<nv;i++)h.v[i]=V3(r);h.t=Ints(r,nt);hulls.Add(h);}
   }}

  static Block One(BinaryReader r,Source[] sources,Motion[] motions){
   string name=Text(r),mat=Text(r);bool shaded=r.ReadByte()!=0,whole=true;var o=new Shape();
   GameMesh Of(int s){var m=sources[s].mesh;if(m==null)whole=false;return m;}
   Color32 Shade(GameMesh m,int i)=>shaded?m.c[i]:White;
   // game triangles that are used whole
   var groups=new (int s,int sub,int m,(int from,int count)[] runs)[r.ReadInt32()];
   for(int g=0;g<groups.Length;g++){int s=r.ReadUInt16(),sub=r.ReadByte(),m=r.ReadUInt16();var runs=new (int,int)[r.ReadInt32()];for(int i=0;i<runs.Length;i++)runs[i]=(r.ReadUInt16(),r.ReadUInt16());groups[g]=(s,sub,m,runs);}
   // points of theirs that we moved, or whose shading we turned
   var moved=new Dictionary<(int s,int m,int i),Shift>();
   for(int k=r.ReadInt32();k>0;k--){var at=(r.ReadUInt16(),r.ReadUInt16(),r.ReadUInt16());var x=new Shift{turned=r.ReadByte()!=0,by=V3(r)};if(x.turned)x.normal=V3(r);moved[at]=x;}
   var known=new Dictionary<(int,int,int),int>();
   foreach(var (s,sub,m,runs) in groups){
    var g=Of(s);if(g==null)continue;var how=motions[m];var from=g.sub[sub];
    foreach(var (first,count) in runs)for(int i=3*first;i<3*(first+count);i++){
     int p=from[i];var key=(s,m,p);
     if(!known.TryGetValue(key,out int at)){
      var v=how.Point(g.v[p]);var n=how.Normal(g.n[p]);if(moved.TryGetValue(key,out var x)){v+=x.by;if(x.turned)n=x.normal;}
      known[key]=at=o.Add(v,n,g.uv[p],Shade(g,p));}
     o.t.Add(at);}}
   // our own points, and points on the cut edge of a game triangle
   int own=o.v.Count;
   for(int k=r.ReadInt32();k>0;k--){
    int f=r.ReadByte();if(f==0){o.Add(V3(r),V3(r),V2(r),C4(r));continue;}
    var g=Of(r.ReadUInt16());var how=motions[r.ReadUInt16()];Vector3 v=default,n=Vector3.up;Vector2 uv=default;var c=White;
    if((f&3)==1){int i=r.ReadUInt16();if(g!=null){v=how.Point(g.v[i]);n=how.Normal(g.n[i]);uv=g.uv[i];c=Shade(g,i);}}
    else{
     int a=r.ReadUInt16(),b=r.ReadUInt16(),d=r.ReadUInt16();float wb=r.ReadSingle(),wd=r.ReadSingle(),wa=1-wb-wd;
     if(g!=null){v=how.Point(g.v[a]*wa+g.v[b]*wb+g.v[d]*wd);n=(how.Normal(g.n[a])*wa+how.Normal(g.n[b])*wb+how.Normal(g.n[d])*wd).normalized;uv=g.uv[a]*wa+g.uv[b]*wb+g.uv[d]*wd;
      if(shaded){Color x=g.c[a],y=g.c[b],z=g.c[d];c=x*wa+y*wb+z*wd;}}}
    if((f&4)!=0)v+=V3(r);if((f&8)!=0)n=V3(r);if((f&16)!=0)uv=V2(r);if((f&32)!=0)c=C4(r);
    o.Add(v,n,uv,c);}
   foreach(int i in Ints(r,3*r.ReadInt32()))o.t.Add(own+i);
   return whole?o.Done(name,mat):new Block{name=name,mat=mat,v=new Vector3[0],n=new Vector3[0],uv=new Vector2[0],c=new Color32[0],t=new int[0]};}
 }
}
