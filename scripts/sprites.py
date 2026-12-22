"""96 px articulated sprites. Coordinates refer to source pixels, ground is y=88."""
import math, json
from pathlib import Path
from PIL import Image, ImageDraw
root=Path(__file__).resolve().parents[1]
out=root/'artifacts/drawing/cat'
out.mkdir(parents=True,exist_ok=True)
names="""idle blink walk turn look lift fall land climb vault sleep stretch pet eat lick ball read sad
yawn rub wash scratch knead belly roll butterfly dream startle peek sniff nuzzle pout tailtap
pounce chase slide hide jump stumble sit groom nap gift dance wave curious proud""".split()
extras="""stalk crouch wiggle leap whiff shake fluff backlook hunt tailspin dizzy
pillow curl fishdream bunting doze listen sidestep beg nibble balance hang shade
boxin hug laser reel share spar bow shy ponder comfort tear sketch""".split()
names.extend(extras)
ink,shadow,fur,honey,lite,white,cream,rose,blush,dark,shine,leaf,jade,red,gold,sky,berry=(
 '#'+x for x in '503035 BB623C EA8947 FAB361 FFDA88 FFF5DE EEC8A1 EF8783 FCB09C 362434 FFFFF8 86CFAC 307B71 DE5653 FFD066 8ECDED 9F4759'.split())

