"""Item icons v2 (32x32, shaded, outlined) -> Assets/Game/Resources/Icons2/<id>.png
Each icon is a list of shapes; every shape gets a 5 step ramp, light from the upper left, and one dark outline around all."""
import os, math, numpy as np
from PIL import Image, ImageDraw
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'../../Assets/Game/Resources/Icons2'); os.makedirs(OUT,exist_ok=True)
N=32; K=8
def hexc(h): return np.array([int(h[i:i+2],16) for i in (0,2,4)],float)
def ramp(h,warm=(255,236,190),cool=(30,18,58)):
    c=hexc(h); w=np.array(warm,float); d=np.array(cool,float)
    return [c*.38+d*.62, c*.68+d*.32, c, c*.70+w*.30, c*.38+w*.62]
def mask(fn):
    im=Image.new('L',(N*K,N*K),0); fn(ImageDraw.Draw(im)); a=np.asarray(im.resize((N,N),Image.BOX),float)/255; return a>0.45
S=lambda p:[(x*K,y*K) for x,y in p]
def poly(*p): return lambda d:d.polygon(S(p),fill=255)
def ell(x0,y0,x1,y1): return lambda d:d.ellipse((x0*K,y0*K,x1*K,y1*K),fill=255)
def line(w,*p):
    def f(d):
        q=S(p); d.line(q,fill=255,width=int(w*K),joint='curve')
        for x,y in q: d.ellipse((x-w*K/2,y-w*K/2,x+w*K/2,y+w*K/2),fill=255)
    return f
def many(*f): return lambda d:[g(d) for g in f]
def shade(img,al,m,col,vol=1.0,tex=0,seed=1):
    """volume from the distance to the edge: the lit side faces up-left"""
    if not m.any(): return
    r=ramp(col); d=np.zeros((N,N)); cur=m.copy()
    while cur.any():
        d+=cur; p=np.pad(cur,1); cur=cur&p[:-2,1:-1]&p[2:,1:-1]&p[1:-1,:-2]&p[1:-1,2:]
    h=np.sqrt(np.minimum(d,7)); p=np.pad(h,1); gx=(p[1:-1,2:]-p[1:-1,:-2]); gy=(p[2:,1:-1]-p[:-2,1:-1])
    ys,xs=np.nonzero(m); cx,cy=xs.mean(),ys.mean(); R=max(np.ptp(xs),np.ptp(ys),1)
    Y,X=np.mgrid[0:N,0:N]
    l=(gx*.55+gy*.75)*vol*.9 - ((X-cx)*.5+(Y-cy)*.8)/R*1.5
    if tex: l+=np.random.RandomState(seed).uniform(-tex,tex,(N,N))
    q=np.clip(np.round(l*1.25+2),0,4).astype(int)
    for i in range(5): img[m&(q==i)]=r[i]
    al|=m
def flat(img,al,m,col): img[m]=hexc(col); al|=m
def icon(name,*parts):
    img=np.zeros((N,N,3)); al=np.zeros((N,N),bool)
    for i,p in enumerate(parts):
        kind,fn,col=p[:3]; m=mask(fn)
        if kind=='s':
            if al.any() and len(p)<4:       # a thin seam where a piece covers another
                q=np.pad(m,1); ring=(q[:-2,1:-1]|q[2:,1:-1]|q[1:-1,:-2]|q[1:-1,2:])&~m&al; img[ring]*=.55
            shade(img,al,m,col,seed=i+len(name),tex=(p[3] if len(p)>3 and p[3] else 0))
        elif kind=='f': flat(img,al,m,col)
        elif kind=='h': img[m&al]=hexc(col)     # highlight, only over what is there
    q=np.pad(al,1); o=(q[:-2,1:-1]|q[2:,1:-1]|q[1:-1,:-2]|q[1:-1,2:])&~al
    img[o]=(26,16,34)
    out=np.dstack([np.clip(img,0,255),(al|o)*255]).astype(np.uint8); Image.fromarray(out).save(f'{OUT}/{name}.png')
