Imports System.Collections.Generic
Imports System.Linq

''' <summary>
''' جست‌وجوی کالا در فهرست اکسل و ساخت پاسخ فارسی.
''' رفتار این کلاس معادل تابع product_reply در app.py است.
''' </summary>
Public Module ProductSearch
    Public Function Find(products As List(Of Product), query As String) As SearchAnswer
        Dim answer As New SearchAnswer()

        If products Is Nothing OrElse products.Count = 0 Then
            answer.Text = Texts.NoCatalog
            Return answer
        End If

        Dim normalizedQuery = Normalizer.Normalize(query)
        If normalizedQuery.Length = 0 Then
            answer.Text = Texts.AskName
            Return answer
        End If

        Dim exact = products.Where(Function(p) p.NormalizedName = normalizedQuery OrElse
                                               (p.Code IsNot Nothing AndAlso Normalizer.Normalize(p.Code) = normalizedQuery)).ToList()
        Dim matches = exact
        If matches.Count = 0 Then
            matches = products.Where(Function(p) p.NormalizedName.Contains(normalizedQuery) OrElse
                                             normalizedQuery.Contains(p.NormalizedName)).ToList()
        End If

        If matches.Count = 0 Then
            answer.Text = String.Format(Texts.NotFound, query)
            Return answer
        End If

        If matches.Count > 1 Then
            Dim lines As New List(Of String) From {Texts.Multiple}
            For Each product In matches.Take(8)
                Dim suffix = If(product.Code Is Nothing, String.Empty, " (کد: " & product.Code & ")")
                lines.Add("• " & product.Name & suffix)
            Next
            If matches.Count > 8 Then lines.Add("نتایج بیشتری هم وجود دارد.")
            answer.Text = String.Join(vbCrLf, lines)
            Return answer
        End If

        answer.MatchedProduct = matches(0)
        answer.Text = Describe(answer.MatchedProduct)
        Return answer
    End Function

    ''' <summary>ساخت متن قیمت و موجودی ثبت‌شده در اکسل.</summary>
    Public Function Describe(product As Product) As String
        Dim lines As New List(Of String)()
        lines.Add("📦 " & product.Name)

        If Not String.IsNullOrEmpty(product.Code) Then lines.Add("کد کالا: " & product.Code)
        If Not String.IsNullOrEmpty(product.Category) Then lines.Add("دسته: " & product.Category)

        If String.IsNullOrEmpty(product.SellPrice) Then
            lines.Add("قیمت فروش ثبت‌شده: " & Texts.NotRecorded)
        Else
            lines.Add("قیمت فروش ثبت‌شده: " & product.SellPrice & " تومان")
        End If

        If String.IsNullOrEmpty(product.Stock) Then
            lines.Add("موجودی ثبت‌شده: " & Texts.NotRecorded)
        Else
            Dim unitSuffix = If(String.IsNullOrEmpty(product.Unit), String.Empty, " " & product.Unit)
            lines.Add("موجودی ثبت‌شده: " & product.Stock & unitSuffix)
        End If

        If Not String.IsNullOrEmpty(product.BuyPrice) Then
            lines.Add("قیمت خرید ثبت‌شده: " & product.BuyPrice & " تومان")
        End If

        Return String.Join(vbCrLf, lines)
    End Function
End Module
