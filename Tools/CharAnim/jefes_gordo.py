"""Pixel gordo para los jefes (2026-12-29): cada bloque de K x K se queda con un solo color y el contorno se vuelve a trazar.
El juego los dibuja a 2/3, asi que K=2 da pixeles algo mas gordos que los del heroe; con 3 se pierden las caras. Uso: python jefes_gordo.py CARPETA (hojas *_animations.json)"""
import sys,os,json,glob,numpy as np
from PIL import Image
K=2; INK=np.array((18,14,20))
def gordo(a,k=K):
    """a: HxWx4. Color del bloque: la media de sus pixeles que se parecen al mas comun, sin la tinta; las luces ganan"""
    h,w=a.shape[:2]; H,W=-(-h//k),-(-w//k); b=np.zeros((H*k,W*k,4),np.uint8); b[:h,:w]=a
    b=b.reshape(H,k,W,k,4).transpose(0,2,1,3,4).reshape(H,W,k*k,4).astype(int); al=b[...,3]>127; rgb=b[...,:3]; L=rgb.sum(-1)
    ink=al&(L<105); body=al&~ink; n=al.sum(-1); nb=body.sum(-1); full=(n>=k*k*.45); sat=rgb.max(-1)-rgb.min(-1); hot=body&(rgb.max(-1)>225)&((sat>90)|(L>640))
    d=np.abs(rgb[:,:,:,None]-rgb[:,:,None,:]).sum(-1); near=(d<70)&body[:,:,None,:]&body[:,:,:,None]; best=near.sum(-1).argmax(-1); take=np.take_along_axis(near,best[...,None,None],2)[:,:,0]
    take=np.where((hot.sum(-1)>=k)[...,None],hot,take); c=(rgb*take[...,None]).sum(2)/np.maximum(1,take.sum(-1))[...,None]
    line=full&(ink.sum(-1)>=k*k*.56)|full&(nb==0); c=np.where(line[...,None],INK,c); q=20; c=np.where(line[...,None],c,np.round(c/q)*q)
    e=np.zeros_like(full); e[1:]|=full[:-1]; e[:-1]|=full[1:]; e[:,1:]|=full[:,:-1]; e[:,:-1]|=full[:,1:]; e&=~full
    o=np.zeros((H,W,4),np.uint8); o[...,:3]=np.clip(c,0,255); o[...,3]=np.where(full,255,0); o[e]=(*INK,255); return np.repeat(np.repeat(o,k,0),k,1)[:h,:w]
def hoja(p,cell):
    a=np.array(Image.open(p).convert('RGBA'))
    for y in range(0,a.shape[0],cell):
        for x in range(0,a.shape[1],cell):
            f=a[y:y+cell,x:x+cell]
            if f[...,3].any(): a[y:y+cell,x:x+cell]=gordo(f)
    Image.fromarray(a).save(p,optimize=True)
def uno(j):
    d=json.load(open(j,encoding='utf8')); b=os.path.dirname(j)
    if d.get('pixel')==K: return d['character']+' ya'
    for r in sorted({c['file'] for c in d['clips']}): hoja(os.path.join(b,r),d['cell'])
    d['pixel']=K; json.dump(d,open(j,'w',encoding='utf8'),indent=1); return d['character']
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(3) as p:
        for r in p.imap_unordered(uno,glob.glob(sys.argv[1]+'/*/*_animations.json')): print(r,flush=True)
