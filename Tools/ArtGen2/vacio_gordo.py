"""El Vacio con pixel grueso (2026-12-29): cada 2x2 del dibujo pasa a ser un solo color, sin grano; lo que brilla y las ramas finas no se pierden, y el contorno se rehace. Lee siempre los originales guardados: se puede repetir."""
import glob,os,sys
from multiprocessing import Pool
import numpy as np
from PIL import Image
ANTES='G:/ERYNDOR_video/arte_antes/';R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Assets','Game','Resources'); K=(10,6,18)
LISOS=('abismo','puente','puente_fantasma')
def sh(m,y,x): o=np.zeros_like(m); H,W=m.shape[:2]; o[max(0,y):H+min(0,y),max(0,x):W+min(0,x)]=m[max(0,-y):H-max(0,y),max(0,-x):W-max(0,x)]; return o
def bl(a): H,W=a.shape[:2]; return a.reshape(H//2,2,W//2,2,*a.shape[2:]).swapaxes(1,2).reshape(H//2,W//2,4,*a.shape[2:])
def plano(rgb,n):
    im=Image.fromarray(rgb.reshape(1,-1,3)).quantize(n,method=1); im=im.quantize(n) if False else im; return np.array(im.convert('RGB')).reshape(-1,3)
def gordo(im,suelo=False,n=16,luz=1.,chico=False):
    a=np.array(im.convert('RGBA')); H,W=a.shape[:2]; a=np.pad(a,((0,H%2),(0,W%2),(0,0))); al=a[...,3].copy(); m=al>70; rgb=a[...,:3].copy(); lum=rgb.astype(float).max(-1); dark=lum<44; borde=m&~(sh(m,1,0)&sh(m,-1,0)&sh(m,0,1)&sh(m,0,-1)); tiene=not suelo and borde.any() and (dark&borde).sum()>.5*borde.sum()
    if tiene: m2=m&~(borde&dark); m=m2 if m2.sum()>m.sum()*.3 else m
    if m.any() and n: rgb[m]=plano(rgb[m],n)
    if luz!=1: q=rgb.astype(float); L=q.max(-1,keepdims=True); rgb=np.clip(np.where((L>24)&(L<150),q*luz+4,q),0,255).astype(np.uint8)
    ab=m&sh(m,0,-1)&sh(m,-1,0)&sh(m,-1,-1); ab=ab|sh(ab,0,1)|sh(ab,1,0)|sh(ab,1,1); fino=m&~ab      # lo que mide un pixel de ancho
    M,F,C,AL=bl(m),bl(fino),bl(rgb).astype(int),bl(al).astype(int); on=(M.sum(-1)>=2)|F.any(-1); V=C.max(-1)*2+C.sum(-1); V=np.where(M,V,-1); key=C[...,0]*65536+C[...,1]*256+C[...,2]; key=np.where(M,key,-1); cnt=(key[...,:,None]==key[...,None,:]).sum(-1)*M
    med=np.where(M,V,0).sum(-1)/np.maximum(1,M.sum(-1)); top=V.max(-1); brilla=(top>med*1.45+70)&(top>430); score=cnt*10000-V; pick=np.where(brilla,V.argmax(-1),np.where(M,score,-10**9).argmax(-1)); Y,X=np.mgrid[0:on.shape[0],0:on.shape[1]]; o=np.zeros((*on.shape,4),np.uint8); o[...,:3]=C[Y,X,pick]; o[...,3]=np.where(on,np.where(M,AL,0).max(-1),0)
    if suelo: o[...,3]=np.where(on,255,0) if (al>250).all() else o[...,3]
    # motas sueltas fuera
    for _ in range(1):
        s=o[...,:3].astype(int); nb=[sh(s,*d) for d in((1,0),(-1,0),(0,1),(0,-1))]; ig=sum((np.abs(q-s).sum(-1)<14) for q in nb); cen=(ig==0)&(s.max(-1)<(250 if suelo else 140))&(sum((np.abs(nb[0]-q).sum(-1)<30) for q in nb)>=3); cen[0]=cen[-1]=False; cen[:,0]=cen[:,-1]=False; o[...,:3][cen]=nb[0][cen]
    if tiene: on=o[...,3]>0; e=(sh(on,1,0)|sh(on,-1,0)|sh(on,0,1)|sh(on,0,-1))&~on; o[e]=(*K,255)
    if chico: return Image.fromarray(o)
    return Image.fromarray(np.repeat(np.repeat(o,2,0),2,1)[:H,:W])
def uno(f):
    d,n=os.path.split(f); d=os.path.basename(d); im=Image.open(f); b=n[:-4]
    if b in('map','prev'): return
    if d=='VoidGround': g=gordo(im,True,0)
    elif b in LISOS: g=gordo(im,True,16)
    else: g=gordo(im,False,28 if b=='portal' else 16,1.22)
    assert g.size==im.size; g.save(os.path.join(R,d,n),optimize=True)
if __name__=='__main__':
    L=[f for f in glob.glob(ANTES+'VoidFx/*.png')+glob.glob(ANTES+'VoidGround/*.png') if len(sys.argv)<2 or os.path.basename(f)[:-4] in sys.argv]
    with Pool(4) as p: p.map(uno,L)
    print(len(L))
