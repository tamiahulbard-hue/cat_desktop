"""Audit source sprites and render motion previews without capturing the desktop."""
from pathlib import Path
from PIL import Image
from io import BytesIO
import zipfile,json,hashlib

root=Path(__file__).resolve().parents[1]
if __name__=='__main__':
    actions=['idle','walk','turn','jump','land','pet','eat','sleep']
    board=Image.new('RGB',(8*96,96*len(actions)),'#ffead5')
    demo=[]
    lineup=Image.new("RGB",(6*96,4*96),"#ffead5")
    for kind in range(12):
        with zipfile.ZipFile(root/f'assets/pets/{kind}.zip') as z:
            unique=set()
            clips=json.loads(z.read('index.json'))
            total=0
            for a in clips:
                name=a['id']
                images=[]
                for frame,duration,h in zip(a['frames'],a['durationMs'],a['heads'],strict=True):
                    im=Image.open(BytesIO(z.read(frame))).convert('RGBA')
                    assert im.size==(96,96) and im.getbbox() and 25<=duration<=800
                    assert im.getpixel((0,0))[3]==0 and h[2]>0 and h[3]>0
                    assert 0<=h[0]+h[2]/2<96 and 0<=h[1]+h[3]/2<96
                    images.append(im)
                    unique.add(hashlib.sha256(im.tobytes()).digest())
                    total+=1
                if name==("knead" if kind==0 else "signature") or name=="walk":
                    row=kind//6+(2 if name=="walk" else 0)
                    pic=images[len(images)//2]
                    lineup.paste(pic,(96*(kind%6),96*row),pic)
                if kind==0 and name in actions:
                    for x in range(8):
                        im=images[round(x*(len(images)-1)/7)]
                        board.paste(im,(96*x,96*actions.index(name)),im)
                    if name in ('idle','pet','eat','sleep'):
                        for im,duration in zip(images,a['durationMs']):
                            canvas=Image.new('RGB',(96,96),'#ffead5')
                            canvas.paste(im,(0,0),im)
                            demo.append((canvas.resize((288,288),0),duration))
            print(kind,len(clips),total,len(unique))
    lineup.resize((1152,768),0).save(root/'docs/signatures.png')
    board.save(root/'docs/motion.png')
    demo[0][0].save(root/'docs/mili.gif',save_all=True,append_images=[x for x,t in demo[1:]],duration=[t for x,t in demo],loop=0,disposal=2)
