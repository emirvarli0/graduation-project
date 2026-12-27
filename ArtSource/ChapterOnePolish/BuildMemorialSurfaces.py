"""PBR surfaces for the rainy memorial entrance. Shares the industrial painter's sampling functions."""
from pathlib import Path
source=Path(__file__).with_name("BuildPaintedPBR.py")
exec(source.read_text(encoding="utf-8-sig").split('wood("Timber"')[0])
# Damp forest floor has granular earth and subtle moss variation rather than polished green.
grain=field(42,42)*10+field(100,100)*5
moss=field(9,9)*15
color=np.array([83,91,72])[None,None,:]+grain[:,:,None]+moss[:,:,None]*np.array([.5,1.1,.3])
save("MemorialGround",color,field(75,75)*.022,0,.12)
simple("MemorialSoil",(100,79,57),"concrete",.15)
simple("MemorialStone",(151,155,151),"concrete",.19)
simple("MemorialCloth",(31,40,43),"cloth",.17)
simple("MemorialTrim",(56,62,64),"cloth",.22)
# Longitudinal bark ribs and small grooves. These follow the trunk UVs.
bark=field(48,9)*17+field(14,7)*9+np.sin((x+field(9,8)*.035)*np.pi*36)*5
save("MemorialBark",np.array([89,75,58])[None,None,:]+bark[:,:,None]*np.array([1,.82,.60]),bark*.017,0,.12+field(9,9)*.04)
simple("MemorialLeaves",(61,91,71),"cloth",.21)
simple("MemorialLeavesLit",(92,118,83),"cloth",.18)
simple("MemorialGrass",(81,109,76),"cloth",.13)
simple("MemorialPuddle",(47,65,70),"glass",.57)
simple("MemorialPetal",(195,179,135),"paper",.15)
print("Memorial surfaces refreshed.")

# A sculpted memorial portrait in three-quarter view, with an aged work collar.
from PIL import ImageDraw, ImageFont, ImageFilter
scale=2
canvas=N*scale
relief=Image.new("L",(canvas,canvas),0)
recess=Image.new("L",(canvas,canvas),0)
rd=ImageDraw.Draw(relief);gd=ImageDraw.Draw(recess)

def curve(start,segments):
    result=[start];p=np.array(start,dtype=float)
    for c1,c2,end in segments:
        a,b,c=np.array(c1,float),np.array(c2,float),np.array(end,float)
        for t in np.linspace(0,1,24)[1:]:
            q=(1-t)**3*p+3*(1-t)**2*t*a+3*(1-t)*t*t*b+t*t*t*c
            result.append(tuple(q))
        p=c
    return result

def fill(points,level):rd.polygon([(round(x*scale),round(y*scale)) for x,y in points],fill=level)
def stroke(points,width=9,level=255):gd.line([(round(x*scale),round(y*scale)) for x,y in points],fill=level,width=round(width*scale),joint="curve")
def oval(box,level,outline=0):
    b=tuple(round(v*scale) for v in box);rd.ellipse(b,fill=level)
    if outline:gd.ellipse(b,outline=255,width=round(outline*scale))
def path(start,segments,level,outline=0):
    points=curve(start,segments);fill(points,level)
    if outline:
        gd.polygon([(round(x*scale),round(y*scale)) for x,y in points],fill=0)
        stroke(points,outline)
    return points
