"""Original layered room, furniture and head-anchored costumes."""
from PIL import Image,ImageDraw
from pathlib import Path
out=Path(__file__).resolve().parents[1]/'assets/studio'
def build():
    out.mkdir(exist_ok=True)
    ink='#563945';oak='#BA765A';birch='#F6C58F';red='#E06056';light='#FFF0D0';mint='#7FB7A2';deep='#347277';pink='#F3B5A6';gold='#F8C656'
    def sheet(w=192,h=116):
        nonlocal im,d
        im=Image.new('RGBA',(w,h));d=ImageDraw.Draw(im)
    def rect(x,y,w,h,col,e=ink):d.rectangle((x,y,x+w-1,y+h-1),col,e)
    def oval(x,y,w,h,col,e=ink):d.ellipse((x-w,y-h,x+w,y+h),col,e)
    def poly(p,col):d.polygon(p,col,ink)
    def save(name):im.save(out/(name+'.png'))
    def plant(x,y):
        for z in (-1,1):oval(x+z*3,y-7,3,5,mint,deep)
        oval(x,y-11,2,4,deep);poly([(x-5,y-5),(x+5,y-5),(x+3,y+1),(x-3,y+1)],red)
    im=d=None
    for t in ('day','night','rain'):
        sheet()
        wall,sky,floor=('#FFE1B3','#8DD7DA','#E9AC76') if t=='day' else ('#F4C5A4','#89ACC2','#C58E75') if t=='rain' else ('#B48590','#3B416B','#A26658')
        rect(0,0,192,116,wall)
        for i in range(5,192,9):rect(i,1,2,72,'#F8BD8F' if t!='night' else '#C69192',None)
        rect(0,74,192,42,floor)
        for j in range(77,116,9):
            rect(0,j,192,1,oak,None)
            for x in range(j%3*12+(j%2)*26,192,52):rect(x,j,1,9,oak,None)
        rect(0,70,192,6,oak);rect(0,71,192,2,birch,None)
        rect(61,7,71,49,oak);rect(64,10,65,42,sky)
        oval(112,21,7,7,gold if t=='day' else light,None)
        for x,y in ((73,26),(98,33),(119,39)):
            if t=='night':rect(x,y,2,2,light,None)
            else:
                oval(x,y,8,2,light,None);oval(x+1,y-1,4,3,light,None)
        for x in range(68,128,9):
            oval(x,49,4,5+x%4,deep,None)
        if t=='rain':
            for x in range(66,128,5):d.line((x,12+x%23,x-2,19+x%23),'#D1EFFF')
        rect(94,10,4,43,birch);rect(64,29,65,3,birch)
        for x in (58,121):
            poly([(x,6),(x+14,6),(x+9,34),(x+14,54),(x,54)],mint)
            rect(x+1,34,9,3,gold)
        rect(56,53,81,5,birch);plant(119,52)
        # desk, lamp, books and framed paw
        rect(140,49,45,6,birch)
        for x in (143,178):rect(x,54,4,26,oak)
        rect(147,55,31,9,oak);rect(160,58,5,2,gold)
        for i,color in enumerate((red,deep,light)):rect(165+i%2*2,45-4*i,16,4,color)
        rect(151,30,2,18,ink);poly([(147,27),(157,27),(161,37),(143,37)],gold)
        rect(146,46,12,3,red)
        rect(14,10,28,22,birch);rect(16,12,24,18,light)
        oval(27,23,4,3,red,None)
        for x in (22,27,32):oval(x,18-(x==27)*2,2,2,red,None)
        # scratching post
        rect(19,44,8,40,birch)
        for j in range(46,83,4):rect(20,j,6,1,oak,None)
        rect(6,40,34,6,red);rect(8,80,33,6,oak)
        d.line((36,46,36,58),ink);oval(36,60,3,3,gold)
        # toy box & bowls
        oval(167,80,7,7,pink);oval(177,82,6,6,gold)
        rect(156,82,30,14,mint);rect(154,80,34,5,deep);rect(168,86,6,5,light)
        for x,col in ((17,'#8AD5EC'),(38,oak)):
            rect(x-9,94,18,7,red);oval(x,94,9,3,col);rect(x-5,93,6,1,light,None)
        save(t)
    for n,color in enumerate((red,deep,'#9376B5')):
        sheet()
        oval(96,99,54,13,color);oval(96,98,49,11,color,light)
        for x in range(53,146,6):rect(x,100,3,1,light,None)
        oval(96,91,34,12,oak);oval(96,89,32,10,pink if n==0 else mint if n==1 else '#DDADDF')
        oval(96,87,27,8,light,oak)
        if n==1:plant(52,89)
        if n==2:
            for x in (53,139):rect(x,56,3,33,birch)
            rect(51,54,93,4,gold)
            for x in range(56,140,12):poly([(x,58),(x+8,58),(x+4,65)],pink)
        save('bed'+str(n))
    for n in range(1,9):
        sheet(80,80)
        if n==1:
            for z in (-1,1):poly([(40,56),(40+z*12,49),(40+z*11,63)],red)
            oval(40,56,4,4,gold)
        if n==2:
            rect(21,52,38,5,red);oval(40,60,6,6,gold);rect(34,59,13,2,oak);oval(40,62,1,1,ink)
        if n==3:
            for x in (29,53):
                for j in range(2):d.ellipse((x-10+j,26+j,x+10-j,43-j),None,ink)
                rect(x-6,29,3,2,light,None)
            rect(39,32,5,2,ink)
        if n in (4,5,6,8):
            color={4:gold,5:'#8C92D9',6:red,8:'#62548F'}[n]
            if n==4:
                oval(40,13,13,11,gold);oval(40,16,6,2,red)
                for x in (34,46):rect(x,11,2,3,ink)
            else:
                poly([(18,20),(33,1),(51,3),(63,14),(49,11),(55,21)],color)
                oval(61,13,4,4,light);oval(38,10,3,3,gold)
            rect(15,19,48,6,light if n!=8 else color)
            if n==8:poly([(39,54),(58,51),(69,72),(14,72),(24,51)],color);oval(40,58,4,4,gold)
        if n==7:
            rect(5,44,19,26,deep);rect(6,45,17,11,mint);rect(12,53,5,6,gold)
        save('wear'+str(n))
if __name__=='__main__':build()
