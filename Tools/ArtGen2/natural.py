"""Hongos y cristales con el mismo dibujo que los robles y el heroe (2026-12-29, "no se ve natural, no se ve fiel al juego"): grano de 1 pixel, volumen iluminado desde arriba a la izquierda,
cinco tonos que cambian de color hacia la sombra, trazos de textura, contorno oscuro tenido y sombra suave en el suelo. Mismos lienzos y cuadros que pedia BiomeLife."""
import math,os,sys
import numpy as np
from scipy import ndimage as nd
from PIL import Image
OUT=sys.argv[1] if len(sys.argv)>1 else 'G:/ERYNDOR_trabajo/Assets/Game/Resources/Vivos/'
hx=lambda s:tuple(tuple(int(x[i:i+2],16) for i in(0,2,4)) for x in s.split())
# contorno, sombra honda, sombra, base, luz, brillo
SOMB=dict(rojo=hx('2c0f24 6c1c38 a82c3c d84a3c f4804c ffc488'),azul=hx('101c40 1f3a78 2c62ac 3f92d8 74c4f0 c8f0fc'),violeta=hx('26123c 4c2474 7c3ca4 ac5ccc d894ec f8d4fc'),verde=hx('0c2824 185044 24805c 48b46c 90dc80 dcf8b4'))
PIE=hx('30202c 6c5054 a08474 d0b498 ecd8b8 fff4dc'); ROCA=hx('1a1c30 343a54 545e7c 7c88a4 a8b4c8 d4dce4'); HOJA=hx('091b15 14463c 1f7a4c 3cac4c 78d850 c0f070')
CRI=dict(cian=hx('10243c 1c4c84 2c80bc 58b8e8 a4e4fc f0fcff'),violeta=hx('1e1238 402878 6c44b4 9c74e4 ccacfc f8ecff'),rosa=hx('34102c 742458 b43c84 e870ac fcacd0 ffecf4'))
B=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16.-.5
G=1          # tamano del pixel del dibujo: 1 = el mismo pixel que el heroe (2026-12-29: "menos gruesos"); 2 = pixel grande
def limpia(i,m,n=2):
    """ojo de dibujante: ningun pixel suelto. Cada tono se queda con el que manda a su alrededor, asi quedan manchas y no grano"""
    for _ in range(n):
        k=np.stack([nd.uniform_filter(((i==j)&m).astype(float),3,mode='constant') for j in range(5)]); k+=np.stack([(i==j)*.12 for j in range(5)]); i=np.where(m,k.argmax(0),i)
    return i
def suave(a):
    """dobla un dibujo de pixel grande redondeando sus esquinas (Scale2x): mismos colores y mismas manchas, con el pixel del heroe"""
    c=a.astype(np.int64); k=c[...,0]
    for z in range(1,a.shape[2]): k=k*256+c[...,z]
    P=np.pad(k,1,mode='edge'); up,do,le,ri=P[:-2,1:-1],P[2:,1:-1],P[1:-1,:-2],P[1:-1,2:]; ok=(up!=do)&(le!=ri); U,D,L,R=[np.pad(a,((1,1),(1,1),(0,0)),mode='edge')[s] for s in((slice(0,-2),slice(1,-1)),(slice(2,None),slice(1,-1)),(slice(1,-1),slice(0,-2)),(slice(1,-1),slice(2,None)))]
    o=np.repeat(np.repeat(a,2,0),2,1)
    for (y,x,cond,s) in((0,0,ok&(le==up),L),(0,1,ok&(up==ri),R),(1,0,ok&(le==do),L),(1,1,ok&(do==ri),R)): q=o[y::2,x::2]; q[cond]=s[cond]
    return o
