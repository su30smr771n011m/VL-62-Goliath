using System;using System.Collections.Generic;using System.IO;using System.IO.Compression;using System.Linq;using System.Threading.Tasks;using UnityEngine;using UnityEngine.AddressableAssets;using UnityEngine.ResourceManagement.AsyncOperations;
namespace Goliath {
 /// Paint for the parts that come from the game. The package holds our colours only; panel lines, dirt and stencils come from the
 /// Tarantula and Ibis sheets of the installed game, and both are put together here. The faction emblems on our own sheets come from the game too.
 static class Mixer {
  const int N=2048;
  /// The game's own Tarantula livery behind each of ours.
  static readonly Dictionary<string,string> Behind=new Dictionary<string,string>{{"bdfcamo","BDF Navy"},{"bdfgrey","BDF Navy"},{"palasov","BDF Navy"},{"hind","BDF Navy"},{"drab","BDF Olive Drab"},{"navy","BDF Navy"},{"desert","PALA Desert Digital"},{"black","PALA Black"}};
  /// Colour of the small stencils on our four own camouflages.
  static readonly Dictionary<string,Color32> Ink=new Dictionary<string,Color32>{{"bdfcamo",new Color32(176,176,166,255)},{"bdfgrey",new Color32(176,178,174,255)},{"palasov",new Color32(40,38,32,255)},{"hind",new Color32(34,33,28,255)}};
  sealed class Mark { public string sheet,skin; public int emblem,blur,x,y,w,h,degree; public bool mono; public float sat,mul,add; public Color32 colour; public Vector3 gain; public float[] across,down; public byte[] strength,shade; }
  sealed class Touch { public int[] at; public Color32[] paint; }
  sealed class Emblem { public int w,h; public Color32[] px; }
  sealed class Job { public string sheet,skin; public Texture2D target; public Task<byte[]> work; }

  static byte[] useV,useU; static (int x,int y,int w,int h,bool across)[] turns; static readonly Dictionary<string,Touch> touches=new Dictionary<string,Touch>(); static readonly List<Mark> marks=new List<Mark>(); static readonly Emblem[] emblems=new Emblem[4];
  static List<AircraftParameters.Livery> stock=new List<AircraftParameters.Livery>(); static Texture2D ibis;
  static readonly Dictionary<string,Texture2D> sheets=new Dictionary<string,Texture2D>(); static readonly Queue<Action> waiting=new Queue<Action>(); static Job now; static bool loading;
  static readonly float[] lin=new float[256]; static readonly byte[] back=new byte[8193];
  /// Without a graphics card there is no picture to read and nobody to see it.
  static bool Blind=>!GameMesh.Possible;

  /// Called once the game has loaded its aircraft: where to find the pictures.
  public static void Setup(AircraftParameters tarantula,Texture ibisSheet){
   stock=tarantula.liveries.ToList();ibis=ibisSheet as Texture2D;if(useV!=null)return;
   for(int i=0;i<256;i++)lin[i]=Linear(i);for(int i=0;i<back.Length;i++){double l=i/8192.0;back[i]=(byte)(255*(l<=.0031308?l*12.92:1.055*Math.Pow(l,1/2.4)-.055)+.5);}
   Read();if(Blind)return;
   var bdf=stock.First(x=>x.faction&&x.faction.factionName.StartsWith("Bos")).faction;var pala=stock.First(x=>x.faction&&!x.faction.factionName.StartsWith("Bos")).faction;
   var from=new[]{bdf.factionColorLogo,bdf.factionGrayscaleLogo,pala.factionColorLogo,pala.factionGrayscaleLogo};
   for(int i=0;i<4;i++)if(from[i]){var t=from[i].texture;emblems[i]=new Emblem{w=t.width,h=t.height,px=Pixels(t,0,0,t.width,t.height)};}
   var g=new GameObject("VL62 paint"){hideFlags=HideFlags.HideAndDontSave};UnityEngine.Object.DontDestroyOnLoad(g);g.AddComponent<Easel>();}

