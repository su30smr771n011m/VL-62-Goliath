using System.Linq;using HarmonyLib;using UnityEngine;
namespace Goliath {
 /// The push fans are fully manual for a player: Custom Axis 1, nothing here touches it. This only works the fans for AI pilots, who have no hand for them. They push in forward flight and idle otherwise.
 sealed class Fans:MonoBehaviour {
  Aircraft air;ControlInputs inp;bool push;
  void Awake(){air=GetComponent<Aircraft>();inp=air.GetInputs();}
  /// Forward speed in m/s, nose in degrees above the horizon, collective 0 to 1.
  public static bool Push(bool on,float v,float nose,float collective){
   if(on)return v>15&&!(v<30&&nose>4)&&!(nose>8&&collective<.3f);
   return v>15&&nose<-3||v>35&&nose<3;}
  void FixedUpdate(){
   if(air.Player||!air.LocalSim||!air.rb)return;
   var f=transform.forward;float v=Vector3.Dot(air.rb.linearVelocity,f);push=Push(push,v,Mathf.Asin(Mathf.Clamp(f.y,-1,1))*Mathf.Rad2Deg,inp.throttle);
   inp.customAxis1=Mathf.MoveTowards(inp.customAxis1,push?.5f+.5f*Mathf.Clamp01((v-10)/15):.5f,.35f*Time.fixedDeltaTime);}
 }
 /// The game starts a flare a little ahead of the drawn aircraft at speed. Put it on its rack the first time it is drawn.
 sealed class OnRack:MonoBehaviour {
  public Transform rack;
  void LateUpdate(){if(rack)transform.position=rack.position;Destroy(this);}
  public static void After(IRFlare __instance,Aircraft aircraft,Transform launchPoint){if(launchPoint&&Craft.Of(aircraft)!=null)__instance.gameObject.AddComponent<OnRack>().rack=launchPoint;}
 }
}
