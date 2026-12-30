"""Quita el ruido de un dibujo (2026-12-29): pocos colores y ninguna mancha de menos de N pixeles, como los personajes.
Uso: python Tools/ArtGen2/planos.py salida_vista.png archivo...   (solo vista)   |   --escribe archivo..."""
import sys,numpy as np
from PIL import Image
from scipy.ndimage import label,binary_dilation
def flat(im,colors=14,small=5):
    a=np.array(im.convert('RGBA')); m=a[...,3]>127
    if not m.any(): return im
    q=Image.fromarray(np.where(m[...,None],a[...,:3],0).astype(np.uint8)).quantize(colors+1,Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE)
    pal=np.array(q.getpalette()[:3*(colors+1)]).reshape(-1,3); ix=np.array(q).astype(int); rgb=pal[np.clip(ix,0,len(pal)-1)].astype(float); L=a[...,:3].astype(float)
    ink=m&(L.sum(-1)<130); hot=m&(L.max(-1)>215)&(L.max(-1)-L.min(-1)>70)          # contorno y luces se respetan
    ix[~m]=-1; free=m&~ink&~hot
    for size in (2,3,small):
        for v in np.unique(ix[free]):
            lab,n=label((ix==v)&free)
            if not n: continue
            cnt=np.bincount(lab.ravel())
            for k in np.where(cnt<size)[0]:
                if k==0: continue
                ys,xs=np.where(lab==k); y0,x0=max(0,ys.min()-1),max(0,xs.min()-1); s=np.s_[y0:ys.max()+2,x0:xs.max()+2]; c=lab[s]==k
                r=binary_dilation(c)&~c&free[s]; w=ix[s][r]
                if len(w): ix[s][c]=np.bincount(w).argmax()
    out=a.copy(); out[free,:3]=pal[np.clip(ix[free],0,len(pal)-1)]; out[...,3]=np.where(m,255,0); return Image.fromarray(out)
if __name__=='__main__':
    if sys.argv[1]=='--escribe':
        for f in sys.argv[2:]: flat(Image.open(f)).save(f,'PNG')
    else:
        P=[(Image.open(f).convert('RGBA')) for f in sys.argv[2:]]; Z=3; W=1900; S=Image.new('RGB',(W,2400),(74,104,70)); x=y=0; h=0
        for a in P:
            a=a.crop(a.getbbox()); b=flat(a); w=(a.width*2+4)*Z
            if x+w>W: x=0; y+=h+6; h=0
            for i,t in enumerate((a,b)): t=t.resize((t.width*Z,t.height*Z),0); S.paste(t,(x+i*(a.width+2)*Z,y),t)
            x+=w+12; h=max(h,a.height*Z)
        S.crop((0,0,W,y+h)).save(sys.argv[1])