def gr(a): return np.repeat(np.repeat(a,G,0),G,1)
class T:
    def __init__(s,w,h,seed=1): s.w,s.h=w,h; h,w=int(h/G),int(w/G); s.c=np.zeros((h,w,4),np.uint8); s.Y,s.X=np.mgrid[0:h,0:w].astype(float); s.X=(s.X+.5)*G; s.Y=(s.Y+.5)*G; r=np.random.RandomState(seed); s.r=r; n=r.rand(h*3,w*3); n=nd.gaussian_filter(n,(.55,1.5)); n=nd.rotate(n,24,reshape=False,mode='wrap')[h:2*h,w:2*w]; s.tex=(n-n.mean())/n.std()
    def pon(s,m,L,ramp,tex=.0,cont=True):
        """m = mascara, L = luz 0..1; tex = fuerza de los trazos"""
        v=L+s.tex*tex*(.25 if G>1 else .45); i=np.clip(np.digitize(v,(.2,.4,.62,.84)),0,4); i=limpia(i,m) if G<2 and tex>0 and m.sum()>40 else i; p=np.array(ramp,np.uint8)
        if cont: b=nd.binary_dilation(m)&~m; s.c[b]=(*ramp[0],255)
        s.c[m]=np.concatenate([p[i[m]+1],np.full((m.sum(),1),255,np.uint8)],1)
    def sombra(s,cx,cy,a,b):
        m=((s.X-cx)/a)**2+((s.Y-cy)/b)**2<1; m&=s.c[...,3]==0; s.c[m]=(8,10,30,70)
    def px(s,x,y,c,a=255):
        x,y=int(x),int(y)
        x,y=int(x/G),int(y/G)
        if 0<=x<s.c.shape[1] and 0<=y<s.c.shape[0]: s.c[y,x]=(*c,a)
def pie(t,cx,y0,y1,w,ramp=PIE,curva=0.):
    k=np.clip((t.Y-y0)/max(1,y1-y0),0,1); an=w*(.82+.12*np.cos(k*3)+.55*np.clip(k-.72,0,1)**1.3*2.2); x=(t.X-cx-curva*np.sin(k*math.pi))/an; m=(abs(x)<1)&(t.Y>=y0)&(t.Y<y1+.8*np.sqrt(np.clip(1-x**2,0,1)))
    L=.66-.5*x-.22*x*x-.42*np.clip(1-(t.Y-y0)/4.5,0,1); f=np.sin(t.X*2.3+np.sin(t.Y*.4)*.8); t.pon(m,L-.08*(f>.6),ramp,.05)
def sombrero(t,cx,cy,a,h,ramp,lum=0.,sem=1,mot=6,cae=.3):
    """cupula con el borde caido, laminas debajo y verrugas claras que siguen la curva"""
    x=(t.X-cx)/a; ax=np.abs(x); borde=cy+cae*a*.42*ax**2.2+np.sin(t.X*.9+sem)*.35; techo=cy-h*np.sqrt(np.clip(1-ax**2.3,0,1))
    lam=(ax<.88)&(t.Y>borde-1.5)&(t.Y<borde+h*.24*np.sqrt(np.clip(1-(ax/.88)**2,0,1))); g=(np.floor((t.X-cx)*(1+.0*ax))%3==0); R2=(ramp[0],ramp[0],ramp[1],PIE[2],PIE[3],PIE[4]); t.pon(lam,np.where(g,.3,.5)-.25*x-.1,R2)
    m=(ax<1)&(t.Y>=techo)&(t.Y<=borde); v=np.clip((borde-t.Y)/np.maximum(1,borde-techo),0,1); nz=np.sqrt(np.clip(1-ax**2,0,1)); L=.18+.62*v**.8-.34*x+.12*nz; L-=.16*np.exp(-((borde-t.Y)/1.6)**2); t.pon(m,L,ramp,.085)
    b=(ax<.9)&(np.abs(t.Y-borde+.6)<.6); t.c[b&(x<.25)]=(*ramp[4],255)
    r=np.random.RandomState(sem*13); pts=[]
    for k in range(mot*8):
        if len(pts)>=mot: break
        u=r.uniform(-.78,.72); vv=r.uniform(.3,.9); px=cx+u*a; bo=cy+cae*a*.42*abs(u)**2.2; te=cy-h*math.sqrt(1-abs(u)**2.3); py=bo-(bo-te)*vv; q=max(1.7 if G>1 else 0,r.uniform(.07,.14)*a)*math.sqrt(1-u*u*.6)
        if all((px-c)**2+((py-d)*1.5)**2>(q+e+1.6)**2 for c,d,e in pts): pts.append((px,py,q))
    for k,(px,py,q) in enumerate(pts):
        z=((t.X-px)/max(1.,q*1.1))**2+((t.Y-py)/max(.8,q*.68))**2; M=(z<1)&m; g=.5+.5*math.sin(lum+k*1.7); t.c[M]=(*ramp[5],255); d=M&~np.roll(M,-1,0); t.c[d]=(*ramp[4 if g>.45 or G>1 else 3],255)
        if g>.8: t.c[M]=(*(255,252,226),255)
