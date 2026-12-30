"""Las piezas con las que se juega en los dos biomas (2026-12-29): seta trampolin, setas que revientan, verja de raices que abre de noche, seta lunar,
cristales que guian la luz, y espejos. Mismos pinceles que natural.py. Salida: Resources/Juego (o la carpeta del argumento 1)."""
import sys,os,math
DEST=sys.argv[1] if len(sys.argv)>1 else 'G:/ERYNDOR_trabajo/Assets/Game/Resources/Juego/'; sys.argv=sys.argv[:1]
import numpy as np
from PIL import Image
from scipy import ndimage as nd
import natural
from natural import *
S={}
ORO=hx('2c1810 6c3818 b0682c e4a444 fcd878 fff8d0'); HUE=hx('241c34 4c4468 847ca0 bcb4d0 e4e0f0 ffffff')
def tira(f): return np.concatenate(f,1)
# trampolin: 0-1 reposo, 2 hundida, 3 estirada
o=[]
for a,hh,cy in((13.5,8,17),(13.5,9,16.5),(15,4.5,21),(11.5,12,14)):
    t=T(34,30,3); g=26; pie(t,17,cy-1,g,4.6); sombrero(t,17,cy,a,hh,SOMB['rosa'] if 'rosa' in SOMB else SOMB['rojo'],2.,5,0,.22)
    # aros claros en la copa: "aqui se salta"
    for q in(.36,.7):
        e=((t.X-17)/(a*q))**2+((t.Y-(cy-hh*.62))/(hh*.42*q))**2; m=(np.abs(e-1)<.3/q)&(t.c[...,3]>0)&(t.Y<cy-1); t.c[m]=(*(255,240,200),255)
    hierba(t,17,g+1,8,22); t.sombra(17,g+1,13,2.6); o.append(t.c)
S['trampolin']=tira(o)
# setas que revientan: hinchadas, con manchas que laten
for n,r in(('veneno',SOMB['verde']),('sueno',SOMB['violeta'])):
    o=[]
    for f in range(4):
        t=T(26,28,5); g=24; k=1+.07*math.sin(f/4*2*math.pi); R=8.2*k; cy=g-3-R; pie(t,13,g-7,g,3.2)
        q=((t.X-13)/R)**2+((t.Y-cy)/(R*.95))**2; t.pon(q<1,.56-.34*(t.X-13)/R-.36*(t.Y-cy)/R,r,.06)
        for x,y,z in((-3.5,-2.5,2.1),(2.6,-4.2,1.5),(3.6,1.4,2.),(-1.,2.8,1.6),(-5.6,1.8,1.1)):
            m=((t.X-13-x*k)/z)**2+((t.Y-cy-y*k)/z)**2<1; t.c[m]=(*ORO[4 if f%4<2 else 5],255); d=m&~np.roll(m,-1,0); t.c[d]=(*ORO[3],255)
        t.px(13,cy-R-1,r[0]); hierba(t,13,g+1,5,14); t.sombra(13,g+1,9,2.2); o.append(t.c)
    S['bomba_'+n]=tira(o)
# nube: manchas redondas que crecen y se deshacen
for n,r in(('veneno',SOMB['verde']),('sueno',SOMB['violeta'])):
    o=[]; rr=np.random.RandomState(4); P=[(rr.uniform(-15,15),rr.uniform(-8,8),rr.uniform(5,9)) for _ in range(12)]
    for f in range(6):
        t=T(56,44,2); L=np.full(t.X.shape,-1.); k=(.55,.85,1,1.04,1.06,1.08)[f]; z=(1,1,1,.86,.62,.36)[f]
        for x,y,q in P:
            d=((t.X-28-x*k)/(q*z))**2+((t.Y-24-y*k+f)/(q*z*.85))**2; l=.62-.3*(t.X-28-x*k)/(q*z)-.36*(t.Y-24-y*k+f)/(q*z); L=np.where((d<1)&(l>L),l,L)
        m=L>-1; t.pon(m,np.clip(L,.0,.8),r,.0,cont=False); t.c[m,3]=(215,205,190,160,120,70)[f]; o.append(t.c)
    S['nube_'+n]=tira(o)
# verja de raices: 0 cerrada ... 4 abierta
o=[]; MAD=hx('1c1428 3c2c44 64486c 94748c c4a4ac ecd4cc')
for f in range(5):
    t=T(40,40,6); g=36; ab=f/4
    for j,(x0,s) in enumerate(((4,1),(11,1),(17,1),(36,-1),(29,-1),(23,-1))):
        for i in range(60):
            v=i/59; x=x0+math.sin(v*3.4+j*1.7)*2.6-s*ab*(3+9*v)*(1 if abs(x0-20)<12 else .4); y=g-v*(31-j%3*3)*(1-.72*ab*(1 if abs(x0-20)<12 else .55)); w=2.3*(1-v*.6); m=((t.X-x)/w)**2+((t.Y-y)/w)**2<1; n=m&(t.c[...,3]==0)
            t.c[m]=(*MAD[2],255); t.c[m&(t.X<x-.2)]=(*MAD[3],255); t.c[m&(t.X<x-w*.55)&(i%7<5)]=(*MAD[4],255); t.c[m&(t.X>x+w*.45)]=(*MAD[1],255)
    m=t.c[...,3]>0; b=nd.binary_dilation(m)&~m; t.c[b]=(*MAD[0],255)
    for x,y in((8,20),(13,11),(31,14),(27,24),(18,17),(24,8)): X=x-(1 if x<20 else -1)*ab*8; q=((t.X-X)/2.3)**2+((t.Y-y)/1.6)**2<1; t.c[q&m]=(*SOMB['azul'][3+(f>0)+(f>2)],255)
    t.sombra(20,g+1,17,2.4); o.append(t.c)
