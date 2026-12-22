from sprites import *
import zipfile,io
def build():
    target=root/'assets/studio'
    im=Image.new('RGBA',(48,48))
    d=ImageDraw.Draw(im)
    d.ellipse((2,32,45,44),leaf,ink)
    d.rectangle((7,23,40,37),honey,ink)
    d.rectangle((8,29,39,32),rose)
    d.ellipse((7,18,40,29),white,ink)
    for u in (14,24,34):
        d.rectangle((u-1,13,u+1,22),sky,ink)
        d.polygon([(u,6),(u-3,10),(u,14),(u+3,10)],gold,red)
    im.save(target/'cake.png')
    for j in range(7):
        im=Image.new('RGBA',(24,24));d=ImageDraw.Draw(im)
        def box(x,y,r,b,col):d.rectangle((x,y,r,b),col,ink)
        def oval(x,y,r,c):d.ellipse((x-r,y-r,x+r,y+r),c,ink)
        if j==0:
            box(5,9,19,21,white);d.polygon([(1,11),(12,2),(23,11)],fur,ink);box(10,14,14,21,honey)
        if j==1:
            oval(12,15,6,fur)
            for x,y in [(4,9),(9,5),(15,5),(20,9)]:oval(x,y,2,honey)
        if j==2:
            box(4,6,20,19,leaf);box(2,12,22,19,jade);box(4,11,11,15,white);box(12,11,20,15,cream)
            for x in (5,17):box(x,19,x+2,21,shadow)
        if j==3:
            box(3,5,21,21,white);box(3,5,21,9,red)
            for x in (7,16):box(x,2,x+1,7,ink)
            d.line([(8,14),(11,17),(16,12)],jade,2)
        if j==4:
            d.polygon([(2,4),(21,4),(21,17),(11,17),(6,21),(6,17),(2,17)],sky,ink)
            for x in (7,12,17):box(x,10,x+1,11,ink)
        if j==5:
            oval(11,12,9,cream)
            for x,y,c in [(7,9,red),(13,7,gold),(16,13,jade)]:oval(x,y,2,c)
            d.line([(9,21),(20,9)],ink,3);d.line([(10,20),(20,10)],honey,1)
        if j==6:
            for y,x in [(6,9),(12,16),(18,6)]:box(3,y,21,y+1,ink);oval(x,y,3,leaf)
        im.save(target/f'nav{j}.png')
    for j in range(6):
        if j==0:im=Image.open(out/'idle_0.png')
        else:
            with zipfile.ZipFile(root/'assets/workshop'/('snowdrop.milipack' if j==1 else f'friend{j}.milipack')) as z:
                im=Image.open(io.BytesIO(z.read('idle_0.png')))
        im.save(target/f'portrait{j}.png')
if __name__=='__main__':build()
