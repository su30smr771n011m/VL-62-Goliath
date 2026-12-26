using System;using System.Collections.Generic;using System.Linq;using UnityEngine;
namespace Goliath {
 static partial class Build {
  const int InCockpit=3;      // the layer of everything that is only drawn from inside
  /// The collective of the Ibis at the left of a seat: hinged at the back near the floor, grip in the hand. It rests low and the cockpit lifts it with the power.
  static Transform Lever(string name,Transform inside,Vector3 pivot,List<Renderer> view){
   var mount=Child(inside,name+"_mount",pivot,Quaternion.Euler(9,0,0));var o=Child(mount,name,pivot,Quaternion.identity);o.localRotation=Quaternion.identity;o.gameObject.layer=InCockpit;
   var src=U["collective_L"];o.gameObject.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;var r=o.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials;r.enabled=false;view.Add(r);return o;}
  /// A post from the floor to the hinge, for a lever that has no side deck to come out of.
  static void Post(string name,Transform inside,Vector3 top,float floor,List<Renderer> view){
   var g=GameObject.CreatePrimitive(PrimitiveType.Cube);UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());g.name=name;g.layer=InCockpit;g.transform.SetParent(inside,false);float h=top.y+.012f-floor;g.transform.position=In(new Vector3(top.x,floor+h/2,top.z-.012f));g.transform.rotation=root.rotation;g.transform.localScale=new Vector3(.052f,h,.075f);var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=Mat("Matte_black");r.enabled=false;view.Add(r);}
  static void Levers(Transform inside,params Transform[] on){
   var a=(Array)Graft.Field(typeof(Cockpit),"throttles").GetValue(inside.GetComponent<Cockpit>());for(int i=0;i<a.Length;i++){var x=a.GetValue(i);Graft.Set(x,"transform",on[Mathf.Min(i,on.Length-1)]);Graft.Set(x,"rotation",true);Graft.Set(x,"motion",false);Graft.Set(x,"range",-24f);}}
 }
}
