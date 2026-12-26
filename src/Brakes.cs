using System.Linq;using HarmonyLib;using UnityEngine;
namespace Goliath {
 /// The wheel brakes. The game holds the wheels only while the collective is down, but as soon as it comes up the rotors lean on a nose that sits a little low and the aircraft rolls away.
 /// Here the brakes hold a standing aircraft whatever the collective does. They let go when the pilot clearly wants to roll: push fans off idle, or the stick held well forward or back with some collective. After a rolling landing they come on by themselves, softly, and once it stands they hold.
 [DefaultExecutionOrder(-60)]
 sealed class Brakes:MonoBehaviour {
  const float Stand=1.2f;      // m/s; slower than this counts as standing
  static readonly AccessTools.FieldRef<LandingGear,float> force=AccessTools.FieldRefAccess<LandingGear,float>("brakeStrength"),pace=AccessTools.FieldRefAccess<LandingGear,float>("groundSpeed");
  static readonly AccessTools.FieldRef<LandingGear,bool> own=AccessTools.FieldRefAccess<LandingGear,bool>("braked");
  Aircraft air;ControlInputs inp;LandingGear[] wheels;float stick,lean,quiet,ground,brake;bool rolling;
  public bool On=>brake>.1f;
  void Awake(){air=GetComponent<Aircraft>();inp=air.GetInputs();wheels=GetComponentsInChildren<LandingGear>(true).Where(g=>own(g)).ToArray();}
  public static void Raw(Vector3 rawInputs,Aircraft ___aircraft){if(Craft.Of(___aircraft)!=null&&___aircraft.TryGetComponent<Brakes>(out var b))b.stick=rawInputs.x;}
  void FixedUpdate(){
   if(!air.LocalSim||!air.rb)return;float dt=Time.fixedDeltaTime,fan=inp.customAxis1-.5f;
   // an AI pilot works the brake himself; only the fans must not push against the parking brake
   if(!air.Player){bool free=Mathf.Abs(fan)>.07f&&inp.brake<.02f;foreach(var w in wheels)if(w)own(w)=!free;return;}
   int n=0;float v=0;foreach(var w in wheels)if(w&&w.WeightOnWheel(.02f)){n++;v+=pace(w);}v=n>0?v/n:0;ground=n>0?ground+dt:0;
   lean=Mathf.Abs(stick)>.45f&&inp.throttle>.2f?lean+dt*Mathf.Sign(stick):0;
   bool ahead=fan>.07f||lean>.35f,back=!ahead&&(fan<-.07f||lean<-.35f),with=v>0?ahead:back,against=v>0?back:ahead;quiet=ahead||back?0:quiet+dt;float want;
   if(n==0){rolling=false;want=0;}
   else if(Mathf.Abs(v)<Stand){if(ahead||back)rolling=true;else if(quiet>1)rolling=false;want=rolling?0:1;}
   else if(with){rolling=true;want=0;}
   else if(against)want=.6f;                                                           // fans turned round to slow down: the wheels help
   else if(rolling&&(quiet<1.2f||inp.throttle>.45f))want=0;                             // a moment to think, or about to lift off
   else want=Mathf.Lerp(.55f,.25f,Mathf.Abs(v)/25)*Mathf.Clamp01((ground-.3f)/1.2f);     // rolled in, nothing pushes any more
   want=Mathf.Max(want,inp.brake);brake=Mathf.MoveTowards(brake,want,dt*(want>brake?3:6));
   foreach(var w in wheels)if(w){own(w)=false;force(w)=brake/Mathf.Max(1-5*dt,.1f);}}
 }
 /// The brake light shows what the wheels really do.
 static class BrakeLight {
  static readonly AccessTools.FieldRef<GearIndicator,Aircraft> craft=AccessTools.FieldRefAccess<GearIndicator,Aircraft>("aircraft");static readonly AccessTools.FieldRef<GearIndicator,UnityEngine.UI.Image> icon=AccessTools.FieldRefAccess<GearIndicator,UnityEngine.UI.Image>("brakeIcon");
  static readonly AccessTools.FieldRef<NuclearOption.PhysicalHUD.PhysicalGearIndicator,MeshRenderer> lamp=AccessTools.FieldRefAccess<NuclearOption.PhysicalHUD.PhysicalGearIndicator,MeshRenderer>("brakeIconRenderer");
  static bool Ours(Aircraft a,out bool on){on=false;if(Craft.Of(a)==null||!a.Player||a.gearState!=LandingGear.GearState.LockedExtended||!a.TryGetComponent<Brakes>(out var b))return false;on=b.On;return true;}
  public static void After(GearIndicator __instance){if(Ours(craft(__instance),out bool on)){var i=icon(__instance);if(i)i.enabled=on;}}
  public static void AfterPhysical(NuclearOption.PhysicalHUD.PhysicalGearIndicator __instance,Aircraft ___aircraft){if(Ours(___aircraft,out bool on)){var i=lamp(__instance);if(i)i.enabled=on;}}
 }
}
