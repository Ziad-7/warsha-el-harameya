"""Rebuild the bilingual plan lettering and printer's marks with the Typeset dependencies."""
from PIL import Image, ImageDraw, ImageFont
from bidi.algorithm import get_display
import arabic_reshaper
from pathlib import Path
import random

folder = Path(__file__).parent / "Resources/Ferry"
names = {
    "Title": "خريطة المرسى", "Market": "سوق الجملة", "Mill": "مصنع الغزل",
    "Scale": "الميزان", "Yard": "ساحة الجمارك", "Ferry": "مرسى المعدية",
    "Rail": "المزلقان", "Bridge": "الكوبري", "Nile": "النيل", "Corniche": "الكورنيش",
}
for name, text in names.items():
    text = get_display(arabic_reshaper.reshape(text))
    face = ImageFont.truetype('C:/Windows/Fonts/tahomabd.ttf', 72)
    a,b,c,d = face.getbbox(text)
    glyph = Image.new('RGBA', (c-a+8,d-b+8), (255,255,255,0))
    ImageDraw.Draw(glyph).text((4-a,4-b), text, font=face, fill="white")
    glyph.save(folder / f"Plan{name}.png")

def mark(name, paint):
    im = Image.new("RGBA",(144,144),(255,255,255,0))
    paint(ImageDraw.Draw(im))
    im.resize((72,72),Image.Resampling.LANCZOS).save(folder / f"Plan{name}.png")

mark("Dot", lambda pen: pen.ellipse((3,3,141,141),fill="white"))
mark("Ring",lambda pen: pen.ellipse((6,6,138,138),outline="white",width=13))
mark("Tip", lambda pen: pen.polygon([(72,4),(135,140),(72,119),(9,140)],fill="white"))

rng=random.Random(2006)
def stamp(pen):
    for d in (5,13,34):
        pen.ellipse((d,d,144-d,144-d),outline="white",width=4 if d==5 else 2)
    face=ImageFont.truetype('C:/Windows/Fonts/tahomabd.ttf',28)
    pen.text((72,71),"٢٠٠٦",anchor="mm",font=face,fill="white")
    pen.text((72,22), "EL MARSA",anchor="mm",font=ImageFont.truetype('C:/Windows/Fonts/tahomabd.ttf',11),fill="white")
    pen.text((72,120),get_display(arabic_reshaper.reshape("الجمارك")),anchor="mm",font=ImageFont.truetype('C:/Windows/Fonts/tahomabd.ttf',13),fill="white")
    for i in range(1250):
        x,y=rng.randrange(144),rng.randrange(144)
        pen.rectangle((x,y,x+1,y+1),fill=(255,255,255,0))
mark("Stamp",stamp)
