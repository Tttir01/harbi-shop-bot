Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports Org.Json

''' <summary>
''' نگه‌داری فهرست کالاها روی حافظه داخلی برنامه (catalog.json)
''' تا با بستن برنامه، فهرست بارگذاری‌شده از بین نرود.
''' </summary>
Public Module CatalogStore
    Private Const FileName As String = "catalog.json"

    Private Function FilePath(context As Android.Content.Context) As String
        Return Path.Combine(context.FilesDir.AbsolutePath, FileName)
    End Function

    Public Sub Save(context As Android.Content.Context, products As List(Of Product), sourceName As String)
        Dim root As New JSONObject()
        root.Put("source", If(sourceName, String.Empty))
        root.Put("saved_at", DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture))

        Dim items As New JSONArray()
        For Each product In products
            Dim item As New JSONObject()
            item.Put("name", product.Name)
            item.Put("normalized", product.NormalizedName)
            PutOptional(item, "code", product.Code)
            PutOptional(item, "category", product.Category)
            PutOptional(item, "buy_price", product.BuyPrice)
            PutOptional(item, "sell_price", product.SellPrice)
            PutOptional(item, "stock", product.Stock)
            PutOptional(item, "unit", product.Unit)
            PutOptional(item, "description", product.Description)
            items.Put(item)
        Next

        root.Put("products", items)
        File.WriteAllText(FilePath(context), root.ToString(), Encoding.UTF8)
    End Sub

    Public Function Load(context As Android.Content.Context) As CatalogSnapshot
        Dim snapshot As New CatalogSnapshot()
        Dim path = FilePath(context)
        If Not File.Exists(path) Then Return snapshot

        Try
            Dim text = File.ReadAllText(path, Encoding.UTF8)
            Dim root As New JSONObject(text)
            snapshot.SourceName = root.OptString("source")

            Dim items = root.OptJSONArray("products")
            If items Is Nothing Then Return snapshot

            For i = 0 To items.Length() - 1
                Dim item = items.OptJSONObject(i)
                If item Is Nothing Then Continue For
                Dim product As New Product()
                product.Name = item.OptString("name")
                product.NormalizedName = item.OptString("normalized")
                If String.IsNullOrEmpty(product.NormalizedName) Then
                    product.NormalizedName = Normalizer.Normalize(product.Name)
                End If
                product.Code = OptionalText(item, "code")
                product.Category = OptionalText(item, "category")
                product.BuyPrice = OptionalText(item, "buy_price")
                product.SellPrice = OptionalText(item, "sell_price")
                product.Stock = OptionalText(item, "stock")
                product.Unit = OptionalText(item, "unit")
                product.Description = OptionalText(item, "description")
                snapshot.Products.Add(product)
            Next
        Catch ex As Exception
            ' فایل خراب نباید برنامه را متوقف کند؛ فهرست خالی برگردانده می‌شود.
            snapshot.Products.Clear()
            snapshot.SourceName = Nothing
        End Try

        Return snapshot
    End Function

    Private Sub PutOptional(target As JSONObject, key As String, value As String)
        If String.IsNullOrEmpty(value) Then Return
        target.Put(key, value)
    End Sub

    Private Function OptionalText(source As JSONObject, key As String) As String
        Dim value = source.OptString(key)
        If String.IsNullOrEmpty(value) Then Return Nothing
        Return value
    End Function
End Module
