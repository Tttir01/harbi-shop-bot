Imports System.Collections.Generic

''' <summary>یک ردیف کالا که از فایل اکسل خوانده می‌شود.</summary>
Public Class Product
    Public Property Name As String = String.Empty
    Public Property NormalizedName As String = String.Empty
    Public Property Code As String = Nothing
    Public Property Category As String = Nothing
    Public Property BuyPrice As String = Nothing
    Public Property SellPrice As String = Nothing
    Public Property Stock As String = Nothing
    Public Property Unit As String = Nothing
    Public Property Description As String = Nothing
End Class

''' <summary>نتیجه جست‌وجوی یک کالا در فهرست داخلی.</summary>
Public Class SearchAnswer
    Public Property Text As String = String.Empty
    Public Property MatchedProduct As Product = Nothing
End Class

''' <summary>یک نتیجه قیمت که از فروشگاه اینترنتی دریافت شده است.</summary>
Public Class PriceItem
    Public Property Title As String = String.Empty
    Public Property Url As String = String.Empty
    Public Property PriceText As String = String.Empty
End Class

''' <summary>فهرست ذخیره‌شده روی حافظه برنامه.</summary>
Public Class CatalogSnapshot
    Public Property SourceName As String = Nothing
    Public Property Products As List(Of Product) = New List(Of Product)()
End Class