# Inset cameo shape, work jacket and collar form a solemn carved bust.
oval((246,150,778,682),35)
path((330,637),[((305,597),(320,565),(392,548)),((446,523),(572,525),(638,547)),((696,560),(721,602),(724,638)),((653,679),(384,686),(330,637))],95,8)
path((383,563),[((425,584),(464,618),(512,651)),((562,615),(600,584),(645,565)),((620,625),(573,658),(512,666)),((447,656),(402,620),(383,563))],106,5)
stroke([(405,581),(469,636),(512,653),(566,636),(624,579)],7,190)
# Small far ear behind the skull, then rounded close ear and fur tuft.
oval((570,224,662,333),115,9)
oval((590,244,644,309),150,4)
path((357,349),[((323,325),(310,275),(344,250)),((383,220),(425,253),(434,301)),((426,334),(395,349),(357,349))],124,9)
path((361,317),[((342,293),(350,268),(370,264)),((396,258),(411,281),(405,305)),((394,322),(374,327),(361,317))],163,5)
# Distinct broad, asymmetrical beaver head in three-quarter profile.
head=path((350,365),[((353,325),(396,278),(452,267)),((473,241),(497,248),(510,263)),((536,242),(565,252),(577,271)),((627,286),(659,323),(664,369)),((699,398),(699,459),(663,489)),((651,540),(602,576),(540,584)),((480,600),(413,574),(382,529)),((340,477),(323,414),(350,365))],156,10)
# Carved forehead plane and softly articulated cheek.
path((395,372),[((428,310),(506,289),(567,307)),((613,329),(632,367),(631,395)),((575,375),(511,371),(474,400)),((429,420),(402,403),(395,372))],173)
path((363,417),[((379,396),(409,404),(431,444)),((448,474),(478,507),(504,518)),((467,543),(419,532),(390,507)),((370,484),(357,450),(363,417))],133)
# Soft eyes, heavy friendly brow and narrow far eye.
stroke(curve((419,391),[((437,375),(467,373),(490,391))]),9)
stroke(curve((571,382),[((588,371),(607,378),(621,393))]),8)
oval((442,404,475,434),190,5);oval((455,410,469,430),36)
oval((588,400,608,426),175,4);oval((595,406,604,424),36)
# Broad beaver muzzle, tucked under the pronounced nose.
path((446,459),[((478,427),(531,433),(552,453)),((579,439),(633,448),(655,475)),((665,508),(620,533),(573,528)),((530,546),(465,535),(440,506)),((430,484),(431,470),(446,459))],190,8)
path((535,454),[((552,444),(582,447),(600,458)),((610,474),(589,490),(568,494)),((549,489),(531,474),(535,454))],67,6)
stroke(curve((568,490),[((568,507),(554,518),(540,520))]),7)
stroke(curve((568,490),[((573,507),(594,513),(611,507))]),7)
# Recognisable front incisors recessed below the muzzle.
path((535,525),[((542,514),(556,516),(568,522)),((583,516),(597,520),(601,531)),((601,554),(587,571),(569,568)),((550,574),(536,553),(535,525))],213,8)
stroke([(568,524),(572,567)],6)
# Individual sculpted cheek tufts and restrained whisker grooves.
for j in range(3):
    stroke([(443,478+j*15),(406-j*6,466+j*18)],5,190)
    stroke([(624,479+j*13),(653+j*4,470+j*17)],5,190)
for start,segments in [
 ((379,446),[((373,472),(392,500),(415,514))]),
 ((393,521),[((412,547),(440,554),(460,555))]),
 ((469,288),[((484,298),(493,316),(498,331))]),
 ((519,280),[((539,293),(549,310),(551,330))])]:
    stroke(curve(start,segments),5,150)
font=ImageFont.truetype("C:/Windows/Fonts/georgiab.ttf",92*scale)
text="ORHAN";bbox=gd.textbbox((0,0),text,font=font)
gd.text(((canvas-(bbox[2]-bbox[0]))/2,742*scale),text,font=font,fill=255)
stroke([(359,714),(665,714)],5,180)
sculpt=np.asarray(relief.resize((N,N),Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(2.2)),dtype=np.float32)/255
grooves=np.asarray(recess.resize((N,N),Image.Resampling.LANCZOS).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(.60)),dtype=np.float32)/255
stone=field(30,30)*6+field(92,92)*4
height=np.where(sculpt>.015,-.065+sculpt*.074,0)-grooves*.095
dy,dx=np.gradient(height)
# Broad carved planes and the illuminated edge of each recessed line.
shade=-grooves*98-np.where(sculpt>.015,(1-sculpt)*17,0)+np.clip((-dy+dx)*380,-18,18)
engraved=np.array([163,166,160])[None,None,:]+(stone+shade)[:,:,None]
save("MemorialEngraving",engraved,height,0,.16)
simple("HardHatShell",(209,160,56),"rubber",.28)
print("Sculpted memorial portrait and helmet surface created.")