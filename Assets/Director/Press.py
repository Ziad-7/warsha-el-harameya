"""Physical lettering for the flat. Same raster type workflow as Typeset.py."""
from PIL import Image,ImageDraw,ImageFont
from bidi.algorithm import get_display
import arabic_reshaper as ar
from pathlib import Path
import csv,random
here=Path(__file__).resolve().parent
out=here/'Resources/Ferry'
def font(name,n):return ImageFont.truetype('C:/Windows/Fonts/'+name+'.ttf',n)
def ink(s):return get_display(ar.reshape(s))
def sheet(w,h,c):
 global im,d
 im=Image.new('RGB',(w,h),c); d=ImageDraw.Draw(im)
def say(x,y,s,size,c='black',face='tahomabd',rtl=True):
 d.text((x,y),ink(s) if rtl else s,font=font(face,size),fill=c,anchor="mm")
def save(k):im.save(out/(k+'.png'))
sheet(512,640,'#e3d9bd')
d.rectangle((0,0,512,123),'#872922')
say(256,56,'ديسمبر  ٢٠٠٦',62,'#fff0c9')
say(256,155,'ورشة أولاد المرسى',36,'#44342a')
for i,t in enumerate('س ح ن ث ر خ ج'.split()):say(45+i*70,220,t,32,'#943429')
for i in range(31):
 x,y=45+((i+6)%7)*70,278+((i+6)//7)*60
 say(x,y,str(i+1),35,'#8e2924' if i%7==0 else '#263f36','arialbd',False)
 if i==13:d.ellipse((x-32,y-27,x+30,y+29),outline='#133976',width=5)
save('December')
sheet(768,448,'#e7dabe')
say(382,59,'مكتب الشحن   •   المرسى',49,'#3c4941')
say(382,126,'WEIGHBRIDGE   /   14 DEC 06',31,'#534638','consolab',False)
for i,t in enumerate(['01   CARGO      CLOTH   /   08','02   VEHICLE    EMPTY   /   00','EXT  417         23:17   13 DEC']):
 d.line((16,167+55*i,752,167+55*i),'#827258',2)
 say(384,193+55*i,t,36,'#4b4137','consola',False)
say(391,374,'٤١٧   ــ   كلم المخزن',53,'#24447b','tahoma')
for x in range(0,768,17):d.line((x,438,x+9,438),'#73543a',3)
save('Docket')
for i,(a,b) in enumerate([('آخر معدية','حمولة زائدة على الرصيف'),('عودة عامل الميناء','اختفاء شنطة المرتبات'),('العثور على الشنطة','عامل الميناء رجع لأهله')]):
 sheet(512,384,'#15394d')
 for y in range(0,384,4): d.line((0,y,512,y),'#214764')
 d.rectangle((22,20,137,60),'#97362b')
 say(80,37,'مباشر',28,'white')
 say(379,41,'قناة المرسى',26,'#f4dca8')
 say(256,177,a,47,'#ffffd2')
 d.rectangle((0,268,512,351),'#916134')
 say(256,307,b,31,'white')
 save('LocalTV'+str(i))
sheet(704,288,'#842a26')
for x in (0,61,603,664):d.rectangle((x,0,x+39,287),'#e5cca1')
say(352,135,'المرسى  ١٩٣٢',59,'#ffe1bb')
save('Scarf')
sheet(512,512,'#624032')
r=random.Random(73)
for x in range(0,512,8):
 for y in range(0,512,8):
  a=min(x,y,512-x,512-y)
  v=abs(x-256)+abs(y-256)
  if a<15 or 43<a<61 or 75<a<90 or (a>90 and v%154<18):c=(193,146,85)
  elif a<90 or v%154<44:c=(36,63,64)
  else:c=(137,52,35)
  d.rectangle((x,y,x+7,y+7),tuple(round(j*r.uniform(.76,1.1)) for j in c))
save('Kilim')
sheet(512,512,'#bcb1a2')
for x in range(0,512,128):
 for y in range(0,512,128):
  c='#6a786a' if (x+y)%256==0 else '#ceb897'
  d.rectangle((x+2,y+2,x+126,y+126),c,outline='#463f31',width=3)
  d.polygon([(x+5,y+5),(x+33,y+5),(x+5,y+33)],'#693c2e')
save('Tiles')
sheet(512,256,'#dac8a7')
say(256,73,'باب خلفي',54,'#302b26')
say(256,174,'EXT. 417   /   23:17',37,'#21396e','consolab',False)
save('GateNote')
sheet(432,576,'#ddd2aa')
for i,t in enumerate(['٦   شوال','٣   صناديق','٢   كرتونة','١   شنطة؟']):
 say(216,72+i*136,t,55,'#28487b','tahoma')
save('LoadNote')
sheet(320,168,'black')
for i in range(96):
 say(10+(i%16)*20,13+(i//16)*28,chr(32+i),26,'white','consolab',False)
# A byte grid allows a dynamic LCD with no font engine or extra camera.
(out/'Glyphs.bytes').write_bytes(im.convert('L').tobytes())
for row in csv.DictReader(open(out/'Delivery.txt',encoding='utf8'),delimiter='\t'):
 s=ink(row['ar'])
 f=font('tahomabd',52);a,b,c,e=f.getbbox(s)
 im=Image.new('RGBA',(c-a+8,e-b+8),(255,255,255,0))
 ImageDraw.Draw(im).text((4-a,4-b),s,font=f,fill='white')
 save('Delivery'+row['id'])

for i,s in enumerate('123456789*0#'):
 sheet(64,64,'#e2dcc5')
 say(32,30,s,61,'#15231f','consolab',False)
 save('Key'+str(i))
