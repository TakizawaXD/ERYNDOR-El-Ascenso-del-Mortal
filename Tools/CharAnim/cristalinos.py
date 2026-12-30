"""La gente de la llanura de cristal (2026-12-29: "sin golems, quiero variantes de enemigos con cristales"): las mismas criaturas con sus propios cuadros, a las que el cristal
les ha crecido dentro. Racimos tallados en tres caras que nacen de la espalda, uno menor en el hombro, el lomo ya de cristal y la piel fria. Todo se dibuja en el cuadro y sigue a la cabeza.

  python Tools/CharAnim/cristalinos.py [--preview file.png] [Nombre ...]  -> Assets/Art/Characters/<Nombre>Cris"""
import hashlib, json, math, os, re, sys, colorsys
import numpy as np
from multiprocessing import Pool
from PIL import Image, ImageDraw
from guerreros import CH, Follow, cells
from cavernas import CAVE
TAIL='Cris'; H=lambda s:[tuple(int(x[i:i+2],16) for i in(0,2,4)) for x in s.split()]
CIAN,VIOL,ROSA=H('10243c 1c4c84 2c80bc 58b8e8 a4e4fc f0fcff'),H('1e1238 402878 6c44b4 9c74e4 ccacfc f8ecff'),H('34102c 742458 b43c84 e870ac fcacd0 ffecf4')
# espalda: (x, y raiz, largo, medio ancho, inclinacion: 0 arriba, negativo hacia atras); hombro: igual, delante; lomo: hasta que columna es ya cristal; tono de la piel
def C(r,espalda,hombro,lomo,tono,parte=.42): return dict(r=r,e=espalda,h=hombro,lomo=lomo,tono=tono,parte=parte)
GENTE={
 'SlimeGreen':     C(CIAN,((15,30,9,2.2,-34),(19,28,13,2.8,-8),(25,28,10,2.3,18),(28,31,6,1.7,42)),(),0,195,.8),
 'EyeWatcher':     C(VIOL,((16,29,10,2.1,-58),(17,26,12,2.5,-30),(21,24,10,2.1,-4),(25,25,7,1.8,24)),(),0,262,.6),
 'Minotaur':       C(VIOL,((14,29,7,1.6,-58),(15,26,10,2.,-34),(18,23,8,1.7,-12)),((16,27,4,1.2,-16),),15,255,.22),
 'WolfWarrior':    C(CIAN,((13,33,6,1.4,-62),(14,30,9,1.8,-38),(17,27,7,1.5,-16)),((16,31,4,1.1,-12),),13,205,.3),
 'GoblinAxe':      C(VIOL,((11,34,5,1.3,-62),(11,31,8,1.7,-40),(13,28,6,1.4,-18)),((12,32,4,1.1,-10),),10,262,.18),
 'GoblinShaman':   C(CIAN,((9,32,6,1.4,-62),(9,29,9,1.8,-40),(11,26,7,1.5,-20)),((11,30,4,1.1,-10),),8,200,.18),
 'SkeletonWarrior':C(CIAN,((15,32,5,1.3,-62),(15,29,9,1.8,-38),(17,26,7,1.5,-16)),((17,30,4,1.1,-10),),14,200,.3),
 'OrcBerserker':   C(VIOL,((9,33,6,1.4,-62),(9,29,10,2.,-40),(11,26,8,1.6,-18)),((11,29,4,1.2,-12),(14,29,3,1.,8)),8,262,.15),
}
def shard(a,x,y,L,w,lean,r,gl):
    """un prisma: cara clara a la izquierda, media, oscura; punta afilada y contorno de su color"""
    c=a.shape[0]; Y,X=np.mgrid[0:c,0:c].astype(float); q=math.radians(lean); dx,dy=X-x,Y-y; v=dx*math.sin(q)-dy*math.cos(q); u=dx*math.cos(q)+dy*math.sin(q); hom=L-w*1.9
    e=np.where(v<hom,w*(.8+.2*np.clip(v/max(1,hom),0,1)),w*np.clip((L-v)/max(.1,L-hom),0,1)); m=(np.abs(u)<=e)&(v>=-1)&(v<=L); f=np.zeros((c,c),bool); f[1:]|=m[:-1]; f[:-1]|=m[1:]; f[:,1:]|=m[:,:-1]; f[:,:-1]|=m[:,1:]; f&=~m
    a[f]=(*r[0],255); p=u/np.maximum(.6,e); i=np.where(p<-.25,4,np.where(p<.4,3,2)); i=np.where((v>hom)&(p<.2),np.minimum(5,i+1),i); i=np.where(v<L*.18,i-1,i)
    if gl is not None: i=np.where(np.abs(v-gl*L)<1.1,5,i)
    a[m]=np.concatenate([np.array(r,np.uint8)[i[m]],np.full((m.sum(),1),255,np.uint8)],1)
