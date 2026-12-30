"""El jugador a caballo (2026-12-29): el animal se pinta por delante del jinete y le tapa las piernas; delante solo asoman unos pixeles
de pantalon y bota, del color de cada heroe. Silla con borren y pomo, manta larga con ribete, cincha, cabezada y riendas.
Uso: python Tools/ArtGen2/jinetes.py [vista.png] -> Resources/Pets/*_mount_anim_48x40.png y jinete_pierna_anim_8x4.png"""
import os,sys,io,numpy as np
from PIL import Image
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import monturas_px as M
R=M.R; hx=M.hx
SADDLE=["AA........","AAA.....A.","aAAAAAAAAA",".aaaaaaaa."]
def cloth(w,h):
    """manta: ribete, dos tonos y flecos"""
    o=[]
    for y in range(h):
        r=''.join('E' if x in(0,w-1) or y==h-1 else ('f' if y==0 or x==1 or (y==h-2 and x%2) else 'F') for x in range(w)); o.append(r)
    return o+[''.join('E' if x%3==1 else '.' for x in range(w))]
def dress(rows,back,to,sx,sy,w,h,reins,strap,hi=99):
    """rows sin arreos + silla en (sx,sy) + manta debajo; reins: riendas; strap: cabezada"""
    g=[list(r) for r in M.bare([r if y<=hi else r.replace('G','F').replace('g','F') for y,r in enumerate(rows)],back,to)]
    W=max(map(len,g))
    for r in g: r+=['.']*(W-len(r))
    def put(x,y,c):
        if 0<=y<len(g) and 0<=x<W: g[y][x]=c
    for j,r in enumerate(cloth(w,h)):
        for i,c in enumerate(r):
            if c!='.' and (j<h or (sy+3+j<len(g) and g[sy+3+j][sx+i]!='.')): put(sx+i,sy+3+j,c)
    for j,r in enumerate(SADDLE):
        r=r[:3]+r[3]*max(0,w-10)+r[3:]
        for i,c in enumerate(r[:w]):
            if c!='.': put(sx+i,sy+j,c)
    for x,y in strap: put(x,y,'R')
    for x,y in reins: put(x,y,'r')
    return [''.join(r) for r in g]
