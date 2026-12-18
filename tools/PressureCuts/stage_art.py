"""Draw the club installation + animated ensemble. Original pixel geometry, no third-party art or fonts.
Python 3 + Pillow. The four signed rig recipes use transparent native-size panels; the main hall remains intact."""
from pathlib import Path
from math import sin, cos, pi
import hashlib, random
from PIL import Image, ImageDraw

ROOT=Path(__file__).resolve().parents[2]; RES=ROOT/'DJ/Assets/Resources'
SIGN={'З':('110','001','110','001','110'),'А':('010','101','111','101','101'),'Л':('011','101','101','101','101'),
'П':('111','101','101','101','101'),'Р':('110','101','110','100','100'),'О':('111','101','101','101','111'),
'Х':('101','101','010','101','101'),'Д':('0110','0110','0110','1111','1001'),
'С':('111','100','100','100','111'),'В':('110','101','110','101','110'),'Е':('111','100','110','100','111'),'Т':('111','010','010','010','010'),
'0':('111','101','101','101','111'),'1':('010','110','010','010','111'),'2':('110','001','010','100','111'),'3':('110','001','110','001','110'),
'4':('101','101','111','001','001'),'/':('001','001','010','100','100'),' ':('0','0','0','0','0')}
def letters(d,x,y,word,col):
    for ch in word:
        g=SIGN[ch]
        for j,row in enumerate(g):
            for i,b in enumerate(row):
                if b=='1': d.point((x+i,y+j),fill=col)
        x+=len(g[0])+1
    return x