def hierba(t,cx,y,n,w,ramp=HOJA,vi=0.):
    for k in range(n):
        x=cx+(k/(max(1,n-1))-.5)*w; h=2+(k*7)%4; lean=((k*5)%3-1)
        for j in range(h): t.px(x+lean*j/3+vi*j/h,y-j,ramp[1+min(3,j+(k%2))])
def seta(w,h,n,ramp,forma,seed):
    o=[]
    for f in range(n):
        t=T(w,h,seed); l=f/n*2*math.pi; q=round(1.4*math.sin(l)); g=h-4
        for (x,alto,a,hh,an,cu,mo) in forma:
            y=g-alto-q*(alto>8); x0=x; x=x+(round(1.3*math.sin(l-1)) if alto>14 else 0); pie(t,x0,y-1,g,an,curva=cu+(x-x0)*.8); sombrero(t,x,y,a,hh,ramp,l+x,seed+int(x),mo)
        xs=[z[0] for z in forma]; hierba(t,np.mean(xs),g+1,7,max(8,(max(xs)-min(xs))+14),vi=math.sin(l)*1.8); t.sombra(np.mean(xs),g+1,min(w/2-1,(max(xs)-min(xs))/2+9),2.8); o.append(t.c)
    return np.concatenate(o,1)
def prisma(t,x,y,alto,an,inc,ramp,gl):
    """un cristal de cuarzo: tres caras, punta afilada y descentrada, vetas y el destello que sube"""
    c,s=math.cos(inc),math.sin(inc); dx,dy=t.X-x,t.Y-y; u=dx*c+dy*s; v=-(-dx*s+dy*c)      # u de lado, v hacia la punta
    hom=alto-an*1.7; e=np.where(v<hom,an*(.86+.14*np.clip(v/max(1,hom),0,1)),an*np.clip((alto-v)/(alto-hom),0,1)); m=(np.abs(u)<e)&(v>=-1.5)&(v<alto)
    p=u/np.maximum(.4,e); cara=np.where(p<-.3,.76,np.where(p<.22,.52,.2)); punta=v>hom; cara=np.where(punta,cara+np.where(p<-.05,.18,-.06),cara); L=cara+.16*(v/alto)-.2*np.clip(1-v/(alto*.28),0,1)
    t.pon(m,L,ramp,.0); a=m&(np.abs(p+.3)<.55/np.maximum(.8,e))&(v>1); t.c[a]=(*ramp[4],255); b=m&(np.abs(v-hom)<.6)&(p<.4); t.c[b]=(*ramp[4],255)
    if gl is not None: z=m&(np.abs(v-gl*alto*1.25-u*.8)<1.4)&(p<.4); t.c[z]=(*ramp[5],255)
def roca(t,x,y,a,b,seed):
    q=((t.X-x)/a)**2+((t.Y-y)/b)**2+.12*np.sin(t.X*1.1+seed)*np.cos(t.Y*1.3+seed); m=(q<1)&(t.Y<=t.h-3); L=.5-.42*(t.X-x)/a-.46*(t.Y-y)/b; t.pon(m,L,ROCA,.1)
def cristal(w,h,n,ramp,forma,rocas,seed):
    o=[]
    for f in range(n):
        t=T(w,h,seed); g=h-4
        for i,(x,alto,an,inc) in enumerate(forma): prisma(t,x,g-1,alto,an,inc,ramp,None if f==0 and i%2 else (f-i*.5)/(n-1) if 0<=(f-i*.5)<=n-1 else None)
        for i,(x,a,b) in enumerate(rocas): roca(t,x,g-b*.35,a,b,i+seed)
        hierba(t,rocas[0][0]-3,g+1,4,8); hierba(t,rocas[-1][0]+2,g+1,4,7); t.sombra(w/2,g+1,w*.42,2.8); o.append(t.c)
    return np.concatenate(o,1)
