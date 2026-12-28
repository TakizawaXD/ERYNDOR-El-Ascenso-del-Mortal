"""Effects v2 -> Assets/Game/Resources/Fx2 (bursts 48x48 x9, lightning 48x112 x7, flames, ground marks) and their sounds."""
import os, math, wave, numpy as np
from PIL import Image
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'../../Assets/Game/Resources/Fx2'); os.makedirs(OUT,exist_ok=True)
hx=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)],float)
PAL={'fire':'4a1420 a02818 e85a18 ffa028 ffe070 fffbe0','frost':'1c3468 3a70b8 68b4ec a4e0fc dcf6ff ffffff','venom':'143820 2c6c28 58a82c 98dc3c d4fc78 f8ffd8','holy':'6a3c18 b87820 f0b030 ffdc68 fff4b0 ffffff','arcane':'2c1454 5a2ca0 8c50e0 c088ff e8c8ff ffffff','white':'50505c 80808c a8a8b4 d0d0d8 ececf0 ffffff'}
PAL={k:[hx(c) for c in v.split()] for k,v in PAL.items()}
Y,X=np.mgrid[0:48,0:48]
def noise(rs,n=6):
    g=rs.rand(n,n); x=np.linspace(0,n-1.001,48); i=x.astype(int); f=x-i; f=f*f*(3-2*f)
    a=g[i][:,i]*(1-f)+g[i][:,i+1]*f; b=g[i+1][:,i]*(1-f)+g[i+1][:,i+1]*f; return a*(1-f)[:,None]+b*f[:,None]
def paint(h,pal,cut=.12):
    """height 0..1 -> palette steps with hard pixel edges"""
    im=np.zeros((*h.shape,4),np.uint8); q=np.clip(((h-cut)/(1-cut)*6).astype(int),0,5)
    for i in range(6): im[(h>cut)&(q==i)]=(*PAL[pal][i],255)
    return im
def dot(im,x,y,c,s=1):
    x,y=int(x),int(y); im[max(0,y):max(0,y+s),max(0,x):max(0,x+s)]=(*c,255)
def sheet(n,fr,w=48,h=48):
    s=np.concatenate(fr,1); Image.fromarray(s).save(f'{OUT}/{n}_anim_{w}x{h}.png')
# one language for every burst (v2.0b): a flash, one clear symmetrical shape that opens, and a few neat sparks that leave
def flash(im,t,pal,r=9):
    if t<.3: q=np.hypot(X-24,Y-24); R=r*(1-t*2.4); im[q<R+1.2]=(*PAL[pal][4],255); im[q<R]=(*PAL[pal][5],255)
def sparks(im,t,pal,n,r0,r1,rot=0.,up=0.):
    for i in range(n):
        a=i*math.tau/n+rot; r=r0+(r1-r0)*(1-(1-t)**2); z=2 if t<.55 else 1
        if t<.92: dot(im,24+math.cos(a)*r-z/2,24+math.sin(a)*r-up*t-z/2,PAL[pal][4 if i%2 else 3],z)
def ring(im,R,w,pal,c):
    q=np.hypot(X-24,Y-24); im[abs(q-R)<w]=(*PAL[pal][c],255)
def star(im,R,w,pal,n,rot,hollow=0.):
    q=np.hypot(X-24,Y-24); a=np.arctan2(Y-24,X-24)-rot
    for i in range(n):
        da=a-i*math.tau/n; k=q*np.cos(da); s=abs(q*np.sin(da)); L=max(.1,R*(1 if i%2==0 else .62)); m=(k>L*hollow)&(k<L*.92)&(s<w*(1-k/L)+.3)
        im[m]=(*PAL[pal][3],255); im[m&(s<w*(1-k/L)*.45)]=(*PAL[pal][5],255)
