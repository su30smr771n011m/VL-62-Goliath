using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using TMPro;using UnityEngine;using UnityEngine.UI;
using Obj=UnityEngine.Object;
namespace Goliath {
 /// The cockpit screens of the VL-62. All pages lie on one sheet, each with the proportions of the glass it is shown on, and the glass gets its own places on that sheet. The game's own screen object stays underneath: its start-up film, its radar returns and its cameras keep working.
 sealed class Panels:MonoBehaviour {
  /// Which page lies where.
  sealed class Layout {public float W,H;public (string name,float x,float y,float w,float h)[] Pages;public (string name,float x,float y,float w,float h) At(string n)=>Pages.First(p=>p.name==n);
   static readonly Layout side=new Layout{W=1400,H=792,Pages=new[]{("Map",0f,0f,600f,396f),("Flight",600,0,600,396),("Stores",0,396,600,396),("Left",600,396,300,147),("Main",900,396,300,147),("Right",600,543,300,147),("Rotor",900,543,300,147),("Airframe",1200,0,200,272)}};
   public static Layout Of(Craft c)=>side;}
  const float Sharp=1.8f;
  /// The sheet is as sharp as the monitor allows and never larger than it: the game shares one size between all its cameras for the in-between pictures, and a sheet taller or wider than the monitor breaks its clouds on every frame.
  internal static Func<Vector2> Monitor=()=>new Vector2(UnityEngine.Screen.width,UnityEngine.Screen.height);
  static float Fit(Layout plan){var m=Monitor();return Mathf.Min(Sharp,Mathf.Min(m.x/plan.W,m.y/plan.H));}
  RenderTexture film;Material glass,stockGlass;Mesh face,stockFace;Renderer pane;Camera eye;Aircraft air;readonly List<Page> pages=new List<Page>();float next;int beat;bool ready;Craft craft;

