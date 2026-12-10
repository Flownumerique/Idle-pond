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
        d.polygon([(x0+2,cy-1),(x0-tl,cy-th),(x0-tl*0.55,cy),(x0-tl,cy+th),(x0+2,cy+1)],fill=C(sp['fin']))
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
        for i,(ex,ey) in enumerate(((-3,-5),(-1,-6),(1,-5))):
            d.line([(x,cy-b*0.6),(x+ex*k,cy-b*0.6+ey*k)],fill=C(col))
            tx,ty=int(x+ex*k),int(cy-b*0.6+ey*k)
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

ESPECES=[
 dict(nom='le vairon · le Chœur', seed=1, h=17, taper=0.5, cut=(0.32,0.6), joue='#FF8AA0', dos='#2E7D5B', corps='#7FC8A0', ventre='#E8483A', reflet='#B9F0CF',
      fin='#5DB07E', acc='#B8E86A', acc2='#6FA83A', tailtype='leaf', tail=13, tailh=6, dorsh=6, dorsx=-0.05, pect=3, eye=4.2, eyex=0.6, eyey=0.12,
      extra=[]),
 dict(nom='la loche · les Devineresses', seed=2, h=13, taper=0.7, cut=(0.35,0.66), dos='#6E4A22', corps='#C08A3E', ventre='#F0D9A0', reflet='#E2B470', tache='#7A5020', spots=14,
      fin='#A8783A', tailtype='round', tail=7, tailh=5, dorsh=3, dorsx=-0.2, pect=2, eye=3.4, eyex=0.66, eyey=0.18, mouthy=0.35,
      extra=[runes('#4FE0D0'), barbillons('#5A3A18','#FFFFFF')]),
 dict(nom="l'épinoche · la Garde", seed=3, h=18, taper=0.42, joue='#FF8AA0', cut=(0.33,0.58), dos='#2F5A35', corps='#6FA05A', ventre='#D8283A', reflet='#A8D88A', gorge=True,
      fin='#5A8A48', tailtype='fork', tail=9, tailh=6, dorsh=3, dorsx=-0.45, pect=4, eye=4.0, eyex=0.6, eyey=0.12, iris='#2F7FE0',
      extra=[epines('#FF8FA0','#FFE4EA')]),
 dict(nom='le chabot · les Gardiens', seed=4, h=21, taper=0.3, cut=(0.4,0.7), dos='#4B545C', corps='#7C8790', ventre='#C9CFC9', reflet='#A4AFB8', tache='#3A4148', spots=26,
      fin='#69747C', tailtype='round', tail=7, tailh=5, dorsh=4, dorsx=-0.25, pect=7, eye=3.8, eyex=0.6, eyey=0.3, mouthy=0.3,
      extra=[lichen('#C8A040','#F0D070')]),
 dict(nom='la lamproie · les Pèlerines', seed=5, h=10, taper=0.6, cut=(0.35,0.62), dos='#5A3F7A', corps='#9B7FC0', ventre='#D9C8F0', reflet='#C4A8E8',
      fin='#7E60A8', tailtype='point', tail=8, tailh=4, dorsh=2, dorsx=-0.45, pect=0, eye=2.8, eyex=0.68, eyey=0.12, mouth='none', gill=0.3,
      extra=[ventouse('#2A1A40','#9FF0FF')]),
 dict(nom="l'ombre · les Hérauts", seed=6, h=16, taper=0.5, cut=(0.32,0.6), joue='#F0A0D0', dos='#4A5A8A', corps='#A8B8D8', ventre='#E8EEF8', reflet='#D4E0F4', tache='#3A4870', spots=8,
      fin='#7888B0', acc='#C060F0', acc2='#FFE070', sail=13, sailcols=['#8A50E0','#40D0C0','#F070C0'], tailtype='fork', tail=9, tailh=6, dorsx=0, pect=3, eye=4.0, eyex=0.6, eyey=0.12),
 # L'Aven, l'Éclat : violet électrique et blanc. Une tribu brille en éclair, jamais en continu
 # (Codex §2) — l'ornement est une couleur, la lumière viendra des événements. Silhouettes des
 # fiches validées le 2026-12-10 (docs/etudes/2026-12-10-fiches-tribus-aven.md).
 dict(nom='la néonelle · la Constellation', seed=7, h=11, taper=0.55, cut=(0.34,0.62), joue='#FF8AC8', dos='#1E1850', corps='#3A3090', ventre='#C8C4F0', reflet='#5A50B8',
      fin='#6A60C8', tailtype='fork', tail=8, tailh=5, dorsh=3, dorsx=-0.15, pect=2, eye=4.4, eyex=0.62, eyey=0.12, echelle=0.8,
      extra=[ligne('#40E8FF','#C8FAFF')],
      # L'Étoile-mère : à peine plus grande, nageoires plus longues, le trait cyan dédoublé.
      rep=dict(echelle=0.85, tail=11, tailh=7, dorsh=5, pect=4, extra=[ligne('#40E8FF','#C8FAFF',double=True)])),
 dict(nom="l'archer · les Sentinelles", seed=8, h=22, taper=0.42, cut=(0.3,0.58), dos='#4A3E80', corps='#C8C0EC', ventre='#F6F4FF', reflet='#E4E0FA',
      fin='#8A7CC8', tailtype='fork', tail=8, tailh=6, dorsh=5, dorsx=-0.4, pect=3, eye=4.8, eyex=0.62, eyey=0.3, iris='#C080FF', mouth='none',
      extra=[barres('#2E2650', 4), bouche_haute('#C8C0EC')],
      # La Sentinelle : une barre de plus, l'œil cerclé de blanc.
      rep=dict(extra=[barres('#2E2650', 5), bouche_haute('#C8C0EC')], cercle='#FFFFFF')),
 dict(nom='la hachette · les Miroirs', seed=9, h=15, taper=0.3, cut=(0.3,0.42), dos='#3A3470', corps='#A8A8D8', ventre='#F4F4FF', reflet='#FFFFFF',
      fin='#C8C8F0', tailtype='fork', tail=7, tailh=5, dorsh=3, dorsx=-0.35, pect=6, eye=4.6, eyex=0.62, eyey=0.35, mouthy=-0.3, bas=2.3, bas_u=0.25,
      sans_pectorale=True, extra=[carene('#C080FF')],
      # Le Miroir ancien : le miroir terni par endroits, comme un vieux tain.
      rep=dict(dessus=[semis('#B0A8C8', 14, 9, 0.5)])),
 dict(nom='le torpillon · les Foudroyés', seed=10, h=12, taper=0.75, cut=(0.36,0.68), dos='#1E1430', corps='#4A3460', ventre='#8A70A8', reflet='#6A5088', tache='#2A1C40', spots=6,
      fin='#6A5090', tailtype='point', tail=6, tailh=4, dorsh=1, dorsx=-0.5, pect=0, eye=2.8, eyex=0.7, eyey=0.15, gill=0.35, allonge=1.15,
      derriere=[anale('#8060B0')], extra=[eclairs('#C080FF','#FFFFFF')],
      # Le Grand Foudroyé : une cicatrice blanche en zigzag (un ornement, pas une lumière).
      rep=dict(dessus=[cicatrice('#F4F0FF')])),
 # La Fosse, le Gel : bleu glacier et argent (fiches validées le 2026-12-10).
 dict(nom='le givrin · les Tailleurs', seed=11, h=13, taper=0.5, cut=(0.3,0.6), dos='#8AB8D0', corps='#CDEBF7', ventre='#EAF8FF', reflet='#FFFFFF',
      fin='#B0DCEC', tailtype='fork', tail=8, tailh=5, dorsh=3, dorsx=-0.2, pect=2, eye=4.0, eyex=0.62, eyey=0.12, iris='#5A8AA8',
      extra=[aretes('#9CC8DC'), givre('#E8F4FF',6)],
      # Le Maître tailleur : une dorsale en lame de givre.
      rep=dict(lame='#F0FAFF', dorsh=9)),
 dict(nom="l'aveugle-qui-chante · le Chant", seed=12, h=13, taper=0.55, cut=(0.34,0.64), dos='#C8A0A8', corps='#F0D4D8', ventre='#FAECEE', reflet='#FFF4F6',
      fin='#E0C0C8', tailtype='round', tail=7, tailh=5, dorsh=2, dorsx=-0.3, pect=2, eye=3.0, eyex=0.66, eyey=0.12, sans_oeil=True,
      extra=[ligne('#D8E8F0', y_rel=0.0), ondes('#BFF0FF')],
      # Le Premier Chanteur : la gorge plus large.
      rep=dict(bas=1.45, bas_u=0.55)),
 dict(nom='le silure · les Dormeurs', seed=13, h=17, taper=0.55, cut=(0.4,0.7), dos='#2E3A48', corps='#56687A', ventre='#C8D4DC', reflet='#7A8CA0', tache='#22303C', spots=10,
      fin='#46586A', tailtype='round', tail=7, tailh=5, dorsh=1, dorsx=-0.35, pect=4, eye=2.2, eyex=0.74, eyey=0.25, mouthy=0.3, allonge=0.92,
      extra=[barbillons('#2E3A48','#BFF0FF'), racines('#2E3A48')],
      # L'Ancêtre : couvert de givre fin.
      rep=dict(dessus=[semis('#E8F4FF', 22, 13)])),
 dict(nom="l'esturgeon · les Quartz", seed=14, h=12, taper=0.55, cut=(0.36,0.64), dos='#46607A', corps='#8FA8C0', ventre='#E0EAF2', reflet='#B8CCDC',
      fin='#6E88A0', tailtype='fork', tail=9, tailh=6, dorsh=3, dorsx=-0.5, pect=3, eye=2.8, eyex=0.62, eyey=0.15, mouth='none', allonge=0.95,
      derriere=[museau('#8FA8C0')], extra=[ecussons('#BFEFFF')],
      # Le Gardien : une plaque fendue.
      rep=dict(dessus=[fente('#26343E')])),
 # La Faille, la Braise : rouge sang, orange, soufre.
 dict(nom='le cyprin · les Braises', seed=15, h=15, taper=0.5, cut=(0.3,0.6), joue='#FFE070', dos='#C8402A', corps='#FF8A30', ventre='#FFE070', reflet='#FFC060',
      fin='#FF6A20', tailtype='fork', tail=8, tailh=5, dorsh=4, dorsx=-0.2, pect=3, eye=4.2, eyex=0.62, eyey=0.12, echelle=0.75,
      # L'Étincelle : le bord des nageoires blanc chaud.
      rep=dict(fin='#FFE8C8')),
 dict(nom='la salamandre · les Salamandres', seed=16, h=12, taper=0.6, cut=(0.34,0.64), joue='#FF8A80', dos='#B03A30', corps='#E87868', ventre='#F8C0B0', reflet='#F0A090',
      fin='#C86A58', tailtype='point', tail=10, tailh=4, dorsh=2, dorsx=-0.4, pect=3, eye=3.4, eyex=0.66, eyey=0.15,
      extra=[branchies('#FF6A20','#FFC040')],
      # La Mère : plus grande, les branchies sombres au repos.
      rep=dict(echelle=1.05, extra=[branchies('#6A2A20','#A84A3A')])),
 dict(nom='le dormeur · les Scellés', seed=17, h=10, taper=0.75, cut=(0.36,0.66), dos='#4A3E34', corps='#7A6A5A', ventre='#B8A890', reflet='#9A8A72', tache='#3A2814', spots=10,
      fin='#6A5C4C', tailtype='point', tail=8, tailh=4, dorsh=1, dorsx=-0.5, pect=0, eye=2.6, eyex=0.7, eyey=0.12, allonge=1.1,
      extra=[filaments('#8A7A66')],
      # Le Scellé : des éclats de croûte collés au flanc.
      rep=dict(dessus=[semis('#3A2814', 10, 17, 0.5), semis('#C8A880', 6, 71, 0.5)])),
 dict(nom='le bichir · les Dragonnets', seed=18, h=12, taper=0.7, cut=(0.34,0.66), dos='#5A2A18', corps='#8A4A2A', ventre='#D8A878', reflet='#A8603A', tache='#3A1A10', spots=0,
      fin='#6A3A20', tailtype='round', tail=7, tailh=5, dorsh=1, dorsx=-0.5, pect=4, eye=3.2, eyex=0.66, eyey=0.12,
      extra=[armure('#5A2A18'), crete('#FF8A30','#FFE070')],
      # Le Vieux Dragon : la crête ébréchée.
      rep=dict(extra=[armure('#5A2A18'), crete('#FF8A30','#FFE070', ebrechee=True)])),
 # La Saumure, le Sel : nacre, vert-de-gris, noir.
 dict(nom='la myxine · les Scelleuses', seed=19, h=8, taper=0.85, cut=(0.36,0.66), dos='#A89894', corps='#E0D4D0', ventre='#F4ECE8', reflet='#F0E8E4',
      fin='#C8BCB8', tailtype='point', tail=4, tailh=3, dorsh=0, dorsx=-0.5, pect=0, eye=2.2, eyex=0.74, eyey=0.12, mouth='none', allonge=1.15,
      extra=[barbillons('#A89894','#F4ECE8',0.4)],
      # La Plus-Ancienne : la peau couverte de cristaux de sel.
      rep=dict(dessus=[semis('#FFFFFF', 20, 19, 0.8)])),
 dict(nom='la chimère · les Chimères', seed=20, h=15, taper=0.25, cut=(0.3,0.6), dos='#5E7874', corps='#A8C0B8', ventre='#D8E8E2', reflet='#C8DCD6',
      fin='#8CA4A0', tailtype='fouet', tail=11, tailh=3, dorsh=5, dorsx=-0.1, pect=5, eye=5.6, eyex=0.6, eyey=0.15, iris='#C8D0D8',
      # L'Œil d'argent : un œil plus clair que l'autre (celui qu'on voit).
      rep=dict(iris='#F4F8FF')),
 dict(nom='le cœlacanthe · les Gardiens', seed=21, h=19, taper=0.5, cut=(0.36,0.66), dos='#1E2A34', corps='#34485A', ventre='#56707E', reflet='#46607A', tache='#E8E0D0', spots=12,
      fin='#2A3A4A', tailtype='trilobe', tail=8, tailh=6, dorsh=4, dorsx=-0.3, pect=0, eye=3.8, eyex=0.66, eyey=0.15, iris='#7F9C90',
      derriere=[lobees('#34485A','#46607A')],
      # Le Premier Gardien : le plus sombre de tous.
      rep=dict(dos='#141C24', corps='#24323E', ventre='#3E5262', reflet='#34485A', derriere=[lobees('#24323E','#34485A')])),
]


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


def rogner(toutes, dossier):
    """Écrit chaque image dans le cadre commun (plus un pixel transparent de chaque côté) ;
    rend le cadre et les couleurs employées."""
    boites = [im.getbbox() for ims in toutes.values() for im in ims]
    boite = (min(b[0] for b in boites) - 1, min(b[1] for b in boites) - 1,
             max(b[2] for b in boites) + 1, max(b[3] for b in boites) + 1)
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
    cadre, couleurs = rogner({i: images(sp) for i, sp in zip(IDS, ESPECES)}, ART)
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


main()
