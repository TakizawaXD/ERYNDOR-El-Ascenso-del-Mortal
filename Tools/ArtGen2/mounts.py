"""Monturas (Resources/Pets/<id>_mount_anim_48x40.png: 2 quietas + 4 al galope, mirando a la derecha) y las piezas de
defensa de la base (Resources/Homestead: empalizada, estacas, torre_flechas, campana)."""
import os,math,numpy as np
from PIL import Image
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Game/Resources/')
hx=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)])
class C:
    def __init__(s,w,h): s.w,s.h=w,h; s.a=np.zeros((h,w,4),np.uint8); s.Y,s.X=np.mgrid[0:h,0:w]+.5
    def put(s,m,c): s.a[m]=(*hx(c),255)
    def ball(s,cx,cy,rx,ry,p,rot=0):
        x,y=s.X-cx,s.Y-cy; c,n=math.cos(rot),math.sin(rot); u,v=(x*c+y*n)/rx,(-x*n+y*c)/ry; k=u*u+v*v<=1; q=(x/rx)*.3+(y/ry)*.85
        s.put(k,p[1]); s.put(k&(q>.42),p[0]); s.put(k&(q<-.42),p[2])
    def line(s,x0,y0,x1,y1,w0,w1,col):
        n=int(max(abs(x1-x0),abs(y1-y0))*2)+1
        for i in range(n+1):
            t=i/n; r=(w0+(w1-w0)*t)/2; s.put((s.X-(x0+(x1-x0)*t))**2+(s.Y-(y0+(y1-y0)*t))**2<=max(.5,r*r),col)
    def rect(s,x0,y0,x1,y1,c): s.a[max(0,int(y0)):int(y1),max(0,int(x0)):int(x1)]=(*hx(c),255)
    def px(s,c,*p):
        for x,y in p:
            if 0<=x<s.w and 0<=y<s.h: s.a[int(y),int(x)]=(*hx(c),255)
    def done(s,ol):
        k=s.a[...,3]>0; q=np.pad(k,1); o=(q[:-2,1:-1]|q[2:,1:-1]|q[1:-1,:-2]|q[1:-1,2:])&~k; s.a[o]=(*hx(ol),255); return s.a
def mount(n,ol,p,legs,hoof,saddle,head,tail,body=(21,20,10.5,5.6),leglen=11,neck=None):
    fr=[]
    for k in range(6):
        c=C(48,40); run=k>1; q=(k-2)*math.pi/2; b=1 if k==1 else (round(-1.4*abs(math.sin(q))) if run else 0)
        x,y,rx,ry=body; y+=b; tail(c,k,b); top=y+ry*.3; g=37
        for i,(lx,far) in enumerate(((x-rx*.62,1),(x+rx*.5,1),(x-rx*.42,0),(x+rx*.72,0))):
            a=(0,math.pi*.9,math.pi*.35,math.pi*1.25)[i]; d=math.sin(q+a)*5.5 if run else 0; u=max(0,math.cos(q+a))*3.5 if run else 0
            col=p[0] if far else legs; kx=lx+d*.45+(1 if i%2 else -.6); ky=top+(g-top)*.5-u*.4
            c.line(lx,top,kx,ky,5.2 if i%2==0 else 4.2,3,col); c.line(kx,ky,lx+d,g-1.5-u,3,2.4,col); c.rect(lx+d-1.4,g-2-u,lx+d+2,g-u,hoof)
        c.ball(x,y,rx,ry,p); c.ball(x-rx*.55,y-.4,rx*.48,ry*1.02,p)
        if neck: neck(c,b)
        head(c,b,k)
        sx=x-1; s0,s1,s2=saddle; c.ball(sx,y-ry+1.6,5.4,2.6,(s0,s1,s2)); c.rect(sx-4,y-ry+2.4,sx+4,y+1,s1); c.rect(sx-4,y,sx+4,y+1,s2); c.rect(sx-1,y+1,sx+1,y+ry-.4,s0); c.px(s2,(sx-5,y-ry-.6),(sx+4,y-ry-.6))
        fr.append(c.done(ol))
    Image.fromarray(np.concatenate(fr,1)).save(R+'Pets/'+n+'_mount_anim_48x40.png')
