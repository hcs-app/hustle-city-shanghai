import os,colorsys
from PIL import Image
import sys
d=os.path.expanduser('~/wawa/hupiao/Assets/Models/Male_Adult_10/'); f=[x for x in os.listdir(d) if x.endswith('body_color.tga')][0]
im=Image.open(d+f).convert('RGB'); hsv=im.convert('HSV'); h,s,v=hsv.split(); 
H,S,V=h.load(),s.load(),v.load(); W,Hh=im.size; n=0
for y in range(Hh):
    for x in range(W):
        if (H[x,y]<9 or H[x,y]>240) and S[x,y]>110 and V[x,y]>18: H[x,y]=32; S[x,y]=min(255,int(S[x,y]*1.08)); V[x,y]=min(255,int(V[x,y]*1.65)); n+=1
o=Image.merge('HSV',(h,s,v)).convert('RGB'); o.save(d+'rider_body_color.png'); print(f,W,Hh,'改色',n/W/Hh)
a=Image.new('RGB',(1000,500)); a.paste(im.resize((500,500)),(0,0)); a.paste(o.resize((500,500)),(500,0)); a.save(os.path.dirname(sys.argv[0])+'/rec.png')
