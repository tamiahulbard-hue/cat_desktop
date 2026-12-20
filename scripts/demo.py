"""Render the original character sequences on the room layers for the README."""
from pathlib import Path
from PIL import Image
import io,zipfile
root=Path(__file__).resolve().parents[1]
assets=root/'assets'
studio=assets/'studio'
def build():
    seq=[];dur=[]
    with zipfile.ZipFile(assets/'workshop/snowdrop.milipack') as pack:
        for theme,bed,cat,bunny in [
                ('day',0,'wave','blink'),('day',0,'pet','dance'),
                ('day',0,'butterfly','walk'),('rain',1,'read','read'),
                ('night',2,'yawn','pet'),('night',2,'sleep','sleep')]:
            for i in range(8):
                canvas=Image.open(studio/(theme+'.png')).convert('RGBA')
                canvas.alpha_composite(Image.open(studio/f'bed{bed}.png'))
                for x,figure in [(33,Image.open(assets/f'cats/mili/{cat}_{i}.png')),
                                 (95,Image.open(io.BytesIO(pack.read(f'{bunny}_{i}.png'))))]:
                    canvas.alpha_composite(figure.resize((64,64),0),(x,37))
                seq.append(canvas.convert('RGB').resize((576,348),0))
                dur.append(320 if cat=='sleep' else 150)
    seq[0].save(root/'docs/companions.gif',save_all=True,append_images=seq[1:],duration=dur,loop=0,disposal=2)
if __name__=='__main__':build()
