"""Six small articulated animals. Feet use source grid coordinate 88."""
from sprites import *
import zipfile,io
def draw(kind,a,i,n):
    im=Image.new('RGBA',(96,96))
    d=ImageDraw.Draw(im)
    def e(x,y,w,h,c,edge=ink):d.ellipse((x-w,y-h,x+w,y+h),c,edge,2)
    def p(points,c):d.polygon(points,c,ink,2)
    def line(points,c=ink,w=2):d.line(points,c,w)
    phase=math.tau*i/n
    s=round(4*math.sin(phase));c=round(4*math.cos(phase))
    sleep=a in ('sleep','dream','doze','nap','curl','fishdream')
    moving=a in ('walk','chase','climb','dance','sidestep','stalk')
    jumping=a in ('jump','leap','pounce','lift','fall','vault')
    look=a=='look'
    base,darkcoat=[('#fdf5de','#453a50'),('#b1d4ee','#5981b3'),('#284061','#192942'),('#c78353','#7c4150'),('#7acc95','#267e72'),('#f6a052','#a64632')][kind]
    lean=(4-c)//2
    bottom=87-(2*(4-c) if jumping else 0)
    x=52+(s if a in ('shake','wiggle','hunt','bunting','backlook','nuzzle','pet') else 0)
    y=bottom-(23 if sleep else 37 if kind in (1,3) else 47)+s//2
    if a in ('eat','nibble','sniff','bow','wash','groom','knead','beg','scratch'):y+=lean*3
    if moving:
        x+=round((1,1,.9,.7,.6,.4)[kind]*s)
        y+=round((.4,.6,.6,.35,-.7,-1)[kind]*abs(s))
        if kind==1:bottom-=abs(s)
        if kind==2:x+=s
    if a=='land':y+=lean*3
    if a=='turn':x+=round(math.cos(phase/2)*7)
    if a=='fall':y+=5
    if a in ('pout','beg','startle','peek','crouch','wiggle','hide'):y+=lean*2
    if a in ('backlook','sidestep','balance','tailtap'):x-=lean*2
    if a in ('tailspin','dizzy','stretch','rub'):y-=lean*2
    if a=='vault':x+=s*2
    if a=='lift':x+=s
    if a=='listen':x-=s
    if a=='slide':y+=6
    if a=='knead':y+=abs(s)
    if a=='wash':x+=c
    if a=='scratch':x-=c
    if a=='lick':y+=lean
    if a=='nuzzle':y+=abs(s)
    if a=='proud':y-=lean
    if a=='shake':y+=abs(c)
    if a=='sleep':y+=c//2
    if kind==0:
        for u in (x-21,x+21):e(u,y-18,11,11,darkcoat)
    if kind==1:
        for sign in (-1,1):e(17,bottom-24+sign*7+s,12,7,base)
    if kind==2:
        e(x-4,y-22,4,9,darkcoat);e(x+2,y-23,3,8,darkcoat)
    if kind==3:
        for j in range(10):
            angle=math.pi+j*.27;u=41+round(27*math.cos(angle));v=bottom-22+round(24*math.sin(angle))
            p([(u-8,v+8),(u+round(12*math.cos(angle))+s,v+round(12*math.sin(angle))),(u+8,v+8)],darkcoat)
        e(36,bottom-21,28,22,darkcoat)
    if kind==4:
        p([(11,bottom-24),(37,bottom-16),(9,bottom+s)],darkcoat)
        for a1 in range(3):e(x-6+a1*6,y-21,4,10+a1+s,leaf)
    if kind==5:
        e(22,bottom-33+s,18,30,darkcoat);e(23,bottom-42+s,18,18,base);e(22,bottom-45+s,9,9,cream);e(23,bottom-42+s,6,6,darkcoat)
        for sign in (-1,1):e(x+sign*15,y-17,8,13,base)
    e(47,bottom-21,31 if kind==1 else 25,17 if sleep else 23,base)
    e(51,bottom-18,17,15,cream if kind==5 else white,None)
    if kind not in (1,3):
        for sign in (-1,1):
            u=48+sign*(12+(s if moving else 0))
            e(u,bottom-4-(max(0,c*sign) if moving else 0),9,5,gold if kind in (2,4) else darkcoat)
    else:e(35,bottom-4,13,4,base)
    if kind in (3,5):e(x-17,y-11,7,8,base)
    e(x,y,27,22,base)
    if kind==2:
        for side in (-1,1):e(x+side*8,y+3,14,15,white,None)
    if kind==3:e(x+7,y+5,23,16,cream,None)
    if kind==4:e(x+11,y+6,16,12,lite,None)
    for sign in (-1,1):
        xx=x+sign*11;yy=y+1
        if kind==0:e(xx,yy,9,10,darkcoat,None)
        if kind==1:
            line([(xx,y+9),(xx+sign*19,y+5)],darkcoat,1)
            line([(xx,y+10),(xx+sign*20,y+12)],darkcoat,1)
        e(xx+sign*7,yy+8,5,3,rose,None)
        if look:xx+=[0,-3,3,0,0][i];yy+=[0,0,0,-4,4][i]
        if sleep or a in ('pet','lick','nuzzle','belly') or a=='blink' and i==1:line([(xx-4,yy+1),(xx,yy-2),(xx+4,yy+1)],white if kind==0 else ink)
        else:
            e(xx,yy,4,5,dark,white if kind==0 else ink);e(xx-1,yy-2,1,1,white,None)
    if kind in (2,4):p([(x-5,y+7),(x+4,y+4),(x+12,y+9),(x,y+13)],gold)
    else:
        e(x,y+6,4,3,dark);line([(x-5,y+11),(x,y+9),(x+5,y+11)])
        if kind==5:d.rectangle((x-3,y+11,x+3,y+16),white,ink)
    for sign in (-1,1):
        xx=47+sign*20;yy=bottom-18
        if a in ('wave','pet','wash','dance','share','bow','gift','pounce','reel','spar','chase') and sign==1:xx+=7;yy-=18+s*2
        if moving:yy+=s*sign
        if kind in (2,4):p([(xx-7,yy-9),(xx+sign*13,yy+6+c),(xx+6,yy+8)],darkcoat)
        else:e(xx,yy,8,6,darkcoat if kind==0 else base)
    if a in ('pet','bunting','wave','comfort','gift'):
        p([(7,21+s),(4,15+s),(9,10+s),(14,14+s),(18,10+s),(23,15+s),(14,26+s)],red)
    if a=='read':p([(30,65),(49,69),(69,65),(69,82),(49,86),(30,82)],jade)
    if a in ('eat','nibble','share'):e(54,81,20,6,rose);e(54,78,15,4,gold)
    return im,[x-27,y-22,54,44]
