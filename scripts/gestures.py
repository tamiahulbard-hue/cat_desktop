"""Species-specific gestures on the same 96px grid as each body rig."""
import math
from PIL import ImageDraw
from sprites import ink,rose,white,berry,honey,gold,sky,jade,leaf,cream,red,shine

def gesture(im,h,kind,a,i,n):
    d=ImageDraw.Draw(im)
    phase=math.tau*i/n
    s=round(4*math.sin(phase))
    b=round(4*(1-math.cos(phase)))
    x,y=h[0]+h[2]//2,h[1]+h[3]//2
    y+=1 if kind<6 else 0
    line=lambda pts,col=ink,w=2:d.line(pts,col,w,joint="curve")
    def o(u,v,r,t,col,edge=ink): d.ellipse((u-r,v-t,u+r,v+t),col,edge,2)
    def paw(u,v,col=white):
        if kind in (8,10):
            d.polygon([(u-9,v+6),(u-5,v-9),(u+7,v-3),(u+9,v+7)],'#284061' if kind==8 else leaf,ink,2)
            return
        if kind==7:
            o(u,v,10,5,'#b1d4ee');return
        o(u,v,7,6,col);o(u,v+1,3,2,rose,None)
        for z in (-3,0,3):o(u+z,v-2,1,1,rose,None)
    def sparkle(u,v,col=gold):
        line([(u-4,v),(u+4,v)],col);line([(u,v-4),(u,v+4)],col)
    if a=='signature':
        if kind==1: # carrot held by both paws
            u=x+3+s
            d.polygon([(u-7,59),(u+9,60),(u+1,83)],'#ff873b',ink,2)
            for dx in (-6,0,6):line([(u,60),(u+dx,51+s)],jade,3)
            paw(u-10,69+s);paw(u+10,69-s)
        elif kind==2:
            for sign in (-1,1):paw(x+sign*(13+s),y+12+sign*s,'#8d85a4')
            sparkle(14,16+s)
        elif kind==3:
            o(x+1,y+13,5,4+b,berry);o(x+1,y+14+b//2,3,3+b//2,rose,None)
            line([(59,73),(75,67-b)],ink,10)
            line([(59,73),(75,67-b)],honey,6)
            paw(76,67-b)
        elif kind==4:
            for z in (-1,1):o(x+z*18,y+11,7+b//2,6+b//2,cream,'#c68e66')
            o(x,65,8,10,honey);line([(x,56),(x,72)],cream)
            paw(x-10,71+s);paw(x+10,71-s)
        elif kind==5:
            for z in (-1,1):
                for k in range(3):o(x+z*(25+b//2),y+5*k,6,6,white,'#d0c1dd')
                paw(x+z*15,63-b)
        elif kind==6:
            u=48+s
            line([(u-12,81),(u+9,54)],ink,7);line([(u-12,81),(u+9,54)],leaf,4)
            for dx in (-10,11):o(u+9+dx//2,54+s,7,3,leaf,jade)
            paw(u-15,70,ink);paw(u+12,66,ink)
        elif kind==7:
            for z in (-1,1):o(x+z*(21-b*2),72-b//2,9,5,'#b1d4ee')
            if b>=6:sparkle(x,62,white)
        elif kind==8:
            o(49,70,13+b,11+b,white,sky);o(45,65,5,3,shine,None)
            for z in (-1,1):o(49+z*(15+b),70+s,6,7,'#284061')
        elif kind==9:
            if b>=2:
                for j in range(15):
                    u=math.tau*j/15+phase/4
                    p=lambda r,offset:(47+round(r*math.cos(u+offset)),56+round(r*math.sin(u+offset)))
                    d.polygon([p(26,-.25),p(34,0),p(26,.25)],'#855235',ink,2)
                o(47,56,28,27,'#c78353');o(49,57,19-b,15-b,cream)
                line([(43,56),(46,58),(49,56)]);o(55,59,3,2,ink)
        elif kind==10:
            for z in (-1,1):
                for j in range(3):
                    u=48+z*(24+j*5)
                    d.polygon([(48+z*15,65),(u,58+j*7-b*3),(u+z*5,69+j*7-b*3),(48+z*16,77)],['#78cd87',leaf,jade][j],ink,2)
        elif kind==11:
            o(52,69+s,9,12,honey);o(52,62+s,11,5,'#935630')
            line([(52,60+s),(56,52+s)],ink,3)
            paw(41,73+s);paw(64,73+s)
        return
    if a=='pout':
        for z in (-1,1):line([(x+z*6,y-2),(x+z*18,y-9+b//2)],berry,3)
        line([(x-5,y+15),(x,y+11),(x+5,y+15)],berry)
    if a=='tailtap':
        for j in (0,5):d.arc((3+j,25+s,24+j,51+s),103,232,berry,2)
        paw(x+16,y+17-b//2)
    if a in ('belly','roll'):
        o(48,69,18,14,cream)
        for z in (-1,1):paw(48+z*15,67+s*z)
    if a in ('startle','stumble','whiff'):
        for z in (-1,1):
            line([(x+z*28,18+s),(x+z*35,12+s)],berry,3)
            paw(x+z*21,65-b)
    if a in ('listen','curious','peek','backlook','proud','fluff'):
        for r in (0,4):
            d.arc((x+14+r,y-28+s-r,x+30+r,y-10+s),270,350,berry,2)
        if a=='peek':paw(29,78-b);paw(68,78-b)
    if a in ('groom','wash','rub','lick','scratch','knead','wave','nuzzle','hug','bunting'):
        if a=='lick':o(x+2,y+14,3,2+b//2,rose,berry)
        if a in ('hug','knead','bunting'):
            for z in (-1,1):paw(x+z*13,72+z*s)
        else:
            u,v={'rub':(-14,8),'wash':(12,2),'groom':(-8,14),'scratch':(24,-5),'lick':(-5,17),
                 'wave':(26,8),'nuzzle':(17,15)}[a]
            paw(x+u+s,y+v-b)
    if a in ('yawn','beg','sad'):o(x,y+13,4,2+b//2,rose,berry)
    if a in ('nap','sleep','curl','doze','dream','fishdream'):
        o(14,39-b,3+b//3,3+b//3,sky,white)
        if a in ('dream','fishdream'):sparkle(25,26+s)
    if a in ('dizzy','tailspin','hunt','shake'):
        for j in range(3):sparkle(45+round(27*math.sin(phase+j*2)),10+round(5*math.cos(phase+j*2)))
    if a in ('land','vault','fall','hang','lift','balance','climb','stretch'):
        for z in (-1,1):
            u=46+z*21
            v={'land':80,'vault':63-b,'fall':65+z*s,'hang':32,'lift':73+z*s,'climb':60+z*2*s,'stretch':81,'balance':55+2*z*s}[a]
            paw(u+z*b//2,v)
