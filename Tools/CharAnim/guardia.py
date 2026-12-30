"""La guardia de cada heroe (2026-12-29): los que no llevan escudo paran el golpe con su arma. Cambia los fotogramas Block y BlockHit de sus hojas
(Assets/Art/Characters/<Heroe>/Combat y Resources/Skins/<Figura>.bytes). El caballero real, el cruzado y el samurai ya tenian la suya; los magos y la
sacerdotisa levantan ademas un campo de fuerza (GuardField.cs).   python -X utf8 guardia.py [ver]"""
import sys
from enfundar import *
DIRS=('Right','Left','Down','Up')
def one(h,clip,i):
    """un fotograma cualquiera de la hoja, en la ventana (pies en 22,30)"""
    b=BASE.get(h,h);m=json.load(open(A+f'{b}/{b}_animations.json',encoding='utf8'));c=m['cell'];px,py=round(m['pivot'][0]*c),round((1-m['pivot'][1])*c)
    if h in BASE:
        T,M,off,z=skin(h);q=M[f'{clip}_Right_{i}'];f=T.crop((q%20*z,q//20*z,q%20*z+z,q//20*z+z));qx,qy=px-off[0],z-((c-py)-off[1])
    else:
        k=next(k for k in m['clips'] if k['name']==clip and k['dir']=='Right');im=Image.open(A+f'{b}/'+k['file']).convert('RGBA');w=im.width//c;f=im.crop((i%w*c,i//w*c,i%w*c+c,i//w*c+c));qx,qy=px,py
    return f.crop((qx-X0,qy-Y0,qx-X0+VW,qy-Y0+VH))
def skin(h):
    T=Image.open(io.BytesIO(open(G+f'Game/Resources/Skins/{h}.bytes','rb').read())).convert('RGBA');M={};off=(0,0)
    for l in open(G+f'Game/Resources/Skins/{h}_map.txt').read().split('\n'):
        if l.startswith('@crop'): off=tuple(map(int,l[6:].split('x')))
        elif ' ' in l: k,v=l.strip().rsplit(' ',1);M[k]=int(v)
    return T,M,off,T.width//20
def put(f,q):
    f=f.copy()
    for (x,y),c in outline(q).items():
        if 0<=x<VW and 0<=y<VH: f.putpixel((x,y),c)
    return f
def grip(f,x,y,c,d): return put(f,{(x,y):c,(x+1,y):c,(x,y+1):d,(x+1,y+1):d})
def pose(h):
    if h=='Soldier': return one(h,'Attack',1)
    if h in('HeroSoldier','HeroMercenary','HeroMercenaryLeather'): return one(h,'PrepareAttack',1)
    if h=='HeroRanger': return one(h,'Interact',0)
    F=frames(h);t=F['Idle_Right_0'].getbbox()[1];b=clean(h,F['Idle_Right_0'],t)
    if h=='HeroSwordswoman': return grip(put(b,{(x+28,y+22):c for (x,y),c in sword(12).items()}),27,24,*SKIN)
    q=turn(axe(h,F),True);q={(x,-y):c for (x,y),c in q.items()};pole=max(y for x,y in q if x==min(a for a,_ in q));x0=min(x for x,y in q)      # el hacha cruzada delante del pecho, el filo hacia fuera
    f=put(b,{(x-x0+14,y-pole+23):c for (x,y),c in q.items()});return grip(grip(f,17,22,*STEEL),24,22,*STEEL)
def shift(f,d): z=Image.new('RGBA',f.size);z.paste(f,(-d,0));return z
SPARK={'Soldier':(31,14),'HeroSoldier':(31,14),'HeroMercenary':(31,14),'HeroMercenaryLeather':(31,14),'HeroRanger':(30,20),'HeroSwordswoman':(31,15),'HeroAxeKnight':(33,20),'HeroBerserker':(33,20)}
def spark(f,x,y):
    f=f.copy();Y=(255,236,96,255)
    for k in(-3,-2,-1,0,1,2,3):
        for q in((x+k,y),(x,y+k)): f.putpixel(q,(255,255,255,255) if abs(k)<2 else Y)
    return f
def clips(h):
    p=pose(h);return {'Block':[p]*4,'BlockHit':[spark(shift(p,2),*SPARK[h]),shift(p,2),shift(p,1),p]}
def write(h):
    C=clips(h);b=BASE.get(h,h);m=json.load(open(A+f'{b}/{b}_animations.json',encoding='utf8'));c=m['cell'];px,py=round(m['pivot'][0]*c),round((1-m['pivot'][1])*c)
    if h in BASE:
        T,M,off,z=skin(h);qx,qy=px-off[0],z-((c-py)-off[1]);n=max(M.values())+1;new=[];key={}
        for k in m['clips']:
            if k['name'] not in C: continue
            for i in range(k['frames']):
                f=C[k['name']][i];g=Image.new('RGBA',(z,z));g.paste(f,(qx-X0,qy-Y0));g=g.transpose(0) if k['dir']=='Left' else g;t=g.tobytes()
                if t not in key: key[t]=n+len(new);new.append(g)
                M[f"{k['name']}_{k['dir']}_{i}"]=key[t]
        W=Image.new('RGBA',(T.width,(n+len(new)+19)//20*z));W.paste(T,(0,0));[W.paste(g,((n+i)%20*z,(n+i)//20*z)) for i,g in enumerate(new)];o=io.BytesIO();W.save(o,'PNG',optimize=True);open(G+f'Game/Resources/Skins/{h}.bytes','wb').write(o.getvalue())
        L=[f'@crop {off[0]}x{off[1]}'] if off!=(0,0) else [];open(G+f'Game/Resources/Skins/{h}_map.txt','w',newline='\n').write('\n'.join(L+[f'{k} {v}' for k,v in M.items()])+'\n');print(h,'+',len(new))
    else:
        for k in m['clips']:
            if k['name'] not in C: continue
            fn=A+f'{h}/'+k['file'];im=Image.open(fn).convert('RGBA');w=im.width//c
            for i in range(k['frames']):
                g=Image.new('RGBA',(c,c));g.paste(C[k['name']][i],(px-X0,py-Y0));im.paste(g.transpose(0) if k['dir']=='Left' else g,(i%w*c,i//w*c))
            im.save(fn)
        print(h)
BASE.update(HeroMercenary='HeroSoldier',HeroMercenaryLeather='HeroSoldier')
if __name__=='__main__':
    P=list(SPARK)
    if sys.argv[1:]==['ver']:
        Z=5;W=Image.new('RGBA',(8*44*Z,2*36*Z),(56,96,56,255))
        for i,h in enumerate(P):
            C=clips(h)
            for j,f in enumerate((C['Block'][0],C['BlockHit'][0])): W.alpha_composite(f.crop((4,0,48,36)).resize((44*Z,36*Z),0),(i*44*Z,j*36*Z))
        W.convert('RGB').save(sys.argv[0].replace('guardia.py','')+'guardia_ver.png')
    else:
        T={h:clips(h) for h in P};globals()['clips']=lambda h:T[h];[write(h) for h in P]
