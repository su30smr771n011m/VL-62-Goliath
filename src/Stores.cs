using System;using System.Collections.Generic;using System.Linq;using System.Text.RegularExpressions;using NuclearOption.SavedMission;using UnityEngine;
using Obj=UnityEngine.Object;
namespace Goliath {
 /// The radar on the mast is a loadout choice, built on the game's own airborne radar.
 static class Radar {
  public static WeaponMount Mount;static readonly Vector3 At=new Vector3(.024f,5.05f,.99f);
  public static GameObject Make(Encyclopedia enc,Transform bank,Material skin){
   var src=enc.weaponMounts.FirstOrDefault(m=>m&&m.jsonKey=="Radome1");if(!src)return null;
   var g=Obj.Instantiate(src.prefab,bank,false);g.name="VL62_MastRadar";
   var cm=g.GetComponent<ColorableMount>();if(cm)Obj.DestroyImmediate(cm);
   var part=g.GetComponent<AeroPart>();part.mass=225;Graft.Set(part,"wingArea",1f);part.dragArea=.5f;foreach(var j in part.Joints)j.breakForce=j.breakTorque=1.2e5f;
   var dome=g.transform.Find("Radome");var spin=g.transform.Find("spinner");
   foreach(var r in new[]{spin}){if(!r)continue;var a=r.GetComponent<MeshRenderer>();if(a)Obj.DestroyImmediate(a);var b=r.GetComponent<MeshFilter>();if(b)Obj.DestroyImmediate(b);var c=r.GetComponent<Collider>();if(c)Obj.DestroyImmediate(c);r.localPosition=new Vector3(0,.9f,0);}
   dome.localPosition=Vector3.zero;dome.localRotation=Quaternion.identity;dome.localScale=Vector3.one;
   var q=Files.Blocks.First(b=>b.name=="mast_radar");var m=new Mesh{name="VL62_radar_mast"};m.vertices=q.v.Select(v=>v-At).ToArray();m.normals=q.n;m.uv=q.uv;m.triangles=q.t;m.RecalculateTangents();m.RecalculateBounds();dome.GetComponent<MeshFilter>().sharedMesh=m;var mr=dome.GetComponent<MeshRenderer>();mr.sharedMaterials=new[]{skin};
   var h=Files.Hulls.First(b=>b.name=="mast_radar");var k=new Mesh{name="VL62_hull_radar"};k.vertices=h.v.Select(v=>v-At).ToArray();k.triangles=h.t;var mc=dome.GetComponent<MeshCollider>();mc.convex=true;mc.sharedMesh=k;
   Graft.Set(part,"damageMaterial",new DamageMaterial{renderers=new List<Renderer>{mr}});
   // Against aircraft it is the radome of the EW-25. Vehicles and ships give no radar return in this game, every sensor finds them by size and line of sight: this is the same rule with four times the reach of the naked eye, so a tank shows at about 25 km and a warship at 50. Nothing faster than a road vehicle, or it would see stealth aircraft too.
   var eye=g.GetComponentInChildren<global::Radar>(true);Graft.Set(eye,"visualRange",50000f);Graft.Set(eye,"magnification",4f);Graft.Set(eye,"maxSpeed",45f);g.AddComponent<Ears>();
   var w=Obj.Instantiate(src);w.name=w.jsonKey="VL62_MastRadar";w.mountName="Mast Radar";w.description="Listening mast with a three-face radar above the rotor head. Finds aircraft, vehicles and ships all around, marks enemy radars that sweep it, and can look over trees and ridges while the helicopter stays hidden.";
   w.prefab=g;w.emptyMass=225;w.mass=0;w.emptyDrag=w.drag=.5f;w.emptyCost=6;
   if(w.info){w.info=Obj.Instantiate(w.info);w.info.name="VL62_MastRadar_info";w.info.weaponName="Mast Radar";w.info.description=w.description;}
   enc.weaponMounts.RemoveAll(x=>x&&x.jsonKey==w.jsonKey);enc.weaponMounts.Add(w);Encyclopedia.WeaponLookup[w.jsonKey]=w;((INetworkDefinition)w).LookupIndex=enc.IndexLookup.Count;enc.IndexLookup.Add(w);w.Initialize();Mount=w;return g;}
  public static HardpointSet Set(Transform root,Transform hub){var t=new GameObject("mastRadarMount").transform;t.gameObject.layer=hub.gameObject.layer;t.SetParent(hub,false);t.position=root.TransformPoint(At);t.rotation=root.rotation;
   return new HardpointSet{name="Mast Radar",precludingHardpointSets=new List<byte>(),SymmetryName="",weaponOptions=new List<WeaponMount>{null,Mount},hardpoints=new List<Hardpoint>{Pylons.Point(t,hub.GetComponent<UnitPart>(),null)}};}
 }
 /// The listening half of the mast is the radar locator of the EW-25: a ground or ship radar that sweeps the helicopter goes on the map, also with our own radar switched off.
 sealed class Ears:MonoBehaviour {
  float give;RadarLocator locator;
  void Start(){give=Time.time+10;}
  void Update(){
   var r=GetComponentInChildren<global::Radar>();var air=r?r.GetAttachedUnit() as Aircraft:null;
   if(air){var g=new GameObject("radar locator");g.SetActive(false);g.transform.SetParent(transform,false);locator=g.AddComponent<RadarLocator>();Graft.Set(locator,"aircraft",air);Graft.Set(locator,"essentialParts",new[]{GetComponent<UnitPart>()});Graft.Set(locator,"onlySurface",true);g.SetActive(true);}
   if(air||Time.time>give)enabled=false;}
  void OnDestroy(){if(!(locator is null))HarmonyLib.AccessTools.Method(typeof(RadarLocator),"RadarLocator_OnPartDetached").Invoke(locator,new object[]{null});}
 }
 /// Bigger racks for a bigger wing, put together from the racks and missiles of the game.
 static class Racks {
  static GameObject Find(WeaponMount m,string n)=>m.prefab.GetComponentsInChildren<Transform>(true).First(t=>t.name==n).gameObject;
  static Transform bank;
  static Transform Turned(Transform t,float roll){t.localRotation=Quaternion.Euler(0,0,roll);return t;}
  static Transform Copy(GameObject what,Transform to,Vector3 at,Vector3 scale){var t=Obj.Instantiate(what,to,false).transform;t.name=what.name;t.localPosition=at;t.localRotation=Quaternion.identity;t.localScale=scale;return t;}
  /// Only the look of a part, without what hangs on it.
  static Transform Shell(GameObject what,Transform to,Vector3 at,Vector3 scale){var g=new GameObject(what.name);g.layer=what.layer;g.AddComponent<MeshFilter>().sharedMesh=what.GetComponent<MeshFilter>().sharedMesh;g.AddComponent<MeshRenderer>().sharedMaterials=what.GetComponent<MeshRenderer>().sharedMaterials;var t=g.transform;t.SetParent(to,false);t.localPosition=at;t.localScale=scale;return t;}
  /// The larger racks of our Su-30SM2, rebuilt here from the same pieces of the game. Those for missiles of other mods wait until these are loaded.
  public static void More(Encyclopedia enc){
   if(!bank)return;Func<string,WeaponMount> get=k=>enc.weaponMounts.FirstOrDefault(m=>m&&m.jsonKey==k&&m.prefab&&m.info);
   void Try(string key,Action<Transform> make,string needs){if(get(key)||needs.Split(' ').Any(n=>!get(n)))return;try{make(Empty(key,bank));}catch(Exception e){Plugin.Log.LogError(key+" left out: "+e);}}
   Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);var one=Vector3.one;
   Try("VL62_Atlatlx6",g=>{var q=get("Aryx_SmallCruiseMissile1_Quad");var m=Find(q,"Aryx_SmallCruiseMissile1");
    Shell(Find(q,"pylon"),g,V(0,-.006f,.355f),V(1,1,1.73f));Shell(Find(q,"pylon_01"),g,V(0,.004f,.355f),V(1,1,1.73f));Shell(Find(get("AAM2_double"),"pylon"),g,V(0,-.131f,.306f),V(1,.85f,1.73f));
    foreach(var z in new[]{1.33f,-.717f})foreach(int x in new[]{-1,1,0})Copy(m,g,V(x*.25f,x==0?-.418f:-.388f,z),one);Add(enc,q,g.gameObject,g.name,6,25,.16f,.02f,.012f,.001f);},"Aryx_SmallCruiseMissile1_Quad AAM2_double");
   // two rows of side rails, so that every missile leaves outwards and none has to pass another
   foreach(var (key,from,name,x,z,mass) in new[]{("VL62_AAM1x4","AAM1_double","aam1",.361f,.007f,60f),("VL62_AAM2x4","AAM2_double","AAM2",.393f,.187f,60f),("VL62_AAM4x4","AAM4_double","AAM2",.415f,.187f,60f)})
    Try(key,g=>{var r=get("AAM1_double");var q=get(from);var m=Find(q,name);var rail=Find(r,"pylon");Shell(rail,g,V(0,-.27f,0),V(1,1.1f,.62f));
     foreach(var y in new[]{0f,-.385f}){Shell(r.prefab,g,V(0,y,0),one);Shell(Find(r,"pylon (1)"),g,V(0,y,0),one);foreach(int s in new[]{1,-1}){Turned(Shell(rail,g,V(s*.24f,y-.258f,0),one*.65f),s*90);Turned(Copy(m,g,V(s*x,y-.258f,z),one),s*90);}}
     Add(enc,q,g.gameObject,g.name,4,mass,.3f,.05f,.02f,.003f);},"AAM1_double "+from);
   // two triple racks in line
   foreach(var (key,from,front,rear,mass) in new[]{("VL62_PAB125x6","bomb_125_triple",.75f,-.95f,50f),("VL62_PAB80LRx6","bomb_glide1_triple",.70f,-1.22f,50f)})
    Try(key,g=>{var q=get(from);foreach(var dz in new[]{front,rear}){Shell(Find(q,"pylon"),g,V(0,.002f,.065f+dz),one);foreach(var n in new[]{"bomb (1)","bomb (2)","bomb"}){var b=Find(q,n);var c=Copy(b,g,b.transform.localPosition+V(0,0,dz),one);c.localRotation=b.transform.localRotation;}}
     Add(enc,q,g.gameObject,g.name,6,mass,q.drag*1.7f,.04f,q.RCS*1.4f,.003f);},from);
   Try("VL62_PAB250LRx3",g=>{var q=get("bomb_250_glide_double");var b=Find(q,"bomb");Shell(Find(get("bomb_125_triple"),"pylon"),g,V(0,.002f,.065f),one);foreach(int s in new[]{-1,1,0})Turned(Copy(b,g,s==0?V(0,-.493f,.14f):V(s*.288f,-.216f,.14f),one),s*60);Add(enc,q,g.gameObject,g.name,3,40,.4f,.02f,.15f,.002f);},"bomb_250_glide_double bomb_125_triple");
   Try("VL62_GBM500LRx2",g=>{var q=get("bomb_500_glide_single");var b=Find(q,"bomb_500_glide");var d=get("AAM2_double");Shell(Find(d,"doubleAdapter"),g,V(0,0,-.039f),V(1.2f,1.2f,1.6f));foreach(int s in new[]{-1,1}){Shell(Find(d,"pylon"),g,V(s*.24f,-.274f,0),V(.9f,1,1));Copy(b,g,V(s*.243f,-.599f,0),one);}Add(enc,q,g.gameObject,g.name,2,50,.4f,.02f,.008f,.002f);},"bomb_500_glide_single AAM2_double");
   Try("VL62_GPO500x3",g=>{var q=get("bomb_500_double");var b=q.prefab.GetComponentInChildren<MountedMissile>(true).gameObject;var rail=Find(get("AAM2_double"),"pylon");Shell(Find(get("bomb_125_triple"),"pylon"),g,V(0,.002f,.065f),one);
    foreach(int s in new[]{-1,1,0}){Turned(Shell(rail,g,s==0?V(0,-.434f,.305f):V(s*.235f,-.196f,.305f),V(1,1,.7f)),s*60);Turned(Copy(b,g,s==0?V(0,-.647f,.342f):V(s*.419f,-.303f,.342f),one),s*60);}Add(enc,q,g.gameObject,g.name,3,60,.3f,.03f,.225f,.002f);},"bomb_500_double AAM2_double bomb_125_triple");
   // they lie on their side, but still have to fall straight down and not towards the body
   foreach(var (key,from,name) in new[]{("VL62_TuskoBx2","AShM3_single","ashm3"),("VL62_TuskoNx2","Aryx_Wep_TuskoN_Tactical","tuskoN")})
    Try(key,g=>{var q=get(from);var m=Find(q,name);var t=get("AGM_heavyx2");Shell(Find(t,"pylonTop"),g,V(0,-.08f,.2f),one);Shell(Find(t,"doubleAdapter"),g,V(0,-.08f,.01f),V(.6f,1,1.5f));foreach(int s in new[]{-1,1}){Turned(Shell(Find(get("AAM2_double"),"pylon"),g,V(s*.1f,-.3f,0),one),s*90);var c=Turned(Copy(m,g,V(s*.305f,-.3f,.1f),one),s*90);Graft.Set(c.GetComponentInChildren<MountedMissile>(true),"railDirection",s>0?MountedMissile.RailDirection.Left:MountedMissile.RailDirection.Right);}Add(enc,q,g.gameObject,g.name,2,50,.2f,.02f,.05f,.002f);},from+" AGM_heavyx2 AAM2_double");
  }
  public static void Make(Encyclopedia enc,Transform bank){
   Racks.bank=bank;
   Func<string,WeaponMount> get=k=>enc.weaponMounts.FirstOrDefault(m=>m&&m.jsonKey==k);var heavy=get("AGM_heavy_single");var quad=get("AGM1_quad");var twin=get("AGM_heavyx2");if(!heavy||!quad||!twin)return;
   var missile=Find(heavy,"agm1");var small=Find(quad,"agm1");var rack=quad.prefab;var beam=Find(twin,"doubleAdapter");var rail=Find(twin,"pylonTop");
   // the four rail launcher of the AGM-48, 1.7 times the size, for the AGM-68. A second one hung one row lower makes six
   const float K=1.7f;
   foreach(var n in new[]{4,6}){var g=Empty("VL62_AGM68x"+n,bank);
    Shell(rack,g,Vector3.zero,Vector3.one*K);if(n==6)Shell(rack,g,new Vector3(0,-.328f*K,0),Vector3.one*K);
    for(int row=0;row<n/2;row++)foreach(int s in new[]{-1,1})Copy(missile,g,new Vector3(s*.174f*K,-(.336f+.328f*row)*K,.007f),Vector3.one);
    Add(enc,heavy,g.gameObject,"VL62_AGM68x"+n,n,n==4?80:120,n==4?.33f:.46f,n==4?.03f:.04f,n*.025f,n==4?.005f:.007f);}
   // two or four AGM-48 launchers on one beam
   foreach(var n in new[]{8,16}){var g=Empty("VL62_AGM48x"+n,bank);var Z=n==8?new[]{0f}:new[]{-.84f,.84f};
    if(n==16)Shell(rail,g,new Vector3(0,-.09f,0),new Vector3(1.15f,1,1.35f));
    foreach(var z in Z){Shell(beam,g,new Vector3(0,n==16?-.12f:0,z+.03f),new Vector3(1.75f,.9f,.9f));foreach(int s in new[]{-1,1}){var at=new Vector3(s*.315f,n==16?-.27f:-.15f,z);Shell(rack,g,at,Vector3.one);foreach(int a in new[]{-1,1})foreach(var y in new[]{-.336f,-.664f})Copy(small,g,at+new Vector3(a*.174f,y,.007f),Vector3.one);}}
    Add(enc,quad,g.gameObject,"VL62_AGM48x"+n,n,n==8?80:200,n==8?.42f:.75f,n==8?.03f:.06f,n*.00375f,n==8?.006f:.012f);}
   // two GPO-2P side by side on a wider twin beam
   var auger=get("bomb_penetrator1_mount");var pair=get("bomb_500_double");
   if(auger&&pair){var g=Empty("VL62_Augerx2",bank);var bomb=Find(auger,"bomb");var hook=Find(auger,"pylon");Shell(Find(pair,"doubleAdapter"),g,new Vector3(0,0,-.04f),new Vector3(1.6f,1.2f,1.4f));
    foreach(int i in new[]{-1,1}){Shell(hook,g,new Vector3(i*.31f,-.274f,.02f),Vector3.one);Copy(bomb,g,new Vector3(i*.31f,-.545f,.36f),Vector3.one);}
    Add(enc,auger,g.gameObject,"VL62_Augerx2",2,60,.8f,.03f,.2f,.003f);}
  }
  static Transform Empty(string n,Transform bank){var g=new GameObject(n);g.layer=0;g.transform.SetParent(bank,false);return g.transform;}
  static void Add(Encyclopedia enc,WeaponMount like,GameObject g,string key,int ammo,float empty,float drag,float emptyDrag,float rcs,float emptyRcs){
   foreach(var t in g.GetComponentsInChildren<Transform>(true))t.gameObject.layer=like.prefab.layer;
   var w=Obj.Instantiate(like);w.name=w.jsonKey=key;w.prefab=g;w.ammo=ammo;w.emptyMass=empty;w.drag=drag;w.emptyDrag=emptyDrag;w.RCS=rcs;w.emptyRCS=emptyRcs;w.emptyCost=0;
   enc.weaponMounts.RemoveAll(x=>x&&x.jsonKey==key);enc.weaponMounts.Add(w);Encyclopedia.WeaponLookup[key]=w;((INetworkDefinition)w).LookupIndex=enc.IndexLookup.Count;enc.IndexLookup.Add(w);w.Initialize();w.ammo=ammo;w.mountName=w.info.weaponName+" x"+ammo;}
 }
 /// Five pairs of wing pylons, with what makes sense on a big, slow and low flying aircraft.
 static class Pylons {
  /// Key of the store, and the pylons that take it, 1 next to the body, 5 at the tip. Order is the order in the menu. Limits: 2.5, 1.7, 1.5, 1 and 0.5 tons; wide stores keep clear of their neighbours.
  static readonly (string key,string on)[] Legal={
   ("AGM_heavy_single","12345"),("AGM_heavyx2","12345"),("AGM_heavy_triple","13"),("VL62_AGM68x4","123"),("VL62_AGM68x6","12"),("AGM1_quad","12345"),("VL62_AGM48x8","1234"),("VL62_AGM48x16","123"),("ATGM1_quad","12345"),("AGM2_6Pod","1234"),("KEM1_single","1234"),("KEM1_double","123"),
   ("Aryx_FastAGM1_x1","45"),("Aryx_FastAGM1_x2","12345"),("Aryx_FastAGM1_x3","12345"),("Aryx_SmallCruiseMissile1_Single","45"),("Aryx_SmallCruiseMissile1_Double","12345"),("Aryx_SmallCruiseMissile1_Triple","12345"),("Aryx_SmallCruiseMissile1_Quad","1234"),("VL62_Atlatlx6","123"),
   ("RocketPod1_single","45"),("RocketPod1_triple","1234"),("Rocket2_4Pod","12345"),("Rocket2_4Podx3","123"),("Aryx_HeavyRocket1_x1","45"),("Aryx_HeavyRocket1_x2","12345"),("Aryx_HeavyRocket1_x3","12345"),("Aryx_HeavyRocket1_x4","12345"),
   ("Gunpod12.7mm","12345"),("gunpod_20mm","1234"),("gun_57mm_pod","12"),
   ("bomb_125_single","45"),("bomb_125_double","12345"),("bomb_125_triple","12345"),("bomb_125_quad","12345"),("VL62_PAB125x6","123"),("bomb_250_single","12345"),("bomb_250_triple","1234"),("bomb_500_single","12345"),("bomb_500_double","1234"),("VL62_GPO500x3","12"),("bomb_cluster1_single","12345"),("Aryx_ClusterBomb1_Single","12345"),("Aryx_ClusterBomb1_Double","1234"),("aryx_wep_bombletdispenser_single","12345"),("bomb_penetrator1_mount","123"),("VL62_Augerx2","1"),
   ("bomb_glide1_single","45"),("bomb_glide1_double","12345"),("bomb_glide1_double_line","1234"),("bomb_glide1_triple","12345"),("VL62_PAB80LRx6","123"),("bomb_250_glide_single","12345"),("bomb_250_glide_double","1234"),("VL62_PAB250LRx3","123"),("bomb_350_glide_single","1234"),("bomb_350_glide_double","1234"),("bomb_350_glide_triple","123"),("aryx_glidebomb400_single","1234"),("aryx_glidebomb400_double","123"),("bomb_500_glide_single","1234"),("VL62_GBM500LRx2","123"),
   ("AShM2_single","12"),("AShM2_double","12"),("AShM1_single","12"),("AShM1x2","1"),("AShM3_single","123"),("VL62_TuskoBx2","12"),("P_CruiseMissile20kt_single","12"),("ARM1_single","12"),("ARM1_double","1"),("Aryx_Wep_ARM2_single","12345"),("Aryx_Wep_ARM2_double","12345"),
   ("IRMS1_single","45"),("IRMS1_double","12345"),("IRMS1_triple","12345"),("AAM3_single","45"),("AAM3_double","12345"),("Aryx_SRIRM1_Single","45"),("Aryx_SRIRM1_Double","12345"),("Aryx_LRIRM1_Single","45"),("Aryx_LRIRM1_Double","12345"),("Aryx_LRIRM1_Triple","12345"),("AAM1_single","12345"),("AAM1_double","12345"),("AAM1_triple","12345"),("VL62_AAM1x4","123"),("AAM2_single","45"),("AAM2_double","12345"),("AAM2_triple","1234"),("VL62_AAM2x4","123"),("VL62_AAM4x4","123"),
   ("BallisticMissile1_single","1"),("BallisticMissile1_tacNuke_single","1"),("nuclearBomb1_external","1234"),("nuclearBomb1_strategic_external","1234"),("Aryx_Wep_TuskoN_Tactical","123"),("VL62_TuskoNx2","12"),("AIR-2_Genie_single","1234"),
   ("ECMPod1","12345"),("JammingPod1","1234"),("Aryx_SmallJammingPod","1234"),("AGM_scanner1_double_compact","12345"),("AGM_scanner1_double_line","12345"),("Aryx_ExternalTargetingPod","12345"),("Aryx_ExternalFlareLauncher16","12345"),("Aryx_ExternalFlareLauncher32","12345"),
   ("Aryx_DropTank450","123"),("Aryx_DropTank1200","12"),("Aryx_DropTank2000","1")};
  static readonly List<WeaponManager> all=new List<WeaponManager>();static int count=-1;
  public static void Clear(){all.Clear();count=-1;}
  static readonly (float x,float y,float z,string on)[] Spots={(4.75f,-1.23f,1.31f,"wing1_R"),(6.2f,-1.46f,1.17f,"wing2_R"),(7.6f,-1.68f,1.02f,"wing2_R"),(8.95f,-1.92f,.9f,"wing2_F"),(10.25f,-2.10f,.78f,"wing2_F")};
  public static Hardpoint Point(Transform t,UnitPart part,Renderer pylon){
   var h=new Hardpoint{transform=t,part=part,bayDoors=new BayDoor[0],BuiltInWeapons=new Weapon[0],BuiltInTurrets=new Turret[0],Pylon=pylon};
   var f=Graft.Field(typeof(Hardpoint),"pylonOptions");var et=f.FieldType.GetElementType();var a=Array.CreateInstance(et,pylon?1:0);if(pylon){var o=Activator.CreateInstance(et,true);Graft.Set(o,"cargo",false);Graft.Set(o,"renderer",pylon);a.SetValue(o,0);}f.SetValue(h,a);return h;}
  public static void Fit(Aircraft air,AircraftDefinition d,Dictionary<string,Transform> V){
   var wm=air.weaponManager;all.Add(wm);var root=air.transform;var sets=wm.hardpointSets.Where(s=>s.name!="Floor Turret Mount").ToList();
   foreach(var c in sets.Where(c=>c.name.StartsWith("Cargo Bay")))c.massLimit=c.name=="Cargo Bay"?40000:20000;
   for(int i=0;i<5;i++){
    var set=new HardpointSet{name=new[]{"Wing Pylons, Inner","Wing Pylons 2","Wing Pylons 3","Wing Pylons 4","Wing Pylons, Outer"}[i],precludingHardpointSets=new List<byte>(),SymmetryName="",weaponOptions=new List<WeaponMount>{null},hardpoints=new List<Hardpoint>()};
    foreach(var n in new[]{"L","R"}){int s=n=="L"?-1:1;var part=V[Spots[i].on+n];
     var t=new GameObject("pylonMount_"+n+(i+1)).transform;t.gameObject.layer=part.gameObject.layer;t.SetParent(part,false);t.position=root.TransformPoint(new Vector3(Spots[i].x*s,Spots[i].y,Spots[i].z));t.rotation=root.rotation;
     var r=Build.PylonSkin(part,"pylon_"+n+(i+1));set.hardpoints.Add(Point(t,part.GetComponent<UnitPart>(),r));}
    sets.Add(set);}
   if(Radar.Mount)sets.Add(Radar.Set(root,root.GetComponentsInChildren<Transform>(true).First(t=>t.name=="hub_U")));
   if(Cannon.Mount)sets.Add(Cannon.Set(root,V["floor_FF"]));
   wm.hardpointSets=sets.ToArray();count=-1;Refresh();
   // what it carries when nothing else is chosen
   var L=Encyclopedia.WeaponLookup;Func<string,Loadout.Mount> g=k=>k!=null&&L.TryGetValue(k,out var m)&&m?Loadout.Mount.FromWeaponMountSafe(m):Loadout.Mount.Empty;
   Func<string[],Loadout> make=w=>{var l=new List<Loadout.Mount>();for(int i=0;i<sets.Count;i++)l.Add(Loadout.Mount.Empty);int p=sets.FindIndex(s=>s.name.StartsWith("Wing Pylons"));for(int i=0;i<5;i++)l[p+i]=g(w[i]);int r=sets.FindIndex(q=>q.name=="Mast Radar"),c=sets.FindIndex(q=>q.name=="Chin Gun");if(r>=0)l[r]=g(w[5]);if(c>=0)l[c]=g(Cannon.Key);var o=new Loadout(l);o.DebugCopyRuntimeToInspector();return o;};
   var P=d.aircraftParameters;P.DefaultPlayerLoadout=make(new[]{"VL62_AGM68x4","VL62_AGM48x8","Rocket2_4Podx3","RocketPod1_triple","AAM3_double","VL62_MastRadar"});
   P.StandardLoadouts=new[]{new StandardLoadout{Name="Gunship",FuelRatio=.5f,loadout=make(new[]{"VL62_AGM68x4","VL62_AGM48x8","Rocket2_4Podx3","RocketPod1_triple","AAM3_double","VL62_MastRadar"})},new StandardLoadout{Name="Tank hunter",FuelRatio=.5f,loadout=make(new[]{"VL62_AGM68x6","VL62_AGM68x4","VL62_AGM68x4","VL62_AGM48x8","AAM3_double","VL62_MastRadar"})},new StandardLoadout{Name="Anti-ship",FuelRatio=.6f,loadout=make(new[]{"AShM1x2","AShM2_double","VL62_AGM48x8","ECMPod1","AAM3_double","VL62_MastRadar"})},new StandardLoadout{Name="Escort",FuelRatio=.6f,loadout=make(new[]{"VL62_AGM48x8","AAM1_triple","AAM1_triple","ECMPod1","AAM3_double","VL62_MastRadar"})},new StandardLoadout{Name="Transport",FuelRatio=.6f,loadout=make(new string[]{null,null,null,null,"AAM3_double",null})}};
  }
  /// Runs on every scene change, so stores added late by other mods show up too.
  public static void Refresh(){
   all.RemoveAll(w=>!w);if(all.Count==0||Encyclopedia.WeaponLookup==null)return;if(Encyclopedia.i)Racks.More(Encyclopedia.i);var known=Encyclopedia.i?Encyclopedia.i.weaponMounts:null;known=known??Encyclopedia.WeaponLookup.Values.ToList();if(known.Count==count)return;count=known.Count;
   var by=new Dictionary<string,WeaponMount>();foreach(var m in known)if(m&&m.prefab&&!Graft.Get<bool>(m,"disabled"))by[m.jsonKey]=m;var ok=Legal.Where(l=>by.ContainsKey(l.key)).Select(l=>by[l.key]).ToList();
   foreach(var wm in all){int k=0;foreach(var s in wm.hardpointSets)if(s.name.StartsWith("Wing Pylons")){char at=(char)('1'+k++);s.weaponOptions.Clear();s.weaponOptions.Add(null);s.weaponOptions.AddRange(Legal.Where(l=>l.on.IndexOf(at)>=0&&by.ContainsKey(l.key)).Select(l=>by[l.key]));}}
   Plugin.Log.LogInfo($"wing pylons accept {ok.Count} of {known.Count} stores: "+string.Join(", ",ok.Select(m=>m.jsonKey)));
  }
 }
}
