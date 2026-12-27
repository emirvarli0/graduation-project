"""Material-specific, hand-painted PBR for the industrial investigation game.
Base maps are sRGB; normals and packed metallic/smoothness maps are linear.
"""
from pathlib import Path
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[2]
out=root/"Assets/Art/ChapterOnePolish/Textures"
out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(481)
N=1024
y,x=np.mgrid[0:N,0:N].astype(np.float32)/N

def field(nx,ny):
    data=rng.integers(16,240,(ny,nx),dtype=np.uint8)
    return np.asarray(Image.fromarray(data).resize((N,N),Image.Resampling.BICUBIC),dtype=np.float32)/255-.5

def save(name,color,height,metal,smooth):
    Image.fromarray(np.uint8(np.clip(color,0,255)),"RGB").save(out/(name+"_Base.png"))
    dy,dx=np.gradient(height)
    normal=np.dstack((-dx*10,-dy*10,np.ones_like(height)))
    normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    Image.fromarray(np.uint8((normal*.5+.5)*255),"RGB").save(out/(name+"_Normal.png"))
    mask=np.zeros((N,N,4),np.uint8)
    mask[:,:,:3]=np.uint8(np.clip(np.asarray(metal)*255,0,255))[...,None]
    mask[:,:,3]=np.uint8(np.clip(np.asarray(smooth)*255,0,255))
    Image.fromarray(mask,"RGBA").save(out/(name+"_Metal.png"))

def wood(name,base,finish):
    warp=field(5,7)*.055+field(11,12)*.010
    grains=np.sin((y+warp)*np.pi*14)*10+np.sin((y+warp)*np.pi*47)*3
    grain_field=field(5,35)*17+field(12,65)*5
    knots=np.zeros_like(x)
    for cx,cy,rx,ry in [(0.22,.35,.12,.065),(.76,.73,.16,.045)]:
        d=np.sqrt(((x-cx)/rx)**2+((y-cy)/ry)**2)
        knots+=np.cos(d*np.pi*5)*np.exp(-d*d*1.2)*8
    tone=grains+grain_field+knots+field(6,6)*6
    color=np.array(base)[None,None,:]+tone[:,:,None]*np.array([1.0,.77,.45])[None,None,:]
    height=(grains+grain_field*.4)*.011
    smooth=np.clip(finish+field(5,25)*.09-grains*.002,.12,.6)
    save(name,color,height,0,smooth)

def steel(name,base,metal,smooth,brass=False):
    brush=field(4,100)*10+field(5,19)*12
    broad=field(7,7)*9
    lines=np.sin((y+field(9,7)*.002)*np.pi*91)*2.8
    scratches=np.where(field(8,85)>.36,8,0)
    color=np.array(base)[None,None,:]+(brush+broad+lines+scratches)[:,:,None]
    smoothmap=np.clip(smooth+brush*.003+scratches*.005,.23,.68)
    save(name,color,(brush+lines)*.011,metal,smoothmap)

def enamel(name,base,smooth):
    brush=field(11,8)*8+field(26,22)*5
    # sparse scuffs on the original paint, with real exposed-metal islands.
    abrasion=field(45,37)+field(8,9)*.32
    chips=np.clip((abrasion-.43)*14,0,1)
    scuff=np.clip((field(13,50)-.36)*5,0,1)*.25
    paint=np.array(base)[None,None,:]+brush[:,:,None]+scuff[:,:,None]*12
    exposed=np.array([128,132,130])[None,None,:]+field(19,19)[:,:,None]*10
    color=paint*(1-chips[:,:,None])+exposed*chips[:,:,None]
    save(name,color,brush*.004-chips*.04,chips*.91,np.clip(smooth-chips*.08+field(8,8)*.045,.22,.56))

def simple(name,base,kind,smooth):
    wash=field(13,13)*7+field(31,31)*3
    height=np.zeros_like(x)
    if kind=="paper": wash+=field(15,40)*3;height=field(60,60)*.012
    elif kind=="cloth":
        weave=(np.sin(x*np.pi*188)*np.sin(y*np.pi*188))*1.6
        wash+=weave+field(42,42)*5;height=weave*.009
    elif kind=="leather":
        grain=field(95,95);wash+=grain*8;height=grain*.025
    elif kind=="cork": wash+=field(85,85)*14;height=field(63,63)*.025
    elif kind=="cardboard": wash+=field(6,65)*4;height=field(6,65)*.028
    elif kind=="ceramic": wash=field(8,8)*2
    elif kind=="glass": wash+=np.cos((x+y)*np.pi*2)*10
    elif kind=="concrete": wash+=field(70,70)*10+field(140,140)*5;height=field(85,85)*.025
    elif kind=="rubber": wash+=field(34,34)*2;height=field(48,48)*.012
    color=np.array(base)[None,None,:]+wash[:,:,None]
    save(name,color,height,0,smooth+field(8,8)*.022)

