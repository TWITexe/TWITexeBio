from pathlib import Path
import io, re, json
from PIL import Image, ImageFont, ImageDraw
from pypdf import PdfReader, PdfWriter
from pypdf.generic import DictionaryObject, NameObject
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont

ROOT=Path(r'D:/Programms/Unity/TWITexeBio')
OUT=ROOT/'output/pdf'
ASSETS=ROOT/'Docs/Mockups/MegaDrive-Model'
TMP=ROOT/'tmp/pdfs'
LINES=['Пусть ваши клиенты играют','а выигрываете вы']
FONT='C:/Windows/Fonts/consolab.ttf'
pdfmetrics.registerFont(TTFont('CodeCyrillic',FONT))
glyphs=[]
pixel_font={
'А':['01110','10001','10001','11111','10001','10001','10001'],
'В':['11110','10001','10001','11110','10001','10001','11110'],
'Г':['11111','10000','10000','10000','10000','10000','10000'],
'Е':['11111','10000','10000','11110','10000','10000','11111'],
'И':['10001','10001','10011','10101','11001','10001','10001'],
'К':['10001','10010','10100','11000','10100','10010','10001'],
'Л':['00111','01001','01001','01001','01001','10001','10001'],
'Н':['10001','10001','10001','11111','10001','10001','10001'],
'П':['11111','10001','10001','10001','10001','10001','10001'],
'Р':['11110','10001','10001','11110','10000','10000','10000'],
'С':['01111','10000','10000','10000','10000','10000','01111'],
'Т':['11111','00100','00100','00100','00100','00100','00100'],
'У':['10001','10001','10001','01111','00001','00001','01110'],
'Ш':['10101','10101','10101','10101','10101','10101','11111'],
'Ы':['10001','10001','10001','11101','10101','10101','11101'],
'Ь':['10000','10000','10000','11110','10001','10001','11110'],
'Ю':['10110','11001','11001','11001','11001','11001','10110'],
' ':['00000']*7}
for line in LINES:
    im=Image.new('1',(1200,49))
    pen=0
    for ch in line.upper():
        if ch==' ':
            pen+=20
            continue
        for y,row in enumerate(pixel_font[ch]):
            for x,v in enumerate(row):
                if v=='1':
                    ImageDraw.Draw(im).rectangle((pen+x*7,y*7,pen+x*7+8,y*7+6),fill=1)
        pen+=44
    im=im.crop(im.getbbox())
    assert im.width<1060 and im.height<65
    glyphs.append(im)

def rect_top(cv,x,y,w,h,color):
    cv.setFillColorRGB(*(v/255 for v in color))
    cv.rect(x,1149-y-h,w,h,stroke=0,fill=1)

def paint(cv):
    # Exact bounds of the two old text lines; decorative side stars remain intact.
    rect_top(cv,304,765,1094,78,(82,10,99))
    rect_top(cv,418,844,864,71,(82,10,99))
    for line,im,top in zip(LINES,glyphs,[802,863]):
        left=(1696-im.width)//2
        for dx,dy,col in [(3,4,(19,9,26)),(0,0,(244,240,244))]:
            cv.setFillColorRGB(*(v/255 for v in col))
            path=cv.beginPath()
            for y in range(im.height):
                x=0
                while x<im.width:
                    if not im.getpixel((x,y)):x+=1;continue
                    start=x
                    while x<im.width and im.getpixel((x,y)):x+=1
                    path.rect(left+start+dx,1149-top-y-1-dy,x-start,1)
            cv.drawPath(path,stroke=0,fill=1)
        t=cv.beginText();t.setTextRenderMode(3);t.setFont('CodeCyrillic',1)
        t.setTextOrigin(left,1149-top);t.textOut(line);cv.drawText(t)

# Renderable standalone artwork document, retained as the reproducible source.
single=canvas.Canvas(str(TMP/'TWITexe-front-new-slogan.pdf'),pagesize=(1696,1149))
single.drawImage(str(ASSETS/'TWIT.exe-MegaDrive-relief-front.png'),0,0,1696,1149)
paint(single);single.save()

registry=json.loads((OUT/'TWITexe-cartridge-codes-batch01.json').read_text())
for count in (5,6):
    old=PdfReader(OUT/f'TWITexe-cartridges-A4-{count}-duplex-unique.pdf')
    front=old.pages[0]
    stream=front.get_contents().get_data().decode('latin1')
    matrices=re.findall(r'q\s+([\d.\- ]+) cm\s+n .*? h W\* n',stream,re.S)
    assert len(matrices)==count
    b=io.BytesIO();cv=canvas.Canvas(b,pagesize=(float(front.mediabox.width),float(front.mediabox.height)))
    for m in matrices:
        cv.saveState();cv.transform(*map(float,m.split()))
        # Source front raster is cropped by 80 pixels on each side in the print PDF.
        cv.translate(-80,-80.223322)
        paint(cv);cv.restoreState()
    cv.save();b.seek(0)
    front.merge_page(PdfReader(b).pages[0])
    writer=PdfWriter();writer.add_page(front);writer.add_page(old.pages[1])
    writer._root_object[NameObject('/ViewerPreferences')]=DictionaryObject({NameObject('/Duplex'):NameObject('/DuplexFlipLongEdge'),NameObject('/PrintScaling'):NameObject('/None')})
    writer.add_metadata({'/Title':f'TWIT.exe - new slogan - {count} cartridges', '/Subject':'A4, 100%, duplex flip long edge. Original unique codes preserved.'})
    output=OUT/f'TWITexe-cartridges-A4-{count}-duplex-unique-new-slogan.pdf'
    with output.open('wb') as f:writer.write(f)
    check=PdfReader(output)
    assert check.pages[1].get_contents().get_data()==old.pages[1].get_contents().get_data()
    for line in LINES:assert check.pages[0].extract_text().count(line)==count
    for code in registry[str(count)]:assert check.pages[1].extract_text().count(code)==1
    print(output)
print('Checked: exact slogan on every front; all 11 codes and back-page content preserved.')
