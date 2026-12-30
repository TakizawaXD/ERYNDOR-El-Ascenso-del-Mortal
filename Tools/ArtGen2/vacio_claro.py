"""El Vacio, que se vea claro (2026-12-29): cada cosa dibujada en pixeles de 2x2 con pocos tonos, borde de luz y contorno negro; piedra lavanda, madera rosada, hueso crema y luces vivas. Mismo lienzo, mismos cuadros y mismo suelo que los originales.
Lo que no esta en D pasa por vacio_gordo y luego aclara()."""
import math,sys
import numpy as np
from PIL import Image,ImageDraw
from vacio_gordo import gordo,ANTES,R
K=(16,10,28); hx=lambda s:tuple(tuple(int(x[i:i+2],16) for i in(0,2,4)) for x in s.split())
PI=hx('5a5480 8a84b4 b8b4dc e8e6fc'); MA=hx('583a5c 86587c b4809c dcb0bc'); HU=hx('a08468 d4bc94 f4e4c0 fffaea'); VI=hx('5a2ca0 8c4ce0 c48cff f6e4ff'); AZ=hx('2c50a0 4c88dc 88c8fc e4f8ff'); VE=hx('147060 28b08c 74e8bc dcfff0'); RO=hx('7c1c38 c03450 f06874 ffc0b8'); OR=hx('8c5420 d09838 f8d468 fff6c0'); LA=hx('b83c18 f47828 ffc048 fff4b8'); TI=hx('3c3468 5c5294 8278bc b0a8e0'); BL=hx('8888b0 c4c4e4 f0f0ff ffffff')
class L:
    """media rejilla: x desde el centro, y hacia arriba en negativo desde el suelo"""
    def __init__(s,w,h,fx,fy,k=1.): s.k=k; s.im=np.zeros((h,w,4),np.uint8); s.w,s.h,s.fx,s.fy=w,h,fx,fy
    def m(s,P): q=Image.new('L',(s.w,s.h)); ImageDraw.Draw(q).polygon([(round(x*s.k+s.fx),round(y*s.k+s.fy)) for x,y in P],fill=1); return np.array(q)>0
    def pt(s,m,r,lz=1,sb=1,ink=True):
        f=lambda m,y,x:np.pad(m,1)[1-y:1-y+s.h,1-x:1-x+s.w]
        if ink: s.im[(f(m,1,0)|f(m,-1,0)|f(m,0,1)|f(m,0,-1))&~m]=(*K,255)
        s.im[m]=(*r[1],255); d=m&~(f(m,-1,0)&f(m,0,-1)); l=m&~(f(m,1,0)&f(m,0,1))&~d
        if sb: s.im[d]=(*r[0],255)
        if lz: s.im[l]=(*r[2],255)
    def p(s,P,r,lz=1,sb=1,ink=True): s.pt(s.m(P),r,lz,sb,ink); return s
    def r(s,x0,y0,x1,y1,r,**k): return s.p([(x0,y0),(x1,y0),(x1,y1),(x0,y1)],r,**k)
    def e(s,x,y,a,b,r,lz=1,sb=1,ink=True): x,y,a,b=x*s.k,y*s.k,max(a*s.k,min(a,1.2)),max(b*s.k,min(b,1.2)); Y,X=np.mgrid[0:s.h,0:s.w]; s.pt(((X-s.fx-x)/(a+.3))**2+((Y-s.fy-y)/(b+.3))**2<=1,r,lz,sb,ink); return s
    def t(s,P,w,r,ink=True):
        Y,X=np.mgrid[0:s.h,0:s.w]; m=np.zeros((s.h,s.w),bool); w=[w]*len(P) if not isinstance(w,(list,tuple)) else w; P=[(x*s.k,y*s.k) for x,y in P]; w=[max(min(z,.5),z*s.k) for z in w]
        for (a,b),(u,v) in zip(zip(P,P[1:]),zip(w,w[1:])):
            dx,dy=b[0]-a[0],b[1]-a[1]; q=np.clip(((X-s.fx-a[0])*dx+(Y-s.fy-a[1])*dy)/max(.01,dx*dx+dy*dy),0,1); m|=(X-s.fx-a[0]-dx*q)**2+(Y-s.fy-a[1]-dy*q)**2<=(u+(v-u)*q)**2+.1
        s.pt(m,r,1,max(w)>=1,ink); return s
    def d(s,L_,c):
        for x,y in L_:
            i,j=round(y*s.k+s.fy),round(x*s.k+s.fx)
            if 0<=i<s.h and 0<=j<s.w: s.im[i,j]=(*c,255)
        return s
    def l(s,P,c):
        for a,b in zip(P,P[1:]):
            n=int(max(abs(b[0]-a[0]),abs(b[1]-a[1]),1)); s.d([(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n) for i in range(n+1)],c)
        return s
