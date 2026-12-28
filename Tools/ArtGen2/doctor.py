"""Doctors and the ground of each season (v2.0) -> Assets/Game/Resources/Homestead"""
import os, numpy as np
from PIL import Image
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'../../Assets/Game/Resources/Homestead')
hx=lambda h: tuple(int(h[i:i+2],16) for i in (0,2,4)); OL=(26,16,34)
class C:
    def __init__(s,w,h): s.w,s.h=w,h; s.a=np.zeros((h,w,4),np.uint8); s.Y,s.X=np.mgrid[0:h,0:w]+.5
    def r(s,x0,y0,x1,y1,c): s.a[max(0,y0):max(0,y1),max(0,x0):max(0,x1)]=(*hx(c),255)
    def p(s,c,*q):
        for x,y in q:
            if 0<=x<s.w and 0<=y<s.h: s.a[y,x]=(*hx(c),255)
    def e(s,cx,cy,rx,ry,*c):
        """a ball: dark, middle, light, lit from the upper left"""
        for k,col in enumerate(c):
            f=1-k*.3; o=k*.18; m=((s.X-cx+rx*o)/(rx*f))**2+((s.Y-cy+ry*o)/(ry*f))**2<=1; s.a[m]=(*hx(col),255)
    def line(s):
        m=s.a[...,3]>0; q=np.pad(m,1); o=(q[:-2,1:-1]|q[2:,1:-1]|q[1:-1,:-2]|q[1:-1,2:])&~m; s.a[o]=(*OL,255)
def save(n,a): Image.fromarray(a).save(f'{OUT}/{n}.png')