s=lambda f,c,t=None:('s',f,c) if t is None else ('s',f,c,t)
f=lambda fn,c:('f',fn,c); h=lambda fn,c:('h',fn,c)
leaf=lambda x,y,a,L=7,w=3:poly((x,y),(x+L*.5*math.cos(a)-w*math.sin(a)*.6,y+L*.5*math.sin(a)+w*math.cos(a)*.6),(x+L*math.cos(a),y+L*math.sin(a)),(x+L*.5*math.cos(a)+w*math.sin(a)*.6,y+L*.5*math.sin(a)-w*math.cos(a)*.6))
def log(name,bark,core):
    icon(name,s(line(8,(7,21),(23,13)),bark,.5),s(ell(3,16.5,11,26),core),f(ell(5.5,19.5,8.5,23),bark),s(line(7.5,(10,27),(26,20)),bark,.5),s(ell(22,15.5,30,24.5),core),f(ell(24.6,18.4,27.4,21.6),bark))
log('madera_roble','8a5a32','e0b070'); log('madera_pino','a06a3e','f0cc88'); log('madera_palma','b08a58','f4e0a8'); log('madera_cerezo','8e4248','f0a89a'); log('madera_oscura','4a3a5a','9a80b8')
log('lena','75492a','d8a060')
icon('piedra',s(poly((4,25),(6,15),(13,9),(20,12),(22,26)),'8c93a0',.5),s(poly((15,27),(18,18),(25,16),(29,22),(28,27)),'a8adb6',.5))
def ore(n,c): icon(n,s(poly((4,26),(5,15),(12,7),(22,8),(28,17),(27,26)),'6c6f7c',.4),s(poly((9,17),(13,13),(16,17),(12,21)),c),s(poly((18,14),(22,12),(24,17),(20,18)),c),s(poly((17,22),(21,20),(24,23),(20,25)),c))
ore('hierro','d08a5c'); ore('plata','dfe8f4')
def gem(n,c): icon(n,s(poly((13,28),(9,14),(14,4),(19,13),(18,28)),c),s(poly((19,28),(20,18),(25,12),(27,19),(24,28)),c),s(poly((6,28),(4,21),(8,16),(11,22),(12,28)),c),h(line(1,(13,8),(12,16)),'ffffff'))
gem('cristal','74c8f4'); gem('obsidiana','4a3c74')
icon('hierba',*[s(leaf(16,28,a,20,7),c) for a,c in((-2.3,'3f8f3c'),(-.85,'4aa044'),(-1.57,'63bf4e'))],h(line(.8,(16,26),(16,12)),'c8f0a0'))
icon('flor_luna',s(line(2,(16,29),(16,16)),'3e7a54'),s(leaf(16,25,-.5,9,4),'4f9a5c'),*[s(leaf(16,12,a*math.tau/6,10,6),'b8c4ff') for a in range(6)],s(ell(13,9,19,15),'fff0a0'))
icon('raiz',s(line(5,(14,8),(16,16),(13,23)),'b07a4a',.3),s(line(2.5,(15,16),(22,22),(24,28)),'a06c40'),s(line(2.5,(13,22),(9,28)),'a06c40'),s(leaf(14,8,-2.2,8,4),'5aa048'),s(leaf(14,8,-.9,9,4),'6cb850'))
def mush(n,cap,dot): icon(n,s(poly((13,16),(19,16),(21,28),(11,28)),'efe0c4'),s(lambda d:d.pieslice((4*K,5*K,28*K,27*K),180,360,fill=255),cap),f(ell(9,9,13,12),dot),f(ell(17,8,20,11),dot),f(ell(21,12,24,14.5),dot))
mush('seta_roja','d8402e','fff0e0'); mush('seta_azul','4488e0','c8f4ff')
icon('carne',s(line(4,(22,22),(28,28)),'f0e8d8'),s(ell(4,5,25,25),'d8504a'),s(ell(9,9,17,17),'f0a090'),f(ell(11.5,11.5,14.5,14.5),'fff0e8'))
icon('carne_asada',s(line(4,(22,22),(28,28)),'f0e8d8'),s(ell(4,5,25,25),'9a5228',.3),h(line(1.4,(8,12),(18,8)),'e0a060'),h(line(1.4,(9,18),(21,12)),'d89050'))
icon('cuero',s(poly((6,6),(12,9),(20,9),(26,6),(24,14),(27,24),(20,23),(16,28),(12,23),(5,24),(8,14)),'a8683a',.3),h(line(.8,(11,13),(21,13)),'e0b080'))
icon('tela',s(poly((5,10),(22,6),(27,20),(10,26)),'e8e0cc'),s(ell(3,9,11,27),'d0c4a8'),f(ell(5.5,15,8.5,21),'8a7c60'),h(line(.8,(12,13),(22,10)),'ffffff'))
def flask(n,c,big=0): icon(n,s(poly((13,7),(19,7),(19,13),(27-1+big,24),(24,29),(8,29),(5-big+1,24),(13,13)),'cfe4ec'),s(poly((11,17),(21,17),(25,24),(23,27.6),(9,27.6),(7,24)),c),s(poly((12,3),(20,3),(20,7),(12,7)),'a8744a'),h(line(1.2,(11,18),(9,23)),'ffffff'))
flask('frasco','b8d4dc'); flask('medicina','e0404a'); flask('tonico','58c850'); flask('elixir','f4c040'); flask('pocion_mana','4a78f0'); flask('pocion_mana_mayor','7a50f0',1); flask('pocion_ignifuga','f07a2c'); flask('aceite','c8a83c'); flask('aceite_fuego','f05020'); flask('aceite_hielo','68d4f4'); flask('aceite_sagrado','fff0a0')
icon('venda',s(ell(5,8,27,28),'f0ead8'),s(ell(11,13,21,23),'c8bca0'),f(ell(13.5,15.5,18.5,20.5),'6c5c48'),f(many(poly((21,6),(24,6),(24,14),(21,14)),poly((18.5,8.5),(26.5,8.5),(26.5,11.5),(18.5,11.5))),'d83c3c'))
icon('unguento',s(poly((6,14),(26,14),(24,28),(8,28)),'c88a58'),s(poly((4,9),(28,9),(28,14),(4,14)),'e0b080'),f(poly((12,18),(20,18),(20,24),(12,24)),'70c068'))
bowl=lambda c:(s(ell(3,10,29,20),c),s(lambda d:d.pieslice((3*K,4*K,29*K,29*K),0,180,fill=255),'9a6438'))
icon('guiso',*bowl('b8602c'),s(ell(8,12,13,16),'e8903c'),s(ell(17,11.5,23,16),'8a4824'),s(leaf(14,16,-.6,6,3),'6cc04c'))
icon('sopa_calabaza',*bowl('f0962c'),h(line(1,(9,14),(16,16),(22,13)),'fff0c0'),s(leaf(15,14,-.4,6,3),'6cc04c'))
icon('ensalada',*bowl('5aac40'),s(ell(6,8,14,15),'7cd050'),s(ell(17,8,26,15),'62b844'),s(ell(12,9,18,14),'e84c3c'))
icon('estofado_pescado',*bowl('e8c478'),s(poly((9,12),(18,9),(20,13),(24,10),(23,16),(18,15),(11,16)),'88b4d0'))
icon('pan',s(ell(2,10,30,26),'c8803c'),*[h(line(1.8,(8+i*6,12.5),(11+i*6,18)),'f8d898') for i in range(3)])
icon('tarta_manzana',s(poly((3,17),(29,17),(25,27),(7,27)),'c07c40'),s(ell(2,10,30,21),'f0c070'),h(line(1.3,(7,13),(20,19)),'b85a2c'),h(line(1.3,(12,11),(25,17)),'b85a2c'),h(line(1.3,(25,13),(12,19)),'b85a2c'),h(line(1.3,(20,11),(7,17)),'b85a2c'))
icon('racion',s(poly((6,10),(26,10),(28,27),(4,27)),'c8a070'),s(line(2.4,(5,17),(27,17)),'8a4a34'),s(line(2.4,(16,10),(16,27)),'8a4a34'),s(ell(12,5,20,12),'a85a40'))
icon('trigo',*[s(line(1.6,(16,30),(16+d*.6,18),(16+d,10)),'c8962c') for d in(-8,0,8)],*[s(ell(16+d-2.6,2+abs(d)*.4+k*4,16+d+2.6,7+abs(d)*.4+k*4),'f4cc50') for d in(-8,8,0) for k in range(3)])
icon('zanahoria',s(poly((11,11),(21,11),(17.5,29),(15,29)),'f08030'),h(line(.8,(13,16),(17,16)),'b04c18'),h(line(.8,(15,21),(18,21)),'b04c18'),*[s(leaf(16,11,a,9,4),'58b044') for a in(-2.2,-1.57,-.95)])
icon('tomate',s(ell(4,8,28,28),'e43c30'),*[s(leaf(16,9.5,a,7,3),'4a9c3c') for a in(-2.8,-1.9,-1.2,-.3)],h(ell(8,12,11.5,15),'ffc8b8'))
icon('calabaza',s(ell(2,10,16,28),'e07820'),s(ell(16,10,30,28),'e07820'),s(ell(9,9,23,29),'f49430'),s(line(3,(16,10),(18,4)),'5a8c38'))
icon('maiz',s(poly((12,6),(16,2),(20,6),(21,20),(16,27),(11,20)),'f8d444'),*[h(ell(x-.6,y-.6,x+.6,y+.6),'c88c1c') for x in(13.5,16.5,19) for y in(8,11,14,17,20)],s(poly((16,30),(5,22),(8,12),(14,24)),'6cb048'),s(poly((16,30),(27,22),(24,12),(18,24)),'58a03e'))
icon('manzana',s(ell(4,9,20,28),'dc3834'),s(ell(12,9,28,28),'dc3834','') if False else s(ell(11,9,28,28),'e04840'),s(line(2,(16,11),(18,4)),'74482c'),s(leaf(18,7,-.2,8,4),'60b048'),h(ell(8,13,11,17),'ffd0c0'))
icon('bayas',s(line(1.6,(16,3),(16,12)),'5a8c40'),s(leaf(16,6,.1,9,5),'60a844'),s(ell(5,10,16,21),'7a3cb8'),s(ell(15,11,26,22),'8a48cc'),s(ell(10,17,21,28),'6c30a8'),h(ell(8,12,10,14),'e8d0ff'),h(ell(18,13,20,15),'e8d0ff'),h(ell(13,19,15,21),'e8d0ff'))
def fish(n,c,belly): icon(n,s(poly((21,16),(29,8),(28,16),(29,24)),c),s(ell(2,8,25,24),c),s(lambda d:d.pieslice((3*K,8.5*K,24*K,23.5*K),15,165,fill=255),belly),s(poly((11,9),(18,4),(18,10)),c),f(ell(5.5,12.5,8.5,15.5),'ffffff'),f(ell(6.5,13.2,8.2,15),'20142c'),h(line(.8,(10,12),(11,17),(10,20)),'402c3c'))
fish('trucha','7c9c58','e8d8a8'); fish('salmon','e07868','f8d8c8'); fish('pez_hielo','70c0e8','e8f8ff'); fish('pez_dorado','f4b428','fff0a8'); fish('pez_magma','b83828','ffb038')
icon('anguila',s(line(5,(5,9),(12,6),(19,11),(12,17),(15,24),(26,25)),'50606c'),f(ell(4,7,6.5,9.5),'f8e060'))
icon('pescado_asado',s(poly((21,16),(29,8),(28,16),(29,24)),'a86430'),s(ell(2,8,25,24),'b87438',.3),*[h(line(1.3,(9+i*4,10),(8+i*4,21)),'5a2c18') for i in range(4)],f(ell(5,13,7,15),'20142c'))
icon('cana',s(line(2.4,(4,29),(25,5)),'a06c38'),s(ell(7,20,14,27),'788090'),f(line(.9,(25,5),(27,18)),'e8e8f0'),s(ell(25,18,30,23),'e04038'))
def seed(n,c): icon(n,s(poly((6,12),(26,12),(28,25),(24,29),(8,29),(4,25)),'c0986c',.2),s(poly((9,5),(23,5),(21,12),(11,12)),'d4b080'),s(line(1.8,(10,12),(22,12)),'8a4a34'),s(ell(11,16,21,26),c))
for n,c in(('trigo','f4cc50'),('zanahoria','f08030'),('tomate','e43c30'),('calabaza','e88c28'),('maiz','f8e060')): seed('semilla_'+n,c)
icon('hueso',s(line(4.4,(9,23),(23,9)),'ece4d0'),*[s(ell(x-3.4,y-3.4,x+3.4,y+3.4),'f4ecd8') for x,y in((6,22),(10,26),(22,6),(26,10))])
icon('bomba',s(ell(4,9,26,31),'3c3c50'),s(poly((16,8),(22,10),(20,14),(14,12)),'788090'),s(line(1.8,(19,9),(23,4),(27,6)),'c8a070'),s(ell(25,3,30,8),'ffb030'),h(ell(8,14,12,18),'c8d0e8'))
icon('bomba_veneno',s(ell(4,9,26,31),'3c7038'),s(poly((16,8),(22,10),(20,14),(14,12)),'788090'),s(line(1.8,(19,9),(23,4),(27,6)),'c8a070'),s(ell(25,3,30,8),'a0f050'),h(ell(8,14,12,18),'d8ffb0'))
icon('kit_reparar',s(line(3.4,(8,28),(20,12)),'9a6438'),s(poly((13,7),(20,3),(28,11),(23,16)),'a8b0c0'),s(poly((5,8),(10,5),(13,12),(9,14)),'c88848'))
icon('madera',s(poly((3,14),(26,7),(29,12),(6,20)),'c08c50',.3),s(poly((3,21),(26,14),(29,19),(6,27)),'a87440',.3))
# remedies and season herbs (doctors, v2.0)
flask('jarabe','c8702c'); flask('quinina','d8d040'); flask('carbon','3a3a4c'); flask('panacea','ff70c0',1)
def jar(n,c,lid): icon(n,s(poly((7,12),(25,12),(27,17),(27,26),(24,29),(8,29),(5,26),(5,17)),c),s(poly((8,6),(24,6),(24,12),(8,12)),lid),f(poly((10,18),(22,18),(22,25),(10,25)),'e4d4ac'),f(leaf(12,24,-.7,9,4),'5c8a40'),f(line(.7,(12,24),(17,20)),'3c5c2c'))
jar('sales','b8dcec','8a5a38'); jar('pomada','8cc070','c88a58'); jar('balsamo','c8583c','5a5468')
icon('suero',s(poly((12,9),(20,9),(20,25),(18,29),(14,29),(12,25)),'cfe4ec'),s(poly((12.6,15),(19.4,15),(19.4,25),(17.6,28),(14.4,28),(12.6,25)),'c04858'),s(poly((11,4),(21,4),(21,9),(11,9)),'8a5a38'),s(line(1.6,(11,12),(21,12)),'d8b870'),h(line(.8,(14,16),(14,24)),'ffd0c8'))
def bloom(n,c,mid,k): icon(n,s(line(1.8,(16,30),(16,15)),'4a8a44'),s(leaf(16,25,-.5,9,4),'5aa050'),s(leaf(16,23,-2.6,9,4),'5aa050'),*[s(leaf(16,11,a*math.tau/k,9,5),c) for a in range(k)],s(ell(12.8,7.8,19.2,14.2),mid))
bloom('flor_cerezo','f8a0c4','f8e070',5); bloom('manzanilla','ffffff','f4c030',9)
icon('hoja_ambar',s(line(1.8,(16,30),(16,18)),'8a4a24'),*[s(leaf(16,20,a,15,8),c) for a,c in((-2.7,'d86820'),(-.45,'d86820'),(-2.15,'e88428'),(-1,'e88428'),(-1.57,'f4a838'))],h(line(.8,(16,20),(16,8)),'fff0a0'))
icon('muerdago',s(line(1.8,(16,2),(16,14)),'6a7a44'),*[s(leaf(16,12,a,12,6),'5c9a50') for a in(.35,2.8,1.1,2.05)],*[s(ell(x-2.8,y-2.8,x+2.8,y+2.8),'f4f4e4') for x,y in((14,17),(19,17.5),(16.5,21.5))])
print(len(os.listdir(OUT)),'icons')
