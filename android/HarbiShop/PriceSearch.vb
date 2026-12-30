Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Net.Http
Imports System.Text
Imports Org.Json

''' <summary>
''' جست‌وجوی قیمت آنلاین در فروشگاه‌های ایرانی.
''' اول API عمومی ترب، بعد API عمومی دیجی‌کالا و در پایان لینک‌های جست‌وجوی مستقیم.
''' هیچ قیمتی حدس زده نمی‌شود؛ اگر قیمت از پاسخ فروشگاه قابل استخراج نباشد، فقط لینک نمایش داده می‌شود.
''' </summary>
Public Module PriceSearch
    Private Const UserAgent As String =
        "Mozilla/5.0 (Linux; Android 13) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120 Mobile Safari/537.36"

    Public Function OnlineSection(productName As String) As String
        Dim lines As New List(Of String)()
        lines.Add(String.Empty)
        lines.Add("🌐 بررسی قیمت آنلاین از فروشگاه‌های ایرانی:")

        Dim items As List(Of PriceItem) = Nothing
        Try
            items = TryTorob(productName)
            If items Is Nothing OrElse items.Count = 0 Then items = TryDigikala(productName)
        Catch ex As Exception
            items = Nothing
        End Try

        If items Is Nothing Then
            lines.Add("جست‌وجوی خودکار وب در دسترس نبود؛ قیمت آنلاین نامشخص است.")
        ElseIf items.Count = 0 Then
            lines.Add("نتیجه قابل استفاده‌ای پیدا نشد؛ قیمت آنلاین نامشخص است.")
        Else
            For Each item In items
                lines.Add("• " & item.Title)
                If String.IsNullOrEmpty(item.PriceText) Then
                    lines.Add("  قیمت قابل تأیید از نتیجه جست‌وجو پیدا نشد.")
                Else
                    lines.Add("  قیمت درج‌شده در نتیجه جست‌وجو: " & item.PriceText & " (نیازمند تأیید در صفحه فروشنده)")
                End If
                lines.Add("  لینک: " & item.Url)
            Next
        End If

        lines.Add(String.Empty)
        lines.Add("لینک‌های جست‌وجوی مستقیم (رایگان؛ قیمت تا زمان بررسی صفحه فروشنده تأیید نشده است):")
        For Each link In DirectLinks(productName)
            lines.Add("• " & link.Key & ": " & link.Value)
        Next

        lines.Add(String.Empty)
        lines.Add("⚠️ قیمت آنلاین ممکن است قدیمی یا مربوط به مدل متفاوت باشد. پیش از خرید صفحه فروشنده را بررسی کنید. قیمت و موجودی ثبت‌شده تغییر نمی‌کند و هیچ مقدار نامشخصی حدس زده نمی‌شود.")

        Return String.Join(vbCrLf, lines)
    End Function

    ''' <summary>لینک جست‌وجوی مستقیم فروشگاه‌های ایرانی (بدون نیاز به کلید API).</summary>
    Public Function DirectLinks(productName As String) As List(Of KeyValuePair(Of String, String))
        Dim query = Uri.EscapeDataString(productName)
        Return New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)("ترب", "https://torob.com/search/?query=" & query),
            New KeyValuePair(Of String, String)("ایمالز", "https://emalls.ir/Search.aspx?Search=" & query),
            New KeyValuePair(Of String, String)("دیجی‌کالا", "https://www.digikala.com/search/?q=" & query),
            New KeyValuePair(Of String, String)("کودک‌آموز", "https://kodakamoz.com/?s=" & query & "&post_type=product"),
            New KeyValuePair(Of String, String)("تحریرگستر", "https://tahrirgostar.com/?s=" & query),
            New KeyValuePair(Of String, String)("رزونی", "https://rezoni.ir/?s=" & query),
            New KeyValuePair(Of String, String)("کالا۳۵", "https://kala35.com/?s=" & query)
        }
    End Function

    Private Function TryTorob(productName As String) As List(Of PriceItem)
        Dim items As New List(Of PriceItem)()
        Dim url As String = "https://api.torob.com/v4/base-product/search/?q=" & Uri.EscapeDataString(productName) &
                            "&page=0&size=10&sort=popularity&source=torob_search"
        Dim body = GetJson(url)
        If String.IsNullOrEmpty(body) Then Return items

        Dim json As New JSONObject(body)
        Dim results = json.OptJSONArray("results")
        If results Is Nothing Then Return items

        For i = 0 To results.Length() - 1
            Dim entry = results.OptJSONObject(i)
            If entry Is Nothing Then Continue For

            Dim title = FirstNonEmpty(entry.OptString("name1"), entry.OptString("name2"),
                                      entry.OptString("name"), entry.OptString("title"))
            Dim link = entry.OptString("web_client_absolute_url")
            Dim randomKey = entry.OptString("random_key")
            If Not String.IsNullOrEmpty(randomKey) Then
                link = "https://torob.com/p/" & randomKey & "/"
            ElseIf Not String.IsNullOrEmpty(link) AndAlso Not link.StartsWith("http", StringComparison.OrdinalIgnoreCase) Then
                link = "https://torob.com" & link
            End If

            If String.IsNullOrEmpty(title) OrElse String.IsNullOrEmpty(link) Then Continue For

            Dim priceText = entry.OptString("price_text")
            Dim rawPrice = ReadNumber(entry, "price")
            If rawPrice > 0 Then
                priceText = rawPrice.ToString("#,##0", CultureInfo.InvariantCulture) & " تومان"
            End If

            items.Add(New PriceItem With {.Title = title, .Url = link, .PriceText = priceText})
            If items.Count >= 3 Then Exit For
        Next

        Return items
    End Function

    Private Function TryDigikala(productName As String) As List(Of PriceItem)
        Dim items As New List(Of PriceItem)()
        Dim url As String = "https://api.digikala.com/v1/search/?q=" & Uri.EscapeDataString(productName) & "&page=1"
        Dim body = GetJson(url)
        If String.IsNullOrEmpty(body) Then Return items

        Dim json As New JSONObject(body)
        Dim data = json.OptJSONObject("data")
        If data Is Nothing Then Return items

        Dim products = data.OptJSONArray("products")
        If products Is Nothing Then Return items

        For i = 0 To products.Length() - 1
            Dim entry = products.OptJSONObject(i)
            If entry Is Nothing Then Continue For

            Dim title = FirstNonEmpty(entry.OptString("title_fa"), entry.OptString("title"), entry.OptString("title_en"))
            Dim link = entry.OptString("url")
            If String.IsNullOrEmpty(link) Then
                Dim productId = entry.OptString("id")
                If Not String.IsNullOrEmpty(productId) Then link = "/product/dkp-" & productId & "/"
            End If
            If Not String.IsNullOrEmpty(link) AndAlso Not link.StartsWith("http", StringComparison.OrdinalIgnoreCase) Then
                link = "https://www.digikala.com" & link
            End If
            If String.IsNullOrEmpty(title) OrElse String.IsNullOrEmpty(link) Then Continue For

            Dim rial = 0L
            Dim priceObject = entry.OptJSONObject("price")
            If priceObject IsNot Nothing Then rial = ReadLong(priceObject, "selling_price")
            If rial <= 0L Then
                Dim variant = entry.OptJSONObject("default_variant")
                If variant IsNot Nothing Then
                    Dim variantPrice = variant.OptJSONObject("price")
                    If variantPrice IsNot Nothing Then rial = ReadLong(variantPrice, "selling_price")
                End If
            End If
            If rial <= 0L Then rial = ReadLong(entry, "selling_price_rial")

            Dim priceText = String.Empty
            If rial > 0L Then
                priceText = (rial \ 10L).ToString("#,##0", CultureInfo.InvariantCulture) & " تومان"
            End If

            items.Add(New PriceItem With {.Title = title, .Url = link, .PriceText = priceText})
            If items.Count >= 3 Then Exit For
        Next

        Return items
    End Function

    Private Function GetJson(url As String) As String
        Try
            Using client As New HttpClient()
                client.Timeout = TimeSpan.FromSeconds(20)
                Using request As New HttpRequestMessage(HttpMethod.Get, url)
                    request.Headers.TryAddWithoutValidation("User-Agent", UserAgent)
                    request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*")
                    request.Headers.TryAddWithoutValidation("Accept-Language", "fa-IR,fa;q=0.9,en;q=0.7")
                    Using response = client.SendAsync(request).GetAwaiter().GetResult()
                        If Not response.IsSuccessStatusCode Then Return Nothing
                        Dim bytes = response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
                        If bytes Is Nothing OrElse bytes.Length = 0 Then Return Nothing
                        Return Encoding.UTF8.GetString(bytes)
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Private Function ReadNumber(source As JSONObject, key As String) As Double
        Try
            Return source.OptDouble(key)
        Catch ex As Exception
            Return 0
        End Try
    End Function

    Private Function ReadLong(source As JSONObject, key As String) As Long
        Try
            Return source.OptLong(key)
        Catch ex As Exception
            Return 0L
        End Try
    End Function

    Private Function FirstNonEmpty(ParamArray values As String()) As String
        For Each value In values
            If Not String.IsNullOrEmpty(value) Then Return value
        Next
        Return String.Empty
    End Function
End Module
