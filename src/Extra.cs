using System;using System.Collections;using System.Collections.Generic;using System.Linq;using UnityEngine;
using Obj=UnityEngine.Object;
namespace Goliath {
 /// Neighbouring sections touch each other while the aircraft is whole. Only those pairs are told to ignore one another, so wreckage still hits everything else.
 sealed class Touching:MonoBehaviour {
  void Awake(){
   var c=GetComponentsInChildren<Collider>(false).Where(x=>x.enabled&&!x.isTrigger&&x.gameObject.layer!=15).ToArray();var part=c.Select(x=>x.GetComponentInParent<UnitPart>()).ToArray();var b=c.Select(x=>{var q=x.bounds;q.Expand(.06f);return q;}).ToArray();
   for(int i=0;i<c.Length;i++)for(int k=i+1;k<c.Length;k++)if(part[i]!=part[k]&&b[i].Intersects(b[k])){
    bool near=true;try{near=Physics.ComputePenetration(c[i],c[i].transform.position,c[i].transform.rotation,c[k],c[k].transform.position+(c[i].bounds.center-c[k].bounds.center).normalized*.04f,c[k].transform.rotation,out _,out _);}catch{}
    if(near)Physics.IgnoreCollision(c[i],c[k],true);}
  }
 }
 /// The VL-49 cockpit screen, with its gauges wired to two engines and two rotors.
 static class Screen {
  public static GameObject Make(GameObject src,Transform bank,Craft craft){
   var g=Obj.Instantiate(src,bank,false);g.name="tacScreen_"+craft.Key;
   foreach(var x in g.GetComponentsInChildren<WingAngleGauge>(true))Obj.DestroyImmediate(x.gameObject);
   foreach(var x in g.GetComponentsInChildren<PropGauge>(true)){x.gameObject.SetActive(false);Obj.DestroyImmediate(x);}
   foreach(var e in g.GetComponentsInChildren<EngineTelemetry>(true)){
    string n=Graft.Get<string>(e,"engineName");var (to,title)=n=="engine_FL"?("engine_L","L ENGINE"):n=="engine_FR"?("engine_M","MAIN ENGINE"):n=="engine_RL"?("engine_R","R ENGINE"):("hub_L","ROTOR");Graft.Set(e,"engineName",to);bool rotor=to[0]=='h';
    Max(e,"thrustGauge",rotor?25000:10000);Max(e,"rpmGauge",rotor?170:3000);var label=e.transform.Find("Title");if(label)label.GetComponent<TMPro.TextMeshProUGUI>().text=title;if(rotor)e.gameObject.AddComponent<BothRotors>();}
   // our own shape on the start-up screen and on the weapon page
   var boot=g.GetComponentInChildren<BootHandler>(true);var pic=boot?Graft.Get<UnityEngine.UI.RawImage>(boot,"bootVideoImage"):null;if(pic&&Files.Has("turn"))pic.gameObject.AddComponent<Turntable>().sheet=craft.Pic("turn");
   if(Files.Has("status"))foreach(var i in g.GetComponentsInChildren<UnityEngine.UI.Image>(true))if(i.sprite&&i.sprite.name=="QuadVTOL1_status")i.sprite=Outline(craft);
   foreach(var m in g.GetComponentsInChildren<MonoBehaviour>(true))if(m)foreach(var n in new[]{"apps","bootObjects"}){System.Reflection.FieldInfo f;try{f=Graft.Field(m.GetType(),n);}catch(MissingFieldException){continue;}Prune(m,f);}
   Panels.Prepare(g,craft);
   return g;}
  /// The rotor gauge warns below the Ibis speed. Ours turns slower because it is bigger.
  public static GameObject Gauge(GameObject src,Transform bank){if(!src)return src;var g=Obj.Instantiate(src,bank,false);g.name=src.name;
   foreach(var m in g.GetComponentsInChildren<MonoBehaviour>(true))if(m&&(m.GetType().Name=="PhysicalRPMGauge"||m.GetType().Name=="RPMGauge"))foreach(var n in new[]{"rpmWarningThreshold","maxRpm","warningThreshold","maxRPM"})try{Graft.Set(m,n,Graft.Get<float>(m,n)/1.75f);}catch(MissingFieldException){}
   return g;}
  /// The damage display: our own outline, one shape per part, and the failure texts of the Ibis moved to where our engines and fans are.
  public static GameObject Status(GameObject src,Transform bank,Craft craft){
   var file=craft.List("status");if(!src||!System.IO.File.Exists(file))return src;
   var g=Obj.Instantiate(src,bank,false);g.name="StatusDisplay_"+craft.Key;var sd=g.GetComponent<StatusDisplay>();var back=Graft.Get<UnityEngine.UI.Image>(sd,"aircraftBackground");var fails=Graft.Get<List<GameObject>>(sd,"failureIndicators");
   foreach(Transform t in g.transform.Cast<Transform>().ToArray())if(!fails.Contains(t.gameObject))Obj.DestroyImmediate(t.gameObject);
   var tex=Files.Tex(craft.Pic("status"),false);tex.wrapMode=TextureWrapMode.Clamp;int a=tex.height;const float size=214;var rt=(RectTransform)g.transform;rt.sizeDelta=new Vector2(size,size);rt.pivot=new Vector2(1,0);
   Func<float,float,float,float,Sprite> cut=(x,y,w,h)=>Sprite.Create(tex,new Rect(x,y,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
   back.sprite=cut(0,0,a,a);back.type=UnityEngine.UI.Image.Type.Simple;back.preserveAspect=false;var list=new List<PartStatusDisplay>();int at=0;
   foreach(var line in System.IO.File.ReadAllLines(file)){var c=line.Split('|');if(c.Length<3)continue;var v=c.Skip(1).Select(q=>float.Parse(q,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    if(c[0][0]=='@'){var id=c[0].Substring(1);var f=fails.FirstOrDefault(q=>q&&q.name==id);
     if(!f&&id.StartsWith("MAIN ENGINE")){var l=fails.FirstOrDefault(q=>q&&q.name.StartsWith("LEFT ENGINE"));if(!l)continue;f=Obj.Instantiate(l,rt,false);f.name=id;fails.Add(f);var w=f.GetComponentInChildren<UnityEngine.UI.Text>(true);if(w){w.text="MAIN ENG\nFAIL";w.alignment=TextAnchor.MiddleCenter;((RectTransform)w.transform).anchoredPosition=new Vector2(0,58);}}
     if(f)((RectTransform)f.transform).anchoredPosition=new Vector2(v[0],v[1])*size;continue;}
    var o=new GameObject(c[0],typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.Image));o.layer=g.layer;var r=(RectTransform)o.transform;r.SetParent(rt,false);r.SetSiblingIndex(at++);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(v[4],v[5])*size;r.sizeDelta=new Vector2(v[6],v[7])*size;
    var i=o.GetComponent<UnityEngine.UI.Image>();i.sprite=cut(v[0],v[1],v[2],v[3]);i.raycastTarget=false;i.material=back.material;i.color=new Color(1,1,0,0);list.Add(new PartStatusDisplay{partImage=i,redStatusThreshold=30});}
   foreach(var f in fails)if(f&&f.name.EndsWith(" ENGINE FAIL"))f.name+="URE";      // the lamps of the Ibis listen for a message its engines never send
   Graft.Set(sd,"statusDisplays",list);return g;}
  static readonly Dictionary<string,Sprite> cuts=new Dictionary<string,Sprite>();
  static Sprite Cut(string file,string name,bool flat){if(cuts.TryGetValue(file,out var s)&&s)return s;var t=Files.Tex(file,false);t.wrapMode=TextureWrapMode.Clamp;if(flat){t.filterMode=FilterMode.Bilinear;t.anisoLevel=1;}s=Sprite.Create(t,new Rect(0,0,t.height,t.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);s.name=name;return cuts[file]=s;}
  static Sprite Outline(Craft c)=>Cut(c.Pic("status"),c.Key+"_status",false);
  public static Sprite Icon(Craft c){var n=(c??Craft.Lift).Pic("icon");return Files.Has(n)?Cut(n,"mapIcon_"+(c??Craft.Lift).Key,true):null;}
  static void Max(object e,string gauge,float v){var f=Graft.Field(e.GetType(),gauge);var o=f.GetValue(e);Graft.Set(o,"maxValue",v);if(f.FieldType.IsValueType)f.SetValue(e,o);}
  static void Prune(object m,System.Reflection.FieldInfo f){var v=f.GetValue(m);if(v is Array a){var L=a.Cast<Obj>().Where(x=>x).ToArray();var r=Array.CreateInstance(f.FieldType.GetElementType(),L.Length);for(int i=0;i<L.Length;i++)r.SetValue(L[i],i);f.SetValue(m,r);}else if(v is IList l)for(int i=l.Count-1;i>=0;i--)if(!(l[i] as Obj))l.RemoveAt(i);}
 }
 /// The rotor dial shows what the gearbox gives to both rotors together. The game's readout knows only the lower one and kept writing that in between, so it gets a spare dial nobody sees. Only this one moves the real dial, with the game's own number style and rhythm.
 sealed class BothRotors:MonoBehaviour {
  RotorShaft[] r;Action<float> show;float at;
  void Start(){
   var a=SceneSingleton<CombatHUD>.i?SceneSingleton<CombatHUD>.i.aircraft:null;r=a?a.partLookup.Where(p=>p).Select(p=>p.GetComponent<RotorShaft>()).Where(x=>x).ToArray():new RotorShaft[0];if(r.Length==0)return;
   var e=GetComponent<EngineTelemetry>();var f=Graft.Field(typeof(EngineTelemetry),"thrustGauge");var dial=f.GetValue(e);show=(Action<float>)Delegate.CreateDelegate(typeof(Action<float>),dial,"UpdatePower");f.SetValue(e,Activator.CreateInstance(f.FieldType,true));}
  void LateUpdate(){if(show==null||Time.timeSinceLevelLoad-at<.05f)return;at=Time.timeSinceLevelLoad;float p=0;foreach(var x in r)if(x)p+=x.GetPower();show(p);}
 }
 /// The start-up film of the cockpit screens, played from our own drawings: 54 views round the aircraft in one sheet.
 sealed class Turntable:MonoBehaviour {
  const int Cols=6,Rows=9;const float W=340,H=226,Sheet=2048;public string sheet="turn";UnityEngine.UI.RawImage pic;float t;bool set;
  void OnEnable(){t=0;}
  void LateUpdate(){
   if(!pic){pic=GetComponent<UnityEngine.UI.RawImage>();if(!pic)return;}
   if(!set){set=true;var r=pic.rectTransform;var s=r.rect.size;if(s.x>1&&s.y>1){if(s.x/s.y>W/H)r.sizeDelta-=new Vector2(s.x-s.y*W/H,0);else r.sizeDelta-=new Vector2(0,s.y-s.x*H/W);}}
   t+=Time.deltaTime;int f=(int)(t*Cols*Rows/5f)%(Cols*Rows);var a=Files.Tex(sheet,false);if(pic.texture!=a)pic.texture=a;pic.uvRect=new Rect(f%Cols*W/Sheet,1-(f/Cols+1)*H/Sheet,W/Sheet,H/Sheet);}
 }
 /// The game lowers the cargo ramp of anything shown in the Encyclopedia. The motor noise belongs in the field, not in a showroom.
 sealed class Quiet:MonoBehaviour {
  void Start(){if(GameManager.gameState==GameState.Encyclopedia)foreach(var d in GetComponentsInChildren<BayDoor>(true)){var a=Graft.Get<AudioSource>(d,"doorAudioSource");if(a)a.mute=true;}Destroy(this);}
 }
}
