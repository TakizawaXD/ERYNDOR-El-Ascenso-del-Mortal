"""El bosque de hongos y las llanuras de cristal, vivos (2026-12-29): tiras animadas en planos grandes, contorno negro, un pixel de dibujo = un pixel del juego.
Uso: python Tools/ArtGen2/vivos.py [vista.png]"""
import sys,os,numpy as np
from math import sin,cos,pi,radians
from PIL import Image,ImageDraw
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bloques import P,INK,hx,R
OUT=R+'Vivos/'; N=6
CAPS=dict(rojo=('7a1c30','b8303c','e0584c','ffa078','ffe9c4'),azul=('1c3a7c','2c68b8','44a4e0','90e0f8','e4ffff'),violeta=('44206c','6e34a0','a058cc','d494f0','ffdcff'),verde=('1c5c4c','2c8c68','54c488','a8f0a8','f0ffd0'))
STEM=('8c7484','bca4a4','e4d4c4','fff4e0')
def stem(c,cx,top,bot,w,bend=0,p=STEM):
    t=np.clip((c.Y-top)/(bot-top),0,1); x=cx+bend*np.sin(t*pi)*1.; hw=w/2*(1+.45*t**3); d=(c.X-x)/hw; m=(np.abs(d)<=1)&(c.Y>=top)&(c.Y<=bot)
    c.put(c.edge(m),INK); c.put(m,p[1]); c.put(m&(d<-.25),p[2]); c.put(m&(d>.45),p[0]); return m
