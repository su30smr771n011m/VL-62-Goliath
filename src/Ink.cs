using System;using System.Collections.Generic;using System.Linq;using NuclearOption.UIStyleSystem;using TMPro;using UnityEngine;using UnityEngine.UI;
namespace Goliath {
 /// Lines, arcs and areas for the cockpit screens. Every edge fades out over half a unit, so slanted lines stay smooth. x to the right, y down, from the top left corner.
 sealed class Ink:MaskableGraphic {
  readonly List<UIVertex> v=new List<UIVertex>(256);readonly List<int> t=new List<int>(512);readonly List<Vector2> p=new List<Vector2>(96);const float Soft=.6f;
  public Ink Wipe(){v.Clear();t.Clear();return this;}
  public void Show()=>SetVerticesDirty();
  protected override void OnPopulateMesh(VertexHelper h){h.Clear();if(t.Count>0)h.AddUIVertexStream(v,t);}
  void P(Vector2 q,Color32 c){var u=UIVertex.simpleVert;u.position=new Vector3(q.x,-q.y);u.color=c;v.Add(u);}
  void Q(int a,int b,int c,int d){t.Add(a);t.Add(b);t.Add(c);t.Add(a);t.Add(c);t.Add(d);}
  public Ink Path(IList<Vector2> s,float w,Color c,bool closed=false){
   int n=s.Count;if(n<2)return this;Color32 k=c;var o=k;o.a=0;float h=Mathf.Max(w*.5f-Soft*.5f,0),g=h+Soft;int first=v.Count;
   for(int i=0;i<n;i++){
    Vector2 d1=(s[i]-s[closed?(i+n-1)%n:Mathf.Max(i-1,0)]).normalized,d2=(s[closed?(i+1)%n:Mathf.Min(i+1,n-1)]-s[i]).normalized;if(d1==Vector2.zero)d1=d2;if(d2==Vector2.zero)d2=d1;
    var d=(d1+d2).normalized;var m=new Vector2(-d.y,d.x);float e=1/Mathf.Max(Vector2.Dot(m,new Vector2(-d1.y,d1.x)),.35f);
    P(s[i]+m*g*e,o);P(s[i]+m*h*e,k);P(s[i]-m*h*e,k);P(s[i]-m*g*e,o);}
   for(int i=0;i<(closed?n:n-1);i++){int a=first+i*4,b=first+(i+1)%n*4;for(int j=0;j<3;j++)Q(a+j,b+j,b+j+1,a+j+1);}
   return this;}
  public Ink Line(float x0,float y0,float x1,float y1,float w,Color c){p.Clear();p.Add(new Vector2(x0,y0));p.Add(new Vector2(x1,y1));return Path(p,w,c);}
  /// Angles in degrees, clockwise from twelve o'clock.
  public static Vector2 On(float x,float y,float r,float a)=>new Vector2(x+r*Mathf.Sin(a*Mathf.Deg2Rad),y-r*Mathf.Cos(a*Mathf.Deg2Rad));
  public Ink Arc(float x,float y,float r,float a0,float a1,float w,Color c){if(Mathf.Abs(a1-a0)<.2f)return this;bool all=Mathf.Abs(a1-a0)>359.9f;int n=Mathf.Clamp((int)(Mathf.Abs(a1-a0)*r/260f),3,120);p.Clear();for(int i=0;i<n+(all?0:1);i++)p.Add(On(x,y,r,a0+(a1-a0)*i/n));return Path(p,w,c,all);}
  public Ink Area(Color c,params Vector2[] s){int a=v.Count;foreach(var q in s)P(q,c);for(int i=2;i<s.Length;i++){t.Add(a);t.Add(a+i-1);t.Add(a+i);}return this;}
  public Ink Fill(float x,float y,float w,float h,Color c)=>Area(c,new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h));
  public Ink Frame(float x,float y,float w,float h,float lw,Color c){p.Clear();p.Add(new Vector2(x,y));p.Add(new Vector2(x+w,y));p.Add(new Vector2(x+w,y+h));p.Add(new Vector2(x,y+h));return Path(p,lw,c,true);}
 }
 enum Tone{Text,Line,White,Clear,Warn,Alert,Off,Black}
 /// The few building blocks the pages are made of. Font and colours come from the player's own cockpit theme.
 static class Kit {
  static TMP_FontAsset font;static Material mat;static Color text=new Color(.45f,.9f,.45f),line=new Color(.14f,.36f,.14f);
  static StyleLabel Label(string n)=>ThemeManager.StyleLabels.TryGetValue(ThemeManager.ThemeContext.TacScreen,out var d)&&d.TryGetValue(n,out var l)?l:null;
  /// Reads the theme. The texts of the stock screen stand in where a theme leaves something out.
  public static void Theme(TextMeshProUGUI like){
   font=like.font;mat=like.fontSharedMaterial;
   try{var s=ThemeManager.Active.TacScreenTheme.GetStyle<TextStyle>(Label("TacScreen_TextMainColor"));if(s.Font)font=s.Font;if(s.Material)mat=s.Material;else if(s.Font)mat=s.Font.material;if(s.Color.maxColorComponent>.01f)text=Opaque(s.Color);var i=ThemeManager.Active.TacScreenTheme.GetStyle<ImageStyle>(Label("TacScreen_ImageMainColor"));var l=i.Color.maxColorComponent>.01f?i.Color:s.Color;if(l.maxColorComponent>.01f)line=new Color(l.r*.36f,l.g*.36f,l.b*.36f,1);}
   catch(Exception e){Plugin.Log.LogWarning("cockpit screens use the plain colours: "+e.Message);}}
  static Color Opaque(Color c)=>new Color(c.r,c.g,c.b,1);
  public static Color C(Tone t){var k=ThemeManager.Active.ColorTheme;return t==Tone.Text?text:t==Tone.Line?line:t==Tone.White?new Color(.92f,.95f,.92f):t==Tone.Clear?Opaque(k.AllClear):t==Tone.Warn?Opaque(k.Warning):t==Tone.Alert?Opaque(k.Alert):t==Tone.Off?new Color(.42f,.45f,.42f):Color.black;}
  public static RectTransform Node(Transform p,string n,float x,float y,float w,float h){var g=new GameObject(n,typeof(RectTransform));g.layer=p.gameObject.layer;var r=(RectTransform)g.transform;r.SetParent(p,false);Put(r,x,y,w,h);return r;}
  public static void Put(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;r.localRotation=Quaternion.identity;}
  /// A node that turns about the given point.
  public static RectTransform Pivot(Transform p,string n,float x,float y){var r=Node(p,n,x,y,0,0);return r;}
  public static Ink Ink(Transform p,string n="ink"){var i=Node(p,n,0,0,10,10).gameObject.AddComponent<Ink>();i.raycastTarget=false;return i;}
  public static TextMeshProUGUI Text(Transform p,float x,float y,float w,float h,float size,string s,int align=-1,Tone t=Tone.Text){
   var q=Node(p,"text",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();q.font=font;if(mat)q.fontSharedMaterial=mat;q.fontSize=size;q.enableAutoSizing=false;q.textWrappingMode=TextWrappingModes.NoWrap;q.overflowMode=TextOverflowModes.Overflow;q.raycastTarget=false;q.margin=Vector4.zero;
   q.alignment=align<0?TextAlignmentOptions.MidlineLeft:align>0?TextAlignmentOptions.MidlineRight:TextAlignmentOptions.Midline;q.color=C(t);q.text=s;return q;}
  public static Image Pic(Transform p,Sprite s,float x,float y,float w,float h,Tone t=Tone.White){var i=Node(p,"pic",x,y,w,h).gameObject.AddComponent<Image>();i.sprite=s;i.color=C(t);i.raycastTarget=false;i.preserveAspect=false;return i;}
  public static void Set(TextMeshProUGUI t,string s,Tone c){if(t.text!=s)t.text=s;var k=C(c);if(t.color!=k)t.color=k;}
  /// Behind a lit label, and the label itself.
  public static Color Glow(Color c)=>new Color(c.r*.30f,c.g*.30f,c.b*.30f,1);public static Color Lit(Color c)=>Color.Lerp(c,Color.white,.45f);
  /// "128km/h" becomes "128" and "km/h".
  public static (string n,string u) Split(string s){int i=0;while(i<s.Length&&(char.IsDigit(s[i])||s[i]=='.'||s[i]==','||s[i]=='-'||s[i]=='+'))i++;return(s.Substring(0,i),s.Substring(i).Trim());}
 }
 /// A labelled lamp like those of the stock screen: filled with black letters when lit, a grey outline when not, a faint one when the aircraft does not have the thing.
 sealed class Lamp {
  readonly Ink ink;readonly TextMeshProUGUI t;readonly float x,y,w,h;Tone tone=(Tone)99;bool lit;string s;
  public Lamp(Transform p,float x,float y,float w,float h,float size,string s){this.x=x;this.y=y;this.w=w;this.h=h;ink=Kit.Ink(p,"lamp");t=Kit.Text(p,x,y,w,h,size,s,0);t.fontStyle=FontStyles.Bold;this.s=s;}
  public void Set(bool on,Tone c,string text=null){if(on==lit&&c==tone&&(text==null||text==s))return;lit=on;tone=c;if(text!=null){s=text;t.text=text;}
   ink.Wipe();if(on)ink.Fill(x,y,w,h,Kit.C(c));else ink.Frame(x+.7f,y+.7f,w-1.4f,h-1.4f,1.4f,Kit.C(c));ink.Show();t.color=on?Color.black:Kit.C(c==Tone.Line?Tone.Off:c);}
 }
}
