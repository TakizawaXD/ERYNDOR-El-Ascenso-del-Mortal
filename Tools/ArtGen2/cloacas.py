"""Las alcantarillas (2026-12-29): suelo, muro, liquido y cosas de cada variante, con el grano y el volumen de los robles y el heroe (motor de natural.py). Todo dibujado aqui.
Variantes: verde (veneno), azul (cisterna limpia), lava (fundicion), roca (agua sucia)."""
import math,os,sys
import numpy as np
from scipy import ndimage as nd
from PIL import Image
import natural
from natural import T,hx,hierba,SOMB,PIE,gr,suave
R=(sys.argv[1] if len(sys.argv)>1 and __name__=='__main__' else 'G:/ERYNDOR_trabajo/Assets/Game/Resources/')+'Cloaca/'
V=dict(
 verde=dict(s=hx('1a2226 2e3a3c 46544e 5e6e60 7c8c74 a0ac8c'),m=hx('15161f 262a38 3c4256 565e74 7a8498 a4b0bc'),q=hx('0c2c1c 14502c 24803a 4cb83c 9ce848 ecffa0'),mu=hx('10261c 1e4428 34682e 5c943c 94c458 d0ec88'),f=hx('143018 2c7a2c 58b838 a0e850 e0fc90 fcffe0')),
 azul=dict(s=hx('1a2436 2c3c54 445a78 5e789a 82a0bc b0cce0'),m=hx('141c30 263450 3c5074 58729a 80a0c0 b4d4e8'),q=hx('0c2444 14406c 1f6498 3490c4 74c8e8 dcf8ff'),mu=hx('0c2c30 16484c 287066 489c80 80cca0 c8f4cc'),f=hx('10245c 2050b0 3c90e8 80d0fc c8f4ff ffffff')),
 lava=dict(s=hx('18121c 2c222e 443640 5e4c54 806a6c a88e84'),m=hx('140e18 281c28 423040 60485a 866878 b0909c'),q=hx('6c1814 a82c14 dc5414 f88c24 ffc850 fff8c0'),mu=hx('2c1014 501c18 84301c b8501c e88c30 ffd070'),f=hx('5c1810 b8341c f06c20 fcac38 ffe078 fffbe0')),
 roca=dict(s=hx('2a2434 4a4050 74645f 9c8672 c2ab88 e8d8b0'),m=hx('221c2e 3c3246 5e4f58 86705f b0966f dcc698'),q=hx('1e1c20 38322a 554a34 766642 a08c5c dccf9c'),mu=hx('1c2a24 2c4634 487044 749c54 a8c870 e0f0a8'),f=hx('5c1810 b8341c f06c20 fcac38 ffe078 fffbe0')))
METAL=hx('12141e 2a303e 464e62 6a7488 98a4b4 d8e0e4'); OXI=hx('1c1014 3c2420 643c2c 8c5c38 bc8850 e4bc80'); MAD=hx('1e1210 40281c 684028 90603a b88450 dcb078')
def ruido(h,w,s,seed,k=1):
    n=nd.gaussian_filter(np.random.RandomState(seed).rand(h,w),s,mode='wrap'); return (n-n.mean())/n.std()*k
