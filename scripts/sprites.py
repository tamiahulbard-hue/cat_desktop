"""96 px articulated sprites. Coordinates refer to source pixels, ground is y=88."""
import math, json
from pathlib import Path
from PIL import Image, ImageDraw
root=Path(__file__).resolve().parents[1]
out=root/'assets/cats/mili'
names="""idle blink walk turn look lift fall land climb vault sleep stretch pet eat lick ball read sad
yawn rub wash scratch knead belly roll butterfly dream startle peek sniff nuzzle pout tailtap
pounce chase slide hide jump stumble sit groom nap gift dance wave curious proud""".split()
ink,shadow,fur,honey,lite,white,cream,rose,blush,dark,shine,leaf,jade,red,gold,sky,berry=(
 '#'+x for x in '503035 BB623C EA8947 FAB361 FFDA88 FFF5DE EEC8A1 EF8783 FCB09C 362434 FFFFF8 86CFAC 307B71 DE5653 FFD066 8ECDED 9F4759'.split())

def render(a,i,n):
    im=Image.new('RGBA',(96,96)); d=ImageDraw.Draw(im)
    ph=math.tau*i/n
    s,c=math.sin(ph),math.cos(ph)
    wave=round(s*4); up=round(4*(1-c))
    def ellipse(x,y,w,h,col,edge=ink,t=2):
        d.ellipse((x-w,y-h,x+w,y+h),col,edge,width=t)
    def line(ps,col=ink,w=2): d.line(ps,col,w,joint="curve")
    def poly(ps,col,edge=ink):
        d.polygon(ps,col);line(ps+[ps[0]],edge)
    def box(x,y,w,h,col): d.rectangle((x,y,x+w-1,y+h-1),col)
    def star(x,y):
        poly([(x,y-5),(x+2,y-1),(x+5,y),(x+1,y+2),(x,y+5),(x-2,y+1),(x-5,y),(x-1,y-2)],shine,gold)
    def heart(x,y):
        poly([(x-6,y),(x-6,y-4),(x-3,y-6),(x,y-3),(x+3,y-6),(x+6,y-4),(x+6,y),(x,y+6)],rose,red)
        box(x-4,y-4,2,2,shine)
    sleep=a in ('sleep','dream','nap')
    joy=a in ('pet','dance','belly','nuzzle','proud','knead','rub','wash','lick')
    x,y=54,42+round(c*1.5)
    if a=='walk': y=42-round(abs(s)*3)
    if a in ('lift','fall','jump','startle'): y=34+wave//2
    if a in ('climb','vault'): x,y=58,35+wave
    if a=='look': x=54+[0,-3,3,0,0][i];y=42+[0,0,0,-4,4][i]
    if sleep:x,y=59,66+round(c)
    if a in ('stretch','eat','sniff','land','stumble'): y+=round(up*{'eat':1.75,'land':1.35,'stretch':2,'stumble':2,'sniff':1}[a]);x+=up//2
    if a in ('pet','nuzzle','tailtap','turn','pout','wave','dance','scratch'): x+=wave if joy else -up*2;y+=wave//2
    if a in ('ball','pounce','chase','butterfly'):x=43+wave;y=43+round(6*math.cos(2*ph))
    if a in ('peek','hide'):x=58+wave;y=54+round(c*8)
    if a in ('roll','belly'):x=58+wave;y=59+wave
    if a in ('sit','proud','curious','yawn'):y-=up
    if a in ('groom','lick','knead','wash'):y+=up//2;x-=up//2
    if a=='slide': x,y=57,41+wave
    # Cubic tail centreline with painted stripes following the tip.
    ty=64 if sleep or a in ('sad','belly','roll','pout') else 24 if joy else 40
    tip=(16+round(6*c),ty+wave)
    curve=[]
    for j in range(41):
        t=j/40;u=1-t
        curve.append((round(u**3*44+3*u*u*t*9+3*u*t*t*4+t**3*tip[0]),round(u**3*75+3*u*u*t*89+3*u*t*t*(ty+16)+t**3*tip[1])))
    for r,col in [(8,ink),(6,fur)]:
        for u,v in curve:ellipse(u,v,r,r,col,None)
    for j,(u,v) in enumerate(curve):
        ellipse(u,v,6,6,shadow if j in (25,26,27,33,34,35) else white if j>=39 else honey,None)
    # Body, bib and four separately posed legs.
    back=54 if sleep else 38+round(c) if a=='stretch' else min(54,y+4)
    bottom=76 if a in ('lift','fall','climb') else 86
    ellipse(43,(back+bottom)//2,28,(bottom-back)//2,fur)
    ellipse(43,(back+bottom)//2-2,25,(bottom-back)//2-3,honey,None)
    ellipse(52,bottom-13,16,12,cream,None)
    ellipse(54,bottom-15,14,11,white,None)
    for k in range(3):line([(22+6*k,back+7-k*2),(24+6*k,back+14-k*2)],shadow,4)
    paws=[]
    def foot(u,v,pads=False):
        ellipse(u,v,7,5,white)
        line([(u-2,v+1),(u-2,v+3)],cream,1)
        if pads:ellipse(u,v,3,2,rose,None)
    for k in range(4):
        z=1 if k in (0,3) else -1
        u,v=[26,39,51,63][k],82
        if a in ('walk','chase','dance','stumble'):u+=wave*z;v-=max(0,round(c*z*6))
        if a=='climb':u,v=47+k*10,(75 if k<2 else 56)+wave*z*2
        if a in ('lift','jump','fall','vault'):u+=wave*z+(k-2)*3;v-=round(4+z*4*c)
        if a in ('stretch','pounce','slide') and k>=2:u+=up+3
        if a=='knead' and k>=2:v-=max(0,round(c*z*7))
        if a in ('belly','roll'):u-=6;v-=8+k%2*6
        paws.append([u,v])
        if not sleep:
            line([(min(60,max(29,u)),bottom-15),(u,v)],ink,12)
            line([(min(60,max(29,u)),bottom-15),(u,v)],honey,9)
            foot(u,v)
    # Face contour, asymmetric ear markings and fringe.
    def pt(*ps):return [(x+u,y+v) for u,v in ps]
    for z in (-1,1):
        h=-27+int(3*math.sin(ph+z))+(8 if sleep or a in ('pout','sad') else 0)
        poly(pt((z*26,-2),(z*24,h+3),(z*21,h),(z*17,h+1),(z*5,-14)),honey if z<0 else white)
        d.polygon(pt((z*22,-5),(z*21,h+6),(z*11,-12)),rose)
        line(pt((z*21,h+5),(z*19,h+6)),blush)
    ellipse(x,y,29,21,cream)
    ellipse(x,y-1,27,18,white,None)
    d.polygon(pt((-26,-5),(-21,-12),(-12,-17),(-3,-19),(5,-18),(2,-9),(-5,-6),(-10,-3),(-14,0),(-26,3)),honey)
    line(pt((-24,-8),(-16,-14),(-6,-18),(3,-18)),lite,3)
    for k in (-11,-4,2):line(pt((k,-16),(k-1,-11)),fur,3)
    for z in (-1,1):
        u=x+z*12+1;v=y+2
        ellipse(x+z*19,y+8,5,2,blush,None)
        for k in (0,3):box(x+z*19+k-2,y+7,1,2,rose)
        closed=sleep or joy or a=='blink' and i in (1,2) or a=='eat' and up>4 or a in ('groom','yawn') and up>2
        if closed:
            line([(u-5,v+1),(u-2,v+(3 if sleep else -2)),(u+2,v+(3 if sleep else -2)),(u+5,v+1)],dark,2)
        else:
            if a=='look':u+=[0,-3,3,0,0][i];v+=[0,0,0,-3,3][i]
            height=3 if a=='pout' else 7 if a in ('startle','curious','butterfly') else 6
            ellipse(u,v,5,height,dark,None)
            box(u-2,v+height-3,5,2,shadow)
            box(u-3,v-height+2,3,3,shine);box(u+2,v+1,2,2,shine)
            if a in ('sad','pout'):line([(u-z*4,v-7),(u+z*4,v-10)],ink)
        for k in (0,5):line(pt((z*24,4+k),(z*32,2+k*2)),ink,1)
    poly(pt((-2,6),(4,6),(1,9)),rose,berry)
    if a=='yawn':ellipse(x+1,y+13,3+up//2,2+up//2,berry);ellipse(x+1,y+15,2,1,rose,None)
    else:line(pt((-5,10),(-3,12),(0,11),(1,9),(3,12),(6,11)))
    if a in ('lick','groom','eat','nuzzle'):ellipse(x+1,y+13,2,1+up//3,rose,None)
    if a in ('lick','groom','wash','rub','scratch','wave','tailtap'):
        u,v={'lick':(0,18),'groom':(-9,17),'wash':(-14,6),'rub':(12,4),'scratch':(-25,-5),'wave':(26,6),'tailtap':(-19,15)}[a]
        foot(x+u+wave,y+v+round(4*c),a=='wave')
    if a in ('roll','belly'):
        for j in (0,1):foot(25+12*j+wave,59+wave*(1-j*2),True)
    if a=='read':
        poly([(27,65),(54,70),(80,65),(80,84),(54,87),(27,84)],jade)
        poly([(30,60),(54,67),(77,60),(77,66),(54,72),(30,66)],white)
        poly([(54,70),(76-i*6,56+wave),(54,65)],cream)
        box(53,72,3,14,gold);star(67,77);foot(28,76);foot(80,76)
    if a=='eat':
        ellipse(61,77,20,6,shadow)
        for j in range(7):ellipse(45+5*j,76-j%2,3,3,gold)
        poly([(39,78),(83,78),(78,87),(44,87)],leaf)
    if a in ('ball','chase'):
        u=78+wave
        line([(48,86),(57,83),(67,86),(u,78)],red)
        ellipse(u,75-up//2,10,10,red)
        for j in (0,5):line([(u-6,75+j-up//2),(u+5,69+j-up//2)],rose)
        foot(58+wave,75-up//2)
    if a=='butterfly':
        for z in (-1,1):ellipse(79+wave+z*4,19+wave,3+up//4,6,sky)
        foot(69,58-up,True)
    if a in ('pet','belly','nuzzle'):heart(16+wave,20-up)
    if a=='dream':ellipse(85,57-wave,5+up//2,6+up//2,sky,white);box(83,53-wave,3,3,shine)
    if a=='nap':line([(19,33-wave),(27,33-wave),(19,41-wave),(27,41-wave)],jade,3)
    if a in ('peek','hide'):box(19,78-up,70,3,ink);box(20,81-up,68,6,honey);foot(36,76-up);foot(68,76-up)
    if a=='gift':
        box(35,65-wave,28,19,red);box(47,65-wave,5,19,gold);box(32,63-wave,34,6,rose)
        for z in (-1,1):ellipse(49+z*5,60-wave,5,3,gold)
    if a in ('dance','proud','curious','startle','jump'):star(13+wave,21+wave);star(86,25-wave)
    if a=='roll':im=im.rotate(-i*45,resample=Image.Resampling.NEAREST,center=(48,50))
    return im,[x-28,y-23,56,44],paws

def build():
    data=[];sheet=Image.new('RGB',(96*8,96*len(names)),'#FAE8CC')
    for row,a in enumerate(names):
        n=5 if a=='look' else 8
        frames=[];heads=[];paws=[]
        for i in range(n):
            im,head,feet=render(a,i,n)
            file=f'{a}_{i}.png';im.save(out/file);frames.append(file);heads.append(head);paws.append(feet)
            sheet.paste(im,(96*i,96*row),im)
            if i==0 and a=='idle':im.save(root/'assets/mili.ico',sizes=[(16,16),(32,32),(48,48),(64,64)])
        ms=dict(idle=270,blink=55,land=45,turn=50,vault=70,sleep=490,read=255,walk=110,climb=130).get(a,120)
        data.append(dict(id=a,frames=frames,heads=heads,paws=paws,durationMs=[ms]*n,feet=[48,88],loop=a in ('idle','walk','sleep','climb','fall','lift','read','look'),next='idle'))
    (out/'actions.json').write_text(json.dumps(data,indent=1))
    sheet.save(root/'docs/poses.png')
    print(len(data),sum(len(a['frames']) for a in data))
if __name__=='__main__':build()