def eye(c,x,y,col='2a1a2a'): c.rect(x,y,x+2,y+3,col); c.px('ffffff',(x+1,y))
hp=('8a5230','b87444','dca064'); mane='4a2a24'
def horse_neck(c,b): c.line(28,18+b,34,9+b,9,6,hp[1]); c.line(30,20+b,36,11+b,3,2,hp[0])
def horse_head(c,b,k):
    c.ball(37,9.5+b,5,3.8,hp,.35); c.ball(41,12.4+b,3.4,2.6,('c89878','e4bc98','f4d8b8'),.3); c.px('6a3a30',(43,12+b)); eye(c,37,7+b)
    c.line(34,5+b,34.6,1.6+b,3,1.4,hp[1]); c.px('f4c8a8',(34,4+b)); c.rect(38,5+b,40,7+b,'fff4e0')
    for i in range(6): c.ball(32.2-i*1.35,5+i*2.4+b+(k%2)*.4,2.3,2,('38201e',mane,'6a4034'))
    c.line(35,12+b,40,15+b,1,1,'d84848'); c.line(35,12+b,26,14+b,1,1,'d84848')
def horse_tail(c,k,b): w=(k%3)-1; c.line(11,17+b,6,21+b+w,4,5,mane); c.line(6,21+b+w,4,28+b+w,5,2.4,'38201e')
mount('caballo','40242a',hp,hp[1],'3a2830',('8a2434','c03c4c','f0b04c'),horse_head,horse_tail,neck=horse_neck)
bp=('5c4038','82604e','a88468')
def boar_head(c,b,k):
    c.ball(34,20+b,7.4,6.4,bp); c.ball(40.6,23+b,3.4,3,('a86c64','d09088','eeb4a8')); c.px('5a2c34',(41,22+b),(42,22+b),(41,24+b),(42,24+b)); eye(c,36,17+b)
    c.line(37,26+b,40.5,20.5+b,2,1.2,'fff4d8'); c.line(30,15+b,28.6,11+b,3.4,1.6,bp[1]); c.line(35,14+b,36,10.4+b,3.2,1.4,bp[1])
    for i in range(8): c.line(32-i*2.4,13.4+b+abs(i-4)*.1,30.6-i*2.4,10+b+(i+k)%2,2,1,'3c2830')
def boar_tail(c,k,b): c.line(10,18+b,6.4,16+b-(k%2),1.8,1.2,'5c4038'); c.px('3c2830',(5,15+b-(k%2)),(5,17+b-(k%2)))
mount('jabali','30202c',bp,bp[1],'2e2028',('3c6a3c','5c9450','d8c060'),boar_head,boar_tail,(20.5,21,11.5,7),7)
wp=('3c4660','5a6888','8696b4')
def wolf_neck(c,b): c.ball(30,16.5+b,6.6,6.4,wp); c.ball(31,20+b,4.4,4.2,('a8b4cc','ccd6e6','e8eef6'))
def wolf_head(c,b,k):
    c.ball(36,12+b,5.6,4.8,wp); c.ball(41,14+b,4,2.4,('a8b4cc','ccd6e6','e8eef6')); c.rect(43,12+b,46,14+b,'2a2434'); eye(c,37,10+b,'ffb43c'); c.px('2a2434',(37,11+b))
    c.line(33,8.6+b,32,3.4+b,4,1.6,wp[1]); c.line(37,8+b,37.4,3+b,3.6,1.4,wp[0]); c.px('ffffff',(41,16+b),(43,16+b))
def wolf_tail(c,k,b): w=(k%2)*2; c.line(11,17+b,5,18+b-w,5,7,wp[0]); c.line(5,18+b-w,2.6,22+b-w,6,3,wp[2])
mount('lobo_terrible','1e2236',wp,wp[1],'c8d2e4',('4a2c6c','7048a0','e0c060'),wolf_head,wolf_tail,(21,20,10.5,5.4),neck=wolf_neck)
dp=('b8c4d8','e4ecf6','ffffff')
def deer_neck(c,b): c.line(28,18+b,33,10+b,8,5,dp[1]); c.ball(30,17+b,3.6,4,('d4deec','ffffff','ffffff'))
def deer_head(c,b,k):
    c.ball(36,10+b,4.6,3.6,dp,.25); c.ball(40,12+b,2.6,1.9,('e8d8e0','fff0f0','ffffff')); c.px('4a3050',(41,11+b)); eye(c,36,8+b,'3868b8'); c.line(32.6,9+b,29.4,6.6+b,3,1.4,dp[0])
    g='f0c860'
    for x0,s in((33.6,-1),(36.4,.5)):
        c.line(x0,7+b,x0+s*2-1,1.4+b,1.6,1.2,g); c.line(x0+s,4.4+b,x0+s+3,1.6+b,1.2,1,g); c.line(x0+s*1.4-.6,3+b,x0-3.4+s,1+b,1.2,1,g)
    if k%2: c.px('a8f0ff',(28,3+b),(44,5+b),(24,8+b))
    else: c.px('a8f0ff',(26,5+b),(42,2+b),(20,9+b))
