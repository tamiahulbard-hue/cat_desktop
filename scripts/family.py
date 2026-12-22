"""Four hand-shaped companions, sampled from the same articulated rig."""
from sprites import *
import io,zipfile
def build():
    sheet=Image.new('RGBA',(96*5,96*4),'#FFEBCB')
    for j,(name,base,accent) in enumerate([('黑糖','#454057','#776B90'),('布丁','#EE984B','#F7C585'),('栗子','#D0916A','#F5CB92'),('云朵','#FFF7EA','#C8D7E9')]):
        spec=dict(format=1,name=name,actions={})
        with zipfile.ZipFile(root/f'artifacts/drawing/friend{j+2}.milipack','w') as z:
            def put(path,data):z.writestr(zipfile.ZipInfo(path,(2026,1,1,0,0,0)),data,compress_type=zipfile.ZIP_DEFLATED)
            for a in names:
                frames=[];heads=[]
                take=range(5) if a=='look' else (0,1,3,4,5,7)
                for i in take:
                    im,h,paws=render(a,i,5 if a=='look' else 8)
                    x,y=h[0]+28,h[1]+23
                    c=round(3*math.cos(i*math.pi/4))
                    if j==0:
                        table={Image.new('RGB',(1,1),k).getpixel((0,0)):Image.new('RGB',(1,1),v).getpixel((0,0)) for k,v in [(fur,base),(honey,accent),(cream,'#9881A4'),(shadow,'#39304F'),(lite,'#B4AAC3')]}
                        px=im.load()
                        for u in range(96):
                            for v in range(96):
                                p=px[u,v]
                                if p[:3] in table:px[u,v]=(*table[p[:3]],p[3])
                    else:
                        if a=='walk':
                            y+=round(math.sin(i*math.pi/2)*(j+1))
                            x+=round(math.cos(i*math.pi/4)*(4-j))
                            paws=[[u+round(c*(1 if k<2 else -1)*j*.6),v] for k,(u,v) in enumerate(paws)]
                            h=[x-28,y-23,56,44]
                        im=Image.new('RGBA',(96,96))
                        d=ImageDraw.Draw(im)
                        def oval(x,y,r,s,color,edge=ink):d.ellipse((x-r,y-s,x+r,y+s),color,edge,width=2)
                        # redraw silhouette of tail, head, muzzle and ears
                        if a:
                            d.rectangle((0,13,17,83),(0,0,0,0))
                            oval(19,65+c,9 if j!=2 else 6,10,base)
                            if j==3:oval(18,56+c,11,10,white);oval(24,49+c,9,9,white)
                            if j==1:
                                d.line([(30,70),(14,58),(12+c*2,41)],ink,10)
                                d.line([(30,70),(14,58),(12+c*2,41)],base,6)
                            oval(43,67,26,18,base)
                            if a not in ('sleep','nap','dream','curl','doze','fishdream'):
                                for u,v in paws:
                                    d.line([(max(29,min(58,u)),66),(u,v)],ink,10)
                                    d.line([(max(29,min(58,u)),66),(u,v)],base,7)
                            for k,(u,v) in enumerate(paws):
                                if a not in ('sleep','nap','dream','curl','doze','fishdream'):oval(u,v,6,5,white)
                            for s in (-1,1):
                                u=x+20*s
                                if j==2:
                                    oval(u,y-20,11,11,base);oval(u,y-20,6,6,rose,None)
                                else:
                                    d.polygon([(x+s*9,y-12),(u+s*6,max(0,y-32+s*c)),(u+s*8,y-2)],base,ink,2)
                                    d.polygon([(x+s*14,y-12),(u+s*5,max(2,y-25+s*c)),(u+s*5,y-9)],blush)
                            oval(x,y,30,22,base)
                            if j==3:
                                for s in (-1,1):
                                    for dy in (-10,0,8):oval(x+s*24,y+dy,8,8,white,accent)
                                oval(x,y,25,20,white,None)
                            if j==1:oval(x,y,6,19,white,None)
                            for s in (-1,1):
                                oval(x+s*12,y+9,14,10,white,None)
                                oval(x+s*20,y+8,5,3,rose,None)
                                u=x+s*12+(i==2)*2-(i==1)*2
                                if a in ('pet','sleep','nap','dream','doze','curl','fishdream') or a=='blink' and i in (1,3):
                                    d.line([(u-4,y+1),(u,y+3),(u+4,y+1)],ink,2)
                                else:
                                    oval(u,y,4,5,ink);oval(u-1,y-2,1,1,shine,None)
                            oval(x,y+5,4 if j!=2 else 2,3,ink if j!=2 else rose)
                            d.line([(x-6,y+10),(x-4,y+12),(x,y+9),(x+4,y+12),(x+6,y+10)],ink,2)
                            if j==2:d.rectangle((x-2,y+12,x+2,y+16),white,ink)
                            if a in ('pet','bunting','dance'):d.polygon([(7,15+c),(13,9+c),(17,13+c),(20,9+c),(26,15+c),(17,24+c)],rose,red)
                            if a in ('eat','read','gift','ball','share','hug','boxin','reel','sketch','nibble','pillow'):
                                src=render(a,i,8)[0];im.alpha_composite(src.crop((24,61,90,90)),(24,61))
                    file=f'{a}_{i}.png'
                    buf=io.BytesIO();im.save(buf,format='PNG');put(file,buf.getvalue())
                    frames.append(file);heads.append(h)
                    samples=['idle','walk','pet','read','sleep']
                    if a in samples and i==1:sheet.alpha_composite(im,(samples.index(a)*96,j*96))
                spec['actions'][a]=dict(frames=frames,heads=heads,durationMs=[dict(idle=310,sleep=550,walk=135,blink=72).get(a,160)]*len(frames),loop=a in ('idle','walk','sleep','climb','fall','lift','read','look'))
            put('pack.json',json.dumps(spec,ensure_ascii=False).encode())
    sheet.save(root/'docs/family.png')
if __name__=='__main__':build()