def lerp(a,b,t):return tuple(round(x+(y-x)*t) for x,y in zip(a,b))
def panel(k):
    rng=random.Random(938+k); im=Image.new('RGBA',(480,90)); d=ImageDraw.Draw(im)
    acc=((119,218,170),(216,158,76),(208,100,66),(93,178,204))[k]
    edge=((87,89,123),(105,104,96),(115,94,83),(78,98,128))[k]
    hi=lerp(edge,(202,205,203),.28); dark=lerp(edge,(4,9,16),.75)
    def line(pts,col,width=1):d.line(pts,fill=col,width=width)
    def rect(b,col): d.rectangle(b,fill=col)
    def cable(x,y,end,n):
        pts=[(x,y),(x+n,y+3),(x+n*2,y+7),(x+n*3,y+8),(end,y+9),(end+4*n,y+8)]
        line(pts,(8,8,15,200),2);line(pts,(*edge,170))
    def speaker(x,floor,w,stack,angle):
        height=int(w*1.12)
        for level in range(stack):
            y=floor-(level+1)*height
            d.polygon([(x+3,y+1),(x+w-1,y),(x+w+2,y+2),(x+3,y+4)],fill=hi)
            d.polygon([(x+w-1,y),(x+w+4*angle,y+3),(x+w+4*angle,y+height),(x+w-1,y+height-1)],fill=dark)
            rect((x,y+2,x+w,y+height),lerp(edge,(7,8,15),.79))
            line([(x,y+2),(x+w,y+2),(x+w,y+height)],edge)
            line([(x+2,y+4),(x+2,y+height-1)],lerp(edge,(14,16,19),.5))
            cx=x+w//2;cy=y+height//2+2;r=max(3,w//3)
            d.ellipse((cx-r,cy-r,cx+r,cy+r),fill=(14,16,20),outline=lerp(dark,edge,.57))
            d.ellipse((cx-r+2,cy-r+1,cx+r-2,cy+r-2),outline=lerp(dark,edge,.34))
            d.ellipse((cx-2,cy-2,cx+2,cy+2),fill=dark)
            for yy in range(y+5,y+height-1,3):
                for xx in range(x+4+(yy%2),x+w-1,3):d.point((xx,yy),fill=(*edge,85))
            for bx in (x+2,x+w-2):
                for by in (y+3,y+height-2):d.point((bx,by),fill=hi)
            rect((x+w-6,y+height-4,x+w-3,y+height-3),acc)
        d.ellipse((x-5,floor-1,x+w+10,floor+3),fill=(9,8,16,130))
        for bx in (x+3,x+w-3):rect((bx,floor-1,bx+2,floor+1),(24,25,31))
        cable(x+w-4,floor-1,x+w+12,1)
    def booth(x,y,w):
        # three flight cases with recessed handles and corner guards, two small decks above
        rect((x,y,x+w,y+14),(17,19,27));line([(x,y),(x+w,y),(x+w,y+14)],hi)
        for seg in (0,w//2,w):
            line([(x+seg,y+1),(x+seg,y+14)],edge)
            rect((x+seg-1,y,x+seg+2,y+1),hi)
        for dx in (5,w//2+5):
            rect((x+dx,y+4,x+dx+7,y+6),dark);line([(x+dx+1,y+6),(x+dx+6,y+6)],edge)
        for dx in (4,w-20):
            d.polygon([(x+dx,y),(x+dx+2,y-4),(x+dx+16,y-4),(x+dx+18,y)],fill=dark,outline=edge)
            line([(x+dx+7,y-2),(x+dx+11,y-2)],acc)
        for j in range(3): line([(x+w//2-3+j*3,y-3),(x+w//2-3+j*3,y-1)],hi)
        cable(x+w-6,y+12,x+w+17,1)
    def scrim(x,y,w,h,kind):
        # Screen-printed, laser-cut scrim on its own two wires, transparent negative space.
        line([(x+1,0),(x+1,y+1)],dark);line([(x+w-2,0),(x+w-2,y+1)],edge)
        d.polygon([(x,y),(x+w,y+1),(x+w-1,y+h-2),(x+2,y+h)],fill=(16,18,24,222))
        line([(x,y),(x+w,y+1)],hi)
        for i in range(6):
            yy=y+5+i*3; dx=(5-i//2 if kind==1 else i//2)
            line([(x+4+dx,yy),(x+w-6,yy+(i%2))],lerp(acc,dark,i*.10))
        for j in range(7):
            xx=x+4+j*2
            line([(xx,y+h-7),(xx,y+h-4-(j%3))],edge)
    def notice(x,y,text):
        width=sum(len(SIGN[c][0])+1 for c in text)+4
        rect((x-1,y-1,x+width,y+8),dark);rect((x,y,x+width-1,y+7),lerp(dark,edge,.36))
        letters(d,x+2,y+2,text,lerp(hi,acc,.45));d.point((x,y),fill=hi)
    # Backwall/front of house combinations; decoration stops above the audience heads.
    if k==0: # basement: asymmetry, low two-way stack, squat DJ desk in a side alcove
        speaker(84,74,15,2,1);speaker(362,75,18,2,1);booth(177,64,69)
        scrim(39,7,24,36,0); notice(104,32,'ПРОХОД'); notice(308,44,'ЗАЛ 01')
    elif k==1: # freight hall: opposed ground stacks, crate table, hanging registration marks
        speaker(66,72,19,2,1);speaker(88,72,15,1,1);speaker(398,72,19,2,1);speaker(380,72,14,1,1)
        booth(221,62,65);scrim(127,8,23,39,1);scrim(335,12,17,28,0);notice(95,29,'ЗАЛ 02')
    elif k==2: # machine floor: split cab walls and instrument rack, horizontal work tape
        speaker(52,71,16,3,1);speaker(73,72,21,1,1);speaker(356,71,17,2,1);speaker(377,71,16,3,1)
        booth(184,64,66);scrim(414,11,22,32,1);notice(99,31,'ЗАЛ 03');notice(308,42,'СВЕТ')
    else: # relay/roof: stacked rack cases, radio flags, at the edge rather than a postcard
        speaker(72,73,17,2,1);speaker(383,74,17,2,1);booth(202,62,73)
        scrim(37,13,19,28,1);scrim(428,10,19,31,0);notice(313,41,'ЗАЛ 04')
    return im

# Palette: jacket base, lit panel, textile accent, trousers, shoe, skin, hair.
PALS=[
 ('39424f','657685','b8e4bc','262733','b5c3c0','ce9d87','22212a'), # clipped track jacket
 ('392e37','695064','daa487','252432','9c8b7b','9e6654','302631'), # bomber / single hoop
 ('596159','8b917c','c3b187','494454','ddd0b4','e7ab87','2d3243'), # oversized tee / headphones
 ('30353b','657074','a7ca83','343c38','bec7b2','806357','27302d'), # hood + woven stripe
 ('583c38','956454','c79467','34343b','bdaf93','ba805d','30292a'), # cropped car coat, knit cap
 ('394555','63738a','dcc8ad','383341','bfc6c3','d9aa8b','bdad92')] # harness / blond crop
def rgb(h):return tuple(int(h[i:i+2],16) for i in (0,2,4))
def figure(person,move,frame):
    im=Image.new('RGBA',(32,40)); d=ImageDraw.Draw(im)
    coat,lit,accent,pants,shoe,skin,hair=map(rgb,PALS[person])
    black=(19,20,27); shade=lerp(coat,black,.55); hot=lerp(skin,(244,219,179),.30)
    a=2*pi*frame/8; s=sin(a); c=cos(a); beat=(1-cos(a*2))/2
    floor=(37,37,37,37,37,37)[person]; width=(5,5,6,5,5,4)[person]; height=(0,-1,1,0,-1,1)[person]
    sway=[s*.65,s*2.7,s*1.2,s*1.0,s*2,s*2.5,s*2.8,s*1.5,s*2.1][move]
    sink=[beat*1.7,beat*1.7,beat*2,4+beat*2,beat*1.5,beat,beat*2,beat*3.2,beat*1.3][move]
    sway += .85*c  # shoulder weight arrives just ahead of the feet on the return
    hip=(15.4+sway,23+sink+height); neck=(hip[0]+(.5+c*.45 if move==7 else .4*s),13+sink+height)
    if move==3: neck=(neck[0]+.9,neck[1]+1+beat)
    roundp=lambda p:(round(p[0]),round(p[1]))
    def path(pts,col,w): d.line([roundp(p) for p in pts],fill=col,width=w)
    def poly(pts,col):d.polygon([roundp(p) for p in pts],fill=col)
    def box(x,y,w,h,col): d.rectangle((round(x),round(y),round(x)+w-1,round(y)+h-1),fill=col)
    # Distinct feet, planted leg, toe pivots and bent knees. Move 4 is used for exits.
    for side in (-1,1):
        lift=max(0,side*s); stride=side*(4+.35*(person%2))
        if move in (1,4,6):stride+=(3.6 if move!=6 else 3.1)*s*side
        foot=(15.8+stride+(s*1.3 if move==5 else 0),floor-(lift*(4 if move in (1,4,6) else 1.)))
        knee=((hip[0]+foot[0])/2+side*(1.9 if move in (3,6,7) else .7),30+sink*.24-lift*2+.72*c*side)
        top=(hip[0]+side*2.3,hip[1]); trail=lerp(pants,black,.15 if side==-1 else .36)
        path([top,knee,foot],black,5 if person in (1,2,4) else 4)
        path([top,knee,foot],trail,4 if person in (1,2,4) else 3)
        path([(knee[0]-1,knee[1]),(foot[0]-1,foot[1]-1)],lerp(pants,lit,.35),1)
        box(foot[0]-1,foot[1]-1,4,2,black);box(foot[0],foot[1],3+(move==6),1,shoe)
    # Fabric silhouette: oversize hem, cropped shell, or shoulder yoke.
    hx,hy=hip;nx,ny=neck; hem=hy+((0,1,3,-1,2,-1)[person])
    poly([(nx-width+1,ny),(nx+width-1,ny),(nx+width,ny+3),(hx+width-1,hem),(hx-width,hem),(nx-width,ny+4)],coat)
    path([(nx-width+1,ny+1),(nx-width,ny+4),(hx-width+1,hem-1)],lit,2)
    if person==0: path([(nx-2,ny+1),(nx+1,ny+4),(nx+2,hem-2)],accent,1)
    elif person==1: path([(nx-3,ny+1),(hx+2,hem-2)],accent,2);box(hx,hem-2,4,2,shade)
    elif person==2: box(hx-4,hem-1,8,1,accent);box(nx+1,ny+5,3,2,shade)
    elif person==3: path([(nx-3,ny+1),(nx,ny+4),(nx+3,ny+1)],accent,1);path([(nx,ny+5),(hx,hem-1)],shade,1)
    elif person==4: path([(nx+1,ny+2),(hx,hem)],lit,1);box(hx-3,hem-3,3,1,accent)
    else: path([(nx-3,ny+1),(hx+2,hem-1)],accent,1);path([(nx+2,ny+1),(hx-2,hem-2)],shade,2)
    for side in (-1,1):
        v=s*side; sh=(nx+side*(width-.7),ny+1.5)
        elbows=[(width+1,5),(width+1.5+v,5.3),(width+2.5,-1-v*1.8),(width+1.4,4),
                (width+1+v,4),(width+1.5,3+v*1.7),(width+1.8,4.5-v),(width+2.4,3.8+v),(width+1,1+v*2)][move]
        wrists=[(width+1.0,9+.8*v),(width+2+v*2,7-v),(width+1-v, -6-v*2),
                (width+2,6+v),(width+1.3+v*2,7.7-v*2),(width+3,5+v*3),(width+2.6-v*2,6.3+v),
                (width-.2,4.7+v*2),(width-2-v*2,-1-v*3)][move]
        el=(nx+side*elbows[0],ny+elbows[1]); wr=(nx+side*wrists[0],ny+wrists[1]+1.18*c*side);mid=((el[0]+wr[0])*.5,(el[1]+wr[1])*.5)
        path([sh,el,wr],shade,3); path([sh,el,mid if person==2 else wr],lit if side==-1 else coat,3)
        if person in (0,3):path([(el[0],el[1]),mid],accent,1)
        box(wr[0]-.5,wr[1],2,2,skin)
    # Lived-in profiles at native sprite scale. No real people, branded clothing or venue logos.
    X=round(nx);Y=round(ny)-6
    box(X-3,Y,6,6,skin);box(X-2,Y+5,4,2,skin);box(X+2,Y+3,2,1,hot);box(X+1,Y+2,1,1,black)
    box(X-3,Y-1,6,2,hair);box(X-3,Y+1,2,3,hair)
    if person==0:box(X-3,Y-2,5,1,hair);box(X-2,Y-1,2,1,lit)
    elif person==1:box(X-4,Y-2,6,3,hair);box(X-4,Y+3,1,3,accent)
    elif person==2:
        path([(X-3,Y+2),(X-4,Y),(X-2,Y-2),(X+1,Y-2),(X+3,Y)],black,2);box(X-4,Y+1,2,3,accent)
    elif person==3: path([(X-3,Y+6),(X-4,Y+1),(X-2,Y-2),(X+2,Y-1)],lit,2)
    elif person==4:box(X-3,Y-2,5,2,hair);box(X-3,Y,7,1,accent)
    else:box(X-3,Y-2,5,2,hair);box(X+1,Y,2,2,hair);box(X-3,Y+4,1,1,hot)
    return im
def main():
    rig=Image.new('RGBA',(480,360))
    for k in range(4): rig.paste(panel(k),(0,90*k))
    rig.save(RES/'PressureRigs.png',optimize=True)
    for name,moves in [('DanceCast',range(6)),('PressureDance',range(6,9))]:
        sheet=Image.new('RGBA',(256,40*6*len(moves)))
        for p in range(6):
            for i,m in enumerate(moves):
                for f in range(8):sheet.paste(figure(p,m,f),(32*f,40*(len(moves)*p+i)))
        sheet.save(RES/(name+'.png'),optimize=True)
    # Share the pixel importer settings (readable uncompressed NPOT with nearest filtering).
    for name in ('PressureRigs','PressureDance'):
        import re
        meta=RES/(name+'.png.meta')
        if not meta.exists():
            src=(RES/'DanceCast.png.meta').read_text()
            src=re.sub('guid: [0-9a-f]{32}','guid: '+hashlib.sha256(('pressure/'+name).encode()).hexdigest()[:32],src,count=1)
            meta.write_text("\n".join(line.rstrip() for line in src.splitlines())+"\n")
if __name__=='__main__':main()
