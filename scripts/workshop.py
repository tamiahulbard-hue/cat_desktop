"""Build the example resource pack using the same public format as community packs."""
from PIL import Image, ImageDraw
import io,json,zipfile,math
from pathlib import Path
root=Path(__file__).resolve().parents[1]
def build():
    dest=root/'assets/workshop'
    dest.mkdir(exist_ok=True)
    actions=json.loads((root/'assets/cats/mili/actions.json').read_text())
    spec=dict(format=1,name="雪团 · Snowdrop",personality="治愈",greeting="耳朵竖起来啦。今天想聊点什么？",actions={},furniture="meadow.png",accessory="flower.png")
    ink='#524455';white='#FFF9EC';pink='#F4A0A1';tan='#DEBBAB';sage='#5AA190';light='#AEE4B0'
    preview=Image.new('RGBA',(96*5,96),'#F9DBC1')
    with zipfile.ZipFile(dest/'snowdrop.milipack','w') as z:
        def store(file,content):
            entry=zipfile.ZipInfo(file,(2026,1,1,0,0,0))
            z.writestr(entry,content,compress_type=zipfile.ZIP_DEFLATED)
        def png(file):
            buf=io.BytesIO();im.save(buf,format='PNG');store(file,buf.getvalue())
        def oval(x,y,u,v,color,edge=ink):
            d.ellipse((x-u,y-v,x+u,y+v),color,edge,width=2)
        def flower(x,y):
            for dx,dy in [(0,-4),(0,4),(-4,0),(4,0)]:oval(x+dx,y+dy,3,3,'#FFEBF6',pink)
            oval(x,y,3,3,'#FFCB67','#D58A47')
        for act in actions[:47]:  # v1 packs support 512 frames
            a=act['id'];heads=[]
            for i,file in enumerate(act['frames']):
                im=Image.new('RGBA',(96,96));d=ImageDraw.Draw(im)
                angle=i*math.tau/len(act['frames']);s=round(math.sin(angle)*4);c=round(math.cos(angle)*3)
                x=50+round((act['heads'][i][0]-26)*.7)
                y=max(33,act['heads'][i][1]+26)
                sleepy=a in ('sleep','nap','dream')
                if sleepy:y=65+c//2
                oval(19,69+s,9,9,white)
                oval(43,(y+86)//2,25,(86-y)//2,tan)
                oval(44,(y+84)//2,23,(82-y)//2,white,None)
                for j,(u,v) in enumerate(act['paws'][i]):
                    if not sleepy:oval(u,v,7,5,white)
                for sign in (-1,1):
                    u=x+sign*11
                    if sleepy:oval(u+sign*8,y-14,17,7,white)
                    else:
                        u+=sign*c
                        oval(u,y-16,8,16+s*sign//2,white)
                        oval(u,y-17,4,11+s*sign//2,pink,None)
                oval(x,y+6,26,20,white)
                for sign in (-1,1):
                    u=x+sign*11
                    if sleepy or a in ('pet','nuzzle','dance') or a=='blink' and i in (1,2):
                        d.line([(u-4,y+8),(u,y+6),(u+4,y+8)],ink,2)
                    else:
                        oval(u,y+6,4,5,ink);oval(u-1,y+4,1,1,white,None)
                    oval(x+sign*18,y+12,4,2,pink,None)
                oval(x,y+10,2,2,pink,None)
                d.line([(x-4,y+13),(x-2,y+15),(x,y+13),(x+2,y+15),(x+4,y+13)],ink,2)
                if a=='read':
                    d.polygon([(31,63),(53,67),(75,63),(75,82),(53,86),(31,82)],sage,ink)
                    d.line([(53,66),(65+s,59),(53,70)],white,3)
                if a=='eat':
                    d.polygon([(36,72),(68,72),(59,86),(43,86)],'#EB8945',ink)
                if a in ('gift','dance','butterfly','pet'):flower(14,26+s)
                if a in ('knead','wave','wash','lick','rub','scratch','groom'):oval(x+15+s,y+14+c,6,6,white)
                heads.append([x-24,y-14,48,40])
                png(file)
                sample=['idle','walk','pet','read','sleep']
                if i==1 and a in sample:preview.alpha_composite(im,(96*sample.index(a),0))
            spec['actions'][a]=dict(frames=act['frames'],durationMs=act['durationMs'],loop=act['loop'],heads=heads)
        im=Image.new('RGBA',(192,116));d=ImageDraw.Draw(im)
        oval(96,95,54,14,sage);oval(96,92,51,12,light)
        for x in (48,58,132,146):flower(x,94)
        png('meadow.png')
        im=Image.new('RGBA',(80,80));d=ImageDraw.Draw(im);flower(19,26);png('flower.png')
        store('pack.json',json.dumps(spec,ensure_ascii=False).encode())
    preview.resize((960,192),0).save(root/'docs/snowdrop.png')
if __name__=='__main__':build()
