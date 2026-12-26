using System;using System.Collections.Generic;using System.IO;using System.Linq;using BepInEx;using BepInEx.Logging;using HarmonyLib;using UnityEngine;using UnityEngine.SceneManagement;
[assembly:System.Reflection.AssemblyVersion("1.0.1.0"),System.Reflection.AssemblyFileVersion("1.0.1.0")]
namespace Goliath {
 [BepInPlugin(Id,"VL-62 Goliath","1.0.1")]
 public sealed class Plugin:BaseUnityPlugin {
  const string Id="com.rvaleworks.vl62.goliath";internal static ManualLogSource Log; public static AircraftDefinition Definition=>Craft.Lift.Definition; Harmony h;
  void Awake(){
   Log=Logger;Files.Folder=Path.GetDirectoryName(Info.Location);h=new Harmony(Id);
   h.Patch(AccessTools.Method(typeof(Encyclopedia),"AfterLoad",Type.EmptyTypes),postfix:new HarmonyMethod(typeof(Plugin),nameof(Loaded)));
   h.Patch(AccessTools.Method(typeof(Hangar),"GetAvailableAircraft"),prefix:new HarmonyMethod(typeof(Plugin),nameof(Offer)));
   h.Patch(AccessTools.Method(typeof(Hangar),"CanSpawnAircraft"),prefix:new HarmonyMethod(typeof(Plugin),nameof(Offer)));
   h.Patch(AccessTools.Method(typeof(LiveryBehaviour),"SetLivery"),postfix:new HarmonyMethod(typeof(Paint),nameof(Paint.AfterLivery)));
   h.Patch(AccessTools.Method(typeof(WeaponManager),"SpawnWeapons"),postfix:new HarmonyMethod(typeof(Paint),nameof(Paint.AfterWeapons)));
   h.Patch(AccessTools.Method(typeof(GearIndicator),"Refresh"),postfix:new HarmonyMethod(typeof(BrakeLight),nameof(BrakeLight.After)));
   h.Patch(AccessTools.Method(typeof(NuclearOption.PhysicalHUD.PhysicalGearIndicator),"Refresh"),postfix:new HarmonyMethod(typeof(BrakeLight),nameof(BrakeLight.AfterPhysical)));
   h.Patch(AccessTools.Method(typeof(IRFlare),"LaunchFlare"),postfix:new HarmonyMethod(typeof(OnRack),nameof(OnRack.After)));
   h.Patch(Law.Target,prefix:new HarmonyMethod(typeof(Law),nameof(Law.Before)));
   h.Patch(AccessTools.Method(typeof(HeloControlsFilter),"Filter"),prefix:new HarmonyMethod(typeof(Brakes),nameof(Brakes.Raw)));
   h.Patch(AccessTools.Method(typeof(SwashRotor),"BreakSegments"),prefix:new HarmonyMethod(typeof(Shed),nameof(Shed.Before)));
   h.Patch(AccessTools.Method(typeof(Turret),"FixedUpdate"),prefix:new HarmonyMethod(typeof(Stops),nameof(Stops.Free)));
   try{Belt.Hook(h);}catch(Exception e){Log.LogError("mixed belt left out: "+e);}
   SceneManager.sceneLoaded+=(s,m)=>{try{Pylons.Refresh();}catch(Exception e){Log.LogError(e);}};
  }
  static void Loaded(Encyclopedia __instance){
   try{Build.Make(__instance);}catch(Exception e){Log.LogError("VL-62 could not be built, the rest of the game is unaffected. "+e);}
  }
  static readonly HashSet<int> seen=new HashSet<int>();
  /// Offered wherever the VL-49 stands in the open. Elevators and hangars are too small for the rotor.
  static void Offer(Hangar __instance){
   int id=__instance.GetInstanceID();if(seen.Contains(id))return;var ours=Craft.All.Select(c=>c.Definition).Where(d=>d).ToArray();if(ours.Length==0)return;seen.Add(id);
   var a=Graft.Get<AircraftDefinition[]>(__instance,"availableAircraft");
   if(a==null||Graft.Get<bool>(__instance,"elevator")||!a.Any(x=>x&&x.jsonKey=="QuadVTOL1"))return;
   Graft.Set(__instance,"availableAircraft",a.Concat(ours).Distinct().ToArray());
  }
 }
}