def tono(L,ramp): p=np.array(ramp,np.uint8); i=np.clip(np.digitize(L,(.2,.4,.62,.84)),0,4); return np.dstack([p[i+1],np.full(L.shape,255,np.uint8)])
def guarda(n,a): Image.fromarray(gr(a) if natural.G>1 else a).save(R+n+'.png',optimize=True)      # las cosas, ya a su tamano
def piedras(h,w,fil,cols,seed,desp=True,jx=2.2,jy=.9):
    """sillares irregulares que casan por los lados: distancia a la junta, tono y luz de cada piedra"""
    r=np.random.RandomState(seed); Y,X=np.mgrid[0:h,0:w].astype(float); fh=h/fil; onda=ruido(h,w,3,seed+1,.55); J=np.zeros((h,w)); I=np.zeros((h,w),int); U=np.zeros((h,w)); W=np.zeros((h,w)); yy=(Y+onda)%h; f=np.minimum(fil-1,(yy//fh).astype(int)); W[:]=yy/fh-f
    for j in range(fil):
        b=np.sort((np.arange(cols)*w/cols+(w/cols/2 if j%2 and desp else 0)+r.uniform(-jx,jx,cols))%w); m=f==j; x=(X+onda*.7)%w; k=np.searchsorted(b,x[m],side='right')-1; a0=b[k%cols]; a1=b[(k+1)%cols]; an=(a1-a0)%w; u=((x[m]-a0)%w)/an; U[m]=u; I[m]=j*31+(k%cols); J[m]=np.minimum(np.minimum(u,1-u)*an,np.minimum(W[m],1-W[m])*fh)
    t=np.random.RandomState(seed+5).uniform(-.1,.1,4096)[I%4096]; return J,U,W,t,I
def pinta(L,ramp):
    """tono por tono y sin granos sueltos: cada pixel se queda con el tono que manda a su alrededor (la imagen casa consigo misma)"""
    i=np.clip(np.digitize(L,(.2,.4,.62,.84)),0,4); k=np.stack([nd.uniform_filter((i==j).astype(float),3,mode='wrap')+(i==j)*.2 for j in range(5)]); j=k.argmax(0); i=np.where((i==0)|(i==4),i,j); p=np.array(ramp,np.uint8); return np.dstack([p[i+1],np.full(L.shape,255,np.uint8)])
def suelo(v,p):
    """losas pequenas (medio heroe), con su canto claro arriba a la izquierda, junta fina, grietas y musgo menudo"""
    N=64; g=ruido(N,N,2.2,9)
    J,U,W,t,I=piedras(N,N,6,5,(len(v)*7 if v!='roca' else 37),jx=1.7,jy=0); fh=N/6; L=.5+t*.75+.045*g; L=np.where(W*fh<1.6,L+.2,L); L=np.where((W*fh>fh-1.9)|(U>.9),L-.2,L); L=np.where(J<.72,.05,L); gr=(np.abs(ruido(N,N,(1.6,1.3),33))<.07)&(ruido(N,N,4,34)>1.05)&(J>1.4); a=pinta(L,p['s']); a[gr]=(*p['s'][1],255)
    m=(J<2.6)&(ruido(N,N,2.3,21)+.5*ruido(N,N,.8,22)>1.5); a[m]=tono(.44+ruido(N,N,.9,2,.16),p['mu'])[m]; b=m&~np.roll(m,1,0); a[b]=(*p['mu'][4],255); return a
def muro(v,p):
    h,w=32,64
    if True:
        J,U,W,t,I=piedras(h,w,5,6,11,jx=2.2); fh=h/5; L=.5+t*1.15+.04*ruido(h,w,1.6,7); L=np.where(W*fh<1.5,L+.2,L); L=np.where((U>.88)|(W*fh>fh-1.5),L-.14,L); L=np.where(J<.72,.04,L)
    y=np.arange(h)[:,None]/h; a=pinta(L-.26*y**2,p['m']); a[0]=(*p['m'][5],255); a[1:3]=(*p['m'][4],255); a[3]=(*p['m'][2],255); a[31]=(*p['m'][0],255)
    r=np.random.RandomState(8); n=ruido(1,w,2.2,31)[0]; mt=tono(.45+ruido(h,w,.9,2,.18),p['mu'])
    for x in range(w):
        k=int(max(0,1.4+n[x]*2.2+(x%3==0))); a[31-k:31,x]=mt[31-k:31,x]
        if k>1: a[31-k,x]=(*p['mu'][4],255)
        if n[x]<-.9: q=int(1+abs(n[x])*3.4+r.randint(0,3)); a[3:3+q,x]=mt[3:3+q,x]
    return a
def agua(v,p,vert=False):
    """el liquido visto desde arriba, con hebras finas en el sentido en que corre (el juego lo desliza bajo el suelo); 4 cuadros para que ademas se retuerza"""
    N=64; o=[]; est=dict(verde=(1.7,3.6),azul=(1.1,5.2),lava=(2.5,3.8),roca=(2.2,6.5))[v]; A,B2,Q=ruido(N,N,est,3),ruido(N,N,est,8),ruido(N,N,(.6,1.7),12); W=ruido(N,N,(5,8),5)
    for f in range(4):
        t=f/4*2*np.pi; n=A+.42*(np.cos(t)*B2+np.sin(t)*np.roll(B2,19,1))
        if v=='lava':
            cos=(A+.3*W)>1.05; bor=nd.binary_dilation(cos)&~cos; L=np.where(n<-1.2,.7,np.where(n<-.35,.5,.3)); L=np.where(np.abs(n-.35)<.07,.1,L); a=pinta(np.where(bor,.7,L),p['q']); cr=hx('2c1014 3c1818 582420 7c3428 a84c34 d87848'); a[cos]=pinta(np.where(A>1.75,.5,np.where(np.abs(Q)<.25,.1,.3)),cr)[cos]; a[bor]=(*p['q'][4],255); a[n<-1.95]=(*p['q'][5],255)
        else:
            L=np.select([n>1.75,n>1.,n>-.5],[.7,.5,.3],.1); a=pinta(L,p['q']); br=(np.abs(n-1.95)<.13)|(n>2.5); a[br]=(*p['q'][5],255); heb=(np.abs(n+.05)<.045)&(W>0); a[heb]=(*p['q'][3],255)
            if v=='roca': a=pinta(np.select([n>1.6,n>.75,n>-.7],[.5,.42,.3],.1),p['q']); on=(np.abs(n-1.6)<.06); a[on]=(*p['q'][4],255)      # agua turbia y lisa, con una sola onda clara
        o.append(np.rot90(a,-1).copy() if vert else a)
    return np.concatenate(o,1)
def junta(a): return np.concatenate([suave(np.pad(a[:,i:i+32],((1,1),(1,1),(0,0)),mode='wrap'))[2:-2,2:-2] for i in range(0,a.shape[1],32)],1)      # cada cuadro casa consigo mismo
def vida(v,p):
    """lo que pasa sobre el liquido: 10 cuadros de 16x16. veneno: 0-3 burbuja, 4 estalla, 5-9 humo. lava: 0-3 burbuja, 4-5 estalla, 6-9 chispa que se apaga. sucia: 0-5 lo que arrastra, 6-9 burbuja. limpia: 0-4 onda, 5-9 destello"""
    o=[]; q=p['q']; HU=hx('1c3c20 2c5c2c 448838 6cb84c a4e070 dcffac')
    def burb(t,r,y=9):
        d=np.hypot(t.X-8,t.Y-y); t.pon(d<r,.55-.1*(t.X-8)-.1*(t.Y-y),q,0); t.px(8-r*.4,y-r*.5,q[5])
    def corona(t,r): [t.px(8+math.cos(a)*r,10+math.sin(a)*r*.6-(1 if r>4 else 0),q[5 if k%2 else 4]) for k,a in enumerate(np.linspace(0,6.28,9)[:-1])]
    natural.G=4/3      # 12x12: del tamano de la mano del heroe
    for f in range(10):
        t=T(16,16,2)
        if v in('verde','lava') and f<4: burb(t,(1.4,2.4,3.4,4.4)[f])
        elif v=='verde' and f==4 or v=='lava' and f in(4,5): corona(t,4 if f==4 else 6)
        elif v=='verde':
            k=f-5
            for x,y,r in((6,11-k,2.6+.5*k),(10,9-k*.8,2.2+.5*k),(8,6.5-k*.5,1.4+.5*k)): d=np.hypot(t.X-x,t.Y-y); m=(d<r)&~((k>3)&((np.floor(t.X/2)+np.floor(t.Y/2))%2==0)); L=.62-.1*(t.X-x)-.1*(t.Y-y)-.06*k; t.c[m]=np.concatenate([np.array(HU,np.uint8)[np.clip((L*6).astype(int),1,5)][m],np.full((m.sum(),1),(200,180,150,110,70)[k],np.uint8)],1)
        elif v=='lava':
            c=((255,250,200),(255,206,84),(244,116,32),(150,36,24))[f-6]; t.px(8,8,c); 
            if f<8: t.px(8,10,((255,206,84),(232,92,28))[f-6])
        elif v=='roca' and f<6:
            if f==0: m=(np.abs(t.X-8)<6)&(np.abs(t.Y-9)<1.9); t.pon(m,.55-.1*(t.Y-9),MAD,0); t.px(5,8,MAD[1])
            elif f==1: d=np.hypot((t.X-8)/5,(t.Y-9)/2.6+(t.X-8)*.12); t.pon(d<1,.6-.1*(t.X-8),hx('141c10 344420 58702c 80983c acc058 d8e48c'),0)
            elif f==2: m=np.hypot(t.X-6.5,t.Y-9)<3.2; t.pon(m,.7-.1*(t.X-7),PIE,0); m=(np.abs(t.X-11)<3)&(np.abs(t.Y-9)<1.1); t.pon(m,.55+0*t.X,PIE,0); t.px(6,8,PIE[0])
            elif f==3: [t.pon(np.hypot(t.X-x,t.Y-y)<z,.7-.1*(t.X-x),q,0) for x,y,z in((6,9,2.4),(10,9.5,1.8),(8.5,6.5,1.6))]
            elif f==4: m=(np.abs(t.X-7)<4)&(np.abs(t.Y-9)<2.2); t.pon(m,.7-.12*(t.Y-9),hx('10242c 1c4c50 2c7c78 54b4a0 9ce4c4 e8fff0'),0); m=(np.abs(t.X-12)<1.9)&(np.abs(t.Y-9)<1.1); t.pon(m,.6+0*t.X,MAD,0)
            else: d=np.hypot((t.X-8)/6,(t.Y-9)/2.6); t.pon((d<1),.4-.05*(t.X-8),hx('14100c 28201a 443628 645040 88705a b49c80'),0); t.px(14,8,(200,120,110)); t.px(4,8,(255,90,80))
        elif v=='roca': burb(t,(1.4,2.2,3.)[f-6]) if f<9 else corona(t,4)
        elif f<5: r=1.5+f*1.4; d=np.hypot((t.X-8)/r,(t.Y-9)/(r*.55)); m=(d<1)&(d>1-2.1/r); t.c[m]=(*q[5 if f<3 else 4],(255,230,190,140,80)[f])
        else:
            k=(0,2,4,2,0)[f-5]; t.px(8,8,(255,255,255)); [t.px(8+a*e,8+b*e,q[5] if e<3 else q[4]) for e in range(2,k+1,2) for a,b in((1,0),(-1,0),(0,1),(0,-1))]
        o.append(t.c)
    natural.G=1; return np.concatenate(o,1)
def caida(t,x,y0,y1,w,q,f,N):
    s=f/N; m=(np.abs(t.X-x-np.sin(t.Y*.5+s*6.28)*.5)<w)&(t.Y>=y0)&(t.Y<y1); L=.5+.24*np.sin((t.X-x)*1.9+1)+.2*np.sin(t.Y*.62-s*2*np.pi*1+np.sin((t.X-x)*2.4)*1.4); t.pon(m,L,q,.03)
    for k in range(9): a=k*.7+s*6.28; t.px(x+math.cos(a)*(w+2),y1-1+math.sin(a*2)*1.4,q[5 if k%2 else 4])
def anillo(t,x,y,a,b,g,ramp):
    d=np.hypot((t.X-x)/a,(t.Y-y)/b); m=(d<1); L=.55-.34*(t.X-x)/a-.36*(t.Y-y)/b; L+=.16*(np.sin(np.arctan2(t.Y-y,t.X-x)*8)>.9); t.pon(m,L,ramp,.04); i=np.hypot((t.X-x)/(a-g),(t.Y-y)/(b-g))<1; t.c[i]=(9,7,16,255); j=i&~(np.hypot((t.X-x-.8)/(a-g),(t.Y-y-1)/(b-g))<1); t.c[j]=(*ramp[1],255)
def cano(p):
    o=[]
    for f in range(4): t=T(32,40,3); anillo(t,16,11,9.5,9.5,3,OXI); caida(t,16,12,37,4.2,p['q'],f,4); o.append(t.c)
    return np.concatenate(o,1)
def arco(t,x,y,a,alto,g,p,seed):
    """arco de dovelas: y = arranque"""
    dx=(t.X-x)/a; an=np.arctan2(y-t.Y,t.X-x); rr=np.hypot(t.X-x,(t.Y-y)); fuera=((rr<a)&(t.Y<=y))|((np.abs(t.X-x)<a)&(t.Y>y)&(t.Y<y+alto)); den=((rr<a-g)&(t.Y<=y))|((np.abs(t.X-x)<a-g)&(t.Y>y)&(t.Y<y+alto)); m=fuera&~den; u=np.where(t.Y<=y,an*4.4,(t.Y-y)/5.2+20); ju=np.abs(u-np.round(u))<.09; k=np.round(u-.5).astype(int); v=np.random.RandomState(seed).uniform(-.12,.12,99)[k%99]; L=.52+v-.22*dx-.012*(t.Y-y)+.1*((rr>a-2)&(t.Y<=y)); t.pon(m,np.where(ju,.05,L),p['m'],.05); t.c[den]=(9,7,16,255); return den
def rejilla(p):
    o=[]
    for f in range(4):
        t=T(48,40,5); d=arco(t,24,20,20,19,5,p,4)
        if f in(1,2): [t.px(x,24,(255,226,110)) for x in(19,20,25,26)]
        for x in range(12,38,5): m=d&(np.abs(t.X-x-.5)<1.3); t.c[m]=(*METAL[2],255); m=d&(np.abs(t.X-x+.5)<1); t.c[m]=(*METAL[4],255)
        m=d&(np.abs(t.Y-20.5)<1.4); t.c[m]=(*METAL[2],255); m=d&(np.abs(t.Y-19.5)<1); t.c[m]=(*METAL[4],255); hierba(t,8,38,4,8,p['mu']); hierba(t,41,38,4,8,p['mu']); o.append(t.c)
    return np.concatenate(o,1)
def caja(t,x,y,w,h):
    m=(t.X>x)&(t.X<x+w)&(t.Y>y)&(t.Y<y+h); u,v=(t.X-x)/w,(t.Y-y)/h; b=(np.minimum(u*w,(1-u)*w)<2)|(np.minimum(v*h,(1-v)*h)<2); L=np.where(b,.78,.5)-.16*u-.1*v; L=np.where(~b&(np.abs(v-.5)<1.1/h),.25,L); t.pon(m,L,MAD,.05)
def trastos(p):
    o=[]
    for f in range(6):
        t=T(32,32,f+2); g=28
        if f==0:
            y=np.clip((t.Y-7)/21,0,1); a=9+2*np.sin(y*np.pi); m=(np.abs(t.X-16)<a)&(t.Y>7)&(t.Y<g+np.sqrt(np.clip(1-((t.X-16)/a)**2,0,1))*1.5); u=(t.X-16)/a; t.pon(m,.6-.36*u-.2*(np.abs(np.sin(u*5))<.16),MAD,.06); q=((t.X-16)/9)**2+((t.Y-7)/2.6)**2; t.pon(q<1,.72-.2*(t.X-16)/9,MAD,.04)
            for yy in(12.5,23): r=m&(np.abs(t.Y-yy-1.3*np.sqrt(np.clip(1-u*u,0,1)))<1.1); t.c[r]=tono(.62-.4*u,METAL)[r]
        elif f==1: caja(t,3,15,13,13); caja(t,17,16,12,12); caja(t,9,4,12,12)
        elif f==2:
            from natural import pie,sombrero
            for x,al,a,h,s in((9,8,6,5,2),(23,10,6.5,5,4),(16,15,8.5,8,7)): pie(t,x,g-al-1,g,1.8); sombrero(t,x,g-al,a,h,p['mu'],f,s,3)
        elif f==3:
            for x,y,a in((8,25,.3),(21,26,-.35),(17,22,.1)):
                u=(t.X-x)*math.cos(a)+(t.Y-y)*math.sin(a); v=-(t.X-x)*math.sin(a)+(t.Y-y)*math.cos(a); m=(np.abs(u)<6)&(np.abs(v)<1.2+.9*(np.abs(u)>4.4)); t.pon(m,.7-.2*v,PIE,.03)
            m=(((t.X-15)/7.2)**2+((t.Y-14)/6.4)**2<1)|((np.abs(t.X-15)<4)&(t.Y>16)&(t.Y<24)); t.pon(m,.78-.2*(t.X-15)/7-.18*(t.Y-14)/6,PIE,0); [t.px(x,y,PIE[0]) for x in(10,12,18,20) for y in(14,16)]; [t.px(x,22,PIE[0]) for x in(12,16)]
        elif f==4:
            m=(t.X>7)&(t.X<30)&(np.abs(t.Y-22)<6); t.pon(m,.62-.5*(t.Y-22)/7,OXI,.06); [t.c.__setitem__(m&(np.abs(t.X-x)<1),(*OXI[1],255)) for x in(17,26)]; anillo(t,7.5,22,5,7,2,OXI)
        else:
            for x,y,a,b in((9,23,7.5,5.6),(23,23.5,7,5.2),(16,17.5,7.6,6)): q=((t.X-x)/a)**2+((t.Y-y)/b)**2+.12*np.sin(t.X*1.1+x)*np.cos(t.Y*1.3); t.pon((q<1)&(t.Y<g+1),.55-.36*(t.X-x)/a-.4*(t.Y-y)/b,p['m'],.09)
        t.sombra(16,g+.5,14,2.8); o.append(t.c)
    return np.concatenate(o,1)
def llama(t,x,y,w,h,q,f,N):
    s=f/N*2*math.pi; v=np.clip((y-t.Y)/h,0,1); c=x+np.sin(v*4-s)*1.5*v; a=w*(1-v)**.75*(.9+.18*np.sin(v*7-s*1)); m=(np.abs(t.X-c)<a)&(t.Y<=y)&(t.Y>y-h); L=1.02-np.abs(t.X-c)/np.maximum(.5,a)*.55-v*.42; t.pon(m,L,q,.0,cont=False)
def brasero(p):
    o=[]
    for f in range(4):
        t=T(24,48,4); llama(t,12,24,6.4,17+math.sin(f*1.57)*1.5,p['f'],f,4); m=(np.abs(t.X-12)<1.9+1.2*np.exp(-np.abs(t.Y-36)/1.2))&(t.Y>28)&(t.Y<44); t.pon(m,.6-.2*(t.X-12),METAL,.04); m=((t.X-12)/6.5)**2+((t.Y-44)/2.4)**2<1; t.pon(m,.6-.3*(t.X-12)/6,METAL,.04); m=(((t.X-12)/9)**2+((t.Y-23)/7.5)**2<1)&(t.Y>23); t.pon(m,.6-.4*(t.X-12)/9-.05*(t.Y-23),METAL,.05); m=(((t.X-12)/9)**2+((t.Y-23)/1.7)**2<1); t.c[m]=(*p['f'][3],255); m&=(((t.X-12)/6)**2+((t.Y-23.2)/1.1)**2<1); t.c[m]=(*p['f'][5],255); t.sombra(12,45,8.5,2.2); o.append(t.c)
    return np.concatenate(o,1)
def boca(v,p):
    o=[]; mt=None
    for f in range(4):
        t=T(104,72,7); g=68
        if v=='mina':
            q=((t.X-52)/47)**2+((t.Y-60)/54)**2+.1*np.sin(t.X*.34)*np.cos(t.Y*.4)+.05*np.sin(t.X*.9+t.Y*.5); m=(q<1)&(t.Y<g); L=.5-.3*(t.X-52)/47-.3*(t.Y-36)/34+.16*np.sin(t.X*.34+np.sin(t.Y*.3)*2)+.08*np.sin(t.Y*.8+t.X*.2)
            t.pon(m,L,p['m'],.09); d=(np.abs(t.X-52)<18)&(t.Y>28)&(t.Y<g); t.c[d]=(9,7,16,255)
            for x in(32,72): mm=(np.abs(t.X-x)<3.4)&(t.Y>25)&(t.Y<g); t.pon(mm,.6-.12*(t.X-x),MAD,.1)
            mm=(np.abs(t.X-52)<26)&(np.abs(t.Y-24.5)<3.4); t.pon(mm,.62-.12*(t.Y-24.5),MAD,.1)
        else:
            m=(np.abs(t.X-52)<43)&(t.Y>14)&(t.Y<g); J,U,W,tt,I=piedras(36,52,6,5,13); L=np.kron(np.where(J<.95,.05,.5+tt*1.1+.2*(W*6<1.9)),np.ones((2,2))); t.pon(m,np.where(L>.1,L-.16*(t.X-52)/43,L),p['m'],.04)
            mm=(np.abs(t.X-52)<47)&(t.Y>8)&(t.Y<16); t.pon(mm,.72-.06*(t.Y-8)-.14*(t.X-52)/47-.4*(np.abs((t.X+2)%16)<2),p['m'],.05); d=arco(t,52,42,25,g-42,6,p,9)
        d=(np.all(t.c[...,:3]==(9,7,16),-1))&(t.c[...,3]>0)
        for k in range(4): mm=d&(np.abs(t.Y-(g-2-k*4))<1.6); t.c[mm]=(*p['s'][3-k if k<3 else 1],255); mm=d&(np.abs(t.Y-(g-3.5-k*4))<1); t.c[mm]=(*p['s'][max(1,4-k)],255)
        for x in(16,88): anillo(t,x,43,6.5,6.5,2,OXI); caida(t,x,44,g,2.9,p['q'],f,4)
        n=ruido(1,104,3.2,17)[0]; mt=tono(.45+ruido(72,104,2,2,.16),p['mu'])
        for x in range(6,98):
            ys=np.where(t.c[:,x,3]>0)[0]
            if len(ys) and n[x]>-.1: k=int(2+n[x]*3.4+(x%3==0)); y0=ys[0]+1; t.c[y0:y0+k,x]=mt[y0:y0+k,x]
        for x in(10,30,75,95): hierba(t,x,g,5,9,p['mu'])
        t.sombra(52,g,50,3.4); o.append(t.c)
    return np.concatenate(o,1)
def verja():
    o=[]
    for f in range(5):
        t=T(56,40,2); q=int(f*7.5)
        for x in range(6,52,7):
            m=(np.abs(t.X-x-.5)<1.7)&(t.Y>4)&(t.Y<37-q); m|=(np.abs(t.X-x-.5)<1.7*np.clip(1-(t.Y-37+q)/3,0,1))&(t.Y>=37-q)&(t.Y<40-q); t.pon(m,.62-.24*(t.X-x-.5),METAL,.05)
        for y in(13-q,26-q):
            if y>5: m=(np.abs(t.X-28)<25)&(np.abs(t.Y-y)<1.6); t.pon(m,.66-.2*(t.Y-y),METAL,.05)
        m=(np.abs(t.X-28)<27)&(t.Y>1)&(t.Y<7); t.pon(m,.7-.09*(t.Y-1),METAL,.05); [t.px(x,4,METAL[5]) for x in range(5,54,8)]; o.append(t.c)
    return np.concatenate(o,1)
def palanca():
    o=[]
    for f in range(2):
        t=T(24,32,2); s=-1 if f==0 else 1; a=s*.55; u=(t.X-12)*math.cos(a)+(t.Y-25)*math.sin(a); w=-(-(t.X-12)*math.sin(a)+(t.Y-25)*math.cos(a)); t.pon((np.abs(u)<1.4)&(w>0)&(w<17),.6-.25*u,METAL,.03); x,y=12+math.sin(a)*18,25-math.cos(a)*18; q=((t.X-x)/3.4)**2+((t.Y-y)/3.4)**2; t.pon(q<1,.62-.3*(t.X-x)/3-.3*(t.Y-y)/3,SOMB['rojo'],.0); m=((t.X-12)/8.5)**2+((t.Y-26)/3.8)**2<1; t.pon(m,.6-.3*(t.X-12)/8-.1*(t.Y-26),METAL,.05); t.sombra(12,28.5,9.5,2); o.append(t.c)
    return np.concatenate(o,1)
def escalera():
    t=T(48,52,2); m=(np.abs(t.X-24)<15)&(t.Y>2)&(t.Y<50); t.c[m]=(9,7,16,255); q=(((t.X-24)/14)**2+((t.Y-5)/4)**2<1); t.c[q]=(255,248,214,255)
    b=m&(np.abs(t.X-24)<13-.08*(t.Y-5))&(t.Y>5)&(t.Y<48); k=np.clip(1-(t.Y-5)/44,0,1); t.c[b]=np.dstack([40+150*k,40+140*k,52+90*k,np.full(k.shape,255)]).astype(np.uint8)[b]
    for x in(13.5,34.5): mm=(np.abs(t.X-x)<1.9)&(t.Y>1)&(t.Y<50); t.pon(mm,.62-.22*(t.X-x),MAD,.08)
    for y in range(10,50,7): mm=(np.abs(t.X-24)<9)&(np.abs(t.Y-y)<1.5); t.pon(mm,.68-.2*(t.Y-y),MAD,.08)
    return t.c
def a_escala(fn,*a):
    """lo mismo, a dos tercios: un barril llega a la cintura del heroe, y el contorno sigue siendo de un pixel"""
    natural.G=1.5; r=fn(*a); natural.G=1; return r
if __name__=='__main__':
    os.makedirs(R,exist_ok=True)
    for v,p in V.items():
        for n,a in(('suelo',suelo(v,p)),('muro',muro(v,p))): guarda(n+'_'+v,a); os.replace(R+f'{n}_{v}.png',R+f'{n}_{v}.bytes')
        for n,a in(('agua',agua(v,p)),('aguav',agua(v,p,True)),('vida',vida(v,p)),('cano',a_escala(cano,p)),('rejilla',a_escala(rejilla,p)),('trastos',a_escala(trastos,p)),('boca',boca(v,p)),('brasero',a_escala(brasero,p))): guarda(n+'_'+v,a)
    guarda('verja',verja()); guarda('palanca',a_escala(palanca)); guarda('escalera',a_escala(escalera))
