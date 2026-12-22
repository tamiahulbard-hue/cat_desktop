"""Original 24 px ambient animation strips with four poses each."""
from PIL import Image, ImageDraw
from sprites import root,ink,leaf,jade,gold,rose,white,sky,red,berry,honey
def build():
    names='Sprout Butterfly Sun Moon Glow Leaf Snow Umbrella Puddle Lantern Cake Pumpkin Stocking Print'.split()
    board=Image.new('RGB',(4*26,len(names)*26),'#243354')
    for row,name in enumerate(names):
        for i in range(4):
            im=Image.new('RGBA',(24,24))
            d=ImageDraw.Draw(im)
            s=[0,1,2,1][i]
            def e(x,y,w,h,c,o=ink): d.ellipse((x-w,y-h,x+w,y+h),c,o)
            def star(x,y,r,c=white):
                d.line((x-r,y,x+r,y),c)
                d.line((x,y-r,x,y+r),c)
            if name=='Sprout':
                e(12,21,9,2,jade)
                d.line((12,20,11+s,7-s),leaf,2)
                e(7,11-s,5,3,leaf,jade);e(16+s,8,4,4,'#cee978',jade)
                d.line((6,10,12,13),jade);d.line((18,7,12,13),jade)
            if name=='Butterfly':
                for side in (-1,1):
                    e(12+side*(5-s),9,5-s,6,'#efaacb')
                    e(12+side*(4-s),16,4-s,4,rose)
                    e(12+side*(6-s),8,1,2,white,white)
                    d.line((12,9,12+side*3,3),ink)
                e(12,13,1,5,berry)
            if name=='Sun':
                for x,y in [(1,1),(-1,1),(1,-1),(-1,-1),(0,1),(0,-1),(1,0),(-1,0)]:
                    r=(7 if x*y else 9)+s
                    d.line((11+6*x,11+6*y,11+x*r,11+y*r),honey,2)
                e(11,11,7,7,gold);d.arc((6,5,17,17),190,275,white,2)
            if name=='Moon':
                e(10,12,9,9,white,honey); e(14,9,8,8,(0,0,0,0),(0,0,0,0))
                star(15,8,s+1,gold);star(20,15,2-s)
            if name=='Glow':
                e(12,13,8+s,8+s,(179,240,91,45),None)
                for a in (-1,1):e(12+a*4,9+s,4,2,sky)
                e(12,14,3+s,3+s,'#ddff70',jade);star(12,14,s+1)
            if name=='Leaf':
                d.polygon([(3,18),(5,12),(1,7),(9,9),(13,1+s),(15,8),(22,6+s),(19,13),(22,15),(14,18),(11,22)],'#eb6339',ink)
                d.line((2,22,12+s,11,16,10),gold,2)
            if name=='Snow':
                for a,b in [(0,1),(1,1),(1,0),(1,-1)]:
                    r=(5 if a*b else 7)+s
                    d.line((12-a*r,12-b*r,12+a*r,12+b*r),sky,3)
                    d.line((12-a*r,12-b*r,12+a*r,12+b*r),white)
            if name=='Umbrella':
                d.line((12,2,12,20,16,20,16,17),ink,2)
                d.pieslice((1,3,22,21),180,360,red,ink);d.pieslice((7,3,16,21),180,360,rose,ink)
                for x in [2,8,16,21]:d.line((x,(i*4+x)%14,x-1,(i*4+x)%14+2),sky)
            if name=='Puddle':
                e(12,17,11,4,sky,jade); e(10,16,2+2*i,1+i//2,None,white)
                d.line((11,4+i*3,10,6+i*3),sky,2)
            if name=='Lantern':
                d.rectangle((10,1,13,23),gold)
                e(12,10,9,8,red);e(12,10,5,8,rose,berry);star(12,10,2+s,gold)
            if name=='Cake':
                e(11,15,10,7,honey);e(11,11,10,7,gold);e(11,11,7,5,honey);star(11,11,3,white);star(19,4,s+1)
            if name=='Pumpkin':
                d.line((10,6,13,1,16,2),leaf,3)
                for x in (7,16,12):e(x,13,6,8,'#f58b34')
                for x in (7,14):d.polygon([(x,13),(x+2,9),(x+4,13)],ink)
                d.arc((8,12,16,16+s),10,160,ink,2)
            if name=='Stocking':
                d.polygon([(10,3),(20,3),(20,18),(12,22),(3,22),(2,16),(10,13)],red,ink)
                d.rectangle((8,2,21,7),white,ink);star(15,13,s+1)
            if name=='Print':
                e(11,15,5,4,sky,white)
                for x,y in [(4,9),(9,6),(14,6),(19,9)]:e(x,y,2,2,sky,white)
                im.putalpha(im.getchannel('A').point(lambda a:a*(4-i)//4))
            im.save(root/f'assets/studio/fx{name}{i}.png')
            board.paste(im,(i*26,row*26),im)
    board.resize((208,len(names)*52),Image.Resampling.NEAREST).save(root/'docs/seasons.png')
if __name__=='__main__':build()
