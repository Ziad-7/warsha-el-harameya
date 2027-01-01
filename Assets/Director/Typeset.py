# Developer tool. Run with Pillow, arabic-reshaper and python-bidi on Windows.
from PIL import Image,ImageDraw,ImageFont
from bidi.algorithm import get_display
import arabic_reshaper as ar
from pathlib import Path
import csv
here=Path(__file__).resolve().parent
def label(name,s,font,sz,rtl=True):
 if rtl:s=get_display(ar.reshape(s))
 f=ImageFont.truetype('C:/Windows/Fonts/'+font+'.ttf',sz)
 a,b,c,d=f.getbbox(s)
 im=Image.new('RGBA',(c-a+10,d-b+10),(255,255,255,0))
 ImageDraw.Draw(im).text((5-a,5-b),s,font=f,fill='white')
 im.save(here/'Resources/Ferry'/(name+'.png'))
label('Title','ورشة الحرامية','tahomabd',173)
label('Latin','WARSHA EL HARAMEYA','impact',108,False)
label('Job','آخر معدية','tahomabd',104)
for row in csv.DictReader(open(here/'Dialogue.tsv',encoding='utf8'),delimiter='\t'):
 label('Line'+row['id'],row['ar'],'tahomabd',65)
