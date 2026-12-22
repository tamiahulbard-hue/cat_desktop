"""Six original postcard landscapes at the native room resolution."""
from sprites import root,ink,cream,white,gold,sky,leaf,rose,honey,jade,red,berry
from PIL import Image,ImageDraw
from random import Random
def build():
    rng=Random(5842)
    sheet=Image.new('RGB',(576,232))
    for i,(top,bottom) in enumerate([('#98dabe','#437755'),('#74c6eb','#1e97b6'),('#719bc9','#e8f9fe'),('#ffb998','#996d82'),('#282949','#504782'),('#d5ab7d','#88725f')]):
        im=Image.new('RGB',(192,116),top)
        d=ImageDraw.Draw(im)
        def box(x,y,w,h,c):d.rectangle((x,y,x+w-1,y+h-1),c)
        def circle(x,y,r,c):d.ellipse((x-r,y-r,x+r,y+r),c)
        def tri(x,y,r,h,c):d.polygon([(x-r,y),(x,y-h),(x+r,y)],c)
        def pine(x,y,n):
            box(x-2,y-n,4,n,ink)
            for a in range(3):
                tri(x,y-n//4-a*n//5,n//3-2*a,n//2,jade)
                tri(x-1,y-n//4-a*n//5-3,n//3-3-2*a,n//2,white if i==2 else leaf)
        circle(135,31,16,white if i==4 else '#fff0ae')
        if i!=4:
            for x,y in [(12,26),(98,16),(160,40)]:
                for k in range(4):circle(x+k*6,y-rng.randint(0,3),rng.randint(4,7),white)
                box(x-6,y+3,33,4,white)
        for n in range(-8,212,17):
            tri(n,79,49,rng.randint(18,42),['#76b79b','#5ca8ac','#99bbdd','#dc827f','#444674','#b68567'][i])
        box(0,72,192,44,bottom)
        if i in (0,2):
            if i==2:
                for x,h in [(155,52),(94,61),(28,44)]:
                    tri(x,78,54,h,'#6174a6');tri(x,78-h//2,27,h//2,white)
                    d.polygon([(x,78-h),(x-4,78-h//2),(x+27,78-h//2)],'#cbdbed')
            else:
                d.polygon([(95,72),(115,72),(96,89),(141,116),(57,116),(83,90)],'#f8d494')
            for x in (30,0,63,158,187,49,172):pine(x,80+rng.randint(0,21),rng.randint(35,67))
            for _ in range(40):
                x=rng.randrange(192);y=rng.randrange(81,116)
                if i==0 and 55<x<146:continue
                box(x,y,4,1,sky if i==2 else gold)
                box(x+1,y-2,2,3,white if i==2 else rose)
        if i in (1,4):
            for j in range(75):
                x=rng.randrange(192);y=rng.randrange(74,115)
                box(x,y,rng.randrange(2,15),1,rng.choice([sky,white,gold]))
            if i==1:
                d.polygon([(0,88),(140,110),(192,94),(192,116),(0,116)],'#fadd99')
                d.line([(0,86),(140,108),(191,92)],white,3)
                box(53,46,2,34,ink);tri(43,72,9,22,white);tri(61,72,6,15,red)
                d.polygon([(35,76),(72,76),(65,83),(40,83)],berry)
            else:
                for j in range(64):
                    x=rng.randrange(192);y=rng.randrange(67)
                    box(x-1,y,3,1,white);box(x,y-1,1,3,gold)
                for x,y,r in [(44,57,20),(111,86,33),(174,46,11)]:
                    d.polygon([(x-r,y),(x+r,y),(x,y+r)],ink)
                    box(x-r,y-3,2*r,4,leaf);pine(x,y-2,r)
        if i==3:
            for n in range(6):
                x=n*33;y=rng.randint(42,64)
                box(x,y,31,88-y,[cream,white,honey][n%3]);tri(x+15,y,19,15,berry)
                for a in (4,19):
                    box(x+a,y+4,7,9,ink);box(x+a+1,y+5,5,7,gold)
                box(x+11,72,10,16,jade)
            for y in (96,101):box(0,y,192,2,ink)
            box(65,65,58,29,red);box(61,62,66,4,berry);box(65,81,58,4,cream)
            for x in range(70,122,11):box(x,68,8,10,sky)
            for x in (73,114):circle(x,94,4,ink)
        if i==5:
            for x,y in [(12,23),(47,26),(122,15),(158,15)]:
                box(x,y,17,90-y,cream);box(x+10,y,6,90-y,'#a16e54')
                for k in range(y,91,10):box(x,k,17,1,'#bd8970')
                box(x-4,y,25,6,honey);box(x-5,88,27,5,honey)
            box(4,16,64,10,cream); box(114,8,70,11,cream)
            for x in [20,139,154]:
                for k in range(9):circle(x+k%2*4,k*5+12,3,jade)
            for x in range(0,190,21):box(x,101+rng.randint(-6,4),18,5,cream)
        im.save(root/f'assets/studio/map{i}.png')
        sheet.paste(im,(i%3*192,i//3*116))
    sheet.resize((1152,464),Image.Resampling.NEAREST).save(root/'docs/routes.png')
if __name__=='__main__':build()
