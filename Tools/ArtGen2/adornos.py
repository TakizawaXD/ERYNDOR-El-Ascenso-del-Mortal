"""Antorchas, faroles, braseros, columnas, estatuas y muebles de los reinos en pixel gordo (2026-12-29): cada pixel del dibujo son 2x2 del juego y las alturas salen del heroe
(18 px; una persona, 21): el brasero le llega a la frente, el farol son dos heroes, la columna y la estatua no llegan a tres. El lienzo mide lo de siempre, asi que nada se mueve de sitio.
Uso: python Tools/ArtGen2/adornos.py [vista.png]     (sin vista, escribe). Las piezas de partida se leen de la copia ANTES si existe, para poder repetirlo sin encoger dos veces."""
import os,sys,math,shutil,numpy as np
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); A=os.path.abspath(H+'/../../Assets')+'/'; sys.path.insert(0,os.path.abspath(H+'/../reinos'))
from arte import STYLE,IDS,ramp,hx
ANTES='G:/ERYNDOR_video/arte_antes/'; INK=(26,20,28)
class L:
    """lienzo en pixeles gordos"""
    def __init__(s,w,h): s.w,s.h=w,h; s.a=np.zeros((h,w,4),np.uint8)
    def r(s,x,y,w,h,c):
        x,y=int(x),int(y); s.a[max(0,y):max(0,y+h),max(0,x):max(0,x+w)]=(*(hx(c) if isinstance(c,str) else c),255); return s
    def rows(s,x0,y0,rows,pal):
        for y,l in enumerate(rows):
            for x,c in enumerate(l):
                if c in pal: s.r(x0+x,y0+y,1,1,pal[c])
        return s
    def ink(s):
        m=s.a[...,3]>0; n=np.zeros_like(m); n[1:]|=m[:-1]; n[:-1]|=m[1:]; n[:,1:]|=m[:,:-1]; n[:,:-1]|=m[:,1:]; s.a[n&~m]=(*INK,255); return s
def big(l,W,Hh,dy=0,top=False):
    """a tamaño de juego, centrado y apoyado abajo (o colgado de arriba) en su lienzo de siempre"""
    b=np.repeat(np.repeat(l.a,2,0),2,1); o=np.zeros((Hh,W,4),np.uint8); h,w=b.shape[:2]; x=(W-w)//2; y=dy if top else Hh-h-dy; sx,sy=max(0,-x),max(0,-y); h2,w2=min(h-sy,Hh-max(0,y)),min(w-sx,W-max(0,x)); o[max(0,y):max(0,y)+h2,max(0,x):max(0,x)+w2]=b[sy:sy+h2,sx:sx+w2]; return o
