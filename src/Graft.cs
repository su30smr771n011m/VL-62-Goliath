using System;using System.Collections;using System.Collections.Generic;using System.Linq;using System.Reflection;using UnityEngine;
using Obj=UnityEngine.Object;
namespace Goliath {
 /// Reading and writing the game's private serialized fields, and pointing references from the donor to the new aircraft.
 static class Graft {
  const BindingFlags BF=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
  public static FieldInfo Field(Type t,string n){for(;t!=null&&t!=typeof(object);t=t.BaseType){var f=t.GetField(n,BF);if(f!=null)return f;}throw new MissingFieldException("no field "+n);}
  public static void Set(object o,string n,object v){var f=Field(o.GetType(),n);if(f.FieldType.IsEnum&&v is int)v=Enum.ToObject(f.FieldType,v);if(v is Array a&&f.FieldType.IsGenericType)v=Activator.CreateInstance(f.FieldType,a);f.SetValue(o,v);}
  public static T Get<T>(object o,string n)=>(T)Field(o.GetType(),n).GetValue(o);
  static IEnumerable<FieldInfo> Fields(Type t){for(;t!=null&&t!=typeof(object)&&t!=typeof(MonoBehaviour)&&t!=typeof(Behaviour)&&t!=typeof(ScriptableObject);t=t.BaseType)foreach(var f in t.GetFields(BF))if(!f.IsNotSerialized&&!f.IsInitOnly&&(f.IsPublic||f.GetCustomAttribute<SerializeField>()!=null))yield return f;}
  public static T Copy<T>(T src,GameObject to) where T:MonoBehaviour{var c=to.GetComponent<T>();if(!c)c=to.AddComponent<T>();foreach(var f in Fields(src.GetType()))f.SetValue(c,f.GetValue(src));c.enabled=src.enabled;return c;}
  static bool Plain(Type t)=>t.IsPrimitive||t.IsEnum||t==typeof(string)||(t.Namespace!=null&&t.Namespace.StartsWith("UnityEngine")&&!typeof(Obj).IsAssignableFrom(t));
  /// Walks every serialized reference below root. fix returns the replacement.
  public static void Walk(GameObject root,Func<Obj,string,Obj> fix){
   foreach(var m in root.GetComponentsInChildren<MonoBehaviour>(true))if(m){string at=m.name+"."+m.GetType().Name;foreach(var f in Fields(m.GetType())){var v=f.GetValue(m);var w=Visit(v,f.FieldType,fix,at+"."+f.Name,0);if(!ReferenceEquals(v,w)||f.FieldType.IsValueType)f.SetValue(m,w);}}
  }
  static object Visit(object v,Type t,Func<Obj,string,Obj> fix,string at,int depth){
   if(v is null||depth>6)return v;
   if(v is Obj o)return fix(o,at);
   if(Plain(v.GetType()))return v;
   if(v is Array a){if(Plain(a.GetType().GetElementType()))return v;for(int i=0;i<a.Length;i++){var e=a.GetValue(i);var w=Visit(e,a.GetType().GetElementType(),fix,at+"["+i+"]",depth+1);if(!ReferenceEquals(e,w))a.SetValue(w,i);}return v;}
   if(v is IList l){if(l.GetType().IsGenericType&&Plain(l.GetType().GetGenericArguments()[0]))return v;for(int i=0;i<l.Count;i++){var e=l[i];var w=Visit(e,e?.GetType(),fix,at+"["+i+"]",depth+1);if(!ReferenceEquals(e,w))l[i]=w;}return v;}
   var k=v.GetType();if(!k.IsSerializable||k.Namespace=="System"||typeof(Delegate).IsAssignableFrom(k))return v;
   foreach(var f in Fields(k)){var e=f.GetValue(v);var w=Visit(e,f.FieldType,fix,at+"."+f.Name,depth+1);if(!ReferenceEquals(e,w))f.SetValue(v,w);}
   return v;
  }
 }
}