  // ---- once, on the prefab ----
  public static void Prepare(GameObject g,Craft craft){
   var plan=Layout.Of(craft);float tall=plan.At("Map").h;
   var tac=g.GetComponent<TacScreen>();var canvas=Graft.Get<Canvas>(tac,"canvas");var root=canvas.transform;var boot=g.GetComponentInChildren<BootHandler>(true);var on=new List<GameObject>();var node=new Dictionary<string,RectTransform>();
   foreach(var s in plan.Pages){var r=Kit.Node(root,"VL62 "+s.name,s.x,s.y,s.w,s.h);r.gameObject.AddComponent<Canvas>();r.gameObject.AddComponent<CanvasGroup>();r.gameObject.AddComponent<RectMask2D>();node[s.name]=r;on.Add(r.gameObject);}
   // what the game keeps feeding by itself: radar returns, missile and radar warnings, both cameras
   var layer=Graft.Get<Transform>(tac,"iconLayer");var centre=layer.parent;float k=centre.localScale.x*centre.parent.localScale.x*MapPage.Ring/180f;centre.SetParent(node["Map"],false);centre.localScale=Vector3.one*k;centre.name="returns";
   foreach(var f in new[]{"targetCamDisplay","landingCamDisplay"}){var c=(RectTransform)Graft.Get<GameObject>(tac,f).transform;var z=c.rect.size;if(z.x<1)z=c.sizeDelta;c.SetParent(node["Map"],false);const float edge=7;float m=(600-2*edge)/z.x;Kit.Put(c,edge,tall/2-z.y*m/2,z.x,z.y);c.localScale=new Vector3(m,m,1);
    // a dark edge that comes and goes with the picture, so that no map shows beside it
    var rim=Kit.Ink(c,"edge");rim.gameObject.AddComponent<Edge>().size=z;}
   if(boot){var b=Kit.Node(root,"VL62 start-up",0,0,1200,396);boot.transform.SetParent(b,false);b.localScale=new Vector3(1.17f,1.08f*tall/396,1);b.SetAsLastSibling();Graft.Set(boot,"bootObjects",on);}
   var old=root.Find("MainRight");var flight=node["Flight"];
   // middle screen: the same three blocks as before, with the room the dead stores panel took
   Block(old.Find("StatusPanel"),flight,5,5,1.245f);var gauges=old.Find("StatusGauges");Block(gauges,flight,416,1.5f,.644f);var th=gauges.Find("Throttle/Title Throttle");if(th){th.GetComponent<TextMeshProUGUI>().text="COLLECTIVE";((RectTransform)th).anchoredPosition=new Vector2(-9,129.4f);th.localScale=new Vector3(.53f,.53f,1);}
   // a vehicle can have a long name: it gets smaller instead of running into the ball
   var arm=flight.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t=>t.name=="WeaponName");if(arm){arm.enableAutoSizing=true;arm.fontSizeMax=arm.fontSize;arm.fontSizeMin=6;arm.textWrappingMode=TextWrappingModes.NoWrap;}
   var fly=(RectTransform)old.Find("BasicFlightInstrument");fly.SetParent(flight,false);Kit.Put(fly,FlightPage.Mid-103,5,206,386);fly.Find("Horizon").gameObject.SetActive(false);
   Pin(fly.Find("Heading"),103,21,.66f);Pin(fly.Find("Airspeed"),103,62,.80f);Pin(fly.Find("ClimbRate"),103,268,.72f);Pin(fly.Find("RadarAlt"),103,298,.86f);
   foreach(var (n,x,label,lx) in new[]{("VerticalLadder",186.5f,"VSI",-3f),("AoAlLadder",19.5f,"AoA",3f)}){var l=fly.Find(n);Pin(l,x,FlightPage.Ball-5,1.42f);((RectTransform)l.Find(label)).anchoredPosition=new Vector2(lx,63);}
   // the strip: the game's engine panels, dials in the middle and nothing on top of each other
   var panel=root.Find("TelemetryPanel");foreach(var (n,to) in new[]{("FL","Left"),("FR","Main"),("RL","Right"),("RR","Rotor")}){
    var e=(RectTransform)panel.Find("TelemetryTurbine_"+n);e.SetParent(node[to],false);Kit.Put(e,1.5f,1.5f,297,144);bool rotor=n=="RR";
    foreach(var (d,x) in new[]{("RPMGauge1",rotor?50f:78f),("PowerGauge1",rotor?146f:222f)}){var g1=e.Find(d);Pin(g1,x+(rotor?8:4),74,rotor?.78f:.84f);foreach(var t in g1.GetComponentsInChildren<TextMeshProUGUI>(true))if(t.name=="reading")((RectTransform)t.transform).anchoredPosition=new Vector2(-50,47);}
    Text(e.Find("Title"),10,4,rotor?90:170,20,-1);Text(e.Find("status"),rotor?84:150,4,rotor?112:137,20,1);}
   foreach(Transform t in root)if(t.name=="MainLeft"||t.name=="MainRight"||t.name=="TelemetryPanel"||t.name.EndsWith("ScreenBorder"))t.gameObject.SetActive(false);
   var sc=root.GetComponent<CanvasScaler>();if(sc){sc.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;sc.scaleFactor=Sharp;}
   g.AddComponent<Panels>();}
  /// A whole block of the stock screen, bigger or smaller, by its top left corner.
  static void Block(Transform t,Transform to,float x,float y,float scale){var r=(RectTransform)t;var s=r.sizeDelta;r.SetParent(to,false);Kit.Put(r,x,y,s.x,s.y);r.localScale=new Vector3(scale,scale,1);}
  /// One part of a block, by its middle.
  static void Pin(Transform t,float x,float y,float scale){var r=(RectTransform)t;r.anchorMin=r.anchorMax=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.localScale=new Vector3(scale,scale,1);}
  static void Text(Transform t,float x,float y,float w,float h,int align){var q=t.GetComponent<TextMeshProUGUI>();float s=.43f;Kit.Put((RectTransform)t,x,y,w/s,h/s);t.localScale=new Vector3(s,s,1);q.alignment=align<0?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.MidlineRight;q.textWrappingMode=TextWrappingModes.NoWrap;q.overflowMode=TextOverflowModes.Overflow;}

