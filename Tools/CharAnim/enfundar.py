"""Los heroes con el arma guardada (2026-12-29): quieto, andando y corriendo, con el arma a la espalda y las manos libres, para pescar y pasear.
python -X utf8 enfundar.py  -> Assets/Game/Resources/Skins/<Heroe>Sin.bytes (manos libres) y <Heroe>Cana.bytes (las manos van en la cana) + _map.txt (HeroSkin.Bare). El arma cae siempre a la derecha del cuerpo: se corta ahi y se rehace el contorno."""
import io, json, math, os, sys
from PIL import Image
G=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..')).replace('\\','/')+'/Assets/';A=G+'Art/Characters/'
BASE={'HeroBerserker':'HeroAxeKnight','HeroArchmage':'HeroWizard','HeroSorceress':'HeroWizard','HeroMercenary':'HeroSoldier','HeroMercenaryLeather':'HeroSoldier'}
H=['HeroKnight','HeroCrusader','HeroBerserker','HeroAxeKnight','HeroArchmage','HeroSorceress','HeroWizard','HeroSwordswoman','HeroPriestess','HeroRanger']
CLIPS=('Idle','Walk','Run'); X0,Y0,VW,VH=22,30,56,36   # ventana: pies en (22,30)
def frames(h):
    """{'Idle_Right_0': imagen 56x36 con los pies en (22,30)}"""
    b=BASE.get(h,h);m=json.load(open(A+f'{b}/{b}_animations.json',encoding='utf8'));c=m['cell'];px,py=round(m['pivot'][0]*c),round((1-m['pivot'][1])*c);o={}
    if h in BASE:
        T=Image.open(io.BytesIO(open(G+f'Game/Resources/Skins/{h}.bytes','rb').read())).convert('RGBA');z=T.width//20;off=(0,0);M={}
        for l in open(G+f'Game/Resources/Skins/{h}_map.txt').read().split('\n'):
            l=l.strip()
            if l.startswith('@crop'): off=tuple(map(int,l[6:].split('x')));continue
            if ' ' in l: k,v=l.rsplit(' ',1);M[k]=int(v)
    for k in m['clips']:
        if k['name'] not in CLIPS: continue
        im=None if h in BASE else Image.open(A+f'{b}/'+k['file']).convert('RGBA')
        for i in range(k['frames']):
            n=f"{k['name']}_{k['dir']}_{i}"
            if h in BASE:
                if n not in M: continue
                q=M[n];f=T.crop((q%20*z,q//20*z,q%20*z+z,q//20*z+z));qx,qy=px-off[0],z-((c-py)-off[1])
            else: w=im.width//c;f=im.crop((i%w*c,i//w*c,i%w*c+c,i//w*c+c));qx,qy=px,py
            if k['dir']=='Left': f=f.transpose(0);qx=f.width-qx
            o[n]=f.crop((qx-X0,qy-Y0,qx-X0+VW,qy-Y0+VH))
    return o
CUT={'HeroKnight':(27,[]),'HeroCrusader':(28,[]),'HeroBerserker':(26,[]),'HeroAxeKnight':(26,[]),'HeroArchmage':(26,[(25,16),(25,15),(25,17)]),'HeroSorceress':(26,[(25,16),(25,15),(25,17)]),'HeroWizard':(26,[(25,16),(25,15),(25,17)]),
 'HeroSwordswoman':(28,[(26,22),(27,22),(26,23),(27,23),(26,24),(27,24),(26,25),(27,25)]),'HeroPriestess':(26,[]),'HeroRanger':(26,[(25,23),(25,24)])}
def dark(p): return p[3]>0 and max(p[:3])<48
INK=(30,26,26,255)
def clean(h,f,top):
    O=f.load();f=f.copy();P=f.load();cut,ex=CUT[h];dy=f.getbbox()[1]-top
    for y in range(VH):
        for x in range(VW):
            if P[x,y][3] and (x>=cut or (x,y-dy) in ex): P[x,y]=(0,0,0,0)
    solid={(x,y) for y in range(VH) for x in range(VW) if P[x,y][3] and not dark(P[x,y])}
    for y in range(VH):
        for x in range(cut-3,VW):
            if P[x,y][3] and dark(P[x,y]) and not any((x+a,y+b) in solid for a,b in N4): P[x,y]=(0,0,0,0)
    for x,y in solid:
        for a,b in((1,0),(0,1),(0,-1)):
            q=(x+a,y+b)
            if x>=cut-3 and 0<=q[1]<VH and P[q][3]==0 and (a or O[q][3]): P[q]=INK
    return f
def outline(px):
    """pixeles {(x,y):color} con su contorno"""
    o=dict(px)
    for x,y in px:
        for a,b in N4:
            if (x+a,y+b) not in px: o[x+a,y+b]=INK
    return o
N4=((1,0),(-1,0),(0,1),(0,-1))
def held(h,f):
    """el arma que lleva en la mano, sin contorno"""
    P=f.load();cut,ex=CUT[h];return {(x,y):P[x,y] for y in range(VH) for x in range(VW) if P[x,y][3] and not dark(P[x,y]) and (x>=cut or (x,y) in ex)}
WOOD=(110,66,44,255);GOLD=(206,160,84,255)
def turn(q,cw): return {((-y,x) if cw else (y,-x)):c for (x,y),c in q.items()}
def sword(n=11):
    """vertical, la punta arriba"""
    q={}
    for y in range(n): q[0,-y]=(236,244,248,255);q[1,-y]=(164,188,204,255)
    del q[1,-n+1]
    for x in(-1,0,1,2): q[x,1]=GOLD
    for y in(2,3,4): q[0,y]=WOOD
    return q
def axe(h,F): return held(h,F['Idle_Right_0'])
def stored(h,F):
    """el arma de pie, lista para la espalda, y cuanto se inclina"""
    if h in('HeroKnight','HeroSwordswoman'): return {(x,-y):c for (x,y),c in sword(13 if h=='HeroKnight' else 10).items()},.5       # la punta abajo, el puno asoma
    q=held(h,F['Idle_Right_0'])
    if h=='HeroCrusader': q=turn(q,False);b=max(y for x,y in q);x0=min(x for x,y in q if y==b);q.update({(x0,b+k):WOOD for k in range(1,9)});return q,.45
    if h in('HeroAxeKnight','HeroBerserker'): return {(-x,y):c for (x,y),c in q.items()},.35
    if h=='HeroRanger': return {**{(0,y):(150,164,164,255) for y in range(1,14)},**{(-v,y):(222,234,232,255) for y,v in enumerate((0,1,2,3,3,4,4,4,4,4,3,3,2,1,0))}},.25
    return q,.4
AT={'HeroKnight':(15,18),'HeroSwordswoman':(15,16),'HeroArchmage':(16,17),'HeroSorceress':(16,17),'HeroWizard':(16,17),'HeroPriestess':(12,17),'HeroCrusader':(18,18),'HeroAxeKnight':(18,19),'HeroBerserker':(18,19),'HeroRanger':(14,19)}
def back(h,F):
    q,k=stored(h,F);ys=[y for x,y in q];xs=[x for x,y in q];my=(min(ys)+max(ys))/2;pole=[x for x,y in q if y>=max(ys)-3];mx=(min(xs)+max(xs))/2 if h=='HeroRanger' else sum(pole)/len(pole);ax,ay=AT.get(h,(18,19))
    return outline({(math.floor(x-mx+ax+(y-my)*k+.5),math.floor(y-my+ay+.5)):c for (x,y),c in q.items()})
STEEL=((158,174,188,255),(96,112,130,255));SKIN=((238,184,146,255),(196,132,100,255))
SHIELD={'HeroKnight':(14,20,22,28),'HeroCrusader':(15,20,21,28)};SLEEVE={'HeroArchmage':(52,58,150,255),'HeroSorceress':(92,46,140,255),'HeroWizard':(70,58,160,255),'HeroPriestess':(74,112,150,255),'HeroSwordswoman':(98,118,132,255)}
GONE={**{h:((17,20,24,27),(27,29,23,27)) for h in('Soldier','HeroMercenary','HeroMercenaryLeather')},'HeroRanger':((14,17,25,27),(25,27,25,27)),**{h:((14,18,20,26),(25,27,20,27)) for h in('HeroBerserker','HeroAxeKnight')},'HeroSwordswoman':((13,18,20,25),(26,28,19,25)),'HeroPriestess':((13,16,22,26),(24,27,22,26)),'KnightSamurai':((13,17,24,27),(26,28,24,27)),'HeroKnight':((26,28,23,28),),'HeroCrusader':((14,17,21,23),(26,29,21,23)),**{h:((14,17,23,26),(25,27,23,27)) for h in('HeroArchmage','HeroSorceress','HeroWizard')}}
def armless(h,b,dy):
    P=b.load();O={(x,y) for y in range(VH) for x in range(VW) if P[x,y][3]}
    for x0,x1,y0,y1 in GONE.get(h,()):
        for y in range(y0+dy,min(VH,y1+dy+1)):
            for x in range(x0,x1+1): P[x,y]=(0,0,0,0)
    for x,y in O:
        if P[x,y][3]==0 and any(P[x+a,y+c][3] and not dark(P[x+a,y+c]) for a,c in N4 if 0<=x+a<VW and 0<=y+c<VH): P[x,y]=INK
def fist(P,x,y,c):
    q={(x,y):c[0],(x+1,y):c[0],(x,y+1):c[1],(x+1,y+1):c[1]}
    for (a,b),k in outline(q).items():
        if (a,b) in q or P[a,b][3]==0: P[a,b]=k
def guardpose(h):
    m=json.load(open(A+f'{h}/{h}_animations.json',encoding='utf8'));c=m['cell'];px,py=round(m['pivot'][0]*c),round((1-m['pivot'][1])*c);k=next(k for k in m['clips'] if k['name']=='Block' and k['dir']=='Right');im=Image.open(A+f'{h}/'+k['file']).convert('RGBA')
    w=im.width//c;i=3;return im.crop((i%w*c,i//w*c,i%w*c+c,i//w*c+c)).crop((px-X0,py-Y0,px-X0+VW,py-Y0+VH))
def allof(h,hands=True):
    """hands=False: las manos las pone la cana (Fishing.cs)"""
    F=frames(h);t=F['Idle_Right_0'].getbbox()[1];o={};sh={}
    w=back(h,F)
    if h in SHIELD:                                         # el escudo tambien a la espalda; detras de el, el cuerpo de la guardia, que lo lleva al otro lado
        x0,x1,y0,y1=SHIELD[h];I=F['Idle_Right_0'].load();sh={(x-(2 if h=='HeroKnight' else 5),y-3):I[x,y] for y in range(y0,y1+1) for x in range(x0,x1+1) if I[x,y][3] and (h=='HeroCrusader' or (x-17)**2+(y-25)**2<=12)}
        sh=outline({k:v for k,v in sh.items() if not dark(v)});g=guardpose(h);gy=g.getbbox()[1]-t;g=g.load()
    for n,f in F.items():
        b=clean(h,f,t);dy=f.getbbox()[1]-t;z=Image.new('RGBA',b.size);P=b.load()
        if h in SHIELD:
            for y in range(y0,y1+(1 if h=='HeroCrusader' and dy>=0 else 0)):
                for x in range(0,x1+1): P[x,y+dy]=g[x,y+gy]
            if h=='HeroCrusader':
                for y in(23,24,25):
                    for x in(26,27,28): P[x,y+dy]=(0,0,0,0)
                for y in(23,24,25): P[26,y+dy]=INK
        if hands and h in SHIELD: a=24 if h=='HeroKnight' else 25; fist(P,16,a+dy,STEEL); fist(P,26,a-1+dy,STEEL)
        if hands and h=='HeroSwordswoman': fist(P,27,22+dy,SKIN)
        if not hands and h in GONE: armless(h,b,dy)
        elif not hands and h in SLEEVE:
            for y in range(21+dy,VH):
                for x in [*range(0,19),*range(25,VW)]:
                    c=P[x,y]
                    if c[3] and c[0]>190 and c[1]>120 and c[0]-c[2]>34 and c[0]>c[1]>c[2]: P[x,y]=SLEEVE[h]
        for q in(w,sh):
            for (x,y),c in q.items():
                if 0<=x<VW and 0<=y+dy<VH: z.putpixel((x,y+dy),c)
        z.alpha_composite(b);o[n]=z
    if h=='HeroCrusader': o.update({k:o[k.replace('Run','Walk')] for k in o if k.startswith('Run_')})      # corre con otra postura del escudo
    return o,F
SHADE={'Soldier':(83, 69, 69)}
REST=('Hurt','Dodge','Fall','Interact','Jump','Knockback','Land','PickUp','Pull','Push','Roll','Sit','Sleep','Swim','Victory','Climb')
def body(h,f): b=f.crop((0,0,CUT[h][0],VH)).getbbox();return b
def spin(z,deg,cx,cy):
    """gira a saltos de pixel: se agranda cuatro veces, se gira y cada pixel toma el color que mas pesa"""
    k=4;q=z.resize((z.width*k,z.height*k),0).rotate(-deg,0,center=(cx*k,cy*k));o=Image.new('RGBA',z.size);P=q.load();R=o.load()
    for y in range(z.height):
        for x in range(z.width):
            n={}
            for j in range(k):
                for i in range(k): c=P[x*k+i,y*k+j];n[c]=n.get(c,0)+1
            R[x,y]=max(n,key=lambda c:n[c]+(0 if dark(c) or not c[3] else 3))
    return o
def rest(h,C,F):
    """las demas animaciones: salen de la postura de pie con el arma a la espalda, con el mismo alto y sitio que las de siempre"""
    global CLIPS
    keep=CLIPS;CLIPS=REST;R=frames(h);CLIPS=keep;known={f.tobytes():n for n,f in F.items()};I=C['Idle_Right_0'].copy();[I.putpixel((x,y),(0,0,0,0)) for y in range(28,VH) for x in range(VW) if I.getpixel((x,y))[:3] in((42,26,20),SHADE.get(h))];b0=body(h,F['Idle_Right_0']);H0=b0[3]-b0[1];o={}
    for n,f in R.items():
        c,d,i=n.split('_');i=int(i)
        if f.tobytes() in known: o[n]=C[known[f.tobytes()]];continue
        if c=='Roll' and 0<i<5: o[n]=spin(I,i*72,22,20 if i in(1,4) else 22);continue
        b=body(h,f);top,bot=b[1],b[3];z=Image.new('RGBA',I.size)
        if c=='Swim':                                       # medio cuerpo fuera del agua: las olas, las suyas
            z.paste(I,(0,top-b0[1]));y=bot-2;z.paste((0,0,0,0),(0,y,VW,VH));P=f.load()
            for yy in range(y,min(VH,bot+1)):
                for x in range(VW):
                    if P[x,yy][3] and P[x,yy][2]>150 and P[x,yy][1]>110: z.putpixel((x,yy),P[x,yy])
            o[n]=z;continue
        hh=min(H0,bot-top);q=I.crop((0,0,VW,b0[3]))
        if abs(hh-H0)>1 and hh>6: nh=max(1,round(q.height*hh/H0));q=q.resize((VW,nh),0)
        z.paste(q,(0,bot-q.height))
        if c in('Hurt','Knockback'):
            red=[p for p in f.getdata() if p[3] and p[0]>240 and p[1]<40 and p[2]<40];P=z.load();avg=sum(p[0]-p[2] for p in f.getdata() if p[3])/max(1,sum(1 for p in f.getdata() if p[3]))
            for y in range(VH):
                for x in range(VW):
                    p=P[x,y]
                    if not p[3]: continue
                    if len(red)>12: P[x,y]=(255,0,0,255) if dark(p) else (p[0]//2+20,p[1]//5,p[2]//5,255)
                    elif avg>70 and h!='HeroSwordswoman' or c=='Hurt' and i==2: P[x,y]=(min(255,p[0]//2+110),p[1]//2,p[2]//2,255) if not dark(p) else p
        o[n]=z
    return o
# --- los que no llevan arma en la mano en su dibujo: una recta, de pie, a la espalda (usuario, 2026-12-29)
STRAIGHT=('Soldier','HeroMercenary','HeroMercenaryLeather','KnightSamurai');CUT.update({h:(30,[]) for h in STRAIGHT})
def upright(h):
    """de pie, el puno arriba: pomo, empunadura, guarda y hoja de tres tonos"""
    L,M,D=(244,250,252,255),(196,214,226,255),(134,158,180,255);q={}
    if h=='KnightSamurai':                                  # katana en su vaina: puno trenzado, tsuba de oro, vaina roja con anillos
        R=((226,72,56,255),(168,36,36,255));x=14
        for y in range(8,13): q[x,y]=(236,228,214,255) if y%2 else (60,56,72,255); q[x+1,y]=(60,56,72,255) if y%2 else (190,180,168,255)
        for i in range(-1,3): q[x+i,13]=(244,200,96,255) if i<2 else GOLD
        for y in range(14,28): q[x,y],q[x+1,y]=R
        for y in(17,25): q[x,y],q[x+1,y]=(244,200,96,255),GOLD
        return outline(q)
    x=17;g={'Soldier':((250,214,110,255),GOLD),'HeroMercenary':((206,216,226,255),(130,146,164,255)),'HeroMercenaryLeather':((214,160,92,255),(150,98,52,255))}[h];w={'Soldier':((150,44,60,255),(104,24,44,255)),'HeroMercenary':((206,48,48,255),(140,28,34,255)),'HeroMercenaryLeather':((134,86,52,255),(92,56,34,255))}[h]
    q[x,9]=g[0];q[x+1,9]=g[1]
    for y in(10,11,12): q[x,y],q[x+1,y]=w
    for i in range(-2,4): q[x+i,13]=g[0] if i<1 else g[1]
    for y in range(14,28): q[x-1,y],q[x,y],q[x+1,y]=L,M,D
    q[x,28]=M
    return outline(q)
def vivid(h,F):
    """el Caballero en el juego lleva los colores y la sombra de sus dibujos con arma (WeaponSets), algo mas vivos que los de siempre"""
    if h!='Soldier': return F
    f=A+'WeaponSets/Soldier/Sword/{0}/Soldier_Sword_{0}_Right.png';n={}
    def I(c,i,d=[None]):
        im=Image.open(f.format(c)).convert('RGBA').crop((i*64,0,i*64+64,64));z=Image.new('RGBA',(VW,VH))
        if d[0] is None: a=F['Idle_Right_0'];d[0]=max(((x,y) for x in range(-30,20) for y in range(-34,20)),key=lambda q:sum(1 for yy in range(12,29) for xx in range(15,26) if 0<=xx-q[0]<64 and 0<=yy-q[1]<64 and dark(a.getpixel((xx,yy)))==dark(im.getpixel((xx-q[0],yy-q[1]))) and im.getpixel((xx-q[0],yy-q[1]))[3] and a.getpixel((xx,yy))[3]))
        z.paste(im,d[0]);return z
    for c,i in[('Idle',0)]+[('Walk',i) for i in range(8)]:
        a,b=F[f'{c}_Right_{i}'].load(),I(c,i).load()
        for y in range(29):
            for x in range(26):
                if a[x,y][3] and b[x,y][3]: d=n.setdefault(a[x,y],{});d[b[x,y]]=d.get(b[x,y],0)+1
    m={k:max(v,key=v.get) for k,v in n.items()};o={}
    sh={(x,y):c for y in range(28,VH) for x in range(VW) for c in[I('Idle',0).getpixel((x,y))] if c[3] and F['Idle_Right_0'].getpixel((x,y))[3]==0 and not dark(c)}
    for k,g in F.items():
        z=Image.new('RGBA',g.size);[z.putpixel(q,c) for q,c in sh.items()];g=g.copy();P=g.load()
        for y in range(VH):
            for x in range(VW):
                if P[x,y][3]: P[x,y]=m.get(P[x,y],P[x,y])
        z.alpha_composite(g);o[k]=z
    return o
def straight(h,hands=True):
    F=frames(h);V=vivid(h,F);w=upright(h);t=F['Idle_Right_0'].getbbox()[1];o={}
    for n,f in V.items():
        f=f.copy();dy=F[n].getbbox()[1]-t;z=Image.new('RGBA',f.size)
        if not hands: armless(h,f,dy)
        for (x,y),c in w.items():
            if 0<=y+dy<VH: z.putpixel((x,y+dy),c)
        z.alpha_composite(f);o[n]=z
    return o,F
def write(h,tail='Sin'):
    b=BASE.get(h,h);m=json.load(open(A+f'{b}/{b}_animations.json',encoding='utf8'));c=m['cell'];px,py=round(m['pivot'][0]*c),round(m['pivot'][1]*c);C,F=(straight if h in STRAIGHT else allof)(h,tail=='Sin');cells=[];key={};L=[f'@crop {px-32}x{py-8}']
    if L[0]=='@crop 0x0': L=[]
    def put(f,left):
        z=Image.new('RGBA',(64,64));z.paste(f,(32-X0,56-Y0));z=z.transpose(0) if left else z;k=z.tobytes()
        if k not in key: key[k]=len(cells);cells.append(z)
        return key[k]
    if tail=='Sin': C.update(rest(h,C,F))
    for n,f in C.items(): L.append(f"{n} {put(f,'_Left_' in n)}")
    for k in m['clips'] if tail=='Cana' else ():           # coger y usar: tambien sin arma, con la postura de estar quieto
        if k['name'] in('Interact','PickUp'): L+=[f"{k['name']}_{k['dir']}_{i} {put(C['Idle_'+k['dir']+'_0'],k['dir']=='Left')}" for i in range(k['frames'])]
    W=Image.new('RGBA',(20*64,(len(cells)+19)//20*64));[W.paste(f,(i%20*64,i//20*64)) for i,f in enumerate(cells)];o=io.BytesIO();W.save(o,'PNG',optimize=True)
    open(G+f'Game/Resources/Skins/{h}{tail}.bytes','wb').write(o.getvalue());open(G+f'Game/Resources/Skins/{h}{tail}_map.txt','w',newline='\n').write('\n'.join(L)+'\n');print(h,tail,len(cells),len(o.getvalue()))
if __name__=='__main__': [write(h,t) for h in (sys.argv[1:] or [*H,*STRAIGHT]) for t in('Sin','Cana')]
