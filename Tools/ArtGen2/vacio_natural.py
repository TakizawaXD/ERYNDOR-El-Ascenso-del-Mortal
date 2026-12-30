"""El Vacio claro sin perder su dibujo (2026-12-29): las formas originales, al grano del heroe, con la piedra y la madera negras pasadas a lavanda clara, luz desde arriba a la izquierda y contorno oscuro. Sustituye a vacio_gordo y vacio_claro."""
import glob,os,sys
import numpy as np
from scipy import ndimage as nd
from PIL import Image
OUT=sys.argv[1] if len(sys.argv)>1 else 'G:/ERYNDOR_trabajo/Assets/Game/Resources/'; ANT='G:/ERYNDOR_video/arte_antes/'
K=np.array((22,14,38)); hx=lambda s:np.array([[int(x[i:i+2],16) for i in(0,2,4)] for x in s.split()],float)
PIEDRA=hx('3c3264 5c5290 8278b4 aca4d4 d4d0f0 f4f2ff'); MADERA=hx('40284c 6a4468 966680 c0909c e4bcb8 f8e4d4'); PIZARRA=hx('28305c 3c4c84 5c74ac 8ca4cc bcd0e8 e8f4fc')
DE_MADERA=('arbol','arbol2','arbol_ojo','barco','raiz','jaula','reloj'); DE_PIZARRA=('campana','silueta','estandarte','farol'); IGUAL=('abismo','portal','sombra_cruza','ojos','puente','puente_fantasma','eco','rayo','sello','fisura','estallido','columna_vacio','esfera')
def claro(im,ramp,n):
    a=np.array(im).astype(int); o=a.copy(); al=a[...,3]>60; c=a[...,:3].astype(float); mx=c.max(-1); mn=c.min(-1); sat=(mx-mn)/np.maximum(1,mx)
    fuera=~al; borde=al&(nd.binary_dilation(fuera)|False); borde[0]&=False
    vivo=al&(((sat>.42)&(mx>78))|(mx>175)); gris=al&~vivo; cont=borde&gris&(mx<48)
    d=nd.distance_transform_edt(al); g=nd.gaussian_filter(d,1.); gy,gx=np.gradient(g); luz=np.clip((gx+gy*1.1)*.26,-.13,.13)
    cu=gris&~cont; v=np.zeros(mx.shape); 
    if cu.any(): lo,hi=np.percentile(mx[cu],(3,97)); v=np.clip((mx-lo)/max(16,hi-lo),0,1)*.8+.1; oscuro=np.median(mx[cu])<34; v=v+(.28 if oscuro else .0)*(1-v)
    i=np.clip(np.digitize(v+luz,(.12,.32,.54,.76,.95)),0,5); o[...,:3][cu]=ramp[i][cu]; o[...,:3][cont]=K
    k=np.clip(1.18+(120-mx)*.002,1.,1.4)[...,None]; o[...,:3][vivo]=np.clip(c*k+8,0,255)[vivo]; return Image.fromarray(o.astype(np.uint8))
def grande(im):
    """pixel grande: de cada 2x2 queda un color de los que ya habia (el mas repetido; lo vivo y los ojos mandan) y el contorno se rehace"""
    a=np.array(im).astype(int); h,w=a.shape[0]//2,a.shape[1]//2; q=a[:h*2,:w*2].reshape(h,2,w,2,4).transpose(0,2,1,3,4).reshape(h,w,4,4); al=q[...,3]>60; c=q[...,:3]; mx,mn=c.max(-1),c.min(-1); osc=(c==K).all(-1)
    viv=al&((mx-mn)>.5*np.maximum(1,mx))&(mx>120); p=np.where(al,1.,-9)-np.where(osc,.8,0)+viv*.9; ig=(c[:,:,:,None]==c[:,:,None]).all(-1)&al[:,:,None]; p=p+ig.sum(-1)*.45; i=p.argmax(-1); o=np.take_along_axis(q,i[...,None,None],2)[:,:,0]; n=al.sum(-1); lle=n>=2; o[~lle]=0; o[lle,3]=np.maximum(o[lle,3],o[lle,3])
    cu=lle&~osc.all(-1); fu=nd.binary_dilation(cu,nd.generate_binary_structure(2,1))&~cu; solido=(q[...,3].max(-1)>200); fu&=nd.binary_dilation(solido&cu); o[fu]=(*K,255)
    r=np.repeat(np.repeat(o,2,0),2,1); f=np.zeros(np.array(im).shape,int); f[:h*2,:w*2]=r; return Image.fromarray(f.astype(np.uint8))
def pulir(im):
    """el pixel del heroe sin granos: un pixel que no se parece a ningun vecino toma el color del vecino que manda; lo vivo (ojos, luces) se queda"""
    a=np.array(im).astype(int)
    for _ in range(2):
        P=np.pad(a,((1,1),(1,1),(0,0)),mode='edge'); V=np.stack([P[1+y:P.shape[0]-1+y,1+x:P.shape[1]-1+x] for y in(-1,0,1) for x in(-1,0,1) if x or y]); ig=(V==a).all(-1).sum(0); mx,mn=a[...,:3].max(-1),a[...,:3].min(-1); viv=(mx-mn>.5*np.maximum(1,mx))&(mx>120); osc=(a[...,:3]==K).all(-1)
        vot=np.stack([((V==v).all(-1)).sum(0) for v in V]); j=vot.argmax(0); nue=np.take_along_axis(V,j[None,...,None],0)[0]; m=(a[...,3]>60)&(ig<=1)&~viv&~osc&(nue[...,3]>60)&~((nue[...,:3]==K).all(-1)); a[m]=nue[m]
    return Image.fromarray(a.astype(np.uint8))
def cuadros(im,n):
    if '--grande' not in sys.argv: return pulir(im) if n!='abismo' else im
    from vacio_claro import D
    k=D[n][0] if n in D else 1; w=im.width//k; o=im.copy()      # cada cuadro por su lado: el contorno no pasa al vecino
    if n=='abismo' or w%2: return im
    for i in range(k): o.paste(grande(im.crop((i*w,0,i*w+w,im.height))),(i*w,0))
    return o
def suelo(im):
    """el suelo, un poco mas claro y menos plano, para que las cosas se separen de el; el abismo sigue negro"""
    a=np.array(im); c=a[...,:3].astype(float); mx=c.max(-1); m=(a[...,3]>0)&(mx>26); f=(1.16+np.clip(mx-60,0,120)*.0018)[...,None]; c2=c*f+np.array((5,5,10)); a[...,:3][m]=np.clip(c2,0,255)[m]; return Image.fromarray(a)
if __name__=='__main__':
    os.makedirs(OUT+'VoidFx',exist_ok=True); os.makedirs(OUT+'VoidGround',exist_ok=True)
    for p in sorted(glob.glob(ANT+'VoidFx/*.png')):
        n=os.path.basename(p)[:-4]; im=Image.open(p).convert('RGBA'); cuadros(im if n in IGUAL else claro(im,MADERA if n in DE_MADERA else PIZARRA if n in DE_PIZARRA else PIEDRA,n),n).save(OUT+'VoidFx/'+n+'.png',optimize=True)
    if '--suelo' in sys.argv:
        for p in glob.glob(ANT+'VoidGround/*.png'): suelo(Image.open(p).convert('RGBA')).save(OUT+'VoidGround/'+os.path.basename(p),optimize=True)
