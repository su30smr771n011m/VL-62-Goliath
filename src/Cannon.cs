using System;using System.Collections.Generic;using System.Linq;using UnityEngine;
using Obj=UnityEngine.Object;
namespace Goliath {
 /// The 35 mm in the chin: the game's own aimed turret, with our mount around it. The ring lies flat on the sloping belly; barrel, yoke and rods run back into the two buffers with every shot.
 static class Cannon {
  public const string Key="VL62_Chin35";static readonly Vector3 At=new Vector3(0,-4.690f,10.95f);const float Tilt=6.6f;public static WeaponMount Mount;public static readonly List<WeaponMount> Belts=new List<WeaponMount>();
  public static Mesh Shape(string name){var q=Files.Blocks.First(b=>b.name==name);var m=new Mesh{name="VL62_"+name};m.vertices=q.v;m.normals=q.n;m.uv=q.uv;m.triangles=q.t;m.RecalculateTangents();m.RecalculateBounds();return m;}
  static void Dress(Transform t,string block,Material skin){var f=t.GetComponent<MeshFilter>();if(!f)f=t.gameObject.AddComponent<MeshFilter>();f.sharedMesh=Shape(block);var r=t.GetComponent<MeshRenderer>();if(!r)r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=new[]{skin};}
  static Transform Child(Transform on,string name){var g=new GameObject(name);g.layer=on.gameObject.layer;g.transform.SetParent(on,false);return g.transform;}
  public static void Make(Encyclopedia enc,Transform bank,Material skin){
   var src=enc.weaponMounts.FirstOrDefault(m=>m&&m.jsonKey=="turret_30mm_chaingun");if(!src)return;
   var g=Obj.Instantiate(src.prefab,bank,false);g.name="VL62_Chin35";
   var tu=g.GetComponentInChildren<Turret>(true);var gun=g.GetComponentInChildren<Gun>(true);var turn=tu.transform;var tip=Graft.Get<Transform>(tu,"elevationTransform");var slide=Graft.Get<Transform>(gun,"recoilTransform");var muzzle=Graft.Get<Transform[]>(gun,"muzzles")[0];
   foreach(var t in new[]{gun.transform,slide}){t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;}
   Dress(Child(g.transform,"ring"),"gun35_fixed",skin);Dress(turn,"gun35_yaw",skin);Dress(Child(tip,"cradle"),"gun35_cradle",skin);Dress(slide,"gun35_recoil",skin);
   muzzle.localPosition=new Vector3(0,0,3.92f);Blast(enc,gun,muzzle);foreach(var s in g.GetComponentsInChildren<SetGlobalParticles>(true))Graft.Get<List<ParticleSystem>>(s,"systems").RemoveAll(p=>!p);
   Graft.Set(tu,"traverseRate",50f);Graft.Set(tu,"traverseRange",110f);Graft.Set(tu,"elevationRate",32f);Graft.Set(tu,"minElevation",-45f);Graft.Set(tu,"maxElevation",5f);
   Graft.Set(gun,"fireRate",550f);Graft.Set(gun,"bulletSpread",.8f);Graft.Set(gun,"bulletSelfDestruct",7f);Graft.Set(gun,"recoilImpulse",1000f);Graft.Set(gun,"recoilTravel",.05f);Graft.Set(gun,"recoilRate",26f);Graft.Set(gun,"recoilReturnRate",14f);Graft.Set(gun,"pitch",.8f);Graft.Set(gun,"tracerSize",2.4f);
   tu.gameObject.AddComponent<Stops>();
   // --- rounds. Yardstick: the Brawler's 35 mm, 1175 m/s, pierce 800, blast 0.15
   var big=enc.weaponMounts.Where(m=>m&&m.prefab).SelectMany(m=>m.prefab.GetComponentsInChildren<Gun>(true)).FirstOrDefault(q=>q.info&&q.info.name=="Gun57mm_Aerial");
   Func<Gun,GameObject[]> hits=q=>new[]{"impactEffectGround","impactEffectConcrete","impactEffectArmor","impactEffectWater","selfDestructEffect"}.Select(n=>Graft.Get<GameObject>(q,n)).ToArray();
   var small=enc.weaponMounts.Where(m=>m&&m.prefab).SelectMany(m=>m.prefab.GetComponentsInChildren<Gun>(true)).FirstOrDefault(q=>q.info&&q.info.name=="Gun20mm_Rotary");
   var burst=hits(big?big:gun);Shed.Charge=burst[4]?burst[4]:burst[2];var spark=hits(small?small:gun);spark[4]=null;Color amber=new Color(32,14,1),green=new Color(5,40,6);
   WeaponInfo I(string tag,string name,string tiny,string text,float v,float drag,float pierce,float blast,float tier,float land,float air,float cost){var i=Obj.Instantiate(src.info);i.name=Key+tag+"_info";i.weaponName=name;i.shortName=tiny;i.description=text;i.muzzleVelocity=v;i.dragCoef=drag;i.pierceDamage=pierce;i.blastDamage=blast;i.armorTierEffectiveness=tier;i.massPerRound=1.6f;i.costPerRound=cost;i.effectiveness.antiSurface=land;i.effectiveness.antiAir=air;return i;}
   var mix=I("","35mm Autocannon, APDS-HEI","35MM MIX","A single 35mm autocannon in a recoil-damped chin mount. The belt mixes two high explosive incendiary shells with one armor piercing sabot round, effective against most ground vehicles, buildings and low flying aircraft at ranges of up to 3km.",1175,.25f,400,.22f,5,.45f,.3f,.00012f);
   var sabot=I("_sabot","35mm APDS","35MM APDS","",1385,.18f,900,0,6,.45f,.1f,.0002f);
   var dart=I("_dart","35mm Autocannon, APFSDS","35MM AP","A single 35mm autocannon in a recoil-damped chin mount. Fires fin-stabilized sabot rounds that keep their speed over distance, effective against heavily armored vehicles. The rounds carry no explosive and need a direct hit.",1440,.12f,1400,0,7,.55f,.1f,.0004f);
   var shell=I("_shell","35mm Autocannon, HEI","35MM HE","A single 35mm autocannon in a recoil-damped chin mount. Fires high explosive incendiary shells with a proximity fuse, effective against aircraft, light vehicles and buildings. Weak against armor.",1175,.25f,400,.22f,4,.35f,.45f,.00012f);
   float Reach(WeaponInfo i,float x)=>(Mathf.Exp(i.dragCoef/i.muzzleVelocity*x)-1)/i.dragCoef;
   Round R(WeaponInfo i,GameObject[] h,Color c,bool he)=>new Round{info=i,hit=h,light=c,fuse=he,bursts=he,life=he?Reach(i,5000):25};      // shells burst by themselves at 5 km; a sabot round has nothing in it that could, it flies until it hits the ground
   var hei=R(mix,burst,amber,true);Belt.Loads[0]=new[]{hei,hei,R(sabot,spark,green,false)};Belt.Loads[1]=new[]{R(dart,spark,green,false)};Belt.Loads[2]=new[]{R(shell,burst,amber,true)};
   Belts.Clear();Mount=null;gun.gameObject.AddComponent<Belt>();
   void Add(int load,string tag,WeaponInfo i,int rounds,string label){
    var p=load==0?g:Obj.Instantiate(g,bank,false);p.name=Key+tag;var u=p.GetComponentInChildren<Gun>(true);u.GetComponent<Belt>().load=load;Graft.Set(u,"info",i);Graft.Set(u,"magazineCapacity",rounds);Graft.Set(u,"proximityTimer",load!=1);
    var w=Obj.Instantiate(src);w.name=w.jsonKey=Key+tag;w.GearSafety=true;w.prefab=p;w.info=i;w.ammo=rounds;w.emptyMass=520;w.mass=520+1.6f*rounds;w.emptyCost=1.2f;w.emptyDrag=w.drag=.12f;w.RCS=w.emptyRCS=.01f;Graft.Set(w,"disabled",false);
    enc.weaponMounts.RemoveAll(x=>x&&x.jsonKey==w.jsonKey);enc.weaponMounts.Add(w);Encyclopedia.WeaponLookup[w.jsonKey]=w;((INetworkDefinition)w).LookupIndex=enc.IndexLookup.Count;enc.IndexLookup.Add(w);w.Initialize();w.ammo=rounds;w.mountName=label;Belts.Add(w);if(load==0)Mount=w;}
   Add(1,"_AP",dart,150,"35mm APFSDS (150 rounds)");Add(2,"_HE",shell,300,"35mm HEI (300 rounds)");Add(0,"",mix,300,"35mm APDS-HEI (300 rounds)");}
  /// Flash and smoke of the T9K45, which it has from the AeroSentry. The smoke stays behind in the air, the flash stays on the muzzle.
  static void Blast(Encyclopedia enc,Gun gun,Transform muzzle){
   var don=Encyclopedia.Lookup.TryGetValue("SPAAG1",out var u)&&u is UnitDefinition d&&d.unitPrefab?d.unitPrefab.GetComponentsInChildren<Gun>(true).FirstOrDefault(q=>Graft.Get<ParticleSystem[]>(q,"muzzleParticles").Any(p=>p&&p.name=="muzzleFlashL")):null;
   if(!don){Plugin.Log.LogWarning("no AeroSentry, the gun keeps the flash of the chaingun");foreach(Transform c in muzzle){c.localPosition=new Vector3(0,0,.05f);c.localScale*=1.35f;}return;}
   var ps=Graft.Get<ParticleSystem[]>(don,"muzzleParticles");var flash=ps.First(p=>p&&p.name=="muzzleFlashL").transform;var smoke=ps.First(p=>p&&p.name=="muzzle_L").transform;var mf=don.GetComponent<MeshFilter>();float ahead=mf&&mf.sharedMesh?flash.localPosition.z-mf.sharedMesh.bounds.max.z:.1f;
   foreach(var c in muzzle.Cast<Transform>().ToArray())Obj.DestroyImmediate(c.gameObject);
   Transform Take(Transform from,float z){var t=Obj.Instantiate(from.gameObject,muzzle,false).transform;t.name="VL62_"+from.name;t.localPosition=new Vector3(0,0,z);t.localRotation=from.localRotation;return t;}
   var f=Take(flash,ahead);var s=Take(smoke,0);foreach(var c in s.Cast<Transform>().ToArray())if(!c.GetComponent<ParticleSystem>())Obj.DestroyImmediate(c.gameObject);
   Graft.Set(gun,"muzzleParticles",new[]{s.GetComponent<ParticleSystem>(),f.GetComponent<ParticleSystem>()});Graft.Set(gun.gameObject.AddComponent<SetGlobalParticles>(),"systems",new List<ParticleSystem>{s.GetComponent<ParticleSystem>()});}
  public static HardpointSet Set(Transform root,Transform nose){var t=new GameObject("chinGunMount").transform;t.gameObject.layer=nose.gameObject.layer;t.SetParent(nose,false);t.position=root.TransformPoint(At);t.rotation=root.rotation*Quaternion.Euler(-Tilt,0,0);
   return new HardpointSet{name="Chin Gun",precludingHardpointSets=new List<byte>(),SymmetryName="",weaponOptions=new List<WeaponMount>{null}.Concat(Belts.OrderByDescending(m=>m==Mount)).ToList(),hardpoints=new List<Hardpoint>{Pylons.Point(t,nose.GetComponent<UnitPart>(),null)}};}
 }
}
