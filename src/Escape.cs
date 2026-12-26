using System;using System.Collections;using System.Collections.Generic;using System.Linq;using HarmonyLib;using UnityEngine;
using Obj=UnityEngine.Object;
namespace Goliath {
 /// A blade that breaks comes off in one piece from where it broke, with the speed and the spin it had. When the crew ejects that place is the root, so whole blades sail away to the sides.
 static class Shed {
  public static GameObject Charge;static float bang=-1;
  static readonly Type S=AccessTools.Inner(typeof(SwashRotor),"RotorSegment");
  static object Of(object s,string n)=>AccessTools.Field(S,n).GetValue(s);
  public static bool Before(SwashRotor __instance,Aircraft ___aircraft,Array ___segments,RotorShaft ___rotorShaft,Transform ___hub,ref float ___length,float ___originalLength,ref float ___mass,float ___originalMass,ref int ___lastAttachedSegmentIndex){
   if(Craft.Of(___aircraft)==null)return true;
   int n=___segments.Length,last=___lastAttachedSegmentIndex,first=last+1;float left=___length/___originalLength;___mass=___originalMass*left;
   while(first>0&&left<(first-.5f)/n)first--;
   if(first>last)return false;___lastAttachedSegmentIndex=first-1;
   for(int i=first;i<=last;i++){var s=___segments.GetValue(i);AccessTools.Field(S,"detached").SetValue(s,true);((MeshFilter)Of(s,"meshFilter")).mesh=(Mesh)Of(s,"slowMesh");((MeshRenderer)Of(s,"meshRenderer")).material=(Material)Of(s,"slowMaterial");}
   // the pieces hang one inside the other, so the first one carries the rest
   var t=(Transform)Of(___segments.GetValue(first),"transform");float long_=___originalLength*(last-first+1)/n;float k=t.lossyScale.z;var mid=t.TransformPoint(0,0,long_/2/k);var axis=Graft.Get<Transform>(___rotorShaft,"hubRotator").up;
   var spin=axis*(Graft.Get<float>(___rotorShaft,"angularSpeed")*Graft.Get<int>(___rotorShaft,"directionMult"));var body=___aircraft.rb;var part=__instance.GetComponentInParent<UnitPart>();if(part&&part.rb)body=part.rb;
   var v=(body?body.GetPointVelocity(mid):Vector3.zero)+Vector3.Cross(spin,mid-___hub.position);if(body)spin+=body.angularVelocity;
   t.SetParent(null);foreach(var x in t.GetComponentsInChildren<Transform>(true))x.gameObject.layer=PhysicsLayers.IgnoreCollisions;
   var box=t.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,0,long_/2/k);box.size=new Vector3(.6f,.12f,long_)/k;
   var rb=t.gameObject.AddComponent<Rigidbody>();rb.mass=___originalMass*(last-first+1)/n;rb.maxAngularVelocity=40;rb.linearVelocity=v+axis*2;rb.angularVelocity=spin;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.linearDamping=.08f;rb.angularDamping=.12f;
   // thrown off on purpose: a small charge goes off at the root of every blade, and flash and smoke travel on with the aircraft
   if(first==0&&___aircraft.HasEjected()&&Charge){var e=Obj.Instantiate(Charge,Datum.origin);e.transform.SetPositionAndRotation(t.TransformPoint(0,0,.2f/k),Quaternion.LookRotation(axis));e.SetActive(true);e.AddComponent<Drift>().v=body?body.GetPointVelocity(t.position):Vector3.zero;
    e.transform.localScale=Vector3.one*.17f;foreach(var p in e.GetComponentsInChildren<ParticleSystem>(true)){p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var m=p.main;m.simulationSpace=ParticleSystemSimulationSpace.Local;m.scalingMode=ParticleSystemScalingMode.Hierarchy;m.startLifetimeMultiplier*=.45f;p.Play();}foreach(var l in e.GetComponentsInChildren<Light>(true))l.range*=.3f;if(Time.time-bang>.05f){bang=Time.time;foreach(var r in e.GetComponents<RandomSound>())r.Play();}Obj.Destroy(e,8);}
   Obj.Destroy(t.gameObject,30);return false;}
 }
 /// A puff that travels on with the speed of the aircraft.
 sealed class Drift:MonoBehaviour {public Vector3 v;void Update(){transform.position+=v*Time.deltaTime;v*=Mathf.Exp(-.2f*Time.deltaTime);}}
}