def fire():
    fr=[]
    for f in range(9):
        t=f/8; im=np.zeros((48,48,4),np.uint8); g=1-(1-min(1,t*1.5))**2; z=np.clip(1.25-t*1.25,0,1)
        for lay,(c,k) in enumerate(((1,1.),(2,.84),(3,.62),(4,.4),(5,.2))):
            for i in range(7):
                a=i*math.tau/7-math.pi/2; r=11*g; cx,cy=24+math.cos(a)*r,25+math.sin(a)*r*.9-7*t; R=(8.2 if i%2==0 else 6.8)*z*k
                if R>.7: im[(np.hypot(X-cx,Y-cy)<R)|((abs(X-cx)<R*(1-(cy-Y)/(R*2.1+.1))*.8)&(Y<cy)&(Y>cy-R*2.1))]=(*PAL['fire'][c],255)
        if t>.35: im[np.hypot(X-24,Y-25+7*t)<(t-.35)*20]=0
        flash(im,t,'fire',10); sparks(im,t,'fire',8,8,22,.4,8); fr.append(im)
    sheet('fire',fr)
def frost():
    fr=[]
    for f in range(9):
        t=f/8; im=np.zeros((48,48,4),np.uint8); g=1-(1-min(1,t*2))**2; st=max(0,(t-.5)*2)
        q=np.hypot(X-24,Y-24); a=np.arctan2(Y-24,X-24)
        for i in range(6):
            da=a-i*math.tau/6-math.pi/6; k=q*np.cos(da); s=q*np.sin(da); L=21*g; b0=L*(.12+.75*st); m=(k>b0)&(k<L)&(abs(s)<np.minimum((k-b0)*.55+.5,(L-k)*.55)+.3)&(abs(s)<3.6)
            im[m]=(*PAL['frost'][2],255); im[m&(s<0)]=(*PAL['frost'][4],255); im[m&(abs(s)<.6)]=(*PAL['frost'][5],255)
        if .12<t<.7: ring(im,10*g+5*t,.7,'frost',3)
        flash(im,t,'frost',8); sparks(im,t,'frost',6,8,22,0); fr.append(im)
    sheet('frost',fr)
def venom():
    rs=np.random.RandomState(3); B=[(rs.uniform(-15,15),rs.uniform(-9,10),rs.uniform(3,8),rs.uniform(0,.45)) for _ in range(13)]; fr=[]
    for f in range(9):
        t=f/8; im=np.zeros((48,48,4),np.uint8)
        for x,y,r,s in B:
            u=(t-s)/.5
            if u<=0 or u>1.1: continue
            cx,cy=24+x*(.5+u*.5),27+y-9*u; q=r*min(1,u*1.7); d=np.hypot(X-cx,Y-cy)
            if u<.8:
                im[d<q]=(*PAL['venom'][2],255); im[(d<q)&(X-cx+Y-cy<-q*.3)]=(*PAL['venom'][3],255); im[(d<q)&(d>q-1.2)]=(*PAL['venom'][1],255); im[np.hypot(X-cx+q*.35,Y-cy+q*.35)<q*.24]=(*PAL['venom'][5],255)
            else: [dot(im,cx+math.cos(a)*q*1.3,cy+math.sin(a)*q*1.3,PAL['venom'][3],2) for a in np.arange(0,6.2,1.05)]
        fr.append(im)
    sheet('venom',fr)
def burst(name,pal,n,w,spin,rings):
    fr=[]
    for f in range(9):
        t=f/8; im=np.zeros((48,48,4),np.uint8); g=1-(1-min(1,t*1.8))**2; fade=np.clip(1.35-t*1.3,0,1)
        if t<.9:
            for i in range(rings): ring(im,(13+i*7)*g+3*t,max(.55,1.3*(1-t)),pal,3 if t<.5 else 2)
            star(im,22*g,w*fade+.2,pal,n,-math.pi/2+t*spin,max(0,(t-.45)*1.6))
        flash(im,t,pal,8); sparks(im,t,pal,n,9,22,math.pi/n+t*spin); fr.append(im)
    sheet(name,fr)
def orbs(name,pal,n,turn):
    fr=[]
    for f in range(9):
        t=f/8; im=np.zeros((48,48,4),np.uint8); g=1-(1-t)**2
        for i in range(n):
            for j in range(4):
                u=max(0,t-j*.05); a=i*math.tau/n+u*turn; r=4+17*(1-(1-u)**2); R=(3.4-j*.8)*np.clip(1.5-t*1.35,0,1); q=np.hypot(X-24-math.cos(a)*r,Y-24-math.sin(a)*r)
                if R>.4: m=(q<R)&(im[...,3]==0); im[m]=(*PAL[pal][(4,3,2,1)[j]],255); 
                if j==0 and R>1.2: im[q<R*.5]=(*PAL[pal][5],255)
        if t<.75: ring(im,7+13*g,.65,pal,2)
        flash(im,t,pal,7); fr.append(im)
    sheet(name,fr)
