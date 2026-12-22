"""Souvenirs. Keys are ten times the route index plus the find index."""
from habitat import *
def build():
    for key in [0,1,2,10,11,12,20,21,22,30,31,32,40,41,50,51,52]:
        im=Image.new('RGBA',(40,40))
        d=ImageDraw.Draw(im)
        def p(points,c):d.polygon(points,c,ink,2)
        def o(x,y,a,b,c):d.ellipse((x-a,y-b,x+a,y+b),c,ink)
        if key==0:
            for y in range(5,33,6):
                for x in range(10+abs(17-y)//2,31-abs(17-y)//2,7):
                    o(x,y+3,5,6,honey if x%2 else shadow)
            d.line((22,2,20,8),ink,3)
        if key==1:im=icon(15)
        if key==2:
            p([(3,34),(10,13),(36,5),(27,27)],leaf)
            d.line((5,34,30,10),jade,3)
        if key==10:im=icon(60)
        if key==11:
            p([(16,4),(24,4),(24,12),(30,15),(30,35),(10,35),(10,15),(16,12)],sky)
            d.rectangle((15,3,25,7),honey,ink);d.rectangle((13,19,27,31),white,ink);d.line((14,20,20,25,26,20),berry)
        if key in (12,40):
            points=[]
            for j in range(10):
                t=j*math.pi/5-math.pi/2;r=9 if j%2 else 19
                points.append((20+round(r*math.cos(t)),20+round(r*math.sin(t))))
            p(points,rose if key==12 else gold);o(19,17,3,2,white)
        if key==20:
            for x,y in [(0,17),(17,0),(12,12),(-12,12)]:d.line((20-x,20-y,20+x,20+y),sky,5);d.line((20-x,20-y,20+x,20+y),white,2)
        if key==21:
            p([(4,14),(13,4),(27,4),(36,14),(20,36)],sky)
            d.line([(5,14),(36,14),(24,14),(20,34),(16,14),(23,5)],white,2)
        if key==22:
            d.rectangle((6,4,18,34),red,ink);d.rectangle((3,5,37,15),rose,ink)
            for y in (20,24,30):d.line((7,y,17,y),white,2)
        if key==30:
            d.rectangle((2,7,38,32),cream,ink);d.rectangle((26,10,34,17),jade,ink);d.line((7,15,20,15),ink);d.line((7,21,29,21),ink)
        if key==31:im=icon(36)
        if key==32:im=icon(41)
        if key==41:im=icon(47)
        if key==50:
            p([(5,33),(7,14),(16,4),(26,6),(32,17),(35,34)],'#a09492')
            d.line([(18,10),(24,16),(14,22),(21,28),(27,25)],cream,3)
        if key==51:im=icon(63)
        if key==52:
            p([(14,5),(26,5),(37,34),(3,34)],berry);o(20,11,6,4,gold);d.line((11,29,29,29),cream,3)
        im.save(studio/f'find{key}.png')
if __name__=='__main__':build()
