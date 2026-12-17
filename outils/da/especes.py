"""Les poissons de troupe des six tribus, dessinés (Codex v1.4, §2 ; maquette validée le
2026-11-23, docs/da/apercu-poissons-v3.png), à l'échelle de la scène de 360 px.

    python -I outils/da/especes.py            # écrit Assets/IdlePond/Art/Especes/{id}-i{0,1}.png
                                              # et Especes/representants/{id}-i{0..3}.png
    python -I outils/da/especes.py --voir D   # et une planche de contrôle dans D

Chaque espèce : deux images de nage (la queue bat d'un pixel ; l'ombre change la couleur de
son voile), dans un cadre COMMUN aux six — le plus petit qui les contient toutes. Et son
représentant (Codex v1.4 : le Coryphée, la Doyenne, le Capitaine de la Garde, le Vieux Gardien,
la Mère pèlerine, le Grand Héraut), le même dessin à ≈ 60 px, en quatre images de nage comme le
héros, dans un autre cadre commun. Le script imprime les cadres et la palette, à reporter dans
Gabarits.CADRE_D_ESPECE, Gabarits.CADRE_DE_REPRESENTANT et RegistreDArt.ESPECES_DESSINEES. Les fichiers écrits sont de « vrais dessins » : le générateur
de provisoires ne les touche plus.
"""
import json
import math
import os
import random
import sys
from PIL import Image, ImageDraw

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(RACINE, "Assets", "IdlePond", "Art", "Especes")
# La longueur d'un poisson de troupe (≈ 24 px, gabarits) ; le représentant viendra à ≈ 60.
LONGUEUR_DE_TROUPE = 24
LONGUEUR_DE_REPRESENTANT = 60
IDS = ["vairon", "loche", "epinoche", "chabot", "lamproie", "ombre",
       # L'Aven (2026-12-01), l'Éclat — PROVISOIRES, dérivation proposée à l'auteur (Codex §2).
       "neonelle", "archer", "hachette", "torpillon",
       # La Fosse, la Faille, la Saumure (2026-12-01) — PROVISOIRES aussi.
       "givrin", "aveugle", "silure", "esturgeon",
       "cyprin", "salamandre", "dormeur", "bichir",
       "myxine", "chimere", "coelacanthe"]

def C(h): return tuple(int(h[i:i+2],16) for i in (1,3,5))+(255,)
OUT=C('#121C1A'); EYEW=C('#F4F1E4'); PUP=C('#121C1A'); SHINE=C('#FFFFFF')

def poisson(sp, L):
    k=L/40.0
    W=int(L*1.45)+6; H=int(L*0.95)+6
    img=Image.new('RGBA',(W,H),(0,0,0,0)); px=img.load()
    d=ImageDraw.Draw(img)
    a=L/2*sp.get('allonge',1); b=sp['h']*k/2
    cx=W*0.55; cy=H*0.55
    rnd=random.Random(sp['seed'])
    def hh(x):
        u=(x-cx)/a
        if abs(u)>1: return -1
        base=(1-abs(u)**2.4)**(1/2.4)
        t=(u+1)/2  # 0 tail .. 1 head
        return b*base*(sp['taper']+(1-sp['taper'])*t**0.6) if u<0.6 else b*base*(1.0+0.15*(1-t))
    def hb(x):
        # La moitié basse : la hachette a le ventre en lame, plus profond vers l'avant.
        h_=hh(x)
        if h_<=0 or 'bas' not in sp: return h_
        u=(x-cx)/a
        return h_*(1+(sp['bas']-1)*math.exp(-((u-sp.get('bas_u',0.2))/0.45)**2))
    hh.bas=hb
    # nageoires derriere le corps
    x0=cx-a+1
    tl=sp['tail']*k; th=sp['tailh']*k
    if sp['tailtype']=='fork':
        d.polygon([(x0+2,cy-1),(x0-tl,cy-th),(x0-tl*0.55,cy),(x0-tl,cy+th),(x0+2,cy+1)],fill=C(sp.get('queue',sp['fin'])))
    elif sp['tailtype']=='leaf':
        d.polygon([(x0+2,cy),(x0-tl*0.5,cy-th),(x0-tl,cy),(x0-tl*0.5,cy+th)],fill=C(sp['acc']))
        d.line([(x0+1,cy),(x0-tl+1,cy)],fill=C(sp['acc2']))
        for i in range(1,3):
            xx=x0-tl*0.3*i; d.line([(xx,cy),(xx-2*k*2,cy-th*0.5)],fill=C(sp['acc2'])); d.line([(xx,cy),(xx-2*k*2,cy+th*0.5)],fill=C(sp['acc2']))
    elif sp['tailtype']=='round':
        d.ellipse([x0-tl,cy-th,x0+3,cy+th],fill=C(sp['fin']))
    elif sp['tailtype']=='point':
        d.polygon([(x0+3,cy-th*0.5),(x0-tl,cy),(x0+3,cy+th*0.5)],fill=C(sp['fin']))
    elif sp['tailtype']=='fouet':
        # La chimère : une queue de rat, un fil qui s'amincit loin derrière le corps.
        d.polygon([(x0+3,cy-th*0.5),(x0-tl*0.4,cy),(x0+3,cy+th*0.5)],fill=C(sp['fin']))
        d.line([(x0,cy),(x0-tl,cy+k)],fill=C(sp['fin']))
    elif sp['tailtype']=='trilobe':
        # Le cœlacanthe : la queue ronde et, au milieu, un petit lobe de plus.
        d.ellipse([x0-tl*0.8,cy-th,x0+3,cy+th],fill=C(sp['fin']))
        d.ellipse([x0-tl-1,cy-max(1,th*0.25),x0-tl*0.5,cy+max(1,th*0.25)],fill=C(sp['fin']))
    for f in sp.get('derriere',[]): f(d,px,cx,cy,a,b,k,W,H,hh)
    # dorsale
    dx=cx+sp['dorsx']*a
    if sp.get('sail'):
        top=cy-b-sp['sail']*k
        pts=[(cx-a*0.6,cy-b*0.5),(cx-a*0.62,top+6*k),(cx-a*0.45,top+1),(cx-a*0.2,top+3*k),(cx+a*0.02,top),(cx+a*0.18,top+5*k),(cx+a*0.3,cy-b*0.8)]
        d.polygon(pts,fill=C(sp['acc']))
        # bandes du vitrail
        for i,col in enumerate(sp['sailcols']):
            yy=top+3+i*max(1,int(3*k*2))
            d.line([(cx-a*0.5,yy+3),(cx+a*0.15,yy)],fill=C(col))
        for i in range(4):
            px_=int(cx-a*0.4+i*a*0.15); py_=int(top+5*k+i%2*2)
            if 0<=px_<W and 0<=py_<H: px[px_,py_]=C(sp['acc2'])
    else:
        dh=sp['dorsh']*k
        if sp.get('lame'):
            # Le Maître tailleur : une dorsale en lame de givre, haute et pointue.
            d.polygon([(dx-a*0.3,cy-hh(dx)+2),(dx-a*0.05,cy-hh(dx)-dh),(dx+a*0.16,cy-hh(dx)+2)],fill=C(sp['lame']))
        else:
            d.polygon([(dx-a*0.28,cy-hh(dx)+2),(dx-a*0.12,cy-hh(dx)-dh),(dx+a*0.02,cy-hh(dx)-dh*0.8),(dx+a*0.14,cy-hh(dx)+2)],fill=C(sp['fin']))
        if k>0.6:
            for i in range(3):
                xx=dx-a*0.18+i*a*0.1; d.line([(xx,cy-hh(dx)+1),(xx+a*0.03,cy-hh(dx)-dh*0.75)],fill=C(sp['dos']))
    # pelvienne / pectorale
    pxp=cx+a*0.35
    if sp['pect']>0 and not sp.get('sans_pectorale'):
        d.polygon([(pxp+a*0.05,cy+b*0.5),(pxp-a*0.32,cy+b*0.75+sp['pect']*k),(pxp-a*0.38,cy+b*0.6+sp['pect']*k*0.6),(pxp-a*0.15,cy+b*0.45)],fill=C(sp['fin']))
    # corps
    for x in range(W):
        h_=hh(x+0.5)
        if h_<=0: continue
        hd_=hb(x+0.5)
        for y in range(H):
            if -h_<=y+0.5-cy<=hd_:
                rel=(y+0.5-(cy-h_))/(h_+hd_)
                if rel<sp['cut'][0]: col=sp['dos']
                elif rel<sp['cut'][1]: col=sp['corps']
                else:
                    col=sp['ventre']
                    if sp.get('gorge') and x<cx: col=sp['corps2'] if 'corps2' in sp else sp['corps']
                if 0.14<rel<0.24 and x>cx-a*0.3 and x<cx+a*0.7: col=sp['reflet']
                px[x,y]=C(col)
    # taches
    for _ in range(sp.get('spots',0)):
        x=rnd.randint(int(cx-a*0.7),int(cx+a*0.5)); 
        h_=hh(x+0.5)
        if h_<=1: continue
        y=rnd.randint(int(cy-h_)+1,int(cy+h_*0.3))
        if px[x,y][3]: 
            px[x,y]=C(sp['tache'])
            if L>20 and x+1<W and px[x+1,y][3]: px[x+1,y]=C(sp['tache'])
    # details propres
    for f in sp.get('extra',[]): f(d,px,cx,cy,a,b,k,W,H,hh)
    # contour
    out=img.copy(); po=out.load()
    for x in range(W):
        for y in range(H):
            if px[x,y][3]==0:
                for dx_,dy_ in ((1,0),(-1,0),(0,1),(0,-1)):
                    xx,yy=x+dx_,y+dy_
                    if 0<=xx<W and 0<=yy<H and px[xx,yy][3]: po[x,y]=OUT; break
    # opercule
    gx=cx+a*sp.get('gill',0.42)
    for y in range(H):
        h_=hh(gx)
        if h_>0 and abs(y+0.5-cy)<h_*0.62 and L>20:
            xg=int(gx-((y+0.5-cy)/h_)**2*a*0.06)
            if po[xg,y][3] and po[xg,y]!=OUT: po[xg,y]=C(sp['dos'])
    for f in sp.get('dessus',[]): f(ImageDraw.Draw(out),po,cx,cy,a,b,k,W,H,hh)
    # oeil (apres contour)
    ex=int(cx+a*sp['eyex']); ey=int(cy-b*sp['eyey'])
    if sp.get('joue') and L>20:
        jx,jy=ex-1,int(ey+sp['eye']*k+2)
        for dx_ in range(-1,2):
            if po[jx+dx_,jy][3] and po[jx+dx_,jy]!=OUT: po[jx+dx_,jy]=C(sp['joue'])
    r=max(1,round(sp['eye']*k)) if L>20 else 1
    if sp.get('sans_oeil'):
        # L'aveugle-qui-chante : une paupière fermée, d'un trait, à la place de l'œil.
        po[ex,ey]=C(sp['dos']);
        if L>20: po[ex-1,ey]=C(sp['dos']); po[ex+1,ey]=C(sp['dos'])
        return out
    if sp.get('cercle') and L>20:
        ImageDraw.Draw(out).ellipse([ex-r-1,ey-r-1,ex+r+1,ey+r+1],fill=C(sp['cercle']))
    ImageDraw.Draw(out).ellipse([ex-r,ey-r,ex+r,ey+r],fill=OUT)
    ImageDraw.Draw(out).ellipse([ex-r+1,ey-r+1,ex+r-1,ey+r-1],fill=EYEW if r>1 else PUP)
    if r>1:
        pr=max(1,r-1)
        ImageDraw.Draw(out).ellipse([ex-pr+1,ey-pr+1,ex+pr-1+1,ey+pr-1+1],fill=C(sp.get('iris','#121C1A')))
        po[ex-pr+1 if pr>1 else ex, ey-pr+1 if pr>1 else ey-1]=SHINE
    if sp.get('endormi'):
        # Le regard assoupi des planches : une paupière tombe sur la moitié haute de l'œil.
        for yy in range(ey-r, ey+(0 if r>1 else 1)):
            for xx in range(ex-r, ex+r+1):
                if 0<=xx<W and 0<=yy<H and po[xx,yy][3] and po[xx,yy]!=OUT: po[xx,yy]=C(sp['dos'])
    # bouche souriante
    mx=int(cx+a*0.97); my=int(cy+b*sp.get('mouthy',0.15))
    if sp.get('mouth','smile')=='smile' and mx<W:
        po[mx-1,my]=OUT; 
        if L>20: po[mx-2,my+1]=OUT
    return out

