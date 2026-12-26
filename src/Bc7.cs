using System;using System.Threading.Tasks;using UnityEngine;
namespace Goliath {
 /// Compresses sheets that are mixed while the game runs, so that they take no more memory than the ones that come ready.
 /// BC7 mode 6: one line through the colours of a 4 x 4 block, sixteen steps on it.
 static class Bc7 {
  static readonly int[] Step={0,4,9,13,17,21,26,30,34,38,43,47,51,55,60,64};

  /// Bytes of a sheet with all its smaller copies.
  public static int Size(int w,int h){int n=0;for(;;){n+=(w+3)/4*((h+3)/4)*16;if(w==1&&h==1)return n;w=Math.Max(1,w/2);h=Math.Max(1,h/2);}}

  /// Half the size, each point the mean of four.
  public static Color32[] Half(Color32[] a,int w,int h){
   int W=Math.Max(1,w/2),H=Math.Max(1,h/2),dx=w>1?1:0,dy=h>1?w:0;var o=new Color32[W*H];
   Parallel.For(0,H,y=>{for(int x=0;x<W;x++){int i=y*(h>1?2:1)*w+x*(w>1?2:1);Color32 p=a[i],q=a[i+dx],r=a[i+dy],s=a[i+dx+dy];o[y*W+x]=new Color32((byte)((p.r+q.r+r.r+s.r+2)>>2),(byte)((p.g+q.g+r.g+s.g+2)>>2),(byte)((p.b+q.b+r.b+s.b+2)>>2),255);}});
   return o;}

  /// A whole sheet, largest copy first.
  public static byte[] Sheet(Color32[] a,int w,int h){
   var o=new byte[Size(w,h)];int at=0;
   for(;;){
    int W=w,H=h,bw=(w+3)/4,bh=(h+3)/4,start=at;var p=a;
    Parallel.For(0,bh,by=>{var px=new Color32[16];for(int bx=0;bx<bw;bx++){for(int k=0;k<16;k++)px[k]=p[Math.Min(H-1,by*4+(k>>2))*W+Math.Min(W-1,bx*4+(k&3))];Block(px,o,start+(by*bw+bx)*16);}});
    at+=bw*bh*16;if(w==1&&h==1)return o;a=Half(a,w,h);w=Math.Max(1,w/2);h=Math.Max(1,h/2);}}

  /// A repainted patch, written over a finished sheet. x, y, w and h are multiples of 64, so the first five sizes can follow.
  public static void Patch(byte[] sheet,int size,Color32[] a,int x,int y,int w,int h){
   int at=0;
   for(int level=0;level<5;level++){
    int bw=size/4,W=w,start=at+(y/4*bw+x/4)*16;var p=a;
    Parallel.For(0,h/4,by=>{var px=new Color32[16];for(int bx=0;bx<W/4;bx++){for(int k=0;k<16;k++)px[k]=p[(by*4+(k>>2))*W+bx*4+(k&3)];Block(px,sheet,start+(by*bw+bx)*16);}});
    at+=bw*bw*16;a=Half(a,w,h);size/=2;x/=2;y/=2;w/=2;h/=2;}}

  static void Block(Color32[] p,byte[] o,int at){
   // the line: through the mean, along the direction in which the colours differ most
   float mr=0,mg=0,mb=0;for(int i=0;i<16;i++){mr+=p[i].r;mg+=p[i].g;mb+=p[i].b;}mr/=16;mg/=16;mb/=16;
   float rr=0,rg=0,rb=0,gg=0,gb=0,bb=0;for(int i=0;i<16;i++){float r=p[i].r-mr,g=p[i].g-mg,b=p[i].b-mb;rr+=r*r;rg+=r*g;rb+=r*b;gg+=g*g;gb+=g*b;bb+=b*b;}
   float ax=rr,ay=rg,az=rb;if(gg>rr&&gg>=bb){ax=rg;ay=gg;az=gb;}else if(bb>rr){ax=rb;ay=gb;az=bb;}
   for(int k=0;k<4;k++){float x=rr*ax+rg*ay+rb*az,y=rg*ax+gg*ay+gb*az,z=rb*ax+gb*ay+bb*az,m=Math.Max(Math.Abs(x),Math.Max(Math.Abs(y),Math.Abs(z)));if(m<1e-6f)break;ax=x/m;ay=y/m;az=z/m;}
   float l=ax*ax+ay*ay+az*az;if(l<1e-6f){ax=ay=az=1;l=3;}
   float lo=1e9f,hi=-1e9f;for(int i=0;i<16;i++){float t=((p[i].r-mr)*ax+(p[i].g-mg)*ay+(p[i].b-mb)*az)/l;if(t<lo)lo=t;if(t>hi)hi=t;}
   int r0=End(mr+ax*lo),g0=End(mg+ay*lo),b0=End(mb+az*lo),r1=End(mr+ax*hi),g1=End(mg+ay*hi),b1=End(mb+az*hi);
   ulong steps=0;int dr=r1-r0,dg=g1-g0,db=b1-b0,d=dr*dr+dg*dg+db*db;
   if(d>0){
    // the nearest of the sixteen steps for each point
    bool turn=Near(p[0],r0,g0,b0,dr,dg,db,d)>7;if(turn){(r0,r1)=(r1,r0);(g0,g1)=(g1,g0);(b0,b1)=(b1,b0);dr=-dr;dg=-dg;db=-db;}
    for(int i=0;i<16;i++){int s=Near(p[i],r0,g0,b0,dr,dg,db,d);if(i==0){steps=(ulong)Math.Min(7,s);continue;}steps|=(ulong)s<<(4*i-1);}}
   // layout: mode, end colours in seven bits plus a shared last bit that is always set, then the steps
   ulong a=0x40ul|(ulong)(r0>>1)<<7|(ulong)(r1>>1)<<14|(ulong)(g0>>1)<<21|(ulong)(g1>>1)<<28|(ulong)(b0>>1)<<35|(ulong)(b1>>1)<<42|127ul<<49|127ul<<56|1ul<<63,c=1ul|steps<<1;
   for(int i=0;i<8;i++){o[at+i]=(byte)(a>>(8*i));o[at+8+i]=(byte)(c>>(8*i));}}

  static int End(float v){int q=(int)Math.Round((v-1)/2);return (q<0?0:q>127?127:q)*2+1;}
  static int Near(Color32 p,int r,int g,int b,int dr,int dg,int db,int d){
   float t=((p.r-r)*dr+(p.g-g)*dg+(p.b-b)*db)*64f/d;int s=(int)(t*15/64+.5f);s=s<0?0:s>15?15:s;
   if(s<15&&Math.Abs(Step[s+1]-t)<Math.Abs(Step[s]-t))s++;else if(s>0&&Math.Abs(Step[s-1]-t)<Math.Abs(Step[s]-t))s--;return s;}
 }
}
