"""Free building, crops and wild plants (v2.0) -> Assets/Game/Resources/Homestead"""
import os, shutil, glob, numpy as np
from PIL import Image
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'../../Assets/Game/Resources/Homestead'); os.makedirs(OUT,exist_ok=True)
def hx(h): return tuple(int(h[i:i+2],16) for i in (0,2,4))
def R(h):
    c=np.array(hx(h),float); d=np.array((30,18,58.)); w=np.array((255,236,190.)); return [tuple((c*a+(d if a<1 and i<2 else w)*(1-a)).astype(int)) for i,a in enumerate((.42,.7,1,.78,.5))]
WOOD={'roble':'8f6238','pino':'b8814a','palma':'c8a870','cerezo':'96484c','oscura':'55466c'}
OL=(26,16,34)
class C:
    def __init__(s,w,h): s.w,s.h=w,h; s.a=np.zeros((h,w,4),np.uint8)
    def r(s,x0,y0,x1,y1,c): s.a[max(0,y0):max(0,y1),max(0,x0):max(0,x1)]=(*c,255)
    def p(s,x,y,c):
        if 0<=x<s.w and 0<=y<s.h: s.a[y,x]=(*c,255)
    def outline(s):
        m=s.a[...,3]>0; q=np.pad(m,1); o=(q[:-2,1:-1]|q[2:,1:-1]|q[1:-1,:-2]|q[1:-1,2:])&~m; s.a[o]=(*OL,255)
    def save(s,n): Image.fromarray(s.a).save(f'{OUT}/{n}.png')
