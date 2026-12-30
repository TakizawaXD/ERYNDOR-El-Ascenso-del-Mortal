"""Lo que lanza un enemigo no puede ser mayor que su cuerpo (2026-12-29): flechas de 12 px y version a la mitad (Resources/Chico) de los efectos grandes, para los de cuerpo pequeno. La medida la decide EnemySkill.Fit."""
import os
import numpy as np
from PIL import Image
from vacio_gordo import gordo,R
os.makedirs(R+'/Chico',exist_ok=True)
for n in('PackFx/crystal','PackFx/firepillar','PackFx/skullpillar','PackFx/soulbomb','PackFx/fireball','PackFx/eyebeam','PackFx/firebeam','VoidFx/esfera','VoidFx/puas_vacio','GiantFx/madre_spike'):
    im=Image.open(f'{R}/{n}.png'); q=gordo(im,False,0,1.,True); q.save(f'{R}/Chico/{os.path.basename(n)}.png'); print(n,im.size,q.size)
def flecha(n,rows,P):
    a=np.zeros((24,24,4),np.uint8)
    for j,l in enumerate(rows):
        for i,c in enumerate(l):
            if c!='.': a[9+j,6+i]=(*P[c],255)
    Image.fromarray(a).save(f'{R}/PackFx/{n}.png')
F=['kk......kk..','kpk.....kbk.','.ppmmMmmmbBk','kpk.....kbk.','kk......kk..']
flecha('arrow_bone',F,dict(k=(26,18,22),p=(196,60,52),m=(146,100,60),M=(110,72,44),b=(222,212,180),B=(250,246,226)))
flecha('arrow_demon',F,dict(k=(22,12,20),p=(120,40,140),m=(74,56,70),M=(52,38,52),b=(236,96,36),B=(255,196,92)))
