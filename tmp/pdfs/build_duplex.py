from pathlib import Path
import io, re, json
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
    for matrix, clip in blocks:
        m=tuple(map(float,matrix.split()))
        a,b,c,d,e,f=m
        # Reflect the sheet's positions and reverse local X to keep text readable.
        bm=(a,-b,-c,d,pw-e-a*W,f+b*W)
        pts=[(float(x),float(y)) for x,y in re.findall(r'([\d.\-]+) ([\d.\-]+) [ml]',clip)]
        assert len(pts)>=4
        backpts=[(W-x,y) for x,y in pts]
        err=max(max(abs(u-v) for u,v in zip(mapped(bm,pb),(pw-mapped(m,pf)[0],mapped(m,pf)[1]))) for pf,pb in zip(pts,backpts))
        assert err<1e-9,err
        contours.append({'front_matrix':m,'back_matrix':bm,'front_points':[mapped(m,p) for p in pts], 'back_points':[mapped(bm,p) for p in backpts], 'max_alignment_error_pt':err})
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
        cv.restoreState();cv.restoreState()
    cv.showPage();cv.save();buf.seek(0)
    back=PdfReader(buf).pages[0]
    for xobj in back['/Resources']['/XObject'].get_object().values():
        obj=xobj.get_object()
        if obj.get('/Subtype')=='/Image':obj[NameObject('/Interpolate')]=BooleanObject(False)
    writer=PdfWriter();writer.add_page(page);writer.add_page(back)
    writer.add_metadata({'/Title':f'TWIT.exe - A4 duplex - {count} cartridges', '/Subject':'A4 portrait; 100% actual size; duplex flip long edge. Page 1 front, page 2 back.', '/Creator':'TWIT.exe print layout'})
    writer._root_object[NameObject('/ViewerPreferences')]=DictionaryObject({NameObject('/Duplex'):NameObject('/DuplexFlipLongEdge'),NameObject('/PrintScaling'):NameObject('/None')})
    target=OUT / f'TWITexe-cartridges-A4-{count}-duplex.pdf'
    with target.open('wb') as stream:writer.write(stream)
    check=PdfReader(target)
    assert len(check.pages)==2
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
(TMP/'duplex-alignment-check.json').write_text(json.dumps(reports,indent=2),encoding='utf-8')
