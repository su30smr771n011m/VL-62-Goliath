using System.Collections.Generic;using HarmonyLib;using UnityEngine;
namespace Goliath {
 /// The yoke turns to where the targeting camera looks and the ball nods inside it, at the pace of a real one.
 sealed class Follow:MonoBehaviour {
  public Transform look,ball;Quaternion rest;float yaw,nod;
  void Awake(){rest=transform.localRotation;}
  void LateUpdate(){if(!look||!ball)return;var d=Quaternion.Inverse(transform.parent.rotation*rest)*look.forward;float s=220*Time.deltaTime;if(d.x*d.x+d.z*d.z>1e-4f)yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,s);nod=Mathf.MoveTowards(nod,-Mathf.Asin(Mathf.Clamp(d.y,-1,1))*Mathf.Rad2Deg,s);
   transform.localRotation=rest*Quaternion.Euler(0,yaw,0);ball.localRotation=Quaternion.Euler(nod,0,0);}
 }
 /// Straight ahead the barrel may not rise into the optics; to the sides it has its full elevation. With the wheels down it goes back to straight ahead, level with the belly, and is locked there, so that it cannot dig into the ground.
 sealed class Stops:MonoBehaviour {
  static readonly AccessTools.FieldRef<Turret,float> Max=AccessTools.FieldRefAccess<Turret,float>("maxElevation"),Yaw=AccessTools.FieldRefAccess<Turret,float>("traverseAngle"),Nod=AccessTools.FieldRefAccess<Turret,float>("elevationAngle"),YawRate=AccessTools.FieldRefAccess<Turret,float>("traverseRate"),NodRate=AccessTools.FieldRefAccess<Turret,float>("elevationRate");
  static readonly AccessTools.FieldRef<Turret,Transform> Tip=AccessTools.FieldRefAccess<Turret,Transform>("elevationTransform");static readonly AccessTools.FieldRef<Turret,bool> On=AccessTools.FieldRefAccess<Turret,bool>("onTarget"),Dead=AccessTools.FieldRefAccess<Turret,bool>("disabled");
  static readonly HashSet<Turret> held=new HashSet<Turret>();public static bool Free(Turret __instance)=>held.Count==0||!held.Contains(__instance);
  Turret t;Aircraft a;float full,level;bool locked;
  void Awake(){t=GetComponent<Turret>();full=Max(t);level=Mathf.DeltaAngle(0,Tip(t).localEulerAngles.x);}
  void Start(){var p=GetComponentInParent<UnitPart>();a=p?p.parentUnit as Aircraft:null;}      // in flight the parts no longer hang below the aircraft
  void OnDisable(){held.Remove(t);locked=false;}
  void FixedUpdate(){if(!t||Dead(t))return;Max(t)=Mathf.Lerp(-2,full,(Mathf.Abs(Mathf.DeltaAngle(0,transform.localEulerAngles.y))-8)/8);
   if(!a||a.disabled)return;bool down=a.gearDeployed;
   if(down!=locked){locked=down;if(down)held.Add(t);else{held.Remove(t);On(t)=true;t.enabled=true;}}
   if(!down)return;On(t)=false;Yaw(t)=Mathf.MoveTowards(Yaw(t),0,YawRate(t)*Time.fixedDeltaTime);Nod(t)=Mathf.MoveTowards(Nod(t),level,NodRate(t)*Time.fixedDeltaTime);transform.localEulerAngles=new Vector3(0,Yaw(t),0);Tip(t).localEulerAngles=new Vector3(Nod(t),0,0);}
 }
}