def planks(c,x0,y0,x1,y1,r,ph,rs,vert=False,off=5):
    """rows of boards with grain, a lit top edge and a dark seam"""
    k=0
    for y in range(y0,y1,ph):
        c.r(x0,y,x1,min(y+ph,y1),r[2]); c.r(x0,y,x1,min(y+1,y1),r[3]); c.r(x0,min(y+ph-1,y1),x1,min(y+ph,y1),r[0])
        j=x0+(k*off*2+7)%(max(8,x1-x0)); 
        for yy in range(y,min(y+ph-1,y1)): c.p(j,yy,r[0]) if j<x1 else None
        for _ in range((x1-x0)//5):
            gx=rs.randint(x0,max(x0+1,x1-4)); gy=rs.randint(y+1,max(y+2,y+ph-1)); 
            if gy<y1: c.r(gx,gy,min(gx+rs.randint(2,5),x1),gy+1,r[1])
        k+=1
STONE=R('8c8f9c')
def stones(c,x0,y0,x1,y1,r,rs,bw=8,bh=6):
    c.r(x0,y0,x1,y1,r[0])
    for k,y in enumerate(range(y0,y1,bh)):
        for x in range(x0-(k%2)*bw//2,x1,bw):
            a,b=max(x,x0),min(x+bw-1,x1); e=min(y+bh-1,y1)
            if a>=b: continue
            c.r(a,y,b,e,r[2] if rs.rand()<.7 else r[1]); c.r(a,y,b,y+1,r[3]); 
            if rs.rand()<.4: c.p(rs.randint(a,b),min(y+2,e-1),r[4])
def wall(n,r,stone=False,window=False,door=None):
    rs=np.random.RandomState(len(n)*7); W=32 if door is not None else 16; H=44; c=C(W,H)
    body=(lambda x0,y0,x1,y1:stones(c,x0,y0,x1,y1,r,rs)) if stone else (lambda x0,y0,x1,y1:planks(c,x0,y0,x1,y1,r,6,rs))
    c.r(0,0,W,12,r[3]); c.r(0,0,W,1,r[4]); c.r(0,10,W,12,r[1])         # the top, seen from above
    for x in range(3,W,7): c.r(x,2,x+3,3,r[2])
    c.r(0,12,W,13,r[0]); body(0,13,W,H); c.r(0,H-3,W,H,r[1]); c.r(0,H-1,W,H,r[0])
    if window:
        c.r(2,19,14,33,r[0]); c.r(3,20,13,32,(255,214,120)); c.r(3,20,13,24,(255,236,176)); c.r(7,20,9,32,r[1]); c.r(3,25,13,27,r[1]); c.r(1,33,15,35,r[3])
        for x,cc in((3,(216,64,80)),(6,(250,200,80)),(9,(216,64,80)),(12,(240,240,255))): c.p(x,32,cc); c.p(x,33,(80,150,70))
    if door is not None:
        c.r(6,15,26,H,r[0]); d=R('6e4426')
        if door: c.a[17:H,8:24]=(18,12,26,255); c.r(8,17,11,H,d[1])      # open
        else:
            for x in range(8,24,4): c.r(x,17,x+4,H,d[2]); c.r(x,17,x+1,H,d[3]); c.r(x+3,17,x+4,H,d[0])
            for y in (21,36): c.r(8,y,24,y+2,(90,94,110)); c.p(10,y,(180,186,200)); c.p(21,y,(180,186,200))
            c.r(20,29,22,31,(240,200,90))
    c.a[:,0]=(*OL,255) if False else c.a[:,0]; c.save(n)
def floor(n,r,stone=False):
    rs=np.random.RandomState(len(n)); c=C(32,32)
    if stone: stones(c,0,0,32,32,r,rs,11,8)
    else: planks(c,0,0,32,32,r,8,rs,off=9)
    a=c.a.astype(float); a[...,:3]*=.86; c.a=a.astype(np.uint8); c.save(n)
def roof(n,r):
    rs=np.random.RandomState(3); c=C(32,32); c.r(0,0,32,32,r[1])
    for k,y in enumerate(range(0,32,8)):
        for x in range(-4*(k%2),32,8):
            c.r(max(0,x),y,min(32,x+7),y+7,r[2] if rs.rand()<.65 else r[1]); c.r(max(0,x),y,min(32,x+7),y+1,r[3]); c.r(max(0,x),y+6,min(32,x+7),y+8,r[0])
    c.save(n)
for w,h in WOOD.items(): r=R(h); wall('pared_'+w,r); wall('ventana_'+w,r,window=True); floor('suelo_'+w,r)
wall('pared_piedra',STONE,True); wall('ventana_piedra',STONE,True,True); floor('suelo_piedra',STONE,True)
wall('puerta',R(WOOD['roble']),door=False); wall('puerta_abierta',R(WOOD['roble']),door=True)
roof('tejado_rojo',R('b04a3a')); roof('tejado_azul',R('40609c')); roof('tejado_paja',R('d0a850'))
def rug(n,a,b):
    A,B=R(a),R(b); c=C(48,32); c.r(1,1,47,31,A[2]); c.r(3,3,45,29,B[2]); c.r(5,5,43,27,A[2])
    for x in range(48):
        for y in range(32):
            d=abs(x-24)/16+abs(y-16)/9
            if d<1: c.p(x,y,B[2] if d>.72 else A[3] if d>.4 else B[3])
    for y in range(2,31,2): c.p(0,y,B[4]); c.p(47,y,B[4])
    c.save(n)
rug('alfombra_roja','a83038','e8b850'); rug('alfombra_azul','2e4c94','b8d4f0')
soil=R('5e3c28')
def dirt(c,x0,y0,x1,y1):
    c.r(x0,y0,x1,y1,soil[1])
    for y in range(y0+1,y1,4): c.r(x0+1,y,x1-1,y+2,soil[2]); c.r(x0+1,y,x1-1,y+1,soil[3])
c=C(24,16); dirt(c,1,1,23,15); c.outline(); c.save('huerto')
G=R('4e9c40'); 
CROPS={'trigo':'f0c848','zanahoria':'f08030','tomate':'e43c30','calabaza':'e88428','maiz':'f8dc50'}
for n,h in CROPS.items():                                              # 4 stages, 24x32, standing on the plot
    f=R(h); rs=np.random.RandomState(5); sheet=C(96,32)
    for st in range(4):
        c=C(24,32); hgt=[3,8,14,20 if n in('trigo','maiz') else 13][st]
        for px in ((5,12,19) if n!='calabaza' else (12,)):
            base=29
            if n in('trigo','maiz'):
                col=f if (n=='trigo' and st==3) else G
                c.r(px,base-hgt,px+1,base,col[1]); c.r(px+1,base-hgt,px+2,base,col[3])
                for y in range(base-hgt+3,base-1,4): c.r(px-2,y,px,y+1,col[2]); c.r(px+2,y+2,px+4,y+3,col[3])
                if st==3:
                    if n=='trigo': [ (c.r(px-1,base-hgt-4+k*2,px+3,base-hgt-3+k*2,f[3]),c.r(px,base-hgt-3+k*2,px+2,base-hgt-2+k*2,f[2])) for k in range(4)]
                    else: c.r(px+1,base-14,px+4,base-7,f[2]); c.r(px+1,base-14,px+3,base-8,f[3]); c.r(px+3,base-9,px+5,base-5,G[2])
            elif n=='calabaza':
                w=[3,6,9,10][st]; 
                for k in range(-w,w+1,3): c.r(px+k-1,base-3-(abs(k)*7+st)%4-st,px+k+2,base-(abs(k)%3),G[2+(k%2)])
                if st==3:
                    for ox in(-6,4): c.r(px+ox-4,base-8,px+ox+5,base,f[2]); c.r(px+ox-3,base-9,px+ox+4,base-8,f[3]); c.r(px+ox-4,base-8,px+ox-2,base-2,f[3]); c.r(px+ox+1,base-8,px+ox+2,base,f[1]); c.r(px+ox,base-11,px+ox+1,base-9,G[1])
            else:
                for k in range(-3,4): 
                    if abs(k)<=st+1: c.r(px+k,base-hgt+abs(k)*(1 if n=='tomate' else 2),px+k+1,base-(2 if abs(k)>1 else 0),G[2 if k%2 else 3] if k<2 else G[1])
                if st==3:
                    if n=='tomate': 
                        for ox,oy in((-3,5),(1,8),(0,2)): c.r(px+ox,base-hgt+oy,px+ox+3,base-hgt+oy+3,f[2]); c.p(px+ox,base-hgt+oy,f[4])
                    else: c.r(px-1,base-2,px+2,base+1,f[2]); c.p(px-1,base-2,f[4])
        c.outline(); sheet.a[:,st*24:st*24+24]=c.a
    sheet.save(f'cultivo_{n}_anim_24x32')
# wild plants
def blob(c,cx,cy,rx,ry,r,rs,rough=.25):
    for y in range(int(cy-ry),int(cy+ry)+1):
        for x in range(int(cx-rx),int(cx+rx)+1):
            d=((x-cx)/rx)**2+((y-cy)/ry)**2+rs.uniform(-rough,rough)*.5
            if d<1: l=-((x-cx)/rx*.5+(y-cy)/ry*.9)+rs.uniform(-.25,.25); c.p(x,y,r[int(np.clip(round(l*1.6+2),0,4))])
def plant(n,w,h,fn):
    c=C(w,h); fn(c,np.random.RandomState(sum(map(ord,n)))); c.outline(); c.save('planta_'+n)
def bush(dot): 
    def f(c,rs):
        blob(c,9,15,8,7,G,rs); blob(c,18,14,9,8,G,rs); blob(c,14,9,8,7,G,rs)
        for _ in range(11):
            x,y=rs.randint(3,25),rs.randint(4,20)
            if c.a[y,x,3] and c.a[y+1,x+1,3]: r=R(dot); c.r(x,y,x+2,y+2,r[2]); c.p(x,y,r[4])
    return f
plant('bayas',28,24,bush('8a48cc')); plant('frambuesa',28,24,bush('e43c50')); plant('rosal',28,24,bush('f8a0c0'))
def flowers(h,k,tall):
    def f(c,rs):
        r=R(h)
        for i in range(k):
            x=3+i*(c.w-6)//max(1,k-1); t=c.h-tall-rs.randint(0,4)+4; c.r(x,t,x+1,c.h-1,G[1]); c.r(x-2,c.h-6,x,c.h-4,G[2]); c.r(x+1,c.h-8,x+3,c.h-6,G[3])
            if tall>14: blob(c,x,t,3.4,3.4,r,rs,0); c.r(x-1,t-1,x+1,t+1,R('6a4020')[2])
            else: [c.r(x-1+(j%2),t+j*2-3,x+1+(j%2),t+j*2-2,r[2+(j%3)]) for j in range(5)]
    return f
plant('girasol',24,30,flowers('f8c830',3,22)); plant('lavanda',22,20,flowers('9a70e0',6,12)); plant('amapola',22,20,flowers('e84038',4,15))
def fern(c,rs):
    for a in np.linspace(-2.8,-.35,8):
        for t in range(13):
            x=14+np.cos(a)*t*1.0; y=20+np.sin(a)*t*1.25+(t*t)*.045; c.p(int(x),int(y),G[1]); 
            if t%2 and t<12: c.p(int(x)-1,int(y)+1,G[3]); c.p(int(x)+1,int(y)+1,G[2]); c.p(int(x)+1,int(y),G[3])
plant('helecho',28,24,fern)
def cactus(c,rs):
    r=R('4c9468'); 
    for x0,x1,y0,y1 in((8,15,4,29),(2,6,11,19),(2,10,17,20),(17,21,8,17),(13,21,14,18)): c.r(x0,y0,x1,y1,r[2]); c.r(x0,y0,x0+1,y1,r[3]); c.r(x1-2,y0,x1,y1,r[1])
    [c.p(rs.randint(9,14),rs.randint(6,28),r[4]) for _ in range(9)]; f=R('f060a0'); c.r(9,1,14,4,f[2]); c.p(11,1,f[4]); c.r(18,6,20,8,f[2])
plant('cactus',24,30,cactus)
def bigm(c,rs):
    r=R('5a78e8'); b=R('e8dcc8'); c.r(11,14,17,31,b[2]); c.r(11,14,13,31,b[3]); c.r(15,14,17,31,b[1]); blob(c,14,10,12,8,r,rs,0); c.a[15:20,1:11]=0; c.a[15:20,17:28]=0; c.r(3,14,25,15,b[1])
    for x,y in((8,7),(15,5),(19,10),(12,11)): c.r(x,y,x+2,y+2,(190,240,255))
plant('seta_gigante',28,33,bigm)
def frost(c,rs):
    r=R('a8dcf4')
    for x,h_ in((4,9),(8,17),(13,22),(18,14),(22,8)):
        for y in range(h_): w=max(0,2-y*3//h_); c.r(x-w,24-y,x+w+1,25-y,r[2]); c.p(x-w,24-y,r[4]); c.p(x+w,24-y,r[1])
plant('escarcha',26,26,frost)
def thorn(c,rs):
    r=R('6a4478')
    for a in np.linspace(-2.9,-.25,7):
        x,y=13.,22.
        for t in range(15): a+=rs.uniform(-.25,.25); x+=np.cos(a); y+=np.sin(a); c.r(int(x),int(y),int(x)+2,int(y)+1,r[2+t%2]); (t%4==2) and c.p(int(x),int(y)-1,R('e04070')[3])
plant('espino',28,25,thorn)
SRC=os.path.join(HERE,'../../Assets/Art/World/Interiors/Furniture')
for f in glob.glob(SRC+'/*.png'):
    n=os.path.basename(f); 
    if any(k in n for k in('window','altar','anvil','forge')): continue
    shutil.copy(f,f'{OUT}/mueble_{n}')
print(len(glob.glob(OUT+'/*.png')))
c=C(34,34); w=R('8f6238')
c.r(4,6,8,34,w[1]); c.r(4,6,5,34,w[3]); c.r(26,6,30,34,w[1]); c.r(26,6,27,34,w[3]); planks(c,2,8,32,26,w,6,np.random.RandomState(4)); c.r(0,3,34,8,R('b04a3a')[2]); c.r(0,3,34,4,R('b04a3a')[4]); c.r(0,7,34,8,R('b04a3a')[0])
for x,y,ww,h in((5,10,8,9),(15,11,7,10),(24,10,6,7),(7,20,6,5)): p=R('e8dcb8'); c.r(x,y,x+ww,y+h,p[2]); c.r(x,y,x+ww,y+1,p[4]); [c.r(x+1,k,x+ww-2,k+1,(120,90,70)) for k in range(y+3,y+h-1,2)]; c.p(x+ww//2,y,(216,60,60))
c.outline(); c.save('tablon')
c=C(9,10); c.r(3,1,6,5,(240,240,248)); c.r(2,4,7,8,(222,60,52)); c.r(2,4,4,6,(255,150,130)); c.outline(); c.save('corcho')