def raices(w,h,n,c,seed):
    """micelio y veta: hilos finos que se ramifican, apenas mas claros que el suelo, con una luz que corre"""
    r=np.random.RandomState(seed); P=[]
    def rama(x,y,a,l,d):
        for i in range(int(l)):
            x+=math.cos(a); y+=math.sin(a)*.55; a+=r.uniform(-.32,.32); P.append((x,y,d+i))
            if r.rand()<.09 and l>7: rama(x,y,a+r.choice((-1,1))*r.uniform(.5,1.),l*.5,d+i)
    for k in range(5): rama(w/2,h/2,k*2*math.pi/5+r.uniform(-.4,.4),r.uniform(12,19),0)
    o=[]
    for f in range(n):
        t=T(w,h,1)
        for x,y,d in P:
            z=(d-f*22/n)%22; a=int(150*max(.25,1-d/26)); t.px(x,y,c[4] if z<2 else c[3] if z<5 else c[2],min(255,a+(70 if z<3 else 0)))
        o.append(t.c)
    return np.concatenate(o,1)
def flor(w,h,n,c):
    o=[]
    for f in range(n):
        t=T(w,h,4); g=h-3; ab=.75+.25*math.sin(f/n*2*math.pi); cx=w/2; [t.px(cx+math.sin(y*.35)*1.1,g-y,HOJA[2+(y%3==0)]) for y in range(11)]
        for s in(-1,1): [t.px(cx+s*(1+j),g-2-j*.8,HOJA[3 if j<3 else 4]) for j in range(5)]
        for k in range(-2,3): prisma(t,cx+k*.6,g-10,8-abs(k)*.7,1.7,k*.52*ab,c,None)
        t.px(cx,g-11,(255,244,190)); t.px(cx-1,g-11,(255,220,130)); t.sombra(cx,g+.5,6,1.8); o.append(t.c)
    return np.concatenate(o,1)
def flotante(w,h,n,c):
    o=[]
    for f in range(n):
        t=T(w,h,4); cy=h/2
        for d in(1,-1):
            m=(np.abs(t.X-w/2)<5*np.clip(1-(t.Y-cy)*d/(11 if d<0 else 9),0,1))&((t.Y-cy)*d>=0); p=(t.X-w/2)/5; t.pon(m,np.where(p<-.25,.8,np.where(p<.3,.55,.25))-(.12 if d>0 else 0),c,.02,cont=False)
        m=t.c[...,3]>0; b=nd.binary_dilation(m)&~m; t.c[b]=(*c[0],255); z=m&(np.abs(t.Y-(h-f/(n-1)*h)-(t.X-w/2)*.7)<1.2); t.c[z]=(*c[5],255); o.append(t.c)
    return np.concatenate(o,1)
def helecho(w,h,n):
    o=[]
    for f in range(n):
        t=T(w,h,2); g=h-3; v=math.sin(f/n*2*math.pi)*.8
        for k in range(-3,4):
            for j in range(15-abs(k)):
                x=w/2+k*(j**.9)*.33+v*j/14; y=g-j*(1.15-abs(k)*.17)+(max(0,j-9)*abs(k)*.16)
                for s in(-1,1):
                    q=int(3.2*math.sin(min(1,j/12)*math.pi))
                    for e in range(q): t.px(x+s*e,y+e*.6,HOJA[2 if s>0 else 3 if e<2 else 4])
                t.px(x,y,HOJA[1])
        m=t.c[...,3]>0; b=nd.binary_dilation(m)&~m; t.c[b]=(*HOJA[0],255); t.sombra(w/2,g+.5,11,2.2); o.append(t.c)
    return np.concatenate(o,1)
def pedo(w,h,n):
    R=hx('342418 6c4c34 a07c50 ccac74 ecd8a0 fff8d4'); o=[]
    for f in range(n):
        t=T(w,h,6); g=h-4
        for x,a in((w/2-4,4.2),(w/2+4.5,3.4),(w/2+.5,5.6)):
            b=a*(.92+.05*math.sin(f/n*2*math.pi)); y=g-b+1; q=((t.X-x)/a)**2+((t.Y-y)/b)**2; t.pon(q<1,.55-.36*(t.X-x)/a-.34*(t.Y-y)/b,R,.13); t.px(x,y-b+1.5,R[1]); t.px(x-1,y-b+1.5,R[1])
        hierba(t,w/2,g+1,5,14); t.sombra(w/2,g+1,10,2.2); o.append(t.c)
    return np.concatenate(o,1)
