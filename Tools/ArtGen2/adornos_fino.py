"""Las decoraciones con el pixel del heroe (1 px), limpias y a su altura (2026-12-29). Sustituye a adornos.py, que las hacia de 2x2.
Muebles y jardines: su dibujo fino de siempre (copia ANTES). Fuego, luz, piedra y figuras: dibujados aqui.
Uso: python Tools/ArtGen2/adornos_fino.py vista.png   (solo la lamina: no toca el juego)
     python Tools/ArtGen2/adornos_fino.py ya          (escribe en el juego; SOLO con el visto bueno del jugador)"""
import os,sys,math,shutil,numpy as np
from PIL import Image,ImageDraw,ImageFont
import adornos as G, cueva_fina as C
from adornos import A,ANTES,INK,STYLE,IDS,ramp,hx
class L(G.L):
    def torno(s,cx,y0,hw,R,plano=False):
        """pieza de torno: medio ancho por fila; luz a la izquierda y sombra a la derecha, en manchas grandes. R = oscuro..claro (5)"""
        for j,w in enumerate(hw):
            w=int(w)
            for x in range(-w,w):
                u=(x+.5)/max(1,w); t=2 if plano else 1 if u>.62 else 2 if u>.12 else 4 if -.72<u<-.3 and w>2 else 3
                s.r(cx+x,y0+j,1,1,R[t])
        return s
    def cinta(s,x,y,w,R): return s.r(x,y,w,1,R[4]).r(x+w-max(1,w//4),y,max(1,w//4),1,R[2])
def R5(c): r=ramp(c); return [r[0],r[1],r[2],r[3],r[5]] if len(r)>5 else list(r)
IRON=('1f1e2a','343446','4b4c60','686a80','9a9eb4'); WOOD=('3a2016','5a3520','7a4c2c','9a663c','c08a56'); GOLD=('6a4418','96682a','c4923c','e6bc58','fff0a4')
FUEGO=('c8321e','f06a1e','ffa62e','ffdf66','fffbe2'); FRIO=('8a2440','d83c64','ff7c80','ffc4a8','fff4e8')
def llama(l,cx,base,w,h,f,n,P=FUEGO,ph=0.):
    """una llama de verdad: gota ancha abajo que se estrecha, con dos lenguas que suben; cada tono es la misma forma, mas pequena"""
    t=f/n*math.tau+ph
    def capa(w,h,c,k0=0.):
        for q in range(int(round(h))):
            k=min(1.,q/max(1.,h-1)); half=w/2*min(1.,.62+k*2.2)*(1-k)**.72; sway=math.sin(t+k*2.6)*k*w*.22
            a,b=cx+sway-half,cx+sway+half; x0,x1=int(round(a)),int(round(b))
            if x1<=x0: x1=x0+1
            l.r(x0,base-1-q,x1-x0,1,c)
    for s,g in((-1,math.sin(t+1.3)),(1,math.sin(t+3.6))):                     # lenguas de los lados, que crecen y menguan
        hh=h*(.5+.16*g)
        for q in range(int(hh)):
            k=q/hh; ww=max(1,int(round(w*.24*(1-k*.8)))); l.r(int(round(cx+s*(w*.34+k*w*.06)-ww/2)),base-1-q,ww,1,P[0] if k>.45 else P[1])
    H=h*(1+.07*math.sin(2*t)); capa(w*.92,H,P[0]); capa(w*.74,H*.84,P[1]); capa(w*.54,H*.62,P[2]); capa(w*.36,H*.42,P[3]); capa(max(2,w*.2),max(2,H*.22),P[4])
def tl(fr,W,H,dy=0,top=False):
    o=[]
    for l in fr:
        b=l.a; q=max(0,(b.shape[1]-W+1)//2); assert not b[:,:q,3].any() and not (q and b[:,-q:,3].any()),(b.shape,W,H); b=b[:,q:b.shape[1]-q]; c=np.zeros((H,W,4),np.uint8); h,w=b.shape[:2]; x=(W-w)//2; y=dy if top else H-h-dy; assert x>=0 and y>=0,(w,h,W,H); c[y:y+h,x:x+w]=b; o.append(c)
    return Image.fromarray(np.concatenate(o,1))
# ---------------------------------------------------------------- fuego
def brasero(f,n,P=FUEGO,M=IRON,on=True,w=20):
    l=L(w,30); c=w//2; z=min(8,c-1); l.torno(c,28,[z-2],M); l.torno(c,21,[2,2,3,2,2,2,4],M).torno(c,16,[z-1,z-2,z-3,z-4,3],M); l.torno(c,14,[z,z],M); l.r(c-z+1,14,2*z-3,1,M[4]); l.r(c-z+2,13,2*z-4,1,'3a1a14' if on else M[1])
    if on: l.r(c-5,13,10,1,P[1]); llama(l,c,14,12,12,f,n,P)
    return l.ink()
def antorcha(f,n,h=22,P=FUEGO,pared=False,W=12):
    """palo con vendas, cazoleta de hierro y fuego"""
    l=L(W,h+2); c=W//2; b=h+1; top=11; l.r(c-1,top+3,2,b-top-3,WOOD[2]).r(c-1,top+3,1,b-top-3,WOOD[3]); [l.r(c-1,y,2,1,WOOD[1]) for y in range(top+6,b-1,4)]
    l.r(c-3,top,6,1,IRON[4]).r(c-3,top+1,6,1,IRON[2]).r(c-2,top+2,4,1,IRON[1]).r(c+2,top,1,2,IRON[1])
    if pared: l.r(c-2,b-4,4,1,IRON[3]).r(c-2,b-3,4,1,IRON[1])
    llama(l,c,top,8,10,f,n,P); return l.ink()
def antorcha16(f,n):
    l=L(12,16); c=6; l.r(5,10,2,5,WOOD[2]).r(5,10,1,5,WOOD[3]).r(3,8,6,1,IRON[4]).r(4,9,4,1,IRON[2]).r(4,13,4,1,IRON[2]); llama(l,c,8,6,7,f,n); return l.ink()
def vela(f,n,h=17):
    l=L(10,h); b=h-1; l.torno(5,b-1,[3],IRON).r(4,b-7,2,6,IRON[2]).r(4,b-7,1,6,IRON[3]).r(2,b-8,6,1,IRON[4]).r(4,b-13,2,5,'f0e4c8').r(5,b-12,1,4,'c8b48c'); t=f%n; l.r(4,b-15,2,2,'ffb03c').r(4+(t%3==1),b-16,1,1,'ffdf66').r(4,b-14,1,1,'fffbe2'); return l.ink()
def velas3(f,n):
    l=L(18,18); [l.r(x,17-h,3,h-1,'d8c8a4').r(x,17-h,1,h-1,'f8eed4').r(x+2,17-h,1,h-1,'a89470').r(x+1,17-h-2-((f+x)%n==0),1,2+((f+x)%n==0),'ffb03c').r(x+1,17-h-1,1,1,'fff2b0') for x,h in((2,7),(7,11),(12,8))]; l.r(1,16,16,1,IRON[2]).r(1,16,11,1,IRON[3]); return l.ink()
# ---------------------------------------------------------------- luz
def caja(l,c,y,T,g):
    """la linterna: tejadillo, cristal con su nucleo claro y base"""
    l.r(c-1,y,2,1,T[4]).r(c-2,y+1,4,1,T[3]).r(c-4,y+2,8,1,T[4]).r(c+1,y+2,3,1,T[2]); l.r(c-3,y+3,6,7,g).r(c-1,y+4,3,4,'fffbe2').r(c-3,y+3,1,7,T[2]).r(c+2,y+3,1,7,T[1]); l.r(c-4,y+10,8,1,T[3]).r(c-3,y+11,6,1,T[1])
def farola(T,g,h=38,W=14):
    l=L(W,h); c=W//2; caja(l,c,1,T,g); l.r(c-1,13,2,h-17,IRON[2]).r(c-1,13,1,h-17,IRON[4]).r(c-2,16,4,1,IRON[3]).r(c-2,h-9,4,1,IRON[3]); l.torno(c,h-4,[2,3,4],IRON); return l.ink()
def farolito(rid):
    st=STYLE[rid]; T=R5(st['trim']); F=hx(st['flag2']); l=L(20,30); caja(l,10,1,T,hx(st['glow'])); l.r(9,13,2,10,IRON[2]).r(9,13,1,10,IRON[4])
    for y,(a,b) in enumerate(((5,15),(3,17),(2,18),(2,18),(2,18),(3,17),(4,16))): l.r(a,22+y,b-a,1,'2f7038' if y>4 else '43923f'); l.r(a+1,22+y,max(0,(b-a)//2-1),1,'62b04a') if y in(1,2) else 0
    [l.r(x,y,2,2,c).r(x,y,1,1,'ffffff') for x,y,c in((4,24,F),(8,26,'f0ecd8'),(12,23,'f0ecd8'),(14,26,F))]; return l.ink()
# ---------------------------------------------------------------- piedra
def columna(rid):
    st=STYLE[rid]; S=R5(st['wood' if rid=='valgrimm' else 'stone']); T=R5(st['trim']); l=L(24,50); c=12
    l.torno(c,8,[7]*34,S); [l.r(x,9,1,32,S[1]) for x in(c-3,c+1,c+4)]; l.r(5,8,14,1,S[0])                                       # estrias
    l.torno(c,5,[8,9,9],S); l.r(1,2,22,3,T[2]).r(1,2,22,1,T[4]).r(1,4,22,1,T[1]); l.torno(c,42,[8,9],S); l.r(2,44,20,5,S[2]).r(2,44,20,1,S[4]).r(2,48,20,1,S[1]).r(18,45,4,3,S[1])
    if rid in('valgrimm','noxheim'): [l.r(5,y,14,2,T[2]).r(5,y,14,1,T[4]) for y in(17,31)]
    elif rid=='ytzala': [l.r(5,y,14,6,T[2]).r(5,y,14,1,T[4]).r(8,y+2,2,2,INK).r(14,y+2,2,2,INK).r(10,y+5,4,1,INK) for y in(14,28)]
    return l.ink()
def estatua(rid,k):
    """un rey de piedra con su capa, sobre el pedestal; del tamano de un hombre"""
    st=STYLE[rid]; S=R5(st['stone']); T=R5(st['trim']); B=R5('d8d0c0' if rid=='aurelith' else '9aa4b2'); l=L(32,50); c=16
    l.r(5,36,22,9,S[2]).r(5,36,22,1,S[4]).r(5,37,5,8,S[3]).r(22,37,5,8,S[1]).r(3,45,26,4,S[2]).r(3,45,26,1,S[4]).r(3,48,26,1,S[1]); l.r(11,39,10,4,T[2]).r(11,39,10,1,T[4]).r(13,41,6,1,T[0])
    for y in range(17,36): w=5+(y-17)*3//18; l.r(c-w-1,y,2*w+2,1,B[1]).r(c-w-1,y,2,1,B[3])                                         # capa
    l.r(12,18,8,11,B[2]).r(12,18,3,11,B[4]).r(18,18,2,11,B[1]); l.r(11,29,10,1,T[3]); l.r(12,30,8,6,B[2]).r(12,30,3,6,B[3]).r(15,30,1,6,B[0]).r(16,30,1,6,B[1])       # pecho, cinto, faldon
    l.r(9,17,14,2,B[3]).r(9,17,6,1,B[4]).r(9,19,3,3,B[3]).r(20,19,3,3,B[1])                                                            # hombros
    l.r(13,9,6,7,B[3]).r(13,9,2,7,B[4]).r(17,9,2,7,B[2]).r(14,16,4,1,B[1]).r(14,11,1,1,INK).r(17,11,1,1,INK).r(14,13,4,3,B[2]).r(14,13,2,2,B[4]).r(15,14,2,1,B[0])       # cara y barba
    l.r(12,7,8,2,T[3]).r(12,8,8,1,T[1]); [l.r(x,5,1,2,T[4]) for x in(12,15,16,19)]
    if k==0: l.r(10,22,2,5,B[3]).r(20,22,2,4,B[1]).r(21,25,2,2,B[2]); l.r(23,8,2,17,B[4]).r(24,8,1,17,B[2]).r(23,7,1,1,B[4]).r(21,25,6,1,T[3]).r(23,26,2,4,T[1]).r(23,30,2,1,T[4])
    elif k==1:
        l.r(20,22,2,5,B[1]); l.r(25,9,1,27,B[2]).r(24,6,3,3,B[4]).r(25,5,1,1,B[4]); E=(8,8,8,8,8,6,4,2)
        for y,w in enumerate((8,8,8,8,8,8,6,6,4,2)): l.r(9-w//2,20+y,w,1,T[2]).r(9-w//2,20+y,max(1,w//3),1,T[4])
        l.r(5,20,8,1,T[4]).r(8,22,2,5,B[4]).r(7,23,4,1,B[4])
    else: l.r(20,22,2,5,B[1]).r(9,22,2,3,B[3]); g=hx(st['glow']); l.r(7,9,1,27,B[3]).r(8,9,1,27,B[1]).r(6,8,4,1,T[3]); l.r(6,3,4,5,g).r(7,2,2,7,g).r(7,4,2,2,'ffffff')
    return l.ink()
def campana(rid,f,n):
    st=STYLE[rid]; W=R5(st['wood']); T=GOLD; l=L(44,54); a=math.sin(f/n*math.tau)*.36
    for x in(4,37): l.r(x,6,3,47,W[2]).r(x,6,1,47,W[4]).r(x+2,6,1,47,W[1])
    l.r(2,2,40,4,W[2]).r(2,2,40,1,W[4]).r(2,5,40,1,W[1]); [l.r(7+i,6+i if 0 else 11-i,1,2,W[1]) and l.r(36-i,11-i,1,2,W[1]) for i in range(6)]
    HW=(2,3,4,5,5,6,6,6,7,7,7,8,8,9,10,11,11)
    l.r(20+int(round(math.sin(a)*22)),24,4,3,T[1]).r(20+int(round(math.sin(a)*22)),24,2,2,T[3])
    for j,w in enumerate(HW):
        cx=22+math.sin(a)*(j+2)
        for x in range(-w,w): u=(x+.5)/w; l.r(int(round(cx))+x,7+j,1,1,T[4] if -.62<u<-.38 else T[3] if u<.1 else T[2] if u<.6 else T[1])
        if j in(12,15): l.r(int(round(cx))-w,7+j,2*w,1,T[1])
    return l.ink()
def letrero(rid):
    W=R5(STYLE[rid]['wood']); l=L(24,26); l.r(11,13,3,12,W[1]).r(11,13,1,12,W[3]); l.r(2,2,20,11,W[2]).r(2,2,20,1,W[4]).r(2,12,20,1,W[1]).r(2,5,20,1,W[3]).r(2,9,20,1,W[1]); l.r(5,4,12,1,W[0]).r(5,7,14,1,W[0]).r(5,10,9,1,W[0]); [l.r(x,y,1,1,'9a9eb4') for x in(3,20) for y in(3,11)]; return l.ink()
def espanta(rid):
    F=R5(STYLE[rid]['flag']); l=L(26,34); P=GOLD; l.r(12,25,2,8,WOOD[2]).r(12,25,1,8,WOOD[3]); l.r(2,15,22,2,WOOD[2]).r(2,15,22,1,WOOD[3])
    l.r(8,14,10,12,F[2]).r(8,14,3,12,F[3]).r(15,14,3,12,F[1]).r(5,14,3,4,F[3]).r(18,14,3,4,F[1]).r(8,20,10,1,WOOD[1]).r(12,20,2,1,P[3]); l.r(9,22,3,3,P[2]).r(9,22,3,1,P[3]); [l.r(x,26,1,2,P[3]) for x in(8,10,13,16)]; [l.r(x,18,1,1,P[3]) for x in(5,7,18,20)]
    l.r(9,7,8,7,'e4c488').r(9,7,3,7,'f4dca8').r(15,8,2,6,'b8925c').r(11,9,1,1,INK).r(14,9,1,1,INK).r(11,12,4,1,INK).r(9,13,8,1,'b0503c'); l.r(5,6,16,1,'a87430').r(5,6,9,1,'d8a848').r(9,2,8,4,'d8a848').r(9,2,3,4,'f0c868').r(15,3,2,3,'a87430').r(9,5,8,1,F[1]); return l.ink()
def totem():
    C=(('123e3c','1c6058','2f8c80','4cb8a4','90e4cc'),('4a1420','742030','a43444','cc5058','f08c84'),GOLD); l=L(18,46)
    for i in range(4):
        c=C[(0,1,2,0)[i]]; y=1+i*11; l.r(3,y,12,11,c[2]).r(3,y,3,11,c[3]).r(13,y,2,11,c[1]).r(3,y,12,1,c[4]).r(3,y+10,12,1,c[0]); l.r(5,y+3,3,3,'f8f0d8').r(10,y+3,3,3,'f8f0d8').r(6,y+4,1,2,INK).r(11,y+4,1,2,INK).r(5,y+2,3,1,c[0]).r(10,y+2,3,1,c[0]); l.r(8,y+4,2,3,c[3]).r(9,y+4,1,3,c[1]); l.r(5,y+8,8,1,INK); [l.r(x,y+8,1,1,'f8f0d8') for x in((6,11) if i%2 else (7,10))]
    for s in(1,15): l.r(s,4,2,6,GOLD[2]).r(s,4,2,1,GOLD[4])
    return l.ink()
# ---------------------------------------------------------------- lo que recupera su dibujo fino
FINO='pajarera banco bandera estandarte maceta arcon arco colmena columpio glorieta lena mesa parterre rosal seto0 seto1 topiario valla tendedero fuente puesto0 puesto1 puesto2 puesto3 banquete mesa_mapa tesoro vidriera cortina cama_real reja escritorio orbe trono escudo'.split()
def suelto(im):
    """sin trocitos flotando: solo la pieza grande"""
    a=np.array(im); m=a[...,3]>0; v=np.zeros(m.shape,int); k=0; T={}
    for y,x in zip(*np.where(m)):
        if v[y,x]: continue
        k+=1; st=[(y,x)]; v[y,x]=k; T[k]=0
        while st:
            b,c=st.pop(); T[k]+=1
            for d,e in((b+1,c),(b-1,c),(b,c+1),(b,c-1)):
                if 0<=d<m.shape[0] and 0<=e<m.shape[1] and m[d,e] and not v[d,e]: v[d,e]=k; st.append((d,e))
    a[v!=max(T,key=T.get)]=0; return Image.fromarray(a)
def reino(rid):
    P=FRIO if rid=='noxheim' else FUEGO; st=STYLE[rid]; o=dict(brasero=tl([brasero(f,5,P) for f in range(5)],20,36),farola=tl([farola(R5(st['trim']),hx(st['glow']))],16,48),farolito=tl([farolito(rid)],20,34),columna=tl([columna(rid)],26,76),campana=tl([campana(rid,f,6) for f in range(6)],46,76),letrero=tl([letrero(rid)],24,42),espantapajaros=tl([espanta(rid)],26,40))
    for k in range(3): o[f'estatua{k}']=tl([estatua(rid,k)],36,66)
    for n in FINO:
        p=ANTES+f'Reinos/{rid}/{n}.bytes'
        p=q if os.path.exists(q:=ANTES+f'Assets/Game/Resources/Reinos/{rid}/{n}.bytes') else p
        if os.path.exists(p): o[n]=Image.open(p).convert('RGBA')
    if 'tesoro' in o: o['tesoro']=suelto(o['tesoro'])
    return o
def mundo():
    o={}
    def put(p,fr):
        im=Image.open(A+p); a=np.array(im.convert('RGBA')); w=im.width//len(fr); ys=np.where((a[...,3]>60).any(1))[0]; dy=im.height-1-ys.max(); h=fr[0].a.shape[0]; o[p]=tl(fr,w,im.height,min(dy,im.height-h))
    for p in('Art/World/Castle/','Game/Resources/CastleDecor/'): put(p+'castle_torch_anim_16x32.png',[antorcha(f,4,20,pared=True) for f in range(4)]); put(p+'castle_candles_anim_18x20.png',[velas3(f,3) for f in range(3)])
    put('Art/Props/prop_torch_anim_16x32.png',[antorcha(f,4,23) for f in range(4)]); put('Art/World/Props/torch_anim_16x34.png',[antorcha(f,8,23) for f in range(8)]); put('Art/World/Catacombs/torch_anim_16x16.png',[antorcha16(f,4) for f in range(4)])
    put('Game/Resources/Keeps/brazier_anim_20x32.png',[brasero(f,4) for f in range(4)])
    def frio(M,w=18): l=brasero(0,1,M=M,on=False,w=w); l.a=l.a[12:]; l.h=l.a.shape[0]; return l
    put('Game/Resources/Keeps/brazier_off.png',[frio(IRON)]); put('Art/World/Catacombs/brazier.png',[frio(IRON,16)])
    put('Art/World/Arena/arena_braziers_18x22.png',[frio(m) for m in(('1c1630','2e2450','463a78','6858a8','a08ce0'),GOLD,('3a1018','601c28','8c3038','b84c50','e88880'),('2a1a14','442a20','684634','8c6448','b89068'),('142a40','20446c','346a9c','5494c8','98d0f4'))])
    put('Game/Resources/South/Art/totem.png',[totem()]); put('Art/External/CuteFantasy/cf_lamp.png',[farola(IRON,'ffd060',38,12 if 0 else 14)]); put('Game/Resources/South/Art/lamp.png',[farola(GOLD,'ffe08c',36)]); put('Art/Props/prop_lantern_post_16x32.png',[farola(WOOD,'ffd060',28)])
    for p in('Art/World/Interiors/Furniture/candle_anim_10x24.png','Game/Resources/Homestead/mueble_candle_anim_10x24.png'): put(p,[vela(f,6) for f in range(6)])
    for p in('Game/Resources/South/Art/ruin_column.png','Game/Resources/South/Art/ruin_column_b.png','Art/World/Structures/ruin_pillar.png','Art/World/Structures/shrine_statue.png'): o[p]=Image.open(ANTES+'mundo/'+p).convert('RGBA')
    return o
def afina(im):
    """el mismo dibujo de 2x2 con el pixel del heroe: las escaleras se redondean (Scale2x) y las lineas oscuras quedan en 1 px"""
    a=np.array(im.convert('RGBA')); a[a[...,3]==0]=0; best=max(((oy,ox) for oy in(0,1) for ox in(0,1)),key=lambda o:(lambda b:((b[::2,::2]==b[1::2,1::2])&(b[::2,::2]==b[1::2,::2])).mean())(a[o[0]:,o[1]:].view(np.uint32)[...,0][:(a.shape[0]-o[0])//2*2,:(a.shape[1]-o[1])//2*2])); oy,ox=best
    v=a.view(np.uint32)[...,0][oy::2,ox::2]; v=v[:(a.shape[0]-oy)//2,:(a.shape[1]-ox)//2]; q=np.pad(v,1); P=q[1:-1,1:-1]; U,Dn,Lf,Rt=q[:-2,1:-1],q[2:,1:-1],q[1:-1,:-2],q[1:-1,2:]; o=np.repeat(np.repeat(P,2,0),2,1).copy()
    for (dy,dx),X,Y,Z,W in(((0,0),Lf,U,Rt,Dn),((0,1),U,Rt,Dn,Lf),((1,0),Dn,Lf,U,Rt),((1,1),Rt,Dn,Lf,U)): m=(X==Y)&(X!=W)&(Y!=Z); o[dy::2,dx::2]=np.where(m,X,P)
    r=a.copy(); r[...]=0; z=np.ascontiguousarray(o).view(np.uint8).reshape(*o.shape,4); r[oy:oy+z.shape[0],ox:ox+z.shape[1]]=z
    def osc(r): return (r[...,3]>0)&(r[...,:3].max(-1)<48)
    d=osc(r); al=np.pad(r[...,3]>0,1); fuera=~(al[:-2,1:-1]&al[2:,1:-1]&al[1:-1,:-2]&al[1:-1,2:]); r[d&fuera]=0
    for _ in range(3):
        d=osc(r); q=np.pad(r[...,3]>0,1); f2=~(q[:-2,1:-1]&q[2:,1:-1]&q[1:-1,:-2]&q[1:-1,2:]); c=np.pad((r[...,3]>0)&~d,1); cerca=np.zeros_like(d)
        for dy in(0,1,2):
            for dx in(0,1,2): cerca|=c[dy:dy+d.shape[0],dx:dx+d.shape[1]]
        r[d&f2&~cerca]=0                          # contorno de fuera: una fila menos
    H,W=d.shape; d=osc(r)
    for y in range(H-1,0,-1):                                                                                                       # lineas de dentro de 2 px: se queda la de arriba
        for x in range(W-1):
            if d[y,x] and d[y-1,x] and not(y>1 and d[y-2,x]) and y+1<H and r[y+1,x,3] and not d[y+1,x]: r[y,x]=r[y+1,x]
    d=osc(r)
    for x in range(W-2,0,-1):
        for y in range(H):
            if d[y,x] and d[y,x-1] and not(x>1 and d[y,x-2]) and r[y,x+1,3] and not d[y,x+1]: r[y,x]=r[y,x+1]
    return Image.fromarray(r)
def senal(flecha):
    W=WOOD; l=L(26,26); l.r(12,13,3,12,W[1]).r(12,13,1,12,W[3]); l.r(2,2,20,11,W[3]).r(2,2,20,1,W[4]).r(2,12,20,1,W[1]).r(2,8,20,1,W[2])
    if flecha: [l.r(21+i,2+i,1,11-2*i,W[3] if i<4 else W[2]) for i in range(1,5)]
    l.r(5,5,12 if flecha else 14,1,W[0]).r(5,10,9,1,W[0]); [l.r(x,y,1,1,'9a9eb4') for x in(3,20) for y in(3,11)]; return l.ink()
def resto():
    o={}
    for k in('ice','rock','toxic'): p=f'Game/Resources/CaveMouth/cave_mouth_{k}.png'; o[p]=C.fina(Image.open(FUENTE(p)),3,C.nieve if k=='ice' else C.musgo)
    for p in('Game/Resources/HellFx/craneo.png','Game/Resources/South/Art/minehead.png'): o[p]=afina(Image.open(FUENTE(p)))
    o['Game/Resources/HellFx/cartel.png']=Image.open(ANTES+'Assets/Game/Resources/HellFx/cartel.png').convert('RGBA')
    for p,f in(('Art/World/Castle/castle_sign.png',0),('Art/World/Castle/castle_sign_arrow.png',1)): im=Image.open(A+p); o[p]=tl([senal(f)],im.width,im.height)
    return o
GORDO='G:/ERYNDOR_video/arte_antes/gordo_2x2/'
def FUENTE(p): return GORDO+p if os.path.exists(GORDO+p) else A+p                # siempre desde el de 2x2 guardado, para poder repetirlo
if __name__=='__main__':
    M={**mundo(),**resto()}; R={r:reino(r) for r in IDS}; m=sys.argv[1]
    if m!='ya': np.save(m+'.npy',np.array([0])); os.remove(m+'.npy'); import pickle; pickle.dump((M,R),open(m+'.pkl','wb')); print(len(M),sum(len(v) for v in R.values()))
    else:
        n=0
        for p,im in M.items():
            assert Image.open(A+p).size==im.size,p; b=GORDO+p; os.makedirs(os.path.dirname(b),exist_ok=True); os.path.exists(b) or shutil.copy(A+p,b); im.save(A+p)
        for r,d in R.items():
            for k,im in d.items():
                q=A+f'Game/Resources/Reinos/{r}/{k}.bytes'
                if os.path.exists(q): assert Image.open(q).size==im.size,(k,im.size); b=GORDO+f'Reinos/{r}/{k}.bytes'; os.makedirs(os.path.dirname(b),exist_ok=True); os.path.exists(b) or shutil.copy(q,b); im.save(q,'PNG'); n+=1
        print(len(M),n)
