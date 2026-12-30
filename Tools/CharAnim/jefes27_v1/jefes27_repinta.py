"""Vuelve a pintar los 27 jefes en sus hojas de siempre (misma celda, mismo pie, mismos cuadros): no toca metas, clips ni alcances. Uso: python -X utf8 jefes27_repinta.py [ids]"""
import json,os,sys,glob
from multiprocessing import Pool
from PIL import Image,ImageOps
import jefes27_juego as G
from jefes27 import b,ids
from bestias_motor import CLIPS
G.ROOT='G:/ERYNDOR_trabajo'
def uno(id):
    base=os.path.join(G.ROOT,'Assets','Art','Characters',id); d=json.load(open(f'{base}/{id}_animations.json',encoding='utf8')); V=b.B[id]['cell']; m=V//2; foot=V-b.B[id]['foot']; cell=d['cell']; below=round(d['pivot'][1]*cell); box=(m-cell//2,foot+below-cell,m+cell//2,foot+below); N={x[0]:x[1] for x in CLIPS}; cut=[]; C={}
    for c in d['clips']:
        n=dict(Roll='Dodge',Knockback='Hurt').get(c['name'],c['name']); p=os.path.join(base,c['file'])
        if c['name']!=n: continue
        assert N[n]==c['frames'],(id,n)
        if n not in C:
            C[n]=[]
            for k in range(N[n]):
                f=b.frame(id,n,k,N[n]); q=f.getchannel('A').getbbox(); C[n].append(f.crop(box))
                if q[0]<box[0]-3 or q[1]<box[1]-3 or q[2]>box[2]+3 or q[3]>box[3]+3: cut.append(f'{n}{k}')
        im=Image.new('RGBA',tuple(c['size'])); [im.paste(ImageOps.mirror(x) if c['dir']=='Left' else x,(i%G.COLS*cell,i//G.COLS*cell)) for i,x in enumerate(C[n])]; assert os.path.exists(p),p; im.save(p,optimize=True)
    g=os.path.join(G.ROOT,'Assets','Game','Jefes',id+'.png'); r=''
    if os.path.exists(g): o=Image.open(g); r=f'retrato {o.size}'
    return id,cell,len(C),cut,r
if __name__=='__main__':
    with Pool(4) as p:
        for r in p.imap_unordered(uno,sys.argv[1:] or ids): print(*r,flush=True)
