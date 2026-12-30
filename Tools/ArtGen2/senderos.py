"""Lo que hay en los senderos de tierra (2026-12-29): cartel bajo, mojon, piedras cantoras, diana, matas de bayas, monton para cavar, y la tierra del camino. Motor de natural.py: el pixel del heroe en manchas limpias."""
import math,os,sys
import numpy as np
from scipy import ndimage as nd
from PIL import Image
from natural import T,hx,hierba,roca,sombrero,pie,suave,HOJA,ROCA,CRI,PIE
from cloacas import MAD,METAL,ruido,tono
R=(sys.argv[1] if len(sys.argv)>1 else 'G:/ERYNDOR_trabajo/Assets/Game/Resources/')+'Sendero/'
def sal(n,l): os.makedirs(R,exist_ok=True); Image.fromarray(np.concatenate(l,1)).save(R+n+'.png',optimize=True)
def cartel():
    t=T(24,24,3); m=(np.abs(t.X-12)<1.6)&(t.Y>4)&(t.Y<21); t.pon(m,.6-.2*(t.X-12),MAD); x=(t.X>2.5)&(t.X<21.5-np.abs(t.Y-9)*.9)&(np.abs(t.Y-9)<4); t.pon(x,.74-.07*(t.Y-5)-.012*t.X-.3*(np.abs(t.Y-9.5)<.6),MAD,.1)
    for k in(6,9,12): t.px(k,7,MAD[1]); t.px(k+1,7,MAD[1])
    hierba(t,8,21,4,7); hierba(t,16,21,3,5); t.sombra(12,21,7,2); return [t.c]
def mojon():
    t=T(16,20,5); roca(t,8,15,6.4,3.6,1); roca(t,7.6,10,4.8,3,3); roca(t,8.4,5.6,3.2,2.4,5); hierba(t,3,18,3,4); t.sombra(8,18,7,2); return [t.c]
def piedras():
    o=[]
    for col in('cian','rosa','violeta'):
        for luz in(0,1):
            t=T(24,36,7); a=8-np.clip((14-t.Y),0,14)*.32; m=(np.abs(t.X-12)<a)&(t.Y>4)&(t.Y<32)&(((t.X-12)/8)**2+((t.Y-14)/11)**2<1.0+(t.Y>14)*9); L=.62-.05*(t.X-12)-.014*(t.Y-16); t.pon(m,L,ROCA,.1); r=CRI[col]; c=r[4] if luz else r[2]
            for (x,y) in((12,10),(11,11),(13,11),(10,12),(14,12),(12,13),(12,14),(12,15),(11,17),(13,17),(10,18),(14,18),(12,19),(12,21),(11,22),(12,22),(13,22)): t.px(x,y,c)
            if luz:
                g=nd.binary_dilation(t.c[...,3]>0)&(t.c[...,3]==0); t.c[g]=(*r[3],150); [t.px(x,y,r[5]) for x,y in((12,10),(12,14),(12,19))]
            hierba(t,5,32,4,7); hierba(t,19,32,3,6); t.sombra(12,32,10,2.6); o.append(t.c)
    return o
def diana():
    o=[]
    for f in range(2):
        t=T(24,30,2)
        for s in(-1,1): m=(np.abs(t.X-12-s*(t.Y-12)*.32)<1.3)&(t.Y>10)&(t.Y<27); t.pon(m,.55-.1*s,MAD)
        if f==0:
            d=np.hypot(t.X-12,t.Y-11); t.pon(d<9.2,.7-.04*(t.X-12)-.04*(t.Y-11),hx('3a2418 7c5430 a87c44 d0a862 ecd08c fbeab8'),.1)
            for r0,r1,q in((5.6,7.4,(188,52,52)),(2.6,4.1,(188,52,52)),(0,1.2,(236,196,72))): t.c[(d<r1)&(d>=r0)]=(*q,255)
            t.c[(d<7.4)&(d>=5.6)&((t.X-12)+(t.Y-11)>5)]=(132,30,48,255)
        else:
            for x,y,a in((6,24,3),(12,25,4),(18,24,3)): m=((t.X-x)/a)**2+((t.Y-y)/1.8)**2<1; t.pon(m,.6-.1*(t.X-x),hx('3a2418 7c5430 a87c44 d0a862 ecd08c fbeab8'),.0)
        hierba(t,5,27,3,5); t.sombra(12,27,9,2); o.append(t.c)
    return o
