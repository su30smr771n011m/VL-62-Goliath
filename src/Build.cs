using System;using System.Collections.Generic;using System.Linq;using Mirage;using NuclearOption.SavedMission;using UnityEngine;
using Obj=UnityEngine.Object;
namespace Goliath {
 /// Puts the aircraft together from the stock VL-49 (body, cockpit, gear, ramp, cargo) and the stock Ibis (rotors, engines, fans, controls).
 static partial class Build {
  const float S=1.75f;static Craft craft;
  static Transform bank,root;static Dictionary<string,Transform> V,U;static readonly Dictionary<string,Material> M=new Dictionary<string,Material>();static readonly List<Renderer> added=new List<Renderer>(),close=new List<Renderer>();
  static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException(m);}
  static Dictionary<string,Transform> Names(GameObject g){var d=new Dictionary<string,Transform>();foreach(var t in g.GetComponentsInChildren<Transform>(true))if(!d.ContainsKey(t.name))d.Add(t.name,t);return d;}
  static AeroPart Part(Transform t)=>t.GetComponent<AeroPart>();
  /// Ibis upper deck to our size and position, and the same for the fan tail.
  static Vector3 Deck(Vector3 v)=>new Vector3(v.x*S,(v.y+.24f)*S+.42f,(v.z+.03f)*S+.9f);
  static Vector3 Tail(Vector3 v)=>new Vector3(v.x*2-Mathf.Sign(v.x)*.35f,(v.y+.45f)*2-.1f,(v.z+6.2f)*2-10.85f);
  static Vector3 In(Vector3 v)=>root.TransformPoint(v);
  static void Kill(Transform t){if(t)Obj.DestroyImmediate(t.gameObject);}
  static void Move(Transform t,Transform parent,Vector3 at,bool upright=false){var r=t.rotation;t.SetParent(parent,true);t.position=In(at);t.rotation=upright?root.rotation:r;}
  static Quaternion Hinge(Vector3 axis,Vector3 fwd){axis.Normalize();var z=(fwd-axis*Vector3.Dot(axis,fwd)).normalized;return Quaternion.LookRotation(z,Vector3.Cross(z,axis));}
  static Transform Child(Transform p,string n,Vector3 at,Quaternion r){var t=new GameObject(n).transform;t.gameObject.layer=p.gameObject.layer;t.SetParent(p,false);t.position=In(at);t.rotation=root.rotation*r;return t;}

