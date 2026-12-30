"""Las bocas de cueva (y la mina) con el mismo diseno de piedras que le gusto al jugador, dibujadas con el pixel del heroe (2026-12-29):
cada piedra se separa, su contorno se redondea, las juntas quedan en 1 px y encima van filo de luz, sombra de apoyo, grietas y flecos de nieve o musgo."""
import numpy as np
from PIL import Image
def blur(m,s=1.25):
    r=int(3*s+.5); k=np.exp(-np.arange(-r,r+1)**2/(2*s*s)); k/=k.sum(); p=np.pad(m.astype(float),r); p=np.apply_along_axis(lambda v:np.convolve(v,k,'same'),0,p); p=np.apply_along_axis(lambda v:np.convolve(v,k,'same'),1,p); return p[r:-r,r:-r]
def lum(c): return .3*c[0]+.6*c[1]+.1*c[2]
def fina(im,seed=3,capa=None):
    a=np.array(im.convert('RGBA')); a[a[...,3]==0]=0; H,W=a.shape[:2]
    def fit(o): b=a[o[0]:,o[1]:]; b=b[:b.shape[0]//2*2,:b.shape[1]//2*2]; return (b[::2,::2]==b[1::2,1::2]).all(-1).mean()
    oy,ox=max(((y,x) for y in(0,1) for x in(0,1)),key=fit); h=a[oy::2,ox::2]; h=h[:(H-oy)//2,:(W-ox)//2]; hh,hw=h.shape[:2]
    vis=h[...,3]>0; q=np.pad(vis,1); borde=vis&~(q[:-2,1:-1]&q[2:,1:-1]&q[1:-1,:-2]&q[1:-1,2:]); u,n=np.unique(h[borde][:,:3],axis=0,return_counts=True); INK=u[n.argmax()]; ink=vis&(np.abs(h[...,:3].astype(int)-INK).max(-1)<=3)
    osc=vis&((h[...,:3]*np.array([.3,.6,.1])).sum(-1)<46)                                                    # el hueco no se mezcla con las piedras
    cuelga=np.zeros_like(osc); CL=None
    if capa is not None:
        n=osc&~ink; q=np.pad(n,1); cuelga=vis&~ink&~osc&(q[1:-1,:-2]|q[1:-1,2:])
        if cuelga.any(): c=h[cuelga][:,:3]; CL=c[np.argmax([lum(v) for v in c])].copy(); h=h.copy(); yy=np.where(n)[0].min(); h[cuelga]=h[n][np.argsort([lum(v) for v in h[n][:,:3]])[0]]; osc=osc|cuelga
    lab=np.zeros((hh,hw),int); k=0                                                                       # cada piedra, un numero
    for y in range(hh):
        for x in range(hw):
            if vis[y,x] and not ink[y,x] and not lab[y,x]:
                k+=1; st=[(y,x)]; lab[y,x]=k
                while st:
                    b,c=st.pop()
                    for d,e in((b+1,c),(b-1,c),(b,c+1),(b,c-1)):
                        if 0<=d<hh and 0<=e<hw and vis[d,e] and not ink[d,e] and not lab[d,e] and osc[d,e]==osc[b,c]: lab[d,e]=k; st.append((d,e))
    up=lambda m:np.repeat(np.repeat(m,2,0),2,1)
    sil=blur(up(vis),1.3)>.62; L=up(lab); F=np.stack([blur(L==i,1.5) for i in range(1,k+1)]); G=F.argmax(0)+1; o=np.zeros((*sil.shape,4),np.uint8); rng=np.random.RandomState(seed)
    PAL={}; idx=np.zeros(sil.shape,int)
    for i in range(1,k+1):
        cs,ct=np.unique(h[lab==i][:,:3],axis=0,return_counts=True); ordn=np.argsort([lum(c) for c in cs]); cs=cs[ordn]; PAL[i]=cs; T=np.stack([blur(up((lab==i)&(h[...,:3]==c).all(-1)),.95) for c in cs]); idx=np.where(G==i,T.argmax(0),idx)
    for i in range(1,k+1):
        m=(G==i)&sil; o[m]=np.concatenate([PAL[i][idx[m]],np.full((m.sum(),1),255)],1)
    # juntas de 1 px entre piedras y contorno
    j=np.zeros_like(sil); j[:-1]|=(G[:-1]!=G[1:]); j[:,:-1]|=(G[:,:-1]!=G[:,1:]); p=np.pad(sil,1); e=sil&~(p[:-2,1:-1]&p[2:,1:-1]&p[1:-1,:-2]&p[1:-1,2:]); line=(j|e)&sil
    tam={i:((G==i)&sil).sum() for i in PAL}; mix=lambda c,d,t:np.clip(c*(1-t)+np.array(d)*t,0,255).astype(np.uint8)
    boca=max((i for i in PAL if tam[i]>40),key=lambda i:-lum(np.median(h[lab==i][:,:3],0)))
    rgb=o[...,:3]; HH,WW=sil.shape
    for i in PAL:
        if i==boca or tam[i]<30: continue
        m=(G==i)&sil&~line; ys,xs=np.where(m)
        if not len(ys): continue
        q=np.pad(m,2); top=m&~q[1:-3,2:-2]; izq=m&~q[2:-2,1:-3]; bot=m&~q[3:-1,2:-2]; der=m&~q[2:-2,3:-1]; b2=m&~q[4:,2:-2]&~bot
        cx=(xs.min()+xs.max())/2
        for y,x in zip(*np.where((top|izq)&~bot&~der)):
            if x<cx+tam[i]**.5*.25: rgb[y,x]=mix(rgb[y,x],(255,255,250),.34)                            # filo de luz
        for y,x in zip(*np.where(bot|der)): rgb[y,x]=mix(rgb[y,x],INK,.42)                               # sombra de apoyo
        for y,x in zip(*np.where(b2)): rgb[y,x]=mix(rgb[y,x],INK,.18)
        if tam[i]>170:                                                                                   # una o dos grietas finas, en la parte de roca
            for _ in range(1+(tam[i]>420)):
                t=rng.randint(len(ys)); y,x=ys[t],xs[t]; g=0
                while (y<ys.min()+.5*(ys.max()-ys.min()) or not m[y,x]) and g<60: t=rng.randint(len(ys)); y,x=ys[t],xs[t]; g+=1
                dx=rng.choice([-1,1])
                for s in range(rng.randint(4,7)):
                    if not(0<y<HH-1 and 0<x<WW-1 and m[y,x] and m[min(HH-1,y+1),x]): break
                    rgb[y,x]=mix(rgb[y,x],INK,.5)
                    if m[y,x+1]: rgb[y,x+1]=mix(rgb[y,x+1],(255,255,250),.16)
                    y+=1; x+=dx if s%2 else 0
    # carambanos: en punta, de 3 a 1 px, colgados del dintel
    if CL is not None:
        cl=CL; base=np.median(h[lab==boca][:,:3],0); m=(G==boca)&sil&~line; xs=np.where(m[:HH//2+6].any(0))[0]; x=xs.min()+4; n=0; LG=(7,12,6,14,8,11,5,9)
        while x<xs.max()-2:
            col=np.where(m[:,x])[0]; y0=col.min(); lg=LG[n%8]
            for q in range(lg):
                w=3 if q<lg*.3 else 2 if q<lg*.65 else 1
                for i in range(w):
                    if y0+q<HH and m[y0+q,min(WW-1,x-1+i)]: rgb[y0+q,x-1+i]=mix(np.array(cl),base,.0 if i==0 else .28 if i==1 else .5)
            x+=(4,5,4,6)[n%4]; n+=1
    # flecos: la nieve o el musgo caen a mechones de 1 px sobre la roca
    if capa is not None:
        es=capa(rgb.astype(int))&sil&~line; src=rgb.copy(); w=0; d=0
        for x in range(WW):
            if w<=0: w=rng.randint(1,4); d=rng.choice([0,1,2,3],p=[.3,.3,.25,.15])
            w-=1
            for y in range(1,HH-4):
                if es[y,x] and not es[y+1,x] and not line[y+1,x] and G[y+1,x]!=boca:
                    for z in range(1,d+1):
                        if line[y+z,x] or not sil[y+z,x] or G[y+z,x]!=G[y,x]: break
                        rgb[y+z,x]=src[y,x]
                    z=d+1
                    if not line[y+z,x] and sil[y+z,x] and G[y+z,x]==G[y,x] and not es[y+z,x]: rgb[y+z,x]=mix(rgb[y+z,x],INK,.22)
    o[line]=(*INK,255); r=np.zeros_like(a); r[oy:oy+HH,ox:ox+WW]=o; return Image.fromarray(r)
nieve=lambda c:(c.min(-1)>195)
musgo=lambda c:(c[...,1]>c[...,0]+18)&(c[...,1]>c[...,2]+30)
if __name__=='__main__':
    import sys; A='G:/ERYNDOR_trabajo/Assets/Game/Resources/'; X=[('CaveMouth/cave_mouth_ice.png',nieve),('CaveMouth/cave_mouth_rock.png',musgo),('CaveMouth/cave_mouth_toxic.png',musgo),('South/Art/minehead.png',None)]; S=Image.new('RGB',(1010,1200),(84,108,84)); y=8
    for p,c in X:
        a=Image.open(A+p).convert('RGBA'); b=fina(a,3,c); z=5 if a.height<70 else 5
        for i,q in enumerate((a,b)): q=q.resize((q.width*z,q.height*z),0); q=q.crop(q.getbbox()); S.paste(q,(8+i*500,y),q)
        y+=q.height+10
    S.crop((0,0,1010,min(1200,y))).save(sys.argv[1])
