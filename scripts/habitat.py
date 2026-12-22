"""Room activities, pixel stage props and six scenic homes."""
from sprites import *
studio=root/'assets/studio'
cn="""小鼓 钢琴 竖琴 电吉他 铃铛 木琴
草莓派 蜂蜜罐 面包机 果汁壶 小茶杯 曲奇盒
向日葵 仙人掌 郁金香 蘑菇盆景 小松树 莲池
画架 颜料盘 铅笔筒 印章 相机 缝纫机
地球仪 显微镜 望远镜 沙漏 磁铁 星图
滑板 足球 球拍 滑梯 秋千 跳绳
小火车 帆船 飞机 火箭 风车 热气球
雨伞 水壶 风筝 风铃 昆虫网 驱蚊灯
信箱 打字机 日历 羽毛笔 电话 笔记本
灯笼 雪人 南瓜灯 礼盒 圣诞树 蛋糕架
贝壳 音乐盒 水晶球 宝箱 铜镜 怀表
露营帐篷 营火 指南针 行李箱 钓竿 吊床""".split()
en="""Drum Piano Harp Guitar Bell Xylophone
Tart Honey Toaster Juice Teacup Cookies
Sunflower Cactus Tulips Mushrooms Pine Lotus
Easel Palette Pencils Stamp Camera Sewing
Globe Microscope Telescope Hourglass Magnet Starchart
Skateboard Football Racket Slide Swing Rope
Train Sailboat Plane Rocket Windmill Balloon
Umbrella WateringCan Kite Chime Net Lantern
Mailbox Typewriter Calendar Quill Phone Notebook
Festival Snowman Pumpkin Present Fir Cake
Shell MusicBox Crystal Chest Mirror Watch
Tent Campfire Compass Suitcase FishingRod Hammock""".split()
def icon(q):
    im=Image.new('RGBA',(40,40));d=ImageDraw.Draw(im)
    def b(x,y,w,h,c,a=ink):d.rectangle((x,y,x+w-1,y+h-1),c,a)
    def o(x,y,r,h,c,a=ink):d.ellipse((x-r,y-h,x+r,y+h),c,a)
    def l(points,c=ink,t=2):d.line(points,c,t,joint="curve")
    def p(points,c):d.polygon(points,c,ink)
    def star(x,y,r,c):
        l([(x-r,y),(x+r,y)],c);l([(x,y-r),(x,y+r)],c)
    if q==0:
        b(5,16,30,18,red)
        for x in range(6,31,8):l([(x,18),(x+4,32),(x+8,18)],gold)
        o(20,16,15,5,cream);l([(5,3),(15,16)]);l([(35,4),(25,15)]);o(15,16,2,2,honey);o(25,15,2,2,honey)
    if q==1:
        b(3,8,34,26,berry);b(6,11,28,5,honey)
        for x in range(4,34,4):b(x,20,5,11,white)
        for x in [7,11,19,23,27]:b(x,20,3,6,ink)
    if q==2:
        p([(4,5),(34,13),(28,35),(16,35)],gold)
        for x in range(12,30,4):l([(x,11),(x+2,29)],berry,1)
        b(10,33,24,4,honey)
    if q==3:
        o(12,27,10,10,red);o(18,21,8,7,red);l([(14,25),(33,6)],ink,5);l([(14,25),(33,6)],honey)
        o(14,25,4,4,ink);b(29,3,7,7,berry)
    if q==4:
        o(20,10,6,6,gold);o(20,31,4,4,honey);o(20,22,12,14,gold);b(4,28,32,5,honey)
        l([(14,13),(11,18),(11,22)],white)
    if q==5:
        for j,c in enumerate([red,honey,gold,leaf,sky,berry]):b(2+j*6,4+j*2,6,32-j*4,c)
        l([(4,33),(31,19)]);o(31,19,3,3,white)
    if q==6:
        o(20,26,17,9,white);o(20,22,15,9,honey);o(20,21,13,7,rose)
        for x in [11,19,27]:o(x,17,4,5,red);b(x-1,10,4,4,leaf)
    if q==7:
        o(18,23,13,14,honey);b(9,6,18,7,cream);b(6,19,24,10,white);o(18,23,5,4,gold);l([(16,20),(16,26)])
        l([(30,13),(36,3)],shadow,3)
    if q==8:
        for x in (6,19):o(x+7,12,7,7,cream);b(x+2,11,12,13,cream)
        b(3,17,32,18,sky);o(27,25,3,3,white);b(33,21,5,4,red)
    if q==9:
        o(28,20,9,9,None);p([(3,9),(29,9),(27,36),(10,36),(9,15)],sky);b(11,19,16,15,honey)
        o(20,12,6,6,gold);l([(22,20),(27,2)],red)
    if q==10:
        o(29,23,7,6,None);o(19,34,17,3,leaf);o(17,23,12,10,white);o(17,17,12,4,shadow)
        for x in (11,19):l([(x,13),(x+3,9),(x,5)],cream)
    if q==11:
        b(3,20,33,15,berry);b(5,23,29,4,rose)
        for x,y in [(11,16),(26,17),(19,10)]:
            o(x,y,7,7,honey)
            for a in [-3,0,3]:o(x+a,y+a%5-2,1,1,ink)
    if 12<=q<=16:
        p([(8,27),(32,27),(27,37),(13,37)],shadow);b(7,24,26,5,honey)
        l([(20,24),(20,9)],jade,3)
        if q==12:
            for a in range(8):o(20+round(8*math.cos(a*math.pi/4)),12+round(8*math.sin(a*math.pi/4)),4,4,gold)
            o(20,12,6,6,shadow)
        if q==13:
            for x,y in ((12,18),(20,14),(28,19)):o(x,y,5,10,leaf);star(x,y,2,white)
        if q==14:
            for x,y in [(10,15),(30,15),(20,9)]:
                l([(20,26),(x,y)],jade)
                p([(x-6,y-5),(x,y),(x+6,y-5),(x+4,y+5),(x,y+7),(x-4,y+5)],rose)
        if q==15:
            for x,y in [(12,16),(26,10)]:
                b(x-2,y,5,14,white);o(x,y,9,6,red);o(x+3,y-2,2,2,white,None)
        if q==16:
            for y,r in [(24,16),(17,12),(10,8)]:p([(20-r,y),(20,y-10),(20+r,y)],jade)
    if q==17:
        o(20,28,18,8,sky)
        for x in (10,27):o(x,23,9,4,leaf)
        for x in (14,26,20):o(x,16 if x==20 else 20,5,8,rose)
        o(20,21,4,3,gold)
    if q==18:
        l([(6,37),(20,4),(34,37)],shadow,4);b(5,7,30,23,white);o(25,14,4,4,gold);p([(6,28),(13,15),(24,28)],jade);b(6,27,28,2,sky)
    if q==19:
        o(19,21,17,14,cream);o(27,26,4,4,white)
        for x,y,c in [(9,21,sky),(14,13,red),(23,13,leaf),(12,28,gold)]:o(x,y,3,3,c)
        l([(18,36),(32,8)],shadow,3);o(32,7,3,4,red)
    if q==20:
        for x,y,c in [(11,9,red),(18,4,gold),(25,8,leaf),(30,11,sky)]:
            b(x-2,y,5,19,c);p([(x-2,y),(x,y-4),(x+2,y)],cream)
        b(8,19,26,18,berry);b(9,22,24,4,rose)
    if q==21:
        o(20,13,8,10,red);b(16,19,8,8,shadow);b(5,24,30,8,honey);b(4,31,32,5,ink)
    if q==22:
        b(13,7,14,9,ink);b(2,11,36,23,jade);b(3,13,6,5,white);o(21,23,10,10,cream);o(21,23,7,7,ink);o(19,20,2,2,white)
    if q==23:
        b(2,33,36,4,honey);b(25,8,9,26,jade);b(7,8,25,10,leaf);b(6,15,8,7,leaf);l([(10,22),(10,31)],ink,1);o(31,16,6,6,gold);b(17,3,5,7,red)
    if q==24:
        b(18,21,5,14,honey);b(9,34,23,4,shadow);o(20,16,14,14,sky)
        p([(7,12),(12,5),(19,6),(16,15),(24,18),(17,27),(13,16)],leaf);l([(6,5),(33,29)],white,1)
    if q==25:
        l([(14,11),(26,16),(29,26),(20,34)],jade,5);l([(18,4),(10,20)],ink,7);l([(18,4),(10,20)],sky,4)
        b(4,24,18,4,gold);b(5,33,29,5,jade)
    if q==26:
        l([(6,36),(19,18),(32,36)],ink);l([(5,21),(32,7)],ink,10);l([(5,21),(32,7)],sky,7);o(32,7,5,6,jade)
    if q==27:
        for y in [3,33]:b(7,y,26,4,shadow)
        p([(10,7),(30,7),(10,33),(30,33)],white);p([(11,32),(20,23),(29,32)],gold);b(16,11,9,4,gold)
    if q==28:
        d.arc((4,7,36,36),0,180,red,8)
        for x in (4,29):b(x,6,8,16,red);b(x,5,8,7,sky)
    if q==29:
        b(2,5,36,30,'#414577');l([(6,22),(16,12),(25,26),(33,15)],sky,1)
        for a,v in [(6,22),(16,12),(25,26),(33,15)]:star(a,v,2,gold)
    if q==30:
        l([(2,19),(7,24),(32,24),(38,18)],berry,5)
        for x in [9,30]:o(x,30,4,4,ink);o(x,30,2,2,sky)
    if q==31:
        o(20,20,16,16,white);p([(13,17),(20,12),(27,17),(24,25),(16,25)],ink)
        for x,y in [(7,13),(33,15),(20,33),(20,7)]:o(x,y,3,3,ink)
    if q==32:
        l([(6,36),(19,20)],ink,5);o(23,14,11,12,sky)
        for x in range(18,30,4):l([(x,7),(x,22)],white,1)
        o(29,31,5,5,gold)
    if q==33:
        l([(4,35),(4,8),(10,8),(30,32),(37,32)],red,5)
        for y in (15,22,29):b(5,y,9,3,gold)
    if q==34:
        l([(3,37),(7,5),(33,5),(37,37)],ink,3)
        for x in (12,28):l([(x,5),(x,28)],shadow)
        b(8,28,24,5,honey)
    if q==35:
        d.arc((5,5,35,35),-42,222,berry,3)
        for x in (6,29):b(x,4,5,13,sky)
    if q==36:
        b(3,19,33,11,red);b(24,6,12,15,leaf);b(26,8,8,8,sky);b(8,11,6,9,ink)
        for x in (8,18,30):o(x,31,5,5,ink);o(x,31,2,2,gold)
    if q==37:
        p([(2,27),(38,27),(30,35),(9,35)],berry);l([(19,4),(19,28)]);p([(20,5),(34,24),(20,24)],white);p([(17,9),(5,24),(17,24)],sky)
    if q==38:
        p([(3,16),(15,16),(31,3),(36,6),(26,17),(38,21),(37,25),(24,24),(12,36),(8,34),(13,22),(2,20)],sky);b(24,17,7,4,red)
    if q==39:
        p([(9,33),(9,22),(20,11),(31,22),(31,33)],red);o(20,18,8,15,white);o(20,14,5,5,sky);p([(17,30),(20,39),(24,30)],gold)
    if q==40:
        b(18,14,4,24,shadow)
        for i,col in enumerate((red,honey,sky,leaf)):
            def pt(x,y):
                for j in range(i):x,y=-y,x
                return x+20,y+18
            p([pt(0,0),pt(2,-16),pt(10,-12)],col)
        o(20,18,3,3,gold)
    if q==41:
        o(20,14,14,13,rose);o(20,14,6,13,gold)
        for x in (14,25):l([(x,24),(x,32)])
        b(13,31,14,7,honey)
    if q==42:
        l([(20,5),(20,34),(26,35),(28,30)],ink,3);d.pieslice((2,6,38,36),180,360,red,ink);d.pieslice((13,6,27,36),180,360,rose,ink)
    if q==43:
        o(30,21,8,8,None);p([(3,8),(16,24),(14,32),(2,14)],jade);b(11,13,20,22,leaf);o(21,14,10,4,jade)
    if q==44:
        p([(4,13),(19,2),(34,13),(19,27)],gold);l([(4,13),(34,13)]);l([(19,2),(19,27),(27,31),(16,37)],red)
    if q==45:
        d.pieslice((6,4,34,27),180,360,sky,ink)
        for x in [11,20,29]:b(x,15,3,12,gold)
        b(17,26,9,11,rose)
    if q==46:
        l([(3,37),(20,17)],shadow,4);o(24,14,13,11,sky)
        for y in (9,13,17):l([(15,y),(34,y+1)],white,1)
    if q==47:
        o(20,13,9,11,None);b(8,9,24,28,jade);b(11,13,18,19,gold);o(20,25,4,6,white)
    if q==48:
        b(17,17,6,21,honey);b(3,9,34,17,red);b(7,13,26,4,ink);b(12,18,16,11,cream);l([(12,18),(20,23),(28,18)],berry,1)
    if q==49:
        b(9,4,22,20,white);l([(12,10),(26,10)],ink);b(4,16,32,18,jade)
        for y in [19,25]:
            for x in range(7,34,5):b(x,y,4,4,white)
        b(10,30,20,3,cream)
    if q==50:
        b(5,8,30,27,white);b(5,8,30,7,red)
        for x in (10,27):b(x,5,3,7,ink)
        l([(11,24),(17,29),(28,19)],jade,3)
    if q==51:
        b(5,22,18,14,berry);b(8,19,12,5,ink);p([(14,23),(20,9),(35,3),(28,16)],white);l([(14,26),(30,8)],sky)
    if q==52:
        b(5,16,30,19,red);o(20,25,7,7,white);o(20,25,3,3,ink);d.arc((2,3,38,29),180,360,berry,6)
    if q==53:
        b(6,4,28,31,jade);b(10,9,18,11,cream);b(13,14,11,2,ink)
        for y in (8,14,20,26):b(3,y,6,3,honey)
    if q==54:
        b(18,1,4,38,gold);o(20,18,16,13,red);o(20,18,8,13,rose);star(20,18,5,gold);b(12,30,16,4,honey)
    if q==55:
        o(20,27,12,10,white);o(20,13,9,9,white);b(10,19,21,4,red);b(13,1,13,6,ink)
        for x in (17,23):o(x,11,1,1,ink)
        p([(19,13),(30,15),(19,16)],honey)
    if q==56:
        b(18,4,5,9,leaf)
        for x in (12,28,20):o(x,22,10,13,fur)
        for x in (13,27):p([(x-4,21),(x,15),(x+4,21)],ink)
        d.arc((12,19,28,30),0,180,ink,2)
    if q==57:
        b(4,13,32,24,red);b(2,12,36,7,rose);b(17,12,7,25,gold)
        for x in (13,27):o(x,8,6,5,honey)
    if q==58:
        b(16,28,8,10,shadow);p([(2,32),(20,3),(38,32)],jade)
        for x,y in [(12,22),(24,13),(25,27),(20,4)]:o(x,y,3,3,gold)
    if q==59:
        b(18,20,4,15,ink);b(9,35,22,3,leaf);b(3,26,34,4,sky);b(6,14,28,12,rose);b(6,14,28,5,white)
        for x in (12,20,28):o(x,11,4,4,red)
    if q==60:
        for x in range(6,37,7):o(x,16,5,8,cream)
        p([(3,20),(36,20),(25,35),(15,35)],rose)
        for x in range(6,37,7):l([(20,34),(x,15)],white,1)
    if q==61:
        b(4,22,32,15,berry);b(4,5,32,16,honey);o(20,14,6,8,sky);o(20,29,5,5,gold);l([(36,29),(39,29),(39,21)])
    if q==62:
        o(20,17,15,15,sky);b(6,30,28,7,berry);star(17,13,5,white);star(26,22,3,gold)
    if q==63:
        o(20,17,17,10,honey);b(3,17,35,18,shadow);b(4,18,33,4,gold);b(16,17,8,11,cream);o(20,22,2,2,ink)
    if q==64:
        b(17,27,6,12,gold);o(20,16,13,15,honey);o(20,16,10,12,sky);l([(15,20),(24,9)],white)
    if q==65:
        o(20,5,4,4,gold);o(20,23,15,15,gold);o(20,23,11,11,white);l([(20,14),(20,23),(27,25)])
    if q==66:
        p([(2,34),(19,5),(38,34)],honey);p([(10,34),(19,10),(26,34)],berry);l([(18,3),(35,32)],ink)
    if q==67:
        l([(4,35),(35,27)],shadow,6);l([(5,26),(35,34)],honey,6)
        p([(9,23),(11,9),(16,16),(21,2),(24,14),(31,11),(29,24),(19,30)],red);o(20,21,5,7,gold)
    if q==68:
        o(20,20,17,17,jade);o(20,20,13,13,white);p([(29,10),(21,23),(16,18)],red);p([(11,30),(21,23),(16,18)],ink)
    if q==69:
        b(12,7,16,8,ink);b(2,11,36,24,honey)
        for x in (8,28):b(x,11,5,24,shadow)
        b(14,19,11,7,white)
    if q==70:
        l([(4,36),(18,8),(27,6)],shadow,4);l([(28,6),(30,30)],ink,1);o(30,26,4,5,red);o(12,29,5,5,jade)
    if q==71:
        for x in (4,35):b(x,7,3,30,shadow)
        d.arc((4,-6,37,34),15,165,rose,7);d.arc((4,-6,37,34),15,165,cream,2)
    return im
