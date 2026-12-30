"""Las piezas viejas de los biomas de hongos y cristal (South/Art), y sus bichos, con el dibujo de natural.py (2026-12-29). Mismo lienzo que antes: nada se mueve de sitio."""
import math,os,sys
import numpy as np
from PIL import Image
from natural import *
from cloacas import V as CL,MAD,METAL,anillo
S='G:/ERYNDOR_trabajo/Assets/Game/Resources/'; O=sys.argv[1] if len(sys.argv)>1 else S; ANT='G:/ERYNDOR_video/arte_antes/sur/'
def lienzo(n):
    a=np.array(Image.open((ANT if os.path.exists(ANT+n+'.png') else S+'South/Art/')+n+'.png').convert('RGBA')); ys=np.where((a[...,3]>200).any(1))[0]; return a.shape[1],a.shape[0],int(ys.max())+1
def sal(n,c,d='South/Art/'): os.makedirs(O+d,exist_ok=True); Image.fromarray(gr(c)).save(O+d+n+'.png',optimize=True)
def sola(n,ramp,forma,seed,hier=7):
    w,h,g=lienzo(n); g=min(g,h-3); t=T(w,h,seed)
    for x,y,a,hh,an,cu,mo in forma: pie(t,x*w,y*g-1,g,an,curva=cu); sombrero(t,x*w,y*g,a*w,hh*g,ramp,x*5,seed+int(x*40),mo)
    if hier: hierba(t,w/2,g+1,hier,w*.55)
    t.sombra(w/2,g+.5,w*.36,2.6); sal(n,t.c)
def puerta(t,x,g,a,h):
    m=((np.abs(t.X-x)<a)&(t.Y>g-h+a)&(t.Y<g))|(np.hypot(t.X-x,t.Y-(g-h+a))<a)&(t.Y<=g-h+a); L=.55-.16*(t.X-x)/a-.24*(np.floor(t.X-x)%3==0); t.pon(m,L,MAD,.06); r=m&((t.Y-g+h*.55)**2<.8); t.c[r]=(*METAL[2],255); t.px(x+a*.5,g-h*.35,(255,214,96)); t.px(x+a*.5,g-h*.35+1,(168,108,40))
    u=(np.abs(t.X-x)<a+2.5)&(t.Y>=g-1)&(t.Y<g+1.5); t.pon(u,.6-.05*(t.X-x),ROCA,.06)
def ventana(t,x,y,q):
    x,y=2*round(x/2),2*round(y/2); d=np.hypot(t.X-x,t.Y-y); t.pon(d<q+1.3,.55-.1*(t.X-x)-.1*(t.Y-y),MAD,.03); m=d<q; t.c[m]=(255,206,92,255); t.c[m&(t.Y<y-.2)&(t.X<x+.6)]=(255,244,176,255); t.c[m&((np.abs(t.X-x)<.55)|(np.abs(t.Y-y)<.55))&(G==1)]=(*MAD[1],255)
def casa(n,ramp,seed,torre=False):
    w,h,g=lienzo(n); t=T(w,h,seed); cx=w/2
    if torre:
        pie(t,cx,h*.2,g,w*.21,curva=-1.2); y=h*.62; m=(np.hypot((t.X-cx-9)/11,(t.Y-y)/5)<1)&(t.Y<=y+.5); L=.5-.3*(t.X-cx-9)/11-.3*(t.Y-y+3)/5; t.pon(m,L,ramp,.08); sombrero(t,cx,h*.24,w*.47,h*.2,ramp,1,seed,8); ventana(t,cx-2,h*.4,2.6); ventana(t,cx-3,h*.53,2.4); ventana(t,cx+3,h*.72,2.4); puerta(t,cx,g,5,17)
    else:
        cy=h*.52; pie(t,cx,cy-2,g,w*.235)
        for x in(cx+w*.2,): m=(np.abs(t.X-x)<3.4)&(t.Y>3)&(t.Y<h*.3); t.pon(m,.55-.1*(t.X-x)-.2*(np.floor(t.Y)%4==0),ROCA,.08); m=(np.abs(t.X-x)<4.6)&(t.Y>2)&(t.Y<5.5); t.pon(m,.68-.08*(t.X-x),ROCA,.04)
        sombrero(t,cx,cy,w*.475,h*.4,ramp,1,seed,9); ventana(t,cx-12,g-17,3); ventana(t,cx+12,g-17,3); puerta(t,cx,g,5.2,16)
        m=(np.abs(t.X-cx+w*.32)<.9)&(t.Y>cy+4)&(t.Y<cy+8); t.pon(m,.4+0*t.X,METAL,0); q=np.hypot(t.X-cx+w*.32,t.Y-cy-10)<2.2; t.pon(q,1-.12*np.hypot(t.X-cx+w*.32,t.Y-cy-10),CL['lava']['f'],0)
    hierba(t,cx-w*.27,g+1,6,11); hierba(t,cx+w*.28,g+1,6,11); [ (pie(t,x,g-a,g,1.1),sombrero(t,x,g-a,b,b*.8,r2,0,3,1)) for x,a,b,r2 in((cx-w*.36,5,3.6,ramp),(cx+w*.36,4,3,ramp))]; t.sombra(cx,g+.5,w*.45,3); sal(n,t.c)