def render(a,i,n,expression=None):
    im=Image.new('RGBA',(96,96)); d=ImageDraw.Draw(im)
    ph=math.tau*i/n
    t=i/(n-1)
    arc=math.sin(t*math.pi)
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
    if a=='idle':
        y=42+round(1.7*math.cos(ph-.5))
        x=54+round(1.4*math.sin(ph-.7))
    if a=='walk': y=43-round(3.5*abs(c));x=55+round(1.5*s)
    if a in ('lift','fall','jump','startle'): y=34+wave//2
    if a in ('climb','vault'): x,y=58,35+wave
    if a=='look': x=54+[0,-3,3,0,0][i];y=42+[0,0,0,-4,4][i]
    if sleep:x,y=59,66+round(c)
    if a in ('stretch','eat','sniff','land','stumble'): y+=round(up*{'eat':1.75,'land':1.35,'stretch':2,'stumble':2,'sniff':1}[a]);x+=up//2
    if a in ('pet','nuzzle','tailtap','turn','pout','wave','dance','scratch'): x+=wave if joy else -up*2;y+=wave//2
    if a in ('ball','pounce','chase','butterfly'):x=43+wave;y=43+round(6*math.cos(2*ph))
    if a=='jump':
        x,y=53+round(6*arc),39-round(5*arc)
    if a=='turn':
        x=48+round(6*math.cos(t*math.pi)); y=43+round(3*arc)
    if a=='pet':
        x=53+round(5*s);y=43+round(6*arc)+round(2*math.sin(2*ph))
    if a=='eat':
        x=56+round(3*arc);y=44+round(14*min(1,t*6,(1-t)*6))+round(2*math.sin(3*ph))
    if a=='land':
        y=43+round(12*math.sin(min(1,t*1.35)*math.pi));x=55+round(3*arc)
    if a=='peek':x=58+wave;y=54+round(c*8)
    if a=='hide':x=49-wave;y=47+up*2
    if a in ('roll','belly'):x=58+wave;y=59+wave
    if a in ('sit','proud','curious','yawn'):y-=up
    if a in ('groom','lick','knead','wash'):y+=up//2;x-=up//2
    if a=='slide': x,y=57,41+wave
    if a in extras:
        if a in ('stalk','crouch','wiggle','hunt','whiff','boxin','bow'):
            x,y={'stalk':(56+wave,53),'crouch':(54,51+up),'wiggle':(57+wave//2,60),'hunt':(46+wave*2,50+wave),'whiff':(58,59-wave),'boxin':(52,57+up),'bow':(55,40+up*2)}[a]
        if a in ('leap','hang','laser','balance','sidestep','spar'):
            x,y=50+wave,{'leap':43-up*2,'hang':50+wave,'laser':37-wave,'balance':44+wave,'sidestep':45-up,'spar':40+up}[a]
        if a in ('pillow','curl','fishdream','doze'):
            sleep=a in ('curl','fishdream','doze')
            x,y={'pillow':(48+wave,44),'curl':(50+wave,55+up),'fishdream':(54,63+wave//2),'doze':(54+wave//2,54+up)}[a]
        if a in ('shake','fluff','backlook','tailspin','dizzy','listen','bunting'):
            x={'shake':50+round(9*math.sin(ph*2)),'fluff':52,'backlook':57-3*up,'tailspin':45+2*wave,'dizzy':48+wave,'listen':51-wave,'bunting':54+wave}[a]
            y=45+wave if a!='bunting' else 49-up
        if a in ('beg','nibble','share','hug','shy','comfort','tear','ponder','reel','shade','sketch'):
            x=49+wave//2;y=(49 if a in ('shy','nibble','tear','sketch','shade') else 40)+wave//2
        joy=a in ('comfort','hug','nibble','bunting','share','bow','shy','fluff')
    # Cubic tail centreline with painted stripes following the tip.
    ty=64 if sleep or a in ('sad','belly','roll','pout') else 24 if joy else 40
    tip=(16+round(6*c),ty+wave)
    if a in ('idle','sleep','walk','listen'):
        # A delayed wave travels from the base of the tail to the tip.
        tip=(16+round(7*math.cos(ph-.8)),ty+round(5*math.sin(ph-.95)+2*math.sin(2*ph)))
    if a=='jump':tip=(13+round(6*arc),35+round(15*math.cos(math.pi*t)))
    if a=='fall':ty=24;tip=(14+wave,19+wave)
    if a=='wiggle':tip=(16+wave*2,23+wave)
    if a in ('hunt','tailspin'):tip=(23+wave*3,44+round(c*8))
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
    if a in ('wiggle','bow','crouch'):back=42-wave
    bottom=76 if a in ('lift','fall','climb') else 86
    if a=='idle':back=43+round(2*c)
    if sleep:back=52+round(2*math.cos(ph-.4))
    if a=='jump':bottom-=round(10*arc)
    if a=='leap':bottom-=up*2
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
        if a in ('chase','dance','stumble'):u+=wave*z;v-=max(0,round(c*z*6))
        if a=='walk':
            # Heel stays on the ledge while the shoulder advances.
            phase=(i/n+(0,.5,.65,.15)[k])%1
            if phase<.5:u+=round(9-36*phase)
            else:
                u-=round(9*math.cos(math.tau*(phase-.5)))
                v-=round(8*math.sin(math.tau*(phase-.5)))
        if a=='land':u+=round(5*arc)*(-1 if k<2 else 1)
        if a=='climb':u,v=47+k*10,(75 if k<2 else 56)+round(8*math.sin(ph+k*math.pi/2))
        if a in ('lift','jump','vault'):u+=wave*z+(k-2)*3;v-=round(4+z*4*c)
        if a=='jump':
            u=(23,36,56,70)[k]+round((1 if k<2 else -1)*arc*8)
            v=81-round(arc*(17 if k in (1,2) else 12))
        if a=='fall':
            u=(17,34,59,75)[k]+wave*z//2
            v=(68,78,80,66)[k]+round(z*3*c)
        if a in ('stretch','pounce','slide') and k>=2:u+=up+3
        if a=='knead' and k>=2:v-=max(0,round(c*z*7))
        if a in ('belly','roll'):u-=6;v-=8+k%2*6
        if a in ('stalk','leap','tailspin','sidestep','balance','spar','hang','laser','wiggle','hunt'):
            u+=z*wave;v-=max(0,round(c*z*6))
            if a=='leap':v-=up*2;u+=z*5
            if a=='wiggle' and k<2:u+=wave
            if k>1:
                if a=='balance':u,v=(14 if k==2 else 80),59+wave*z
                if a=='hang':u,v=28+k*14,28+wave*z
                if a in ('laser','spar'):u,v=63+5*k,51+z*wave*3
        paws.append([u,v])
        if not sleep:
            line([(min(60,max(29,u)),bottom-15),(u,v)],ink,12)
            line([(min(60,max(29,u)),bottom-15),(u,v)],honey,9)
            foot(u,v)
    # Face contour, asymmetric ear markings and fringe.
    def pt(*ps):return [(x+u,y+v) for u,v in ps]
    for z in (-1,1):
        h=-27+int(3*math.sin(ph+z))+(8 if sleep or a in ('pout','sad') else 0)
        if a in ('idle','listen','pet','sleep'):
            beat=math.sin(ph+z*.75)
            h+=round((7 if a=='listen' else 4)*max(0,beat)**6)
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
        if a=='idle' and i==n-4:closed=True
        if expression is not None:
            eye=expression%10
            if eye==0:line([(u-5,v+2),(u,v-3),(u+5,v+2)],ink,3)
            if eye==1:
                ellipse(u,v,6,7,dark,None);star(u,v)
            if eye==2:
                line([(u-5,v-2),(u,v+2),(u+5,v-2)],ink,2)
                ellipse(u+4*z,v+5,2,3,sky,None)
            if eye==3:
                ellipse(u,v,6,6,shine,ink);ellipse(u+2*z,v-1,2,3,ink,None)
            if eye==4:
                line([(u-5,v-4*z),(u+5,v+4*z)],ink,3);ellipse(u,v+3,3,3,ink,None)
            if eye==5:
                for a1 in (-1,1):line([(u-5,v-a1*5),(u+5,v+a1*5)],ink,3)
            if eye==6:line([(u-5,v),(u+5,v)],ink,3);line([(u-4,v-6),(u+5,v-7)],shadow,1)
            if eye==7:
                ellipse(u-2,v+2,3,4,ink,None);box(u-3,v,2,2,white)
                line([(u-5,v-6+z*2),(u+5,v-6-z*2)],ink)
            if eye==8:
                if z<0:ellipse(u,v,5,6,ink,None);box(u-2,v-3,3,3,white)
                else:line([(u+5,v-4),(u-5,v),(u+5,v+3)],ink,3)
            if eye==9:
                poly([(u-6,v-2),(u-3,v-5),(u,v-2),(u+3,v-5),(u+6,v-2),(u,v+5)],red,berry)
        elif closed:
            line([(u-5,v+1),(u-2,v+(3 if sleep else -2)),(u+2,v+(3 if sleep else -2)),(u+5,v+1)],dark,2)
        else:
            if a=='fall':v+=2
            if a=='look':u+=[0,-3,3,0,0][i];v+=[0,0,0,-3,3][i]
            height=3 if a=='pout' else 7 if a in ('startle','curious','butterfly') else 6
            if a=='idle' and i in (n-5,n-3):height=3
            if a=='turn':u+=round(3*math.cos(t*math.pi))
            ellipse(u,v,5,height,dark,None)
            box(u-2,v+height-3,5,2,shadow)
            box(u-3,v-height+2,3,3,shine);box(u+2,v+1,2,2,shine)
            if a in ('sad','pout'):line([(u-z*4,v-7),(u+z*4,v-10)],ink)
        for k in (0,5):line(pt((z*24,4+k),(z*32,2+k*2)),ink,1)
    poly(pt((-2,6),(4,6),(1,9)),rose,berry)
    if expression is not None:
        mouth=expression//10
        if mouth==0:line(pt((-6,10),(-3,13),(1,11),(4,13),(7,10)))
        if mouth==1:ellipse(x+1,y+13,4,5,berry);ellipse(x+1,y+15,2,2,rose,None)
        if mouth==2:line(pt((-5,15),(0,11),(5,15)),dark,2)
    elif a=='yawn':ellipse(x+1,y+13,3+up//2,2+up//2,berry);ellipse(x+1,y+15,2,1,rose,None)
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
        for j in range(7-int(t*6)):ellipse(45+5*j,76-j%2,3,3,gold)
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
    if a=='peek':box(19,78-up,70,3,ink);box(20,81-up,68,6,honey);foot(36,76-up);foot(68,76-up)
    if a=='hide':
        edge=66-up
        box(10,edge,76,88-edge,ink);box(12,edge+2,72,84-edge,sky)
        for k in range(5):box(15+14*k,edge+5,5,80-edge,white)
        foot(27+wave,edge+1);foot(69-wave,edge+1)
    if a=='gift':
        box(35,65-wave,28,19,red);box(47,65-wave,5,19,gold);box(32,63-wave,34,6,rose)
        for z in (-1,1):ellipse(49+z*5,60-wave,5,3,gold)
    if a in ('dance','proud','curious','startle','jump'):star(13+wave,21+wave);star(86,25-wave)
    if a in ('wiggle','stalk','crouch','leap','whiff'):
        u,v={'wiggle':(82,22+wave),'stalk':(73+wave,21),'crouch':(65+wave,22-wave),'leap':(86,12+wave),'whiff':(20+wave,19-up)}[a]
        for z in (-1,1):
            ellipse(u+z*4,v,2+up//3,6,sky,jade);ellipse(u+z*3,v+6,3,3,leaf,jade)
        if a=='whiff':foot(81,81-up);line([(84,65),(90,62)],berry)
    if a=='shake':
        for j in range(3):ellipse(10+j*5,17+j*6-up,2,3,sky,jade)
    if a=='fluff':
        for z in (-1,1):foot(x+z*(15+wave),y+12-wave)
        star(13,22+wave)
    if a=='backlook':line([(22,17-wave),(25,11-wave),(31,13-wave),(28,19-wave),(28,22-wave)],berry,3);box(27,25-wave,3,3,berry)
    if a in ('tailspin','hunt'):
        foot(20+up*2,58-wave,True)
        if a=='tailspin':
            d.arc((4,16,89,85),185+i*36,265+i*36,red,width=3)
            if i in (2,3,4,5):im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT);x=95-x
    if a=='dizzy':
        for j in range(3):star(48+round(29*math.cos(ph+2*j)),12+round(6*math.sin(ph+2*j)))
        for z in (-1,1):d.arc((x+12*z-5,y-4,x+12*z+6,y+8),i*45,i*45+290,rose,width=2)
    if a in ('pillow','curl','doze','hug','comfort'):
        u=54+wave;v=73+wave//2 if a!='curl' else 80
        d.rounded_rectangle((u-23,v-10,u+23,v+7),6,sky if a in ('pillow','curl','doze') else rose,ink,2)
        star(u,v);foot(u-17,v);foot(u+17,v)
        if a=='comfort':heart(17,19-wave)
        if a=='hug':ellipse(u,v-9,10,8,honey);ellipse(u,v-7,4,2,cream)
    if a in ('fishdream','nibble','share','beg'):
        u,v={'fishdream':(38+wave,17),'nibble':(50,66+wave//2),'share':(69+up,74),'beg':(17,14+wave)}[a]
        if a=='fishdream':ellipse(u,v,25,13,white,jade);ellipse(u+14,v+16,3,3,white,jade)
        poly([(u-6,v),(u-15,v-6),(u-15,v+6)],gold);ellipse(u,v,10,6,fur);box(u+4,v-2,2,2,ink)
        if a=='beg':foot(37,64+wave,True);foot(64,64-wave,True)
        if a=='nibble':foot(38,71);foot(61,71)
        if a=='share':foot(59+up,78)
    if a in ('listen','bunting','bow'):
        if a=='listen':
            for j in (0,5):d.arc((65-j,9-j,82+j,27+j),-55+wave,38+wave,berry,width=2)
        if a=='bunting':heart(15,24-up);foot(80,y+5)
        if a=='bow':star(11,39-wave);foot(78,81)
    if a in ('sidestep','balance','spar','hang'):
        if a=='hang':box(4,22,88,5,honey);foot(34+wave,22);foot(66-wave,22)
        if a=='sidestep':line([(78,72+wave),(91,67+wave)],berry,3)
        if a=='balance':foot(14,59-wave,True);foot(80,59+wave,True)
        if a=='spar':star(84,40-wave*2);foot(78,51-wave*3,True)
    if a=='shade':
        line([(76,19+wave),(76,69),(72,72),(68,69)],ink,3)
        d.pieslice((15,1+up,94,40+up),180,360,leaf,jade,2)
        for j in (20,44,70):line([(55,3+up),(j,19+up)],jade)
        foot(76,65)
    if a=='boxin':
        box(11,62,77,26,ink);box(13,64,73,22,honey);box(14,65,71,4,shadow);box(45,64,9,22,lite);foot(27+wave,61);foot(72-wave,61)
    if a=='laser':ellipse(84,27+wave*4,4,4,red,rose);box(83,26+wave*4,2,2,shine)
    if a=='reel':
        ellipse(71,73,12,12,rose);line([(18,83),(34,69+wave),(45,84),(68,74),(78,70)],red,3);foot(54+up,72-wave)
    if a=='shy':foot(x-12,y+8-up);foot(x+12,y+8-up)
    if a=='ponder':foot(x+8,y+15+wave);ellipse(12,16,6,6,gold);box(10,22,5,4,berry)
    if a=='tear':
        for z in (-1,1):ellipse(x+z*13,y+9+up,2,4,sky,jade)
    if a=='sketch':
        box(22,71,57,17,ink);box(24,73,53,13,white);line([(32,81),(39,76),(46,81),(50+up,78)],red)
        line([(50+up,78),(72+up,52)],jade,4);foot(63+up,63)
    if a=='roll':im=im.rotate(-i*45,resample=Image.Resampling.NEAREST,center=(48,50))
    return im,[x-28,y-23,56,44],paws

def build():
    data=[];sheet=Image.new('RGB',(96*8,96*len(names)),'#FAE8CC')
    timings={'idle':(20,135),'walk':(16,68),'chase':(12,48),'pet':(16,60),'eat':(18,53),'climb':(16,64),
             'turn':(9,37),'jump':(14,39),'land':(9,40),'lift':(12,86),'fall':(12,44),'sleep':(16,215),
             'listen':(12,80),'vault':(11,50),'stretch':(12,80),'yawn':(12,80)}
    for row,a in enumerate(names):
        n=timings.get(a,(5 if a=='look' else 8,0))[0]
        frames=[];heads=[];paws=[]
        for i in range(n):
            im,head,feet=render(a,i,n)
            file=f'{a}_{i}.png';im.save(out/file);frames.append(file);heads.append(head);paws.append(feet)
            if i*8//n!=(i-1)*8//n:sheet.paste(im,(96*(i*8//n),96*row),im)
            if i==0 and a=='idle':im.save(root/'assets/mili.ico',sizes=[(16,16),(32,32),(48,48),(64,64)])
        ms=dict(idle=270,blink=55,land=45,turn=50,vault=70,sleep=490,read=255,walk=110,climb=130).get(a,120)
        if a in timings:ms=timings[a][1]
        data.append(dict(id=a,frames=frames,heads=heads,paws=paws,durationMs=[ms]*n,feet=[48,88],loop=a in ('idle','walk','sleep','climb','fall','lift','read','look'),next='idle'))
    (out/'actions.json').write_text(json.dumps(data,indent=1))
    sheet.save(root/'docs/poses.png')
    print(len(data),sum(len(a['frames']) for a in data))
if __name__=='__main__':build()