def build():
    assert len(cn)==len(en)==72
    tiles=Image.new('RGB',(12*44,6*44),'#fff2db')
    sheet=Image.new('RGB',(12*96,6*96),'#ffedd7')
    theatre=Image.new('RGB',(3*192,2*116))
    moods=Image.new('RGB',(10*72,3*66),'#FFEAC7')
    items=[]
    actions=[a for a in json.loads((out/'actions.json').read_bytes()) if a['id'] in names]
    for q,(label,eng) in enumerate(zip(cn,en)):
        pic=icon(q)
        assert pic.getbbox()
        file=f'decor{q+8}'
        pic.save(studio/(file+'.png'))
        tiles.paste(pic,(44*(q%12)+2,44*(q//12)+2),pic)
        aid='use'+eng
        items.append(dict(name=label,en=eng,pose=aid))
        base="""knead sit listen dance wave knead
sniff lick curious peek lick nibble
sniff startle rub crouch peek stalk
sit lick knead bow curious knead
ponder peek curious listen startle sit
balance pounce spar leap lift jump
walk crouch jump leap wave lift
listen knead balance wave spar curious
peek knead sit bow listen sit
dance rub backlook curious stretch lick
listen dance ponder startle shy curious
crouch lick curious walk reel lift""".split()[q]
        frames=[];heads=[];paws=[]
        for i in range(14):
            angle=i*math.tau/14
            v=math.sin(angle);u=math.cos(angle)
            im,head,feet=render(base,i,14,q%30)
            d=ImageDraw.Draw(im)
            # Interaction families use different paths and contact points.
            method=[0,0,1,1,3,0,2,3,2,2,2,3,4,5,4,4,5,4,1,1,0,0,3,0,1,4,4,5,3,4,6,6,6,7,7,7,6,6,7,7,6,7,3,0,7,3,1,5,3,0,1,0,3,1,7,4,3,3,5,2,3,3,5,0,5,3,4,5,1,6,1,7][q]
            sx,sy=[(61,66+round(2*max(0,v))),(65,64),(50+round(5*v),61+round(4*u)),(69,56+round(v*7)),
                   (67,63),(69,48),(54+round(v*15),64-round(abs(u)*8)),(19+round(11*u),24+round(v*12))][method]
            size=22 if method==7 else 26
            # Desktop furniture is a full-resolution separate layer. The pet uses a paw-sized prop.
            im.alpha_composite(pic.resize((size,size),Image.Resampling.NEAREST),(sx,sy))
            if method in (0,1,2,3,6):
                reach_x=sx+5+(round(7*v) if method==1 else 0)
                reach_y=sy+5+(round(-11*max(v,0)) if method==0 else round(u*3))
                d.line([(53,72),(reach_x,reach_y)],ink,10)
                d.line([(53,72),(reach_x,reach_y)],honey,7)
                d.ellipse((reach_x-6,reach_y-4,reach_x+6,reach_y+4),white,ink,2)
                feet[3]=[reach_x,reach_y]
            if method==4:
                for drop in range(3):
                    xx=79+drop*4; yy=44+(i*2+drop*8)%22
                    d.ellipse((xx,yy,xx+2,yy+4),sky,jade)
            elif method==5:
                for side in (-1,1):
                    x1=80+side*round(10*u);y1=37+side*round(6*v)
                    d.line((x1-3,y1,x1+3,y1),gold,2);d.line((x1,y1-3,x1,y1+3),gold,2)
            elif q<6 or q==45 or q==61:
                x1=83+round(4*v);y1=37-i*2
                d.ellipse((x1-4,y1,x1+1,y1+4),berry);d.line([(x1,y1),(x1,y1-9),(x1+6,y1-6)],berry,2)
            if q<30 and i==2:
                x,y=head[:2];crop=im.crop((x-8,y-12,x+64,y+54))
                moods.paste(crop,(q%10*72,q//10*66),crop)
            if i==3:sheet.paste(im,(q%12*96,q//12*96),im)
            fn=f'{aid}_{i}.png';im.save(out/fn);frames.append(fn);heads.append(head);paws.append(feet)
        actions.append(dict(id=aid,frames=frames,heads=heads,paws=paws,durationMs=[80]*14,feet=[48,88],loop=False,next='idle'))
    (out/'actions.json').write_text(json.dumps(actions,indent=1))
    (root/'assets/furniture.json').write_text(json.dumps(items,ensure_ascii=False,indent=1)+'\n',encoding='utf-8')
    for j in range(6):
        for light in ('day','rain','night'):
            # Six layouts with a view through the window or across the terrace.
            im=Image.open(studio/f'map{j}.png').convert('RGBA')
            if light=='night':im=Image.alpha_composite(im,Image.new('RGBA',im.size,(38,27,90,128)))
            if light=='rain':
                im=Image.alpha_composite(im,Image.new('RGBA',im.size,(36,56,85,85)))
                d=ImageDraw.Draw(im)
                for k in range(33):
                    x=k*29%195;y=k*13%82;d.line((x,y,x-2,y+6),sky)
            d=ImageDraw.Draw(im)
            def rect(x,y,w,h,c):d.rectangle((x,y,x+w-1,y+h-1),c,ink)
            oak=['#a46949','#cd7751','#7d6985','#915365','#494479','#9d6b4f'][j]
            for y in range(77,116,10):
                rect(0,y,192,11,oak)
                for x in range(-20+y%4*9,192,49):d.line((x,y,x,y+10),ink)
            if j==0:
                rect(0,0,47,80,oak)
                for y in (20,44,68):
                    for x in range(5,39,6):rect(x,y-15,6,15,[red,leaf,cream][(x//6+y)%3])
                    rect(0,y,47,5,honey)
                im.alpha_composite(icon(12),(149,53))
            if j==1:
                for x in range(0,192,14):rect(x,-1,15,12+(x//14%2)*3,rose if x%28 else white)
                rect(0,64,192,4,cream)
                for x in range(3,192,22):rect(x,67,4,11,white)
                im.alpha_composite(icon(37),(4,55))
            if j==2:
                for x in (0,171):rect(x,0,21,77,oak)
                for x in (61,125):rect(x,0,4,77,cream)
                rect(0,0,192,7,honey);rect(146,56,44,34,shadow);rect(155,65,25,25,ink);im.alpha_composite(icon(67).resize((22,22)),(156,65))
            if j==3:
                rect(0,0,192,12,berry);rect(0,45,192,7,honey)
                for x in (22,122):rect(x,0,6,78,oak)
                rect(0,72,62,18,cream);im.alpha_composite(icon(8),(10,34))
            if j==4:
                d.arc((-3,-32,194,98),180,360,cream,6)
                for x in range(8,188,34):
                    d.line((x,0,x,18+x%15),gold)
                    d.ellipse((x-3,16+x%15,x+3,22+x%15),white,gold)
                im.alpha_composite(icon(26),(143,50))
            if j==5:
                rect(0,66,76,12,honey);rect(114,66,78,12,honey)
                im.alpha_composite(icon(63),(142,35));im.alpha_composite(icon(27),(5,30))
            im.save(studio/f'room{j+6}{light}.png')
            if light=='day':theatre.paste(im,(192*(j%3),116*(j//3)))
    tiles.resize((1056,528),Image.Resampling.NEAREST).save(root/'docs/decor.png')
    theatre.resize((1152,464),Image.Resampling.NEAREST).save(root/'docs/rooms3.png')
    sheet.save(root/'docs/activities.png')
    moods.save(root/'docs/expressions.png')
if __name__=='__main__':build()
