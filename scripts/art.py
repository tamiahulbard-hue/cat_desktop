from sprites import build,root
import math, wave, struct
build()
import routes
routes.build()
import seasons
seasons.build()
import toys
toys.build()
import studio
studio.build()
import workshop
workshop.build()
import family
family.build()
import navigation
navigation.build()
import catalog
catalog.build()
import animals
animals.build()
import habitat
habitat.build()
import keepsakes
keepsakes.build()
import demo
demo.build()
audio = root / 'assets/audio'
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
