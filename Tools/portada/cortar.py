# cuts the title picture into its moving pieces. usage: python cortar.py base.png out_dir
import sys,numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter as gf, binary_dilation as dil, binary_fill_holes as fill, label
src,O=sys.argv[1],sys.argv[2]+'/'; im=np.array(Image.open(src).convert('RGB')).astype(float); H,W=im.shape[:2]; yy,xx=np.mgrid[0:H,0:W].astype(float)
lum=im@[.3,.59,.11]; R,G,Bl=im[...,0],im[...,1],im[...,2]
def poly(p): m=Image.new('L',(W,H)); ImageDraw.Draw(m).polygon([tuple(q) for q in p],fill=1); return np.array(m)>0
def heal(a,m):                                                       # what is behind: the surroundings flow in, coarse to fine
    out=a.copy(); known=(~m).astype(float)
    acc=np.zeros_like(a); w=np.zeros(m.shape)
    for s in (2,4,8,16,32,64):
        k=gf(known,s); v=np.dstack([gf(a[...,c]*known,s) for c in range(3)])/np.maximum(k,1e-6)[...,None]; t=np.clip(k*3,0,1)*(1-w); acc+=v*t[...,None]; w+=t
    acc/=np.maximum(w,1e-6)[...,None]; r=np.random.default_rng(2); n=gf(r.random(m.shape),1.6); n=np.floor((n-n.mean())/n.std()*1.2)
    out[m]=(acc+n[...,None]*1.6)[m]; e=gf(m.astype(float),1.5)[...,None]*(~m)[...,None]; return out
def save(rgb,a,n,box):
    x0,y0,x1,y1=box; q=np.dstack([np.clip(rgb,0,255),np.clip(a,0,255)]).astype(np.uint8)[y0:y1,x0:x1]; Image.fromarray(q,'RGBA').save(O+n+'.png')
sm=lambda a,b,x: np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1)); win=lambda v,a,b,f: sm(a,a+f,v)*(1-sm(b-f,b,v))
bg=im.copy(); pos=[]
# ---- the floating stones
Z=lambda x,y:(960+x/3,380+y/3)
ST=[(648,808,58,727,150),(474,666,138,570,253),(271,545,294,411,472),(447,638,452,542,582),(172,476,563,320,752),(363,611,728,486,908),(64,243,820,152,942),(174,443,950,294,1195)]
allm=np.zeros((H,W),bool)
for i,(l,r,t,tx,ty) in enumerate(ST):
    b=t+(ty-t)*.55; P=poly([Z(l-5,t-7),Z(r+5,t-7),Z(r+6,t+34),Z((r*.42+tx*.58)+14,b+8),Z(tx+16,ty+5),Z(tx-16,ty+5),Z((l*.42+tx*.58)-14,b+8),Z(l-6,t+34)])
    around=np.median(lum[dil(P,iterations=8)&~P]); m=P&((lum<max(42,around*.62))|((yy<380+(t+22)/3)&(yy>=380+(t-3)/3)))
    m=fill(dil(m)&P); lb,n=label(m); m=lb==(np.argmax(np.bincount(lb.ravel())[1:])+1)
    ys,xs=np.where(m); bx=(xs.min()-1,ys.min()-1,xs.max()+2,ys.max()+2); save(im,m*255,f'piedra{i}',bx); pos.append(bx); allm|=m
bg=heal(bg,dil(allm,iterations=4))
# ---- the menu
mm=np.zeros((H,W),bool); mm[402:508,150:606]=True; mm[402:414,424:476]=False; mm[402:410,560:606]=False; mm[508:800,195:560]=((lum>gf(lum,30)+14)|(lum>60))[508:800,195:560]; mm[508:800,195:560]=dil(mm[508:800,195:560],iterations=9); mm[740:,440:]&=False
clean=heal(bg,mm)
def lift(box,name,white=False,cut=.05,base=None):
    x0,y0,x1,y1=box; b=clean if base is None else base; a=((im-b)/np.maximum(255-b,1)).max(-1); a=np.clip((a-cut)/(1-cut),0,1); F=b+(im-b)/np.maximum(a,.02)[...,None]
    if name=='marco':
        ins=win(xx,196,548,14)*win(yy,428,490,6); hole=w; dark=np.array([26,10,48.]); a[hole]=0; a[402:412,424:476]=0; a[402:411,556:]=0; k=ins*.62*(1-a); A=a+k; F=(F*a[...,None]+dark*k[...,None])/np.maximum(A,1e-3)[...,None]; a=A
    if white: a=np.clip((a-.42)/.4,0,1) if name=='palabra0' else np.clip(a*1.75-.12,0,1); F=np.full_like(im,255)
    save(F,a*255,name,box)