def viste(im,w,k,c,dx,dy,t,ok):
    a=np.array(im); src=a.copy(); ox,oy=c//2-20+dx,c-48+dy; r=w['r']; m=a[...,3]>8; rgb=a[...,:3]/255.; v=rgb.max(2); body=m&(v>.12)
    # la piel, fria y con el tono del cristal
    tono=np.array(colorsys.hsv_to_rgb(w['tono']/360,.5,1)); lum=(rgb*(.35,.5,.15)).sum(2); nueva=rgb*(1-w['parte'])+(np.clip(lum*1.15+.06,0,1)[...,None]*tono)*w['parte']; a[...,:3]=np.where(body[...,None],np.clip(nueva,0,1)*255,a[...,:3])
    if not ok: return Image.fromarray(a)
    X=np.arange(c)[None,:]-ox; Y=np.arange(c)[:,None]-oy; ramp=np.array(r,np.uint8)
    # el lomo ya es cristal: facetas inclinadas, no un tinte
    if w['lomo']:
        hy=CAVE[k]['head'][3]; borde=w['lomo']+((Y-hy)*.35)+((Y//3)%2); z=body&(X<borde)&(X>CAVE[k]['head'][0]-4)&(Y>hy-3)&(Y<hy+6)&(lum<.8); i=np.clip((lum*4.4+1.1+.8*(((X+Y)//3)%2)).astype(int),1,4); a[z,:3]=ramp[i[z]]
    fondo=np.zeros_like(a); gl=(t%16)/9.
    for j,(x,y,L,g,q) in enumerate(w['e']): shard(fondo,x+ox,y+oy,L,g,q,r,gl-j*.2 if 0<=gl-j*.2<=1 else None)
    out=np.array(Image.alpha_composite(Image.fromarray(fondo),Image.fromarray(a)))
    for x,y,L,g,q in w['h']: shard(out,x+ox,y+oy,L,g,q,r,None)
    for x,y in CAVE[k]['eyes']:
        x+=ox; y+=oy
        if 0<=x<c and 0<=y<c: out[y,x]=(*r[5],255)
        if 0<=x<c and 0<=y+1<c and src[y+1,x,3]>8: out[y+1,x]=(*r[4],255)
    return Image.fromarray(out)
def make(k):
    w=GENTE[k]; man=json.load(open(os.path.join(CH,k,k+'_animations.json'),encoding='utf-8')); c=man['cell']; idle=[x for x in man['clips'] if x['name']=='Idle' and x['dir']=='Right'][0]; track=Follow(cells(os.path.join(CH,k,idle['file']),c)[0],CAVE[k]['head'],c); memo={}; out={}
    for cl in man['clips']:
        if cl['dir']!='Right': continue
        fs=[]
        for t,im in enumerate(cells(os.path.join(CH,k,cl['file']),c)):
            b=im.tobytes()
            if b not in memo: memo[b]=track.at(im)
            e,dx,dy=memo[b]; fs.append(viste(im,w,k,c,dx,dy,t,e<48 and not(cl['name']=='Death' and (t>3 or e>40))))
        out[cl['name']]=fs
    return man,c,out
def save(k):
    man,c,out=make(k); key=k+TAIL; base=os.path.join(CH,key); clips=[]
    for cl in man['clips']:
        fs=out[cl['name']]; rel=cl['file'].replace(k+'_',key+'_'); q=os.path.join(base,rel); os.makedirs(os.path.dirname(q),exist_ok=True); s=Image.new('RGBA',(c*len(fs),c))
        for i,f in enumerate(fs): s.paste(f.transpose(Image.FLIP_LEFT_RIGHT) if cl['dir']=='Left' else f,(i*c,0))
        s.save(q); meta=open(os.path.join(CH,k,cl['file']+'.meta'),encoding='utf-8').read(); meta=re.sub(r'(?m)^guid: \w+','guid: '+hashlib.md5(('cris/'+rel).encode()).hexdigest(),meta,count=1).replace(k+'_',key+'_'); open(q+'.meta','w',encoding='utf-8',newline='\n').write(meta); clips.append(dict(cl,file=rel))
    json.dump(dict(man,character=key,source=str(man.get('source',''))+' + cristal (Tools/CharAnim/cristalinos.py)',clips=clips),open(os.path.join(base,key+'_animations.json'),'w',encoding='utf-8'),indent=1); return f'{key} {len(clips)}'
def shots(k):
    man,c,out=make(k); box=(c//2-28,c-56,c//2+28,c-4); at=[n for n in('Attack','SpecialAttack') if n in out]; run=[n for n in('Run','Walk') if n in out]
    return k,[im.crop(box) for im in[cells(os.path.join(CH,k,'Idle',k+'_Idle_Right.png'),c)[0],out['Idle'][0],out[run[0]][2] if run else out['Idle'][1],out[at[0]][len(out[at[0]])//2]]]
if __name__=='__main__':
    names=[x for x in sys.argv[1:] if x in GENTE] or list(GENTE)
    with Pool(4) as pool:
        if '--preview' in sys.argv:
            Z=4; W=56*Z; Hh=52*Z; sh=Image.new('RGBA',(W*8+20,Hh*((len(names)+1)//2)),(62,88,84,255))
            for i,(k,ims) in enumerate(pool.map(shots,names)):
                for j,im in enumerate(ims): sh.alpha_composite(im.resize((W,Hh),0),((i%2)*(W*4+20)+j*W,i//2*Hh))
            sh.save(sys.argv[sys.argv.index('--preview')+1])
        else: print(*pool.map(save,names,chunksize=1),sep='\n')