def cap(c,cx,cy,rx,ry,p,f,spots=True,gill=True):
    """sombrero: cupula, borde, laminas que laten y lunares que se encienden por turnos"""
    q=.5+.5*sin(f*2*pi/N)
    if gill:
        g=((c.X-cx)/(rx*.86))**2+((c.Y-cy)/(ry*.42))**2<=1; g&=c.Y>=cy; c.put(c.edge(g),INK); c.put(g,p[0]); c.put(g&((c.X-cx+40).astype(int)//2%2==0),p[3] if q>.6 else p[2])
    m=(((np.abs(c.X-cx)/rx)**2.3+(np.abs(c.Y-cy)/ry)**2.3<=.94)&(c.Y<=cy))|((np.abs(c.X-cx)<=rx-.5)&(c.Y>cy)&(c.Y<cy+2)); c.put(c.edge(m),INK); c.put(m,p[1])
    d=(c.Xb-cx)/rx*.7+(c.Yb-cy)/ry; c.put(m&(d>.25),p[0]); c.put(m&(d<-.62),p[2]); c.put(m&(d<-1.02),p[3])
    if spots:
        for i,(x,y,r) in enumerate(((-.5,-.35,2),(.05,-.66,2.4),(.5,-.3,2),(-.15,-.2,1.5),(.75,-.02,1.4),(-.8,-.02,1.4))):
            if (r*3>rx and i>2) or (rx<9 and i>1): continue
            s=m&(np.abs(c.X-cx-x*rx)<=max(1,r*.95))&(np.abs(c.Y-cy-y*ry)<=max(1,r*.6)); c.put(s,p[4] if (f+i*2)%N<3 else p[3])
    return m
def drips(c,cx,cy,rx,p,f,n=4):
    for i in range(n):
        x=int(cx-rx*.7+i*1.4*rx/(n-1)); L=3+(i*5)%4; c.rect(x,int(cy)+2,1,L,p[2]); c.rect(x,int(cy)+2+L-1+(1 if (f+i)%N>3 else 0),1,1,p[4])
def mush_big(k,f):
    p=CAPS[k]; c=P(56,60); b=round(sin(f*2*pi/N)); g=57
    if k=='rojo': stem(c,28,26,g,11,1); cap(c,28,28+(b>0),25,20,p,f); r=(np.abs(c.X-28)<8)&(c.Y>36)&(c.Y<39); c.put(r,STEM[3]); c.put(c.edge(r)&(c.Y>38),STEM[0]); small(c,45,g,p,f,5); small(c,11,g,p,f+2,4)
    if k=='azul': stem(c,33,20,g,8,3); stem(c,15,36,g,6,-1); cap(c,33,21+(b>0),19,16,p,f); drips(c,33,22,19,p,f,5); cap(c,15,38+(b<0),12,10,p,f+2); drips(c,15,39,12,p,f,3); small(c,47,g,p,f,5)
    if k=='violeta':      # repisas: tres sombreros planos en un tronco
        stem(c,28,14,g,10,-1,('4c3450','745070','9c7490','c4a0ac')); cap(c,17,44,15,7,p,f+4,False); cap(c,39,33,15,8,p,f+2,False); cap(c,27,18+(b>0),18,13,p,f)
    return c.a
def small(c,x,g,p,f,s): stem(c,x,g-s,g,max(2,s*.6)); cap(c,x,g-s+((f%N)>3),s+1,s,p,f,s>4,False)
def mush_mid(k,f):
    p=CAPS[k]; c=P(32,32); g=30; stem(c,12,14,g,6,1); stem(c,23,20,g,4,-1); cap(c,23,21+(f>2),7,7,p,f+3,False); cap(c,12,15+(f<3),11,10,p,f); return c.a
CHICAS=["...kkk......",".kkLRRkk....","kLWRRRRdkkk.","kRRRWRddLRRk",".kkkkkkkRWdk","...SSsk.kkk.","...SSsk.Ssk.","...kkkk.kkk."]
CRIST=["....kk......","...kLMk.kk..","...kLMk.kLk.",".kkkLMDkLMk.","kLkkLMDkLMDk","kLMkLMDkLMDk","kLMkLMDkLMDk",".kkkkkkkkkk."]
def ascii(rows,pal):
    c=P(24,16)
    for y,r in enumerate(rows):
        for x,ch in enumerate(r):
            if ch!='.': c.q[y,x]=(*(INK if ch=='k' else hx(pal[ch])),255)
    return c.a
def mush_small(k,f): p=CAPS[k]; return ascii([''] + CHICAS[:4]+CHICAS[5:] if f in(3,4) else CHICAS,dict(L=p[2],R=p[1],d=p[0],W=p[4] if f<3 else p[3],S=STEM[2],s=STEM[1]))
def puff(f):
    """pedo de lobo: se hincha y suelta esporas"""
    c=P(24,20); k=(0,0,1,1,2,0)[f]; c.rock(12,12-k*.5,8+k*.5,6.5+k,('8c6c4c','bc9868','e4c890','fff0c0'),2.2)
    c.put((np.abs(c.X-12)<2)&(np.abs(c.Y-(6-k))<1.2),'3c2430'); return c.a
def frond(f):
    """helecho de luz: tallos que se mecen con puntas encendidas"""
    c=P(32,28); a=sin(f*2*pi/N)
    im=Image.new('L',(16,14)); d=ImageDraw.Draw(im); tips=[]
    for i,ang in enumerate((-52,-26,0,26,52)):
        x,y=16.,26.
        for j in range(9):
            t=radians(ang*(.4+j*.12)+a*j*1.6); nx,ny=x+sin(t)*2.4,y-cos(t)*2.4; d.line((x/2,y/2,nx/2,ny/2),fill=255,width=1); x,y=nx,ny
        tips.append((int(x),int(y)))
    m=np.array(im)>0; c.put(m,'2c8c7c'); c.put(m&(c.X<16),'48c0a0')
    for i,(x,y) in enumerate(tips): c.rect(x-1,y-1,2,2,'f0ffd0' if (f+i)%N<3 else '90e0f8')
    return c.a
def myc(f):
    """red de micelio en el suelo: por los hilos corre la luz"""
    c=P(48,32); r=np.random.default_rng(4)
    for b in range(7):
        a=b*2*pi/7+.3; x,y=24.,16.
        for j in range(9):
            a+=r.uniform(-.5,.5); x+=cos(a)*2.3; y+=sin(a)*1.5; on=(j-f*1.5)%9<2.5; X,Y=int(x),int(y)
            if 1<X<45 and 1<Y<30: c.rect(X,Y,2,1,'b8fff0' if on else '3c8c8c')
        if 2<X<44 and 2<Y<28: c.rect(X,Y-1,2,2,'fff4c0' if (f+b)%N<2 else '78d8c8')
    return c.a
def seta_viva(f):
    """la seta que camina: 0-1 quieta (parpadea), 2-5 corre"""
    p=CAPS[('rojo')]; c=P(16,16); up=(0,1,1,0,1,0)[f]; l=(0,0,1,0,-1,0)[f]; c.rect(5+l,12,2,3,STEM[1]); c.rect(9-l,12,2,3,STEM[1]); c.rect(5,8-up+1,6,5,STEM[2]); c.outline(); cap(c,8,7-up+1,6.5,5.5,p,f,False,False); c.rect(6,3-up+1,2,2,p[4]); c.rect(10,5-up+1,1,1,p[4])
    if f!=1: c.rect(8,10-up,1,2,'1f1a1a'); c.rect(10,10-up,1,2,'1f1a1a')
    return c.a
CR=dict(cian=('1c4c84','3088c4','64c8ec','b4f0fc','ffffff'),violeta=('3c2484','6c44c8','a07cf0','d8c0ff','ffffff'),rosa=('84205c','c83c8c','f078b8','ffc0dc','ffffff'))
def shard(c,x,y,L,ang,w,p,f,ph=0):
    """una aguja: cara clara, cara media, cara oscura, punta tallada; un brillo la recorre"""
    w=max(w,5.4); a=radians(ang); ux,uy=sin(a),-cos(a); dx,dy=c.X-x,c.Y-y; u=dx*ux+dy*uy; v=dx*uy*-1+dy*ux; u2=(c.Xb-x)*ux+(c.Yb-y)*uy; hw=w/2; tip=w*1.1
    h=np.where(u<L-tip,hw*(.8+.2*np.clip(u/L,0,1)),hw*np.clip((L-u)/tip,0,1)); m=(u>=0)&(u<=L)&(np.abs(v)<=h); c.put(c.edge(m),INK); c.put(m,p[1]); s=v/np.maximum(hw,1)
    c.put(m&(s<-.2),p[2]); c.put(m&(s>.45),p[0]); c.put(m&(u>L-tip)&(s<.1),p[3]); c.put(m&(s<-.55)&(u>L*.25)&(u<L*.7),p[3])
    k=((f+ph)%N)/N*(L+8)-4; b=m&(np.abs(u2-k)<2.4); c.put(b&(s<.45),p[3]); c.put(b&(s<-.2),p[4])
def spark(c,x,y,on):
    if on: c.rect(x,y-2,2,6,'ffffff'); c.rect(x-2,y,6,2,'ffffff')
def base(c,cx,g,w,k):
    q={'cian':('3c4c64','5c7088','8498ac','b4c8d4'),'violeta':('443c5c','685c84','9084a8','bcb4cc'),'rosa':('5c3c54','885c74','ac849c','d4b4c4')}[k]
    for i,x in enumerate(np.linspace(-w,w,5)): c.rock(cx+x,g-2-(i%2),5,3+(i%2),q)
def crys_big(k,f):
    p=CR[k]; c=P(56,60); g=57; S=dict(cian=((-9,34,-24,9),(11,36,22,9),(-4,44,-8,10),(5,50,6,13),(-17,20,-46,7),(18,22,44,7)),violeta=((10,30,34,9),(-10,42,-14,11),(2,34,8,10),(-18,22,-38,7),(17,18,52,6)),rosa=((0,48,0,14),(-10,36,-20,10),(11,34,24,10),(-16,22,-50,7),(18,20,50,7)))[k]
    for i,(x,L,a,w) in enumerate(S): shard(c,28+x*.7,g-3,L,a,w,p,f,i*2)
    base(c,28,g,17,k); spark(c,14 if k!='rosa' else 42,18,f==2); spark(c,38 if k!='rosa' else 24,30,f==5); return c.a
def crys_mid(k,f):
    p=CR[k]; c=P(32,32); shard(c,13,28,18,-26,7,p,f,1); shard(c,20,28,16,30,6,p,f,3); shard(c,16,29,26,3,9,p,f); base(c,16,30,8,k); spark(c,21,9,f==3); return c.a
def crys_small(k,f):
    p=CR[k]; y=6-f; return ascii([''.join('W' if c in 'LM' and i in(y,y+1) and f else c for c in r) for i,r in enumerate(CRIST)],dict(L=p[3],M=p[1],D=p[0],W=p[4]))
def flor(f):
    """flor de cristal: petalos que se abren y cierran"""
    c=P(24,24); o=(0,1,2,3,2,1)[f]; c.rect(11,12,2,10,'2c8c7c'); c.rect(8,18,3,2,'48c0a0'); c.rect(13,16,3,2,'48c0a0'); c.outline()
    for i,a in enumerate((-60-o*8,60+o*8,-30-o*5,30+o*5,0)): shard(c,12,13,9 if i<4 else 8,a,4.6,CR['rosa' if i%2 else 'violeta'],f,i)
    c.rect(11,11,3,3,'fff4b0'); return c.a
def flota(f):
    """cristal que flota: gira sobre si mismo"""
    c=P(24,32); p=CR['cian']; w=(6,5,3,1.6,3,5)[f]; cy=13; d=np.abs(c.X-12)/w+np.abs(c.Y-cy)/11; m=d<=1; c.put(c.edge(m),INK); c.put(m,p[1]); c.put(m&(c.X<12),p[2]); c.put(m&(c.X<12)&(c.Y<cy-1),p[3]); c.put(m&(c.X>=12)&(c.Y>cy),p[0]); spark(c,8,7,f==1); return c.a
def veta(f):
    """venas de luz en el suelo"""
    c=P(48,32); r=np.random.default_rng(11); p=CR['cian']
    for b in range(5):
        a=b*2*pi/5+.5; x,y=24.,16.
        for j in range(5):
            nx,ny=x+cos(a)*4.4,y+sin(a)*2.8
            for t in np.linspace(0,1,6): X,Y=int(x+(nx-x)*t),int(y+(ny-y)*t); c.rect(X,Y,2,1,p[4] if (j-f)%N==0 else p[3] if (j-f)%N==1 else p[1])
            x,y=nx,ny; a+=r.choice((-.8,.8))
            if not(4<x<43 and 4<y<27): break
    return c.a
def escarabajo(f):
    """escarabajo de cristal: 0-1 quieto, 2-5 anda"""
    c=P(16,16); l=(0,0,1,0,1,0)[f]; p=CR['violeta']; c.rect(4,12,1,2+l*0,'2a2030'); [c.rect(x+(l if i%2 else 0),12,1,2,'2a2030') for i,x in enumerate((4,7,10))]; c.rock(7,10,5.5,4,('3c4c64','5c7088','8498ac','b4c8d4')); shard(c,5,8,6,-18,3.4,p,f); shard(c,9,8,5,18,3.4,p,f,3); c.rect(12,9,2,3,'5c7088'); c.rect(13,9,1,1,'b4f0fc'); return c.a
ART={}
for k in ('rojo','azul','violeta'): ART['seta_grande_'+k]=lambda f,k=k:mush_big(k,f)
for k in CAPS: ART['seta_media_'+k]=lambda f,k=k:mush_mid(k,f); ART['seta_chica_'+k]=lambda f,k=k:mush_small(k,f)
for k in CR: ART['cristal_grande_'+k]=lambda f,k=k:crys_big(k,f); ART['cristal_medio_'+k]=lambda f,k=k:crys_mid(k,f); ART['cristal_chico_'+k]=lambda f,k=k:crys_small(k,f)
ART.update(pedo=puff,helecho=frond,micelio=myc,seta_viva=seta_viva,flor=flor,flotante=flota,veta=veta,escarabajo=escarabajo)
if __name__=='__main__':
    S={n:np.concatenate([fn(f) for f in range(N)],1) for n,fn in ART.items()}
    if len(sys.argv)>1:
        Z=4; V=Image.new('RGB',(1880,1150),(60,70,74)); x=y=6; rh=0
        for n,a in S.items():
            w=a.shape[1]//N; b=Image.fromarray(np.concatenate([a[:,:w],a[:,2*w:3*w]],1)); b=b.resize((b.width*Z,b.height*Z),0)
            if x+b.width>1880: x=6; y+=rh+6; rh=0
            V.paste(b,(x,y),b); x+=b.width+6; rh=max(rh,b.height)
        V.save(sys.argv[1])
    else:
        os.makedirs(OUT,exist_ok=True)
        for n,a in S.items(): Image.fromarray(a).save(OUT+n+'.png')
        print(len(S))
