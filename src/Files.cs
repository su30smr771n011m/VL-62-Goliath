using System;using System.Collections.Generic;using System.IO;using System.Linq;using UnityEngine;
namespace Goliath {
 /// Meshes, collision hulls and textures that ship next to the DLL. All of it is our own work: what belongs to the game is taken from the game, see Recipe and Mixer.
 sealed class Block { public string name,mat; public Vector3[] v,n; public Vector2[] uv; public Color32[] c; public int[] t; }
 sealed class Hull { public string name; public Vector3[] v; public int[] t; }
 static class Files {
  public static string Folder; public static readonly List<Block> Blocks=new List<Block>(); public static readonly List<Hull> Hulls=new List<Hull>();
  static readonly Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();
  /// The shapes: ours from the file, those of the game from the prefabs of the running game.
  public static void Load(Func<string,string,Mesh> find){
   if(Blocks.Count>0)return;
   var blocks=new List<Block>();var hulls=new List<Hull>();Recipe.Read(Path.Combine(Folder,"VL62.mesh"),find,blocks,hulls);Blocks.AddRange(blocks);Hulls.AddRange(hulls);}
  public static bool Has(string name)=>File.Exists(Path.Combine(Folder,name+".tex"));
  const int Header=12;
  public static byte[] Bytes(string name){
   var a=File.ReadAllBytes(Path.Combine(Folder,name+".tex"));
   if(a[0]!='V'||a[1]!='T')throw new InvalidDataException(name+".tex is not readable");
   return a;}
  /// open: the numbers stay in memory, so that the sheet can be changed later
  public static Texture2D Make(string name,byte[] a,bool linear,bool open){
   int w=BitConverter.ToUInt16(a,4),h=BitConverter.ToUInt16(a,6),m=BitConverter.ToUInt16(a,8),f=BitConverter.ToUInt16(a,10);
   var t=new Texture2D(w,h,(TextureFormat)f,m,linear){name="VL62_"+name,anisoLevel=8,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
   t.LoadRawTextureData(Data(a));t.Apply(false,!open);return t;}
  static byte[] Data(byte[] a){var d=new byte[a.Length-Header];Buffer.BlockCopy(a,Header,d,0,d.Length);return d;}
  public static Texture2D Tex(string name,bool linear){
   if(cache.TryGetValue(name,out var t)&&t)return t;
   var a=Bytes(name);bool marked=Mixer.Marked(name);t=Make(name,a,linear,marked);
   if(marked){var d=Data(a);Mixer.Emblems(name,t,d);t.LoadRawTextureData(d);t.Apply(false,true);}
   cache[name]=t;return t;}
 }
}
