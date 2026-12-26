using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using NuclearOption.SavedMission;using TMPro;using UnityEngine;using UnityEngine.UI;
namespace Goliath {
 /// Right screen: the aircraft from ahead with everything that hangs on it, and the hold from above with what stands in it. Our left wing is on the left.
 sealed class StoresPage:Page {
  const float CX=300,CY=139,Wide=540,Foot=249;readonly float k,midY;                                                    // units per metre, height of the picture's middle
  sealed class Side {public Hardpoint h;public GameObject seen;public Weapon[] w=new Weapon[0];public Ink ink;public TextMeshProUGUI n;public float x,top;public bool wing;public int left,racks;public bool here,sel;public WeaponMount m;}
  sealed class Line {public TextMeshProUGUI id,name,n;}
  readonly List<Side[]> wings=new List<Side[]>();readonly List<Side> cheeks=new List<Side>(),inside=new List<Side>();readonly Side chin;readonly Hardpoint mast;readonly List<HardpointSet> bays=new List<HardpointSet>();readonly List<Line> list=new List<Line>();public readonly List<(string id,string name,string n,bool on,bool dry)> rows=new List<(string,string,string,bool,bool)>();
  readonly Ink back,hold;readonly Image radome,gun,wheels;readonly TextMeshProUGUI flares,jam,gunT,loadN,loadOf,empty,sling;readonly Lamp ir,ew,arm,ramp,hook;
  readonly BayDoor[] doors;readonly List<TextMeshProUGUI> tags=new List<TextMeshProUGUI>();int tag;readonly float z0=-6,z1=6,x0=-1.75f,x1=1.75f,q;const float PX=112,PY=342;
  float X(float x)=>CX+x*k;float Y(float y)=>CY-(y-midY)*k;
  public StoresPage(RectTransform r,Aircraft a):base(r,a){
   var line=Kit.C(Tone.Line);var craft=Craft.Of(a)??Craft.Lift;var tex=Files.Tex(craft.Pic("front"),false);tex.wrapMode=TextureWrapMode.Clamp;var bits=new Dictionary<string,float[]>();
   foreach(var l in File.ReadAllLines(craft.List("front"))){var c=l.Split('|');if(c.Length>1)bits[c[0]]=c.Skip(1).Select(v=>float.Parse(v,CultureInfo.InvariantCulture)).ToArray();}
   k=Wide/bits["scale"][0];midY=bits["scale"][2];
   Image Bit(string n){var b=bits[n];float w=b[6]*Wide,h=b[7]*Wide;return Kit.Pic(r,Sprite.Create(tex,new Rect(b[0],b[1],b[2],b[3]),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect),CX+b[4]*Wide-w/2,CY-b[5]*Wide-h/2,w,h,Tone.Text);}
   Side At(Hardpoint h,bool wing){var p=a.transform.InverseTransformPoint(h.transform.position);var d=new Side{h=h,x=X(p.x),top=Y(p.y),wing=wing};d.ink=Kit.Ink(r,"store");return d;}
   back=Kit.Ink(r,"rows");Hardpoint sling0=null;
   foreach(var s in a.weaponManager.hardpointSets){if(s.hardpoints.Count==0)continue;if(s.name.StartsWith("Wing Pylons"))wings.Add(s.hardpoints.Take(2).Select(h=>At(h,true)).ToArray());else if(s.name.StartsWith("Cargo Bay")){bays.Add(s);inside.AddRange(s.hardpoints.Select(h=>new Side{h=h}));}else if(s.name=="Mast Radar")mast=s.hardpoints[0];else if(s.name=="Chin Gun")chin=new Side{h=s.hardpoints[0]};else if(s.name.StartsWith("Slingload"))sling0=s.hardpoints[0];else cheeks.AddRange(s.hardpoints.Select(h=>At(h,false)));}
   wheels=Bit("gear");Bit("base");radome=Bit("radar");gun=Bit("gun");foreach(var d in wings.SelectMany(w=>w).Concat(cheeks))d.n=Kit.Text(r,d.x-14,Foot,28,20,17,"",0);
   ir=new Lamp(r,440,6,54,19,16,"IR");flares=Kit.Text(r,504,5,88,21,19,"");ew=new Lamp(r,440,29,54,19,16,"EW");jam=Kit.Text(r,504,28,88,21,19,"");arm=new Lamp(r,440,52,54,19,16,"GUN");gunT=Kit.Text(r,504,51,88,21,18,"");
   doors=a.partLookup.Where(p=>p).SelectMany(p=>p.GetComponentsInChildren<BayDoor>(true)).Distinct().ToArray();
   bool first=true;foreach(var b in bays)foreach(var h in b.hardpoints){var p=a.transform.InverseTransformPoint(h.transform.position);var d=b.dimensions;if(d.x<.1f||d.z<.1f)continue;if(first){z0=p.z-d.z/2;z1=p.z+d.z/2;x0=p.x-d.x/2;x1=p.x+d.x/2;first=false;}else{z0=Mathf.Min(z0,p.z-d.z/2);z1=Mathf.Max(z1,p.z+d.z/2);x0=Mathf.Min(x0,p.x-d.x/2);x1=Mathf.Max(x1,p.x+d.x/2);}}
   q=Mathf.Min(326/(z1-z0),82/(x1-x0));
   var f=Kit.Ink(r,"frames");f.Frame(.8f,.8f,598.4f,394.4f,1.6f,line).Line(6,288,594,288,1.4f,line).Show();hold=Kit.Ink(r,"hold");
   Kit.Text(r,10,294,90,20,17,"HOLD");loadN=Kit.Text(r,10,316,100,32,28,"");loadOf=Kit.Text(r,10,348,100,20,17,"");empty=Kit.Text(r,PX,PY-14,(z1-z0)*q,28,20,"",0,Tone.Off);
   ramp=new Lamp(r,532,298,60,24,16,"RAMP");hook=new Lamp(r,532,330,60,24,16,"SLING");sling=Kit.Text(r,440,362,152,20,16,"",1);}
  public string Load="";
  static string Name(WeaponMount m){if(!m)return"";var i=m.info;var s=i?string.IsNullOrEmpty(i.shortName)?i.weaponName:i.shortName:null;if(string.IsNullOrEmpty(s))s=m.mountName;s=(s??"").Trim().ToUpperInvariant();return s.Length>13?s.Substring(0,13).Trim():s;}
  /// What hangs there right now, and whether the trigger is on it.
  void Look(Side d,WeaponStation ws){
   var g=d.h.GetSpawnedPrefab();if(g!=d.seen){d.seen=g;d.w=g?g.GetComponentsInChildren<Weapon>(true).Concat(d.h.BuiltInWeapons??new Weapon[0]).Where(w=>w).ToArray():new Weapon[0];}
   d.m=g?d.h.GetMount().WeaponMount:null;d.here=g&&d.m&&!(d.h.part&&d.h.part.IsDetached());d.left=d.racks=0;d.sel=false;if(d.here)foreach(var w in d.w)if(w){int n=w.GetAmmoTotal();d.left+=n;if(n>0)d.racks++;if(ws!=null&&ws.Weapons.Contains(w))d.sel=true;}
   // away from the host only the station itself knows for sure what is left
   if(d.here&&d.w.Length>0&&!Host)foreach(var t in A.weaponStations)if(t.Weapons.Count==d.w.Length&&t.Weapons.Contains(d.w[0]))d.left=t.Ammo;}
  static bool Host{get{var n=NuclearOption.Networking.NetworkManagerNuclearOption.i;return n&&n.Server&&n.Server.Active;}}
  protected override void Quick(){}
  protected override void Calm(){
   var ws=A.weaponManager.currentWeaponStation;var ok=Kit.C(Tone.Clear);var text=Kit.C(Tone.Text);rows.Clear();
   if(chin!=null){Look(chin,ws);if(chin.here)rows.Add(("G",Name(chin.m),chin.left.ToString(),chin.sel,chin.left==0));}
   for(int i=0;i<wings.Count;i++){int sum=0;bool on=false,arms=false;WeaponMount m=null;foreach(var d in wings[i]){Look(d,ws);Hang(d);if(!d.here)continue;m=d.m;sum+=d.left;on|=d.sel;arms|=d.w.Length>0;}rows.Add(((i+1).ToString(),m?Name(m):"-",arms?sum.ToString():"",on,arms&&sum==0));}
   Side one=null;foreach(var d in cheeks){Look(d,ws);Hang(d);if(!d.here)continue;if(one!=null&&one.m==d.m){var o=rows[rows.Count-1];rows[rows.Count-1]=("S",o.name,d.w.Length>0?(one.left+d.left).ToString():"",o.on||d.sel,d.w.Length>0&&one.left+d.left==0);}else rows.Add(("S",Name(d.m),d.w.Length>0?d.left.ToString():"",d.sel,d.w.Length>0&&d.left==0));one=d;}
   foreach(var d in inside){Look(d,ws);if(d.here&&!d.seen.GetComponent<UnitCargo>())rows.Add(("H",Name(d.m),d.left.ToString(),d.sel,d.left==0));}
   // the list, tighter when there is more to say
   float step=rows.Count>6?108f/rows.Count:18,size=Mathf.Min(16,step*.92f);back.Wipe();for(int i=0;i<Mathf.Max(rows.Count,list.Count);i++){while(list.Count<=i)list.Add(new Line{id=Kit.Text(R,10,0,16,17,16,"",0),name=Kit.Text(R,32,0,130,17,16,""),n=Kit.Text(R,160,0,46,17,16,"",1)});var l=list[i];bool has=i<rows.Count;l.id.enabled=l.name.enabled=l.n.enabled=has;if(!has)continue;
    var o=rows[i];float y=6+i*step;foreach(var t in new[]{l.id,l.name,l.n}){var p=t.rectTransform.anchoredPosition;t.rectTransform.anchoredPosition=new Vector2(p.x,-y);t.rectTransform.sizeDelta=new Vector2(t.rectTransform.sizeDelta.x,step);t.fontSize=size;}
    var c=Kit.C(o.dry?Tone.Alert:o.name=="-"?Tone.Off:Tone.Clear);l.id.text=o.id;l.name.text=o.name;l.n.text=o.n;l.id.color=o.on?Color.black:Kit.C(Tone.Off);l.name.color=l.n.color=o.on?Color.black:o.dry||o.name=="-"?c:text;if(o.on)back.Fill(6,y,204,step-1,c);}
   back.Show();
   bool cannon=chin!=null&&chin.here,safe=A.gearDeployed;int shells=cannon?chin.left:0;gun.enabled=cannon;gun.color=cannon&&chin.sel?Kit.Lit(ok):text;arm.Set(cannon&&!(shells>0&&!safe&&!chin.sel),!cannon?Tone.Line:shells==0?Tone.Alert:safe?Tone.Warn:Tone.Clear);gunT.text=!cannon?"NONE":shells==0?"EMPTY":safe?"SAFE":"READY";gunT.color=Kit.C(!cannon?Tone.Off:shells==0?Tone.Alert:safe?Tone.Warn:Tone.Text);wheels.enabled=A.gearDeployed;
   bool dome=mast!=null&&mast.GetSpawnedPrefab(),live=A.radar&&A.radar.activated;radome.enabled=dome;radome.color=live?Kit.Lit(ok):text;
   Defence.Show(A,ir,flares,ew,jam);Hold(ws);}
  /// One pylon: the store as a plain shape with the nose up, and the number left below it.
  void Hang(Side d){
   var i=d.ink.Wipe();bool gone=d.h.part&&d.h.part.IsDetached(),arms=d.w.Length>0;var c=d.sel?Kit.Lit(Kit.C(Tone.Clear)):Kit.C(Tone.Text);if(!d.sel)c=new Color(c.r*.78f,c.g*.78f,c.b*.78f,1);
   if(gone)i.Line(d.x-7,Foot+2,d.x+7,Foot+18,2.2f,Kit.C(Tone.Alert)).Line(d.x+7,Foot+2,d.x-7,Foot+18,2.2f,Kit.C(Tone.Alert));
   else if(d.here){if(d.wing){i.Fill(d.x-1.4f,d.top-9,2.8f,9,c);if(!arms||d.left>0)Shape(i,d,c);}if(arms){var b=Kit.C(d.left==0?Tone.Alert:Tone.Clear);if(d.sel)i.Fill(d.x-14,Foot,28,20,b);else i.Frame(d.x-13.4f,Foot+.6f,26.8f,18.8f,1.2f,d.left==0?b:Kit.C(Tone.Line));}}
   else if(d.wing)i.Fill(d.x-1.2f,d.top-9,2.4f,5,Kit.C(Tone.Line));
   i.Show();var s=d.here&&arms?d.left.ToString():"";if(d.n.text!=s)d.n.text=s;d.n.color=d.sel?Color.black:d.left==0?Kit.C(Tone.Alert):Kit.C(Tone.Text);}
  static readonly Vector2[] Slim={new Vector2(0,0),new Vector2(1.5f,5),new Vector2(1.7f,40),new Vector2(-1.7f,40),new Vector2(-1.5f,5)},Heavy={new Vector2(0,0),new Vector2(2.4f,4),new Vector2(3,9),new Vector2(3,38),new Vector2(-3,38),new Vector2(-3,9),new Vector2(-2.4f,4)},Bomb={new Vector2(0,3),new Vector2(2.6f,8),new Vector2(3.7f,16),new Vector2(3.6f,25),new Vector2(1.6f,38),new Vector2(-1.6f,38),new Vector2(-3.6f,25),new Vector2(-3.7f,16),new Vector2(-2.6f,8)},Tank={new Vector2(0,0),new Vector2(3.4f,7),new Vector2(5,16),new Vector2(5,28),new Vector2(3,38),new Vector2(0,42),new Vector2(-3,38),new Vector2(-5,28),new Vector2(-5,16),new Vector2(-3.4f,7)},Box={new Vector2(0,1),new Vector2(3.6f,6),new Vector2(3.6f,35),new Vector2(0,39),new Vector2(-3.6f,35),new Vector2(-3.6f,6)};
  static void Shape(Ink i,Side d,Color c){
   var m=d.m;var f=m.info;string key=(m.jsonKey??"").ToLowerInvariant();float y=d.top;int n=Mathf.Clamp(d.racks,1,2);float s=n>1?.86f:1;void Body(Vector2[] p,float x){i.Area(c,p.Select(v=>new Vector2(x+v.x*s,y+v.y*s)).ToArray());}void Fin(float x,float a,float b,float w){foreach(int e in new[]{-1,1})i.Area(c,new Vector2(x+e*1.2f*s,y+a*s),new Vector2(x+e*w*s,y+(a+(b-a)*.45f)*s),new Vector2(x+e*w*s,y+b*s),new Vector2(x+e*1.2f*s,y+b*s));}
   bool pod=key.Contains("rocket")||key.Contains("pod")&&!key.Contains("ecm")&&!key.Contains("jam")&&!key.Contains("target")&&!(f&&f.gun);
   for(int j=0;j<n;j++){float x=d.x+(n>1?(j*2-1)*6.4f:0);
    if(d.seen.GetComponentInChildren<FuelTank>(true)){Body(Tank,x);}
    else if(m.countermeasure||!f||f.jammer||d.w.Length==0){Body(Box,x);}
    else if(f.gun&&!pod){i.Fill(x-1.1f*s,y,2.2f*s,14*s,c).Fill(x-3.4f*s,y+13*s,6.8f*s,26*s,c);}
    else if(pod){float w=5.2f*s,h=34*s;i.Fill(x-w,y+3,w*2,h,c);foreach(int e in new[]{-1,0,1})i.Fill(x+e*w*.6f-.7f,y+3,1.4f,h*.42f,Color.black);}
    else if(f.bomb||f.glideBomb){Body(Bomb,x);Fin(x,31,40,5);if(f.glideBomb)Fin(x,16,22,7.5f);}
    else if(f.massPerRound>210){Body(Heavy,x);Fin(x,16,29,7);Fin(x,33,41,6.4f);}
    else{Body(Slim,x);Fin(x,9,14,4.6f);Fin(x,32,41,5.4f);}}}
  TextMeshProUGUI Tag(float x,float y,float w,float h,string s,Color c){
   while(tags.Count<=tag)tags.Add(Kit.Text(R,0,0,10,10,14,"",0));var t=tags[tag++];float size=Mathf.Clamp(Mathf.Min(h*.42f,w/(Mathf.Max(s.Length,1)*.62f)),9,17);int fit=Mathf.Max((int)(w/(size*.62f)),1);if(s.Length>fit)s=s.Substring(0,fit).TrimEnd(' ','-');Kit.Put(t.rectTransform,x,y,w,h);t.fontSize=size;t.text=s;t.color=c;t.enabled=true;return t;}
  void Hold(WeaponStation ws){
   var line=Kit.C(Tone.Line);var text=Kit.C(Tone.Text);var ok=Kit.C(Tone.Clear);float w=(z1-z0)*q,h=(x1-x0)*q,top=PY-h/2;tag=0;hold.Wipe();hold.Frame(PX,top,w,h,1.8f,text);
   float open=0;foreach(var d in doors)if(d)open=Mathf.Max(open,Graft.Get<float>(d,"openAmount"));bool down=open>.9f,moving=open>.03f&&!down;float rx=PX+w,rl=78;var rc=down?text:moving?Kit.C(Tone.Warn):line;hold.Line(rx,top+3,rx+rl,top+9,1.8f,rc).Line(rx,top+h-3,rx+rl,top+h-9,1.8f,rc).Line(rx+rl,top+9,rx+rl,top+h-9,1.8f,rc);for(int i=1;i<4;i++){float x=rx+rl*i/4,y=6+1.5f*i;hold.Line(x,top+y,x,top+h-y,1.2f,rc);}
   ramp.Set(open>.03f,down?Tone.Clear:moving?Tone.Warn:Tone.Off,down?"OPEN":"RAMP");
   float mass=0,limit=0;CarriedUnit last=null;float lz=float.MaxValue;var things=new List<CarriedUnit>();bool full=false;
   foreach(var s in inside){if(!s.here)continue;if(s.seen.TryGetComponent<UnitCargo>(out var u)){mass+=u.currentMass;limit=Mathf.Max(limit,u.CargoLimits.massLimit);foreach(var c in Graft.Get<List<CarriedUnit>>(u,"carriedUnits"))if(c){things.Add(c);float z=A.transform.InverseTransformPoint(c.transform.position).z;if(z<lz){lz=z;last=c;}}}
    else{var b=bays.First(e=>e.hardpoints.Contains(s.h));var p=A.transform.InverseTransformPoint(s.h.transform.position);float l=b.dimensions.z*q-8,x=PX+(z1-p.z)*q-l/2;full=true;var c=s.sel?ok:text;if(s.sel)hold.Fill(x,top+4,l,h-8,Kit.Glow(ok));hold.Frame(x,top+4,l,h-8,1.6f,c);Tag(x+4,top+4,l-8,(h-8)*.62f,Name(s.m),s.sel?Kit.Lit(ok):text);Tag(x+4,top+h*.5f,l-8,(h-8)*.45f,s.left.ToString(),s.left>0?Kit.C(Tone.White):Kit.C(Tone.Alert));}}
   bool sel=ws!=null&&ws.Cargo;
   foreach(var c in things){var d=c.GetDefinition();var p=A.transform.InverseTransformPoint(c.transform.position);float x=PX+(z1-p.z-d.length/2)*q+1.5f,y=PY-(p.x-(x0+x1)/2+d.width/2)*q+1.5f,l=d.length*q-3,b=d.width*q-3;bool next=sel&&c==last;var col=next?ok:text;if(next)hold.Fill(x,y,l,b,Kit.Glow(ok));float nose=Mathf.Min(l*.16f,9);hold.Frame(x,y,l,b,1.6f,col).Line(x+nose,y+1,x+nose,y+b-1,1.2f,col);if(l>30)Tag(x+nose+2,y,l-nose-4,b,d.unitName.ToUpperInvariant(),next?Kit.Lit(ok):text);}
   for(int i=tag;i<tags.Count;i++)tags[i].enabled=false;hold.Show();Load=things.Count>0?UnitConverter.WeightReading(mass):"";loadN.text=things.Count>0?Load:"0 t";loadOf.text=things.Count>0?"of "+UnitConverter.WeightReading(limit):"";empty.text=things.Count>0||full?"":"EMPTY";
   SlingloadHook s2=null;foreach(var st in A.weaponStations)foreach(var wp in st.Weapons)if(wp is SlingloadHook sh)s2=sh;var hang=s2?s2.GetSuspendedUnit():null;bool outside=s2&&s2.deployState!=SlingloadHook.DeployState.Retracted;hook.Set(hang||outside,!s2?Tone.Line:hang?Tone.Clear:Tone.Warn);sling.text=hang?hang.unitName.ToUpperInvariant()+" "+UnitConverter.WeightReading(hang.GetMass()):"";}
 }
 /// The push fans, beside the rotor dials: drawn like the game's fuel bar, with the zero in the middle.
 sealed class FanPage:Page {
  readonly Ink d;readonly TextMeshProUGUI fan;
  public FanPage(RectTransform r,Aircraft a):base(r,a){var line=Kit.C(Tone.Line);d=Kit.Ink(r,"fans");Kit.Text(r,212,5,80,20,17,"FANS",0);fan=Kit.Text(r,208,121,88,20,16,"",0);Kit.Ink(r,"edge").Line(206,8,206,139,1.4f,line).Frame(236,30,32,88,1.6f,line).Show();}
  protected override void Quick(){float f=Mathf.Clamp((A.GetInputs().customAxis1-.5f)*2,-1,1);if(Mathf.Abs(f)<.02f)f=0;const float mid=74,half=40;d.Wipe();if(f!=0)d.Fill(241,f>0?mid-half*f:mid,22,half*Mathf.Abs(f),Kit.C(f>0?Tone.Clear:Tone.Warn));d.Line(231,mid,273,mid,2,Kit.C(Tone.White)).Show();fan.text=f==0?"IDLE":(f>0?"PUSH ":"BRAKE ")+Num(Mathf.Abs(f)*100);}
 }
 /// The small screen in front of the gear lever: which parts of us are hurt.
 sealed class AirframePage:Page {
  const float Size=232,CX=100,CY=122;readonly List<(UnitPart p,Image i)> parts=new List<(UnitPart,Image)>();readonly Image whole;readonly Lamp gear,ramp,arm;readonly BayDoor[] doors;
  public AirframePage(RectTransform r,Aircraft a):base(r,a){
   var craft=Craft.Of(a)??Craft.Lift;var tex=Files.Tex(craft.Pic("status"),false);int n=tex.height;Sprite Cut(float x,float y,float w,float h)=>Sprite.Create(tex,new Rect(x,y,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
   foreach(var l in File.ReadAllLines(craft.List("status"))){var c=l.Split('|');if(c.Length<9||c[0][0]=='@')continue;var v=c.Skip(1).Select(q=>float.Parse(q,CultureInfo.InvariantCulture)).ToArray();var p=a.partLookup.FirstOrDefault(q=>q&&q.name==c[0]);if(!p)continue;float w=v[6]*Size,h=v[7]*Size;var i=Kit.Pic(r,Cut(v[0],v[1],v[2],v[3]),CX+v[4]*Size-w/2,CY-v[5]*Size-h/2,w,h);i.enabled=false;parts.Add((p,i));}
   whole=Kit.Pic(r,Cut(0,0,n,n),CX-Size/2,CY-Size/2,Size,Size,Tone.Text);doors=a.partLookup.Where(p=>p).SelectMany(p=>p.GetComponentsInChildren<BayDoor>(true)).Distinct().ToArray();
   gear=new Lamp(r,6,246,60,20,15,"GEAR");ramp=new Lamp(r,70,246,60,20,15,"RAMP");arm=new Lamp(r,134,246,60,20,15,"GUN");Kit.Ink(r,"frame").Frame(1.5f,1.5f,197,269,1.6f,Kit.C(Tone.Line)).Show();}
  protected override void Quick(){}
  protected override void Calm(){
   foreach(var (p,i) in parts){bool off=!p||p.IsDetached();float c=off?0:Mathf.Clamp01((p.hitPoints-30)/70);bool show=off||c<.985f;if(i.enabled!=show)i.enabled=show;if(show)i.color=off?new Color(.45f,0,.12f,.9f):new Color(1,Mathf.Min(c*2,1)*.9f,0,.35f+.55f*(1-c));}
   var g=A.gearState;bool way=g==LandingGear.GearState.Extending||g==LandingGear.GearState.Retracting;gear.Set(A.gearDeployed||way,way?Tone.Warn:A.gearDeployed?Tone.Clear:Tone.Off);float o=0;foreach(var d in doors)if(d)o=Mathf.Max(o,Graft.Get<float>(d,"openAmount"));ramp.Set(o>.03f,o>.9f?Tone.Clear:o>.03f?Tone.Warn:Tone.Off);
   bool safe=A.gearDeployed;arm.Set(!safe,safe?Tone.Warn:Tone.Clear,safe?"SAFE":"GUN");}
 }
}
