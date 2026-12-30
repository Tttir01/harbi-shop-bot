Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Text
Imports System.Xml.Linq

''' <summary>
''' خواندن فایل اکسل .xlsx بدون کتابخانه بیرونی.
''' کلاس ZipArchive فایل را باز می‌کند و XML برگه‌ها با LINQ to XML خوانده می‌شود.
''' منطق تشخیص ستون‌ها همان منطق app.py است.
''' </summary>
Public Module XlsxParser
    Private ReadOnly SheetNs As XNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main"
    Private ReadOnly DocRelNs As XNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"
    Private ReadOnly PkgRelNs As XNamespace = "http://schemas.openxmlformats.org/package/2006/relationships"

    Private ReadOnly NameHeaders As String() = {"نام", "نامکالا", "کالا", "عنوان"}
    Private ReadOnly CodeHeaders As String() = {"کد", "کدکالا", "شناسه"}
    Private ReadOnly CategoryHeaders As String() = {"دسته", "دسته‌بندی", "گروه"}
    Private ReadOnly BuyHeaders As String() = {"قیمت‌خرید", "بهای‌خرید"}
    Private ReadOnly SellHeaders As String() = {"قیمت‌فروش", "قیمت‌خرده‌فروشی", "قیمت"}
    Private ReadOnly StockHeaders As String() = {"موجودی", "تعداد‌موجودی", "موجودی‌فعلی"}
    Private ReadOnly UnitHeaders As String() = {"واحد"}
    Private ReadOnly DescriptionHeaders As String() = {"توضیحات", "شرح"}

    Public Function Parse(source As Stream) As List(Of Product)
        If source Is Nothing Then Throw New ArgumentNullException("source")

        Using buffer As New MemoryStream()
            source.CopyTo(buffer)
            buffer.Position = 0
            Using archive As New ZipArchive(buffer, ZipArchiveMode.Read, True)
                Dim sharedStrings = ReadSharedStrings(archive)
                Dim sheetPaths = ReadSheetPaths(archive)
                If sheetPaths.Count = 0 Then
                    Throw New InvalidDataException("هیچ برگه‌ای در فایل اکسل پیدا نشد.")
                End If
                For Each sheetPath In sheetPaths
                    Dim entry = archive.GetEntry(sheetPath)
                    If entry Is Nothing Then Continue For
                    Dim products = ParseSheet(entry, sharedStrings)
                    If products.Count > 0 Then Return products
                Next
            End Using
        End Using

        Throw New InvalidDataException("ستون «نام» یا «نام کالا» در ردیف اول فایل پیدا نشد.")
    End Function

    Private Function ReadSharedStrings(archive As ZipArchive) As List(Of String)
        Dim values As New List(Of String)()
        Dim entry = archive.GetEntry("xl/sharedStrings.xml")
        If entry Is Nothing Then Return values
        Using stream = entry.Open()
            Dim document = XDocument.Load(stream)
            For Each item In document.Descendants(SheetNs + "si")
                Dim builder As New StringBuilder()
                For Each textNode In item.Descendants(SheetNs + "t")
                    builder.Append(textNode.Value)
                Next
                values.Add(builder.ToString())
            Next
        End Using
        Return values
    End Function

    Private Function ReadSheetPaths(archive As ZipArchive) As List(Of String)
        Dim paths As New List(Of String)()
        Dim workbookEntry = archive.GetEntry("xl/workbook.xml")
        Dim relsEntry = archive.GetEntry("xl/_rels/workbook.xml.rels")

        If workbookEntry IsNot Nothing AndAlso relsEntry IsNot Nothing Then
            Dim targets As New Dictionary(Of String, String)()
            Using stream = relsEntry.Open()
                Dim relsDocument = XDocument.Load(stream)
                For Each relationship In relsDocument.Descendants(PkgRelNs + "Relationship")
                    Dim idAttribute = relationship.Attribute("Id")
                    Dim targetAttribute = relationship.Attribute("Target")
                    If idAttribute Is Nothing OrElse targetAttribute Is Nothing Then Continue For
                    If String.IsNullOrEmpty(idAttribute.Value) OrElse String.IsNullOrEmpty(targetAttribute.Value) Then Continue For
                    targets(idAttribute.Value) = targetAttribute.Value
                Next
            End Using

            Using stream = workbookEntry.Open()
                Dim workbookDocument = XDocument.Load(stream)
                For Each sheet In workbookDocument.Descendants(SheetNs + "sheet")
                    Dim relAttribute = sheet.Attribute(DocRelNs + "id")
                    If relAttribute Is Nothing Then Continue For
                    Dim target As String = Nothing
                    If targets.TryGetValue(relAttribute.Value, target) Then
                        paths.Add(ResolvePath(target))
                    End If
                Next
            End Using
        End If

        If paths.Count = 0 Then
            paths.AddRange(archive.Entries _
                .Where(Function(e) e.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase) AndAlso
                                   e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) _
                .Select(Function(e) e.FullName) _
                .OrderBy(Function(p) p, StringComparer.Ordinal))
        End If

        Return paths
    End Function

    Private Function ResolvePath(target As String) As String
        Dim cleaned = target.Replace("\"c, "/"c).Trim()
        If cleaned.StartsWith("/", StringComparison.Ordinal) Then Return cleaned.TrimStart("/"c)
        If cleaned.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) Then Return cleaned
        Return "xl/" & cleaned
    End Function

    Private Function ParseSheet(entry As ZipArchiveEntry, sharedStrings As List(Of String)) As List(Of Product)
        Dim products As New List(Of Product)()
        Using stream = entry.Open()
            Dim document = XDocument.Load(stream)
            Dim rows = document.Descendants(SheetNs + "row").ToList()
            If rows.Count = 0 Then Return products

            Dim headers As New List(Of String)()
            For Each cell In rows(0).Elements(SheetNs + "c")
                Dim column = ColumnIndex(If(cell.Attribute("r") Is Nothing, String.Empty, cell.Attribute("r").Value))
                While headers.Count <= column
                    headers.Add(String.Empty)
                End While
                headers(column) = Normalizer.NormalizeHeader(CellText(cell, sharedStrings))
            Next

            Dim nameIndex = IndexOfHeader(headers, NameHeaders)
            If nameIndex < 0 Then Return products

            Dim codeIndex = IndexOfHeader(headers, CodeHeaders)
            Dim categoryIndex = IndexOfHeader(headers, CategoryHeaders)
            Dim buyIndex = IndexOfHeader(headers, BuyHeaders)
            Dim sellIndex = IndexOfHeader(headers, SellHeaders)
            Dim stockIndex = IndexOfHeader(headers, StockHeaders)
            Dim unitIndex = IndexOfHeader(headers, UnitHeaders)
            Dim descriptionIndex = IndexOfHeader(headers, DescriptionHeaders)

            For rowIndex = 1 To rows.Count - 1
                Dim cells = ReadRowCells(rows(rowIndex), sharedStrings)
                Dim name = RawText(cells, nameIndex)
                If String.IsNullOrEmpty(name) Then Continue For

                products.Add(New Product With {
                    .Name = name,
                    .NormalizedName = Normalizer.Normalize(name),
                    .Code = RawText(cells, codeIndex),
                    .Category = RawText(cells, categoryIndex),
                    .BuyPrice = NumberText(cells, buyIndex),
                    .SellPrice = NumberText(cells, sellIndex),
                    .Stock = NumberText(cells, stockIndex),
                    .Unit = RawText(cells, unitIndex),
                    .Description = RawText(cells, descriptionIndex)
                })

                If products.Count >= 20000 Then Exit For
            Next
        End Using

        Return products
    End Function

    Private Function IndexOfHeader(headers As List(Of String), candidates As String()) As Integer
        For i = 0 To headers.Count - 1
            For Each candidate In candidates
                If String.Equals(headers(i), candidate, StringComparison.Ordinal) Then Return i
            Next
        Next
        Return -1
    End Function

    Private Function ReadRowCells(row As XElement, sharedStrings As List(Of String)) As Dictionary(Of Integer, String)
        Dim cells As New Dictionary(Of Integer, String)()
        Dim nextIndex = 0
        For Each cell In row.Elements(SheetNs + "c")
            Dim referenceAttribute = cell.Attribute("r")
            Dim index = nextIndex
            If referenceAttribute IsNot Nothing AndAlso Not String.IsNullOrEmpty(referenceAttribute.Value) Then
                index = ColumnIndex(referenceAttribute.Value)
            End If
            cells(index) = CellText(cell, sharedStrings)
            nextIndex = index + 1
        Next
        Return cells
    End Function

    Private Function CellText(cell As XElement, sharedStrings As List(Of String)) As String
        Dim typeAttribute = cell.Attribute("t")
        Dim cellType = If(typeAttribute Is Nothing, String.Empty, typeAttribute.Value)

        If String.Equals(cellType, "inlineStr", StringComparison.Ordinal) Then
            Dim inline = cell.Element(SheetNs + "is")
            If inline Is Nothing Then Return String.Empty
            Return String.Concat(inline.Descendants(SheetNs + "t").Select(Function(t) t.Value))
        End If

        Dim valueElement = cell.Element(SheetNs + "v")
        Dim raw = If(valueElement Is Nothing, String.Empty, valueElement.Value)

        If String.Equals(cellType, "s", StringComparison.Ordinal) Then
            Dim sharedIndex As Integer
            If Integer.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, sharedIndex) AndAlso
               sharedIndex >= 0 AndAlso sharedIndex < sharedStrings.Count Then
                Return sharedStrings(sharedIndex)
            End If
            Return String.Empty
        End If

        Return raw
    End Function

    Private Function ColumnIndex(reference As String) As Integer
        Dim index = 0
        For Each ch As Char In reference
            If ch >= "A"c AndAlso ch <= "Z"c Then
                index = index * 26 + (AscW(ch) - AscW("A"c) + 1)
            ElseIf ch >= "a"c AndAlso ch <= "z"c Then
                index = index * 26 + (AscW(ch) - AscW("a"c) + 1)
            Else
                Exit For
            End If
        Next
        Return Math.Max(index - 1, 0)
    End Function

    Private Function RawText(cells As Dictionary(Of Integer, String), index As Integer) As String
        If index < 0 Then Return Nothing
        Dim value As String = Nothing
        If Not cells.TryGetValue(index, value) Then Return Nothing
        If value Is Nothing Then Return Nothing
        Dim text = value.Trim()
        If text.Length = 0 Then Return Nothing
        Return text
    End Function

    Private Function NumberText(cells As Dictionary(Of Integer, String), index As Integer) As String
        Dim text = RawText(cells, index)
        If text Is Nothing Then Return Nothing
        Dim number As Decimal
        Dim normalized = Normalizer.ToAsciiDigits(text).Replace(",", "").Replace("٬", "").Replace(" ", "")
        If Decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, number) Then
            If number = Decimal.Truncate(number) Then
                Return number.ToString("#,##0", CultureInfo.InvariantCulture)
            End If
            Return number.ToString("#,##0.##", CultureInfo.InvariantCulture)
        End If
        Return text
    End Function
End Module
