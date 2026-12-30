"""El suelo del Vacio con pixel grande (2x2) y formas naturales (2026-12-29): misma silueta y mismos caminos que paint_void.py (parte de su dibujo guardado), pero roca natural en los acantilados,
tierra y piedra con trazos en vez de tramas, losas gastadas en los caminos y vetas finas. Uso: suelo_vacio.py [carpeta]   (sin carpeta escribe en Resources)"""
import os,sys
import numpy as np
from scipy import ndimage as nd
from PIL import Image
from natural import suave
ANT='G:/ERYNDOR_video/arte_antes/VoidGround/'; RES='G:/ERYNDOR_trabajo/Assets/Game/Resources/'; OUT=sys.argv[1] if len(sys.argv)>1 else RES+'VoidGround/'
hx=lambda s:np.array([[int(x[i:i+2],16) for i in(0,2,4)] for x in s.split()],np.uint8)
# por region: grieta, sombra, base, claro, luz
SU=dict(P='342e4c 4a4266 5a5178 6a608a 8276a4',B='1c3038 2a464c 36585a 446a66 5e8a7c',A='22345c 304a78 3c5a8c 4a6c9e 6890bc',M='2a3258 3a4470 465284 546296 7080b0',C='3c3a4a 54525f 646270 767482 94929e',F='4a2c3c 623e4c 74505a 88606a a67c80',T='3a2660 4e367c 5e4490 7054a4 8e70c0',N='261a3c 362650 443162 523c74 6c5290').items()
SU={k:hx(v) for k,v in SU}; SU['~']=hx('10183c 182450 203062 2a3e78 3c5698')
VE=dict(P='a898e8',B='68d8a8',A='7cd4fc',M='78a8f4',C='dcd4e4',F='fc6c70',T='dc94fc',N='f8507c'); RI=hx('171028 332a58 4c4080 6a5ca6 9284cc c4b8f0')
MAR=((74,62,112),(60,50,94),(38,31,64),(27,22,48),(142,128,190),(112,98,160),(78,66,122),(52,43,86))
def ru(h,w,s,seed):
    if np.max(s)>6: k=4; n=nd.zoom(ru(h//k+3,w//k+3,np.array(s)/k,seed),k,order=1)[:h,:w]; return n
    n=nd.gaussian_filter(np.random.RandomState(seed).rand(h,w).astype(np.float32),s); return (n-n.mean())/n.std()
def main():
    L=open(RES+'Void.txt',encoding='utf-8').read().split('\n'); W,H=map(int,L[0].split()[1:3]); i,j=L.index('TERRAIN')+1,L.index('REGIONS')+1; T=np.array([list(r) for r in L[i:i+H]]); R=np.array([list(r) for r in L[j:j+H]]); h,w=H*16,W*16
    im=np.zeros((3072,4096,4),np.uint8)
    for a in range(8):
        for b in range(6): im[b*512:b*512+512,a*512:a*512+512]=np.array(Image.open(f'{ANT}void_ground_{a}_{b}.png').convert('RGBA'))
    im=im[:h,:w]; al=im[...,3]>0; cod=im[...,0].astype(int)*65536+im[...,1].astype(int)*256+im[...,2]; negro=al&(cod==9*65536+8*256+14); cl=al&np.isin(cod,[a*65536+b*256+c for a,b,c in MAR])
    im,al,cod,negro,cl=im[1::2,1::2],al[1::2,1::2],cod[1::2,1::2],negro[1::2,1::2],cl[1::2,1::2]; h,w=h//2,w//2; ent=im[...,3].copy()
    cl=nd.binary_closing(cl,iterations=1)&al&~negro; cl=nd.binary_opening(cl); su=al&~negro&~cl; su=nd.binary_opening(su); cl=al&~negro&~su
    # bordes entre regiones: se deshilachan
    Y,X=np.mgrid[0:h,0:w]; dx,dy=(ru(h,w,5,1)*3.5).astype(int),(ru(h,w,5,2)*3.5).astype(int); cy,cx=np.clip(Y+dy,0,h-1)//8,np.clip(X+dx,0,w-1)//8; reg=R[cy,cx]; ter=T[cy,cx]; reg=np.where(ter=='w','~',reg)
    cam=nd.gaussian_filter(np.kron(T=='p',np.ones((8,8),np.float32)),2.5); cf=cam+ru(h,w,1.4,5)*.09+ru(h,w,5.5,6)*.1; cam=cf>.5
    fino=nd.rotate(nd.gaussian_filter(np.random.RandomState(7).rand(1400,1400).astype(np.float32),(.55,1.6)),24,reshape=False,mode='wrap')[188:1212,188:1212]; fino=(fino-fino.mean())/fino.std(); fino=np.tile(fino,(3,4))[:h,:w]
    gr=ru(h,w,6,8); me=ru(h,w,(1.3,2.4),9); v=gr*.36+me*.26; niv=np.digitize(v,(-.62,.46,.98))+1; niv[me>2.5]=4
    # piedrecitas y losas
    o=np.zeros((h,w,3),np.uint8); D=nd.distance_transform_edt(su)
    r=np.random.RandomState(4); fil=Y//8; des=r.randint(0,12,h)[fil]; an=r.randint(9,14,h)[fil]; lx=(X+des+ru(h,w,1.8,11).astype(np.float32)*.6).astype(int)%an; ly=(Y+(ru(h,w,2.2,12)*.6).astype(int))%8; tl=np.random.RandomState(5).rand(9973)[((X+des)//an*131+fil*977)%9973]; roto=ru(h,w,2.6,13)<-1.05+1.5*np.clip(.95-cf,0,.6)
    junta=(lx==0)|(ly==0); losa=cam&~roto; q=np.where(junta,0,np.where(ly==1,3,np.where(tl>.66,3,np.where(tl<.2,1,2)))); niv=np.where(losa,q,niv); mar=(ter=='w')
    olas=mar&(np.abs(np.sin(Y*.55+np.sin(X*.09)*2.2+gr*1.3))<.16)&(ru(h,w,(1.2,4),19)>.9); niv=np.where(mar,np.clip(np.digitize(gr*.6+me*.12,(-.7,.5,1.5))+0,0,3),niv); niv[olas]=4
    for k,p in SU.items(): m=su&(reg==k); o[m]=p[niv[m]]
    m=su&~np.isin(reg,list(SU)); o[m]=SU['P'][niv[m]]
    dentro=(D>4)&~cam&~mar
    # grietas de luz: finas, con su sombra
    ve=np.abs(ru(h,w,8,41)+.3*ru(h,w,2.4,42)); hot=ru(h,w,15,43)>1.25; g=dentro&hot; somb=g&(ve<.13); o[somb]=(o[somb]*.68).astype(np.uint8)
    for k,c in VE.items(): m=g&(reg==k)&(ve<.055); o[m]=hx(c)[0]
    # raices en el bosque: a trozos, no una red entera
    ra=dentro&(reg=='B')&(np.abs(ru(h,w,6,47))<.09)&(ru(h,w,8,48)>.75); o[nd.shift(ra,(1,1),order=0)]=SU['B'][0]; o[ra]=(96,88,74)
    # cantos y matas de hierba palida, de la mano del suelo
    n=int(su.sum()/1500); ys,xs=np.where(dentro[::1,::1]&(X%3==0)&(Y%3==0)); pk=r.choice(len(ys),n*3,replace=False)
    for c,(y,x) in enumerate(zip(ys[pk],xs[pk])):
        if y<8 or x<8 or y>h-8 or x>w-8: continue
        p=SU.get(reg[y,x],SU['P'])
        if c%3==0:
            a=1+(c//3)%2
            for yy in range(-a,a+1):
                for xx in range(-a-1,a+2):
                    d=(xx/(a+.9))**2+(yy/(a+.2))**2
                    if d<1: o[y+yy,x+xx]=p[4] if xx+yy<-a*.6 else p[3] if xx+yy<a*.5 else p[1]
                    elif d<1.9 and yy>0: o[y+yy,x+xx]=p[0]
        elif c%3==1:
            for t in range(4): 
                l=1+(c+t*3)%3
                for z in range(l): o[y-z,x+t*2+(z//2)*((t%2)*2-1)]=p[2+min(2,z)]
        else: o[y,x:x+2]=p[0]; o[y-1,x:x+2]=p[4]
    b=su&(D<=3); k=np.clip(D[b]/3,0,1)[:,None]; o[b]=(o[b]*(.8+.2*k)).astype(np.uint8)
    # acantilado: roca en vertical, iluminada arriba
    arr=np.zeros((h,w),np.float32); 
    acc=np.zeros(w,np.float32)
    for y in range(h): acc=np.where(cl[y],acc+1,0); arr[y]=acc
    n1=ru(h,w,(3.4,1.5),21); lado=n1-np.roll(n1,1,1); lum=.56+.17*n1+.32*np.clip(-lado,-1,1)-.02*np.minimum(arr,20)+np.where(arr<1.5,.45,0); dl=nd.distance_transform_edt(cl); lum=np.where(dl<1.1,.02,lum)
    o[cl]=RI[np.clip(np.digitize(lum,(.16,.34,.52,.72,.98)),0,5)][cl]
    bor=su&nd.binary_dilation(~su); o[bor]=np.where(nd.binary_dilation(cl)[bor][:,None],o[bor],hx('140e24')[0])
    o[negro]=(9,8,14); im=suave(np.dstack([np.where(al[...,None],o,im[...,:3]),ent])); h,w=h*2,w*2; os.makedirs(OUT,exist_ok=True); full=np.zeros((3072,4096,4),np.uint8); full[...,:3]=(9,8,14); full[...,3]=255; full[:h,:w]=im
    for a in range(8):
        for c in range(6): Image.fromarray(full[c*512:c*512+512,a*512:a*512+512]).save(f'{OUT}void_ground_{a}_{c}.png',compress_level=6)
    yy,xx=(np.arange(H*3)*16)//3+2,(np.arange(W*3)*16)//3+2; mp=im[yy][:,xx]; ma=np.where(mp[...,3:]>0,np.minimum(255,mp[...,:3]*1.15),(8,6,16)).astype(np.uint8); ma[np.kron(T=='=',np.ones((3,3),bool))]=(150,134,206)
    old=Image.open(ANT+'map.png'); Image.fromarray(ma).convert(old.mode).save(OUT+'map.png')
    if len(sys.argv)>1: Image.fromarray(np.where(im[...,3:]>0,im[...,:3],np.array((6,5,14),np.uint8))).save(OUT+'todo.png',compress_level=1)
main()