def runes(col):
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for (rx,ry) in ((-0.1,0.05),(0.2,0.0)):
            x=int(cx+a*rx); y=int(cy+b*ry)
            s=max(1,int(1.5*k*2/2))
            for dx in range(-s,s+1): 
                if 0<=x+dx<W: px[x+dx,y]=C(col)
            for dy in range(-s,s+1):
                if 0<=y+dy<H: px[x,y+dy]=C(col)
    return f
def barbillons(col,tip,lg=1):
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.98; y=cy+b*0.35
        for i,(ex,ey) in enumerate(((6,3),(7,6),(4,7))):
            ex*=lg
            d.line([(x,y),(x+ex*k,y+ey*k)],fill=C(col))
            tx,ty=int(x+ex*k),int(y+ey*k)
            if 0<=tx<W and 0<=ty<H: px[tx,ty]=C(tip)
    return f
def epines(col,tip):
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for i,u in enumerate((-0.25,0.05,0.3)):
            x=cx+a*u; y=cy-hh(x)
            ln=(7-i)*k*1.2
            d.line([(x,y),(x+1.5*k,y-ln)],fill=C(col),width=max(1,int(k*1.6)))
            tx,ty=int(x+1.5*k),int(y-ln)
            if 0<=tx<W and 0<=ty<H: px[tx,ty]=C(tip)
    return f
def lichen(col,col2):
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.45; y=cy-b*0.75
        d.ellipse([x-3*k,y-2*k,x+3*k,y+1.5*k],fill=C(col))
        if k>0.6: d.point([(x-k,y-k),(x+k,y)],fill=C(col2))
    return f
def ventouse(col,ring):
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.99; r=max(1,b*0.75)
        d.ellipse([x-r*0.6,cy-r,x+r*0.9,cy+r],fill=C(ring))
        d.ellipse([x-r*0.2,cy-r*0.5,x+r*0.5,cy+r*0.5],fill=C(col))
        # pores branchiaux
        for i in range(7):
            xx=int(cx+a*0.55-i*a*0.06); yy=int(cy-b*0.05)
            if 0<=xx<W and px[xx,yy][3]: px[xx,yy]=C('#3A2458')
    return f
def graines(col,n):
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        rr=random.Random(3)
        for _ in range(n):
            x=rr.randint(0,W-1); y=rr.randint(0,H-1)
            if px[x,y][3]==0 and (x<cx-a*0.6 or y<cy-b-2): px[x,y]=C(col)
    return f

def bande(col, col2):
    """La néonelle : un trait de néon d'un bout à l'autre du flanc, plus clair en son cœur."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        y=int(cy-b*0.18)
        for x in range(int(cx-a*0.75), int(cx+a*0.6)):
            if 0<=x<W and px[x,y][3]: px[x,y]=C(col)
            if k>0.6 and 0<=x<W and px[x,y+1][3] and (x%3): px[x,y+1]=C(col2)
    return f
def barres(col, n):
    """L'archer : des barres sombres en travers du dos, la livrée de la sentinelle."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for i in range(n):
            x=int(cx-a*0.55+i*a*1.05/n)
            h_=hh(x+0.5)
            if h_<=0: continue
            for y in range(int(cy-h_), int(cy+h_*0.1)):
                if 0<=x<W and 0<=y<H and px[x,y][3]:
                    px[x,y]=C(col)
                    if k>0.6 and px[x+1,y][3]: px[x+1,y]=C(col)
    return f