  static void Read(){
   var f=File.ReadAllBytes(Path.Combine(Files.Folder,"paint.bin"));if(f[0]!='V'||f[1]!='L'||BitConverter.ToInt32(f,4)!=1)throw new InvalidDataException("paint.bin is not readable");
   var raw=new byte[BitConverter.ToInt32(f,8)];using(var z=new DeflateStream(new MemoryStream(f,12,f.Length-12),CompressionMode.Decompress)){int n=0,k;while(n<raw.Length&&(k=z.Read(raw,n,raw.Length-n))>0)n+=k;}
   using(var r=new BinaryReader(new MemoryStream(raw))){
    string Text(){int k=r.ReadUInt16();return System.Text.Encoding.UTF8.GetString(r.ReadBytes(k));}
    float[] Floats(int n){var a=new float[n];for(int i=0;i<n;i++)a[i]=r.ReadSingle();return a;}
    useV=r.ReadBytes(N*N);useU=r.ReadBytes(N*N);
    turns=new (int,int,int,int,bool)[r.ReadInt32()];for(int i=0;i<turns.Length;i++)turns[i]=(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadByte()!=0);
    for(int k=r.ReadInt32();k>0;k--){var name=Text();int n=r.ReadInt32();var t=new Touch{at=new int[n],paint=new Color32[n]};for(int i=0;i<n;i++)t.at[i]=r.ReadInt32();for(int i=0;i<n;i++)t.paint[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());touches[name]=t;}
    for(int k=r.ReadInt32();k>0;k--){
     var m=new Mark{sheet=Text(),skin=Text(),emblem=r.ReadByte(),mono=r.ReadByte()!=0,sat=r.ReadSingle(),mul=r.ReadSingle(),add=r.ReadSingle(),colour=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255),gain=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),blur=r.ReadByte(),x=r.ReadInt32(),y=r.ReadInt32(),w=r.ReadInt32(),h=r.ReadInt32(),degree=r.ReadByte()};
     int c=(m.degree+1)*(m.degree+2)/2;m.across=Floats(c);m.down=Floats(c);m.strength=r.ReadBytes(m.w*m.h);m.shade=r.ReadBytes(m.w*m.h);marks.Add(m);}
   }}

  static float Linear(float c){c/=255;return c<=.04045f?c/12.92f:(float)Math.Pow((c+.055)/1.055,2.4);}
  static byte Srgb(float l)=>back[l<=0?0:l>=1?8192:(int)(l*8192+.5f)];

  /// The numbers of a picture as it is stored, one to one, through a render target.
  static Color32[] Pixels(Texture t,int x,int y,int w,int h){
   var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var was=RenderTexture.active;
   Graphics.Blit(t,rt,new Vector2((float)w/t.width,(float)h/t.height),new Vector2((float)x/t.width,(float)y/t.height));
   RenderTexture.active=rt;var o=new Texture2D(w,h,TextureFormat.RGBA32,false,false);o.ReadPixels(new Rect(0,0,w,h),0,0,false);RenderTexture.active=was;RenderTexture.ReleaseTemporary(rt);
   var px=o.GetPixels32();UnityEngine.Object.Destroy(o);return px;}

  // ---- emblems

  /// Puts the game's emblem on a piece of a sheet. px holds w x h points, the lower left one lies at x, y of the sheet.
  static void Stamp(Mark m,Color32[] px,int x0,int y0,int w){
   var e=emblems[m.emblem];if(e==null)return;
   // the emblem in our tone, softened as far as it gets smaller, colour and strength
   var col=new Vector3[e.w*e.h];var al=new float[e.w*e.h];
   for(int i=0;i<al.Length;i++){var c=e.px[i];float g=(c.r+c.g+c.b)/3f,a=c.a/255f;if(m.mono){al[i]=Mathf.Clamp01(g/255f*1.25f+.10f)*a;continue;}al[i]=a;col[i]=new Vector3(((c.r-g)*m.sat+g)*m.mul+m.add,((c.g-g)*m.sat+g)*m.mul+m.add,((c.b-g)*m.sat+g)*m.mul+m.add);}
   if(m.blur>1){
    int b=m.blur,l=b/2;var c2=new Vector3[col.Length];var a2=new float[al.Length];
    for(int y=0;y<e.h;y++)for(int x=0;x<e.w;x++){var s=Vector3.zero;float a=0;for(int j=0;j<b;j++)for(int i=0;i<b;i++){int k=Mathf.Clamp(y+j-l,0,e.h-1)*e.w+Mathf.Clamp(x+i-l,0,e.w-1);s+=col[k];a+=al[k];}c2[y*e.w+x]=s/(b*b);a2[y*e.w+x]=a/(b*b);}
    col=c2;al=a2;}
   var flat=new Vector3(Linear(m.colour.r),Linear(m.colour.g),Linear(m.colour.b));
   for(int y=0;y<m.h;y++)for(int x=0;x<m.w;x++){
    int k=y*m.w+x;if(m.strength[k]==0)continue;
    // where in the emblem this point lies: a polynomial, because the skin is curved
    float u=x/128f,v=y/128f,ex=0,ey=0,pu=1;for(int a=0,c=0;a<=m.degree;a++,pu*=u){float pv=pu;for(int b=0;b<=m.degree-a;b++,c++,pv*=v){ex+=m.across[c]*pv;ey+=m.down[c]*pv;}}
    ey=e.h-1-ey;int ix=Mathf.FloorToInt(ex),iy=Mathf.FloorToInt(ey);float fx=ex-ix,fy=ey-iy,sa=0;var sc=Vector3.zero;
    for(int j=0;j<2;j++)for(int i=0;i<2;i++){int qx=ix+i,qy=iy+j;if(qx<0||qy<0||qx>=e.w||qy>=e.h)continue;float t=(i==0?1-fx:fx)*(j==0?1-fy:fy);sa+=al[qy*e.w+qx]*t;sc+=col[qy*e.w+qx]*t;}
    float on=sa*m.strength[k]/255f;if(on<.002f)continue;
    var to=m.mono?flat:new Vector3(Linear(sc.x),Linear(sc.y),Linear(sc.z));to=Vector3.Scale(to,m.gain)*(m.shade[k]/128f);
    int p=(m.y+y-y0)*w+m.x+x-x0;var o=px[p];px[p]=new Color32(Srgb(lin[o.r]*(1-on)+to.x*on),Srgb(lin[o.g]*(1-on)+to.y*on),Srgb(lin[o.b]*(1-on)+to.z*on),255);}}

  static IEnumerable<Mark> On(string name)=>marks.Where(m=>m.sheet!="V"&&m.sheet+"_"+m.skin==name);
  public static bool Marked(string name)=>!Blind&&On(name).Any();
  /// Fins, wings and hull are our own sheets. If one carries an emblem, it gets painted in before the sheet is used.
  public static void Emblems(string name,Texture2D t,byte[] data){
   foreach(var m in On(name)){
    int x=m.x/64*64,y=m.y/64*64,w=(m.x+m.w+63)/64*64-x,h=(m.y+m.h+63)/64*64-y;var px=Pixels(t,x,y,w,h);Stamp(m,px,x,y,w);Bc7.Patch(data,t.width,px,x,y,w,h);}}

  // ---- the two sheets of the game

  /// The sheet for this livery. Until it is mixed, our plain colours stand in, or null: then the game's own livery stays on for a moment.
  public static Texture2D Sheet(string sheet,string skin){
   string name=sheet+"_"+skin;if(sheets.TryGetValue(name,out var t))return t;
   bool ours=sheet=="U"||Ink.ContainsKey(skin);
   if(ours){var a=Files.Bytes(name);t=Files.Make(name,a,false,true);}
   sheets[name]=t;if(!Blind)waiting.Enqueue(()=>Begin(sheet,skin,t));return t;}

  /// Every frame: one sheet at a time.
  static void Tick(){
   if(now!=null){
    if(!now.work.IsCompleted)return;var j=now;now=null;
    if(j.work.IsFaulted){Plugin.Log.LogError(j.sheet+"_"+j.skin+" stays plain: "+j.work.Exception.GetBaseException());return;}
    bool first=!j.target;if(first)j.target=new Texture2D(N,N,TextureFormat.BC7,Levels,false){name="VL62_"+j.sheet+"_"+j.skin,anisoLevel=8,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
    j.target.LoadRawTextureData(j.work.Result);j.target.Apply(false,true);sheets[j.sheet+"_"+j.skin]=j.target;if(first)Paint.Again(j.skin);}
   if(!loading&&waiting.Count>0)waiting.Dequeue()();}
  sealed class Easel:MonoBehaviour { void Update()=>Tick(); }
  const int Levels=12;

  static void Begin(string sheet,string skin,Texture2D t){
   if(sheet=="U"){if(!ibis){Plugin.Log.LogWarning("no Ibis sheet, engine deck stays plain");return;}Start(sheet,skin,t,Pixels(ibis,0,0,N,N));return;}
   var from=stock.FirstOrDefault(x=>x.name==Behind[skin]);if(from==null){Plugin.Log.LogWarning("the game has no livery "+Behind[skin]+", the body stays plain");return;}
   loading=true;Addressables.LoadAssetAsync<LiveryData>(from.assetReference.RuntimeKey).Completed+=h=>{
    loading=false;
    try{if(h.Status==AsyncOperationStatus.Succeeded&&h.Result&&h.Result.Texture)Start(sheet,skin,t,Pixels(h.Result.Texture,0,0,N,N));else Plugin.Log.LogWarning("the livery "+from.name+" did not load, the body stays plain");}
    catch(Exception e){Plugin.Log.LogError(e);}
    Addressables.Release(h);};}

  static void Start(string sheet,string skin,Texture2D t,Color32[] game){
   var ours=t?Pixels(t,0,0,N,N):null;
   now=new Job{sheet=sheet,skin=skin,target=t,work=Task.Run(()=>{
    if(sheet=="U")Deck(game,ours,skin=="black"?.6f:1);
    else if(ours==null)TouchUp(game,touches[skin]);
    else{foreach(var m in marks)if(m.sheet=="V"&&m.skin==skin)Stamp(m,ours,0,0,N);Body(game,ours,Ink[skin]);}
    return Bc7.Sheet(ours??game,N,N);})};}

  /// Tarantula, one of the game's own liveries: old markings out, a shadow gap round the warning domes.
  static void TouchUp(Color32[] game,Touch t){
   for(int i=0;i<t.at.Length;i++){var g=game[t.at[i]];var p=t.paint[i];float a=p.a/255f;game[t.at[i]]=new Color32(Srgb(lin[g.r]*a+lin[p.r]),Srgb(lin[g.g]*a+lin[p.g]),Srgb(lin[g.b]*a+lin[p.b]),255);}}

  static float Light(Color32 c)=>.30f*lin[c.r]+.55f*lin[c.g]+.15f*lin[c.b];

  /// Ibis: our colour, as light or dark as the grey sheet of the game at that point. Lamps, rubber and grilles keep the game's colours. The result goes to ours.
  static void Deck(Color32[] game,Color32[] ours,float dark){
   foreach(var (x,y,w,h,across) in turns){var o=new Color32[w*h];for(int j=0;j<h;j++)for(int i=0;i<w;i++)o[j*w+i]=game[(y+(across?j:h-1-j))*N+x+(across?w-1-i:i)];for(int j=0;j<h;j++)Array.Copy(o,j*w,game,(y+j)*N+x,w);}
   var tone=new float[766];const float middle=319;for(int i=0;i<766;i++){float q=Mathf.Min(i/middle,1.6f);tone[i]=(.30f*Linear(111*q)+.55f*Linear(120*q)+.15f*Linear(118*q))/(.30f*Linear(111)+.55f*Linear(120)+.15f*Linear(118));}
   Parallel.For(0,N,y=>{for(int i=y*N;i<y*N+N;i++){
    var g=game[i];int sum=g.r+g.g+g.b,most=Math.Max(g.r,Math.Max(g.g,g.b)),least=Math.Min(g.r,Math.Min(g.g,g.b));
    if(useU[i]==2)continue;
    if(most-least>38||sum>600||sum<114){ours[i]=new Color32((byte)(g.r*dark),(byte)(g.g*dark),(byte)(g.b*dark),255);continue;}
    float t=tone[sum];var p=ours[i];ours[i]=new Color32(Srgb(lin[p.r]*t),Srgb(lin[p.g]*t),Srgb(lin[p.b]*t),255);}});}

  /// Tarantula: our colour with the shading of the game's navy livery. Its stencils come back in our ink, its markings do not. The result goes to ours.
  static void Body(Color32[] game,Color32[] ours,Color32 ink){
   // the local middle colour, on every eighth point: what stands out from it is a line or a letter
   const int G=N/8+2;var mid=new Color32[G*G];
   Parallel.For(0,G,j=>{var n=new int[3][]{new int[256],new int[256],new int[256]};
    for(int i=0;i<G;i++){int cy=Math.Min(j*8,N-1),cx=Math.Min(i*8,N-1),count=0;
     // a marking that goes does not count, unless there is hardly anything else
     for(int pass=0;pass<2&&count<40;pass++){count=0;foreach(var a in n)Array.Clear(a,0,256);
      for(int y=Math.Max(cy-20,0);y<=Math.Min(cy+20,N-1);y+=2)for(int x=Math.Max(cx-20,0);x<=Math.Min(cx+20,N-1);x+=2){int at=y*N+x;if(pass==0&&useV[at]==3)continue;var c=game[at];n[0][c.r]++;n[1][c.g]++;n[2][c.b]++;count++;}}
     byte Half(int[] a){int s=0,k=0;while((s+=a[k])*2<count)k++;return (byte)k;}
     mid[j*G+i]=new Color32(Half(n[0]),Half(n[1]),Half(n[2]),255);}});
   Vector3 Middle(int x,int y){int i=x>>3,j=y>>3;float a=(y&7)/8f,b=(x&7)/8f;Color32 p=mid[j*G+i],q=mid[j*G+i+1],r=mid[(j+1)*G+i],s=mid[(j+1)*G+i+1];float P=(1-a)*(1-b),Q=(1-a)*b,R=a*(1-b),S=a*b;return new Vector3(p.r*P+q.r*Q+r.r*R+s.r*S,p.g*P+q.g*Q+r.g*R+s.g*S,p.b*P+q.b*Q+r.b*R+s.b*S);}
   var off=new byte[N*N];
   Parallel.For(0,N,y=>{for(int x=0;x<N;x++){var m=Middle(x,y);var g=game[y*N+x];off[y*N+x]=(byte)Math.Min(255,Math.Max(Math.Abs(g.r-m.x),Math.Max(Math.Abs(g.g-m.y),Math.Abs(g.b-m.z)))+.5f);}});
   float bright=Light(new Color32(109,119,117,255));float ir=lin[ink.r],ig=lin[ink.g],ib=lin[ink.b];
   Parallel.For(0,N,y=>{for(int x=0;x<N;x++){
    // 0: our paint with the stencils, 1: the game's colour, 2: our paint as it is, 3: our paint, the marking goes, 4: our paint, there is no marking
    int i=y*N+x;var g=game[i];int use=useV[i];if(use==1){ours[i]=g;continue;}if(use==2)continue;
    bool near=use==3;if(use==0)for(int b=Math.Max(0,y-1);b<=Math.Min(N-1,y+1)&&!near;b++)for(int a=Math.Max(0,x-1);a<=Math.Min(N-1,x+1);a++)if(off[b*N+a]>20){near=true;break;}
    float t;if(near){var m=Middle(x,y);t=.30f*Linear(m.x)+.55f*Linear(m.y)+.15f*Linear(m.z);}else t=Light(g);t=Mathf.Min(t/bright,2.2f);
    var p=ours[i];float r=lin[p.r]*t,gr=lin[p.g]*t,bl=lin[p.b]*t;
    if(near&&use==0){float k=Mathf.Clamp01((off[i]-14)/26f)*.85f;if(k>0){bool own=Math.Max(g.r,Math.Max(g.g,g.b))-Math.Min(g.r,Math.Min(g.g,g.b))>40;r+=((own?lin[g.r]*.95f:ir)-r)*k;gr+=((own?lin[g.g]*.95f:ig)-gr)*k;bl+=((own?lin[g.b]*.95f:ib)-bl)*k;}}
    ours[i]=new Color32(Srgb(r),Srgb(gr),Srgb(bl),255);}});}
 }
}