# The healers are the game's own people (HeroPriestess and HeroWizard, same frames) in an apothecary's clothes: every colour
# keeps its light and takes the hue of the new cloth.
import colorsys
def dress(src,rules,mark=None):
    im=np.array(Image.open(os.path.join(HERE,f'../../Assets/Art/Characters/{src}/Idle/{src}_Idle_Down.png')).convert('RGBA')); out=im.copy()
    for y,x in zip(*np.nonzero(im[...,3])):
        r,g,b=im[y,x,:3]/255.; h,l,t=colorsys.rgb_to_hls(r,g,b); h*=360
        for test,(nh,nt,k,o) in rules:
            if test(h,l,t,y,x%64): out[y,x,:3]=[int(min(1,max(0,v))*255) for v in colorsys.hls_to_rgb(nh/360,min(1,max(0,l*k+o)),nt)]; break
    F=[out[:,q*64:q*64+64] for q in range(im.shape[1]//64)]
    box=np.nonzero(np.max([f[...,3] for f in F],0)); y1=box[0].max()+1; cx=(box[1].min()+box[1].max()+1)//2
    return np.concatenate([f[y1-32:y1,cx-16:cx+16] for f in F],1)
blue=lambda h,l,t,y,x: 180<=h<=270 and t>.12 and l>.12
pale=lambda h,l,t,y,x: l>.55 and (t<.35 or 170<h<270)
red=lambda h,l,t,y,x: (h<22 or h>340) and t>.4 and .15<l<.62
gold=lambda h,l,t,y,x: 25<=h<=60 and t>.45 and .3<l<.8
moss,linen,leather,ochre,wine=(92,.34,.74,0),(40,.34,.92,0),(26,.42,.72,0),(38,.6,.8,0),(348,.35,.7,0)
FOLK=[('HeroPriestess',[(lambda h,l,t,y,x:pale(h,l,t,y,x) and y<HAT,moss),(blue,leather),(pale,linen)]),
      ('HeroWizard',[(blue,moss)]),
      ('HeroPriestess',[(lambda h,l,t,y,x:pale(h,l,t,y,x) and y<HAT,linen),(red,(24,.35,.6,0)),(blue,moss),(pale,(44,.25,.95,0))]),
      ('HeroWizard',[(blue,leather),(gold,(34,.12,1.05,0))])]
HAT=43
for n,(src,ru) in enumerate(FOLK): save(f'medico{n}_anim_32x32',dress(src,ru))
def tent():
    W,H=64,56; c=C(W,H)
    for y in range(4,54):                                    # patched linen over two slopes
        w=int(4+(y-4)*.56)
        for x in range(32-w,32+w):
            if 0<=x<W: s=(abs(x-32)//5)%2; c.p(('cdb68a' if s else 'dcc89c') if x<32 else ('9c8460' if s else 'b09670'),(x,y))
    for y in range(4,54): w=int(4+(y-4)*.56); c.p('5a4a2c',(32-w,y),(33-w,y),(31+w,y)); c.p('6e8a44',(34-w,y),(35-w,y),(29+w,y))
    c.r(16,36,22,42,'a8925e'); c.p('6a5436',(16,36),(18,36),(20,36),(21,38),(21,40),(16,39),(16,41),(18,41),(20,41))          # a patch
    for y in range(24,54): w=int((y-22)*.36); c.r(32-w,y,32+w,y+1,'2c2030' if y<50 else '4a3a34')
    for y in range(26,54): w=int((y-22)*.36); c.p('7a6240',(32-w,y),(31+w,y))
    c.r(24,43,41,49,'6c4428'); c.r(24,43,41,45,'9a683c'); c.r(27,38,30,43,'5a9a54'); c.p('a8d890',(27,39)); c.r(27,37,30,38,'8a5a38'); c.r(33,39,37,43,'b86a3c'); c.p('e8a878',(33,40)); c.r(33,38,37,39,'e8dcc0')  # a table of jars
    for k in range(4): x=25+k*4; c.r(x,25+abs(k*2-3)//2,x+1,29,'8a7448'); c.e(x+.5,30.5,1.8,2.4,*(('3c6a34','5c9a48','8cc468') if k%2 else ('7a4a80','a070a8','caa0d0')))      # herbs drying at the door
    c.r(26,8,39,20,'6c4428'); c.r(27,9,38,19,'a87444'); c.r(27,9,38,10,'c89058')                                             # a board: mortar and leaf
    c.r(29,14,36,17,'ece0c4'); c.r(30,17,35,18,'b8a888'); c.p('ece0c4',(35,12),(34,13)); c.p('4c8a3c',(31,13),(30,12),(31,11),(32,12),(32,13)); c.p('8cc468',(31,12))
    c.r(2,41,13,54,'7a5030'); c.r(2,41,13,43,'a8743f'); c.r(3,47,12,48,'53341f'); c.e(5.5,39,2.6,3,'3c6a34','5c9a48','8cc468'); c.e(9.8,39.4,2.4,2.6,'8a3a2c','b85a3c','e08858')    # a crate of roots and herbs
    c.r(52,49,62,54,'8a5a38'); c.r(52,49,62,50,'b87c4c'); c.e(57,45,6,5,'3c5c2c','5c8a40','8cb860'); c.p('d8c8f0',(54,43),(58,42),(60,46),(56,46)); c.line(); return c.a
save('consulta',tent())

def herb(n,fn): c=C(20,24); fn(c); c.line(); save('planta_'+n,c.a)
def stem(c,x,y,h): c.r(x,y,x+1,y+h,'3e7a44')
def cherry(c):
    c.r(9,12,11,23,'7a4a34'); c.p('9a6848',(9,14),(9,18)); c.e(10,8,8.5,7,'c85c8c','ec88b0','fcb8d4'); c.p('fff0f6',(5,6),(9,4),(13,8),(7,10),(14,5)); c.p('f8a0c4',(4,20),(15,22),(13,21))
def cham(c):
    for x,y in((5,8),(10,4),(15,9),(8,13)): stem(c,x,y,23-y); c.r(x-2,y-1,x+3,y+2,'ffffff'); c.r(x-1,y-2,x+2,y+3,'ffffff'); c.r(x,y,x+1,y+1,'f4c030'); c.p('e09820',(x,y+1))
    c.e(10,20,7,3,'2f6a38','4a9c4c','78c868')
def amber(c):
    c.r(9,14,11,23,'6a3c24'); c.e(6,11,5,5,'a84818','d86c20','f4a030'); c.e(14,10,5,5.5,'a84818','d86c20','f4a030'); c.e(10,6,6,5,'b85820','e88428','fcc850'); c.p('d86c20',(3,21),(16,22),(5,22))
def mistle(c):
    c.e(10,15,8,7,'2c5c38','478a4c','70b468'); c.p('ffffff',(5,13),(6,13),(5,14),(11,10),(12,10),(14,16),(15,16),(9,18),(10,18)); c.p('ffffff',(6,8),(9,8),(13,9)); c.r(5,9,15,11,'eef6ff')
herb('flor_cerezo',cherry); herb('manzanilla',cham); herb('hoja_ambar',amber); herb('muerdago',mistle)

# what lies on the ground in each season: four pieces of 32x24 each, no outline
def ground(n,fn):
    a=[]
    for k in range(4): c=C(32,24); fn(c,np.random.RandomState(k*13+len(n)),k); a.append(c.a)
    save(f'suelo_{n}_anim_32x24',np.concatenate(a,1))
def snow(c,r,k):
    n=r.rand(*c.X.shape); d=np.full(c.X.shape,9.)
    for _ in range(4): x,y,w=r.randint(9,23),r.randint(9,16),r.randint(4,8); d=np.minimum(d,((c.X-x)/w)**2+((c.Y-y)/(w*.38))**2)
    c.a[d+n*.55<=1.15]=(150,170,196,255); c.a[d+n*.4<=.72]=(186,204,224,255); c.a[(d<=.3)&(n>.72)]=(226,236,248,255)      # rim, snow, glints
    keep=c.a[...,3]>0; c.a[~keep]=0
def leaves(c,r,k):
    for _ in range(17): x,y=int(np.clip(r.normal(16,6),2,28)),int(np.clip(r.normal(12,3.6),2,21)); col=['c8581c','e08828','a03c1c','f0b840'][r.randint(4)]; c.r(x,y,x+2,y+1,col); c.p(col,(x+r.randint(0,2),y+1)); c.p('6a2c18',(x+2,y+1))
def petals(c,r,k):
    for _ in range(6):
        x,y=int(r.randint(4,28)),int(r.randint(4,20)); col=['f8a0c4','ffffff','f8e070','b8a0f8'][r.randint(4)]; c.p(col,(x-1,y),(x+1,y),(x,y-1),(x,y+1)); c.p('f4c030' if col!='f8e070' else 'e07830',(x,y)); c.p('4a8a44',(x,y+2),(x-1,y+2))
def dry(c,r,k):
    for _ in range(8):
        x,y=int(r.randint(3,28)),int(r.randint(8,21)); 
        for d,l in((-1,4),(0,6),(1,4)): 
            for j in range(l): c.p(['b89838','d8bc50','f0dc80'][min(2,j//2)],(x+(d*j)//2,y-j))
ground('nieve',snow); ground('hojas',leaves); ground('flores',petals); ground('seco',dry)
# preview
ns=['medico0_anim_32x32','medico1_anim_32x32','medico2_anim_32x32','medico3_anim_32x32','consulta','planta_flor_cerezo','planta_manzanilla','planta_hoja_ambar','planta_muerdago','suelo_nieve_anim_32x24','suelo_hojas_anim_32x24','suelo_flores_anim_32x24','suelo_seco_anim_32x24']
pv=Image.new('RGBA',(320,330),(88,128,72,255)); x=y=4; hh=0
import sys
for n in ns+['../Icons2/'+i for i in('jarabe','quinina','carbon','panacea','sales','pomada','balsamo','suero','flor_cerezo','manzanilla','hoja_ambar','muerdago')]:
    im=Image.open(f'{OUT}/{n}.png').convert('RGBA')
    if x+im.width>316: x=4; y+=hh+4; hh=0
    pv.alpha_composite(im,(x,y)); x+=im.width+4; hh=max(hh,im.height)
pv.resize((960,990),0).save(sys.argv[1] if len(sys.argv)>1 else 'previews/doctor.png')
