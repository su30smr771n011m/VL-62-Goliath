using System;using System.Collections.Generic;using System.Linq;using UnityEngine;
namespace Goliath {
 /// A handful of texture sheets instead of the usual one, so each part gets its own page of the chosen livery.
 static class Paint {
  public static readonly string[] Names={"BDF Camo","BDF Grey","PALA Assault","PALA Hind","Boscali Drab","Boscali Navy","Primeva Desert","Primeva Black"},Keys={"bdfcamo","bdfgrey","palasov","hind","drab","navy","desert","black"};
  public static bool Bdf(int i)=>i<2||i==4||i==5;
  static string Sheet(string mat){
   if(mat.StartsWith("VL62_"))return mat.Substring(5,1);
   if(mat.StartsWith("QuadVTOL1_skin"))return "V";if(mat.StartsWith("UtilityHelo1_skin"))return "U";return null;}
  static bool Ours(Aircraft a)=>Craft.Of(a)!=null;
  public static void AfterLivery(LiveryBehaviour __instance){var a=Graft.Get<Aircraft>(__instance,"aircraft");if(Ours(a))Apply(a,Graft.Get<LiveryKey>(__instance,"key"));}
  public static void AfterWeapons(WeaponManager __instance){var a=Graft.Get<Aircraft>(__instance,"aircraft");if(Ours(a)&&a.TryGetLiveryBehaviour(out _))Apply(a,a.NetworkLiveryKey);}
  /// The two sheets of the game get mixed on the spot, the others come ready.
  static Texture2D Page(string sheet,string livery)=>sheet=="V"||sheet=="U"?Mixer.Sheet(sheet,livery):Files.Tex(sheet+"_"+livery,false);
  /// A sheet has just been mixed: everyone who wears this livery puts it on.
  public static void Again(string livery){foreach(var a in UnityEngine.Object.FindObjectsByType<Aircraft>(FindObjectsSortMode.None))if(Ours(a)&&a.TryGetLiveryBehaviour(out _)){var k=a.NetworkLiveryKey;if(k.Type==LiveryKey.KeyType.Builtin&&Keys[Mathf.Clamp(k.Index,0,Keys.Length-1)]==livery)Apply(a,k);}}
  static void Apply(Aircraft a,LiveryKey key){
   if(key.Type!=LiveryKey.KeyType.Builtin)return;string l=Keys[Mathf.Clamp(key.Index,0,Keys.Length-1)];
   foreach(var p in a.partLookup)if(p)foreach(var r in p.GetComponentsInChildren<MeshRenderer>(true))if(r.sharedMaterial&&r.sharedMaterial.name.StartsWith("VL62_G"))r.material.SetTexture("_Livery",Files.Tex("G_"+l,false));
   foreach(var p in a.partLookup)if(p)foreach(var r in Graft.Get<DamageMaterial>(p,"damageMaterial").renderers)if(r){var m=r.material;var s=Sheet(m.name);if(s!=null){var t=Page(s,l);if(t)m.SetTexture("_Livery",t);}}
  }
 }
}
