using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Runtime.CompilerServices;using Cysharp.Threading.Tasks;using HarmonyLib;using UnityEngine;
namespace Goliath {
 /// One kind of 35 mm round: what it does when it lands, how it flies, what it looks and sounds like.
 sealed class Round {
  public WeaponInfo info;public GameObject[] hit;public Color light;public bool fuse,bursts;public float life;ParticleEffectManager of;ParticleEffectManager.PrefabEffect[] fx;
  public ParticleEffectManager.PrefabEffect[] Hits(){var m=SceneSingleton<ParticleEffectManager>.i;if(!m||hit==null)return null;if(fx==null||of!=m){of=m;fx=hit.Select(h=>h?m.GetPrefabEffect(h):null).ToArray();}return fx;}
  /// Time to a distance and the fall on the way, by the game's own rule for drag.
  public void Flight(float x,out float t,out float drop){float v=info.muzzleVelocity,c=Mathf.Max(info.dragCoef,.001f),k=c/v,e=Mathf.Exp(Mathf.Min(k*x,3));t=(e-1)/c;drop=9.81f/(2*k*v*v)*((e*e-1)/(2*k)-x);}
  public float SpeedAt(float x)=>info.muzzleVelocity*Mathf.Exp(-info.dragCoef/info.muzzleVelocity*x);
 }
 /// The belt in the chin gun. The game knows one kind of round per gun, so every bullet carries its own kind from the muzzle to the target.
 sealed class Belt:MonoBehaviour {
  public static readonly Round[][] Loads=new Round[3][];          // mixed, darts, shells
  public int load;int n;Voice voice;
  static Round now;static readonly ConditionalWeakTable<BulletSim.Bullet,Round> kinds=new ConditionalWeakTable<BulletSim.Bullet,Round>();
  Round Up=>Loads[load][n%Loads[load].Length];
  // --- the shot
  public static bool Shot(Gun __instance){if(!__instance.TryGetComponent<Belt>(out var b))return true;var u=__instance.attachedUnit;if(!u||u.displayDetail<1)return false;if(!b.voice)b.voice=Voice.On(__instance);return !b.voice.Say(60f/550);}
  public static void Leave(BulletSim __instance,Gun ___gun,Transform muzzle,ref Vector3 inheritedVelocity,ref bool tracer,ref Color tracerColor){
   now=null;if(!___gun||!___gun.TryGetComponent<Belt>(out var b))return;var set=Loads[b.load];var r=now=b.Up;tracer=set.Length>1?b.n%6==0||b.n%6==2:b.n%3==0;tracerColor=r.light;b.n++;
   if(r==set[0])return;
   // the barrel is laid for the shells; the faster sabot leaves a hair's breadth off, so that both meet the target
   var lead=set[0];var f=muzzle.forward;var own=inheritedVelocity-f*lead.info.muzzleVelocity;var tg=__instance.turret?__instance.turret.GetTarget():null;Vector3 to=f*1000,rel=-own*0;
   if(tg){to=tg.transform.position-muzzle.position;rel=(tg.rb?tg.rb.linearVelocity:Vector3.zero)-own;}
   float d=to.magnitude;lead.Flight(d,out var t1,out var y1);r.Flight(d,out var t2,out var y2);var a=to+rel*t1+Vector3.up*y1;
   if(tg&&Vector3.Angle(a,f)>4){to=f*1000;rel=Vector3.zero;lead.Flight(1000,out t1,out y1);r.Flight(1000,out t2,out y2);a=to+Vector3.up*y1;}
   var q=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(a,to+rel*t2+Vector3.up*y2),4);inheritedVelocity=own+q*f*r.info.muzzleVelocity;}
  public static void Left(){now=null;}
  public static void Born(BulletSim.Bullet __instance,Unit target){if(now==null)return;kinds.Add(__instance,now);__instance.explosive=now.bursts;__instance.destructTimer=now.life;if(!now.fuse||!(target is Aircraft||target is Missile))__instance.proximityFuse=false;}
  /// The gunner corrects his aim by the shells only.
  public static bool Watch(){return now==null||Loads[0]==null||now!=Loads[0][2];}
  public static void Fly(BulletSim.Bullet __instance,ref WeaponInfo info,ref ParticleEffectManager.PrefabEffect[] impactEffects){if(!kinds.TryGetValue(__instance,out var r))return;info=r.info;impactEffects=r.Hits()??impactEffects;}
  // --- multiplayer: a player on someone else's server reports a hit by weapon only, the server tells the two kinds of a mixed belt apart by how fast they arrive
  public static void Report(Unit __instance,ref WeaponInfo weaponInfo){if(!__instance.IsServer&&Loads[0]!=null&&weaponInfo==Loads[0][2].info)weaponInfo=Loads[0][0].info;}
  public static Round Tell(Unit by,Vector3 at,Vector3 v){var set=Loads[0];var way=at-by.transform.position;float d=way.magnitude,s=v.magnitude-(by.rb?Vector3.Dot(by.rb.linearVelocity,way/Mathf.Max(d,1)):0);return Mathf.Abs(s-set[2].SpeedAt(d))<Mathf.Abs(s-set[0].SpeedAt(d))?set[2]:set[0];}
  public static bool Judge(Unit __instance,Unit hitUnit,Vector3 relativePos,Vector3 hitVelocity,byte weaponStationIndex,ref UniTask __result){
   if(Loads[0]==null||!hitUnit||weaponStationIndex>=__instance.weaponStations.Count||__instance.weaponStations[weaponStationIndex].WeaponInfo!=Loads[0][0].info)return true;
   __result=Rule(__instance,hitUnit,relativePos,hitVelocity);return false;}
  static async UniTask Rule(Unit by,Unit hit,Vector3 rel,Vector3 v){await UniTask.WaitForFixedUpdate();if(!by||!hit)return;var at=hit.transform.TransformPoint(rel);if(!HitValidator.HitValidated(by,at-Datum.origin.position,v))return;var i=Tell(by,at,v).info;DamageEffects.ArmorPenetrate(at,Vector3.ClampMagnitude(v,i.muzzleVelocity*1.5f),i.muzzleVelocity,i.pierceDamage,i.blastDamage,by.persistentID);}
  public static void Hook(Harmony h){
   HarmonyMethod M(string n)=>new HarmonyMethod(typeof(Belt),n);
   h.Patch(AccessTools.Method(typeof(Gun),"ShotSound"),prefix:M(nameof(Shot)));
   h.Patch(AccessTools.Method(typeof(BulletSim),"AddBullet"),prefix:M(nameof(Leave)),finalizer:M(nameof(Left)));
   h.Patch(AccessTools.GetDeclaredConstructors(typeof(BulletSim.Bullet)).First(c=>c.GetParameters().Length>0),postfix:M(nameof(Born)));
   h.Patch(AccessTools.Method(typeof(BulletSim.Bullet),"TrajectoryTrace"),prefix:M(nameof(Fly)));
   h.Patch(AccessTools.Method(typeof(Turret),"SetObservedBullet"),prefix:M(nameof(Watch)));
   h.Patch(AccessTools.Method(typeof(Unit),"RegisterHit"),prefix:M(nameof(Report)));
   h.Patch(AccessTools.Method(typeof(Unit),"HitOnPhysicsFrame"),prefix:M(nameof(Judge)));}
 }
 /// The report of the gun: the shot of the game's own chaingun, set deeper. Each round is set to its exact moment, so the rhythm does not stumble with the frame rate.
 sealed class Voice:MonoBehaviour {
  AudioClip[] shots;float tone,play;AudioSource[] mouths;Unit unit;int turn;double next;
  public static Voice On(Gun gun){
   var like=gun.GetComponent<AudioSource>();var g=new GameObject("gunVoice");g.transform.SetParent(gun.transform,false);var v=g.AddComponent<Voice>();v.unit=gun.attachedUnit;v.shots=Graft.Get<AudioClip[]>(gun,"fireSounds");v.tone=Graft.Get<float>(gun,"pitch");v.play=Graft.Get<float>(gun,"pitchVariation");v.mouths=new AudioSource[11];
   for(int i=0;i<v.mouths.Length;i++){var a=v.mouths[i]=g.AddComponent<AudioSource>();a.playOnAwake=false;if(like){a.outputAudioMixerGroup=like.outputAudioMixerGroup;a.spatialBlend=like.spatialBlend;a.dopplerLevel=like.dopplerLevel;a.spread=like.spread;a.rolloffMode=like.rolloffMode;a.minDistance=like.minDistance;a.maxDistance=like.maxDistance;a.priority=like.priority;a.reverbZoneMix=like.reverbZoneMix;a.velocityUpdateMode=like.velocityUpdateMode;a.bypassEffects=like.bypassEffects;a.bypassListenerEffects=like.bypassListenerEffects;a.bypassReverbZones=like.bypassReverbZones;foreach(AudioSourceCurveType t in Enum.GetValues(typeof(AudioSourceCurveType)))if(t!=AudioSourceCurveType.CustomRolloff||like.rolloffMode==AudioRolloffMode.Custom)a.SetCustomCurve(t,like.GetCustomCurve(t));a.volume=like.volume;}
    if(v.unit)v.unit.RegisterDopplerSound(a);}
   return v;}
  /// Returns false if the gun has no single shots to play.
  public bool Say(float every){
   if(shots==null||shots.Length==0)return false;double t=AudioSettings.dspTime;every/=Mathf.Max(Time.timeScale,.1f);next+=every;
   // a new burst, or out of step: start afresh a moment from now; otherwise keep the beat
   if(next<t+.004||next>t+.13)next=t+.05;var a=mouths[turn++%mouths.Length];a.Stop();a.clip=shots[UnityEngine.Random.Range(0,shots.Length)];a.pitch=tone+UnityEngine.Random.Range(-play,play);a.PlayScheduled(next);return true;}
  void OnDestroy(){if(unit&&mouths!=null)foreach(var a in mouths)if(a)unit.DeregisterDopplerSound(a);}
 }
}