def talla(n): i=Image.open('G:/ERYNDOR_trabajo/Assets/Game/Resources/Vivos/'+n+'.png'); return i.size
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); N=6; sal={}
    GR={'rojo':[(37,16,10,7,2.6,.8,3),(24,33,19,15,4.6,-1.4,8)],'azul':[(41,19,10,7,2.4,1,3),(15,14,8.5,6,2.2,-.6,3),(28,35,16,17,4.2,1.2,7)],'violeta':[(16,17,10,8,2.6,-.8,3),(33,34,18,13,4.4,1.5,7)]}
    for c in('rojo','azul','violeta','verde'):
        r=SOMB[c]; H=lambda n:talla(n)[1]
        if c in GR: h=H('seta_grande_'+c); k=min(1,(h-7)/50); sal['seta_grande_'+c]=seta(56,h,N,r,[(x,al*k,a,hh*k,an,cu,mo) for x,al,a,hh,an,cu,mo in GR[c]],3)
        h=H('seta_media_'+c); k=min(1,(h-7)/27); sal['seta_media_'+c]=seta(32,h,N,r,[(22,9*k,6.5,5*k,1.8,.4,2),(13,17*k,9.5,8*k,2.4,-.7,5)] if c in('rojo','verde') else [(9,9*k,6,5*k,1.7,-.4,2),(19,17*k,9.5,9*k,2.3,.7,4)],5)
        h=H('seta_chica_'+c); k=min(1,(h-6)/14); sal['seta_chica_'+c]=seta(24,h,N,r,[(16,5*k,4,3.4*k,1.2,0,1),(9,8*k,5.4,5*k,1.4,0,2)],7)
    for c,r in CRI.items():
        h=talla('cristal_grande_'+c)[1]; k=min(1,(h-6)/54); F=[(28,40,4.6,-.42),(34,34,4,.5),(20,26,3.6,-.75),(38,22,3.2,.85),(29,52,6,.06),(23,30,3.6,-.2),(35,24,3.4,.24)]; F=F if c!='violeta' else [(56-x,a,w,-i+.05) for x,a,w,i in F]; sal['cristal_grande_'+c]=cristal(56,h,N,r,[(x,a*k,w*k**.5,i) for x,a,w,i in F],[(15,6,4),(41,7,4.4),(28,8,3.6)],3)
        h=talla('cristal_medio_'+c)[1]; k=min(1,(h-5)/28); sal['cristal_medio_'+c]=cristal(32,h,N,r,[(x,a*k,w,i) for x,a,w,i in((12,17,2.4,-.6),(20,19,2.6,.45),(16,27,3.4,-.06),(19,12,2,.9))],[(9,4,2.8),(22,4.6,3),(15,4,2.4)],5)
        h=talla('cristal_chico_'+c)[1]; k=min(1,(h-4)/17); sal['cristal_chico_'+c]=cristal(24,h,N,r,[(x,a*k,w,i) for x,a,w,i in((9,10,1.8,-.5),(14,11,1.8,.42),(12,16,2.3,.04))],[(7,3,2),(16,3.4,2.2)],7)
    for n,c,s in(('micelio',SOMB['azul'],4),('veta',CRI['cian'],9)): w,h=talla(n); sal[n]=raices(48,h,w//48,c,s)
    w,h=talla('flor'); sal['flor']=flor(24,h,w//24,CRI['rosa']); w,h=talla('flotante'); sal['flotante']=flotante(24,h,w//24,CRI['cian']); w,h=talla('helecho'); sal['helecho']=helecho(32,h,w//32); w,h=talla('pedo'); sal['pedo']=pedo(24,h,w//24)
    for n,a in sal.items():
        a=gr(a); assert (a.shape[1],a.shape[0])==talla(n),(n,a.shape,talla(n)); Image.fromarray(a).save(OUT+n+'.png',optimize=True)
