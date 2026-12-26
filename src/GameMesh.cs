using System;using System.Collections.Generic;using System.Linq;using UnityEngine;using UnityEngine.Rendering;
namespace Goliath {
 /// One mesh of the installed game. The game keeps no readable copy in memory, so the numbers come back from the graphics card.
 sealed class GameMesh {
  public Vector3[] v,n; public Vector2[] uv; public Color32[] c; public int[][] sub;

  /// False on a server without a graphics card: there is nothing to look at there anyway.
  public static bool Possible=>SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null;

  public static GameMesh Read(Mesh m){
   int count=m.vertexCount;var streams=new byte[m.vertexBufferCount][];
   for(int s=0;s<streams.Length;s++)using(var b=m.GetVertexBuffer(s)){streams[s]=new byte[b.count*b.stride];b.GetData(streams[s]);}
   byte[] index;bool wide=m.indexFormat==IndexFormat.UInt32;
   using(var b=m.GetIndexBuffer()){index=new byte[b.count*b.stride];b.GetData(index);}

   float[] Floats(VertexAttribute a,int size){
    if(!m.HasVertexAttribute(a))return null;
    if(m.GetVertexAttributeFormat(a)!=VertexAttributeFormat.Float32)throw new NotSupportedException(m.name+": "+a+" is stored as "+m.GetVertexAttributeFormat(a));
    int s=m.GetVertexAttributeStream(a),at=m.GetVertexAttributeOffset(a),stride=m.GetVertexBufferStride(s);var o=new float[count*size];
    for(int i=0;i<count;i++)Buffer.BlockCopy(streams[s],i*stride+at,o,i*size*4,size*4);
    return o;}

   var g=new GameMesh{v=new Vector3[count],n=new Vector3[count],uv=new Vector2[count],c=new Color32[count],sub=new int[m.subMeshCount][]};
   var p=Floats(VertexAttribute.Position,3);var q=Floats(VertexAttribute.Normal,3);var t=Floats(VertexAttribute.TexCoord0,2);
   bool tint=m.HasVertexAttribute(VertexAttribute.Color)&&m.GetVertexAttributeFormat(VertexAttribute.Color)==VertexAttributeFormat.UNorm8;
   int cs=tint?m.GetVertexAttributeStream(VertexAttribute.Color):0,ca=tint?m.GetVertexAttributeOffset(VertexAttribute.Color):0,cd=tint?m.GetVertexBufferStride(cs):0;
   for(int i=0;i<count;i++){
    g.v[i]=new Vector3(p[3*i],p[3*i+1],p[3*i+2]);if(q!=null)g.n[i]=new Vector3(q[3*i],q[3*i+1],q[3*i+2]);if(t!=null)g.uv[i]=new Vector2(t[2*i],t[2*i+1]);
    if(tint){int k=i*cd+ca;var d=streams[cs];g.c[i]=new Color32(d[k],d[k+1],d[k+2],d[k+3]);}else g.c[i]=new Color32(255,255,255,255);}
   for(int s=0;s<g.sub.Length;s++){
    var d=m.GetSubMesh(s);var o=new int[d.indexCount];
    for(int i=0;i<o.Length;i++)o[i]=d.baseVertex+(wide?BitConverter.ToInt32(index,4*(d.indexStart+i)):BitConverter.ToUInt16(index,2*(d.indexStart+i)));
    g.sub[s]=o;}
   return g;}

  /// One number over all texture coordinates. It only stays the same while the points are the ones we know, in the order we know.
  public double Check(){
   double s=0;int count=uv.Length;Func<int,double> w=i=>((long)i*7919%1009+1)/1009.0;
   for(int i=0;i<count;i++)s+=uv[i].x*w(i)+uv[i].y*w(count-1-i);
   return s;}
 }
}