def deer_tail(c,k,b): c.ball(9.6,16+b-(k%2),2.6,2.4,dp)
mount('ciervo','5c6c94',dp,dp[1],'c89838',('2c6c84','48a0b4','f0d070'),deer_head,deer_tail,(20.5,19,10,5),neck=deer_neck)
# ---- defensas
W=('5a3a22','8a5c34','b4824a','d0a468')
c=C(32,36)
for i in range(5):
    x=1+i*6; h=2+(i%2)*2
    c.rect(x,h+4,x+6,35,W[1]); c.rect(x,h+4,x+2,35,W[2]); c.rect(x+5,h+4,x+6,35,W[0])
    for j in range(5): c.rect(x+3-j*.6,h+j,x+3+j*.6+.6,h+j+1,W[3])
    c.px(W[0],(x+3,14+i),(x+3,15+i),(x+2,26-i))
for y in(13,27): c.rect(1,y,31,y+2,W[0]); c.rect(1,y,31,y+1,W[2])
Image.fromarray(c.done('2e1c18')).save(R+'Homestead/empalizada.png')
c=C(32,20)
for i in range(6): x=2+i*5; c.line(x,18,x+(2 if i%2 else -1)+1,5+i%2*2,3.4,1,W[1]); c.line(x-.6,17,x+(2 if i%2 else -1),6+i%2*2,1.2,1,W[3])
c.rect(1,15,31,17,W[0]); c.rect(1,15,31,16,W[1]); Image.fromarray(c.done('2e1c18')).save(R+'Homestead/estacas.png')
c=C(40,72)
for x in(6,30): c.rect(x,26,x+4,70,W[1]); c.rect(x,26,x+1,70,W[2]); c.rect(x+3,26,x+4,70,W[0])
for y0,y1 in((66,48),(48,66),(46,32),(32,46)): c.line(9,y0,31,y1,2,2,W[0])
for i in range(14): c.rect(18,30+i*3,23,31+i*3,W[2])
c.rect(17,28,18,70,W[0]); c.rect(23,28,24,70,W[0])
c.rect(2,26,38,30,W[1]); c.rect(2,26,38,27,W[3])
for i in range(6): x=2+i*6; c.rect(x,17,x+6,27,W[2] if i%2 else W[1]); c.rect(x,17,x+6,18,W[3])
c.rect(5,10,7,18,W[0]); c.rect(33,10,35,18,W[0]); c.rect(7,10,33,17,'2a2030')
for y in range(10): h=2+y*1.9; c.rect(20-h,1+y,20+h,2+y,('8a2c34','b84048','d86058')[(y//3+1)%3])
c.rect(17,19,23,25,'d8c060'); c.rect(19,20,21,24,'8a2c34')
Image.fromarray(c.done('2e1c18')).save(R+'Homestead/torre_flechas.png')
c=C(28,40)
for x in(3,22): c.rect(x,8,x+3,38,W[1]); c.rect(x,8,x+1,38,W[3])
c.rect(1,5,27,9,W[2]); c.rect(1,5,27,6,W[3]); c.rect(1,8,27,9,W[0]); c.line(14,9,14,13,1.4,1.4,'6a5a50')
for y in range(12): h=2.6+y*.22+(1.6 if y>9 else 0); c.rect(14-h,13+y,14+h+1,14+y,'c8902c'); c.rect(14-h,13+y,14-h+2,14+y,'ffe08c'); c.rect(14+h-1,13+y,14+h+1,14+y,'8a5a20')
c.ball(14.4,26.4,1.6,1.6,('8a5a20','c8902c','ffe08c')); Image.fromarray(c.done('2e1c18')).save(R+'Homestead/campana.png')
if __name__=='__main__':
    s=Image.new('RGB',(1190,760),(92,140,88))
    for i,n in enumerate(('caballo','jabali','lobo_terrible','ciervo')):
        a=Image.open(R+f'Pets/{n}_mount_anim_48x40.png'); a=a.crop((0,0,192,40)).resize((768,160),0); s.paste(a,(5,5+i*165),a)
    x=800
    for n in('empalizada','estacas','torre_flechas','campana'):
        a=Image.open(R+f'Homestead/{n}.png'); a=a.resize((a.width*4,a.height*4),0); s.paste(a,(800 if n in('empalizada','torre_flechas') else 970,20 if n in('empalizada','estacas') else 220),a)
    s.save('G:/Temp/claude/s/891667159064/scratchpad/hp.png')