  static Mesh Shape(string name,Transform local,IList<Block> L){
   var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var col=new List<Color32>();var sub=new List<int[]>();
   foreach(var b in L){int o=v.Count;for(int i=0;i<b.v.Length;i++){v.Add(local.InverseTransformPoint(In(b.v[i])));n.Add(local.InverseTransformDirection(root.TransformDirection(b.n[i])));}uv.AddRange(b.uv);col.AddRange(b.c);sub.Add(b.t.Select(i=>i+o).ToArray());}
   var m=new Mesh{name="VL62_"+name};if(v.Count>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetColors(col);m.subMeshCount=sub.Count;for(int i=0;i<sub.Count;i++)m.SetTriangles(sub[i],i);m.RecalculateTangents();m.RecalculateBounds();return m;}
  static readonly Dictionary<string,Mesh> plain=new Dictionary<string,Mesh>();
  static Mesh Plain(string n){if(plain.TryGetValue(n,out var m)&&m)return m;var b=Files.Blocks.First(x=>x.name==n);m=new Mesh{name="VL62_"+n};m.vertices=b.v;m.normals=b.n;m.uv=b.uv;m.triangles=b.t;m.RecalculateTangents();m.RecalculateBounds();return plain[n]=m;}
  static Material sheetG;
  static readonly string[] skins={"QuadVTOL1_skin","UtilityHelo1_skin","new_H","new_N","new_F","new_S","new_G","new_R"};
  static void Bare(Transform t){var r=t.GetComponent<MeshRenderer>();if(r)Obj.DestroyImmediate(r);var f=t.GetComponent<MeshFilter>();if(f)Obj.DestroyImmediate(f);}
  /// Our surfaces for one part: one renderer per texture sheet, all of them registered for paint and damage.
  static List<Renderer> Skin(Transform part,Transform holder,bool keep,params string[] names){
   var up=part.GetComponent<UnitPart>();var L=Files.Blocks.Where(b=>names.Contains(b.name)).ToList();foreach(var n in names)Require(L.Any(b=>b.name==n),"no shape "+n);
   // vents get something dark behind them, or the sky shows through
   foreach(var b in L.Where(b=>b.mat=="honeycomb").ToArray())L.Add(new Block{name=b.name,mat="Matte_black",v=b.v.Select((v,i)=>v-b.n[i]*.05f).ToArray(),n=b.n,uv=b.uv,c=b.c,t=b.t});
   var own=new List<Renderer>();if(!keep)Bare(holder);
   var S_=L.Where(b=>skins.Contains(b.mat)).GroupBy(b=>b.mat).ToList();var rest=L.Where(b=>!skins.Contains(b.mat)).ToList();bool first=true;
   foreach(var g in S_){
    var q=g.ToList();if(first)q.AddRange(rest);first=false;
    // one submesh per material
    var by=q.GroupBy(b=>b.mat).ToList();var flat=by.Select(k=>Merge(k.ToList())).ToList();
    var o=new GameObject(names[0]+"_"+g.Key);o.layer=holder.gameObject.layer;o.transform.SetParent(holder,false);
    o.AddComponent<MeshFilter>().sharedMesh=Shape(names[0]+"_"+g.Key,o.transform,flat);var r=o.AddComponent<MeshRenderer>();r.sharedMaterials=by.Select(k=>Mat(k.Key)).ToArray();own.Add(r);added.Add(r);
   }
   if(up){var dm=Graft.Get<DamageMaterial>(up,"damageMaterial");var l=new List<Renderer>();if(keep){l.AddRange(dm.renderers.Where(x=>x));var r=part.GetComponent<Renderer>();if(l.Count==0&&r)l.Add(r);}else l.AddRange(dm.renderers.Where(x=>x&&x.transform!=part&&x.transform!=holder));l.AddRange(own);Graft.Set(up,"damageMaterial",new DamageMaterial{threshold=dm.threshold,indices=dm.indices,renderers=l});}
   return own;}
  /// A pylon only shows when it carries something, like on the stock aircraft.
  public static Renderer PylonSkin(Transform part,string block){var r=Skin(part,part,true,block)[0];r.enabled=false;var g=V["cockpit"].GetComponent<LODGroup>();var l=g.GetLODs();for(int i=0;i<2;i++)l[i].renderers=l[i].renderers.Concat(new[]{r}).ToArray();g.SetLODs(l);return r;}
  static Block Merge(List<Block> L){if(L.Count==1)return L[0];int o=0;var t=new List<int>();foreach(var b in L){t.AddRange(b.t.Select(i=>i+o));o+=b.v.Length;}return new Block{name=L[0].name,mat=L[0].mat,v=L.SelectMany(b=>b.v).ToArray(),n=L.SelectMany(b=>b.n).ToArray(),uv=L.SelectMany(b=>b.uv).ToArray(),c=L.SelectMany(b=>b.c).ToArray(),t=t.ToArray()};}
  static Material Mat(string n){Require(M.TryGetValue(n,out var m),"no material "+n);return m;}
  static Material matte;
  /// Plain paint in one colour.
  public static Material Dark(string name,Color c){var m=new Material(matte){name=name};foreach(var n in new[]{"_BaseColor","_Color"})if(m.HasProperty(n))m.SetColor(n,c);return m;}
  static Material Sheet(string n,bool maps){
   var m=new Material(Mat("QuadVTOL1_skin")){name="VL62_"+n};var c=Files.Tex(n+"_bdfcamo",false);m.SetTexture("_Basecolor",c);m.SetTexture("_Livery",c);m.SetTexture("_BasecolorDmg",Files.Tex(n+"_dmg",false));var nm=Files.Tex(n+"_normal",true);m.SetTexture("_Normal",nm);m.SetTexture("_NormalDmg",Files.Tex(n+"_dmgn",true));
   if(maps){m.SetTexture("_AO",Files.Tex(n+"_ao",true));m.SetTexture("_Metallic",Files.Tex(n+"_metal",true));}
   else{m.SetTexture("_AO",Texture2D.whiteTexture);var p=new Texture2D(1,1,TextureFormat.RGBA32,false,true){name="VL62_matt"};p.SetPixel(0,0,new Color(0,0,0,.38f));p.Apply();m.SetTexture("_Metallic",p);}
   return m;}
  /// Solid shapes for crashes and hits.
  static void Solid(Transform part,bool keep,params string[] names){
   var old=part.GetComponents<Collider>();var pm=old.Length>0?old[0].sharedMaterial:root.GetComponent<Collider>().sharedMaterial;if(!keep)foreach(var c in old)Obj.DestroyImmediate(c);
   foreach(var h in Files.Hulls.Where(x=>names.Contains(x.name))){var m=new Mesh{name="VL62_hull_"+h.name};m.vertices=h.v.Select(v=>part.InverseTransformPoint(In(v))).ToArray();m.triangles=h.t;m.RecalculateBounds();var c=part.gameObject.AddComponent<MeshCollider>();c.convex=true;c.sharedMesh=m;c.sharedMaterial=pm;}
  }
  static PartJoint Joint(PartJoint like,UnitPart to,float force,UnitPart tensor=null)=>new PartJoint{connectedPart=to,tensor=tensor,breakForce=force,breakTorque=force,solverIterations=6,breakSound=like?.breakSound};
  /// what a part stops: subtracted from every hit, and how much of the rest it takes to destroy it
  static void Guard(Transform t,float pierce,float toughness,float blast,float blastToughness){var a=Part(t).GetArmorProperties();a.pierceArmor=pierce;a.pierceTolerance=toughness;a.blastArmor=blast;a.blastTolerance=blastToughness;}
  static void Tune(Transform t,float mass,float wing,float drag){var p=Part(t);p.mass=mass;Graft.Set(p,"wingArea",wing);p.dragArea=drag;}
  static void Lift(Transform t,Quaternion r,Vector3 centre){var p=Part(t);var l=t.Cast<Transform>().FirstOrDefault(x=>x.name.EndsWith("liftNormal"));if(!l){l=new GameObject(t.name+"_liftNormal").transform;l.SetParent(t,false);}l.position=t.position;l.rotation=root.rotation*r;Graft.Set(p,"liftNormal",l);Graft.Set(p,"centerOfLift",centre);}

  /// A mesh of the game by its name: from the prefabs given, or from whatever the game has loaded.
  static Mesh Find(IEnumerable<GameObject> prefabs,string name)=>prefabs.SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)).Select(f=>f.sharedMesh).FirstOrDefault(m=>m&&m.name==name)??Resources.FindObjectsOfTypeAll<Mesh>().FirstOrDefault(m=>m.name==name);
  public static void Make(Encyclopedia enc){
   Encyclopedia.Lookup.TryGetValue("QuadVTOL1",out var a);Encyclopedia.Lookup.TryGetValue("UtilityHelo1",out var b);Require(a&&b,"VL-49 or UH-90 is missing");
   var body=((AircraftDefinition)a).unitPrefab;var deck=((AircraftDefinition)b).unitPrefab;
   Mixer.Setup(((AircraftDefinition)a).aircraftParameters,deck.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).First(m=>m&&m.name=="UtilityHelo1_skin").GetTexture("_Basecolor"));
   Files.Load((from,name)=>Find(from=="QuadVTOL1"?new[]{body}:from=="UtilityHelo1"?new[]{deck}:enc.aircraft.Where(x=>x&&x.unitPrefab).Select(x=>x.unitPrefab),name));M.Clear();
   if(bank)Obj.DestroyImmediate(bank.gameObject);
   var bg=new GameObject("VL62 templates");bg.SetActive(false);Obj.DontDestroyOnLoad(bg);bank=bg.transform;Pylons.Clear();bool first=true;
   foreach(var c in Craft.All){craft=c;c.Definition=null;
    try{c.Definition=One(enc,(AircraftDefinition)a,(AircraftDefinition)b,first);first=false;Plugin.Log.LogInfo($"{c.Name} ready. Empty mass {c.Definition.mass:F0} kg.");}
    catch(Exception e){Plugin.Log.LogError(c.Name+" could not be built, the rest of the game is unaffected. "+e);}}}
  static AircraftDefinition One(Encyclopedia enc,AircraftDefinition qd,AircraftDefinition ud,bool first){
   string Key=craft.Key;added.Clear();close.Clear();
   var go=Obj.Instantiate(qd.unitPrefab,bank,false);var donor=Obj.Instantiate(ud.unitPrefab,bank,false);go.name=Key;donor.name="donor";root=go.transform;root.localPosition=Vector3.zero;donor.transform.localPosition=Vector3.zero;root.localRotation=donor.transform.localRotation=Quaternion.identity;
   // the low-detail pieces of the Ibis have no use here
   foreach(var t in donor.GetComponentsInChildren<Transform>(true).Where(t=>t.name.Contains("_LOD1")).ToArray())Kill(t);
   foreach(var g in new[]{go,donor})foreach(var r in g.GetComponentsInChildren<Renderer>(true))foreach(var m in r.sharedMaterials)if(m&&!M.ContainsKey(m.name))M.Add(m.name,m);
   if(!M.ContainsKey("metal"))M["metal"]=M["aircraft_structure"];matte=Mat("Matte_black");
   if(!M.ContainsKey("new_H")){foreach(var s in new[]{"H","N","F"})M["new_"+s]=Sheet(s,false);foreach(var s in new[]{"S","R","G"})M["new_"+s]=Sheet(s,true);sheetG=M["new_G"];}
   V=Names(go);U=Names(donor);var air=go.GetComponent<Aircraft>();var old=donor.GetComponent<Aircraft>();
   var map=new Dictionary<Obj,Obj>();
   map[old]=air;map[donor]=go;map[donor.transform]=root;map[donor.GetComponent<AeroPart>()]=Part(root);map[donor.GetComponent<Transmission>()]=go.GetComponent<Transmission>();map[donor.GetComponent<Rigidbody>()]=go.GetComponent<Rigidbody>();

   Airframe(map);Drive(map,donor);Wings();Instruments(air,donor,map);
   // everything the new aircraft still borrows from the donor now points at its own parts
   var loose=new List<string>();var dt=donor.transform;
   Graft.Walk(go,(o,at)=>{if(o is null)return o;if(map.TryGetValue(o,out var r))return r;if(!o){loose.Add(at);return null;}var t=(o as Component)?.transform??(o as GameObject)?.transform;if(t&&t.IsChildOf(dt)){loose.Add(at+" -> donor "+t.name);return null;}return o;});
   if(loose.Count>0)Plugin.Log.LogInfo("cleared references: "+string.Join(", ",loose.Take(60)));
   Obj.DestroyImmediate(donor);
   Levels();Balance(air);go.AddComponent<Touching>();
   foreach(var n in go.GetComponentsInChildren<NetworkIdentity>(true))n.ClearSceneId();
   var used=new HashSet<int>(Resources.FindObjectsOfTypeAll<NetworkIdentity>().Where(x=>!x.transform.IsChildOf(root)).Select(x=>x.PrefabHash));int hash=craft.Hash;foreach(var n in go.GetComponentsInChildren<NetworkIdentity>(true)){while(!used.Add(hash))hash++;n.PrefabHash=hash++;}
   var d=Definition(qd,ud,go,air);
   if(first){
    Radar.Make(enc,bank,M["new_R"]);
    try{Cannon.Make(enc,bank,M["new_G"]);}catch(Exception e){Plugin.Log.LogError("chin gun left out: "+e);}
    try{Racks.Make(enc,bank);}catch(Exception e){Plugin.Log.LogError("big racks left out: "+e);}}
   Pylons.Fit(air,d,V);
   d.CacheMass();
   ((INetworkDefinition)d).LookupIndex=enc.IndexLookup.Count;enc.IndexLookup.Add(d);enc.aircraft.RemoveAll(x=>x&&x.jsonKey==Key);enc.aircraft.Add(d);Encyclopedia.Lookup[Key]=d;Graft.Set(enc,"aircraftAndVehiclesCache",null);
   return d;}

  static void Airframe(Dictionary<Obj,Obj> map){
   var gF=V["gearbox_F"];var gR=V["gearbox_R"];var tail=V["tail"];
   // keep what gets reused from the four tilting wings, the rest goes
   foreach(var n in new[]{"wing1_RL","wing1_RR","wing2_RL","wing2_RR","wing2_FL","wing2_FR","flap_RL","flap_RR","flap_FL","flap_FR","navlight_RL","navlight_RR","navlight_FL","navlight_FR"})V[n].SetParent(root,true);
   foreach(var n in new[]{"wing1_FL","wing1_FR"})Kill(V[n]);
   foreach(var n in new[]{"wing1_RL","wing1_RR","wing2_RL","wing2_RR","wing2_FL","wing2_FR"})foreach(var c in V[n].Cast<Transform>().ToArray())Kill(c);
   foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t&&(t.name=="gearbox_F_LOD1"||t.name=="gearbox_R_LOD1"||t.name=="quadVTOL1_LOD1"||t.name=="tail_LOD1"||System.Text.RegularExpressions.Regex.IsMatch(t.name,"^(wing|engine|flap|hub|vstab|rudder).*_LOD1$"))).ToArray())Kill(t);
   Skin(root,root,false,"roof_mid","deck_transmission","deck_fuelTank_F");Solid(root,false,"roof_mid","deck_transmission","deck_fuelTank_F");
   Skin(gF,gF,false,"gearbox_F","roof_front");Solid(gF,false,"roof_front");
   Skin(gR,gR,false,"roof_rear");Solid(gR,false,"roof_rear");
   Skin(tail,tail,false,"tail","roof_tail","deck_tail");Solid(tail,true,"roof_tail","deck_tail");
   foreach(var n in new[]{"wall_L","wall_R"})Skin(V[n],V[n],false,n);
   Skin(V["wall_RL"],V["wall_RL"],false,"wall_RL","flares_L");Skin(V["wall_RR"],V["wall_RR"],false,"wall_RR","flares_R");
   Skin(V["sponson_L"],V["sponson_L"],true,"maws_RL");Skin(V["sponson_R"],V["sponson_R"],true,"maws_RR");
   // the walls lose their link to the old rear wing
   foreach(var n in new[]{"wall_RL","wall_RR"}){var p=Part(V[n]);p.Joints=p.Joints.Take(3).ToArray();}
   Tune(root,3350,2,.8f);Tune(gF,2600,0,.3f);Tune(gR,1000,2,.5f);Tune(tail,1000,0,1f);
   foreach(var j in Part(tail).Joints){j.breakForce*=3;j.breakTorque*=3;}
  }

  static void Drive(Dictionary<Obj,Obj> map,GameObject donor){
   var gR=V["gearbox_R"];var tail=V["tail"];var tr=root.GetComponent<Transmission>();
   var pos=U.ToDictionary(k=>k.Key,k=>donor.transform.InverseTransformPoint(k.Value.position));
   map[Part(U["fuselage_RRL"])]=map[Part(U["fuselage_RRR"])]=Part(gR);map[Part(U["tail"])]=Part(tail);map[Part(U["fuelTank_F"])]=Part(root);
   // engines, intakes, exhaust
   var ex=U["exhaust"];foreach(var n in new[]{"L","R"}){U["hstab_"+n+"_hinge1"].SetParent(tail,true);U["hstab_"+n].SetParent(tail,true);}
   foreach(var c in ex.Cast<Transform>().Where(c=>!c.name.StartsWith("IRTransform")).ToArray())c.SetParent(donor.transform,true);
   Move(ex,root,Deck(pos["exhaust"]));Skin(ex,ex,false,"deck_exhaust");Solid(ex,false,"deck_exhaust");Tune(ex,400,0,.25f);
   var eM=Obj.Instantiate(U["engine_R"].gameObject,donor.transform,true).transform;eM.name="engine_M";foreach(var c in eM.Cast<Transform>().ToArray())Kill(c);U["engine_M"]=eM;
   foreach(var n in new[]{"L","R"}){
    U["IRTransform_"+n].position=In(Deck(pos["IRTransform_"+n]));U["HeatBlur_"+n].localScale*=S;
    var e=U["engine_"+n];var i=U["intake_"+n];Move(e,root,Deck(pos["engine_"+n]));i.position=In(Deck(pos["intake_"+n]));
    Skin(e,e,false,"deck_engine_"+n);Solid(e,false,"deck_engine_"+n);Skin(i,i,false,"deck_intake_"+n);Solid(i,false,"deck_intake_"+n);Tune(e,950,0,.12f);Tune(i,300,0,.25f);Guard(e,80,7,60,4.5f);Guard(i,80,10,60,4.5f);
    var t=e.GetComponent<TurbineEngine>();t.maxPower=7.2e6f;Graft.Set(t,"criticalDamageThreshold",40f);Graft.Set(t,"maxFuelConsumption",.42f);Graft.Set(t,"IRMin",1.6f);Graft.Set(t,"IRMax",2.25f);Graft.Set(t,"startupAudio",V["cockpit"].GetComponent<AudioSource>());
    foreach(var j in Part(e).Joints.Concat(Part(i).Joints)){j.breakForce*=5;j.breakTorque*=5;}
   }
   foreach(var j in Part(ex).Joints){j.breakForce*=3;j.breakTorque*=3;}
   // the main engine: behind the middle intake, straight in front of the gearbox. 8.6 MW, the outer two 7.2 each
   Move(eM,root,new Vector3(0,1.05f,3.7f),true);Skin(eM,eM,false,"deck_engine_M");Solid(eM,false,"deck_engine_M");Tune(eM,1150,0,.1f);Guard(eM,80,7,60,4.5f);
   {var j=Part(U["engine_R"]).Joints.FirstOrDefault();Part(eM).Joints=new[]{Joint(j,Part(root),j!=null?j.breakForce:1e6f)};
    var hot=new GameObject("IRTransform_M").transform;hot.SetParent(ex,false);hot.position=(U["IRTransform_L"].position+U["IRTransform_R"].position)/2;hot.rotation=U["IRTransform_R"].rotation;
    var t=eM.GetComponent<TurbineEngine>();t.maxPower=8.6e6f;Graft.Set(t,"criticalDamageThreshold",40f);Graft.Set(t,"maxFuelConsumption",.50f);Graft.Set(t,"IRMin",1.8f);Graft.Set(t,"IRMax",2.7f);Graft.Set(t,"startupAudio",V["cockpit"].GetComponent<AudioSource>());
    Graft.Set(t,"criticalParts",new UnitPart[]{Part(eM)});Graft.Set(t,"heatHazeParticles",new ParticleSystem[0]);Graft.Set(t,"IRSourceTransform",hot);Graft.Set(t,"failureTransform",Child(eM,"smoke_M",new Vector3(0,1.5f,3.9f),Quaternion.identity));
    Graft.Set(t,"failureMessage","MAIN ENGINE FAILURE");Graft.Set(t,"failureMessageAudio",Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c=>c.name=="engine2Fire"));}
   Graft.Set(tr,"powerSources",new[]{U["engine_L"].gameObject,eM.gameObject,U["engine_R"].gameObject});Graft.Set(tr,"governorSmoothing",.1f);
   var ps=root.GetComponent<PowerSupply>();Graft.Set(ps,"powerSources",new[]{U["engine_L"].gameObject,eM.gameObject,U["engine_R"].gameObject});Graft.Set(ps,"chargePerRPM",Graft.Get<float>(ps,"chargePerRPM")*2/3);
   // rotors
   var hL=U["hub_L"];var hU=U["hub_U"];Move(hL,root,Deck(pos["hub_L"]));hU.position=In(Deck(pos["hub_U"]));Kill(U["cowl"]);
   Skin(hL,hL,true,"deck_cowl");
   float phase=.35f*Mathf.Rad2Deg;
   foreach(var q in new[]{(hub:hL,ph:phase,n:"L"),(hub:hU,ph:phase+36,n:"U")}){
    var vis=q.hub.Find("hub_"+q.n+"_visible");var h3=vis.Find("hinge3");
    var rs=q.hub.GetComponent<RotorShaft>();var B=new List<SwashRotor>();
    var seg=h3.GetComponentsInChildren<Transform>(true);
    var blade=h3.GetComponentInChildren<SwashRotor>(true).transform;var s1=blade.Find("segment1");s1.localPosition*=S;s1.localScale*=S;var bc=blade.GetComponent<BoxCollider>();bc.center*=S;bc.size*=S;var tip=blade.Find("rotorTip");if(tip)tip.localPosition*=S;
    for(int k=0;k<5;k++){var c=Obj.Instantiate(h3.gameObject,vis,false).transform;c.name="hinge"+(k+1);var r=Quaternion.Euler(0,q.ph+72*k,0);c.localPosition=r*(h3.localPosition*S);c.localRotation=r*h3.localRotation;var w=c.GetComponentInChildren<SwashRotor>(true);w.name="blade"+(k+1);B.Add(w);}
    foreach(var n in new[]{"hinge1","hinge2","hinge3"})foreach(var c in vis.Cast<Transform>().Where(c=>c.name==n&&!B.Any(w=>w.transform.IsChildOf(c))).ToArray())Kill(c);
    foreach(var c in q.hub.Cast<Transform>().Concat(vis.Cast<Transform>()).Where(c=>c.name.Contains("LOD1")).ToArray())Kill(c);
    Skin(q.hub,vis,false,"hub_"+q.n+"_shaft");
    foreach(var f in vis.GetComponentsInChildren<MeshFilter>(true)){var n=f.sharedMesh?f.sharedMesh.name.Replace(" Instance",""):"";if(n.StartsWith("utilityHelo1_rotor1")||n.StartsWith("utilityHelo1_rotor2"))f.sharedMesh=Plain("blade"+n.Substring(18));}      // straight blades, no folding joint
    foreach(var r in vis.GetComponentsInChildren<MeshRenderer>(true))if(!added.Contains(r))added.Add(r);
    Graft.Set(rs,"rotors",B.ToArray());var hf=Graft.Field(typeof(RotorShaft),"rotorHinges");hf.SetValue(rs,Array.CreateInstance(hf.FieldType.GetElementType(),0));
    Graft.Set(rs,"bladeLength",6.9f*S);Graft.Set(rs,"bladeMass",365f);Graft.Set(rs,"hubRadius",1.09f*S);Graft.Set(rs,"liftNumber",.03f*S*S);Graft.Set(rs,"dragBase",.003f*S*S);Graft.Set(rs,"dragExponent",.4f*S*S);
    Graft.Set(rs,"flapSpringUp",1.014e6f);Graft.Set(rs,"flapSpringDown",1.014e6f);Graft.Set(rs,"flapDamp",113500f);Graft.Set(rs,"nominalRPM",270f/S);Graft.Set(rs,"nominalPower",9.4e6f);Graft.Set(rs,"torqueLimit",1.12e6f);Graft.Set(rs,"shaftFriction",11000f);Graft.Set(rs,"pitch",.8f);
   }
   Solid(hL,false,"hub_L_shaft","deck_cowl");Solid(hU,false,"hub_U_shaft");Tune(hL,2200,0,.6f);Tune(hU,1900,0,.6f);
   foreach(var j in Part(hL).Joints){j.breakForce=j.breakTorque=6e5f;}foreach(var j in Part(hU).Joints){j.breakForce=j.breakTorque=3.6e5f;}
   // fan tail
   foreach(var n in new[]{"L","R"}){
    var hs=U["hstab_"+n];var h1=U["hstab_"+n+"_hinge1"];Move(h1,tail,Tail(pos["hstab_"+n+"_hinge1"]));Move(hs,tail,Tail(pos["hstab_"+n]));
    var fan=U["fan_"+n+"_thrustTransform"];fan.position=In(Tail(pos["fan_"+n+"_thrustTransform"]));fan.localScale*=2;added.Add(fan.GetComponent<Renderer>());
    // the Ibis turns both fans the same way; mirror the left one so the pair counter-rotates
    if(n=="L"){var c=new GameObject("fan_L_mirror").transform;c.gameObject.layer=fan.gameObject.layer;c.SetParent(fan.parent,false);c.position=fan.position;c.rotation=fan.rotation;var z=fan.localScale;fan.SetParent(c,false);fan.localPosition=Vector3.zero;fan.localRotation=Quaternion.identity;fan.localScale=z;c.localScale=new Vector3(-1,1,1);}
    // the Ibis tailplane lifts by itself at speed and pushes the nose down; set it so it rides level in cruise
    var ln=Graft.Get<Transform>(Part(hs),"liftNormal");if(ln&&ln!=hs)ln.rotation=root.rotation*Quaternion.Euler(3.5f,0,0)*Quaternion.Inverse(root.rotation)*ln.rotation;else Plugin.Log.LogWarning("tailplane has no lift direction of its own");
    Skin(hs,hs,false,"tail_hstab_"+n);Solid(hs,false,"tail_hstab_"+n);Tune(hs,620,6,.35f);
    var vs=U["vstab_"+n];vs.position=In(Tail(pos["vstab_"+n]));Kill(U["navLight_"+n]);Skin(vs,vs,false,"fin_"+n);Solid(vs,false,"fin_"+n);Tune(vs,220,7,.03f);
    int s=n=="L"?-1:1;var p0=new Vector3(5.685f*s,-1.433f,-12.377f);var p1=new Vector3(6.237f*s,1.788f,-12.137f);var mid=(p0+p1)/2;
    var ru=U["rudder_"+n];var rh=U["rudder_"+n+"_hinge"];var rv=U["rudder_"+n+"_visible"];ru.position=In(mid);rh.position=In(mid);rh.rotation=root.rotation*Hinge(p1-p0,Vector3.forward);rv.position=In(mid);rv.rotation=root.rotation;
    Skin(ru,rv,false,"rudder_"+n);Solid(ru,false,"rudder_"+n);Tune(ru,80,2.4f,.02f);
    foreach(var j in Part(vs).Joints.Concat(Part(ru).Joints)){j.breakForce*=6;j.breakTorque*=6;}
    var cs=hs.GetComponent<ControlSurfacePhysics>();Graft.Set(cs,"spring",2e6f);Graft.Set(cs,"damp",1.6e5f);Graft.Set(cs,"breakStrength",9e5f);
    var df=hs.GetComponent<DuctedFan>();Graft.Set(df,"nominalPower",4.5e6f);Graft.Set(df,"maxPower",4.5e6f);Graft.Set(df,"area",4f);Graft.Set(df,"maxRPM",1500f);Graft.Set(df,"rpmThreshold",500f);Graft.Set(df,"spoolRate",500f);Graft.Set(df,"responseTime",.4f);Graft.Set(df,"pitch",.75f);
   }
   // helicopter controls in place of the tilting wings
   var ck=V["cockpit"].gameObject;var dck=U["cockpit"];
   Obj.DestroyImmediate(root.GetComponent<TiltWingController>());Obj.DestroyImmediate(ck.GetComponent<AutopilotTiltwing>());
   root.gameObject.AddComponent<Fans>();root.gameObject.AddComponent<Brakes>();var ap=Graft.Copy(dck.GetComponent<AutopilotHelo>(),ck);map[dck.GetComponent<AutopilotHelo>()]=ap;
   var hc=Graft.Copy(dck.GetComponent<HeloControlsFilter>(),ck);map[dck.GetComponent<HeloControlsFilter>()]=hc;
   foreach(var g in root.GetComponentsInChildren<LandingGear>(true)){Graft.Set(g,"springRate",Graft.Get<float>(g,"springRate")*1.25f);Graft.Set(g,"dampingRate",Graft.Get<float>(g,"dampingRate")*1.25f);Graft.Set(g,"contactArea",Graft.Get<float>(g,"contactArea")*1.6f);}
   // a 40 ton transport turns slower than an Ibis: about 2 g at speed, gentler rates in the hover
   var fw=Graft.Field(typeof(HeloControlsFilter),"heloFlyByWire").GetValue(hc);Graft.Set(fw,"gLimit",1.8f);Graft.Set(fw,"maxAngularVel",new Vector3(.5f,.6f,.85f));
   var dw=V["downwash"].GetComponent<Downwash>();var sf=Graft.Field(typeof(Downwash),"downwashSources");var arr=(Array)sf.GetValue(dw);var two=Array.CreateInstance(sf.FieldType.GetElementType(),2);
   for(int i=0;i<2;i++){var x=arr.GetValue(i);Graft.Set(x,"thrustSourceObject",(i==0?hL:hU).gameObject);Graft.Set(x,"castTransform",U["thrustDirection"]);Graft.Set(x,"maxThrust",330000f);two.SetValue(x,i);}sf.SetValue(dw,two);
  }

  static void Wings(){
   foreach(var n in new[]{"L","R"}){
    int s=n=="L"?-1:1;Transform a=V["wing1_R"+n],m=V["wing2_R"+n],o=V["wing2_F"+n];
    a.name="wing_inner_"+n;m.name="wing_mid_"+n;o.name="wing_outer_"+n;
    Move(a,root,new Vector3(4.9f*s,-.55f,.8f),true);Move(m,a,new Vector3(7.25f*s,-1.02f,.7f),true);Move(o,m,new Vector3(9.8f*s,-1.5f,.55f),true);
    var like=Part(a).Joints[0];Part(a).Joints=new[]{Joint(like,Part(root),1.5e6f)};Part(m).Joints=new[]{Joint(like,Part(a),8e5f)};Part(o).Joints=new[]{Joint(like,Part(m),4e5f)};
    Skin(a,a,false,"wing_inner_"+n);Solid(a,false,"wing_inner_"+n);Skin(m,m,false,"wing_mid_"+n);Solid(m,false,"wing_mid_"+n);Skin(o,o,false,"wing_outer_"+n,"wing_tip_"+n);Solid(o,false,"wing_outer_"+n,"wing_tip_"+n);
    Tune(a,900,9,.12f);Tune(m,520,8,.05f);Tune(o,380,7,.05f);var up=Quaternion.Euler(-4,0,-10*s);foreach(var t in new[]{a,m,o})Lift(t,up,Vector3.zero);
    var ft=a.GetComponent<FuelTank>();Graft.Set(ft,"fuelCapacity",1200f);Graft.Set(ft,"fuelMass",1200f);
    // flaps double as ailerons
    foreach(var q in new[]{(f:V["flap_R"+n],on:a,x0:3.948f,y0:-.496f,x1:7.19f,y1:-1.138f,b:"flap_inner_",roll:6f),(f:V["flap_F"+n],on:m,x0:7.21f,y0:-1.142f,x1:10.582f,y1:-1.779f,b:"flap_outer_",roll:14f)}){
     var p0=new Vector3(q.x0*s,q.y0,-.07f);var p1=new Vector3(q.x1*s,q.y1,-.07f);var mid=(p0+p1)/2;var f=q.f;var mount=f.GetChild(0);var hinge=mount.GetChild(0);var vis=hinge.GetChild(0);
     f.name=q.b+n;Move(f,q.on,mid,true);mount.localPosition=Vector3.zero;mount.rotation=root.rotation*Hinge(s>0?p1-p0:p0-p1,Vector3.forward);hinge.localPosition=Vector3.zero;hinge.localRotation=Quaternion.identity;vis.position=In(mid);vis.rotation=root.rotation;
     Skin(f,vis,false,q.b+n);Solid(f,false,q.b+n);Tune(f,110,2.6f,.01f);Part(f).Joints=new[]{Joint(like,Part(q.on),2e5f)};Graft.Set(Part(f),"liftNormal",hinge);Graft.Set(Part(f),"centerOfLift",new Vector3(0,0,-.5f));
     var c=f.GetComponent<ControlSurface>();Graft.Set(c,"pitchRange",0f);Graft.Set(c,"rollRange",q.roll*s);Graft.Set(c,"attachedSurface",Part(f));Graft.Set(c,"visibleMesh",hinge.gameObject);
    }
   }
  }

  static void Instruments(Aircraft air,GameObject donor,Dictionary<Obj,Obj> map){
   // lights: wing tips and fin tops
   var nl=root.GetComponent<NavLights>();var list=(Array)Graft.Field(typeof(NavLights),"navLights").GetValue(nl);
   Vector3 fin=new Vector3(6.248f,1.914f,-10.433f),tip=new Vector3(11.659f,-1.067f,-.234f);
   var where=new[]{("navlight_FL","navlight_fin_L",U["vstab_L"],fin,-1),("navlight_FR","navlight_fin_R",U["vstab_R"],fin,1),("navlight_RL","navlight_wing_RL",V["wing2_FL"],tip,-1),("navlight_RR","navlight_wing_RR",V["wing2_FR"],tip,1)};
   for(int i=0;i<4;i++){var(l,block,on,at,side)=where[i];var t=V[l];var bl=Files.Blocks.Where(b=>b.name==block).ToList();Move(t,on,new Vector3(at.x*side,at.y,at.z),true);t.GetComponent<MeshFilter>().sharedMesh=Shape(block,t,bl);foreach(Transform k in t)k.position=t.position;added.Add(t.GetComponent<Renderer>());Graft.Set(list.GetValue(i),"part",Part(on));}
   // flares: six points, 32 each
   var fe=root.GetComponent<FlareEjector>();var ef=Graft.Field(typeof(FlareEjector),"ejectionPoints");var et=ef.FieldType.GetElementType();var pts=Array.CreateInstance(et,6);
   var P=new[]{new Vector3(3.178f,-2.051f,-5.382f),new Vector3(3.129f,-2.051f,-6.020f),new Vector3(3.080f,-2.051f,-6.658f)};
   for(int i=0;i<6;i++){int s=i%2==0?-1:1;var v=P[i/2];var on=V[s<0?"wall_RL":"wall_RR"];var x=Activator.CreateInstance(et,true);var t=Child(on,"flare_"+i,new Vector3(v.x*s,v.y,v.z),Quaternion.LookRotation(new Vector3(.9032f*s,-.4236f,-.0689f),Vector3.up));Graft.Set(x,"part",on.GetComponent<UnitPart>());Graft.Set(x,"transform",t);pts.SetValue(x,i);}
   ef.SetValue(fe,pts);Graft.Set(fe,"ammo",192);Graft.Set(fe,"ejectionVelocity",30f);
   var eng=new[]{U["engine_L"],U["engine_M"],U["engine_R"],U["hub_L"],U["hub_U"]};
   var cp=V["cockpit_internal"].GetComponent<Cockpit>();Graft.Set(cp,"engineSources",eng.Select(t=>t.gameObject).ToArray());Graft.Set(cp,"tacScreenUIPrefab",Screen.Make(Graft.Get<GameObject>(cp,"tacScreenUIPrefab"),bank,craft));
   // nothing of the Tarantula may be heard: its engine start and its far-off drone give way to the rotor aircraft's own
   foreach(var c in root.GetComponentsInChildren<HeloControlsFilter>(true)){Graft.Set(c,"flightAssistName","Flight Assist");Graft.Set(c,"flightAssistDefault",true);}      // off is direct law, see Law
   {var view=Graft.Get<Renderer[]>(air,"cockpitRenderers").ToList();var pa=new Vector3(-1.0f,-2.80f,13.30f);var pb=new Vector3(.325f,-2.80f,13.30f);var a=Lever("collective_L",V["cockpit_internal"],pa,view);var b=Lever("collective_R",V["cockpit_internal"],pb,view);Post("collective_post_L",V["cockpit_internal"],pa,-3.31f,view);Post("collective_post_R",V["cockpit_internal"],pb,-3.31f,view);foreach(var n in new[]{"throttle_L","throttle_R"}){var r=V[n].GetComponentsInChildren<Renderer>(true);view.RemoveAll(x=>r.Contains(x));Kill(V[n]);}Graft.Set(air,"cockpitRenderers",view.Where(x=>x).ToArray());Levers(V["cockpit_internal"],a,b);}
   try{Eye(air);}catch(Exception e){Plugin.Log.LogError("optics left out: "+e);}
   root.gameObject.AddComponent<Quiet>();
   Graft.Set(air,"dopplerSounds",new[]{"engine_L","engine_M","engine_R","hub_L","hub_U","hstab_L","hstab_R"}.Select(n=>U[n].GetComponent<AudioSource>()).Where(x=>x).ToArray());
  }

  /// The optics under the nose: snout, yoke and ball of our own with the laser of the Chicane. The targeting camera looks out of the ball; the yoke turns to it and the ball nods in the yoke.
  static void Eye(Aircraft air){
   if(!Encyclopedia.Lookup.TryGetValue("AttackHelo1",out var c))return;var src=c.unitPrefab;var nose=V["nose"];Skin(nose,nose,true,"nose_shelf");
   var eye=V["targetCamForward"];eye.position=In(new Vector3(0,-3.847f,16.05f));eye.rotation=root.rotation;
   var turn=new GameObject("eyeYoke").transform;turn.SetParent(nose,false);turn.position=eye.position;turn.rotation=root.rotation;var ball=new GameObject("eyeBall").transform;ball.SetParent(turn,false);
   foreach(var (t,n) in new[]{(turn,"eye_yoke"),(ball,"eye_ball")}){t.gameObject.layer=nose.gameObject.layer;t.gameObject.AddComponent<MeshFilter>().sharedMesh=Cannon.Shape(n);var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=sheetG;added.Add(r);}
   var fo=turn.gameObject.AddComponent<Follow>();fo.look=eye;fo.ball=ball;
   var laser=src.GetComponentInChildren<LaserDesignator>(true);if(!laser)return;var at=new GameObject("laser").transform;at.SetParent(nose,false);at.position=eye.position;at.rotation=root.rotation;
   var l=Graft.Copy(laser,at.gameObject);Graft.Set(l,"unitPart",(UnitPart)Part(nose));Graft.Set(l,"aircraft",air);
  }

  static void Levels(){
   var g=V["cockpit"].GetComponent<LODGroup>();var l=g.GetLODs();added.RemoveAll(r=>!r);
   l[0].renderers=l[0].renderers.Where(r=>r).Concat(added).Concat(close).Distinct().ToArray();
   l[1].renderers=l[1].renderers.Where(r=>r).Concat(added.Where(r=>!r.name.StartsWith("navlight"))).Distinct().ToArray();g.SetLODs(l);g.size=58;
  }
  /// Centre of mass just ahead of the rotor mast, so it hovers level.
  static void Balance(Aircraft air){
   Vector3 c=Vector3.zero;float m=0;var rp=Part(root);
   foreach(var p in root.GetComponentsInChildren<AeroPart>(true)){if(p==rp)continue;var cs=p.GetComponents<Collider>().OfType<MeshCollider>().Where(x=>x.sharedMesh).ToArray();var at=p.CenterOfMass?p.CenterOfMass.position:cs.Length>0?cs.Aggregate(Vector3.zero,(x,y)=>x+p.transform.TransformPoint(y.sharedMesh.bounds.center))/cs.Length:p.transform.position;c+=root.InverseTransformPoint(at)*p.mass;m+=p.mass;}
   float all=m+rp.mass;var want=new Vector3(0,(c.y+rp.mass*.3f)/all,1.05f);var need=(want*all-c)/rp.mass;need.x=0;
   Plugin.Log.LogInfo($"balance: other parts {m:F0} kg at {c/m}, whole {all:F0} kg, main section centre {need}");need.z=Mathf.Clamp(need.z,-3.5f,5f);
   var t=new GameObject("CoM").transform;t.SetParent(root,false);t.localPosition=need;Graft.Set(rp,"centerOfMass",t);
  }

  static AircraftDefinition Definition(AircraftDefinition q,AircraftDefinition u,GameObject go,Aircraft air){
   string Key=craft.Key;var d=Obj.Instantiate(q);var p=Obj.Instantiate(q.aircraftParameters);var ip=u.aircraftParameters;d.name=Key+"_Definition";p.name=Key+"_Parameters";
   d.jsonKey=Key;d.unitName=craft.Name;d.code=craft.Code;d.RichPresenceOverride=d.unitName;d.WorkshopTag="";d.bogeyName="";
   d.description=craft.Text;
   d.unitPrefab=go;d.aircraftParameters=p;d.mapIcon=Screen.Icon(craft)??d.mapIcon;d.length=29.6f;d.width=27.9f;d.height=11.9f;d.value=q.value+craft.Price;d.radarSize=4;
   var ia=u.unitPrefab.GetComponent<Aircraft>();Graft.Get<AudioSource>(air,"distantAudio").clip=Graft.Get<AudioSource>(ia,"distantAudio").clip;V["cockpit"].GetComponent<AudioSource>().clip=Graft.Get<AudioSource>(u.unitPrefab.GetComponentInChildren<TurbineEngine>(true),"startupAudio").clip;p.takeoffMusic=ip.takeoffMusic;
   d.aircraftInfo.emptyWeight=craft.Empty;d.aircraftInfo.maxWeight=80000;d.aircraftInfo.maxSpeed=425;d.aircraftInfo.maneuverability=2;
   p.aircraftName=d.unitName;p.HUDExtras=Screen.Gauge(ip.HUDExtras,bank);p.physicalHUDExtras=Screen.Gauge(ip.physicalHUDExtras,bank);p.StatusDisplay=Screen.Status(ip.StatusDisplay,bank,craft);p.AoAEffects=ip.AoAEffects;p.aircraftGLimit=3;p.maxSpeed=105;p.cornerSpeed=ip.cornerSpeed;p.turningRadius=900;p.PIDReferenceAirspeed=ip.PIDReferenceAirspeed;p.takeoffSpeed=0;p.takeoffDistance=0;p.verticalLanding=true;p.hoverTiltFactor=ip.hoverTiltFactor;p.collectivePID=ip.collectivePID;p.hoverPID=ip.hoverPID;p.tiltPID=ip.tiltPID;p.levelBias=ip.levelBias;p.minimumRadarAlt=40;p.DefaultFuelLevel=.5f;
   var bdf=q.aircraftParameters.liveries.First(x=>x.faction&&x.faction.factionName.StartsWith("Bos"));var pala=q.aircraftParameters.liveries.First(x=>x.faction&&!x.faction.factionName.StartsWith("Bos"));
   // the four skins that look like the Tarantula's own point to its liveries: racks and pods take their colour from there
   AircraftParameters.Livery Like(int k)=>q.aircraftParameters.liveries.FirstOrDefault(x=>x.name==(Paint.Keys[k]=="drab"?"BDF Olive Drab":Paint.Keys[k]=="desert"?"PALA Desert Digital":""))??(Paint.Bdf(k)?bdf:pala);
   p.liveries=Paint.Names.Select((n,k)=>new AircraftParameters.Livery{name=n,faction=(Paint.Bdf(k)?bdf:pala).faction,assetReference=Like(k).assetReference}).ToList();
   ((Unit)air).definition=d;air.unitName=d.unitName;return d;}
 }
}
