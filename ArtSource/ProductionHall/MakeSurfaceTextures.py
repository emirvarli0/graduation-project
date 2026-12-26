import random, math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
root=Path('Assets/Art/ProductionHall/Textures');root.mkdir(parents=True,exist_ok=True)
S=768
palettes={ 'EnamelGreen':(75,99,85), 'MachineOlive':(106,115,83), 'DarkSteel':(50,57,59), 'BareSteel':(134,139,135), 'SafetyOchre':(194,144,65), 'Timber':(122,84,51), 'Concrete':(107,110,105), 'Rust':(112,76,48), 'Paper':(206,193,153), 'Rubber':(45,48,47) }
for name,color in palettes.items():
 r=random.Random('factory-kit-'+name)
 noise=Image.new('L',(96,96));noise.putdata([r.randrange(75,185) for _ in range(96*96)]);noise=noise.resize((S,S),Image.Resampling.BICUBIC)
 fine=Image.new('L',(S,S));fine.putdata([r.randrange(84,171) for _ in range(S*S)])
 layer=Image.new('RGB',(S,S)); coarse=noise.load(); finepx=fine.load(); pixels=layer.load()
 timber=name=='Timber'; concrete=name=='Concrete'; paper=name=='Paper'
 for y in range(S):
  for x in range(S):
   n=(coarse[x,y]-128)*.22+(finepx[x,y]-128)*.11
   if timber: n+=math.sin(y*.12+math.sin(x*.014)*1.7)*3.2+math.sin(y*.052)*3.5
   pixels[x,y]=tuple(max(0,min(255,int(v+n))) for v in color)
 overlay=Image.new('RGBA',(S,S));d=ImageDraw.Draw(overlay)
 if not paper:
  for _ in range(125 if not concrete else 220):
   x=r.randrange(S);y=r.randrange(S);width=r.randint(5,38);height=r.randint(3,22);alpha=r.randint(5,20)
   d.ellipse((x,y,x+width,y+height),fill=(26,21,15,alpha))
 if name in ('EnamelGreen','MachineOlive','SafetyOchre','DarkSteel','BareSteel','Rust'):
  for _ in range(75):
   x=r.randrange(S);y=r.randrange(S);length=r.randint(3,29)
   d.line((x,y,x+length,y+r.randint(-3,5)),fill=(192,177,146,r.randint(12,36)),width=r.choice([1,1,2]))
  for _ in range(24):
   x=r.randrange(S);y=r.randrange(S);d.line((x,y,x+r.randint(2,8),y+r.randint(7,24)),fill=(35,29,22,r.randint(16,42)),width=2)
 if timber:
  for _ in range(105):
   x=r.randrange(S);y=r.randrange(S);d.line((x,y,x+r.randint(25,170),y+r.randint(-2,2)),fill=(47,31,22,r.randint(14,36)),width=1)
 if concrete:
  for y in (0,384,767):d.line((0,y,767,y),fill=(30,35,36,65),width=3)
  for x in (0,384,767):d.line((x,0,x,767),fill=(30,35,36,65),width=3)
 layer=Image.alpha_composite(layer.convert('RGBA'),overlay).convert('RGB');layer.save(root/(name+'.png'))
