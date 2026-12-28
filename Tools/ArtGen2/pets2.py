"""Exotic pets v2 (Resources/Pets/<id>_anim_24x24.png: 2 idle + 4 moving frames, facing right): big round heads, shiny eyes,
blush, soft light from above and an outline of the animal's own dark colour, never black."""
import os,math,numpy as np
from PIL import Image
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Game/Resources/Pets/'); os.makedirs(OUT,exist_ok=True)
hx=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)])
class C:
    def __init__(s): s.a=np.zeros((24,24,4),np.uint8); s.Y,s.X=np.mgrid[0:24,0:24]+.5
    def put(s,m,c): s.a[m]=(*hx(c),255)
    def ball(s,cx,cy,rx,ry,p):
        """p: shade, base, light"""
        dx,dy=(s.X-cx)/rx,(s.Y-cy)/ry; k=dx*dx+dy*dy<=1; q=dx*.35+dy*.9
        s.put(k,p[1]); s.put(k&(q>.45),p[0]); s.put(k&(q<-.45),p[2])
    def tri(s,a,b,c,col):
        e=lambda p,q:(s.X-p[0])*(q[1]-p[1])-(s.Y-p[1])*(q[0]-p[0]); u,v,w=e(a,b),e(b,c),e(c,a); s.put(((u>=0)&(v>=0)&(w>=0))|((u<=0)&(v<=0)&(w<=0)),col)
    def px(s,c,*pts):
        for x,y in pts:
            if 0<=x<24 and 0<=y<24: s.a[int(y),int(x)]=(*hx(c),255)
    def eye(s,x,y,c='3a2440'): s.px(c,*[(x+i,y-1+j) for i in(0,1) for j in(0,1,2)]); s.px('ffffff',(x+1,y-1))
    def done(s,ol):
        k=s.a[...,3]>0; q=np.pad(k,1); o=(q[:-2,1:-1]|q[2:,1:-1]|q[1:-1,:-2]|q[1:-1,2:])&~k; s.a[o]=(*hx(ol),255); return s.a
def save(n,f,ol):
    fr=[]
    for k in range(6): c=C(); f(c,k); fr.append(c.done(ol))
    Image.fromarray(np.concatenate(fr,1)).save(OUT+n+'_anim_24x24.png')
def beast(p,belly,foot,ears,tail,mark=None,eye='3a2440',muzzle=None):
    def f(c,k):
        run=k>1; q=(k-2)*math.pi/2; b=(k==1) if not run else (k%2==1)*-1+0; b=int(b)
        tail(c,k,b)
        for i,x in enumerate((6,9,12,14)):
            d=round(math.sin(q+(0,math.pi,math.pi,0)[i])*1.6) if run else 0; u=1 if run and math.sin(q+(0,math.pi,math.pi,0)[i])>.5 else 0
            for y in range(17,21-u): c.px(p[0] if i in(1,3) else p[1],(x+d,y),(x+1+d,y))
            c.px(foot,(x+d,21-u),(x+1+d,21-u))
        c.ball(10,16+b*.5,5,3.6,p); c.ball(12,18+b*.5,2.6,1.6,(belly,belly,belly))
        ears(c,b); c.ball(14,10+b,6,5.2,p); c.ball(16.6,12.4+b,3.2,2.2,(muzzle or belly,)*3)
        mark and mark(c,b)
        c.eye(12,9+b,eye); c.eye(17,9+b,eye); muzzle or c.px('4a2c3c',(16,11+b)); c.px('f49aa8',(11,12+b),(19,12+b))
    return f
dog=('c07c3c','e2a45c','f4c888'); fox=('d0601c','f28c3c','ffb468'); wolf=('a4b8d8','d4e2f4','ffffff')
def flop(c,b): c.ball(8.6,10.5+b,1.9,4,('7a4a28','94602f','a87840')); 
def dogmark(c,b): c.ball(8.8,10.6+b,1.8,4,('7a4a28','94602f','a87840')); c.ball(18.8,7.6+b,1.4,2.6,('7a4a28','94602f','a87840')); [c.px('e05060',(x,15+b)) for x in range(11,17)]; c.px('ffd860',(14,16+b))
def pointy(o,i):
    def f(c,b): c.tri((8,8+b),(9,0+b),(13,6+b),o); c.tri((9.4,7+b),(9.8,2.6+b),(12,6+b),i); c.tri((15,6+b),(19,0+b),(20,8+b),o); c.tri((16.4,6+b),(18.4,2.6+b),(19,7+b),i)
    return f
def plume(p,tip,big):
    def f(c,k,b): w=(k%2); c.ball(4,14+b-w,2.9*big,3.6*big,p); c.ball(3.2,10.6+b-w,2*big,2.2*big,(tip,)*3)
    return f
def wag(p):
    def f(c,k,b): x=3.6 if k%2 else 4.4; c.ball(x,13+b,1.4,2.6,p)
    return f
