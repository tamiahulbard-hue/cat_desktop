from PIL import Image,ImageDraw
from sprites import root,ink,honey,fur,shadow,lite,berry,rose,red,leaf,jade,white,sky,cream,gold
def build():
    for j in range(6):
        im=Image.new('RGBA',(32,32))
        d=ImageDraw.Draw(im)
        def e(x,y,r,h,c):d.ellipse((x-r,y-h,x+r,y+h),c,ink)
        if j==0:
            d.line([(1,28),(8,26),(16,30),(20,21)],berry,2)
            e(17,16,12,12,berry);e(17,15,11,11,rose)
            for k in range(3):d.line([(7+3*k,16+4*k),(18+3*k,6+3*k)],red,2)
            d.line([(10,9),(22,23)],white,2)
        if j==1:
            d.polygon([(2,10),(17,5),(29,11),(26,27),(6,27)],shadow,ink)
            d.rectangle((3,14,28,28),honey,ink);d.rectangle((14,15,18,27),lite)
            d.polygon([(1,9),(16,14),(10,19),(0,15)],lite,ink);d.polygon([(30,9),(16,14),(23,19),(31,14)],lite,ink)
        if j==2:
            e(16,16,6,6,red);e(16,16,3,3,white)
            for x,y in [(8,16),(24,16),(16,8),(16,24)]:d.line([(x,y),(2*x-16,2*y-16)],rose,2)
        if j==3:
            d.polygon([(2,10),(13,16),(2,23)],gold,ink);e(19,16,10,7,fur);e(24,15,1,1,ink);d.arc((12,10,21,21),-80,80,cream,2)
        if j==4:
            for s in (-1,1):e(16+s*7,12,6,9,sky);e(16+s*6,23,4,5,leaf);e(16+s*8,11,2,3,white)
            e(16,16,2,6,jade)
        if j==5:
            for s in (-1,1):e(16+s*9,6,4,4,honey);e(16+s*8,25,5,5,honey)
            e(16,22,7,8,fur);e(16,12,11,9,honey);e(16,15,5,4,white)
            for s in (-1,1):e(16+s*5,11,1,1,ink)
            e(16,14,2,1,ink);d.line([(10,21),(21,21)],red,2)
        im.save(root/f'assets/studio/toy{j}.png')
if __name__=='__main__':build()
