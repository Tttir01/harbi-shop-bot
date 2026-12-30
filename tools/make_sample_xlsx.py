#!/usr/bin/env python3
"""Generate a small sample .xlsx catalog so the Android app can be tested.

Only the standard library is used; cells are written as inline strings so the
file opens in Excel, LibreOffice and Google Sheets.
"""
import zipfile
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]
TARGET = ROOT / "android" / "sample-catalog.xlsx"

HEADERS = ["نام", "کد", "دسته", "قیمت خرید", "قیمت فروش", "موجودی", "واحد"]
ROWS = [
    ["دفتر ۶۰ برگ کلاسور", "1001", "دفتر", 28000, 38000, 24, "عدد"],
    ["دفتر ۱۰۰ برگ سیمی", "1002", "دفتر", 42000, 55000, 12, "عدد"],
    ["خودکار بیک آبی", "2001", "نوشت‌افزار", 8000, 12000, 60, "عدد"],
    ["خودکار قرمز فریکشن", "2002", "نوشت‌افزار", 9000, 14000, 0, "عدد"],
    ["مداد مشکی HB", "2003", "نوشت‌افزار", 5000, 8000, 48, "عدد"],
    ["مداد تراش فلزی", "2004", "نوشت‌افزار", 15000, 22000, 15, "عدد"],
    ["پاک‌کن کنو", "2005", "نوشت‌افزار", 4000, 7000, 30, "عدد"],
    ["ماژیک وایت‌برد", "2006", "نوشت‌افزار", 18000, 26000, 8, "عدد"],
    ["کاغذ A4 بسته ۵۰۰ برگ", "3001", "کاغذ", 195000, 235000, 6, "بسته"],
    ["پرونده کلاسور A4", "3002", "اداری", 32000, 45000, 18, "عدد"],
    ["پوشه دکمه‌ای شفاف", "3003", "اداری", 6000, 10000, 40, "عدد"],
    ["استابلر کوچک", "3004", "اداری", 65000, 85000, None, "عدد"],
    ["منگنه ۲۴/۶", "3005", "اداری", 12000, 18000, 25, "جعبه"],
    ["چسب نواری شفاف", "3006", "اداری", 9000, 15000, 20, "عدد"],
]


def cell(ref, value):
    if value is None:
        return f'<c r="{ref}" t="inlineStr"><is><t></t></is></c>'
    if isinstance(value, (int, float)):
        return f'<c r="{ref}"><v>{value}</v></c>'
    return f'<c r="{ref}" t="inlineStr"><is><t>{escape(str(value))}</t></is></c>'


def column_name(index):
    name = ""
    index += 1
    while index > 0:
        index, remainder = divmod(index - 1, 26)
        name = chr(65 + remainder) + name
    return name


def sheet_xml():
    rows = []
    for row_index, values in enumerate([HEADERS] + ROWS, start=1):
        cells = "".join(
            cell(f"{column_name(col)}{row_index}", value)
            for col, value in enumerate(values)
        )
        rows.append(f'<row r="{row_index}">{cells}</row>')
    return (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
        '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
        "<sheetData>" + "".join(rows) + "</sheetData></worksheet>"
    )


def main():
    content_types = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
        '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
        '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
        '<Default Extension="xml" ContentType="application/xml"/>'
        '<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>'
        '<Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>'
        '<Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>'
        "</Types>"
    )
    root_rels = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
        '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>'
        "</Relationships>"
    )
    workbook = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
        '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" '
        'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">'
        '<sheets><sheet name="کالاها" sheetId="1" r:id="rId1"/></sheets></workbook>'
    )
    workbook_rels = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
        '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>'
        '<Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>'
        "</Relationships>"
    )
    styles = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
        '<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
        '<fonts count="1"><font><sz val="11"/><name val="Calibri"/></font></fonts>'
        '<fills count="1"><fill><patternFill patternType="none"/></fill></fills>'
        '<borders count="1"><border/></borders>'
        '<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>'
        '<cellXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/></cellXfs>'
        "</styleSheet>"
    )

    TARGET.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(TARGET, "w", zipfile.ZIP_DEFLATED) as archive:
        archive.writestr("[Content_Types].xml", content_types)
        archive.writestr("_rels/.rels", root_rels)
        archive.writestr("xl/workbook.xml", workbook)
        archive.writestr("xl/_rels/workbook.xml.rels", workbook_rels)
        archive.writestr("xl/styles.xml", styles)
        archive.writestr("xl/worksheets/sheet1.xml", sheet_xml())
    print("wrote", TARGET)


if __name__ == "__main__":
    main()