def cri(n,ramp,seed,forma,rocas=True):
    w,h,g=lienzo(n); g=min(g,h-2); t=T(w,h,seed)
    for x,a,an,i in forma: prisma(t,x*w,g-1,a*g,an*w,i,ramp,.55)
    if rocas: roca(t,w*.24,g-1.4,w*.17,2.7,seed); roca(t,w*.72,g-1.6,w*.19,3,seed+1); roca(t,w*.5,g-1,w*.14,2.2,seed+2)
    t.sombra(w/2,g+.5,w*.42,2.2); sal(n,t.c)
def penasco(n,ramp,seed):
    w,h,g=lienzo(n); g=min(g,h-3); t=T(w,h,seed); al=0
    B=[(.5,.52,.4,.5),(.27,.72,.24,.3),(.76,.74,.22,.27)]
    for x,y,a,b in B:
        X0,Y0,A,BB=x*w,y*g,a*w,b*g; ang=np.arctan2(t.Y-Y0,t.X-X0); r=1+.07*np.sin(ang*3+seed)+.05*np.sin(ang*7+seed*2); d=np.hypot((t.X-X0)/A,(t.Y-Y0)/BB)/r; m=(d<1)&(t.Y<g+.5); c=.5-.42*(t.X-X0)/A-.42*(t.Y-Y0)/BB; c=np.floor(c*7+.6*np.sin(t.X*.35+t.Y*.2))/7+.04; t.pon(m,c,ramp,.07); e=m&(np.abs(np.sin((t.X-X0)*.23+np.sin(t.Y*.4)*.9+seed)+.0*d)<.07)&(d<.85); t.c[e]=(*ramp[1],255)
    hierba(t,w*.2,g+1,4,7); hierba(t,w*.8,g+1,4,7); t.sombra(w/2,g+.5,w*.47,3); sal(n,t.c)
def bicho_seta():
    o=[]
    for f in range(6):
        t=T(16,16,3); p=math.sin(f/6*2*math.pi); y=round(-abs(p)*1.2); t.pon((np.abs(t.X-6.2-p)<1.2)&(t.Y>11)&(t.Y<14.5),.45+0*t.X,PIE,0); t.pon((np.abs(t.X-9.8+p)<1.2)&(t.Y>11)&(t.Y<14.5),.35+0*t.X,PIE,0); m=np.hypot((t.X-8)/3.3,(t.Y-10.4-y)/3)<1; t.pon(m,.75-.1*(t.X-8),PIE,.02); sombrero(t,8,8+y,6,5.6,SOMB['rojo'],0,4,3); [t.px(x,10+y,(24,14,30)) for x in(8,11)]; t.sombra(8,14.8,5,1.2); o.append(t.c)
    return np.concatenate(o,1)
def bicho_cristal():
    R=hx('12162a 28304c 3c4c70 586c94 88a0c0 c4d8ec'); o=[]
    for f in range(6):
        t=T(16,16,3); p=f/6*2*math.pi
        for i,x in enumerate((4.5,7.5,10.5)): s=math.sin(p+i*2.1); [t.px(x+s*(j/2),12+j,R[1]) for j in range(3)]
        for x,a,i in((5,6,-.4),(8,7.6,.0),(10.4,5.4,.4)): prisma(t,x,9.5,a,1.5,i,CRI['violeta'],None)
        m=(np.hypot((t.X-7.4)/5.4,(t.Y-10.8)/3)<1); t.pon(m,.62-.1*(t.Y-10)-.05*(t.X-7),R,.03); m=np.hypot((t.X-13)/2,(t.Y-11)/1.8)<1; t.pon(m,.6-.15*(t.Y-11),R,0); t.px(13,10,(160,250,255)); t.px(15,11,R[4]); t.sombra(8,14.6,6,1.2); o.append(t.c)
    return np.concatenate(o,1)