def fire(l,cx,base,w,h,f,pal=('d8402c','ff8c28','ffd44c','fff6c0')):
    """llama de cuatro tonos planos; la punta se mece"""
    for x in range(w):
        u=abs(x+.5-w/2)/(w/2); hh=int(round(h*(1-u)**.75+(.9*math.sin(f*2.5+x*1.9) if u<.9 else 0)))
        for q in range(max(1,hh)):
            k=q/max(1,h); lean=int(round(math.sin(f*1.57)*k*1.2)); c=0 if u>.72 or q>=hh-1 else 1 if u>.45 or k>.55 else 2; c=3 if c==2 and k<.22 else c; l.r(cx-w//2+x+lean,base-1-q,1,1,pal[c])
IRON=('2c2a38','484658','6c6a80','a09eb4'); WOOD=('4a2c1c','74482c','a06c40','c89458'); COLD=('5a3cc8','8c6cf0','c0a8ff','f4ecff')
def flame(rid): return ('8a2440','e0486c','ff9c8c','fff0dc') if rid=='noxheim' else ('d8402c','ff8c28','ffd44c','fff6c0')
# ------------------------------------------------------------ piezas dibujadas
def brasero(f,pal,m=IRON,on=True):
    l=L(10,14); l.r(4,9,2,3,m[1]).r(3,12,4,1,m[1]).r(3,12,1,1,m[2]); l.r(1,6,8,1,m[3]).r(1,7,8,1,m[1]).r(2,8,6,1,m[0]).r(2,7,2,1,m[2])
    if on: fire(l,5,6,6,5,f,pal)
    return l.ink()
def farola(rid):
    st=STYLE[rid]; T=ramp(st['trim']); g=hx(st['glow']); l=L(8,19); l.r(3,8,2,9,IRON[1]).r(3,8,1,9,IRON[2]).r(2,17,4,1,IRON[1]); l.r(1,2,6,1,T[4]).r(3,1,2,1,T[3]); l.r(2,3,4,4,g).r(3,4,2,2,'fffbe0').r(2,7,4,1,T[2]); return l.ink()
def farolito(rid):
    st=STYLE[rid]; T=ramp(st['trim']); g=hx(st['glow']); F=hx(st['flag2']); l=L(10,15); l.r(4,7,2,5,IRON[1]).r(4,7,1,5,IRON[2]); l.r(2,1,6,1,T[4]).r(3,2,4,4,g).r(4,3,2,2,'fffbe0').r(3,6,4,1,T[2]); l.r(1,11,8,3,'3f8a3c').r(2,10,6,1,'68b44c').r(1,13,8,1,'28602c'); [l.r(x,y,1,1,c) for x,y,c in ((2,11,F),(5,12,'f4f4ec'),(7,11,F))]; return l.ink()
def columna(rid):
    st=STYLE[rid]; S=ramp(st['wood' if rid=='valgrimm' else 'stone']); T=ramp(st['trim']); l=L(12,25); l.r(3,4,6,17,S[3]).r(3,4,2,17,S[5]).r(7,4,2,17,S[2]); l.r(1,1,10,2,T[4]).r(1,2,10,1,T[2]).r(2,3,8,1,S[2]); l.r(2,21,8,1,S[4]).r(1,22,10,2,S[3]).r(1,23,10,1,S[1])
    if rid in('valgrimm','noxheim'): [l.r(3,y,6,1,T[3] if rid=='valgrimm' else S[1]) for y in(9,16)]
    elif rid=='ytzala': [l.r(3,y,6,3,T[3]).r(4,y+1,1,1,INK).r(7,y+1,1,1,INK) for y in(7,14)]
    else: l.r(5,5,1,15,S[2])
    return l.ink()
def estatua(rid,k):
    """un rey de piedra, del tamaño de un hombre, sobre su pedestal"""
    st=STYLE[rid]; S=ramp(st['stone']); T=ramp(st['trim']); B=ramp('efe9dc' if rid=='aurelith' else '9aa4b2'); l=L(16,25)
    l.r(2,18,12,5,S[3]).r(2,18,12,1,S[5]).r(12,19,2,4,S[2]).r(1,23,14,1,S[2]).r(5,20,6,2,T[4])
    l.r(5,10,6,8,B[3]).r(5,10,2,8,B[5]).r(10,10,1,8,B[1]).r(4,9,8,2,B[4]).r(4,11,1,3,B[4]).r(11,11,1,3,B[2]).r(7,14,1,4,B[1]); l.r(6,5,4,4,B[4]).r(9,5,1,4,B[2]).r(7,6,1,1,INK).r(9,6,1,1,INK); l.r(6,4,4,1,T[4]); [l.r(x,3,1,1,T[5]) for x in(6,8)]; l.r(9,3,1,1,T[4])
    if k==0: l.r(13,4,1,12,B[5]).r(12,13,3,1,T[4]).r(13,14,1,2,T[2])
    elif k==1: l.r(1,10,4,5,T[3]).r(2,15,2,1,T[3]).r(1,10,4,1,T[5]).r(13,6,1,12,B[3])
    else: l.r(2,4,1,14,B[4]).r(1,2,3,3,hx(st['glow'])).r(2,3,1,1,'ffffff')
    return l.ink()
def campana(rid,f,n):
    st=STYLE[rid]; W=ramp(st['wood']); T=ramp('d0a03c'); l=L(22,27)
    for x in(2,18): l.r(x,4,2,22,W[2]).r(x,4,1,22,W[4])
    l.r(1,2,20,2,W[3]).r(1,2,20,1,W[5]); a=math.sin(f/n*math.tau)*.42
    for j in range(9):
        hw=2+(j>1)+(j>5)+(j>7); cx=11+math.sin(a)*(j+1.5); x0=int(round(cx-hw)); l.r(x0,4+j,2*hw,1,T[3]).r(x0,4+j,max(1,hw//2+1),1,T[5]).r(x0+2*hw-1,4+j,1,1,T[1])
    l.r(round(10+math.sin(a)*12),13,2,2,T[1]); return l.ink()
EMB=dict(leon=('.#.#.','#####','#.#.#','.###.'),sol=('#.#.#','.###.','#####','.###.','#.#.#'),luna=('.##.','##..','##..','.##.'),lobo=('#...#','#####','.#.#.','..#..'),girasol=('.#.#.','##.##','.#.#.','..#..'),jaguar=('##.##','.###.','#.#.#','.###.'))
def tela(l,x,y,w,h,rid,f=None):
    st=STYLE[rid]; F=ramp(st['flag']); T=ramp(st['trim'])
    for i in range(w):
        d=0 if f is None else int(round(math.sin(f*math.tau/6-i*.7)*min(1,i/4))); s=0 if f is None else math.cos(f*math.tau/6-i*.7); l.r(x+i,y+d,1,h,F[4 if s>.55 else 2 if s<-.55 else 3]); l.r(x+i,y+d,1,1,T[4]); l.r(x+i,y+d+h-1,1,1,T[4])
    E=EMB[st['emblem']]; ew=len(E[0]); ox=x+(w-ew)//2
    for j,row in enumerate(E):
        for i,c in enumerate(row):
            if c=='#': d=0 if f is None else int(round(math.sin(f*math.tau/6-(ox-x+i)*.7)*min(1,(ox-x+i)/4))); l.r(ox+i,y+(h-len(E))//2+j+d,1,1,T[5])
def bandera(rid,f):
    st=STYLE[rid]; W=ramp(st['wood']); T=ramp(st['trim']); l=L(18,24); l.r(2,3,1,20,W[3]).r(2,2,1,1,T[5]); tela(l,3,4,13,9,rid,f); return l.ink()
def estandarte(rid):
    st=STYLE[rid]; F=ramp(st['flag']); T=ramp(st['trim']); l=L(13,22); tela(l,2,2,9,15,rid); l.r(2,3,1,14,T[4]).r(10,3,1,14,T[4]).r(3,3,2,13,F[4]) if 0 else l.r(2,3,2,13,F[4]).r(9,3,2,13,F[2]); l.r(1,1,11,1,T[4]); l.r(3,17,7,1,F[3]).r(4,18,5,1,F[2]).r(5,19,3,1,T[4]).r(2,16,9,1,T[4]); return l.ink()
def banco(rid):
    W=ramp(STYLE[rid]['wood']); S=ramp(STYLE[rid]['stone']); l=L(18,10); l.r(1,1,16,2,W[4]).r(1,2,16,1,W[2]).r(2,3,1,1,W[1]).r(15,3,1,1,W[1]).r(1,4,16,1,W[5]).r(1,5,16,1,W[3]); [l.r(x,6,2,3,S[2]).r(x,6,1,3,S[4]) for x in(3,13)]; return l.ink()
def letrero(rid):
    W=ramp(STYLE[rid]['wood']); l=L(12,14); l.r(5,7,2,6,W[2]).r(5,7,1,6,W[3]); l.r(1,1,10,6,W[4]).r(1,1,10,1,W[5]).r(1,6,10,1,W[2]).r(3,3,6,1,W[0]).r(3,5,4,1,W[0]); return l.ink()
def maceta(rid): F=hx(STYLE[rid]['flag2']); l=L(9,12); l.r(2,8,5,3,'b8603c').r(1,7,7,1,'d8805c').r(5,8,2,3,'8a4028'); l.r(2,2,5,5,'3f8a3c').r(1,3,7,3,'3f8a3c').r(2,2,3,2,'68b44c'); [l.r(x,y,1,1,c) for x,y,c in((2,4,F),(5,3,'f4f4ec'),(6,5,F))]; return l.ink()
def antorcha(f,h=13,pal=('d8402c','ff8c28','ffd44c','fff6c0'),wall=False):
    """de mano o de pared: palo, aro de hierro y fuego; con el fuego, la altura del heroe"""
    l=L(8,h+3); b=h+1; top=b-(5 if wall else h-6); l.r(3,top,2,b-top,WOOD[2]).r(4,top,1,b-top,WOOD[1]); l.r(2,top,4,1,IRON[3]).r(2,top+1,4,1,IRON[1]); wall and l.r(2,b-2,4,1,IRON[2]); fire(l,4,top,6 if h>10 else 4,6 if h>10 else 4 if h>6 else 3,f,pal); return l.ink()
def pared16(f): l=L(8,8); l.r(3,4,2,3,WOOD[2]).r(2,3,4,1,IRON[3]).r(2,4,4,1,IRON[1]); fire(l,4,3,4,3,f); return l.ink()
def totem():
    l=L(11,22)
    for i,(c,d) in enumerate((('3aa89c','226a66'),('b03038','701c2c'),('e0b040','9c7020'),('3aa89c','226a66'))): y=1+i*5; l.r(2,y,7,5,c).r(2,y+4,7,1,d).r(8,y,1,5,d).r(3,y+1,1,1,'fff4d8').r(6,y+1,1,1,'fff4d8').r(4,y+3,2,1,INK)
    l.r(1,3,1,2,'e0b040').r(9,3,1,2,'e0b040'); return l.ink()
def espanta(rid):
    F=ramp(STYLE[rid]['flag']); l=L(13,16); l.r(6,12,1,3,WOOD[1]).r(1,8,11,1,WOOD[2]).r(4,7,5,5,F[3]).r(4,7,1,5,F[4]).r(3,8,1,2,F[3]).r(9,8,1,2,F[2]).r(5,11,1,1,WOOD[3]).r(8,12,1,1,'e8c868').r(4,12,1,1,'e8c868'); l.r(4,3,5,4,'ecd090').r(8,3,1,4,'b8924c').r(5,4,1,1,INK).r(7,4,1,1,INK).r(2,2,9,1,'c89038').r(4,1,5,1,'e8b850'); return l.ink()
def vela(f,h=8): l=L(5,h+3); l.r(1,h+1,3,1,IRON[2]).r(2,5,1,h-4,IRON[1]).r(1,4,3,1,IRON[2]).r(2,2+0,1,2,'f4ecd8'); l.r(2,1,1,1,('ffd44c','ffb03c')[f%2]); return l.ink()
def farol(h,g='ffe9a0',m=IRON): l=L(6,h); l.r(2,6,2,h-8,m[1]).r(2,6,1,h-8,m[2]).r(1,h-2,4,1,m[1]).r(1,1,4,1,m[2]).r(1,2,4,3,g).r(2,3,2,1,'ffffff').r(1,5,4,1,m[1]); return l.ink()
# ------------------------------------------------------------ lo demas: a rejilla gorda, y mas bajo si hacia falta
def engorda(im,n=1,alto=None):
    """cada cuadro a la mitad por mayoria de color (no promedia: nada se emborrona), contorno nuevo y a 2x2. alto = altura final en pixeles de juego"""
    a=np.array(im.convert('RGBA')); a[a[...,3]<110]=0; Hh,W=a.shape[:2]; w=W//n; ys,xs=np.where(np.any([a[:,i*w:(i+1)*w,3]>0 for i in range(n)],0)); x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; k=min(1,(alto or 999)/(y1-y0)); h2,w2=max(3,int(round((y1-y0)*k/2))-2),max(3,int(round((x1-x0)*k/2))-2); o=np.zeros_like(a); bot=Hh-y1
    for i in range(n):
        c=a[y0:y1,i*w+x0:i*w+x1].copy(); m=c[...,3]>0; p=np.pad(m,1); borde=m&~(p[:-2,1:-1]&p[2:,1:-1]&p[1:-1,:-2]&p[1:-1,2:]); osc=c[...,:3].max(-1)<70; c[borde&osc]=0; q=c[...,:3].astype(int); q=(q+12)//24; key=np.where(c[...,3]>0,q[...,0]*4096+q[...,1]*64+q[...,2],-1); l=L(w2+2,h2+2); H0,W0=key.shape
        for y in range(h2):
            for x in range(w2):
                ya,yb,xa,xb=int(1+y*(H0-2)/h2),max(int(1+y*(H0-2)/h2)+1,int(1+(y+1)*(H0-2)/h2)),int(1+x*(W0-2)/w2),max(int(1+x*(W0-2)/w2)+1,int(1+(x+1)*(W0-2)/w2)); z=key[ya:yb,xa:xb]; v=z[z>=0]
                if len(v)*2<z.size: continue
                u,cn=np.unique(v,return_counts=True); lum=np.array([(t//4096+t//64%64+t%64) for t in u]); t=u[np.lexsort((lum,cn))[-1]]; l.a[y+1,x+1]=(*c[ya:yb,xa:xb][z==t][0][:3],255)
        o[:,i*w:(i+1)*w]=big(l.ink(),w,Hh,bot)
    return Image.fromarray(o)
OTROS=dict(arcon=(1,20),arco=(1,46),colmena=(1,20),columpio=(1,40),glorieta=(1,76),lena=(1,18),mesa=(1,24),parterre=(1,14),rosal=(1,18),seto0=(1,18),seto1=(1,18),topiario=(1,30),valla=(1,18),tendedero=(1,32),fuente=(4,62),puesto0=(1,44),puesto1=(1,44),puesto2=(1,44),puesto3=(1,44),
 banquete=(1,38),mesa_mapa=(1,44),tesoro=(1,34),vidriera=(1,None),cortina=(1,None),cama_real=(1,44),reja=(1,None),escritorio=(1,32),orbe=(1,32),trono=(1,48),escudo=(1,24))
def reino(rid):
    P=flame(rid); T=lambda fr,W,Hh:Image.fromarray(np.concatenate([big(x,W,Hh) for x in fr],1))
    o=dict(brasero=T([brasero(f,P) for f in range(5)],20,36),farola=T([farola(rid)],16,48),farolito=T([farolito(rid)],20,34),columna=T([columna(rid)],26,76),campana=T([campana(rid,f,6) for f in range(6)],46,76),bandera=T([bandera(rid,f) for f in range(6)],36,58),banco=T([banco(rid)],40,26),letrero=T([letrero(rid)],24,42),maceta=T([maceta(rid)],18,24),espantapajaros=T([espanta(rid)],26,40))
    o['estandarte']=Image.fromarray(big(estandarte(rid),26,58,0,True)); [o.__setitem__(f'estatua{k}',T([estatua(rid,k)],36,66)) for k in range(3)]
    for n,(f,h) in OTROS.items():
        p=ANTES+f'Reinos/{rid}/{n}.bytes'
        if os.path.exists(p): o[n]=engorda(Image.open(p),f,h)
    return o
def mundo():
    """las antorchas, velas y braseros sueltos: ruta -> imagen (mismo lienzo y mismos cuadros)"""
    o={}
    def put(p,fr,top=False):
        im=Image.open(A+p); n=len(fr); a=np.array(im.convert('RGBA')); w=im.width//n; ys=np.where((a[...,3]>60).any(1))[0]; o[p]=Image.fromarray(np.concatenate([big(x,w,im.height,im.height-1-ys.max()) for x in fr],1))
    wall=[antorcha(f,9,wall=True) for f in range(4)]
    for p in('Art/World/Castle/','Game/Resources/CastleDecor/'): put(p+'castle_torch_anim_16x32.png',wall)
    put('Art/Props/prop_torch_anim_16x32.png',[antorcha(f,11) for f in range(4)]); put('Art/World/Props/torch_anim_16x34.png',[antorcha(f,11) for f in range(8)]); put('Art/World/Catacombs/torch_anim_16x16.png',[pared16(f) for f in range(4)])
    put('Game/Resources/Keeps/brazier_anim_20x32.png',[brasero(f,flame('')) for f in range(4)]); put('Game/Resources/Keeps/brazier_off.png',[brasero(0,None,on=False)]); put('Art/World/Catacombs/brazier.png',[brasero(0,None,on=False)])
    put('Art/World/Arena/arena_braziers_18x22.png',[brasero(0,None,m,False) for m in(('2a2044','42326c','6450a0','9c84d8'),('4a3214','745024','a87c3c','dcb064'),('48141c','74202c','a83c44','dc7070'),('2e1c18','4a2e24','74503c','a88060'),('1c3450','2c5480','4880b4','84bce4'))])
    put('Game/Resources/South/Art/totem.png',[totem()]); put('Art/External/CuteFantasy/cf_lamp.png',[farol(19)]); put('Game/Resources/South/Art/lamp.png',[farol(18)]); put('Art/Props/prop_lantern_post_16x32.png',[farol(14)])
    for p in('Art/World/Interiors/Furniture/candle_anim_10x24.png','Game/Resources/Homestead/mueble_candle_anim_10x24.png'): put(p,[vela(f) for f in range(6)])
    for p,n,h in(('Game/Resources/South/Art/ruin_column.png',1,46),('Game/Resources/South/Art/ruin_column_b.png',1,34),('Art/World/Structures/ruin_pillar.png',1,30),('Art/World/Structures/shrine_statue.png',1,40),('Art/World/Castle/castle_candles_anim_18x20.png',3,None),('Game/Resources/CastleDecor/castle_candles_anim_18x20.png',3,None)):
        o[p]=engorda(Image.open(p2 if os.path.exists(p2:=ANTES+'mundo/'+p) else A+p),n,h)
    return o
if __name__=='__main__':
    M=mundo(); R={r:reino(r) for r in IDS}
    if len(sys.argv)>1:
        he=Image.open(A+'Game/Jefes/../../Art/Characters/hero.png').convert('RGBA') if 0 else None; S=Image.new('RGB',(1900,1900),(84,108,84)); D=ImageDraw.Draw(S); x=y=4; h=0
        for n,im in [(f'{r[:5]} {k}',v) for r in('valtherion','noxheim') for k,v in R[r].items()]+[(k.split('/')[-1][:22],v) for k,v in M.items()]:
            a=im.resize((im.width*2,im.height*2),0)
            if x+max(100,a.width)>1895: x=4; y+=h+16; h=0
            S.paste(a,(x,y+12),a); D.text((x,y),n); D.rectangle((x-3,y+12+a.height-36,x-2,y+12+a.height),fill=(255,60,200)); x+=max(100,a.width)+8; h=max(h,a.height)
        S.crop((0,0,1900,min(1900,y+h+20))).save(sys.argv[1])
    else:
        for p,im in M.items():
            b=ANTES+'mundo/'+p; os.makedirs(os.path.dirname(b),exist_ok=True); os.path.exists(b) or shutil.copy(A+p,b); im.save(A+p)
        n=0
        for r,d in R.items():
            for k,im in d.items():
                q=A+f'Game/Resources/Reinos/{r}/{k}.bytes'
                if os.path.exists(q): assert Image.open(q).size==im.size,(k,im.size); im.save(q,'PNG'); n+=1
        print(len(M),n)