rows=[(228,436,462,482),(248,508,546,552),(250,570,510,618),(252,628,448,676),(255,684,438,728),(258,743,364,785)]
for i,b in enumerate(rows): lift(b,f'palabra{i}',True)
lift((196,512,234,550),'rombo',cut=.08)
fr=im.copy(); w=np.zeros((H,W),bool); w[434:484,224:464]=True; keep=im; im=heal(im,w); lift((150,402,606,508),'marco',cut=.07); im=keep
Image.fromarray(np.clip(clean,0,255).astype(np.uint8)).save(O+'fondo.png')
# ---- lights
pur=np.clip((np.minimum(R,Bl)-G-28)/70,0,1)*np.clip((Bl-120)/80,0,1); pur*=(yy<420)&(xx<1100)&(xx>60); g=np.clip(gf(pur,2)*1.2+gf(pur,9)*2.2,0,1); save(np.full_like(im,1)*[176,96,255],g*230,'cristales',(60,0,1100,420))
ye=((R>225)&(G>130)&(xx>1160)&(xx<1460)&(yy>470)&(yy<725)&~((yy>690)&((xx<1290)|(xx>1325)))).astype(float); g=np.clip(gf(ye,1.5)*.8+gf(ye,8)*2.0,0,1); save(np.full_like(im,1)*[255,178,84],g*235,'ventanas',(1150,440,1480,740))
go=(R>165)&(G>110)&(Bl<150)&(R-Bl>55)&(yy>112)&(yy<297)&(xx>150)&(xx<1052); lb,n=label(dil(go)); s=np.bincount(lb.ravel()); go=fill(go)&(s[lb]>700); save(np.full_like(im,255),go*255,'letras',(148,108,1056,300))
rr=np.hypot(xx-1316,yy-272); hal=np.clip(1-np.abs(rr-128)/120,0,1)**2*np.where(rr<124,0,1)*((yy<395)|(np.abs(xx-1308)>60)); save(np.full_like(im,1)*[255,120,60],hal*190,'halo',(1066,22,1566,522))
# ---- where the picture itself moves (quarter size)
cape=sm(0,1,np.clip((864-xx)/105,0,1))*win(yy,588,705,14)*sm(728,744,xx)
spire=win(xx,1262,1368,16)*sm(322,345,yy); cor=win(rr,127,212,20)*(1-spire)*(1-gf(dil(allm,iterations=5).astype(float),4))
fall=win(xx,1231,1280,7)*sm(768,784,yy)
no=dil(allm,iterations=10)|((xx>1165)&(xx<1470)&(yy>400)&(yy<740))|((xx>1268)&(xx<1350)&(yy>325)); 
red=((R>Bl*1.45)&(R>70))|((xx>1060)&(yy<330)); sky=red&(yy<560)&(xx>850)&(rr>205)&~no&~((xx<1095)&(yy<420)); sky=np.clip(gf(sky.astype(float),9)*2-1,0,1)
mist=(lum>66)&(Bl>G*1.18)&(yy>540)&(xx>560)&(xx<1560)&~no&~((xx>735)&(xx<1000)&(yy>540)); mist&=~((xx>1225)&(xx<1290)&(yy>740)); mist=np.clip(gf(mist.astype(float),9)*2-1,0,1)
tree=(1-sm(150,300,xx+0*yy))*(1-sm(300,390,yy))*sm(20,110,xx)*.9; ban=win(xx,76,134,10)*sm(545,660,yy)*(1-sm(676,690,yy))*1.3
gra=((G>Bl*1.05)&(G>45)|((R>120)&(Bl>90)&(G<90)))&(yy>670)&(yy<850)&(xx<985); gra=np.clip(gf(gra.astype(float),6)*1.6,0,1)*.8*(1-win(xx,845,955,20)*(yy<716))
d=lambda a:np.array(Image.fromarray(np.clip(a*255,0,255).astype(np.uint8)).resize((W//2,H//2),Image.BOX))
Image.fromarray(np.dstack([d(cape),d(cor),d(fall)])).save(O+'mover1.png'); Image.fromarray(np.dstack([d(sky),d(mist),d(np.clip(np.maximum.reduce([tree,ban*.75,gra*.8]),0,1))])).save(O+'mover2.png')
open(O+'piedras.txt','w').write(' '.join(f'{a},{b}' for a,b,_,_ in pos)); print('piedras',pos)