sn=lambda f,n,k=0:math.sin(2*math.pi*f/n+k)
def rocas(c,xs,r=PI):
    for x,a,b in xs: c.e(x,-b+1,a,b,r)
def arbol(c,f,n,v=0,luz=VE,ojo=False):
    w=round(sn(f,n)*.7); M=1 if v==0 else -1
    B=[[(0,-14),(-7*M,-20),(-11*M,-27+w)],[(-7*M,-20),(-14*M,-20)],[(0,-16),(3*M,-25),(1*M,-34+w)],[(3*M,-25),(9*M,-32+w)],[(0,-15),(9*M,-20),(14*M,-26+w)],[(9*M,-20),(16*M,-19)]]
    for b in B: c.t(b,[1.8,1.2,.6][:len(b)],MA)
    c.p([(-3,-17),(3,-17),(3,-8),(5,-3),(9,0),(-9,0),(-5,-3),(-3,-8)],MA); c.l([(-1,-13),(0,-10),(-1,-7),(1,-3)],luz[1+(f%n<n//2)]); c.d([(0,-10),(-1,-7)],luz[3])
    for x,y in((-11*M,-27+w),(1*M,-34+w),(14*M,-26+w),(-14*M,-20),(9*M,-32+w),(16*M,-19)): c.e(x,y,1.4,1.2,luz)
    if ojo: c.e(0,-13,3,2.2,BL); c.r(0,-14,0,-12,RO,lz=0,sb=0,ink=False)
def farol(c,f,n): c.r(-6,-26,-5,0,MA); c.r(-6,-27,3,-26,MA); c.r(-8,-1,-3,0,PI); c.d([(3,-24),(3,-23)],K); c.p([(0,-22),(6,-22),(5,-24),(1,-24)],OR); c.r(0,-21,6,-14,VI); c.e(3,-17,1.6,2+(f%2)*.5,(VI[3],)*4,ink=False); c.r(0,-13,6,-13,OR)
def cruz(c,f,n): c.r(-1,-15,1,0,PI); c.r(-6,-11,6,-9,PI); c.r(-1,-14,0,-1,PI,ink=False); rocas(c,[(-5,3,2),(5,3.4,2)],TI)
def lapida(c,f,n): c.p([(-6,0),(-6,-11),(-4,-14),(4,-14),(6,-11),(6,0)],PI); c.l([(0,-11),(0,-5)],PI[0]); c.l([(-2,-9),(2,-9)],PI[0]); rocas(c,[(-7,2.4,1.6),(7,2.6,1.6)],TI)
def lapida3(c,f,n): c.p([(-6,0),(-6,-8),(-2,-6),(1,-10),(6,-7),(6,0)],PI); c.l([(-1,-5),(1,-2)],PI[0]); rocas(c,[(-7,2.4,1.6),(7,2.6,1.6)],TI); y=-13+round(sn(f,n)); c.e(4,y,1.8,1.8,AZ); c.d([(3,y-1)],AZ[3])
def reloj(c,f,n):
    c.p([(-7,-36),(0,-42),(7,-36)],MA); c.r(-6,-22,6,-1,MA); c.r(-8,-1,8,0,MA); c.r(-3,-18,3,-4,TI,lz=0,sb=0); a=round(2*sn(f,n)); c.l([(0,-18),(a,-8)],OR[2]); c.e(a,-7,1.4,1.4,OR); c.e(0,-29,8,8,OR); c.e(0,-29,6,6,BL,sb=0,ink=False); c.d([(0,-34),(0,-24),(-5,-29),(5,-29)],K); t=2*math.pi*f/n; c.l([(0,-29),(4*math.sin(t),-29-4*math.cos(t))],RO[1]); c.l([(0,-29),(0,-32)],K)
def jaula(c,f,n):
    c.r(-7,-31,-6,0,MA); c.r(-7,-32,5,-31,MA); w=round(sn(f,n)); c.l([(3+w,-30),(3+w,-27)],BL[0]); X=3+w; c.p([(X-5,-22),(X,-27),(X+5,-22)],PI); c.r(X-5,-22,X+5,-9,TI,lz=0,sb=0); c.p([(X-2,-19),(X+2,-19),(X+3,-12),(X-3,-12)],AZ,ink=False); c.d([(X-1,-17),(X+1,-17)],K); [c.l([(X+x,-22),(X+x,-9)],PI[2]) for x in(-5,-3,0,3,5)]; c.r(X-6,-9,X+6,-8,PI); c.r(-9,-1,-4,0,PI)
def campana(c,f,n):
    for k in(-1,1): c.r(11*k-1,-26,11*k+1,0,PI); c.r(11*k-3,-1,11*k+3,0,PI)
    c.r(-14,-29,14,-27,PI); w=round(2*sn(f,n)); c.p([(-2,-26),(2,-26),(4+w*.5,-19),(7+w,-13),(-7+w,-13),(-4+w*.5,-19)],AZ); c.l([(-6+w,-14),(6+w,-14)],OR[2]); c.e(w*2,-11,1.3,1.3,OR)
def columna(c,f,n): c.r(-6,-3,6,0,PI); c.p([(-4,-3),(-4,-26),(-2,-29),(0,-26),(2,-28),(4,-25),(4,-3)],PI); [c.l([(x,-24),(x,-5)],PI[0]) for x in(-1,2)]; c.r(-5,-8,5,-7,PI); rocas(c,[(8,3,2)])
def casa(c,f,n):
    c.p([(-20,0),(-20,-22),(-14,-24),(-8,-18),(0,-17),(4,-10),(12,-8),(18,0)],PI)
    for y,o in((-4,0),(-8,3),(-12,0),(-16,3)): [c.l([(x,y),(x+4,y)],PI[0]) for x in range(-18+o,8+y//2+4,7)]
    c.r(-15,-15,-10,-8,VI,sb=0); c.l([(-13,-15),(-13,-8)],K); w=round(sn(f,n)); c.p([(-6,-27+w),(8,-39+w),(20,-27+w)],MA); [c.l([(x-3,-28+w),(x,-31+w)],MA[0]) for x in(2,8,14)]; [c.e(x,y+w*k,2,1.6,PI) for x,y,k in((10,-17,1),(15,-21,-1),(18,-14,1))]
def estandarte(c,f,n): w=round(sn(f,n)); c.r(-1,-28,0,0,MA); c.r(-8,-27,7,-26,OR); c.p([(-6,-25),(5,-25),(5+w,-9),(2+w,-12),(-1+w,-7),(-4+w,-12),(-6+w,-9)],RO); c.e(0,-19,3.4,2.6,BL); c.r(0,-21,0,-17,VI,lz=0,sb=0,ink=False); c.e(0,-29,1.3,1.3,OR)
def estatua(c,f,n): c.r(-8,-4,8,0,PI); c.r(-7,-5,7,-4,PI); c.p([(-4,-5),(-5,-14),(-3,-22),(3,-22),(5,-14),(5,-5)],PI); c.l([(-1,-18),(-2,-6)],PI[0]); c.l([(2,-17),(2,-6)],PI[0]); c.p([(-3,-21),(-3,-26),(0,-29),(3,-26),(3,-21)],PI); c.r(-1,-25,1,-22,TI,lz=0,sb=0,ink=False); c.d([(-1,-24),(1,-24)],VI[2]); c.r(7,-32,7,-5,PI); c.p([(5,-32),(7,-37),(9,-32)],PI); c.t([(3,-18),(6,-15)],1.5,PI)
def hierba(c,f,n): w=round(sn(f,n)); [c.l([(x,0),(x+(w if h>4 else 0),-h)],TI[2+(x%2)]) for x,h in((-5,3),(-3,6),(-1,4),(1,7),(3,5),(5,3))]; c.d([(1+w,-7),(-3+w,-6)],VI[2])
def hongo(c,f,n): [(c.r(x,-h,x,0,BL,ink=False),c.p([(x-a,-h),(x-a+1,-h-2),(x+a-1,-h-2),(x+a,-h)],VE),c.d([(x-1,-h-1)],VE[3])) for x,h,a in((-4,3,2),(4,4,2),(0,6,3))]
def huesos(c,f,n): c.t([(-4,-2),(4,-4)],.8,HU); [c.e(x,y,1.2,1.1,HU) for x,y in((-5,-3),(-4,-1),(4,-5),(5,-3))]
def costillas(c,f,n):
    for x,h in((-18,11),(-10,16),(-2,19),(6,16),(14,11)): c.t([(x,-3),(x+1,-h*.6),(x+7,-h)],[1.7,1.4,.5],HU)
    c.t([(-22,-2),(22,-2)],1.8,HU); [c.l([(x,-3),(x,-1)],HU[0]) for x in range(-20,22,4)]
def mano(c,f,n):
    w=round(sn(f,n)*.8); c.p([(-4,0),(-4,-12),(4,-12),(4,0)],PI); c.p([(-6,-13),(-5,-20),(6,-20),(6,-14),(3,-10),(-3,-10)],PI)
    for x,h,o in((-5,27,-2),(-2,30,-1),(2,30,1),(5,27,2)): c.t([(x,-19),(x+o+w,-h)],[1.4,1],PI)
    c.t([(5,-14),(10,-19)],[1.6,1],PI); c.e(0,-16,3,2.4,BL); c.r(0,-17,0,-15,RO,lz=0,sb=0,ink=False); rocas(c,[(-6,3,2),(6,3,2)],TI)
def monolito(c,f,n): c.p([(-7,0),(-7,-31),(-3,-35),(5,-32),(7,-29),(7,0)],PI); [c.l([(-4,y),(-4+w,y)],VI[2 if (i+f)%n<3 else 1]) for i,(y,w) in enumerate(((-27,3),(-24,7),(-21,5),(-18,7),(-15,4),(-12,7),(-9,5)))]; rocas(c,[(-8,3,2),(8,3.4,2.4)],TI)
def mundo(c,f,n):
    c.p([(-14,0),(-9,-6),(9,-6),(14,0)],PI); c.e(0,-28,19,19,TI); c.e(-2,-30,16,16,PI,sb=0,ink=False); [c.e(x,y,a,b,TI,lz=0,ink=False) for x,y,a,b in((-8,-35,3,2.4),(7,-22,3.4,2.6),(-10,-24,2.2,1.6),(9,-36,2.6,2),(0,-40,2.4,1.6))]; g=LA[2 if f%4<2 else 1]
    for P in(((-14,-27),(-7,-29),(-2,-25),(3,-31),(8,-39)),((-2,-25),(-1,-19),(-4,-14)),((3,-31),(10,-29))): c.l(P,LA[1]); c.l([(x,y-1) for x,y in P],g)
def muralla(c,f,n):
    c.p([(-23,0),(-23,-17),(-18,-17),(-18,-20),(-13,-20),(-13,-16),(-8,-16),(-8,-19),(-3,-19),(-3,-14),(3,-14),(5,-10),(10,-10),(10,-13),(14,-13),(16,-6),(20,-4),(23,0)],PI)
    for j,y in enumerate((-4,-8,-12)): c.l([(-22,y),(20+y,y)],PI[0]); [c.l([(x+(j%2)*4,y),(x+(j%2)*4,y+4)],PI[0]) for x in range(-18,14+y,8)]
def cristal(c,f,n,k=1): 
    for x,h,a,r in((-6,10,2.4,AZ),(6,11,2.4,AZ),(-3,14,2.4,VI),(3,15,2.4,VI),(0,20,3,VI)): x,h,a=x*k,h*k,max(1,a*k); c.p([(x-a,0),(x*1.3-a,-h*.7),(x*1.4,-h),(x*1.3+a,-h*.7),(x+a,0)],r)
    g=f%n; c.d([(0,-16*k+g),(4*k,-12*k+g)],VI[3])
def ore(r,q):
    def d(c,f,n): c.p([(-11,0),(-10,-4),(-5,-7),(5,-7),(10,-4),(11,0)],PI); [c.p([(x-a,-3),(x-a,-h*.6),(x,-h),(x+a,-h*.6),(x+a,-3)],r if i%2 else q) for i,(x,h,a) in enumerate(((-6,10,2),(6,11,2),(0,15,3)))]; c.d([(-1,-10+f),(6,-8+f)],(255,255,255))
    return d
def puerta(c,f,n):
    for k in(-1,1): c.r(17*k-4,-3,17*k+4,0,PI); c.r(17*k-3,-(32 if k<0 else 24),17*k+3,-3,PI); [c.l([(17*k-3,y),(17*k+2,y)],PI[0]) for y in range(-28 if k<0 else -20,-3,6)]; c.l([(17*k,-20),(17*k-1,-14),(17*k+1,-9)],VI[2])
    c.p([(-21,-32),(-19,-37),(-4,-39),(-2,-34),(-13,-32)],PI); w=round(sn(f,n)); [c.e(x,y+w*s,a,a*.8,PI) for x,y,a,s in((4,-37,2.6,1),(10,-34,2.2,-1),(16,-29,2,1))]; [c.d([(x,-6-((y+f*3)%26))],VI[2+i%2]) for i,(x,y) in enumerate(((-9,2),(-5,15),(0,8),(4,20),(9,11),(-2,24)))]
def raiz(c,f,n): [c.t(P,[2,1.6,.7],MA) for P in([(0,-9),(-6,-6),(-11,0)],[(0,-9),(6,-7),(11,0)],[(0,-9),(-3,-4),(-5,0)],[(0,-9),(3,-4),(5,0)])]; c.e(0,-9,3,2.4,MA)
def roca(c,f,n):
    w=round(sn(f,n)*1.5); c.e(0,-1,8,1.4,(TI[0],)*4,lz=0,sb=0,ink=False); c.p([(-12,-22+w),(-7,-26+w),(6,-26+w),(12,-22+w),(6,-15+w),(1,-8+w),(-5,-15+w)],PI); c.p([(-10,-23+w),(-6,-25+w),(5,-25+w),(10,-23+w)],VI,ink=False); c.l([(0,-20+w),(-1,-16+w),(1,-12+w)],VI[2]); [c.e(x,y-w,1.6,1.4,PI) for x,y in((-12,-13),(11,-12))]
def isla(c,f,n):
    w=round(sn(f,n)); Y=-24+w; c.p([(-20,Y),(20,Y),(13,Y+8),(5,Y+13),(0,Y+22),(-5,Y+13),(-13,Y+8)],MA); c.p([(-22,Y-1),(-15,Y-4),(15,Y-4),(22,Y-1),(15,Y+3),(8,Y+1),(0,Y+4),(-8,Y+1),(-15,Y+3)],TI); c.l([(-9,Y+7),(0,Y+10),(9,Y+6)],VI[2]); c.p([(-5,Y-4),(-5,Y-13),(-3,Y-16),(3,Y-16),(5,Y-13),(5,Y-4)],PI); c.r(-2,Y-11,2,Y-5,VI,sb=0)
def torre(c,f,n):
    c.p([(-16,0),(-15,-36),(15,-36),(16,0)],PI)
    for j,y in enumerate(range(-31,-2,5)): c.l([(-15,y),(15,y)],PI[0]); [c.l([(x+(j%2)*4,y),(x+(j%2)*4,y+5)],PI[0]) for x in range(-12,12,8)]
    c.r(-19,-42,19,-36,PI); [c.r(x-2,-46,x+2,-42,PI) for x in(-17,-9,9,17)]; c.p([(-9,-42),(-6,-52),(0,-62),(6,-52),(9,-42)],MA); [c.l([(-7+i,-45-i*5),(7-i,-45-i*5)],MA[0]) for i in range(3)]; a=2.2 if f%n!=n-1 else .6
    for y in(-29,-18): c.e(0,y,4.4,a+.8,BL); c.e(0,y,1.6,a,RO,ink=False); c.d([(0,y)],K)
    c.p([(-4,0),(-4,-8),(0,-12),(4,-8),(4,0)],(K,)*4,lz=0,sb=0); c.l([(-10,-33),(-8,-27),(-11,-20),(-9,-12),(-11,-4)],LA[1+f%2])
def barco(c,f,n):
    w=round(sn(f,n)); c.r(-3,-46+w,-1,-14+w,MA); c.p([(-20,-41+w),(12,-45+w),(9,-32+w),(11,-24+w),(0,-20+w),(-15,-23+w),(-17,-32+w)],VI); [c.l([(x,-40+w),(x+1,-24+w)],VI[0]) for x in(-10,3)]; c.e(-4,-32+w,3.4,2.4,BL); c.d([(-4,-32+w),(-4,-33+w)],K); c.p([(-36,-16+w),(-28,-13+w),(26,-13+w),(36,-21+w),(38,-18+w),(27,-3+w),(-26,-3+w)],MA); [c.l([(-30+i*2,-10+i*3+w),(31-i*2,-10+i*3+w)],MA[0]) for i in range(2)]; [c.t([(x,-13+w),(x+2,-20+w)],[1.2,.6],HU) for x in(12,17,22)]; c.e(35,-25+w,2.4,2.4,VI); c.d([(35,-25+w)],VI[3])
def espejo(c,f,n): c.l([(-6,0),(6,-6)],MA[2]); c.l([(6,0),(-6,-6)],MA[2]); c.e(0,-18,11,14,OR); c.e(0,-18,8.6,11.6,AZ,sb=0); q=(f*3)%18; c.l([(-5,-14-q*.3),(3,-24-q*.3)],AZ[3]); c.l([(-3,-11-q*.3),(5,-19-q*.3)],AZ[2]); c.l([(1,-28),(-1,-22),(3,-17),(1,-9)],BL[2]); c.e(0,-33,1.6,1.6,VI)
def puas(c,f,n):
    g=[.25,.7,1,1,1,.7,.35][min(f,6)]
    for x,h,a in((-11,9,2.4),(10,10,2.4),(-6,15,2.8),(6,16,2.8),(0,22,3.2)): h*=g; c.p([(x-a,0),(x*1.2,-h),(x+a,0)],VI if x%2==0 else TI)
def figura(r,capa,cara,ext=None):
    def d(c,f,n):
        w=round(sn(f,n)*.6); c.p([(-5,0),(-4,-8),(-2,-10+w),(2,-10+w),(4,-8),(5,0)],r); c.l([(0,-8),(0,-1)],r[0]); c.e(0,-12+w,3,3,cara); c.p([(-3,-12+w),(-3,-15+w),(0,-16+w),(3,-15+w),(3,-12+w),(2,-14+w),(-2,-14+w)],capa); c.d([(-1,-12+w),(1,-12+w)],K); ext and ext(c,f,n,w)
    return d
def silueta(c,f,n): w=round(sn(f,n)); c.p([(-5,0),(-3,-3),(-5,-6),(-4,-15+w),(0,-20+w),(4,-15+w),(5,-6),(3,-3),(5,0),(1,-2),(-1,0)],TI); c.d([(-2,-14+w),(2,-14+w)],BL[3])
D=dict(arbol=(6,lambda c,f,n:arbol(c,f,n)),arbol2=(6,lambda c,f,n:arbol(c,f,n,1)),arbol_ojo=(6,lambda c,f,n:arbol(c,f,n,0,VI,True)),farol=(6,farol),lapida=(1,lapida),lapida2=(1,cruz),lapida3=(6,lapida3),reloj=(8,reloj),jaula=(6,jaula),campana=(6,campana),columna=(1,columna),casa_rota=(6,casa),estandarte=(6,estandarte),estatua=(1,estatua),hierba=(4,hierba),hongo=(4,hongo),huesos=(1,huesos),costillas=(1,costillas),mano=(6,mano),monolito=(6,monolito),mundo=(8,mundo),muralla=(1,muralla),cristal=(6,cristal),cristalito=(1,lambda c,f,n:cristal(c,f,n,.45)),
 ore_cristal_oscuridad=(2,ore(TI,VI)),ore_esencia_vacio=(2,ore(VI,BL)),ore_fragmento_realidad=(2,ore(AZ,RO)),ore_mineral_abismal=(2,ore(AZ,TI)),ore_nucleo_dimensional=(2,ore(BL,VI)),ore_residuo_entidad=(2,ore(RO,VI)),puerta_rota=(6,puerta),raiz=(1,raiz),roca_flotante=(8,roca),deriva_grande=(8,isla),torre=(6,torre),barco=(4,barco),espejo=(6,espejo),puas_vacio=(7,puas),silueta=(8,silueta),
 relojera=(6,figura(MA,PI,HU,lambda c,f,n,w:(c.e(6,-5+w,2,2,OR),c.d([(6,-5+w)],K)))),ultimo_preso=(6,figura(PI,PI,HU,lambda c,f,n,w:(c.l([(-4,-6),(4,-6)],BL[2]),c.l([(5,-5),(7,-1)],BL[1])))),nadie_antes=(6,figura(TI,TI,VI,lambda c,f,n,w:c.d([(6,-9+w)],VI[3]))))
def aclara(im,g=.62):
    """lo demas: subir las sombras sin tocar lo que ya brilla ni el contorno"""
    a=np.array(im); q=a[...,:3].astype(float); L_=q.max(-1); m=(a[...,3]>0)&(L_>30)&(L_<190); k=(255*(L_/255)**g/np.maximum(1,L_))[...,None]; z=q*k+np.array((6,2,14)); a[...,:3][m]=np.clip(z,0,255)[m]; return Image.fromarray(a)
IGUAL=('abismo','sombra_cruza','ojos')
if __name__=='__main__':
    import glob,os
    for p in sorted(glob.glob(ANTES+'VoidFx/*.png')):
        n=os.path.basename(p)[:-4]; im=Image.open(p).convert('RGBA'); W,H=im.size
        if n in D:
            N,fn=D[n]; w=W//N; assert w*N==W,(n,W,N); a=np.array(im); al=np.any([a[:,i*w:i*w+w,3]>70 for i in range(N)],0); ys=np.where(al.any(1))[0]; xs=np.where(al.any(0))[0]; fy=ys.max()//2-1; fx=w//4; o=[]
            def todo(k,m=0):
                o=[]
                for f in range(N): c=L(w//2+2*m,H//2+2*m,fx+m,fy+m,k); fn(c,f,N); o.append(c.im)
                return o
            T=np.any([x[...,3]>0 for x in todo(1,40)],0); yy=np.where(T.any(1))[0]; xx=np.where(T.any(0))[0]; up,dn,iz,de=fy+40-yy.min(),yy.max()-fy-40,fx+40-xx.min(),xx.max()-fx-40; alto=(ys.max()-ys.min()+1)/2; k=min(1,max(alto*1.12,9)/(up+1),(fy-.5)/up,(fx-.5)/iz,(w//2-fx-1.5)/de); 
            while True:
                T=np.any([x[...,3]>0 for x in todo(k,40)],0); yy=np.where(T.any(1))[0]; xx=np.where(T.any(0))[0]
                if yy.min()>=40 and xx.min()>=40 and xx.max()<40+w//2: break
                k*=.97
            o=todo(k); print(round(k,2),end=' ')
            q=np.repeat(np.repeat(np.concatenate(o,1),2,0),2,1); nb=np.where((q[...,3]>0).any(1))[0]; t='TOCA ARRIBA' if nb.min()==0 else ''; print(n,'alto',ys.max()-ys.min()+1,'->',nb.max()-nb.min()+1,t); q=Image.fromarray(q)
        elif n in IGUAL: continue
        else: q=aclara(gordo(im,n in('puente','puente_fantasma'),24 if n=='portal' else 10,1.))
        assert q.size==im.size,n; q.save(f'{R}/VoidFx/{n}.png',optimize=True)
