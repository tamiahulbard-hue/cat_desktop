"""Recreate the twelve embedded animation archives and local sound cues."""
from sprites import root, out, build
import json, zipfile, math, wave, struct
import rabbit, family, animals
from gestures import gesture
from io import BytesIO
from PIL import Image

def bundles():
    dest=root/'assets/pets'
    dest.mkdir(exist_ok=True)
    actions=json.loads((out/'actions.json').read_text())
    for i in range(12):
        with zipfile.ZipFile(dest/f'{i}.zip','w') as target:
            def put(name,data):
                target.writestr(zipfile.ZipInfo(name,(2026,1,1,0,0,0)),data,compress_type=zipfile.ZIP_DEFLATED)
            if i==0:
                clips={a['id']:a for a in actions}
                for a in actions:
                    for fn in a['frames']:put(fn,(out/fn).read_bytes())
            else:
                name='snowdrop' if i==1 else f'friend{i}'
                with zipfile.ZipFile(out.parent/f'{name}.milipack') as z:
                    clips=json.loads(z.read('pack.json'))['actions']
                    for key,a in list(clips.items())+[("signature",dict(clips["sit"]))]:
                        a.update(id=key,feet=[48,88],paws=[],next='idle')
                        original=a['frames']
                        if key=='signature':
                            clips[key]=a
                            a['frames']=[f'signature_{j}.png' for j in range(len(original))]
                        for j,fn in enumerate(original):
                            im=Image.open(BytesIO(z.read(fn))).convert('RGBA')
                            gesture(im,a['heads'][j],i,key,j,len(original))
                            if key=='signature' and i==9:
                                a['heads']=list(a['heads'])
                                a['heads'][j]=[27,32,40,40]
                            buf=BytesIO();im.save(buf,'PNG')
                            put(a['frames'][j],buf.getvalue())
            put('index.json',json.dumps(list(clips.values()),separators=(',',':')).encode())

if __name__=='__main__':
    build()
    rabbit.build()
    family.build()
    animals.build()
    bundles()
    audio = root / 'assets/audio'
    audio.mkdir(exist_ok=True)
    for name, notes in dict(pet=[71,75,70,74],eat=[485,320,450],land=[162,103]).items():
        length = dict(pet=.17, eat=.09, land=.065, bell=.2)[name]
        with wave.open(str(audio/(name+'.wav')),'wb') as wav:
            wav.setparams((1,2,22050,0,'NONE','NONE'))
            for freq in notes:
                for n in range(int(22050*length)):
                    t=n/22050
                    phase=math.tau*freq*t
                    pulse=.55+.45*math.sin(math.tau*24*t) if name=='pet' else 1
                    env=math.sin(math.pi*t/length)**1.5
                    val=env*pulse*(math.sin(phase)+.25*math.sin(phase*2))
                    wav.writeframesraw(struct.pack('<h',int(val*2350)))
