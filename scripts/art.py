"""Mili's hand-authored pixel poses. Python 3 + Pillow 12."""
from pathlib import Path
from PIL import Image, ImageDraw
import math, json, sys, wave, struct

root = Path(__file__).resolve().parents[1] / 'assets'
out = root / 'cats/mili'
out.mkdir(parents=True, exist_ok=True)
ink, orange, sun, white, pink, eye, rust, blush, cream, mint, jade, red, gold, paper, blue, shadow = (
    '#'+v for v in '493631 E99353 FFD28B FFF3DC F29B97 352E32 B85B37 F7BA93 EBC6A0 80C8B6 357678 E86552 F5BA42 FFFFF1 5981AF D59562'.split())
actions = dict(idle=4, blink=3, walk=8, turn=3, look=5, lift=3, fall=2,
               land=4, climb=6, vault=5, sleep=4, stretch=6, pet=4, eat=6,
               lick=6, ball=8, read=4, sad=4)
if '--prototype' in sys.argv:
    actions = dict(idle=4, blink=3)
manifest = []
atlas = Image.new('RGBA', (48*8, 48*len(actions)), '#F2E2CD')
for row, (a, count) in enumerate(actions.items()):
    frames, heads, paws = [], [], []
    for i in range(count):
        im = Image.new('RGBA', (48,48))
        d = ImageDraw.Draw(im)
        def oval(x,y,w,h,c,edge=ink):
            d.ellipse((x,y,x+w-1,y+h-1),c,edge)
        def box(x,y,w,h,c):
            d.rectangle((x,y,x+w-1,y+h-1),c)
        def stroke(points,c=ink,w=1):
            d.line(points,c,w)
        def poly(points,c):
            d.polygon(points,c,ink)
        s = math.sin(i*math.tau/count)
        step = round(s*3)
        breath = [0,-1,-1,0][i%4]
        x,y = 27, 21+breath
        if a=='walk': x,y=28,21-(i%4 in (1,2))
        if a=='turn': x=27-i*3
        if a=='sleep': x,y=29,33+breath
        if a=='eat': x,y=28,21+[0,3,7,8,6,2][i]
        if a=='land': y=[19,26,24,21][i]
        if a=='vault': x,y=22+2*i,[23,18,15,18,22][i]
        if a=='stretch': x,y=30,21+[0,3,8,10,7,2][i]
        if a=='ball': x,y=22,23+[1,4,2,-2,-3,0,3,1][i]
        if a=='climb': x,y=29,17+breath
        if a in ('lift','fall'): y=16+breath
        if a=='pet': y=22+round(s*2)
        if a=='look': x+=[0,-1,1,0,0][i]; y=21+[0,0,0,-2,2][i]
        # Curled tail, two bands move with the tip.
        ty = (33 if a in ('sleep','land','eat','sad') else 14 if a=='pet' else 24)+step
        tx = 6+round(2*math.cos(i*math.tau/count))
        path=[(20,38),(11,38),(6,35),(4,ty+4),(tx,ty)]
        for w,c in ((7,ink),(5,orange)):
            stroke(path,c,w)
            for u,v in path: oval(u-w//2,v-w//2,w,w,c,c)
        stroke([(tx-2,ty),(tx+2,ty)],rust,2)
        stroke([(2,ty+4),(6,ty+4)],rust,2)
        box(tx-1,ty-2,3,1,sun)
        back = min(30,y+4)
        if a=='stretch': back=22-step
        oval(9,back,27,(37 if a=='lift' else 44)-back,orange)
        oval(18,back+2,17,(34 if a=='lift' else 41)-back,white,cream)
        for k in range(2): stroke([(14+4*k,back+2),(15+4*k,back+6)],rust,2)
        feet=[]
        for j in range(4):
            u,v=[12,18,24,30][j],40
            sign=1 if j in (0,3) else -1
            if a=='walk': u+=step*sign; v-=max(0,round(math.cos(i*math.pi/4)*sign*3))
            if a=='climb': u,v=([22,29,34,38][j], (38 if j<2 else 29)+step*sign)
            if a=='lift': u+=step; v-=j%2*2
            if a in ('fall','vault'): u+=(j-2)*(2+i%2); v-=2+i%2
            if a=='stretch' and j>=2: u+=5
            if a!='sleep':
                stroke([(22,32),(u+2,v+1)],orange,5)
                oval(u,v-1,7,5,white)
            feet.append([u+3,v+3])
        paws.append(feet)
        def p(*points): return [(x+u,y+v) for u,v in points]
        twitch = 2 if (i==2 or a=='pet') else 0
        for side in (-1,1):
            h=-14+(twitch if side<0 else 0)+(4 if a in ('sleep','sad') else 0)
            poly(p((side*13,-1),(side*12,h),(side*10,h),(side*2,-7)),orange if side<0 else white)
            d.polygon(p((side*11,-4),(side*10,h+3),(side*5,-6)),pink)
        oval(x-14,y-9,29,20,white)
        d.polygon(p((-12,-4),(-9,-7),(-5,-8),(4,-8),(2,-4),(-2,-2),(-5,0),(-11,1),(-13,3)),orange)
        stroke(p((-11,-5),(-8,-7),(-5,-8),(4,-8)),sun)
        for k in (-5,-1): stroke(p((k,-8),(k-1,-5)),rust,2)
        for side in (-1,1):
            u=x+side*6+(1 if x>=26 else 0)
            box(x+side*10-1,y+4,3,2,blush)
            if a in ('pet','sleep','stretch') or (a=='blink' and i==1) or (a=='eat' and i>=2):
                stroke([(u-2,y+2),(u,y+(3 if a in ('sleep','sad') else 0)),(u+2,y+2)],eye)
            else:
                dx,dy=[(0,0),(-2,0),(2,0),(0,-2),(0,2)][i] if a=='look' else (0,0)
                height=2 if a=='blink' else 5
                oval(u-1+dx,y-2+dy+(5-height)//2,4,height,eye,eye)
                if height>2: box(u+dx,y-1+dy,1,1,paper)
            for k in (0,3): stroke(p((side*12,k+2),(side*15,k+1+k//2)))
        box(x,y+3,3,2,rust)
        stroke(p((-2,5),(-1,6),(1,5),(3,6),(4,5)))
        if a=='lick':
            box(x,y+6,3,2+i%3,pink)
            oval(x-4+step,y+8,8,7,white)
        if a=='eat':
            oval(23,36,20,6,rust)
            for k in range(5-i//2): oval(25+3*k,36-k%2,4,4,gold)
            poly([(22,39),(43,39),(40,43),(25,43)],mint)
        if a=='ball':
            u=37+step
            stroke([(28,43),(34,41),(38,43),(u,39)],red)
            oval(u-5,32-i%3,11,11,red)
            for k in (0,3): stroke([(u-3,37+k-i%3),(u+2,34+k-i%3)],sun)
            oval(25+i%4,36-i%3,8,6,white)
        if a=='read':
            poly([(14,32),(27,35),(41,32),(40,42),(27,44),(15,42)],jade)
            poly([(16,31),(27,34),(39,31),(39,34),(27,37),(16,34)],paper)
            poly([(27,36),(38-i*7,30-i%2),(27,33)],cream)
            box(26,37,2,6,gold)
            for u in (12,37): oval(u,36,6,6,white)
        if a=='pet':
            for j,bits in enumerate(('01010','11111','01110','00100')):
                for k,b in enumerate(bits):
                    if b=='1': box(6+k,7+j-i,1,1,red)
        heads.append([x-14,max(0,y-13),29,24])
        name=f'{a}_{i}.png'
        frames.append(name)
        im.save(out/name)
        atlas.alpha_composite(im,(48*i,48*row))
        if a=='idle' and i==0:
            im.resize((64,64),Image.Resampling.NEAREST).save(root/'mili.ico',sizes=[(16,16),(32,32),(48,48),(64,64)])
    duration = dict(idle=440,sleep=590,read=390,lift=180,eat=170,ball=145,lick=190,stretch=155,land=75).get(a,110)
    manifest.append(dict(id=a,frames=frames,durationMs=[duration]*count,loop=a in ('idle','walk','sleep','climb','fall','lift','read','look'),feet=[24,44],heads=heads,paws=paws,next='idle'))
(out/'actions.json').write_text(json.dumps(manifest,indent=1))
preview=root.parent/'docs/poses.png'
atlas.resize((atlas.width*2,atlas.height*2),Image.Resampling.NEAREST).save(preview)
audio = root / 'audio'
audio.mkdir(exist_ok=True)
for name, notes in dict(pet=[71,75,70,74],eat=[485,320,450],land=[162,103],bell=[659,831,988,1318]).items():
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

