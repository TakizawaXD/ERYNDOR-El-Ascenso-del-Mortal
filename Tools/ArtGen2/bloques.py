"""Cuevas y carteles con el lenguaje de los personajes (2026-12-29): bloques grandes, tonos planos, contorno negro, sin ruido ni rayas.
Uso: python Tools/ArtGen2/bloques.py [vista.png]"""
import os,sys,numpy as np
from PIL import Image
A=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/'); R=A+'Game/Resources/'
INK=(31,26,26); hx=lambda h:tuple(int(h[i:i+2],16) for i in(0,2,4))
G_=2      # grosor: cada pixel del dibujo son 2x2 del juego (2026-12-29, "quiero que los pixeles sean gruesos"). Las medidas se siguen dando en pixeles del juego
class Hoja:
    """el dibujo en rejilla gorda; .a lo devuelve a tamaño de juego"""
    def __init__(s,w,h): s.w,s.h=w,h; H,W=-(-h//G_),-(-w//G_); s.q=np.zeros((H,W,4),np.uint8); s.Y,s.X=(np.mgrid[0:H,0:W]+.5)*G_; s.Yb,s.Xb=s.Y,s.X
    @property
    def a(s): return np.repeat(np.repeat(s.q,G_,0),G_,1)[:s.h,:s.w].copy()
    def rect(s,x,y,w,h,c):
        f=lambda v:int(np.floor(v/G_+.5)); x0,y0=f(x),f(y); s.q[max(0,y0):max(0,y0+max(1,f(h))),max(0,x0):max(0,x0+max(1,f(w)))]=(*hx(c),255)
    def outline(s): m=s.q[...,3]>0; s.put(s.edge(m),INK); return s
class P(Hoja):
    def put(s,m,c): s.q[m]=(*(hx(c) if isinstance(c,str) else c),255)
    def edge(s,m): n=np.zeros_like(m); n[1:]|=m[:-1]; n[:-1]|=m[1:]; n[:,1:]|=m[:,:-1]; n[:,:-1]|=m[:,1:]; return n&~m
    def rock(s,cx,cy,rx,ry,p,k=2.6,moss=None,cut=0):
        """una roca: silueta casi cuadrada, cara clara arriba a la izquierda, canto oscuro abajo a la derecha, una muesca"""
        f=lambda x,y,q=1.: np.abs((x-cx)/(rx*q))**k+np.abs((y-cy)/(ry*q))**k
        m=f(s.X,s.Y)<=.93      # sin puntas de un solo pixel
        if cut: m&=(s.X-cx)/rx+(s.Y-cy)/ry<1.35
        s.put(s.edge(m),INK); s.put(m,p[1])
        t=(s.Xb-cx)/rx*.55+(s.Yb-cy)/ry; s.put(m&(t>.5),p[0]); s.put(m&(t<-.42),p[2]); s.put(m&(t<-.95)&(s.Yb<cy-ry*.45),p[3])
        if min(rx,ry)>5: q=m&(np.abs(s.Xb-(cx+rx*.3))<1.1)&(np.abs(s.Yb-(cy+ry*.05))<2.1); s.put(q,p[0])
        if moss:
            g=m&(s.Yb<cy-ry*.55+((s.Xb//4)%2)*2); s.put(g,moss[0]); s.put(g&(s.Yb<cy-ry*.82),moss[1])
        return m
    def rows(s,x0,y0,rows,pal):
        for y,r in enumerate(rows):
            for x,c in enumerate(r):
                if c!='.': s.q[y0//G_+y,x0//G_+x]=(*(INK if c=='k' else hx(pal[c])),255)
SK=dict(
 rock=(('4a4048','6d5f62','8f7f7c','b3a297'),('4f7a34','7fa848'),('120e14','241c24')),
 ice=(('3f5f8c','6c95bd','a3cbe3','e6f6fb'),('cfe8f4','ffffff'),('0c1626','1c3048')),
 toxic=(('38402c','566040','78854f','a0aa66'),('58a030','a4e048'),('0a120a','1a2a16')))
def mouth(kind):
    c=P(96,72); p,moss,dk=SK[kind]; g=70
    M=lambda *a,**k:c.rock(*a,p,**k)
    # fondo: tres peñas; delante: jambas, dintel y pies
    M(48,22,17,15,moss=moss); M(29,34,14,16,moss=moss); M(67,34,14,16,moss=moss); M(19,50,12,14,moss=moss); M(77,50,12,14,moss=moss)
    d=(np.abs((c.X-48)/12.5)**2.6+np.clip((46-c.Y)/11,0,9)**2.6<=1)&(c.Y<g); c.put(c.edge(d),INK); c.put(d,dk[0]); c.put(d&(c.Yb>g-8)&(np.abs(c.Xb-48)<10),dk[1])
    M(33,59,6,9); M(63,59,6,9); M(33,44,6,7,cut=0); M(63,44,6,7); M(40,34,7,5); M(56,34,7,5); M(48,31,6,6,moss=moss)
    M(13,63,10,7); M(83,63,10,7); M(24,65,6,5); M(72,65,6,5)
    if kind=='rock':
        for x,h in((42,5),(47,3),(53,6)): c.rect(x,39,2,h,p[1]); c.rect(x,39+h,1,1,p[0])
    if kind=='ice':
        for x,h in((39,5),(43,9),(47,5),(51,8),(55,4)): c.rect(x,38,2,h,'e6f6fb'); c.rect(x,38+h,1,2,'e6f6fb')
    if kind=='toxic':
        for x,h in((41,6),(47,10),(54,5)): c.rect(x,38,2,h,'a4e048'); c.rect(x,38+h,1,2,'d8ff7a')
        c.rect(38,g-3,20,3,'58a030'); c.rect(40,g-3,6,1,'d8ff7a'); c.rect(50,g-3,4,1,'d8ff7a')
    k=g//G_; c.q[k:]=0; m=c.q[...,3]>0; b=np.zeros_like(m); b[k-1]=m[k-1]; c.put(b,INK)
    return c.a
W4=('5a3a22','8a5a34','b07c48','d2a468')
def board(c,x,y,w,h,pal,marks,arrow=False,nails=True):
    c.rect(x,y,w,h,pal[1]); c.rect(x,y,w,2,pal[2]); c.rect(x,y+h-2,w,2,pal[0]); c.rect(x,y,1,h,pal[2])
    if arrow: t=np.abs(c.Y-(y+h/2)); m=(c.X>x+w)&(c.X<x+w+h/2-t+1)&(t<h/2); c.put(m,pal[1]); c.put(m&(c.Y<y+2),pal[2]); c.put(m&(c.Y>y+h-2),pal[0])
    for a,b,l in marks: c.rect(x+a,y+b,l,2,INKW)
INKW='2a1a14'
def post(c,x,y,h,pal,w=4): c.rect(x,y,w,h,pal[1]); c.rect(x,y,1,h,pal[2]); c.rect(x+w-1,y,1,h,pal[0])
def letrero(pal):
    """el cartel del camino: 24 de alto, a la altura de la cara"""
    c=P(24,42); post(c,10,20,21,pal); board(c,2,20,20,14,pal,((4,4,12),(4,8,8))); return c.outline().a
def infierno(fr):
    """craneo pequeño y poste corto; en el segundo dibujo le brillan mas los ojos"""
    c=P(40,40); q=('4a241c','743a26','9c5630','c47c44'); post(c,16,22,16,q); board(c,4,18,24,14,q,((4,4,16),(4,8,10)),True)
    c.rows(12,8,['.WWW.','WWWWW','WeWeW','.WwW.'],dict(W='e8dcc0',w='b8a47c',e='ff7a20' if not fr else 'ffc050')); return c.outline().a
def castillo(arrow):
    c=P(27,28 if not arrow else 27); h=c.h; post(c,10,12,14,W4); board(c,2,4,16 if arrow else 22,14,W4,((4,6,10),) if arrow else ((4,4,14),(4,8,8)),arrow); return c.outline().a
def pajarera(pal,roof):
    c=P(18,48); post(c,7,32,15,pal,3)
    c.rect(4,23,10,10,pal[1]); c.rect(4,23,2,10,pal[2]); c.rect(12,23,2,10,pal[0]); c.rect(7,26,4,4,'1f1a1a'); c.rect(6,31,6,1,pal[3])
    for i in range(4): c.rect(2+i,22-i,14-2*i,1,roof[1] if i<2 else roof[2])
    return c.outline().a
def mina():
    c=P(64,58); p=('6a2c22','9c4630','c0653f','e08c58'); M=lambda *a,**k:c.rock(*a,p,**k); g=56
    M(32,18,15,12); M(17,31,12,14); M(47,31,12,14); M(12,46,10,10); M(52,46,10,10); c.rect(21,28,22,g-28,'140c10'); c.rect(23,g-6,18,2,'4a3a3a')
    for x in(26,31,36): c.rect(x,g-7,2,4,'8a6a4a')
    for x in(19,41): post(c,x,28,g-28,W4,4)
    c.rect(17,24,30,5,W4[1]); c.rect(17,24,30,2,W4[2]); c.rect(17,28,30,1,W4[0]); k=g//G_; c.q[k:]=0; c.outline(); return c.a
def main(view=None):
    sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'../reinos')); from arte import STYLE,ramp
    out={R+f'CaveMouth/cave_mouth_{k}.png':mouth(k) for k in SK}
    out[A+'Art/World/Structures/entrance_cave.png']=None; del out[A+'Art/World/Structures/entrance_cave.png']
    out[R+'HellFx/cartel.png']=np.concatenate([infierno(0),infierno(1)],1); out[A+'Art/World/Castle/castle_sign.png']=castillo(False); out[A+'Art/World/Castle/castle_sign_arrow.png']=castillo(True); out[R+'South/Art/minehead.png']=mina()
    for k,st in STYLE.items():
        h=lambda t:tuple('%02x%02x%02x'%tuple(int(v) for v in x[:3]) for x in t); w=h(ramp(st['wood'],4,.5,1.2)); r=h(ramp(st['roof'],4,.5,1.2)); out[R+f'Reinos/{k}/letrero.bytes']=letrero(w); out[R+f'Reinos/{k}/pajarera.bytes']=pajarera(w,r)
    if view:
        Z=5; S=Image.new('RGB',(1560,900),(74,104,70)); x=y=5; rh=0
        for n,a in list(out.items())[:12]:
            q=Image.fromarray(a); q=q.resize((q.width*Z,q.height*Z),0)
            if x+q.width>1560: x=5; y+=rh+5; rh=0
            S.paste(q,(x,y),q); x+=q.width+5; rh=max(rh,q.height)
        S.save(view); return
    for n,a in out.items(): Image.fromarray(a).save(n,'PNG')
if __name__=='__main__': main(sys.argv[1] if len(sys.argv)>1 else None)