S['raices']=tira(o)
# prisma guia: pedestal de roca y un cristal tumbado que apunta (0 derecha, 1 arriba, 2 izquierda, 3 abajo; +4 encendido)
def pedestal(t,cx,g):
    roca(t,cx-4,g-3,5,4,1); roca(t,cx+4,g-3,5,4,4); roca(t,cx,g-5,6.5,5,2)
o=[]
for luz in(0,1):
    r=CRI['cian'] if not luz else (CRI['cian'][1],CRI['cian'][3],CRI['cian'][4],CRI['cian'][5],(255,255,255),(255,255,255))
    for d,(dx,dy,inc) in enumerate(((1,0,math.pi/2),(0,-1,0),(-1,0,-math.pi/2),(0,1,math.pi))):
        t=T(30,34,3); g=30; pedestal(t,15,g); prisma(t,15-dx*9,13-dy*9,19,4.2,inc,r,None)
        x,y=15+dx*12,13+dy*12
        for k in range(3): t.px(x-dx*k+dy*k,y-dy*k+dx*k,ORO[4]); t.px(x-dx*k-dy*k,y-dy*k-dx*k,ORO[4])
        hierba(t,15,g+1,5,18); t.sombra(15,g+1,11,2.4); o.append(t.c)
S['prisma']=tira(o)
# emisor (sol) y receptor (dormido, despierto)
o=[]
for f in range(4):
    t=T(30,38,3); g=34; pedestal(t,15,g); [prisma(t,15+x,g-7,a,w,i,CRI['violeta'],None) for x,a,w,i in((-4,13,2.4,-.5),(4,13,2.4,.5))]; R=6.2+.5*math.sin(f/4*6.28); q=((t.X-15)/R)**2+((t.Y-15)/R)**2; t.pon(q<1,.75-.3*(t.X-15)/R-.3*(t.Y-15)/R,ORO,.0)
    for k in range(8): a=k*math.pi/4+f*.2; [t.px(15+math.cos(a)*(8.2+j),15+math.sin(a)*(8.2+j),ORO[4]) for j in range(1+(k+f)%2)]
    hierba(t,15,g+1,5,18); t.sombra(15,g+1,11,2.4); o.append(t.c)
S['emisor']=tira(o)
o=[]
for f in range(2):
    t=T(30,38,3); g=34; pedestal(t,15,g); r=HUE if not f else ORO; [prisma(t,15+x,g-7,a,w,i,r,None) for x,a,w,i in((-5,15,2.4,-.42),(5,15,2.4,.42),(0,24,4,0))]; hierba(t,15,g+1,5,18); t.sombra(15,g+1,11,2.4); o.append(t.c)
S['receptor']=tira(o)
# urna: cristales que encierran el cofre; 0 cerrada, 1 rota
o=[]
for f in range(2):
    t=T(40,40,3); g=36
    for x,a,w,i in(((6,24,4,-.12),(34,24,4,.12),(12,31,4.4,-.05),(28,31,4.4,.05),(20,26,4.6,0)) if not f else ((6,7,3,-.4),(34,6,3,.4),(12,4,2.6,-.2),(28,5,2.6,.3))): prisma(t,x,g-1,a,w,i,CRI['violeta'],None)
    if not f: t.c[t.c[...,3]>0,3]=235
    t.sombra(20,g+1,17,2.4); o.append(t.c)
S['urna']=tira(o)
# espejo: una lamina de cristal pulido en su marco; 0-3 un brillo la cruza, 4 encendida
o=[]
for f in range(5):
    t=T(28,40,3); g=36; pedestal(t,14,g); q=np.abs(t.X-14)/8.6+np.clip(np.abs(t.Y-17)-7,0,99)/8.6; m=q<1; t.pon(m,np.where(q>.74,np.where(t.X<14,.7,.3),np.where((t.X-14)*.9+(t.Y-17)<-3,.72,np.where((t.X-14)*.9+(t.Y-17)<5,.5,.3))),CRI['rosa'] if f<4 else ORO,.0)
    b=m&(np.abs(q-.74)<.07); t.c[b]=(*CRI['rosa'][1 if f<4 else 2],255)
    if f<4: z=m&(q<.68)&(np.abs((t.X-14)*.9+(t.Y-17)-(-16+f*11))<1.5); t.c[z]=(255,255,255,255)
    hierba(t,14,g+1,5,16); t.sombra(14,g+1,10,2.4); o.append(t.c)
S['espejo']=tira(o)
# la misma piedra morada del Coloso de Cristal que despierta
# seta lunar: la setita con patas, de noche, con luz propia
a=np.array(Image.open('G:/ERYNDOR_trabajo/Assets/Game/Resources/Vivos/seta_viva.png').convert('RGBA')); L=(a[...,:3]*(.3,.59,.11)).sum(2)/255; hi=np.max(a[...,:3],2).astype(int)-np.min(a[...,:3],2); rampa=np.array(hx('141c44 2c4c94 4c94dc 8cd8fc ccf8ff ffffff'),np.uint8); m=(a[...,3]>0)&(hi>70); b=a.copy(); b[m,:3]=rampa[np.clip((L[m]*6.2).astype(int),0,5)]; S['seta_lunar']=b
os.makedirs(DEST,exist_ok=True)
for n,a in S.items(): Image.fromarray(a).save(DEST+n+'.png',optimize=True); print(n,a.shape[1],a.shape[0])
