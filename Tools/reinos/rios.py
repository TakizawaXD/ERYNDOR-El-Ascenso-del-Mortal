# rios.py: cauces de los rios del mapa (lineas RIO de tierra.txt). python -X utf8 rios.py  -> los lista
import numpy as np
from scipy import ndimage as nd
from collections import deque
# semilla (x, fila de un punto del componente mas cercano) -> se identifica por su caja x0,x1,r0,r1 ; clase ; nombre ; nace por 'N','S','E','O'
def cauce(m):
    """camino mas largo por dentro del agua, prefiriendo el centro"""
    ys,xs=np.nonzero(m); S=set(zip(ys.tolist(),xs.tolist()))
    def bfs(s):
        d={s:None}; q=deque([s]); last=s
        while q:
            c=q.popleft(); last=c
            for dy in (-1,0,1):
                for dx in (-1,0,1):
                    n=(c[0]+dy,c[1]+dx)
                    if n in S and n not in d: d[n]=c; q.append(n)
        return last,d
    a,_=bfs((int(ys[0]),int(xs[0]))); b,d=bfs(a); p=[b]
    while d[p[-1]] is not None: p.append(d[p[-1]])
    p=np.array(p,float)[:,::-1]+.5
    k=5
    if len(p)>2*k: p=np.stack([nd.uniform_filter1d(p[:,i],k,mode='nearest') for i in (0,1)],1)
    q=p[::4]; return np.vstack([q,p[-1:]]) if len(p)%4!=1 else q
def buscar(G,R,minimo=70):
    w=(G=='w'); lab,n=nd.label(w,np.ones((3,3))); d=nd.distance_transform_edt(w); out=[]
    for i,s in enumerate(nd.find_objects(lab),1):
        m=lab[s]==i; a=int(m.sum())
        if a<minimo: continue
        p=cauce(m); l=float(np.hypot(*np.diff(p,axis=0).T).sum()); ancho=a/max(l,1)
        if l<18 or l<3.2*ancho: continue
        y0,x0=s[0].start,s[1].start; v,c=np.unique(R[s][m],return_counts=True)
        out.append(dict(caja=(x0,s[1].stop-1,y0,s[0].stop-1),area=a,largo=round(l),ancho=round(ancho,1),region=str(v[c.argmax()]),pts=p+[x0,y0]))
    return sorted(out,key=lambda r:-r['largo'])
# caja del componente -> (identificador, clase, nombre); 'helado>bravo' = la parte de la nieve esta helada y luego se despena
QUIEN={(215,312,26,160):('deshielo','helado>bravo','RÍO DEL DESHIELO'),(446,604,218,249):('cobre','arroyo','ARROYO DEL COBRE'),(157,301,697,732):('jade','ancho','GRAN RÍO DE JADE'),
 (321,350,318,454):('largo','ancho','RÍO LARGO'),(252,302,899,1019):('trueno','bravo','RÍO DEL TRUENO'),(264,341,919,1025):('manso','tranquilo','RÍO MANSO'),(27,143,193,239):('plata','tranquilo','RÍO DE PLATA'),
 (559,655,718,781):('ponzona','veneno','RÍO PONZONA'),(419,457,567,631):('garras','bravo','RÍO DE LAS GARRAS'),(326,363,261,315):('sauces','tranquilo','RÍO DE LOS SAUCES'),(231,251,949,1009):('guijas','arroyo','ARROYO DE LAS GUIJAS'),
 (152,200,143,183):('ciervo','arroyo','ARROYO DEL CIERVO'),(403,441,181,217):('molino','arroyo','ARROYO DEL MOLINO'),(641,690,228,236):('turbio','arroyo','ARROYO TURBIO'),(362,375,225,258):('salto','bravo','RÍO DEL SALTO'),
 (148,153,659,693):('lianas','arroyo','ARROYO DE LAS LIANAS'),(606,637,235,241):('hondo','arroyo','ARROYO HONDO')}
SOLIDO='wOcCLk'
def rios(G,R):
    """-> lista de rios (id, clase, nombre, media anchura, puntos), puentes (x0,r0,x1,r1,horizontal) y casillas heladas"""
    out=[]; puentes=[]; hielo=np.zeros(G.shape,bool); lab,_=nd.label(G=='w',np.ones((3,3)))
    for r in buscar(G,R):
        q=QUIEN.get(tuple(int(v) for v in r['caja']))
        if not q: continue
        id_,cl,nom=q; p=r['pts']; h=max(1.2,r['ancho']/2)
        if '>' in cl:
            nieve=[R[int(y),int(x)]=='e' for x,y in p]; k=len(p)-1-nieve[::-1].index(True) if any(nieve) else 0
            i=lab[int(r['pts'][0][1]),int(r['pts'][0][0])]; yy,xx=np.nonzero(lab==i); d=((xx[:,None]+.5-p[None,:,0])**2+(yy[:,None]+.5-p[None,:,1])**2).argmin(1); hielo[yy[d<k],xx[d<k]]=True
            out+=[(id_+'_helado','Helado',nom+' HELADO',h,p[:k+1]),(id_,'Bravo',nom,h,p[k:])]; tr=p[k:]
        else: out.append((id_,cl.capitalize(),nom,h,p)); tr=p
        if 'bravo' not in cl and cl not in('ancho','veneno'): continue
        ult=-99.; s=0.                                                                       # puentes: cada 28 casillas, donde las dos orillas son firmes
        for a in range(1,len(tr)-1):
            s+=float(np.hypot(*(tr[a]-tr[a-1])))
            if s<6 or s-ult<28: continue
            v=tr[a+1]-tr[a-1]; hor=abs(v[1])>abs(v[0]); x,y=int(tr[a][0]),int(tr[a][1]); e=[]
            for sg in(-1,1):
                k=0
                while k<9 and all(G[y+(o if hor else k*sg),x+(k*sg if hor else o)]!='w' for o in(-1,0,1))==False: k+=1
                e.append(k)
            if max(e)>=9: continue
            firme=all(G[y+(o if hor else sg*(e[j]+m)),x+(sg*(e[j]+m) if hor else o)] not in SOLIDO for j,sg in enumerate((-1,1)) for m in(0,1,2) for o in(-1,0,1))
            if not firme: continue
            puentes.append((x-e[0],y-1,x+e[1],y+1,1) if hor else (x-1,y-e[0],x+1,y+e[1],0)); ult=s
    return out,puentes,hielo
def lineas(G,R):
    o,p,h=rios(G,R); return [f"RIO {a} {b} {c.replace(' ','_')} {d:.1f} "+';'.join(f'{x:.1f},{y:.1f}' for x,y in q) for a,b,c,d,q in o if len(q)>1]+[f'PUENTE {a} {b} {c} {d} {e}' for a,b,c,d,e in p],h
if __name__=='__main__':
    import tierra as t
    G,R,k=t.world(); l,h=lineas(G,R)
    for q in l: print(q[:110])
    print('hielo',int(h.sum()))
