"""Build the bundled offline catalog from the project's original art."""
from sprites import root
import json, zipfile, hashlib
from PIL import Image
def build():
    assets=root/'assets'
    dest=assets/'community'
    dest.mkdir(exist_ok=True)
    items=[]
    def entry(name,title,kind,preview,spec=None,files=None):
        target=dest/f'{name}.milipack'
        if spec:
            with zipfile.ZipFile(target,'w') as pack:
                def put(path,b):pack.writestr(zipfile.ZipInfo(path,(2026,1,1,0,0,0)),b,compress_type=zipfile.ZIP_DEFLATED)
                put('pack.json',json.dumps(dict(format=1,name=title,**spec),ensure_ascii=False).encode())
                for src in files:put(src.name,src.read_bytes())
        else:target.write_bytes((assets/'workshop/snowdrop.milipack').read_bytes())
        pic=dest/f'{name}.png'
        with Image.open(preview) as im:
            thumb=Image.new('RGBA',(96,96))
            im.thumbnail((96,96),Image.Resampling.NEAREST)
            thumb.alpha_composite(im.convert('RGBA'),((96-im.width)//2,(96-im.height)//2))
            thumb.save(pic)
        def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
        items.append(dict(id=name,title=title,author='MiliDesk',type=kind,license='CC BY 4.0',version='1.0.0',minimum='2.9.0',
            file=target.name,size=target.stat().st_size,sha256=digest(target),preview=pic.name,previewHash=digest(pic)))
    studio=assets/'studio'
    cat=assets/'cats/mili'
    entry('snowdrop','Snowdrop','pet',studio/'portrait1.png')
    frames=[cat/f'wave_{j}.png' for j in range(8)]
    entry('hello','Hello Mili','animation',frames[2],dict(actions=dict(idle=dict(frames=[x.name for x in frames],durationMs=[135]*8,loop=True))),frames)
    entry('ribbon','Cherry ribbon','wear',studio/'wear1.png',dict(accessory='wear1.png'),[studio/'wear1.png'])
    entry('garden','Garden cushion','furniture',studio/'bed1.png',dict(furniture='bed1.png'),[studio/'bed1.png'])
    (dest/'index.json').write_text(json.dumps(items,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
if __name__=='__main__':build()