def carene(col):
    """La hachette : la quille du ventre-miroir, un liseré de points de lumière."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for i in range(6):
            x=int(cx-a*0.35+i*a*0.14)
            y=int(cy+getattr(hh,'bas',hh)(x+0.5))-1
            if 0<=x<W and 0<=y<H and px[x,y][3]: px[x,y]=C(col)
    return f
def eclairs(col, col2):
    """Le torpillon : des zigzags de foudre sur le flanc, éteints au repos, allumés en éclair."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for u in (-0.45, 0.05):
            x=cx+a*u; y=cy-b*0.4
            pts=[(x,y),(x+2*k*2,y+b*0.4),(x+0.5*k*2,y+b*0.45),(x+3*k*2,y+b*0.95)]
            d.line(pts,fill=C(col))
            tx,ty=int(pts[-1][0]),int(pts[-1][1])
            if 0<=tx<W and 0<=ty<H and px[tx,ty][3]: px[tx,ty]=C(col2)
    return f

def givre(col, n):
    """Le givrin : un sillage de givre derrière la queue, dans la hauteur du corps."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        rr=random.Random(11)
        for _ in range(n):
            x=int(cx-a-rr.uniform(0.2,0.9)*a*0.5); y=int(cy+rr.uniform(-b,b))
            if 0<=x<W and 0<=y<H and px[x,y][3]==0: px[x,y]=C(col)
    return f
def ondes(col):
    """L'aveugle-qui-chante : deux arcs de son devant la tête."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for i,rr in enumerate((3,5)):
            x0=int(cx+a+1+rr*k*0.6)
            for dy in range(-rr//2, rr//2+1):
                x=x0-abs(dy)//2; y=int(cy+dy*max(1,k))
                if 0<=x<W and 0<=y<H and px[x,y][3]==0: px[x,y]=C(col)
    return f
def ecussons(col):
    """L'esturgeon : des écussons de quartz en rang le long du dos et du flanc."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for rangee in (0.75, 0.1):
            for i in range(5):
                x=int(cx-a*0.55+i*a*0.28); h_=hh(x+0.5)
                if h_<=1: continue
                y=int(cy-h_*rangee)
                if 0<=x<W and 0<=y<H and px[x,y][3]: px[x,y]=C(col)
    return f
def branchies(col, tip):
    """La salamandre : des branchies de flamme en panache derrière la tête."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.5
        for i,(ex,ey) in enumerate(((-7,-6),(-3,-9),(1,-8))):
            y0=cy-b*0.6
            d.line([(x,y0),(x+ex*k,y0+ey*k)],fill=C(col))
            if k>0.6:
                # les barbes du panache, comme une branchie d'axolotl
                for t in (0.45,0.75):
                    mx,my=x+ex*k*t,y0+ey*k*t
                    d.line([(mx,my),(mx-1.8*k,my-0.6*k)],fill=C(col))
            tx,ty=int(x+ex*k),int(y0+ey*k)
            if 0<=tx<W and 0<=ty<H: px[tx,ty]=C(tip)
    return f
def crete(col, tip, ebrechee=False):
    """Le bichir-dragon : une crête de pinnules le long du dos ; le Vieux Dragon l'a ébréchée."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for i in range(6):
            x=cx-a*0.6+i*a*0.25; y=cy-hh(x)
            if ebrechee and i in (2,4):
                d.line([(x,y),(x+0.3*k,y-1.2*k)],fill=C(col)); continue
            d.line([(x,y),(x+k,y-3*k)],fill=C(col))
            tx,ty=int(x+k),int(y-3*k)
            if 0<=tx<W and 0<=ty<H: px[tx,ty]=C(tip)
    return f

# — Les silhouettes des tribus III à VI (fiches validées le 2026-12-10, #131) —
def ligne(col, col2=None, y_rel=-0.18, double=False):
    """Un trait le long du flanc : le néon de la néonelle (dédoublé chez l'Étoile-mère), la ligne
    latérale d'argent de l'aveugle-qui-chante."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for n,yr in enumerate((y_rel, y_rel+0.42) if double else (y_rel,)):
            y=int(cy+b*yr)
            for x in range(int(cx-a*0.8), int(cx+a*0.62)):
                if 0<=x<W and 0<=y<H and px[x,y][3]: px[x,y]=C(col)
                if col2 and k>0.6 and n==0 and 0<=x<W and px[x,y-1][3] and x%3==0: px[x,y-1]=C(col2)
    return f
def racines(col):
    """Le silure : deux barbillons longs comme des racines, qui pendent et traînent en arrière."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.95; y=cy+b*0.2
        for lg,ch in ((1.0,1.0),(0.75,0.7)):
            pts=[(x,y),(x+2*k,y+4*k*ch),(x-3*k*lg,y+7*k*ch),(x-9*k*lg,y+8*k*ch)]
            d.line(pts,fill=C(col))
    return f
def bouche_haute(col):
    """L'archer : la bouche tournée vers le haut, un bec qui vise la surface."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.92; y=cy-hh(x)
        d.polygon([(x-2*k,y+k),(x+2.5*k,y-2.5*k),(x+2*k,y+2*k)],fill=C(col))
    return f
def aretes(col):
    """Le givrin : on voit à travers lui l'arête et les côtes."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        y=int(cy)
        for x in range(int(cx-a*0.85), int(cx+a*0.4)):
            if 0<=x<W and px[x,y][3]: px[x,y]=C(col)
        pas=max(2,int(3*k))
        for x in range(int(cx-a*0.6), int(cx+a*0.35), pas):
            h_=hh(x+0.5)
            for t in range(1, max(2,int(h_*0.7))):
                for yy in (y-t, y+t):
                    xx=x-t//2
                    if 0<=xx<W and 0<=yy<H and px[xx,yy][3]: px[xx,yy]=C(col)
    return f
def museau(col):
    """L'esturgeon : un museau allongé en éperon."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.85
        d.polygon([(x,cy-b*0.55),(x+8*k,cy+b*0.1),(x,cy+b*0.45)],fill=C(col))
    return f
def anale(col):
    """Le torpillon : une longue nageoire anale qui ondule sous tout le ventre."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x0,x1=int(cx-a*0.75),int(cx+a*0.4)
        for x in range(x0,x1):
            h_=hh(x+0.5)
            if h_<=0: continue
            haut=max(1,(2.2+1.3*math.sin((x-x0)/max(1.5,2.2*k)))*k*1.4)
            d.line([(x,cy+h_-1),(x,cy+h_+haut)],fill=C(col))
    return f
def lobees(stalk, fan):
    """Le cœlacanthe : des nageoires lobées comme des pattes — un moignon de chair, un éventail."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for u,haut in ((0.35,False),(-0.15,False),(-0.35,True)):
            x=cx+a*u; y=cy-hh(x) if haut else cy+hh(x)
            s=-1 if haut else 1
            pied=(x-2.5*k, y+s*3*k)
            d.line([(x,y),pied],fill=C(stalk),width=max(1,int(1.6*k)))
            d.ellipse([pied[0]-2.2*k,pied[1]-1.5*k,pied[0]+1.2*k,pied[1]+1.5*k],fill=C(fan))
    return f
def filaments(col):
    """Le dormeur : des nageoires filiformes, des fils qui traînent sous le corps."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for u,lg in ((0.4,9),(0.05,7)):
            x=cx+a*u; y=cy+hh(x)*0.8
            d.line([(x,y),(x-lg*k,y+2.5*k)],fill=C(col))
    return f
def armure(col):
    """Le bichir : une cuirasse d'écailles en losanges."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        pas=max(3,int(4*k))
        for x in range(int(cx-a*0.8), int(cx+a*0.5)):
            for y in range(H):
                if 0<=x<W and px[x,y][3] and ((x+y)%pas==0 or (x-y)%(pas*2)==0) and abs(y-cy)<hh(x+0.5)-1:
                    px[x,y]=C(col)
    return f
def semis(col, n, graine, zone=0.7):
    """Des points posés sur le corps : le givre de l'Ancêtre, les cristaux de sel de la
    Plus-Ancienne, le tain terni du Miroir ancien, les éclats de croûte du Scellé."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        rr=random.Random(graine)
        for _ in range(n):
            x=int(cx+a*rr.uniform(-zone,zone)); h_=hh(x+0.5)
            if h_<=1: continue
            y=int(cy+rr.uniform(-h_+1,h_-1))
            if 0<=x<W and 0<=y<H and px[x,y][3] and px[x,y]!=OUT:
                px[x,y]=C(col)
                if k>1 and x+1<W and px[x+1,y][3] and px[x+1,y]!=OUT: px[x+1,y]=C(col)
    return f
def cicatrice(col):
    """Le Grand Foudroyé : une cicatrice blanche en zigzag, de la nuque au ventre."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.2; y=cy-b*0.6
        d.line([(x,y),(x-2*k,y+b*0.45),(x+1.5*k,y+b*0.6),(x-1*k,y+b*1.15)],fill=C(col),width=max(1,int(k)))
    return f
def fente(col):
    """Le Gardien des Quartz : une plaque fendue."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx-a*0.1; y=cy-hh(x)*0.75
        d.line([(x-k,y-k),(x+k,y+2*k)],fill=C(col))
    return f

# — D'après les planches du 16 décembre 2026 (docs/da/travail/2026-12-16-tribus/references) —
def ramure(membrane, branche):
    """L'archer du récif : une ramure de corail ivoire inclinée vers l'arrière, une membrane
    violette tendue entre les branches, les extrémités libres (planche « Archers du récif »)."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x1=cx+a*0.38; x0=cx-a*0.62
        haut=lambda x: cy-hh(x)
        d.polygon([(x1,haut(x1)+1),(x1-a*0.2,haut(x1)-5*k),(cx-a*0.2,haut(cx)-7*k),(x0+a*0.05,haut(x0)-7*k),(x0-a*0.12,haut(x0)-3*k),(x0,haut(x0)+1)],fill=C(membrane))
        for u in (0.3, 0.02, -0.28, -0.55):
            x=cx+a*u; y=haut(x)
            bout=(x-6*k, y-8.5*k)
            d.line([(x,y),bout],fill=C(branche))
            if k>0.6:
                mi=(x-2.5*k, y-4*k)
                d.line([mi,(mi[0]+1.5*k, mi[1]-2.5*k)],fill=C(branche))
    return f
def longues_nageoires(col):
    """La hachette-miroir : de longues nageoires translucides au-dessus et au-dessous."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        xd=cx+a*0.05; yd=cy-hh(xd)
        d.polygon([(xd+a*0.2,yd+1),(xd-a*0.3,yd-4.5*k),(xd-a*0.9,yd-3*k),(xd-a*0.55,yd+1)],fill=C(col))
        bas=getattr(hh,'bas',hh)
        xv=cx+a*0.1; yv=cy+bas(xv)
        d.polygon([(xv+a*0.15,yv-1),(xv-a*0.35,yv+2*k),(xv-a*0.9,yv+1*k),(xv-a*0.6,yv-2)],fill=C(col))
    return f
def pattes(col):
    """La salamandre de la Faille : un axolotl, quatre petites pattes sous le corps."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for u in (0.42, -0.25):
            x=cx+a*u; y=cy+hh(x)-1
            d.line([(x,y),(x-1.5*k,y+3.5*k)],fill=C(col),width=max(1,int(1.4*k)))
            d.line([(x-1.5*k,y+3.5*k),(x+0.5*k,y+4*k)],fill=C(col))
    return f
def grande_dorsale(col, nervure):
    """Le dormeur de boue : une grande dorsale qui court du milieu du dos jusqu'à la queue."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x1=cx+a*0.25; x0=cx-a*1.05
        d.polygon([(x1,cy-hh(x1)+1),(cx-a*0.2,cy-b-6*k),(cx-a*0.75,cy-b-7*k),(x0-2*k,cy-2*k),(x0,cy)],fill=C(col))
        for i in range(5):
            x=x1-a*0.25*(i+0.5)
            d.line([(x,cy-hh(x)),(x-2*k,cy-b-5*k+i*1.2*k)],fill=C(nervure))
    return f
def bec(col):
    """La chimère : un petit bec sous le grand œil."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx+a*0.96; y=cy+b*0.1
        d.polygon([(x-k,y-1.5*k),(x+2.5*k,y+1.5*k),(x-k,y+1.5*k)],fill=C(col))
    return f
def chevrons(col):
    """La lamproie pèlerine : des chevrons de lumière le long du flanc."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        pas=max(3,int(5*k))
        for x in range(int(cx-a*0.75), int(cx+a*0.45), pas):
            for t in (-1,0,1):
                xx=x+abs(t)*max(1,int(k)); yy=int(cy+t*max(1,int(k)))
                if 0<=xx<W and 0<=yy<H and px[xx,yy][3]: px[xx,yy]=C(col)
    return f
def perles(col, y_rel=0.0):
    """L'aveugle-qui-chante : la ligne latérale égrenée en perles."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        y=int(cy+b*y_rel); pas=max(2,int(2.5*k))
        for x in range(int(cx-a*0.75), int(cx+a*0.6), pas):
            if 0<=x<W and px[x,y][3]: px[x,y]=C(col)
    return f
def givre_du_dos(col, graine):
    """Le dormeur de la Fosse : le givre poudre le dos."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        rr=random.Random(graine)
        for x in range(int(cx-a*0.7), int(cx+a*0.6)):
            h_=hh(x+0.5)
            if h_<=1: continue
            for dy in range(0, 1+int(k>0.6)):
                y=int(cy-h_)+1+dy
                if 0<=y<H and px[x,y][3] and rr.random()<0.6: px[x,y]=C(col)
    return f

# — Les stades II à IV (planches de stades retenues : Noue, Gour, Aven, Fosse) —
def paillettes(col, n, graine, eclat=None):
    """Stade II : quelques points de magie dans l'eau autour du poisson, jamais sur lui."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        rr=random.Random(graine); reste=n
        for _ in range(n*20):
            x=rr.randint(0,W-1); y=rr.randint(0,H-1)
            if px[x,y][3]: continue
            if any(0<=x+dx<W and 0<=y+dy<H and px[x+dx,y+dy][3] for dx in (-1,0,1) for dy in (-1,0,1)): continue
            px[x,y]=C(col); reste-=1
            if eclat and k>1 and y+1<H and px[x,y+1][3]==0: px[x,y+1]=C(eclat)
            if reste<=0: break
    return f
def collier(col, ombre):
    """Stade III : la tresse dorée, un anneau derrière l'opercule."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=int(cx+a*0.3); h_=hh(x+0.5)
        for y in range(int(cy-h_), int(cy+h_)+1):
            for dx in range(max(1,int(k*1.5))):
                if 0<=x+dx<W and 0<=y<H and px[x+dx,y][3]: px[x+dx,y]=C(col if (y+dx)%2 else ombre)
    return f
def treillis(col):
    """Stade III de l'épinoche : le treillis d'herbes dorées tressé sur le corps."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        pas=max(3,int(4*k))
        for x in range(int(cx-a*0.55), int(cx+a*0.3)):
            h_=hh(x+0.5)
            for y in range(int(cy-h_)+1, int(cy+h_)):
                if px[x,y][3] and ((x+y)%pas==0 or (x-y)%pas==0): px[x,y]=C(col)
    return f
def pendeloques(col, tip, n=2):
    """Stade IV : de petites pendeloques sous le ventre."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for i in range(n):
            x=int(cx+a*(0.15-0.3*i)); y=int(cy+getattr(hh,'bas',hh)(x+0.5))
            for t in range(1, 2+int(k*2)):
                if 0<=x<W and 0<=y+t<H: px[x,y+t]=C(col)
            if 0<=x<W and 0<=y+2+int(k*2)<H: px[x,y+2+int(k*2)]=C(tip)
    return f
def fissures(col):
    """Les veines de magie qui craquellent le corps (le chabot au stade II, la cuirasse du Gardien)."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        rr=random.Random(5)
        for _ in range(3):
            x=cx+a*rr.uniform(-0.5,0.3); y=cy+b*rr.uniform(-0.4,0.3)
            pts=[(x,y)]
            for _ in range(3):
                x+=rr.choice((-1,1))*2*k; y+=rr.uniform(-1.5,1.5)*k; pts.append((x,y))
            for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
                for t in range(6):
                    xx=int(x0+(x1-x0)*t/5); yy=int(y0+(y1-y0)*t/5)
                    if 0<=xx<W and 0<=yy<H and px[xx,yy][3]: px[xx,yy]=C(col)
    return f
def cairn(col, col2):
    """Les chabots-gardiens au stade IV : des galets empilés sur le dos."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        x=cx-a*0.05; y=cy-hh(x)
        for i,(w,h) in enumerate(((3.2,1.6),(2.4,1.3),(1.5,1.1))):
            yy=y-1.4*k*i-h*k*0.6
            d.ellipse([x-w*k,yy-h*k,x+w*k,yy+h*k],fill=C(col if i%2==0 else col2))
    return f
def cristaux(col, col2, n=3):
    """Le torpillon au stade III-IV : des cristaux en losange le long du flanc."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for i in range(n):
            x=int(cx-a*0.5+i*a*0.8/max(1,n-1)); y=int(cy-b*0.15); r=max(1,int(k*1.6))
            for dy in range(-r,r+1):
                for dx in range(-(r-abs(dy)), r-abs(dy)+1):
                    if 0<=x+dx<W and 0<=y+dy<H and px[x+dx,y+dy][3]: px[x+dx,y+dy]=C(col2 if dx==0 and dy==0 else col)
    return f
def double_ligne(col):
    """Le Chant des aveugles au stade III : la ligne latérale ondule en deux traits."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        for decal in (-0.25, 0.25):
            for x in range(int(cx-a*0.75), int(cx+a*0.6)):
                y=int(cy+b*decal+math.sin(x/max(1.5,2*k))*k)
                if 0<=x<W and 0<=y<H and px[x,y][3]: px[x,y]=C(col)
    return f
def gravures(col):
    """Les dormeurs de la Fosse au stade III : des plaques gravées sur le dos."""
    def f(d,px,cx,cy,a,b,k,W,H,hh):
        pas=max(3,int(4*k))
        for i,x0 in enumerate(range(int(cx-a*0.5), int(cx+a*0.3), pas)):
            h_=hh(x0+0.5)
            for t in range(pas-1):
                for (x,y) in ((x0+t,int(cy-h_*0.7)),(x0,int(cy-h_*0.7)+t//2)):
                    if 0<=x<W and 0<=y<H and px[x,y][3]: px[x,y]=C(col)
    return f

ESPECES=[
 # Les planches du 16 décembre 2026 (docs/da/travail/2026-12-16-tribus/references/) donnent la
 # livrée commune de chaque peuple : ce que ses trois spécialisations partagent. Le poisson de
 # troupe la porte au stade I ; les parures des spécialisations viendront avec elles.
 # La Noue, la Sève — le vairon (stade I) : dos vert, liseré clair, ventre rouge, nageoires vertes.
 # La queue-feuille vient au stade III (Cultivateurs) ; le Coryphée la porte déjà.
 dict(nom='le vairon · le Chœur', seed=1, h=17, taper=0.5, cut=(0.32,0.6), joue='#FF5A4A', dos='#1E6A48', corps='#3FA070', ventre='#E8483A', reflet='#8AD8A8',
      fin='#5DB07E', acc='#B8E86A', acc2='#6FA83A', tailtype='fork', tail=12, tailh=6, dorsh=6, dorsx=-0.05, pect=3, eye=4.2, eyex=0.6, eyey=0.12,
      extra=[semis('#1E6A48', 10, 1, 0.55)],
      rep=dict(tailtype='leaf', tail=13)),
 # la loche : dorée, grosses taches brunes, barbillons ; la rune des devineresses.
 dict(nom='la loche · les Devineresses', seed=2, h=13, taper=0.7, cut=(0.35,0.66), dos='#8A5420', corps='#D89A40', ventre='#F0D9A0', reflet='#F0BC68', tache='#5A3418', spots=22,
      fin='#B8703A', tailtype='round', tail=7, tailh=5, dorsh=3, dorsx=-0.2, pect=2, eye=3.4, eyex=0.66, eyey=0.18, mouthy=0.35,
      extra=[barbillons('#C8A070','#F0D9A0')],
      # La Doyenne : la rune des devineresses et les barbillons qui luisent (stades III-IV).
      rep=dict(extra=[runes('#40E0A0'), barbillons('#C8A070','#40E0A0')])),
 # Le Gour, le Courant — l'épinoche : vert écaillé, ventre orangé, épines rouges, œil bleu.
 dict(nom="l'épinoche · la Garde", seed=3, h=18, taper=0.42, joue='#FF8A60', cut=(0.33,0.58), dos='#2F5A35', corps='#5A9048', ventre='#E8502A', reflet='#A8D88A', gorge=True,
      fin='#7AB040', tailtype='fork', tail=9, tailh=6, dorsh=3, dorsx=-0.45, pect=4, eye=4.0, eyex=0.6, eyey=0.12, iris='#2F7FE0',
      extra=[semis('#2F5A35', 10, 3, 0.5), epines('#E8E0C8','#FFFFFF')],
      # Le Capitaine de la Garde : les épines rougies (stade II).
      rep=dict(extra=[semis('#2F5A35', 10, 3, 0.5), epines('#D83A2A','#FF9A80')])),
 # le chabot : brun sable moucheté, grandes pectorales en éventail, lichen jaune.
 dict(nom='le chabot · les Gardiens', seed=4, h=21, taper=0.3, cut=(0.4,0.7), dos='#5A5850', corps='#8A8478', ventre='#C8C0A8', reflet='#A8A090', tache='#3A3830', spots=26,
      fin='#C8B48A', tailtype='round', tail=7, tailh=5, dorsh=4, dorsx=-0.25, pect=7, eye=3.8, eyex=0.6, eyey=0.3, mouthy=0.3, iris='#2F7FE0',
      # Le Vieux Gardien : le lichen jaune des Archivistes (stade III).
      rep=dict(extra=[lichen('#C8A040','#F0D070')])),
 # la lamproie : violette, chevrons de lumière, ventouse rose dentée de rouge.
 dict(nom='la lamproie · les Pèlerines', seed=5, h=10, taper=0.6, cut=(0.35,0.62), dos='#5A3F7A', corps='#9B6FC0', ventre='#D9C8F0', reflet='#C4A8E8', tache='#4A2E68', spots=12,
      fin='#7E60A8', tailtype='point', tail=8, tailh=4, dorsh=2, dorsx=-0.45, pect=0, eye=2.8, eyex=0.68, eyey=0.12, mouth='none', gill=0.3,
      extra=[ventouse('#8A2030','#F0A0A8')],
      # La Mère pèlerine : les signes de lumière sur le flanc (stade III).
      rep=dict(extra=[chevrons('#7FE0F0'), ventouse('#8A2030','#9FF0FF')])),
 # l'ombre : argent gris finement écaillé, nageoires lilas, la grande voile.
 dict(nom="l'ombre · les Hérauts", seed=6, h=16, taper=0.5, cut=(0.32,0.6), joue='#F0A0A0', dos='#5A5C70', corps='#9A9CAC', ventre='#D4D4DE', reflet='#C0C2D0', tache='#4A4C60', spots=14,
      fin='#A890D8', acc='#C060F0', acc2='#FFE070', sail=13, sailcols=['#8A50E0','#40D0C0','#F070C0'], tailtype='fork', tail=9, tailh=6, dorsx=0, pect=3, eye=4.0, eyex=0.6, eyey=0.12),
 # L'Aven, l'Éclat : violet électrique et blanc. Une tribu brille en éclair, jamais en continu
 # (Codex §2) — l'ornement est une couleur, la lumière viendra des événements.
 dict(nom='la néonelle · la Constellation', seed=7, h=11, taper=0.55, cut=(0.34,0.62), joue='#FF8AC8', dos='#1E1850', corps='#4A3AA8', ventre='#C8C4F0', reflet='#6A5AC8',
      fin='#8A70D8', tailtype='fork', tail=8, tailh=5, dorsh=3, dorsx=-0.15, pect=2, eye=4.4, eyex=0.62, eyey=0.12, echelle=0.8, iris='#40E8FF',
      extra=[ligne('#40E8FF','#C8FAFF')],
      # L'Étoile-mère : à peine plus grande, nageoires plus longues, le trait cyan dédoublé.
      rep=dict(echelle=0.85, tail=11, tailh=7, dorsh=5, pect=4, extra=[ligne('#40E8FF','#C8FAFF',double=True)])),
 # l'archer (planche « Archers du récif », version retenue pour le banc et la Sentinelle) : flancs
 # blanc-lilas barrés d'indigo, ramure de corail ivoire et membrane violette, œil violet, bouche relevée.
 dict(nom="l'archer · les Sentinelles", seed=8, h=20, taper=0.42, cut=(0.3,0.58), dos='#6A5CB0', corps='#C8C0EC', ventre='#F0ECFF', reflet='#E4E0FA',
      fin='#C890E0', tailtype='fork', tail=8, tailh=6, dorsh=0, dorsx=-0.4, pect=3, eye=4.4, eyex=0.62, eyey=0.25, iris='#6A2AB8', mouth='none',
      derriere=[ramure('#8A5AD8','#F4E4D8')], extra=[barres('#2E2660', 4), bouche_haute('#C8C0EC')],
      # La Sentinelle : une barre de plus, l'œil cerclé, la ramure plus ample.
      rep=dict(extra=[barres('#2E2660', 5), bouche_haute('#C8C0EC')], cercle='#FFFFFF', h=21)),
 # la hachette-miroir (Nacre ondoyante) : dos indigo, ventre-miroir nacré en lame, longues nageoires.
 dict(nom='la hachette · les Miroirs', seed=9, h=15, taper=0.3, cut=(0.3,0.42), dos='#3A2E80', corps='#8A7AC8', ventre='#F4E8F8', reflet='#FFFFFF',
      fin='#C8A8F0', tailtype='fork', tail=7, tailh=5, dorsh=0, dorsx=-0.35, pect=6, eye=4.6, eyex=0.62, eyey=0.35, mouthy=-0.3, bas=2.3, bas_u=0.25, iris='#3A70D0',
      sans_pectorale=True, derriere=[longues_nageoires('#C8A8F0')], extra=[carene('#F0A0D0')],
      # Le Miroir ancien : le miroir terni par endroits, comme un vieux tain.
      rep=dict(dessus=[semis('#B0A8C8', 14, 9, 0.5)])),
 # le torpillon : prune sombre, longue anale ondulante, l'éclair blanc sur le flanc.
 dict(nom='le torpillon · les Foudroyés', seed=10, h=12, taper=0.75, cut=(0.36,0.68), dos='#1E1430', corps='#4A2E6A', ventre='#8A70A8', reflet='#6A5088', tache='#2A1C40', spots=6,
      fin='#A080D8', tailtype='point', tail=6, tailh=4, dorsh=1, dorsx=-0.5, pect=0, eye=2.8, eyex=0.7, eyey=0.15, gill=0.35, allonge=1.15, iris='#40B8E8',
      derriere=[anale('#A080D8')], extra=[eclairs('#8A60C0','#C080FF')],
      # Le Grand Foudroyé : une cicatrice blanche en zigzag (un ornement, pas une lumière).
      rep=dict(dessus=[cicatrice('#F4F0FF')])),
 # La Fosse, le Gel — le givrin : un corps de verre bleu, l'arête et les côtes blanches.
 dict(nom='le givrin · les Tailleurs', seed=11, h=13, taper=0.5, cut=(0.3,0.6), dos='#1E3A78', corps='#3A5AA0', ventre='#6A8AC8', reflet='#8AAAE0',
      fin='#5A7AC0', tailtype='fork', tail=8, tailh=5, dorsh=3, dorsx=-0.2, pect=2, eye=4.0, eyex=0.62, eyey=0.12, iris='#1E2A50',
      extra=[aretes('#F0F8FF'), givre('#E8F4FF',6)],
      # Le Maître tailleur : une dorsale en lame de givre.
      rep=dict(lame='#E8F4FF', dorsh=9)),
 # l'aveugle-qui-chante : rose, sans yeux, la ligne latérale égrenée de perles.
 dict(nom="l'aveugle-qui-chante · le Chant", seed=12, h=13, taper=0.55, cut=(0.34,0.64), dos='#C86A98', corps='#E890B8', ventre='#F4C0D8', reflet='#F8D0E4',
      fin='#F0A0C8', tailtype='round', tail=7, tailh=5, dorsh=3, dorsx=-0.3, pect=4, eye=3.0, eyex=0.66, eyey=0.12, sans_oeil=True,
      extra=[ligne('#F4F0FF', y_rel=0.0)],
      # Le Premier Chanteur : la gorge plus large, la ligne en perles, le chant.
      rep=dict(bas=1.45, bas_u=0.55, extra=[perles('#F4F0FF'), ondes('#F4C0E0')])),
 # le silure : bleu nuit, regard assoupi, givre sur le dos, longs barbillons pâles.
 dict(nom='le silure · les Dormeurs', seed=13, h=17, taper=0.55, cut=(0.4,0.7), dos='#1E2450', corps='#3A4290', ventre='#6A74B8', reflet='#5058A8', tache='#161C40', spots=16,
      fin='#4A54A0', tailtype='round', tail=7, tailh=5, dorsh=2, dorsx=-0.35, pect=4, eye=2.6, eyex=0.74, eyey=0.25, mouthy=0.3, allonge=0.92, endormi=True,
      extra=[barbillons('#C8D4F0','#FFFFFF'), racines('#C8D4F0')],
      # L'Ancêtre : couvert de givre fin.
      rep=dict(extra=[givre_du_dos('#E8F4FF', 13), barbillons('#C8D4F0','#FFFFFF'), racines('#C8D4F0')], dessus=[semis('#E8F4FF', 22, 13)])),
 # l'esturgeon de quartz : bleu-violet, rostre en éperon, rang d'écussons cyan.
 dict(nom="l'esturgeon · les Quartz", seed=14, h=12, taper=0.55, cut=(0.36,0.64), dos='#2E3270', corps='#5A62A8', ventre='#A8B0E0', reflet='#7A82C0',
      fin='#6A70B8', tailtype='fork', tail=9, tailh=6, dorsh=3, dorsx=-0.5, pect=3, eye=2.8, eyex=0.62, eyey=0.15, mouth='none', allonge=0.95,
      derriere=[museau('#7A82C0')], extra=[ecussons('#E8E0D0')],
      # Le Gardien : les plaques de quartz et leur fissure bleue.
      rep=dict(extra=[ecussons('#40E8FF')], dessus=[fente('#161A40')])),
 # La Faille, la Braise — les Braises vives (stade I) : orangé, ventre soufre, nageoires orange.
 dict(nom='le cyprin · les Braises', seed=15, h=15, taper=0.5, cut=(0.3,0.6), joue='#FFE070', dos='#D85A10', corps='#FF7A1A', ventre='#FFC030', reflet='#FFA040',
      fin='#FF8A20', tailtype='fork', tail=8, tailh=5, dorsh=4, dorsx=-0.2, pect=3, eye=4.0, eyex=0.62, eyey=0.12, echelle=0.75,
      # L'Étincelle : le bord des nageoires blanc chaud.
      rep=dict(fin='#FFE8C8')),
 # les salamandres : des axolotls roses, branchies de corail en panache, quatre pattes.
 dict(nom='la salamandre · les Salamandres', seed=16, h=13, taper=0.6, cut=(0.34,0.64), joue='#FF6A60', dos='#C05A58', corps='#E8807A', ventre='#F8B8A8', reflet='#F0A098',
      fin='#D86A60', tailtype='point', tail=10, tailh=5, dorsh=2, dorsx=-0.4, pect=0, eye=3.4, eyex=0.66, eyey=0.15,
      derriere=[pattes('#D86A60')], extra=[branchies('#F09A90','#F8C0B8')],
      # La Mère : plus grande, les branchies sombres au repos.
      rep=dict(echelle=1.05, extra=[branchies('#6A2A20','#A84A3A')])),
 # les dormeurs de boue : longs, brun d'argile, grande dorsale, regard assoupi, fils dorés.
 dict(nom='le dormeur · les Scellés', seed=17, h=11, taper=0.75, cut=(0.36,0.66), dos='#5A2A1A', corps='#A8603A', ventre='#C88A5A', reflet='#B87048', tache='#4A2414', spots=8,
      fin='#9A3A22', tailtype='point', tail=8, tailh=4, dorsh=0, dorsx=-0.5, pect=0, eye=2.6, eyex=0.7, eyey=0.12, allonge=1.1, endormi=True,
      derriere=[grande_dorsale('#9A3A22','#C8603A')], extra=[filaments('#E8A040')],
      # Le Scellé : des éclats de croûte collés au flanc.
      rep=dict(dessus=[semis('#3A2814', 10, 17, 0.5), semis('#C8A880', 6, 71, 0.5)])),
 # les dragonnets : cuirasse de losanges, crête de pinnules orangées, cœurs dorés.
 dict(nom='le bichir · les Dragonnets', seed=18, h=12, taper=0.7, cut=(0.34,0.66), dos='#5A2A18', corps='#8A4A2A', ventre='#D8A878', reflet='#A8603A', tache='#3A1A10', spots=0,
      fin='#C8602A', tailtype='round', tail=7, tailh=5, dorsh=1, dorsx=-0.5, pect=4, eye=3.2, eyex=0.66, eyey=0.12, endormi=True,
      extra=[armure('#5A2A18'), crete('#C8602A','#FF8A30')],
      # Le Vieux Dragon : la crête ébréchée.
      rep=dict(extra=[armure('#5A2A18'), semis('#FFB040', 8, 18, 0.6), crete('#FF8A30','#FFE070', ebrechee=True)])),
 # La Saumure, le Sel : nacre, vert-de-gris, noir — la myxine : rose nacré, irisée, moustaches.
 dict(nom='la myxine · les Scelleuses', seed=19, h=8, taper=0.85, cut=(0.36,0.66), dos='#C8A0B8', corps='#E8C8D8', ventre='#F4E4EC', reflet='#C8F0E8',
      fin='#D8B8C8', tailtype='point', tail=4, tailh=3, dorsh=0, dorsx=-0.5, pect=0, eye=2.2, eyex=0.74, eyey=0.12, mouth='none', allonge=1.15,
      extra=[barbillons('#C8A0B8','#F4E4EC',0.5)],
      # La Plus-Ancienne : la peau couverte de cristaux de sel.
      rep=dict(dessus=[semis('#FFFFFF', 20, 19, 0.8)])),
 # la chimère : translucide vert d'eau, grand œil d'argent, bec, queue en fouet.
 dict(nom='la chimère · les Chimères', seed=20, h=15, taper=0.25, cut=(0.3,0.6), dos='#3E7A80', corps='#7AB8B8', ventre='#B8E0DC', reflet='#A8D8D4',
      fin='#8AC8C8', tailtype='fouet', tail=11, tailh=3, dorsh=6, dorsx=-0.1, pect=6, eye=5.6, eyex=0.6, eyey=0.15, iris='#C8D0D8', mouth='none',
      extra=[bec('#D8E8E4')],
      # L'Œil d'argent : un œil plus clair que l'autre (celui qu'on voit).
      rep=dict(iris='#F4F8FF')),
 # les gardiens de la mer close : cœlacanthes bleu-vert sombre, perles blanches, nageoires lobées.
 dict(nom='le cœlacanthe · les Gardiens', seed=21, h=19, taper=0.5, cut=(0.36,0.66), dos='#1E3440', corps='#2E4E5E', ventre='#56707E', reflet='#46687A', tache='#E8E0D0', spots=14,
      fin='#3E6A70', tailtype='trilobe', tail=8, tailh=6, dorsh=4, dorsx=-0.3, pect=0, eye=3.6, eyex=0.66, eyey=0.15, iris='#7F9C90', endormi=True,
      derriere=[lobees('#2E4E5E','#4E8088')],
      # Le Premier Gardien : le plus sombre de tous.
      rep=dict(dos='#141C24', corps='#24323E', ventre='#3E5262', reflet='#34485A', derriere=[lobees('#24323E','#34485A')])),
]


# Les stades II · Éveillé, III · Organisé, IV · Civilisé de la troupe (LISEZMOI du 16 décembre,
# option D), d'après les planches de stades retenues de la Noue, du Gour, de l'Aven et de la Fosse.
# Chaque stade ajoute aux traits du précédent (« plus_* » s'ajoute aux listes, le reste remplace).
# La Faille et la Saumure, les Archers et les Hachettes n'ont pas de planche de stades retenue :
# ils gardent leur dessin du stade I.
OR='#F0C040'; OR_SOMBRE='#A87820'
STADES={
 'vairon': [dict(fin='#8AD8A0', plus_dessus=[paillettes('#F0E080', 3, 1)]),
            dict(tailtype='leaf', tail=12, plus_extra=[collier(OR, OR_SOMBRE)]),
            dict(plus_dessus=[paillettes(OR, 5, 11, '#FFF0A0')])],
 'loche':  [dict(extra=[barbillons('#C8A070','#40E0A0')]),
            dict(plus_extra=[runes('#40E0A0'), collier(OR, OR_SOMBRE)]),
            dict(plus_dessus=[semis('#6A4420', 8, 22, 0.55), semis('#40E0A0', 2, 23, 0.4)])],
 'epinoche': [dict(extra=[semis('#2F5A35', 10, 3, 0.5), epines('#D83A2A','#FFFFFF')], plus_dessus=[paillettes('#7FE0F0', 3, 3)]),
              dict(plus_extra=[treillis(OR)]),
              dict(plus_dessus=[pendeloques(OR, '#D83A2A')])],
 'chabot': [dict(plus_extra=[fissures('#7FE0F0')], plus_dessus=[paillettes('#7FE0F0', 3, 4)]),
            dict(plus_extra=[lichen('#C8A040','#F0D070'), semis('#6A6860', 8, 44, 0.5)]),
            dict(plus_derriere=[cairn('#8A8A84','#B8B4A8')])],
 'lamproie': [dict(extra=[ventouse('#8A2030','#9FF0FF')], plus_dessus=[paillettes('#7FE0F0', 3, 5)]),
              dict(plus_extra=[chevrons('#7FE0F0'), collier(OR, OR_SOMBRE)]),
              dict(plus_dessus=[pendeloques(OR, '#9FF0FF', 3)])],
 'ombre': [dict(sailcols=['#8A50E0','#40D0C0','#C8A8F0'], plus_dessus=[paillettes('#7FE0F0', 3, 6)]),
           dict(sailcols=[OR,'#40D0C0',OR], acc2=OR),
           dict(plus_dessus=[pendeloques(OR, '#9FF0FF', 1), paillettes('#40D0C0', 4, 16)])],
 'neonelle': [dict(fin='#40C8F0', plus_dessus=[paillettes('#40E8FF', 3, 7)]),
              dict(tail=10, tailh=6, dorsh=5, pect=4, fin='#5A48C8', plus_extra=[semis('#F4F0FF', 3, 7, 0.4)]),
              dict(extra=[ligne('#40E8FF','#C8FAFF',double=True)], plus_dessus=[paillettes('#F4F0FF', 5, 17)])],
 'torpillon': [dict(extra=[eclairs('#E8D8FF','#FFFFFF')], plus_dessus=[paillettes('#9FF0FF', 3, 10)]),
               dict(extra=[cristaux('#A070E0','#E8D8FF')]),
               dict(extra=[cristaux('#A070E0','#E8D8FF', 4), eclairs('#E8D8FF','#FFFFFF')], plus_dessus=[paillettes('#C080FF', 3, 20)])],
 'givrin': [dict(fin='#9AC8F0', plus_dessus=[paillettes('#E8F4FF', 3, 11)]),
            dict(lame='#9AD8FF', dorsh=6),
            dict(lame='#E8F4FF', dorsh=8, plus_extra=[semis('#E8F4FF', 4, 31, 0.3)])],
 'aveugle': [dict(extra=[perles('#F4F0FF')]),
             dict(extra=[double_ligne('#F4F0FF')], pect=6, tail=9, tailh=6, dorsh=4),
             dict(plus_extra=[ondes('#F4C0E0')], bas=1.3, bas_u=0.55)],
 'silure': [dict(plus_extra=[givre_du_dos('#E8F4FF', 13)]),
            dict(plus_extra=[gravures('#8A94D8')]),
            dict(plus_extra=[semis('#E8F4FF', 10, 33, 0.6)])],
 'esturgeon': [dict(extra=[ecussons('#C8D8F0')]),
               dict(extra=[ecussons('#E8F0FF'), semis('#A8B8E8', 8, 14, 0.6)]),
               dict(plus_dessus=[fente('#40E8FF')])],
}


def au_stade(id_, sp, stade):
    """Le dessin de la troupe au stade `stade` (0 = I · Sauvage) : les ajouts de chaque stade
    franchi, dans l'ordre. Rien si la tribu n'a pas de stades dessinés."""
    sp = dict(sp)
    for o in STADES.get(id_, [])[:stade]:
        for cle, v in o.items():
            if cle.startswith('plus_'):
                cle = cle[5:]; sp[cle] = list(sp.get(cle, [])) + list(v)
            else:
                sp[cle] = v
    return sp


def battre(im, decalage):
    """La queue (le tiers arrière) monte ou descend d'un pixel ; le reste ne bouge pas."""
    if decalage == 0: return im.copy()
    px = im.load()
    pleins = [x for x in range(im.width) for y in range(im.height) if px[x, y][3]]
    gauche, droite = min(pleins), max(pleins)
    queue = gauche + round((droite - gauche) * 0.3)
    out = im.copy(); po = out.load()
    for x in range(queue):
        for y in range(im.height): po[x, y] = (0, 0, 0, 0)
        for y in range(im.height):
            sy = y + decalage
            if 0 <= sy < im.height and px[x, sy][3]: po[x, y] = px[x, sy]
    return out


def dessiner(sp, L):
    """Le poisson à sa taille propre (« echelle » : la néonelle et le cyprin sont minuscules),
    recentré dans la toile de la longueur commune, pour que le cadre commun l'accueille."""
    e=sp.get('echelle',1)
    if e==1: return poisson(sp, L)
    W=int(L*1.45)+6; H=int(L*0.95)+6
    fond=Image.new('RGBA', (W,H), (0,0,0,0))
    im=poisson(sp, round(L*e))
    fond.paste(im, (round(W*0.55-im.width*0.55), round(H*0.55-im.height*0.55)), im)
    return fond


def representant(sp):
    """Les quatre images du représentant : la queue au milieu, haute, au milieu, basse — comme le
    héros ; le voile de l'ombre change de couleur à mi-course. Le représentant porte ce qui le
    distingue des siens (« rep », fiches validées le 2026-12-10)."""
    sp = dict(sp, **sp.get("rep", {}))
    a = dessiner(sp, LONGUEUR_DE_REPRESENTANT)
    b = a
    if sp.get("sail"):
        autre = dict(sp); autre["acc"] = "#40D0C0"
        b = dessiner(autre, LONGUEUR_DE_REPRESENTANT)
    return [battre(a, 0), battre(a, -1), battre(b, 0), battre(b, 1)]


def boite_de(toutes):
    boites = [im.getbbox() for ims in toutes.values() for im in ims]
    return (min(b[0] for b in boites) - 1, min(b[1] for b in boites) - 1,
            max(b[2] for b in boites) + 1, max(b[3] for b in boites) + 1)


def rogner(toutes, dossier, boite=None):
    """Écrit chaque image dans le cadre commun (plus un pixel transparent de chaque côté) ;
    rend le cadre et les couleurs employées. Les stades sont rognés à la boîte du stade I : un
    ornement qui déborde est coupé, le cadre de la troupe ne bouge pas."""
    boite = boite or boite_de(toutes)
    os.makedirs(dossier, exist_ok=True)
    couleurs = set()
    for i, ims in toutes.items():
        for n, im in enumerate(ims):
            c = im.crop(boite)
            for p in c.getdata():
                if p[3]: couleurs.add("0x%02X%02X%02X" % p[:3])
            c.save(os.path.join(dossier, f"{i}-i{n}.png"))
    return [boite[2] - boite[0], boite[3] - boite[1]], couleurs


def images(sp):
    """Les deux images de nage : la queue haute, la queue basse ; le voile de l'ombre change de
    couleur d'une image à l'autre (RegistreDArt : #C060F0 puis #40D0C0)."""
    a = dessiner(sp, LONGUEUR_DE_TROUPE)
    if sp.get("sail"):
        autre = dict(sp); autre["acc"] = "#40D0C0"
        b = dessiner(autre, LONGUEUR_DE_TROUPE)
    else:
        b = a
    return [battre(a, -1), battre(b, 1)]


def main():
    voir = sys.argv[sys.argv.index("--voir") + 1] if "--voir" in sys.argv else None
    troupe = {i: images(sp) for i, sp in zip(IDS, ESPECES)}
    cadre, couleurs = rogner(troupe, ART)
    stades = {f"{i}-s{n}": images(au_stade(i, sp, n)) for i, sp in zip(IDS, ESPECES) if i in STADES for n in (1, 2, 3)}
    _, couleurs_s = rogner(stades, os.path.join(ART, "stades"), boite_de(troupe))
    couleurs |= couleurs_s
    dossier = os.path.join(ART, "representants")
    cadre_r, couleurs_r = rogner({i: representant(sp) for i, sp in zip(IDS, ESPECES)}, dossier)
    print(json.dumps({"cadre": cadre, "representant": cadre_r, "palette": sorted(couleurs | couleurs_r)}))
    if voir:
        os.makedirs(voir, exist_ok=True)
        E = 5
        out = Image.new("RGB", (len(IDS) * (cadre_r[0] * E + 16) + 16, cadre_r[1] * E + cadre[1] * E + 48), (40, 110, 100))
        for k, i in enumerate(IDS):
            x = 16 + k * (cadre_r[0] * E + 16)
            im = Image.open(os.path.join(dossier, f"{i}-i0.png"))
            gr = im.resize((im.width * E, im.height * E), Image.NEAREST); out.paste(gr, (x, 16), gr)
            im = Image.open(os.path.join(ART, f"{i}-i0.png"))
            gr = im.resize((im.width * E, im.height * E), Image.NEAREST); out.paste(gr, (x, 32 + cadre_r[1] * E), gr)
        out.save(os.path.join(voir, "especes.png"))
        # Les stades : une ligne par tribu qui en a, de I à IV, à l'échelle 6.
        E = 6; lignes = [i for i in IDS if i in STADES]
        out = Image.new("RGB", (4 * (cadre[0] * E + 16) + 16, len(lignes) * (cadre[1] * E + 8) + 8), (40, 110, 100))
        for r, i in enumerate(lignes):
            for n in range(4):
                f = os.path.join(ART, f"{i}-i0.png") if n == 0 else os.path.join(ART, "stades", f"{i}-s{n}-i0.png")
                im = Image.open(f); gr = im.resize((im.width * E, im.height * E), Image.NEAREST)
                out.paste(gr, (16 + n * (cadre[0] * E + 16), 8 + r * (cadre[1] * E + 8)), gr)
        out.save(os.path.join(voir, "stades.png"))


main()