wood("Timber",(137,100,68),.24)
wood("DarkWood",(108,75,53),.21)
wood("LightTimber",(173,137,94),.29)
wood("OfficeVeneer",(139,96,63),.34)
steel("BareSteel",(161,169,173),.82,.37)
steel("DarkSteel",(89,101,106),.65,.275)
steel("StainlessSteel",(177,185,189),.89,.34)
steel("BrassMetal",(166,130,68),.94,.41,True)
# Rust is oxided metal, not brown wood.
oxide=field(15,14)*15+field(40,37)*9
save("Rust",np.array([128,79,48])[None,None,:]+oxide[:,:,None]*np.array([1,.65,.45]),oxide*.009,np.clip(field(10,10)+.22,0,.42),.18+field(15,15)*.05)
for name,base,smooth in [
 ("EnamelGreen",(82,113,88),.33),("MachineOlive",(111,119,80),.30),
 ("Blue",(76,104,121),.32),("PaintedCream",(177,175,150),.32),
 ("Red",(152,76,65),.32),("SafetyOchre",(184,140,65),.32)]:
    enamel(name,base,smooth)
for n,c,k,s in [
 ("Paper",(213,199,171),"paper",.12),("Cardboard",(157,120,83),"cardboard",.13),
 ("Cork",(125,87,56),"cork",.10),("BookCover",(93,108,81),"paper",.21),
 ("Laminate",(155,145,116),"ceramic",.24),("Ceramic",(207,205,183),"ceramic",.48),
 ("Rubber",(45,54,56),"rubber",.12),("Leather",(112,74,55),"leather",.29),
 ("FabricCream",(186,181,160),"cloth",.10),("FabricBlue",(68,97,117),"cloth",.12),
 ("VinylBlue",(68,99,113),"leather",.26),("GlassBlue",(60,88,98),"glass",.63),
 ("WaterDark",(61,82,87),"glass",.68),("Concrete",(124,129,122),"concrete",.09)]:
    simple(n,c,k,s)

# Floor atlas: four sharp square joints per axis, repeated in world-aligned UVs.
# No beveled normal channel or cloudy marble veining on concrete.
u=x*4;v=y*4
edge=np.minimum.reduce([u%1,1-u%1,v%1,1-v%1])
for name,base,joint,kind in [
 ("FactoryFloor",(100,108,103),(68,74,71),"concrete"),
 ("ServiceFloor",(90,99,94),(62,68,64),"service"),
 ("ClinicalFloor",(132,137,123),(90,96,85),"ceramic"),
 ("OfficeFloor",(113,105,87),(78,73,63),"vinyl")]:
    cell=rng.uniform(-4,4,(4,4))[np.floor(v).astype(int),np.floor(u).astype(int)]
    mask=np.clip((edge-.007)/.004,0,1)
    grain=field(47,47)*6+field(120,120)*5 if kind in ("concrete","service") else field(25,25)*3
    if kind=="service":
        soil=np.clip(field(10,10)+.18,0,.60)*9
        grain-=soil
    color=(np.array(base)[None,None,:]+(cell+grain)[:,:,None])*mask[:,:,None]+np.array(joint)[None,None,:]*(1-mask[:,:,None])
    height=field(95,95)*.012 if kind in ("concrete","service") else np.zeros_like(x)
    save(name,color,height,0,.075 if kind in ("concrete","service") else .18)
u=x*7+(np.floor(y*13)%2)*.5;v=y*13
edge=np.minimum.reduce([u%1,1-u%1,v%1,1-v%1])
mask=np.clip((edge-.012)/.014,0,1)
wash=field(12,12)*9+field(31,23)*3
brick=np.array([105,91,76])[None,None,:]+wash[:,:,None]
save("FactoryWall",brick*mask[:,:,None]+np.array([75,76,69])[None,None,:]*(1-mask[:,:,None]),mask*.025,0,.12)
simple("WindowGlass",(56,78,91),"glass",.42)
print("Material-specific industrial texture maps:",len(list(out.glob("*.png"))))

# Seamless fine asphalt aggregate, dedicated to the exterior yard.
def periodic_field(dim):
    grid=rng.uniform(-.5,.5,(dim,dim)).astype(np.float32)
    u=x*dim;v=y*dim
    i=u.astype(np.int32);j=v.astype(np.int32)
    a=u-i;b=v-j
    a=a*a*(3-2*a);b=b*b*(3-2*b)
    return (grid[j,i]*(1-a)+grid[j,(i+1)%dim]*a)*(1-b)+(grid[(j+1)%dim,i]*(1-a)+grid[(j+1)%dim,(i+1)%dim]*a)*b
aggregate=periodic_field(205)
speckles=np.clip((aggregate-.08)*2.8,0,.65)
asphalt=76+periodic_field(9)*7+periodic_field(58)*10+aggregate*14+speckles*19
save("EntranceAsphalt",asphalt[:,:,None]*np.array([.98,1.0,.99])[None,None,:],aggregate*.035,0,.11)
