# disegna.py [mezzo ...] : per ogni pixel della livrea calcola il punto del mezzo che ci sta sotto e lo colora. Cosi' strisce e scritte passano da un pannello all'altro senza salti.
import sys,json,os,numpy as np
from PIL import Image
NAVY,TURCH,CORAL,CHIARO,VIOLA=[np.array(c,'f4') for c in ((14,22,44),(33,225,220),(255,82,88),(246,247,255),(142,112,226))]
# lato/cofano/tetto = scritta: centro (y,z) o (y), larghezza in metri, inclinazione. basso = altezza della fascia bassa.
MEZZI=json.load(open('mezzi.json'))
LOGO=np.asarray(Image.open('nexo6.png').convert('RGBA'),'f4')
def leggi(v):
    r=[];
    for l in open(f'tex/{v}.tri'):
        if l[0]!='#': r.append([float(x) for x in l.split()])
    a=np.array(r); return a[:,:3].reshape(-1,3,3),a[:,-2:].reshape(-1,3,2)
def bake(P,U,W,H):
    pos=np.zeros((H,W,3),'f4');nor=np.zeros((H,W,3),'f4');ok=np.zeros((H,W),bool);dop=0
    for p,u in zip(P,U):
        n=np.cross(p[1]-p[0],p[2]-p[0]);l=np.linalg.norm(n)
        if l<1e-12: continue
        q=(u-np.floor(u.mean(0)))*(W,H)-.5
        d=(q[1,0]-q[0,0])*(q[2,1]-q[0,1])-(q[2,0]-q[0,0])*(q[1,1]-q[0,1])
        if abs(d)<1e-9: continue
        x0,y0=np.maximum(np.floor(q.min(0)).astype(int),0);x1,y1=np.minimum(np.ceil(q.max(0)).astype(int),(W-1,H-1))
        if x1<x0 or y1<y0: continue
        X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1))
        b1=((X-q[0,0])*(q[2,1]-q[0,1])-(q[2,0]-q[0,0])*(Y-q[0,1]))/d; b2=((q[1,0]-q[0,0])*(Y-q[0,1])-(X-q[0,0])*(q[1,1]-q[0,1]))/d; b0=1-b1-b2
        m=(b0>=-.001)&(b1>=-.001)&(b2>=-.001); s=(slice(y0,y1+1),slice(x0,x1+1))
        pp=b0[...,None]*p[0]+b1[...,None]*p[1]+b2[...,None]*p[2]
        dop+=int((ok[s]&m&(np.linalg.norm(pos[s]-pp,axis=-1)>.15)).sum())
        pos[s][m]=pp[m];nor[s][m]=n/l;ok[s]|=m
    return pos,nor,ok,dop
def mix(c,col,a): return c*(1-a[...,None])+col*a[...,None]
def riga(d,w,px): return np.clip((w/2-np.abs(d))/px+.5,0,1)
def scritta(c,u,v,dove,larga,gira=0):
    a=np.radians(gira);u,v=u*np.cos(a)+v*np.sin(a),-u*np.sin(a)+v*np.cos(a)
    h,w=LOGO.shape[:2];X=(u/larga+.5)*w;Y=(v/larga)*w+h/2
    d=(X>=0)&(X<w-1)&(Y>=0)&(Y<h-1); X=np.where(d,X,0);Y=np.where(d,Y,0);i,j=X.astype(int),Y.astype(int);f,g=(X-i)[...,None],(Y-j)[...,None]
    k=(LOGO[j,i]*(1-f)+LOGO[j,i+1]*f)*(1-g)+(LOGO[j+1,i]*(1-f)+LOGO[j+1,i+1]*f)*g
    return mix(c,k[...,:3],k[...,3]/255*d*dove)
def allarga(c,ok,n=24): # i pixel vuoti accanto a un pannello prendono il suo colore: niente bordi sporchi da lontano
    c=np.where(ok[...,None],c,NAVY);ok=ok.copy()
    for _ in range(n):
        for ax,d in ((0,1),(0,-1),(1,1),(1,-1)):
            o=np.roll(ok,d,ax)&~ok;c[o]=np.roll(c,d,ax)[o];ok|=o
    return c
def fai(v):
    M=MEZZI[v];W,H=M['misura'];P,U=leggi(v);lo,hi=P.reshape(-1,3).min(0),P.reshape(-1,3).max(0)
    pos,nor,ok,dop=bake(P,U,W*2,H*2)
    x,y,z=pos[...,0],pos[...,1],pos[...,2];L=hi[1]-lo[1];t=np.clip((hi[1]-y)/L,0,1)      # 0 = muso, 1 = coda
    px=L/W; k=t[...,None]; grad=np.where(k<.5,TURCH*(1-2*k)+VIOLA*2*k,VIOLA*(2-2*k)+CORAL*(2*k-1)); c=np.broadcast_to(NAVY,pos.shape).copy()
    fianco=(np.abs(nor[...,0])>.45); sopra=(nor[...,2]>.45)&~fianco
    # fascia bassa sfumata, piu' alta verso la coda, con un filo chiaro sopra
    taglio=M['basso']+M['sale']*t**2; c=mix(c,grad,np.clip((taglio-z)/px+.5,0,1)); c=mix(c,CHIARO,riga(z-taglio-M['filo'],M['filo']*.6,px))
    # tagli obliqui dietro
    s=y-(z-lo[2])*.75
    for k,a in enumerate(M['tagli']): c=mix(c,grad,riga(s-a,M['larghi']*(1-.22*k),px)*np.clip((z-taglio)/px+.5,0,1)*fianco)
    # strisce sul cofano e sul tetto
    if M.get('strisce'):
        for sx in (-1,1):
            c=mix(c,TURCH if sx<0 else CORAL,riga(x-sx*M['strisce'],M['strisce']*.28,px)*sopra); c=mix(c,CHIARO,riga(x-sx*M['strisce']*.76,M['strisce']*.06,px)*sopra)
    for (cy,cz,larga,gira) in M['lato']:
        for sx in (-1,1): c=scritta(c,sx*(y-cy),-(z-cz),fianco*(np.sign(x)==sx)*(np.abs(x)>.03),larga,-sx*gira)
    for (cy,larga) in M.get('cofano',[]): c=scritta(c,-x,y-cy,sopra*(np.abs(y-cy)<larga*.2),larga)
    for (cy,larga) in M.get('tetto',[]): c=scritta(c,x,cy-y,sopra*(np.abs(y-cy)<larga*.2),larga)
    for (cz,larga) in M.get('coda',[]): c=scritta(c,x,cz-z,(nor[...,1]<-.45)*1.,larga)
    c=allarga(c,ok)
    im=Image.fromarray(np.clip(c,0,255).astype('u1'),'RGB').resize((W,H),Image.LANCZOS);im.save(f'png/{v}.png')
    print(v,'box',np.round(lo,2),np.round(hi,2),'pixel condivisi',dop,'coperti %.2f'%ok.mean())
if __name__=='__main__':
    os.makedirs('png',exist_ok=True)
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(6) as e: list(e.map(fai,sys.argv[1:] or MEZZI))