def lightning():
    fr=[]
    for f in range(7):
        rs=np.random.RandomState(40+f//2); im=np.zeros((112,48,4),np.uint8); a=[1,1,.55,1,.75,.4,.15][f]
        def bolt(x,y0,y1,w,dr):
            y=y0
            while y<y1:
                s=rs.randint(4,10); nx=np.clip(x+rs.uniform(-7,7)+(24-x)*(y/y1)*.5*(dr==0)+dr,2,45)
                for yy in range(int(y),int(min(y+s,y1))):
                    xx=x+(nx-x)*(yy-y)/s
                    for ww,c in((w+2,1),(w+1,3),(w,5)):
                        if ww>0: l,r=int(xx-ww/2),int(xx+ww/2)+1; m=im[yy,max(0,l):r]; m[m[:,0]<=PAL['holy'][c][0]]=(*(PAL['frost'][c] if c<5 else PAL['holy'][5]),255)
                x,y=nx,y+s
                if dr==0 and rs.rand()<.35: bolt(x,y,min(y+22,y1),1,rs.choice([-4,4]))
        bolt(rs.uniform(14,34),0,106,3 if a>.7 else 1 if a>.3 else 0,0)
        if a>.5: d=np.hypot(X-24,(Y-24)*2.2)/(20*a); p=paint(np.clip(1-d,0,1),'frost',.2); reg=im[112-34:112-34+34]; q=p[7:41]; m=q[...,3]>0; reg[m]=q[m]
        fr.append(im)
    sheet('lightning',fr,48,112)
def shock():
    fr=[]; n=noise(np.random.RandomState(9),9)
    for f in range(8):
        t=(f+.5)/8; d=np.hypot(X-24,(Y-24)*1.7); R=22*t**.6; h=np.clip(1-abs(d-R)/(4.5*(1-t)+1),0,1)*(1.15-t)+(n-.5)*.5*(d<R+1)*(d>R-6); fr.append(paint(np.clip(h,0,1),'white',.24))
    sheet('shockwave',fr)
def runes():
    fr=[]
    for f in range(8):
        t=f/7; g=min(1,t*2.2); im=np.zeros((48,48,4),np.uint8); d=np.hypot(X-24,Y-24); a=np.arctan2(Y-24,X-24)
        on=(abs(d-21*g)<.8)|(abs(d-16*g)<.6)
        for k in range(2):
            for i in range(3):
                p=[(24+15*g*math.cos(q),24+15*g*math.sin(q)) for q in(t*1.4+k*math.pi+i*math.tau/3,t*1.4+k*math.pi+(i+1)*math.tau/3)]
                (x0,y0),(x1,y1)=p; L=math.hypot(x1-x0,y1-y0)+.01; s=abs((X-x0)*(y1-y0)-(Y-y0)*(x1-x0))/L; u=((X-x0)*(x1-x0)+(Y-y0)*(y1-y0))/L; on|=(s<.6)&(u>0)&(u<L)
        on|=(abs(d-18.5*g)<1.4)&(np.cos(a*12-t*3)>.55); on&=(np.random.RandomState(f).rand(48,48)>max(0,(t-.6)*2))
        im[on]=(*PAL['white'][5],255); fr.append(im)
    sheet('runes',fr)
def impact():
    fr=[]
    for f in range(7):
        t=f/6; im=np.zeros((48,48,4),np.uint8)
        if t<.95: star(im,8+13*(1-(1-t)**2),2.8*(1-t)+.2,'white',6,.3,max(0,t*1.2-.2))
        flash(im,t,'white',6); fr.append(im)
    sheet('impact',fr)
fire(); frost(); venom(); burst('holy','holy',8,2.6,0,1); orbs('magic','white',5,2.4); orbs('arcane','arcane',6,-2.4); burst('legend','white',4,3.4,.5,2); lightning(); shock(); runes(); impact()
# the flame that burns on trees and grass, 20x30 x8
rs=np.random.RandomState(8); fr=[]; yy,xx=np.mgrid[0:30,0:20]; per=[rs.rand(5) for _ in range(3)]
for f in range(8):
    ph=f/8*math.tau; w=9*np.clip((yy-1)/20,0,1)**.8*np.clip((31-yy)/7,0,1)**.4; c=10+np.sin(yy*.42+ph)*2.1*(1-yy/30); lick=1+.3*np.sin(yy*.8+ph*2+xx*.5); h=np.clip(1-abs(xx-c)/(w*lick+.01),0,1)*np.clip(.3+yy/24,0,1); fr.append(paint(h,'fire',.14))
sheet('flame',fr,20,30)
# ground marks
def mark(n,a,b,c,sd,ice=False):
    rs=np.random.RandomState(sd); d=np.hypot(X-24,(Y-24)*1.45)/22; h=1-d+(noise(rs,8)-.5)*.8; im=np.zeros((48,48,4),np.uint8)
    im[h>.18]=(*hx(a),120); im[h>.36]=(*hx(b),165); im[h>.62]=(*hx(c),190)
    s=(rs.rand(48,48)<.05)&(h>.2); im[s]=(*hx('ffffff' if ice else c),220)
    if ice:
        for _ in range(7):
            x,y,t=24.,24.,rs.uniform(0,6.28)
            for k in range(rs.randint(8,19)): t+=rs.uniform(-.3,.3); x+=math.cos(t); y+=math.sin(t)*.7; im[int(y)%48,int(x)%48]=(255,255,255,210)
    Image.fromarray(im).save(f'{OUT}/mark_{n}.png')
mark('scorch','3a2c28','241a1a','120c10',1); mark('ice','a8dcf4','c4ecfc','e4f8ff',2,True); mark('acid','4c7c28','6cac30','a0dc4c',3); mark('holy','a88c48','d8bc68','fff0b0',4)
rs=np.random.RandomState(6); im=np.zeros((48,48,4),np.uint8)
for i in range(9):
    x,y,t=24.,24.,i*.7+rs.uniform(-.2,.2)
    for k in range(rs.randint(11,21)):
        t+=rs.uniform(-.4,.4); x+=math.cos(t); y+=math.sin(t)*.68; X0,Y0=int(x),int(y)
        if 0<X0<47 and 0<Y0<46: im[Y0,X0:X0+(2 if k<9 else 1)]=(30,20,22,215); im[Y0+1,X0]=(190,170,150,110)
Image.fromarray(im).save(f'{OUT}/mark_crack.png')
# sounds
SR=22050
def wav(n,a): a=a/max(1e-6,abs(a).max())*.85; w=wave.open(f'{OUT}/snd_{n}.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((a*32767).astype('<i2').tobytes()); w.close()
def lp(x,k):
    k=np.broadcast_to(k,x.shape); y=np.zeros_like(x); v=0.
    for i in range(len(x)): v+=(x[i]-v)*k[i]; y[i]=v
    return y
T=lambda s:np.arange(int(SR*s))/SR; W=lambda n,s:np.random.RandomState(s).uniform(-1,1,n)
t=T(1.6); n=W(len(t),1); wav('thunder',lp(n,.5*np.exp(-t*9)+.03)*np.exp(-t*2.2)*2+n*np.exp(-t*32)*.9)
t=T(.9); n=W(len(t),2); wav('blaze',lp(n,.05+.3*np.exp(-t*7))*np.exp(-t*3.4)*(1+.5*np.sin(t*70)))
t=T(.7); wav('shatter',sum(np.sin(math.tau*f*t+i)*np.exp(-t*(9+i*2))*(t>i*.022) for i,f in enumerate((2100,2790,3310,4120,1730,5030)))+W(len(t),3)*np.exp(-t*38)*1.5)
t=T(.8); n=W(len(t),4); wav('acid',(n-lp(n,.4))*np.exp(-t*4)*(.6+.4*np.sin(t*190*np.exp(-t)))+np.sin(math.tau*(170+140*np.sin(t*30))*t)*np.exp(-t*7)*.4)
t=T(1.1); wav('holy',sum(np.sin(math.tau*f*t)*np.exp(-t*3.2)*a for f,a in((660,1),(990,.7),(1320,.5),(1980,.3)))*np.minimum(1,t*40))
t=T(1.0); n=W(len(t),6); wav('quake2',lp(n,.06)*np.exp(-t*4)*2+np.sin(math.tau*(62*np.exp(-t*2))*t)*np.exp(-t*4)*.8)
print(len(os.listdir(OUT)))