def bayas():
    o=[]
    for f in range(2):
        t=T(24,22,9)
        for x,y,a in((7,13,5.6),(16.5,13,6),(12,9,6.6)): q=((t.X-x)/a)**2+((t.Y-y)/(a*.82))**2+.14*np.sin(t.X*1.7+x)*np.cos(t.Y*1.9); t.pon((q<1)&(t.Y<19),.62-.34*(t.X-x)/a-.4*(t.Y-y)/a,HOJA,.16)
        if f==0:
            for x,y in((5,12),(9,8),(12,12),(15,7),(19,12),(16,15),(8,15),(13,4)): t.px(x,y,(196,40,72)); t.px(x+1,y,(150,24,64)); t.px(x,y+1,(150,24,64)); t.px(x+1,y+1,(104,16,56)); t.px(x,y,(248,120,128))
        t.sombra(12,19,10,2); o.append(t.c)
    return o
TI=hx('24160f 452c1c 68452a 8c6240 b0845a d2ac7c')
def cavar():
    o=[]
    for f in range(4):
        t=T(28,20,4); 
        if f<3: q=((t.X-14)/(11-f))**2+((t.Y-14)/(6.5-f*1.4))**2; t.pon((q<1)&(t.Y<17),.62-.3*(t.X-14)/11-.34*(t.Y-12)/6,TI,.18)
        if f: m=((t.X-14)/(3+f*2))**2+((t.Y-13.5)/(1.2+f*.9))**2<1; t.c[m]=(24,14,14,255); m&=~(((t.X-14)/(3+f*2))**2+((t.Y-14.6)/(1.2+f*.9))**2<1); t.c[m]=(*TI[1],255)
        if f==0: t.px(13,6,PIE[4]); t.px(14,7,PIE[4]); t.px(15,6,PIE[4]); t.px(14,5,PIE[4]); t.px(13,8,PIE[3]); t.px(15,8,PIE[3])
        if f==3: [t.pon(((t.X-x)/3.6)**2+((t.Y-y)/2)**2<1,.6-.1*(t.X-x),TI,.1) for x,y in((4,15),(23,15.5))]
        t.sombra(14,17,12,2); o.append(t.c)
    return o
def tierra():
    """la tierra pisada, en cuatro tintes: tierra, arena, nieve pisada y tierra oscura; 64x64 que casa consigo misma"""
    P=dict(tierra=TI,arena=hx('3c2a18 8a6438 a87e48 c69a5c dcb87a f0d8a4'),nieve=hx('2c3448 7c8aa8 9caac4 bccadc dae6f0 ffffff'),oscura=hx('140e18 30222e 463442 5e4856 7a606c 9c8088')); o=[]
    for k in P.values():
        n=ruido(32,32,(2.2,3.6),4); L=np.select([n>1.35,n<-1.15],[.7,.3],.5); a=tono(L,k); r=np.random.RandomState(3); p=np.pad(a,((1,1),(1,1),(0,0)),mode='wrap'); a=suave(p)[2:-2,2:-2].copy()
        for _ in range(7): y,x=r.randint(2,61,2); a[y,x:x+2]=(*k[5],255); a[y+1,x:x+3]=(*k[3],255); a[y+2,x:x+3]=(*k[1],255)
        o.append(a)
    return o
sal('cartel',cartel()); sal('mojon',mojon()); sal('piedras',piedras()); sal('diana',diana()); sal('bayas',bayas()); sal('cavar',cavar()); sal('tierra',tierra()); os.replace(R+'tierra.png',R+'tierra.bytes')