def build():
    board=Image.new('RGBA',(96*6,96*5),'#ffead6')
    clips=names
    for j,name in enumerate(['竹笋','海盐','芝麻','小刺','青豆','团栗']):
        spec=dict(format=1,name=name,actions={})
        with zipfile.ZipFile(root/f'artifacts/drawing/friend{j+6}.milipack','w') as z:
            def put(path,data):z.writestr(zipfile.ZipInfo(path,(2026,1,1,0,0,0)),data,compress_type=zipfile.ZIP_DEFLATED)
            for a in clips:
                n=5 if a=='look' else 8
                frames=[];heads=[]
                for i in range(n):
                    im,h=draw(j,a,i,n)
                    samples=['idle','walk','sleep','pet','jump']
                    if i==2 and a in samples:board.alpha_composite(im,(j*96,samples.index(a)*96))
                    file=f'{a}_{i}.png'
                    buf=io.BytesIO();im.save(buf,format='PNG');put(file,buf.getvalue())
                    frames.append(file);heads.append(h)
                spec['actions'][a]=dict(frames=frames,heads=heads,durationMs=[dict(idle=305,sleep=460,blink=70,walk=130).get(a,120)]*n,loop=a in ('idle','walk','sleep','climb','fall','lift','read','look'))
            put('pack.json',json.dumps(spec,ensure_ascii=False).encode())
    board.save(root/'docs/newfriends.png')
if __name__=='__main__':build()