save('perro',beast(dog,'fff2dc','fff2dc',lambda c,b:None,wag(dog),dogmark),'6a3c28')
save('zorro',beast(fox,'fff6ea','6a3430',pointy('e0702c','ffd8c0'),plume(fox,'fffaf2',1.1)),'7a3020')
save('lobo_blanco',beast(wolf,'ffffff','b4c6e4',pointy('b8cae8','f4c4d4'),plume(wolf,'ffffff',1.15),lambda c,b:c.px('8cc8ff',(14,6+b),(15,6+b),(14,7+b),(15,7+b)),'2c70c8'),'5c7098')
def owl(c,k):
    y=(0,1,-1,0,1,0)[k]; w=(0,0,-4,-1,3,1)[k]; p=('9c6c48','c08c60','dcb088'); wing=('7c5038','98684a','b48460')
    if k>1: c.ball(4.4,13+y+w*.5,3.6,2.4,wing); c.ball(19.6,13+y+w*.5,3.6,2.4,wing)
    c.tri((6,7+y),(6,2+y),(10,5+y),'98684a'); c.tri((18,7+y),(18,2+y),(14,5+y),'98684a')
    c.ball(12,12+y,6.6,7.2,p); c.ball(12,16+y,4,3.4,('f4dcb4','fff0d0','fff0d0'))
    if k<2: c.ball(6.4,14+y,1.8,4,wing); c.ball(17.6,14+y,1.8,4,wing)
    for x in(8.8,15.2): c.ball(x,9+y,3,3,('fff4dc','fffaf0','ffffff')); c.px('4a2c50',*[(int(x)-1+i,8+y+j) for i in range(3) for j in range(3)]); c.px('ffffff',(int(x)+1,8+y),(int(x)+1,8+y))
    c.tri((10.8,10.4+y),(13.2,10.4+y),(12,13+y),'ffb040'); c.px('e0b88c',(10,16+y),(13,16+y),(11,18+y),(14,18+y)); c.px('ffb040',(10,20+y),(13,20+y))
save('buho',owl,'5c3830')
def dragon(c,k):
    y=(0,1,-1,0,1,0)[k]; w=(0,-1,-4,-1,3,1)[k]; p=('2c9c8c','4cc8ac','8cecc8')
    c.tri((8,13+y),(0,6+y+w),(3,15+y),'f8a86c'); c.tri((8,13+y),(4,5+y+w),(9,11+y),'ffc890')
    c.ball(4,18+y,3,1.5,p); c.tri((1,19+y),(0,15+y),(3,17+y),'ffc890'); c.ball(9.6,17+y,4.6,3.8,p); c.ball(11,18+y,2.8,2.6,('ffe8b0','fff4d0','fff4d0'))
    c.tri((9,7+y),(8,1+y),(12,5+y),'fff0c8'); c.tri((15,5+y),(17,0+y),(18,6+y),'fff0c8'); c.ball(14,10+y,6.2,5.2,p); c.ball(17,12.4+y,3.2,2.2,('8cecc8','b4f8dc','b4f8dc'))
    c.eye(12,9+y); c.eye(17,9+y); c.px('2c7c74',(18,12+y),(16,12+y)); c.px('f8a0a8',(11,12+y),(19,13+y)); c.px('2c9c8c',(8,20+y),(12,20+y),(9,20+y),(13,20+y))
save('dragoncito',dragon,'1c5860')
def fairy(c,k):
    y=(0,1,-1,0,1,0)[k]; s=(1,.8,1,.55,.95,.6)[k]
    for d in(-1,1): c.ball(12+d*(2+4.4*s),10+y,4.4*s,5,('a8dcf8','ccf0ff','f0fcff')); c.ball(12+d*(1.6+3*s),16+y,3*s,3.2,('c8b8f8','e0d4ff','f4ecff'))
    c.tri((12,12+y),(8,20+y),(16,20+y),'f890b8'); c.tri((12,12+y),(9.6,18+y),(12.4,19+y),'ffb8d0'); c.px('ffe4d4',(11,20+y),(13,20+y),(11,21+y),(13,21+y))
    c.ball(12,8+y,4.4,4.2,('f4c8b4','ffe4d4','fff2e8')); c.ball(12,5.6+y,4.6,2.6,('e8b040','ffd468','fff0a0')); c.px('ffd468',(8,8+y),(8,9+y),(15,8+y),(15,9+y)); c.ball(12,2+y,1.6,1.4,('e8b040','ffd468','fff0a0'))
    c.px('3a2440',(10,8+y),(10,9+y),(13,8+y),(13,9+y)); c.px('ffa0b0',(9,10+y),(14,10+y))
save('hada',fairy,'6a5490')
# the mini pig: round, pink, one dark patch, a curly tail and a big snout
pig=('e88ca0','fbb4c0','ffd4d8')
def curl(c,k,b): y=13+b-(k%2); c.px('e88ca0',(4,y),(3,y-1),(3,y-2),(4,y-3),(5,y-2),(4,y+1))
def pigears(c,b): pass
def snout(c,b):
    # folded ears hanging to the sides, a flat snout with two nostrils, freckles on the back
    c.tri((8.6,5+b),(12,5.4+b),(7.6,9.6+b),'e27c94'); c.tri((16.4,5.4+b),(19.8,5+b),(20.8,9.6+b),'e27c94'); c.px('f8a0b4',(9,5+b),(10,5+b),(18,5+b),(19,5+b))
    for y,x0,x1 in((11,14,18),(12,13,19),(13,13,19),(14,14,18)): c.px('f08098' if y>12 else 'fa9cb0',*[(x,y+b) for x in range(x0,x1)])
    c.px('8c3450',(14,12+b),(14,13+b),(17,12+b),(17,13+b)); c.px('ff8ca4',(11,11+b),(20,11+b)); c.px('c86c88',(8,14+b),(9,15+b),(7,16+b))
save('cerdito',beast(pig,'ffdce0','a05c70',pigears,curl,snout,muzzle='fbb4c0'),'8c4460')