def seco(n,seed):
    """arbol petrificado: tronco y ramas de piedra"""
    w,h,g=lienzo(n); g=min(g,h-3); t=T(w,h,seed); r=np.random.RandomState(seed); P=hx('1e2030 3c4054 5c6278 848aa0 b0b4c4 dcdee4'); seg=[]
    def rama(x,y,a,l,q,d):
        x2,y2=x+math.cos(a)*l,y-math.sin(a)*l; seg.append((x,y,x2,y2,q,q*.66))
        if d and q>.7:
            for s in(-1,1): rama(x2,y2,a+s*r.uniform(.35,.75),l*r.uniform(.6,.8),q*.62,d-1)
    rama(w/2,g,math.pi/2+r.uniform(-.06,.06),g*.42,w*.085,4)
    for x,y,x2,y2,q,q2 in sorted(seg,key=lambda s:s[4]):
        L2=(x2-x)**2+(y2-y)**2; k=np.clip(((t.X-x)*(x2-x)+(t.Y-y)*(y2-y))/L2,0,1); dx,dy=t.X-x-k*(x2-x),t.Y-y-k*(y2-y); rr=np.maximum(.62,q+(q2-q)*k+(q*.8*np.clip(1-k*7,0,1) if y>g-1 else 0)); m=(np.hypot(dx,dy)<rr)&(t.Y<g+.5); t.pon(m,.55-.34*(dx+dy*.4)/rr,P,.1)
    roca(t,w*.3,g-1,4,2.6,2); hierba(t,w*.7,g+1,4,7); t.sombra(w/2,g+.5,w*.32,2.6); sal(n,t.c)
if __name__=='__main__':
    if O==S and not os.path.exists(ANT):
        os.makedirs(ANT)
        import shutil
        for n in 'mushhouse mushhouse_b mushtower mushrooms glowshroom glowshroom_b giant_mushroom giant_mushroom_b giant_mushroom_c crystal crystal_b corrupt_crystal salt_crystal salt_crystal_b red_boulder red_boulder_b petrified_tree petrified_tree_b'.split(): shutil.copy2(S+'South/Art/'+n+'.png',ANT)
    R_,A_,Vi,Ve=SOMB['rojo'],SOMB['azul'],SOMB['violeta'],SOMB['verde']
    casa('mushhouse',R_,3); casa('mushhouse_b',A_,5); casa('mushtower',Vi,7,True)
    sola('giant_mushroom',R_,[(.8,.72,.17,.12,1.8,0,2),(.45,.36,.42,.3,3.6,-1,8)],3); sola('giant_mushroom_b',A_,[(.2,.74,.17,.13,1.8,0,2),(.55,.38,.42,.33,3.4,1,7)],5); sola('giant_mushroom_c',Vi,[(.8,.74,.17,.12,1.6,0,2),(.46,.4,.42,.34,3,-.8,6)],7)
    sola('glowshroom',A_,[(.2,.74,.17,.17,1.3,0,2),(.82,.62,.17,.18,1.4,0,2),(.5,.4,.3,.28,2,0,5)],4,5); sola('glowshroom_b',Ve,[(.22,.7,.18,.18,1.2,0,2),(.62,.45,.32,.3,1.8,0,4)],6,5); sola('mushrooms',R_,[(.22,.66,.2,.24,1.1,0,1),(.66,.5,.3,.32,1.5,0,3)],8,4)
    F=[(.32,.62,.085,-.5),(.72,.58,.08,.48),(.52,.92,.11,.02),(.42,.5,.07,-.2)]; G=[(1-x,a,w,-i) for x,a,w,i in F]
    cri('crystal',CRI['cian'],3,F); cri('crystal_b',CRI['violeta'],4,G); cri('corrupt_crystal',hx('1a0c20 3c1448 6c1c6c a82c84 e8609c ffc0c8'),5,F); SAL=hx('34384c 6c748c a0a8bc d0d4e0 f0f0f4 ffffff'); cri('salt_crystal',SAL,6,F,False); cri('salt_crystal_b',SAL,7,G,False)
    RO=hx('2c1220 5c2430 8c3c38 b85c48 dc8c64 f4c090'); penasco('red_boulder',RO,2); penasco('red_boulder_b',RO,5); seco('petrified_tree',4); seco('petrified_tree_b',9); sal('seta_viva',bicho_seta(),'Vivos/'); sal('escarabajo',bicho_cristal(),'Vivos/')