LEATHER=dict(A='9a5a30',a='5e3422',R='4a2a20',r='3a2420')
def beast(name,rows): b=M.P[name]; p={k:'%02x%02x%02x'%v for k,v in b.p.items() if k!='k'}; p.update(LEATHER); n=M.Beast(rows,p,b.f,b.h,b.leg,'000000',b.th,b.claw,b.ox); n.hoof=b.hoof; return n
T=dict(E='H',F='H',f='H')
# (fila del animal donde se sienta, columna del centro de la silla)
SPEC=dict(
 caballo=dict(rows=M.HORSE,back=10,sx=7,sy=8,w=11,h=6,strap=[(24,5),(24,6),(24,7),(25,8)],reins=[(24,9),(23,10),(21,11),(22,11),(19,10),(20,10),(18,10),(17,9)]),
 jabali=dict(rows=M.BOAR,back=3,sx=6,sy=1,w=11,h=6,strap=[(24,4),(24,5)],reins=[(23,5),(22,4),(21,4),(20,3),(19,3),(18,2),(17,2),(16,2)]),
 lobo_terrible=dict(rows=M.WOLF,back=6,sx=6,sy=3,w=10,h=6,strap=[(26,5),(26,6),(26,7)],reins=[(25,8),(24,8),(23,9),(22,9),(21,8),(20,8),(19,7),(18,6),(17,6),(16,5)]),
 ciervo=dict(rows=M.DEER,back=12,sx=4,sy=9,w=11,h=6,strap=[(23,7),(23,8),(23,9)],reins=[(22,10),(21,11),(20,12),(19,12),(18,11),(17,11),(16,11),(15,10)],hi=7),
)
B={}; SEAT={}
for n,s in SPEC.items():
    q=dict(s); q['to']=T; r=dress(**q); B[n]=beast(n,r); top=M.G-B[n].leg-len(r)+3
    SEAT[n]=(B[n].ox+s['sx']+s['w']//2-24, M.G-(top+s['sy']+2))      # px desde el pivote: centro de la silla y alto del asiento
LEG=["...AB...","...AB...","...BC...","...DDd.."]                                # solo unos pixeles: pantalon y bota
WHO=['HeroKnight','HeroSoldier','HeroRanger','HeroWizard','HeroPriestess','HeroAxeKnight','HeroCrusader','HeroSwordswoman','HeroArchmage','HeroBerserker','HeroMercenary','HeroMercenaryLeather','HeroSorceress']
TONES=['8f3838 7b3535 672020 9badb7 607581','8f3838 672020 431a0b 9badb7 607581','a63125 8d291e 6b1a11 5b605e 323c39','5562b7 414ea1 473c9a 946835 7b4e16','e0e0e0 bec6ce 4f728f 91725c 7a483e',
 '9badb7 607581 425c6b 466058 283833','e2e2e2 cccccc 607581 7f909a 56605a','c5d0d5 90a8b3 426072 7f909a 33433e','5570cc 3f52ac 34368c ddb75f a8742a','7c342c 5a2018 4a2420 9badb7 607581',
 '7a5232 4a3020 33201a 9badb7 607581','85603a 5c3d26 33201a b89f78 8d7557','9158b8 74429c 55307e ddb75f a8742a']
def leg(i):
    t=dict(zip('ABCDd',map(hx,TONES[i].split())),k=M.INK,g=hx('d8a848')); a=np.zeros((4,8,4),np.uint8)
    for y,r in enumerate(LEG):
        for x,c in enumerate(r):
            if c!='.': a[y,x]=(*t[c],255)
    return a
HIDE=dict(jabali=0)                       # filas de piernas del heroe que quedan detras del animal (2 si no se dice)
def hero(n):
    S=R+'Skins/'
    if os.path.exists(S+n+'.bytes'):
        im=Image.open(io.BytesIO(open(S+n+'.bytes','rb').read())).convert('RGBA'); s=im.width//20; k=int([l for l in open(S+n+'_map.txt') if l.startswith('Idle_Right_0 ')][0].split()[1]); im=im.crop((k%20*s,k//20*s,k%20*s+s,k//20*s+s))
    else:
        im=Image.open(R+f'../../Art/Characters/{n}/Idle/{n}_Idle_Right.png').convert('RGBA'); s=im.height; im=im.crop((0,0,s,s))
    return np.array(im),im.width//2,im.height-12
def ridden(b,who,f):
    """como lo pinta el juego: jinete, animal, pierna"""
    o=np.zeros((64,64,4),np.uint8); g=60; a=B[b].frame(f); sx,sy=SEAT[b]; up=M.Beast.GAIT[f][0]; h,cx,cy=hero(WHO[who]); ys,xs=np.nonzero(h[...,3])
    for y,x in zip(ys,xs):
        X,Y=32+sx+x-cx,g-sy-up+HIDE.get(b,2)+y-cy
        if 0<=X<64 and 0<=Y<64: o[Y,X]=h[y,x]
    M.over(o[g-37:g+3,8:56],a); l=leg(who); y0=g-sy-up+1; M.over(o[y0:y0+4,32+sx-3:32+sx+5],l); return o
if __name__=='__main__':
    print('SEAT',SEAT)
    if len(sys.argv)>1:
        Z=5; S=Image.new('RGB',(7*48*Z,4*52*Z*2),(74,104,70))
        for r,b in enumerate(B):
            for i in range(14):
                w,f=(i,0) if i<9 else (i-1 if i<13 else 1,(2,3,4,5,2)[i-9]); im=Image.fromarray(ridden(b,min(w,12),f)[12:,8:56]).resize((48*Z,52*Z),0); S.paste(im,(i%7*48*Z,(r*2+i//7)*52*Z),im)
        S.save(sys.argv[1])
    else:
        for n,b in B.items(): M.save(b.strip(),R+f'Pets/{n}_mount_anim_48x40.png')
        M.save(np.concatenate([leg(i) for i in range(13)],1),R+'Pets/jinete_pierna_anim_8x4.png')
