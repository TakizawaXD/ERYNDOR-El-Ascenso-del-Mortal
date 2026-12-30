"""Monturas y animales al mismo pixel que los personajes (2026-12-29): dibujados a mano a su tamaño real, 1 pixel = 1 pixel del heroe.
Contorno casi negro, tonos planos, placas y correas. El juego ya no los encoge (AnimalSize = 1).
Uso: python Tools/ArtGen2/monturas_px.py [vista.png] -> Resources/Pets/*_mount_anim_48x40.png y Resources/Living/**/{caballo,ciervo,lobo}_anim_48x40.png"""
import os,sys,glob,numpy as np
from PIL import Image
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Game/Resources/')
INK=(31,26,26); hx=lambda h:tuple(int(h[i:i+2],16) for i in(0,2,4)); W,H,G=48,40,37
STEEL=dict(W='c5d8dd',S='8fa3ad',s='4f6675')
def inked(a):
    s=a[...,3]>0; n=np.zeros_like(s); n[1:]|=s[:-1]; n[:-1]|=s[1:]; n[:,1:]|=s[:,:-1]; n[:,:-1]|=s[:,1:]; a[n&~s]=(*INK,255); return a
def over(a,b): k=b[...,3]>0; a[k]=b[k]
class Beast:
    """rows: cuerpo; fr/bk: x de las patas; top: fila donde nacen; pal: letras -> color; hoof"""
    def __init__(s,rows,pal,fore,hind,leg,hoof,th=3,claw=False,ox=7): s.r=rows; s.p={k:hx(v) for k,v in {**STEEL,**pal}.items()}; s.p['k']=INK; s.f,s.h,s.leg,s.hoof,s.th,s.claw,s.ox=fore,hind,leg,hx(hoof),th,claw,ox
    # por dibujo: subida del cuerpo y, para cada pata (trasera lejana, delantera lejana, trasera cercana, delantera cercana), (avance del pie, altura)
    GAIT=[(0,((0,0),(0,0),(0,0),(0,0))),(-1,((0,0),(0,0),(0,0),(0,0))),
          (1,((-5,1),(6,2),(-7,2),(8,1))),(0,((-2,0),(3,0),(-3,0),(4,0))),(1,((4,2),(-3,2),(6,1),(-5,3))),(0,((2,0),(-1,1),(3,0),(1,2)))]
    def frame(s,n,tail=0):
        up,legs=s.GAIT[n]; a=np.zeros((H,W,4),np.uint8); L=s.leg; top=G-L-len(s.r)+3; y0=top-up
        def put(b,x,y,c):
            if 0<=x<W and 0<=y<H: b[y,x]=(*c,255)
        for i,(dx,lift) in enumerate(legs):
            near=i>1; x0=(s.h if i%2==0 else s.f)+s.ox+(0 if near else 3); b=np.zeros_like(a); ytop=y0+len(s.r)-4; foot=G-1-lift; n0=foot-ytop; hind=i%2==0
            for j in range(n0+1):
                t=j/max(1,n0); k=dx*t+(1 if .45<t<.75 else 0)*(-1 if hind and n<2 else (1 if not hind and lift>1 else 0)); w=s.th+(1 if t<.35 else 0) if near else s.th-(0 if t<.35 else 1); x=int(round(x0+k)); y=ytop+j
                for q in range(w):
                    c=s.p['h' if not near else ('H' if q<w-1 else 'h')]
                    if near and q==0 and t<.6: c=s.p['L']
                    if j>n0-2: c=s.hoof if near or j==n0 else tuple(int(v*.7) for v in s.hoof)
                    put(b,x+q,y,c)
                if s.claw and j==n0: put(b,x+w,y,s.hoof)
            over(a,inked(b))
        b=np.zeros_like(a)
        for y,row in enumerate(s.r):
            for x,c in enumerate(row):
                if c in '. ': continue
                put(b,x+s.ox,y0+y,s.p[c])
        if n>1 and n%2==0:                                              # la cola ondea al galope
            q=b[:, :s.ox+3].copy(); b[:, :s.ox+3]=0; over(b[:, :s.ox+3],np.roll(q,-1,0))
        over(a,inked(b)); return a
    def strip(s): return np.concatenate([s.frame(n) for n in range(6)],1)