  // ---- in the aircraft ----
  void Awake(){
   try{
    var tac=GetComponent<TacScreen>();air=SceneSingleton<CombatHUD>.i?SceneSingleton<CombatHUD>.i.aircraft:null;if(!air){Plugin.Log.LogWarning("cockpit screens without an aircraft");return;}
    craft=Craft.Of(air);var plan=Layout.Of(craft);float sharp=Fit(plan);film=new RenderTexture((int)(plan.W*sharp),(int)(plan.H*sharp),24,RenderTextureFormat.ARGB32){name="VL62 screens",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,anisoLevel=8,wrapMode=TextureWrapMode.Clamp};film.Create();
    eye=Graft.Get<Camera>(tac,"cam");eye.targetTexture=film;var sc=Graft.Get<Canvas>(tac,"canvas").GetComponent<CanvasScaler>();if(sc)sc.scaleFactor=sharp;var ck=GetComponentInParent<Cockpit>();var r=Graft.Get<Renderer>(ck,"tacScreenRender");
    glass=new Material(r.sharedMaterial);foreach(var n in glass.GetTexturePropertyNames())if(glass.GetTexture(n) is RenderTexture)glass.SetTexture(n,film);pane=r;stockGlass=r.sharedMaterial;stockFace=r.GetComponent<MeshFilter>().sharedMesh;r.sharedMaterial=glass;Graft.Set(tac,"screenMaterial",glass);r.GetComponent<MeshFilter>().sharedMesh=face=Glass(plan);
    var stock=transform.Find("Canvas/MainLeft/TimeObject/time");Kit.Theme(stock.GetComponent<TextMeshProUGUI>());
    var root=Graft.Get<Canvas>(tac,"canvas").transform;RectTransform N(string n)=>(RectTransform)root.Find("VL62 "+n);
    void Add(Func<Page> make){try{pages.Add(make());}catch(Exception e){Plugin.Log.LogError("a cockpit page is missing: "+e);}}
    Add(()=>new MapPage(N("Map"),air,tac));Add(()=>new StoresPage(N("Stores"),air));Add(()=>new FlightPage(N("Flight"),air));
    Add(()=>new FanPage(N("Rotor"),air));Add(()=>new AirframePage(N("Airframe"),air));ready=true;}
   catch(Exception e){Plugin.Log.LogError("cockpit screens: "+e);}}
  /// Twenty times a second like the instruments of the game, and only while someone sits in front of them.
  void Update(){
   if(!ready||!air)return;
   // the game puts its error picture on the glass when the cockpit is shot off; that one belongs on the stock panes
   if(!pane||pane.sharedMaterial!=glass){ready=false;if(pane)pane.GetComponent<MeshFilter>().sharedMesh=stockFace;return;}
   bool seen=CameraStateManager.cameraMode==CameraMode.cockpit;if(eye.enabled!=seen)eye.enabled=seen;if(!seen||Time.unscaledTime<next)return;next=Time.unscaledTime+.05f;beat++;
   for(int i=0;i<pages.Count;i++)pages[i].Run((beat+i)%5==0);}
  /// The wreck gets the stock screens back.
  void OnDestroy(){foreach(var p in pages)p.Gone();if(pane){if(pane.sharedMaterial==glass)pane.sharedMaterial=stockGlass;pane.GetComponent<MeshFilter>().sharedMesh=stockFace;}if(film){if(eye)eye.targetTexture=null;film.Release();Destroy(film);}if(glass)Destroy(glass);if(face)Destroy(face);}
  /// The eight panes of the panel, where the VL-49 has them.
  static Mesh Glass(Layout plan){
   float W=plan.W,H=plan.H;   var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
   void Pane(string n,float x0,float x1,float y1,float z1,float y0,float z0){var s=plan.At(n);int a=v.Count;v.Add(new Vector3(x0,y1,z1));v.Add(new Vector3(x1,y1,z1));v.Add(new Vector3(x1,y0,z0));v.Add(new Vector3(x0,y0,z0));
    float l=(s.x+.4f)/W,r=(s.x+s.w-.4f)/W,o=1-(s.y+.4f)/H,b=1-(s.y+s.h-.4f)/H;u.Add(new Vector2(l,o));u.Add(new Vector2(r,o));u.Add(new Vector2(r,b));u.Add(new Vector2(l,b));t.AddRange(new[]{a,a+1,a+2,a,a+2,a+3});}
   Pane("Map",-.5161f,-.2185f,.4391f,1.5279f,.2464f,1.4918f);Pane("Flight",-.1485f,.1485f,.4392f,1.5279f,.2463f,1.4918f);Pane("Stores",.2185f,.5161f,.4391f,1.5279f,.2464f,1.4918f);
   int i=0;foreach(var n in new[]{"Left","Main","Right","Rotor"}){float x=new[]{-.3614f,-.1857f,-.01f,.1658f}[i++];Pane(n,x,x+.1584f,.2035f,1.4843f,.1273f,1.47f);}
   Pane("Airframe",-.0455f,.0455f,.0298f,1.3601f,-.0175f,1.2455f);
   var m=new Mesh{name="VL62_screens"};m.SetVertices(v);m.SetUVs(0,u);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;}
 }
 /// Built when the picture first appears, because drawn lines are not kept in a prefab.
 sealed class Edge:MonoBehaviour {public Vector2 size;void OnEnable(){var i=GetComponent<Ink>();if(!i)return;var s=transform.parent?((RectTransform)transform.parent).rect.size:size;i.Wipe();i.Frame(-5,-5,s.x+10,s.y+10,10,Color.black).Show();}}
 abstract class Page {
  protected readonly RectTransform R;protected readonly Aircraft A;int bad;
  protected Page(RectTransform r,Aircraft a){R=r;A=a;}
  protected abstract void Quick();protected virtual void Calm(){} public virtual void Gone(){}
  public void Run(bool calm){if(bad>3)return;try{if(calm)Calm();Quick();}catch(Exception e){if(++bad>3)Plugin.Log.LogError("cockpit page "+R.name+" stopped: "+e);else if(bad==1)Plugin.Log.LogWarning("cockpit page "+R.name+": "+e);}}
  /// Large areas are kept darker than lines, or they outshine everything beside them.
  protected static Color Bar(Tone t){var c=Kit.C(t);return new Color(c.r*.72f,c.g*.72f,c.b*.72f,1);}
  protected static string Num(float v,string f="F0")=>v.ToString(f,CultureInfo.InvariantCulture);
 }
 /// Left screen: the ground below, turned so that up is ahead, with everything our side knows about on it. Twenty kilometres to the ring, farther out when the target is farther away, four with the wheels down.
 sealed class MapPage:Page {
  public const float Ring=256;const float X=300,Y=300,Side=432;float range;float U=>Ring/range;
  readonly TacScreen tac;readonly Transform layer;readonly Image scan;readonly RawImage ground;readonly RectTransform rose,things;readonly Ink marks;readonly TextMeshProUGUI clock,heading,outer,home,homeAt,goal,goalAt;readonly Lamp radar;readonly TextMeshProUGUI[] marksAt=new TextMeshProUGUI[4];readonly RectTransform goalBox;
  readonly List<Image> pool=new List<Image>();readonly List<UnitMapIcon> near=new List<UnitMapIcon>();readonly List<Airbase> bases=new List<Airbase>();readonly Texture whole;readonly RenderTexture half;readonly float T;readonly Vector2 size=Vector2.one*81920;Airbase nearest;Vector2 at;float turn;
  public MapPage(RectTransform r,Aircraft a,TacScreen t):base(r,a){
   T=r.sizeDelta.y;tac=t;layer=Graft.Get<Transform>(t,"iconLayer");scan=Graft.Get<Image>(t,"scanLine");var returns=layer.parent;var cams=new[]{"targetCamDisplay","landingCamDisplay"}.Select(n=>Graft.Get<GameObject>(t,n).transform).ToArray();
   var g=Centre(r,"ground",X,Y,Side*2,Side*2);ground=g.gameObject.AddComponent<RawImage>();ground.raycastTarget=false;var ms=NetworkSceneSingleton<LevelInfo>.i?NetworkSceneSingleton<LevelInfo>.i.LoadedMapSettings:null;
   if(ms&&ms.MapImage){whole=ms.MapImage.texture;size=ms.MapSize;float big=Mathf.Max(size.x,size.y);const RenderTextureFormat fmt=RenderTextureFormat.ARGB32;/* never RGB565: with mip levels it makes DirectX 12 drop the graphics card, and the game crashes on FLY */half=new RenderTexture(Mathf.Min(whole.width/2,4096),Mathf.Min(whole.height/2,4096),0,fmt){name="VL62 map",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};Graphics.Blit(whole,half);}
   var c=Kit.C(Tone.Clear);ground.color=new Color(c.r*.95f,c.g*.95f,c.b*.95f,1);ground.enabled=whole;
   var fix=Kit.Ink(r,"rings");var l=Kit.C(Tone.Line);var stock=t.transform.Find("Canvas/MainLeft/Radar");var over=stock?stock.GetComponent<Image>():null;if(over&&over.sprite){float z=Ring*512/250;var o2=Kit.Pic(r,over.sprite,X-z/2,Y-z/2,z,z,Tone.Line);o2.material=over.material;}else fix.Arc(X,Y,Ring,0,360,1.6f,l).Arc(X,Y,Ring/2,0,360,1.2f,l).Show();
   rose=Kit.Pivot(r,"rose",X,Y);var k=Kit.Ink(rose,"ticks");for(int d=0;d<360;d+=10){var o=Ink.On(0,0,Ring,d);var i=Ink.On(0,0,Ring-(d%30==0?11:6),d);k.Line(o.x,o.y,i.x,i.y,1.6f,Kit.C(Tone.Text));}k.Show();
   for(int d=0;d<360;d+=30){var q=Kit.Pivot(rose,"mark",0,0);q.localEulerAngles=new Vector3(0,0,-d);Kit.Text(q,-20,-Ring+12,40,20,d%90==0?20:16,d==0?"N":d==90?"E":d==180?"S":d==270?"W":(d/10).ToString("00"),0,d%90==0?Tone.White:Tone.Text);}
   returns.SetParent(r,false);((RectTransform)returns).anchorMin=((RectTransform)returns).anchorMax=new Vector2(0,1);((RectTransform)returns).anchoredPosition=new Vector2(X,-Y);returns.SetAsLastSibling();if(scan)scan.color=new Color(c.r,c.g,c.b,.13f);
   things=Kit.Node(r,"things",0,0,600,T);marks=Kit.Ink(r,"marks");var own=Centre(r,"own ship",X,Y,30,30).gameObject.AddComponent<Image>();own.sprite=Screen.Icon(Craft.Of(a));own.raycastTarget=false;own.color=Kit.C(Tone.White);
   var box=Kit.Ink(r,"boxes");var black=new Color(0,0,0,.82f);box.Fill(3,3,112,54,black).Fill(485,3,112,30,black).Fill(3,T-50,196,47,black).Fill(X-34,3,68,28,Color.black).Frame(X-34,3,68,28,1.6f,Kit.C(Tone.Text)).Area(Kit.C(Tone.Text),new Vector2(X-6,34),new Vector2(X+6,34),new Vector2(X,43));box.Frame(.8f,.8f,598.4f,T-1.6f,1.6f,l).Show();goalBox=Kit.Node(r,"goal",0,0,600,T);Kit.Ink(goalBox,"back").Fill(401,T-50,196,47,black).Show();
   heading=Kit.Text(r,X-34,3,68,28,24,"",0);clock=Kit.Text(r,10,6,110,24,20,"");radar=new Lamp(r,10,33,74,20,15,"RADAR");outer=Kit.Text(r,490,5,102,26,20,"",1);for(int i=0;i<4;i++){float z=Ring/250f,x=new[]{-196f,-149,-104,-57.6f}[i]*z,y=new[]{186f,132,88,43.9f}[i]*z;marksAt[i]=Kit.Text(r,X+x-30,Y-y-9,60,18,15,"",0,Tone.White);}
   home=Kit.Text(r,10,T-47,190,20,16,"");homeAt=Kit.Text(r,10,T-27,190,22,20,"");goal=Kit.Text(goalBox,400,T-47,190,20,16,"",1);goalAt=Kit.Text(goalBox,400,T-27,190,22,20,"",1);
   foreach(var q in cams){q.SetParent(r,false);q.SetAsLastSibling();}
   Range(20000);}
  static RectTransform Centre(Transform p,string n,float x,float y,float w,float h){var r=Kit.Node(p,n,x,y,w,h);r.pivot=new Vector2(.5f,.5f);return r;}
  void Range(float m){if(m==range)return;range=m;ground.texture=half&&m>12000?(Texture)half:whole;outer.text=Num(m*.001f)+" km";for(int i=0;i<4;i++)marksAt[i].text=Num(m*.00025f*(4-i),"0.#");}
  bool Known(Unit u,out Vector2 p){var hq=A.NetworkHQ;Vector3 g;if(hq&&u.NetworkHQ!=hq){if(!hq.trackingDatabase.TryGetValue(u.persistentID,out var t)){p=default;return false;}g=t.GetPosition().AsVector3();}else g=u.GlobalPosition().AsVector3();p=new Vector2(g.x,g.z);return true;}
  /// Right and ahead of us, in units of the page.
  Vector2 Seen(Vector2 p){var d=p-at;float s=Mathf.Sin(turn*Mathf.Deg2Rad),c=Mathf.Cos(turn*Mathf.Deg2Rad);return new Vector2(d.x*c-d.y*s,d.x*s+d.y*c)*U;}
  static string Way(Vector2 d)=>Num(Mathf.Repeat(Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,360),"000")+"°  "+UnitConverter.DistanceReading(d.magnitude);
  protected override void Calm(){
   if(half&&!half.IsCreated())Graphics.Blit(whole,half);var L=NetworkSceneSingleton<LevelInfo>.i;if(L)clock.text=UnitConverter.TimeOfDay(L.timeOfDay,true);var map=SceneSingleton<DynamicMap>.i;near.Clear();bases.Clear();float far=Side/U;
   if(map)foreach(var m in map.mapIcons)if(m is UnitMapIcon u&&u&&u.unit&&u.unit!=A&&!u.unit.disabled&&u.iconImage&&u.gameObject.activeSelf&&(!(u.unit is Building)||u.unit.NetworkHQ&&u.unit.NetworkHQ!=A.NetworkHQ&&u.unit.maxRadius>8)&&Known(u.unit,out var p)&&(p-at).sqrMagnitude<far*far){near.Add(u);if(near.Count>140)break;}
   var hq=A.NetworkHQ;nearest=null;if(hq){hq.TryGetNearestAirbase(A.transform.position,out nearest);foreach(var b in hq.GetAirbases())if(b&&b.center)bases.Add(b);}
   if(nearest){var g=nearest.center.GlobalPosition().AsVector3();home.text=nearest.SavedAirbase.DisplayName.ToUpperInvariant();homeAt.text=Way(new Vector2(g.x,g.z)-at);}else{home.text="NO BASE";homeAt.text="";}
   var list=A.weaponManager.GetTargetList();float want=A.gearDeployed?4000:20000;if(list.Count>0&&list[0]&&Known(list[0],out var q)){var d=q-at;goal.text=(list.Count>1?list.Count+"x  ":"")+list[0].unitName.ToUpperInvariant();goalAt.text=Way(d);while(want<d.magnitude*1.04f&&want<80000)want*=want<20000?5:2;}else{goal.text="";goalAt.text="";}
   if(goalBox.gameObject.activeSelf!=(goal.text!=""))goalBox.gameObject.SetActive(goal.text!="");Range(want);
   // the game's own radar returns and warnings use the same scale
   Graft.Set(tac,"metersPerPixel",U/Mathf.Max(layer.lossyScale.x/R.lossyScale.x,1e-4f));Graft.Set(tac,"displaySize",2*range);bool has=A.radar;bool live=has&&A.radar.activated;radar.Set(live,has?live?Tone.Clear:Tone.Off:Tone.Line,has?"RADAR":"NO RDR");if(scan)scan.enabled=live;}
  Image Icon(int i){while(pool.Count<=i){var m=Centre(things,"icon",0,0,16,16).gameObject.AddComponent<Image>();m.raycastTarget=false;pool.Add(m);}var o=pool[i];if(!o.enabled)o.enabled=true;return o;}
  protected override void Quick(){
   var g=A.GlobalPosition().AsVector3();at=new Vector2(g.x,g.z);turn=A.transform.eulerAngles.y;float h=Side/U;ground.uvRect=new Rect((at.x-h)/size.x+.5f,(at.y-h)/size.y+.5f,2*h/size.x,2*h/size.y);
   var z=new Vector3(0,0,turn);ground.rectTransform.localEulerAngles=z;rose.localEulerAngles=z;heading.text=Num(Mathf.Repeat(Mathf.Round(turn),360))+"°";int k=0;var ok=Kit.C(Tone.Clear);
   foreach(var b in bases){var c=b.center.GlobalPosition().AsVector3();var s=Seen(new Vector2(c.x,c.z));if(!In(s,16))continue;var i=Icon(k++);i.sprite=GameAssets.i.airbaseSprite;i.color=ok;Place(i,s,24,0);}
   foreach(var u in near){if(!u||!u.unit||!Known(u.unit,out var p))continue;var s=Seen(p);if(!In(s,12))continue;var i=Icon(k++);i.sprite=u.iconImage.sprite;i.color=u.iconImage.color;Place(i,s,Mathf.Clamp(15*u.unit.definition.mapIconSize,9,26),u.unit.definition.mapOrient?turn-u.unit.transform.eulerAngles.y:0);}
   for(;k<pool.Count;k++)if(pool[k].enabled)pool[k].enabled=false;
   marks.Wipe();var warn=Kit.C(Tone.Warn);int n=0;
   foreach(var t in A.weaponManager.GetTargetList()){if(!t||n>11||!Known(t,out var p))continue;var s=Seen(p);if(n==0&&s.magnitude>30){var e=s.normalized;float m=Mathf.Min(s.magnitude-12,Ring);marks.Line(X+e.x*18,Y-e.y*18,X+e.x*m,Y-e.y*m,1.2f,new Color(warn.r,warn.g,warn.b,.7f));}if(In(s,0))marks.Frame(X+s.x-10,Y-s.y-10,20,20,1.8f,warn);n++;}
   if(nearest){var c=nearest.center.GlobalPosition().AsVector3();var s=Seen(new Vector2(c.x,c.z));if(s.magnitude>Ring*1.02f){float a=Mathf.Atan2(s.x,s.y)*Mathf.Rad2Deg;marks.Area(ok,Ink.On(X,Y,Ring-13,a),Ink.On(X,Y,Ring-1,a-2.2f),Ink.On(X,Y,Ring-1,a+2.2f));}}
   marks.Show();}
  bool In(Vector2 s,float edge)=>Mathf.Abs(s.x)<X+edge&&s.y<Y+edge&&s.y>Y-T-edge;
  static void Place(Image i,Vector2 s,float size,float turned){var r=i.rectTransform;r.anchoredPosition=new Vector2(X+s.x,-(Y-s.y));if(r.sizeDelta.x!=size)r.sizeDelta=new Vector2(size,size);r.localEulerAngles=new Vector3(0,0,turned);}
  public override void Gone(){if(half){half.Release();Obj.Destroy(half);}}
 }
 /// Middle screen. Weapon, flares, jammer, lamps, speed, height, climb, fuel, collective, heat, mass and power to weight are the game's own readouts. Ours are the attitude ball with its pitch marks, the drift over the ground, the compass tape and the lower left corner.
 sealed class FlightPage:Page {
  public const float Mid=307,Ball=176;const float Rad=77,Step=4.1f,Tape=2.6f,LX=5,LY=252,LW=195;readonly RectTransform sky,bank,strip;readonly Ink drift,rows;readonly TextMeshProUGUI power,time,reach;readonly Lamp gear,hover,sink,ramp;
  readonly TurbineEngine[] engines;readonly RotorShaft[] rotors;readonly BayDoor[] doors;readonly Queue<(float t,float kg)> burn=new Queue<(float,float)>();
  public FlightPage(RectTransform r,Aircraft a):base(r,a){
   engines=Parts<TurbineEngine>(a);rotors=Parts<RotorShaft>(a);doors=a.partLookup.Where(p=>p).SelectMany(p=>p.GetComponentsInChildren<BayDoor>(true)).Distinct().ToArray();
   var line=Kit.C(Tone.Line);var text=Kit.C(Tone.Text);var white=Kit.C(Tone.White);const float S=Rad*2+4,O=S/2;
   var w=Kit.Node(r,"ball",Mid-O,Ball-O,S,S);w.gameObject.AddComponent<Canvas>();w.gameObject.AddComponent<RectMask2D>();sky=Kit.Pivot(w,"sky",O,O);var h=Kit.Ink(sky,"horizon");
   h.Fill(-300,-600,600,600,new Color(0,.16f,.36f)).Fill(-300,0,600,600,new Color(.34f,.17f,.02f));h.Line(-300,0,300,0,2f,white);
   for(int d=5;d<=60;d+=5)foreach(int s in new[]{-1,1}){float y=-d*s*Step,l=d%10==0?26:12;h.Line(-l,y,l,y,1.4f,white);if(d%10==0)foreach(int q in new[]{-1,1})Kit.Text(sky,q*(l+12)-12,y-8,24,16,14,d.ToString(),0,Tone.White);}h.Show();
   drift=Kit.Ink(w,"drift");
   // everything outside the ball is covered, then the rim and the bank marks
   var rim=Kit.Ink(w,"rim");const int N=72;for(int i=0;i<N;i++){float a0=i*360f/N,a1=(i+1)*360f/N;rim.Area(Color.black,Ink.On(O,O,Rad,a0),Ink.On(O,O,Rad+90,a0),Ink.On(O,O,Rad+90,a1),Ink.On(O,O,Rad,a1));}
   rim.Arc(O,O,Rad,0,360,1.6f,line).Show();var marks=Kit.Ink(r,"bank marks");foreach(var d in new[]{-45,-30,-20,-10,0,10,20,30,45}){var o=Ink.On(Mid,Ball,Rad+(d%30==0?11:7),d);var i=Ink.On(Mid,Ball,Rad+3,d);marks.Line(o.x,o.y,i.x,i.y,1.6f,text);}marks.Show();
   bank=Kit.Pivot(w,"bank",O,O);Kit.Ink(bank,"pointer").Area(white,new Vector2(0,-Rad+1),new Vector2(5,-Rad+10),new Vector2(-5,-Rad+10)).Show();
   var own=Array.Find(r.GetComponentsInChildren<Image>(true),i=>i.name=="Horizon");if(own)Kit.Pic(w,own.sprite,O-31,O-15.5f,62,31,Tone.White);
   var tp=Kit.Node(r,"tape",Mid-98,9,196,36);tp.gameObject.AddComponent<Canvas>();tp.gameObject.AddComponent<RectMask2D>();strip=Kit.Node(tp,"strip",0,0,10,36);var tk=Kit.Ink(strip,"ticks");for(int d=-60;d<=420;d+=5)tk.Line(d*Tape,36,d*Tape,d%10==0?27:31,1.4f,text);tk.Show();
   for(int d=-60;d<=420;d+=30){int q=(d+360)%360;Kit.Text(strip,d*Tape-20,6,40,20,16,q==0?"N":q==90?"E":q==180?"S":q==270?"W":(q/10).ToString("00"),0,q%90==0?Tone.White:Tone.Text);}
   var box=Kit.Ink(tp,"box");box.Fill(70,0,56,30,Color.black).Frame(71,3,54,26,1.4f,line).Area(white,new Vector2(93,36),new Vector2(98,29),new Vector2(103,36)).Show();
   var head=Array.Find(r.GetComponentsInChildren<TextMeshProUGUI>(true),t=>t.name=="Heading");if(head){head.transform.SetParent(tp,false);var hr=(RectTransform)head.transform;hr.anchoredPosition=new Vector2(98,-16);}
   gear=new Lamp(r,Mid-96,328,93,24,18,"GEAR");ramp=new Lamp(r,Mid+3,328,93,24,18,"RAMP");hover=new Lamp(r,Mid-96,357,93,24,18,"HOVER");sink=new Lamp(r,Mid+3,357,93,24,18,"VRS");
   rows=Kit.Ink(r,"rows");var f=Kit.Ink(r,"frame");f.Frame(LX+.8f,LY+.8f,LW-1.6f,138.4f,1.6f,line).Show();var ink=new[]{"POWER","TIME","RANGE"};var v=new TextMeshProUGUI[3];for(int i=0;i<3;i++){Kit.Text(r,LX+12,LY+10+i*42,90,34,20,ink[i]);v[i]=Kit.Text(r,LX+80,LY+10+i*42,LW-92,34,22,"",1);}power=v[0];time=v[1];reach=v[2];}
  static T[] Parts<T>(Aircraft a) where T:Component=>a.partLookup.Where(p=>p).Select(p=>p.GetComponent<T>()).Where(x=>x).Distinct().ToArray();
  protected override void Quick(){
   var e=A.transform.eulerAngles;float up=-(e.x>180?e.x-360:e.x),roll=e.z>180?e.z-360:e.z;var v=A.CockpitRB().linearVelocity;var q=Quaternion.Euler(0,0,-roll);const float O=Rad+2;sky.localRotation=q;var o=q*new Vector3(0,-up*Step,0);sky.anchoredPosition=new Vector2(O+o.x,-O+o.y);bank.localRotation=q;strip.anchoredPosition=new Vector2(98-e.y*Tape,0);
   // where the ground slides to while we are slow: up is ahead, ten metres a second are half way to the rim
   drift.Wipe();var fl=Vector3.ProjectOnPlane(A.transform.forward,Vector3.up).normalized;var rt=Vector3.Cross(Vector3.up,fl);float ahead=Vector3.Dot(v,fl),side=Vector3.Dot(v,rt);float sp=new Vector2(ahead,side).magnitude;
   if(sp<17&&sp>.25f){var g=Kit.C(Tone.Text);const float s=4;var p=new Vector2(O+side*s,O-ahead*s);var d=new Vector2(side,-ahead).normalized;if(sp*s>7)drift.Line(O,O,p.x-d.x*6,p.y-d.y*6,2.2f,g);drift.Arc(p.x,p.y,6,0,360,2.2f,g);}drift.Show();}
  protected override void Calm(){
   // the engines take their fuel in one gulp a second, so the use comes from a straight line through the last 24 seconds, not from its two ends
   float now=Time.timeSinceLevelLoad,kg=A.GetFuelQuantity();if(burn.Count>0&&kg>burn.Last().kg+.01f)burn.Clear();burn.Enqueue((now,kg));while(now-burn.Peek().t>24)burn.Dequeue();
   float mt=burn.Average(x=>x.t-now),mk=burn.Average(x=>x.kg-kg),top=0,low=0;foreach(var x in burn){float d=x.t-now-mt;top+=d*(x.kg-kg-mk);low+=d*d;}float per=low>0?-top/low:0;bool run=per>.02f&&now-burn.Peek().t>6;float min=run?kg/per/60:0;
   time.text=run&&min<600?(int)min/60+":"+((int)min%60).ToString("00")+"h":"--";reach.text=run&&min<600&&A.speed>8?UnitConverter.DistanceReading(min*60*A.speed):"--";
   float use=0,can=0,all=0;foreach(var e in engines){all+=e.maxPower;if(e.IsOperable()){use+=e.currentPower;can+=e.maxPower;}}float share=can>0?use/can:0;bool hard=share>.95f;power.text=Num(share*100)+"%";power.color=Kit.C(hard?Tone.Warn:Tone.Text);
   var line=Kit.C(Tone.Line);rows.Wipe();float w=LW-16;for(int i=0;i<3;i++)rows.Frame(LX+8,LY+9+i*42,w,36,1.3f,line);if(all>0){var c=Kit.C(hard?Tone.Warn:Tone.Clear);rows.Fill(LX+9,LY+10,(w-2)*Mathf.Clamp01(use/all),34,new Color(c.r*.28f,c.g*.28f,c.b*.28f,1));if(can<all*.99f)rows.Fill(LX+9+(w-2)*can/all,LY+10,(w-2)*(1-can/all),34,new Color(.42f,.04f,.03f));}rows.Show();
   gear.Set(A.gearDeployed,A.gearDeployed?Tone.Clear:Tone.Off);float open=0;foreach(var d in doors)if(d)open=Mathf.Max(open,Graft.Get<float>(d,"openAmount"));ramp.Set(open>.03f,open>.9f?Tone.Clear:open>.03f?Tone.Warn:Tone.Off);
   bool hv=A.IsAutoHoverEnabled();hover.Set(hv,hv?Tone.Clear:Tone.Off);float vr=0;foreach(var x in rotors)if(x)vr=Mathf.Max(vr,x.GetVRSFactor());bool ring=vr>.12f&&A.radarAlt>6;sink.Set(ring,ring?Tone.Alert:Tone.Off);}
 }
 /// Flares and jammer, as the crew sees them on two pages.
 static class Defence {
  public static void Show(Aircraft a,Lamp ir,TextMeshProUGUI flares,Lamp ew,TextMeshProUGUI jam){
   var c=a.countermeasureManager;var on=c.StationCount>0&&c.TryGetActiveCountermeasure(out var x)?x:null;bool f=c.TryGetFlareEjector(out var fe),j=c.TryGetRadarJammer(out _);int n=f?fe.GetAmmo():0;
   ir.Set(on is FlareEjector,f?n>0?Tone.Clear:Tone.Alert:Tone.Line);Kit.Set(flares,f?n.ToString():"-",n>0?Tone.Text:Tone.Alert);ew.Set(on is RadarJammer,j?Tone.Clear:Tone.Line);var ps=j?a.GetPowerSupply():null;Kit.Set(jam,ps?Mathf.RoundToInt(ps.GetCharge()*100)+"%":"NONE",j?Tone.Text:Tone.Off);}
 }
}
