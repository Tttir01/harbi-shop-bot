Imports System.Text
Imports System.Text.RegularExpressions

''' <summary>
''' یکسان‌سازی متن فارسی: تبدیل ی/ك عربی، حذف اعراب و تبدیل ارقام فارسی/عربی به انگلیسی.
''' همان رفتاری که در app.py پیاده شده است.
''' </summary>
Public Module Normalizer
    Private ReadOnly Diacritics As New Regex("[\u064B-\u065F\u0670\u0640]", RegexOptions.Compiled)
    Private ReadOnly IllegalChars As New Regex("[^\w\s.\-/]", RegexOptions.Compiled)
    Private ReadOnly ExtraSpaces As New Regex("\s+", RegexOptions.Compiled)

    Public Function Normalize(value As String) As String
        If String.IsNullOrEmpty(value) Then Return String.Empty
        Dim builder As New StringBuilder(value.Length)
        For Each ch As Char In value.Trim().ToLowerInvariant()
            builder.Append(MapChar(ch))
        Next
        Dim text As String = builder.ToString()
        text = Diacritics.Replace(text, String.Empty)
        text = IllegalChars.Replace(text, " ")
        Return ExtraSpaces.Replace(text, " ").Trim()
    End Function

    ''' <summary>مثل Normalize ولی بدون فاصله؛ برای تطبیق سرستون‌های اکسل.</summary>
    Public Function NormalizeHeader(value As String) As String
        Return Normalize(value).Replace(" ", String.Empty)
    End Function

    ''' <summary>تبدیل ارقام فارسی و عربی به ارقام انگلیسی.</summary>
    Public Function ToAsciiDigits(value As String) As String
        If String.IsNullOrEmpty(value) Then Return String.Empty
        Dim builder As New StringBuilder(value.Length)
        For Each ch As Char In value
            builder.Append(MapChar(ch))
        Next
        Return builder.ToString()
    End Function

    Private Function MapChar(ch As Char) As Char
        Select Case ch
            Case "ي"c, "ى"c
                Return "ی"c
            Case "ك"c
                Return "ک"c
            Case "ۀ"c
                Return "ه"c
        End Select
        If ch >= "۰"c AndAlso ch <= "۹"c Then
            Return ChrW(AscW(ch) - AscW("۰"c) + AscW("0"c))
        End If
        If ch >= "٠"c AndAlso ch <= "٩"c Then
            Return ChrW(AscW(ch) - AscW("٠"c) + AscW("0"c))
        End If
        Return ch
    End Function
End Module