HORSE=[
"......................H.H......",
".....................MHHH......",
"....................MMHLHH.....",
"...................MMmWWWWH....",
"...................MmHWeWSWH...",
"..................MMmHHHSWWSH..",
"..................MmHHHhSSWWLN.",
".................MMmHLHh.sHLNNN",
".........E.......MmHLHHh..hNNkN",
".........EF....FEMmHLHHh...hhN.",
"...sSWWSEFFFFFFFFEmHHLHh.......",
".MMSWWSSEFFfEfFFFEHELLHHh......",
"MMmSWSSsEFFEEEFFFEHWEWSHh......",
"MmmsSSsHEFFfEfFFFEHSWWSsh......",
"MmMHHHHHEEEEEEEEEEhsSSsh.......",
"Mmm.HHHHHHhHHHhHHHhhssh........",
"Mm..hHHHhhhhhhhhhhhHHhh........",
".m...hhh........hhhhhh........."]
BOAR=[
"......Mm.M..M..M................",
"....MmMMmMMmMMmMM...............",
"..MmMMhMMMhMMMhMMMm..H..........",
".mMhHHHEE.....EEMMMmHHh.........",
".hHWWSHFFFFFFFFFEMMWWHHh........",
"hHWWSSEFFfEfFFFFEHWWSSWHh.......",
"hHWSSsEFFEEEFFFFEHWSekSWHHh.....",
"hHhSsHEFFfEfFFFFEHSSkkSWWHNN....",
"hHHHHHEEEEEEEEEEEHsSSSSSWNNkN...",
"hHHHHHHHhWShHHHHhhsSsSsSTNNNN...",
".hHHHHhhhSshhHHHhhhsshhTTNkN....",
"..hhHHhhhhhhhhHHhhhhhhhTT.......",
"...hhhh......hhhhhhh...T........"]
WOLF=[
".....................H...H.....",
".....................HH.HH.....",
"....................MHLHHHh....",
"..................MMLHHLHHHh...",
"................MMLMMHHyyHHHH..",
".........E....EMMLMMMhHykHHLLkk",
"........EFFFFFEMLMMMhhHHLWWWWW.",
"LM...MMHEFFfFFEMMMLMMhhWWkWkW..",
"MMM.HLLHEFFfFFEWWSMLMMhhWWWW...",
"mMMHLHHHEFFfFFEWSSsMMmh........",
"mmMHHHHHEFFfFFESSEsMmm.........",
".mmHHHHHEEFfFEEhsssMm..........",
"...hHHHHHhFfFhhhhMMmm..........",
"....hHHhhh.f.hhhhhmm...........",
".....hh.......hhhh............."]
DEER=[
".................G......G..G....",
"................G..G...GG.G.....",
"................GG.G...G.GG.....",
".................GGG...GGG......",
"...................GG.GG........",
"................hH..gGg.........",
".................HHHHHHH........",
"...................HLLkHH.......",
"...................HLLkHHHN.....",
"...................HLLHHhNk.....",
".........E........FHLHHh........",
".........EF...FEFFEHLHh.........",
"..LLHHHLHEFFFFFEFEHLLHh.........",
"LLHLLLHHEFFFGGFFFEHLLHHh........",
"LLHLLHHHEFFGgFFFFEHWGWHh........",
".LHHHHHHEFFGgFFFFEHSWSHh........",
"..HHHHHHEFFFGGFFFEHHsHh.........",
"..hHHHHHEEEEEEEEEEhHHHh.........",
"...hhHHhh.E.E.E.hhhhhh..........",
"....hhh..........hhhh..........."]
P=dict(
 caballo=Beast(HORSE,dict(H='a5623a',L='c98a54',h='74402c',M='4a2a22',m='33201e',F='9c2f36',f='70202c',E='e0b04a',N='d8ab86',e='241c1c'),18,4,9,'d6a560'),
 jabali=Beast(BOAR,dict(H='7a6460',L='9c8680',h='544444',M='4a3a40',m='352a30',F='4f7d3e',f='375a30',E='d0a046',N='c08a80',T='f0ead0',e='d02c2c'),13,3,7,'cfc6b4',ox=9),
 lobo_terrible=Beast(WOLF,dict(H='5b6b86',L='8fa2bd',h='3b465e',M='39415a',m='282d42',F='6b3a86',f='4a285f',E='d8b04c',y='ffb52e'),14,4,8,'dde6ee',claw=True),
 ciervo=Beast(DEER,dict(H='d3dded',L='f8fbff',h='93a4c6',F='2f7f95',f='215d74',E='e9c65c',G='f2d06a',g='b98a34',N='e6c9d4'),17,4,9,'d9ab45',th=2,ox=8),
)
def bare(rows,back,to):
    """El animal sin arreos: por encima del lomo (fila back) la silla desaparece; debajo es pelo"""
    out=[]
    for y,r in enumerate(rows): out.append(''.join(('.' if c in 'EF' and y<back else to.get(c,c)) for c in r))
    return out
