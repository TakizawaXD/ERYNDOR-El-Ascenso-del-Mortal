"""Las calaveras de la casa, tercera version (2026-12-29, "mas naturales y no roboticos"): los dibujos salen de calavera_hueso; aqui se colocan en estandartes, entrada, columna, monton y hechizo."""
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from calavera_hueso import modelo,pinta,mini,MINI,MICRO,PAL
import sys
A=sys.argv[1] if len(sys.argv)>1 else 'G:/ERYNDOR_trabajo/Assets/Game/Resources/'; Z='G:/ERYNDOR_video/arte_antes/Calaveras/'; K=(24,14,22); FE=((70,72,88),(150,156,176)); ORO=((122,78,26),(200,144,44),(246,206,96)); MAD=(92,62,40)
def pon(a,s,cx,top,recorta=False):
    """s centrado en cx desde la fila top; con recorta, solo donde ya hay tela"""
    x0=int(round(cx-s.shape[1]/2)); h=a[top:top+s.shape[0],x0:x0+s.shape[1]]; m=s[...,3]>0
    if recorta: m&=h[...,3]>0
    h[m]=s[m]
def ojos(s,c):
    """un punto de luz en cada cuenca de las pequenas"""
    s=s.copy(); s[7,3]=s[7,9]=(*c,255); return s
def emblema(pal):
    t=modelo(11,30,32,15,12.6,dientes=6); return pinta(t,pal)
