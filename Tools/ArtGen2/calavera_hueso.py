"""Una calavera con forma de hueso de verdad (2026-12-29, "mas naturales y no roboticos"): se modela con volumenes (craneo, sienes, pomulos, maxilar, mandibula), se ilumina desde arriba a la izquierda y se pasa a pixeles con pocos tonos."""
import numpy as np
from scipy import ndimage as nd
K=(24,14,22)
PAL={'hueso':((92,68,62),(142,112,90),(190,162,124),(224,202,162),(248,236,206)),'viejo':((78,56,62),(122,96,90),(166,138,116),(202,176,144),(232,214,182))}
Q=8
def modelo(u,W,H,cx,cy,abierta=False,dientes=8,cuernos=False,giro=0.,seed=3):
    """u = pixeles por medio craneo; (cx,cy)= centro de la frente. Devuelve tono 0..4, -1 hueco, -2 vacio"""
    Y,X=np.mgrid[0:H*Q,0:W*Q]; x0=((X+.5)/Q-cx)/u; y0=((Y+.5)/Q-cy)/u; c,s=np.cos(giro),np.sin(giro); x=x0*c+y0*s; y=-x0*s+y0*c+.85; rng=np.random.RandomState(seed)
    n1=nd.gaussian_filter(rng.randn(H*Q,W*Q),u*Q*.13); n1/=abs(n1).max(); x=x+n1*.045; ax=abs(x)
    Z=np.full(x.shape,-9.)
    def el(px,py,rx,ry,h,b=0.,a=0.):
        nonlocal Z
        dx=ax-px; dy=y-py; ca,sa=np.cos(a),np.sin(a); ex=(dx*ca+dy*sa)/rx; ey=(-dx*sa+dy*ca)/ry; r=ex**2+ey**2; z=np.where(r<1,b+h*np.sqrt(np.clip(1-r,0,1)),-9); Z=np.where((Z>-8)&(z>-8),np.logaddexp(Z*9,z*9)/9,np.maximum(Z,z))
    el(0,.78,1.,.8,.75); el(0,.62,.78,.6,.35,.42); el(.0,1.15,.86,.55,.5,.1)                       # boveda, frente, sienes
    el(.42,.98,.42,.13,.24,.62,.16)                                                                  # arco de las cejas
    el(.66,1.5,.3,.15,.34,.42,-.42); el(.86,1.36,.12,.24,.3,.12)                                      # pomulo y su arco
    el(0,1.42,.2,.45,.3,.5); el(0,1.72,.52,.36,.46,.3)                                               # nariz y maxilar
    g=.42 if abierta else 0.
    if abierta: el(.78,1.9,.14,.6,.3,.16,.04); el(.62,2.4,.3,.2,.4,.2,-.12)
    else: el(.62,1.86,.15,.44,.3,.16,.2); el(.36,2.2,.36,.19,.36,.3,-.34); el(0,2.3,.4,.19,.34,.42)
    m=Z>-8; Zs=nd.gaussian_filter(np.where(m,Z,0),u*Q*.035)/np.maximum(.3,nd.gaussian_filter(m*1.,u*Q*.035))
    e=(((ax-.41)*np.cos(.22)+(y-1.24)*np.sin(.22))/.27); f=((-(ax-.41)*np.sin(.22)+(y-1.24)*np.cos(.22))/.245); ojo=abs(e)**2.5+abs(f)**2.5
    na=np.minimum(((ax-.075)/.095)**2+((y-1.66)/.12)**2,np.where((y>1.42)&(y<1.68),(ax/np.maximum(.01,(y-1.42)*.62))**2,9))
    Zs=Zs-.55*np.clip(1.75-ojo,0,1)*(ojo>1)*.55-.22*np.clip(1.7-na,0,1)
    Zs-=.2*np.exp(-(((ax-.46)/.16)**2+((y-1.76)/.16)**2)); Zs-=.16*np.exp(-(((ax-.93)/.1)**2+((y-1.1)/.2)**2))      # hueco bajo el pomulo y sien
    Zs+=n1*.035
    gy,gx=np.gradient(Zs,1/(u*Q)); L=(-gx*-.5*-1-gy*-.0); L=(gx*.55+gy*.75+.78)/np.sqrt(gx**2+gy**2+1); L-=.16*np.clip((y-1.25)/1.1,0,1)+.1*np.clip(x,0,1)
    t=np.digitize(L,(.12,.4,.68,.9)); t=np.where(m,t,-2)
    # dientes
    paso=4 if u>15 else 3 if u>12.5 else 2; col=np.floor((X+.5)/Q-round(cx)).astype(int)+400*paso; i=col//paso-400; e_=col%paso; yc=np.round((1.93-.10*(ax/.5)**2)*u)/u; en=ax<.46; A1,A2=(.24,0) if abierta else (.2,.17)
    t=np.where(en&(y>yc-.03)&(y<yc+(.06 if abierta else A1+A2))&m,-1,t); t=np.where((ax<.5)&(y>yc-.12)&(y<=yc-.03)&(t>0)&(e_==0),np.maximum(t-1,0),t)
    for k,(a,h) in enumerate(((yc,A1),(yc+A1,A2))):
        l=np.where((i*7+k*3)%4==1,.75,1.) if u>12.5 else 1.
        d=en&(e_!=0)&(y>a)&(y<a+h*l-(.9/u if k==0 and not abierta else 0))&(i!=(2 if k==0 else -2)); t=np.where(d,np.where(e_==1,4,3)-(k>0)*1-(ax>.36)*1,t)
    if u<=12.5: t=np.where(en&(e_==0)&(ax<.4)&((y>yc)&(y<yc+A1-.9/u)|(y>yc+A1)&(y<yc+A1+A2)),0,t)
    if abierta:      # los de abajo, a los lados del paso
        d=(ax>.42)&(ax<.72)&(e_!=0)&(y>2.12)&(y<2.32); t=np.where(d,np.where(e_==1,4,3)-1,t)
    t=np.where((ojo<1)|(na<1),-1,t)
    # grieta de la frente
    pts=[(.2,.0),(.24,.2),(.14,.34),(.3,.5),(.24,.66)]
    for a,b in list(zip(pts,pts[1:]))+[((.14,.34),(-.02,.44)),((.3,.5),(.46,.54))]:
        dx,dy=b[0]-a[0],b[1]-a[1]; q=np.clip(((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy),0,1); D=np.hypot(x-a[0]-q*dx,y-a[1]-q*dy); t=np.where(m&(D<.5/u),0,t); t=np.where(m&(np.hypot(x-a[0]-q*dx+.9/u,y-a[1]-q*dy)<.4/u)&(t>0),4,t)
    if abierta: t=np.where((ax<.62)&(y>1.78)&(y<2.6)&(t==-2),-1,t)
    if cuernos:
        for k in(-1,1):
            P=[(.78,.42),(1.12,.36),(1.42,.16),(1.5,-.22),(1.24,-.72)]; T=np.linspace(0,1,40); C=np.array(P); from math import comb; B=sum(np.outer(comb(4,j)*(1-T)**(4-j)*T**j,C[j]) for j in range(5)); best=np.full(x.shape,9.); tt=np.zeros(x.shape); nx=np.zeros(x.shape)
            for j,(a,b) in enumerate(B): D=np.hypot(x*k-a,y-b)/(.2*(1-T[j]**1.3)+.012); w_=D<best; best=np.where(w_,D,best); tt=np.where(w_,T[j],tt); nx=np.where(w_,((x*k-a)*k*.6+(y-b)*.8)/(.2*(1-T[j]**1.3)+.012),nx)
            h=(best<1)&(t==-2); sh=np.digitize(-nx-.25*(np.sin(tt*42)>.55),(-.62,-.2,.25,.62)); t=np.where(h,sh,t)
    # a pixeles: el valor mas repetido, los huecos pesan un poco mas
    b=t.reshape(H,Q,W,Q).transpose(0,2,1,3).reshape(H,W,Q*Q); n=np.stack([(b==v).sum(-1) for v in range(-2,5)],-1).astype(float); n[...,1]*=1.12; o=n[...,1:].sum(-1)>Q*Q*.46; return np.where(o,n[...,1:].argmax(-1)-1,-2)
def pinta(t,pal='hueso',ink=True):
    p=np.array((K,)+PAL[pal],np.uint8); a=np.zeros((*t.shape,4),np.uint8); m=t>-2; a[m]=np.concatenate([p[t[m]+1],np.full((m.sum(),1),255,np.uint8)],1)
    if ink: a[nd.binary_dilation(m)&~m]=(*K,255)
    return a
# las pequenas, a mano: 13x14
MINI=['....kkkkk....','..kk44433kk..','.k444433322k.','k44433k33221k','k443333k3221k','k33322322211k','k2kkk232kkk1k','kkkkk232kkkkk','k2kkk2k2kkk1k','.k322kkk221k.','..k32222211k.','..k4k4k3k2k..','..k3k3k2k1k..','...kkkkkkk...']
MICRO=['..kkkk..','.k4432k.','k443321k','kkk3kk1k','kkk3kk1k','.k3k22k.','.k4k3kk.','..kkkk..']
def mini(rows,pal='hueso'):
    c={'k':K,**{str(i):PAL[pal][i] for i in range(5)}}; a=np.zeros((len(rows),len(rows[0]),4),np.uint8)
    for j,l in enumerate(rows):
        for i,ch in enumerate(l):
            if ch!='.': a[j,i]=(*c[ch],255)
    return a