WILD=dict(
 caballo=Beast(bare(HORSE,10,dict(E='H',F='H',f='H',W='L',S='H',s='h',e='k')),dict(H='a5623a',L='c98a54',h='74402c',M='4a2a22',m='33201e',N='d8ab86'),18,4,9,'4a3430'),
 ciervo=Beast(bare([r if y<7 or y>17 else r.replace('G','F').replace('g','F') for y,r in enumerate(DEER)][:18]+['...hhHHhhhhhhhhhhhhhhh..........']+DEER[19:],12,dict(E='H',F='H',f='H',W='L',S='L',s='h',G='T',g='t')),dict(H='a06a3c',L='cc9a62',h='6e4428',T='c8b08a',t='8a7050',N='3a2a28'),17,4,9,'4a3430',th=2,ox=8),
 lobo=Beast(bare(WOLF[:13]+[WOLF[13].replace('.f.','hhh')]+WOLF[14:],6,dict(E='H',F='H',f='H',W='W',S='L',s='h')),dict(H='70727e',L='a2a4ae',h='4a4a58',M='4c4c5a',m='34343f',y='ffb52e',W='e4e2dc'),14,4,8,'d8d8d8',claw=True),
)
# ---- mascotas y conejo: 24x24 (el conejo 16x14), a su tamaño real
def pet(rows,pal,hop=()):
    """cuatro dibujos: quieto, respira, y dos pasos; las dos ultimas filas son las patas"""
    pal={k:hx(v) for k,v in pal.items()}; pal['k']=INK; pal['w']=(250,250,250); return rows,pal