def banderas():
    for n,pal in(('general_banner','viejo'),('orco_banner','hueso')):
        r=PAL[pal][1:4]; big=emblema(pal); peq=ojos(mini(MINI,pal),(176,80,250) if n[0]=='g' else (236,84,40)); a=np.array(Image.open(Z+n+'.png').convert('RGBA')); w=96; q=a.astype(int)
        for f in range(4):
            s=a[:,f*w:f*w+w]; t=q[:,f*w:f*w+w]; h=(t[...,3]>0)&(t[...,0]>125)&(t[...,1]>100)&(t[...,0]-t[...,2]<95)&(t[...,0]>=t[...,2]); h[75:]=False; L,k=nd.label(nd.binary_closing(h,iterations=2)|h); B=sorted((b for i,b in enumerate(nd.find_objects(L)) if (L[b]==i+1).sum()>40),key=lambda b:b[0].start); assert len(B)==2,(n,f,len(B))
            for i,b in enumerate(B):
                y0,y1,x0,x1=b[0].start,b[0].stop,b[1].start,b[1].stop; cx=(x0+x1)/2; m=np.zeros(h.shape,bool); m[max(0,y0-1):y1+1,max(0,x0-1):x1+1]=True; m&=nd.binary_dilation(nd.binary_fill_holes(L==L[b][L[b]>0][0]),iterations=1)
                if i==0: s[m]=0; pon(s,peq,cx,y1+1-14)
                else: s[m]=(*a[y1+3,f*w+int(cx),:3],255); pon(s,big,cx,(y0+y1)//2-16,True)
        for f in range(4):
            s=a[:,f*w:f*w+w]; t=s.astype(int); al=t[...,3]>0; X=np.arange(w); bar=[y for y in range(10,40) if al[y].sum()>36][0]; xs=np.where(al[bar+1])[0]; l,rr=xs.min(),xs.max()
            for x in(l+2,l+8,rr-8,rr-2): [s.__setitem__((bar-1-j,x+u),(*(K if abs(u)==2-j//2 or j==5 else FE[1] if u<=0 else FE[0]),255)) for j in range(6) for u in range(-(2-j//2),3-j//2)]
            c=(t[...,2]>110)&(t[...,0]<140)&(t[...,1]<60) if n[0]=='g' else (t[...,0]>110)&(t[...,1]<60)&(t[...,2]<60); c[:bar]=False; c[78:]=False; low=[]
            for x in range(l+4,rr-3):
                ys=np.where(c[:,x])[0]
                if len(ys)<6: continue
                y=ys.max(); s[bar+5,x]=(*ORO[1 if x%4 else 2],255); s[bar+6,x]=(*ORO[0],255)
                if al[min(95,y+1),x]: [s.__setitem__((y-j,x),(*ORO[2-j],255)) for j in(1,2)]
                if x%6==0: [s.__setitem__((yy,x),(*[int(v*.72) for v in s[yy,x,:3]],255)) for yy in range(bar+8,y-3) if c[yy,x] and s[yy,x,0]==t[yy,x,0]]
            for x,L_ in((l+1,9+f%2),(rr-1,7+(f+1)%2)):      # huesos que cuelgan de una cuerda
                [s.__setitem__((bar+4+j,x+(f%2 if j>4 else 0)),(*MAD,255)) for j in range(L_)]; yy=bar+4+L_; xx=x+f%2; s[yy-1:yy+7,xx-2:xx+3]=(*K,255); s[yy:yy+6,xx]=(*r[1],255); s[yy:yy+6,xx-1]=(*r[2],255); s[yy,xx+1]=s[yy+5,xx+1]=(*r[1],255); s[yy+2:yy+4,xx-1]=(*K,255)
        Image.fromarray(a).save(A+'GiantFx/'+n+'.png')
def gigante():
    """la entrada: la boca abierta es el paso; el fuego vive dentro de las cuencas"""
    t=modelo(17.4,64,64,32,31,abierta=True,cuernos=True); base=pinta(t); fr=[]; VD=((58,78,44),(98,128,62)); rng=np.random.RandomState(4); L,_=nd.label(t==-1); oj=[L==L[int(31+17.4*.39),int(32+k*17.4*.41)] for k in(-1,1)]
    m=t>=0; borde=m&~np.roll(m,1,0); mus=[(y,x) for y,x in zip(*np.where(borde)) if y>22 and rng.rand()<.0 or (y in range(16,24) and x in range(17,25)) or (y>54)]
    for y,x in mus:
        for d in range(rng.randint(1,3)):
            if y+d<64 and m[y+d,x]: base[y+d,x]=(*VD[(d+x)%2],255)
    for f in range(6):
        a=base.copy()
        for k,o in enumerate(oj):
            ys,xs=np.where(o); cx=xs.mean(); fo=ys.max(); al=np.ptp(ys)
            for y,x in zip(ys,xs):
                h=(fo-y)/al; w=np.sin((f+k*2)/6*2*np.pi+h*4)*.9*h; q=abs(x-cx-w)/(4.4*(1-h)**.7+.01); tope=.86+.08*np.sin((f*2+k*3)/6*2*np.pi)
                if h<tope and q<1: a[y,x]=(*((255,226,130) if q<.32 and h<.34 else (250,158,52) if q<.62 and h<.6 else (206,66,30)),255)
        fr.append(a)
    o=np.concatenate(fr,1); Image.fromarray(np.repeat(np.repeat(o,2,0),2,1)).save(A+'HellFx/craneo.png'); print('entrada filas',np.where((o[...,3]>0).any(1))[0][[0,-1]]*2)
def resto():
    a=np.array(Image.open(Z+'columna.png').convert('RGBA')); c=a[:,96:].copy(); c[12:32,12:38]=a[12:32,12:38]; a[:,96:]=c; pon(a[:,96:],ojos(mini(MINI),(255,132,40)),24,15); Image.fromarray(a).save(A+'HellFx/columna.png')
    p=np.zeros((20,30,4),np.uint8)
    for cx,top,v in((15,0,0),(11,6,1),(19,6,0),(7,12,0),(15,12,1),(23,12,0)): m=mini(MICRO,'viejo' if v else 'hueso'); pon(p,m[:,::-1] if v else m,cx,top)
    Image.fromarray(p).save(A+'CastleDecor/castle_skullpile.png'); s=np.array(Image.open(Z+'skull.png').convert('RGBA'))
    for f in range(6):
        q=s[:,f*40:f*40+40]; h=(q[...,3]>0)&(q[...,0]>140)&(q[...,1]>120); ys,xs=np.where(h); q[ys,xs]=(*[124,48,220],255); pon(q,ojos(mini(MINI),(190,90,255)),(xs.min()+xs.max()+1)/2,(ys.min()+ys.max())//2-7)
    Image.fromarray(s).save(A+'SummonerFx/skull.png')
if __name__=='__main__': banderas(); gigante(); resto()
