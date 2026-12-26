using System;using System.Reflection;using System.Runtime.CompilerServices;using HarmonyLib;using UnityEngine;
namespace Goliath {
 /// Flight assist off means direct law: the stick goes straight to the rotor, the tailplanes, the ailerons and the rudders, with no limit on rate, load or attitude.
 /// What stays is the trim. It takes over an axis only while the stick is centred on it, and holds the attitude the pilot left it in.
 static class Law {
  sealed class State{public Vector3 hold;public bool nose,bank;public float noseRef,bankRef,last;}
  static readonly ConditionalWeakTable<object,State> states=new ConditionalWeakTable<object,State>();
  static readonly Type T=AccessTools.Inner(typeof(HeloControlsFilter),"HeloFlyByWire");
  // the trim is the same number the assisted law works with, so switching back and forth gives no jolt
  static readonly FieldInfo trim=AccessTools.Field(T,"compensator"),gain=AccessTools.Field(T,"pFactor"),damp=AccessTools.Field(T,"directControlFactor");
  public static MethodBase Target=>AccessTools.Method(T,"Filter");
  static float Quiet(float stick){float k=Mathf.Clamp01((Mathf.Abs(stick)-.02f)/.08f);return 1-k*k*(3-2*k);}
  static float Take(float have,float want)=>want<have?want:Mathf.MoveTowards(have,want,Time.fixedDeltaTime/.3f);
  public static bool Before(object __instance,Aircraft aircraft,ControlInputs inputs,Vector3 localAngularVelocity){
   if(Craft.Of(aircraft)==null||aircraft.flightAssist||aircraft.IsAutoHoverEnabled())return true;
   var s=states.GetOrCreateValue(__instance);if(Time.time-s.last>.2f){s.hold=Vector3.one;s.nose=s.bank=false;}s.last=Time.time;
   var stick=new Vector3(inputs.pitch,inputs.yaw,-inputs.roll);var w=localAngularVelocity;var x=aircraft.cockpit.xform;
   s.hold=new Vector3(Take(s.hold.x,Quiet(stick.x)),Take(s.hold.y,Quiet(stick.y)),Take(s.hold.z,Quiet(stick.z)));
   float nose=Mathf.Asin(Mathf.Clamp(x.forward.y,-1,1)),bank=Mathf.Atan2(-x.right.y,x.up.y);bool upright=Mathf.Abs(bank)<1.05f&&Mathf.Abs(nose)<1.05f;
   // where the stick was let go; close to wings level means level
   if(s.hold.x<1||!upright)s.nose=false;else if(!s.nose&&Mathf.Abs(w.x)<.05f){s.nose=true;s.noseRef=nose;}
   if(s.hold.z<1||!upright)s.bank=false;else if(!s.bank&&Mathf.Abs(w.z)<.06f){s.bank=true;s.bankRef=Mathf.Abs(bank)<.1f?0:bank;}
   var want=Vector3.zero;if(s.nose)want.x=Mathf.Clamp((nose-s.noseRef)*.9f,-.2f,.2f);if(s.bank)want.z=Mathf.Clamp((bank-s.bankRef)*.9f,-.25f,.25f);
   var off=w-want;if(aircraft.speed>40)off.y+=TargetCalc.GetAngleOnAxis(aircraft.rb.linearVelocity,x.forward,x.up)*.04f*Mathf.Clamp01((aircraft.speed-40)/20);
   var g=(Vector3)gain.GetValue(__instance);var d=(Vector3)damp.GetValue(__instance);var c=(Vector3)trim.GetValue(__instance);
   c-=Vector3.Scale(Vector3.Scale(off,g),s.hold)*Time.fixedDeltaTime;for(int i=0;i<3;i++)c[i]=Mathf.Clamp(c[i],-1,1);
   if(aircraft.radarAlt<.5f){c=Vector3.zero;s.nose=s.bank=false;}trim.SetValue(__instance,c);
   var o=stick+c-Vector3.Scale(Vector3.Scale(off,d),s.hold);
   inputs.pitch=Mathf.Clamp(o.x,-1,1);inputs.yaw=Mathf.Clamp(o.y,-1,1);inputs.roll=-Mathf.Clamp(o.z,-1,1);return false;}
 }
}
