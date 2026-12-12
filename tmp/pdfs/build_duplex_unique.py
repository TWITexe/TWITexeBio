from pathlib import Path
import io, re, json, secrets
from PIL import Image, ImageDraw, ImageFont
from pypdf import PdfReader, PdfWriter
from pypdf.generic import DictionaryObject, NameObject, BooleanObject
from reportlab.pdfgen import canvas

ROOT = Path(r'D:/Programms/Unity/TWITexeBio')
OUT = ROOT / 'output/pdf'
TMP = ROOT / 'tmp/pdfs'
ASSETS = ROOT / 'Docs/Mockups/MegaDrive-Model'
W = 1536.0
H = 988.7766781
shell = str(ASSETS / 'TWIT.exe-MegaDrive-back-pixel-v4-shadow.png')
art = str(ASSETS / 'TWIT.exe-back-artwork-print.png')
registry_path=OUT/'TWITexe-cartridge-codes-batch01.json'
if registry_path.exists():
    registry=json.loads(registry_path.read_text(encoding='utf-8'))
else:
    registry={}; used={'K7M4R9'}
    for count in (5,6):
        registry[str(count)]=[]
        while len(registry[str(count)])<count:
            chars=[secrets.choice('ABCDEFGHJKLMNPQRSTUVWXYZ') for _ in range(3)]+[secrets.choice('23456789') for _ in range(3)]
            secrets.SystemRandom().shuffle(chars)
            code=''.join(chars)
            if code not in used:registry[str(count)].append(code);used.add(code)
    registry_path.write_text(json.dumps(registry,indent=2),encoding='utf-8')
allcodes=[s for values in registry.values() for s in values]
assert len(allcodes)==len(set(allcodes))==11
assert all(re.fullmatch(r'[A-Z2-9]{6}',s) and any(c.isalpha() for c in s) and any(c.isdigit() for c in s) for s in allcodes)
font=ImageFont.truetype('C:/Windows/Fonts/consolab.ttf',28)

def draw_unique_code(cv,code):
    # Draw native-resolution binary glyphs as 1x1 vector cells. No resampling.
    mask=Image.new('1',(300,70));d=ImageDraw.Draw(mask);x=5
    for ch in code:
        d.text((x,3),ch,font=font,fill=1)
        x+=round(d.textlength(ch,font=font))+7
    mask=mask.crop(mask.getbbox());left=round(192-mask.width/2)
    assert 123<=left and left+mask.width<=261 and mask.height<=23
    cv.setFillColorRGB(223/255,181/255,237/255)
    cv.rect(123,248-130-27,138,27,stroke=0,fill=1)
    cv.setFillColorRGB(18/255,8/255,25/255)
    for y in range(mask.height):
        x=0
        while x<mask.width:
            if not mask.getpixel((x,y)):x+=1;continue
            start=x
            while x<mask.width and mask.getpixel((x,y)):x+=1
            cv.rect(left+start,248-134-y-1,x-start,1,stroke=0,fill=1)
    # Invisible searchable text enables independent per-card code verification.
    t=cv.beginText();t.setTextRenderMode(3);t.setFont('Helvetica',1);t.setTextOrigin(left,100);t.textOut(code);cv.drawText(t)

def mapped(m, p):
    a,b,c,d,e,f=m; x,y=p
    return a*x+c*y+e, b*x+d*y+f