PETS=dict(
 perro=pet(["......HH...","..h..HHHHh.","..hhHHkHHkh","H.hhHHHHNNk","HH.hHHWWWN.",".HHHrrrrW..",".HLHHHHHh..",".HHHHHWWh..","..H.h.H.h..","..W.h.W.h.."],dict(H='c08a4c',L='dcb078',h='7a4e30',N='f0dcb8',W='f4ead4',r='c0343c')),
 zorro=pet(["....H..H...","....HHHHh..","....HkHkH..","W...WWHWWk.","HW..hWWWh..","HHhHHhWh...",".HHLHHHW...","..HHHHHh...","..k.k.k.k.."],dict(H='d8702c',L='f0a050',h='9c4420',W='f6ecdc')),
 lobo_blanco=pet(["......H..H..","......HHHHh.","......HbHbH.","H.....HHHHHk","LH...HLWWWh.","HHhHHLLLh...",".HLLHHLLh...",".HHHHHHLh...","..HHhhHHh...","..H.h.H.h...","..W.h.W.h..."],dict(H='c4d0e2',L='f2f6fc',h='8494b4',W='ffffff',b='3c7cc8')),
 cerdito=pet(["....h..h...","..HHHHHHh..","h.HLHHkHkh.",".HHLHHHNNN.",".HHHHHHnNn.",".HHHHHHHh..",".hHHHHHhh..","..H.h.H.h..","..k.k.k.k.."],dict(H='e08c94',L='f6b8b8',h='a8525e',N='f8c4c0',n='8c3c4a')),
 buho=pet(["..h...h..",".hHHHHHh.",".WWhHhWW.",".WkWHWkW.",".HWWoWWHh","hHHHoHHHh","hHLWLWLHh","hhWLWLWhh",".hLWLWLh.","..hhhhh..","..o...o.."],dict(H='8a6444',L='c49a68',h='55382c',W='f0e2c4',o='e8a030')),
 dragoncito=pet(["......g...g.","......HHHHh.","......HHkHkh","W..W..HLHHHN","fW.fW.HHHHNh","fffff.hHHh..",".fff.HLYYh..","..hHHHLYYh..","h.HHHHHYYh..","hhHHhHHHh...",".h.H.h.H.h..","...N.h.N.h.."],dict(H='3a9c84',L='74d0ac',h='1f5f5c',W='f0c060',f='c8643c',g='f0e0b0',Y='f0e4a8',N='c8f0d8')),
 hada=pet(["....YYY....","...YYYYy...","b..YNkNk.b.","bB.YNNNN.Bb","bBB.PPP.BBb",".bB.PPp.Bb.","..bPPPPpb..","...PPPPp...","....N.N....",],dict(Y='f0c850',y='b88830',N='f6d4b4',P='d85c94',p='9c3468',B='d0f0fc',b='7cc0e4')),
)
BUNNY=pet(["....HH.H....","....hH.H....",".....HHHh...",".HHHHHkHN...","WHLHHHHHH...",".HHHHHHh....",".hWh..hWh..."],dict(H='a08464',L='c4a884',h='6c543e',N='d89c90',W='f0e8d8'))
LOBO=pet([".................h.H......",".................HHHH.....","...............hHHHyHH....","..............hHHHHHHHHHkk",".....hhhhhHHhhHHHHHLLLLLL.","...HHHHHHHHHHHHHHHLkwkw...","..HHHHHHHHHHHHHHHLLLLL....",".HHHHLLLHHHHHHHHHLLL......","HHhHHHHHHHHHHHHHHLLh......","HH.HHHHHHHHHHHHHLLh.......","Hh.HHHHhhhhhHHHHLh........","L..HHhh......hhHHh........","...HH.hh......hhHH........","....HHhh......hhHH........","....LLhh......hhLL........"],dict(H='6c6878',L='a8a2b0',h='403c4c',y='ffb020'))
def lobostrip(): return np.concatenate([petframe(*LOBO,k if k<2 else (2,1,3,0)[k-2],48,40,36) for k in range(6)],1)
def petframe(rows,pal,n,w,h,g,fly=False):
    a=np.zeros((h,w,4),np.uint8); cw=max(map(len,rows)); x0=(w-cw)//2; y0=g-len(rows); legs=0 if fly else 1
    for y,row in enumerate(rows):
        for x,c in enumerate(row):
            if c in '. ': continue
            dy=dx=0
            if fly: dy=(0,-1,-1,0)[n%4]
            elif y<len(rows)-1-legs: dy=(0,1,0,0)[n%4]
            if not fly and y>=len(rows)-1-legs and n%4>1: dx=((1 if (x//2)%2==0 else -1) if n%4==2 else 0); dy=-1 if n%4==3 and (x//2)%2 else 0
            if fly and c in 'bB' and n%4 in(1,3): dy+=1
            X,Y=x0+x+dx,y0+y+dy
            if 0<=X<w and 0<=Y<h: a[Y,X]=(*pal[c],255)
    return inked(a)
def save(a,p): Image.fromarray(a).save(p)
def petstrip(n):
    fly=n in('hada','buho'); return np.concatenate([petframe(*PETS[n],k if k<2 else (2,1,3,0)[k-2],24,24,20 if fly else 22,fly) for k in range(6)],1)
def bunnystrip(): return np.concatenate([petframe(*BUNNY,k,16,14,13) for k in range(4)],1)
if __name__=='__main__':
    view=sys.argv[1] if len(sys.argv)>1 else None
    if view:
        Z=6; ks=[(k,v.strip()) for k,v in P.items()]+[('salvaje_'+k,v.strip()) for k,v in WILD.items()]+[(k,petstrip(k)) for k in PETS]+[('conejo',bunnystrip())]
        S=Image.new('RGB',(288*Z+150*Z,40*Z*7),(74,104,70))
        for i,(n,b) in enumerate(ks):
            a=Image.fromarray(b); a=a.resize((a.width*Z,a.height*Z),0); S.paste(a,(0,i*40*Z) if i<7 else (292*Z,(i-7)*30*Z),a)
            h=np.nonzero(b[:,:b.shape[0] if i>6 else 48,3].any(1))[0]; print(n,h[-1]-h[0]+1)
        S.save(view)
    else:
        for n,b in P.items(): save(b.strip(),R+f'Pets/{n}_mount_anim_48x40.png')
        for n,b in WILD.items(): save(b.strip(),glob.glob(R+f'Living/**/{n}_anim_48x40.png',recursive=True)[0])
        save(lobostrip(),R+'Living/lobo_anim_48x40.png')      # el lobo del bosque, a su tamaño real
        for n in PETS: save(petstrip(n),R+f'Pets/{n}_anim_24x24.png')
        save(bunnystrip(),glob.glob(R+'Living/**/conejo_anim_16x14.png',recursive=True)[0])