reports=[]
for count in (5,6):
    src=PdfReader(OUT / f'TWITexe-cartridges-A4-{count}.pdf')
    page=src.pages[0]
    pw,ph=float(page.mediabox.width),float(page.mediabox.height)
    content=page.get_contents().get_data().decode('latin1')
    blocks=re.findall(r'q\s+([\d.\- ]+) cm\s+n (.*?) h W\* n',content,re.S)
    assert len(blocks)==count
    buf=io.BytesIO()
    cv=canvas.Canvas(buf,pagesize=(pw,ph),pageCompression=1)
    contours=[]
    for card_index,(matrix, clip) in enumerate(blocks):
        code=registry[str(count)][card_index]
        m=tuple(map(float,matrix.split()))
        a,b,c,d,e,f=m
        # Reflect the sheet's positions and reverse local X to keep text readable.
        bm=(a,-b,-c,d,pw-e-a*W,f+b*W)
        pts=[(float(x),float(y)) for x,y in re.findall(r'([\d.\-]+) ([\d.\-]+) [ml]',clip)]
        assert len(pts)>=4
        backpts=[(W-x,y) for x,y in pts]
        err=max(max(abs(u-v) for u,v in zip(mapped(bm,pb),(pw-mapped(m,pf)[0],mapped(m,pf)[1]))) for pf,pb in zip(pts,backpts))
        assert err<1e-9,err
        contours.append({'code':code,'front_matrix':m,'back_matrix':bm,'front_points':[mapped(m,p) for p in pts], 'back_points':[mapped(bm,p) for p in backpts], 'max_alignment_error_pt':err})
        cv.saveState()
        cv.transform(*bm)
        path=cv.beginPath();path.moveTo(*backpts[0])
        for pt in backpts[1:]:path.lineTo(*pt)
        path.close();cv.clipPath(path,stroke=0,fill=0)
        cv.setFillColorRGB(22/255,21/255,27/255)
        cv.rect(0,0,W,H,stroke=0,fill=1)
        cv.translate(0,-0.223322)
        cv.scale(1536/384,989/248)
        cv.drawImage(shell,0,0,width=384,height=248,mask='auto')
        # The editable label sits at x=38, y(top)=3; its lower corners are rounded.
        cv.saveState()
        lp=cv.beginPath();lp.moveTo(38,245);lp.lineTo(346,245);lp.lineTo(346,39)
        lp.curveTo(346,30.1634,338.8366,23,330,23)
        lp.lineTo(54,23);lp.curveTo(45.1634,23,38,30.1634,38,39)
        lp.close();cv.clipPath(lp,stroke=0,fill=0)
        cv.drawImage(art,38,23,width=308,height=222,mask='auto')
        draw_unique_code(cv,code)
        cv.restoreState();cv.restoreState()
    cv.showPage();cv.save();buf.seek(0)
    back=PdfReader(buf).pages[0]
    for xobj in back['/Resources']['/XObject'].get_object().values():
        obj=xobj.get_object()
        if obj.get('/Subtype')=='/Image':obj[NameObject('/Interpolate')]=BooleanObject(False)
    writer=PdfWriter();writer.add_page(page);writer.add_page(back)
    writer.add_metadata({'/Title':f'TWIT.exe - A4 duplex - {count} cartridges', '/Subject':'A4 portrait; 100% actual size; duplex flip long edge. Page 1 front, page 2 back.', '/Creator':'TWIT.exe print layout'})
    writer._root_object[NameObject('/ViewerPreferences')]=DictionaryObject({NameObject('/Duplex'):NameObject('/DuplexFlipLongEdge'),NameObject('/PrintScaling'):NameObject('/None')})
    target=OUT / f'TWITexe-cartridges-A4-{count}-duplex-unique.pdf'
    with target.open('wb') as stream:writer.write(stream)
    check=PdfReader(target)
    assert len(check.pages)==2
    extracted=check.pages[1].extract_text()
    assert all(extracted.count(code)==1 for code in registry[str(count)]),extracted
    assert check.pages[0].get_contents().get_data()==page.get_contents().get_data()
    assert all(abs(float(p.mediabox.width)-pw)<1e-7 and abs(float(p.mediabox.height)-ph)<1e-7 for p in check.pages)
    report={'count':count,'page_pt':[pw,ph],'size_mm':[abs(a or b)*W*25.4/72,abs(a or b)*H*25.4/72], 'contours':contours,'file':str(target)}
    reports.append(report)
    print(json.dumps({k:v for k,v in report.items() if k!='contours'}))
    # Independent vector overlay: mirrored back contour should coincide with front.
    proof=canvas.Canvas(str(TMP/f'alignment-{count}.pdf'),pagesize=(pw,ph))
    for record in contours:
        for color,points in (((1,0,0),record['front_points']),((0,0.6,0.8),[(pw-x,y) for x,y in record['back_points']])):
            proof.setStrokeColorRGB(*color);proof.setLineWidth(0.25)
            p=proof.beginPath();p.moveTo(*points[0])
            for pt in points[1:]:p.lineTo(*pt)
            p.close();proof.drawPath(p,stroke=1,fill=0)
    proof.save()
(TMP/'duplex-unique-check.json').write_text(json.dumps(reports,indent=2),encoding='utf-8')
lines=['TWIT.exe — уникальные коды, партия 01','11 кодов без повторов между обоими листами.','Позиции указаны при просмотре второй страницы PDF (оборота).','']
for report in reports:
    lines.append(f"Лист на {report['count']} картриджей")
    groups={'Левый столбец':[],'Правый столбец':[]}
    for record in report['contours']:
        cx,cy=mapped(record['back_matrix'],(W/2,H/2))
        groups['Левый столбец' if cx<report['page_pt'][0]/2 else 'Правый столбец'].append((cy,record['code']))
    for label,items in groups.items():
        lines.append(label+' (сверху вниз):')
        for i,(_,code) in enumerate(sorted(items,reverse=True),1):lines.append(f'  {i}. {code}')
    lines.append('')
(OUT/'TWITexe-cartridge-codes-batch01.txt').write_text('\n'.join(lines),encoding='utf-8-sig')
print('Validated 11 distinct codes, each exactly 6 characters, 3 letters and 3 digits.')
