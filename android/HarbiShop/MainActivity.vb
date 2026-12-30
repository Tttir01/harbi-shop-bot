Imports System
Imports System.Collections.Generic
Imports System.Threading.Tasks
Imports Android.App
Imports Android.Content
Imports Android.Database
Imports Android.OS
Imports Android.Provider
Imports Android.Text.Method
Imports Android.Views
Imports Android.Views.InputMethods
Imports Android.Widget

''' <summary>
''' صفحه اصلی برنامه اندروید کافی‌نت و لوازم‌التحریر حربی.
''' منوی چهارگانه ربات تلگرام، جست‌وجوی کالا در فایل اکسل و بررسی قیمت آنلاین
''' همه درون خود برنامه انجام می‌شود و به سرور یا ربات نیازی نیست.
''' </summary>
<Activity(Label := "@string/app_title", MainLauncher := True, Icon := "@mipmap/icon",
          Theme := "@style/AppTheme",
          ConfigurationChanges := (ConfigChanges.Orientation Or ConfigChanges.ScreenSize Or ConfigChanges.KeyboardHidden))>
Public Class MainActivity
    Inherits Activity

    Private Const ExcelRequestCode As Integer = 1001

    Private catalog As New List(Of Product)()
    Private catalogSource As String = Nothing

    Private scrollRoot As ScrollView
    Private inputProduct As EditText
    Private txtOutput As TextView
    Private txtCatalogStatus As TextView

    Protected Overrides Sub OnCreate(savedInstanceState As Bundle)
        MyBase.OnCreate(savedInstanceState)
        SetContentView(Resource.Layout.Main)

        scrollRoot = FindViewById(Of ScrollView)(Resource.Id.scrollRoot)
        inputProduct = FindViewById(Of EditText)(Resource.Id.inputProduct)
        txtOutput = FindViewById(Of TextView)(Resource.Id.txtOutput)
        txtCatalogStatus = FindViewById(Of TextView)(Resource.Id.txtCatalogStatus)

        txtOutput.MovementMethod = LinkMovementMethod.Instance

        AddHandler FindViewById(Of Button)(Resource.Id.btnAbout).Click, AddressOf OnAboutClick
        AddHandler FindViewById(Of Button)(Resource.Id.btnServices).Click, AddressOf OnServicesClick
        AddHandler FindViewById(Of Button)(Resource.Id.btnStationery).Click, AddressOf OnStationeryClick
        AddHandler FindViewById(Of Button)(Resource.Id.btnContact).Click, AddressOf OnContactClick
        AddHandler FindViewById(Of Button)(Resource.Id.btnSearch).Click, AddressOf OnSearchClick
        AddHandler FindViewById(Of Button)(Resource.Id.btnExcel).Click, AddressOf OnExcelClick
        AddHandler inputProduct.EditorAction, AddressOf OnEditorAction

        Dim snapshot = CatalogStore.Load(Me)
        catalog = snapshot.Products
        catalogSource = snapshot.SourceName

        RefreshCatalogStatus()
        ShowContent(Texts.Welcome)
    End Sub

    ' ---------- منوی اصلی ----------

    Private Sub OnAboutClick(sender As Object, e As EventArgs)
        ShowContent(Texts.About)
    End Sub

    Private Sub OnServicesClick(sender As Object, e As EventArgs)
        ShowContent(Texts.Services)
    End Sub

    Private Sub OnStationeryClick(sender As Object, e As EventArgs)
        Dim status As String
        If catalog.Count = 0 Then
            status = Texts.NoCatalog
        Else
            status = String.Format("تعداد کالاهای بارگذاری‌شده: {0}", catalog.Count) & vbCrLf & "نام کالا را جست‌وجو کنید."
        End If
        ShowContent(Texts.Stationery & vbCrLf & vbCrLf & status)
    End Sub

    Private Sub OnContactClick(sender As Object, e As EventArgs)
        ShowContent(Texts.Contact)
    End Sub

    ' ---------- جست‌وجوی کالا ----------

    Private Sub OnEditorAction(sender As Object, e As TextView.EditorActionEventArgs)
        If e.ActionId = ImeAction.Search OrElse e.ActionId = ImeAction.Done Then
            e.Handled = True
            StartSearch()
        End If
    End Sub

    Private Sub OnSearchClick(sender As Object, e As EventArgs)
        StartSearch()
    End Sub

    Private Sub StartSearch()
        Dim query = If(inputProduct.Text, String.Empty).Trim()
        HideKeyboard()

        If query.Length = 0 Then
            ShowContent(Texts.AskName)
            Return
        End If

        Dim answer = ProductSearch.Find(catalog, query)
        If answer.MatchedProduct Is Nothing Then
            ShowContent(answer.Text)
            Return
        End If

        Dim baseText = answer.Text
        Dim productName = answer.MatchedProduct.Name
        ShowContent(baseText & vbCrLf & vbCrLf & Texts.SearchingOnline)

        Task.Run(New Action(Sub()
                                Dim section As String
                                Try
                                    section = PriceSearch.OnlineSection(productName)
                                Catch ex As Exception
                                    section = vbCrLf & "جست‌وجوی خودکار وب در دسترس نبود؛ قیمت آنلاین نامشخص است."
                                End Try
                                RunOnUiThread(New Action(Sub() ShowContent(baseText & section) End Sub))
                            End Sub))
    End Sub

    ' ---------- بارگذاری فایل اکسل ----------

    Private Sub OnExcelClick(sender As Object, e As EventArgs)
        Try
            Dim intent As New Intent(Intent.ActionGetContent)
            intent.SetType("*/*")
            intent.AddCategory(Intent.CategoryOpenable)
            StartActivityForResult(intent, ExcelRequestCode)
        Catch ex As Exception
            ShowContent("انتخاب فایل ممکن نشد: " & ex.Message)
        End Try
    End Sub

    Protected Overrides Sub OnActivityResult(requestCode As Integer, resultCode As Result, data As Intent)
        MyBase.OnActivityResult(requestCode, resultCode, data)

        If requestCode <> ExcelRequestCode OrElse resultCode <> Result.Ok Then Return
        If data Is Nothing OrElse data.Data Is Nothing Then Return

        Dim uri = data.Data
        ShowContent(Texts.Importing)

        Task.Run(New Action(Sub() ImportWorkbook(uri) End Sub))
    End Sub

    Private Sub ImportWorkbook(uri As Android.Net.Uri)
        Dim displayName = QueryDisplayName(uri)
        Try
            Dim products As List(Of Product)
            Using stream = ContentResolver.OpenInputStream(uri)
                If stream Is Nothing Then Throw New InvalidOperationException("فایل قابل خواندن نیست.")
                products = XlsxParser.Parse(stream)
            End Using

            CatalogStore.Save(Me, products, displayName)

            RunOnUiThread(New Action(Sub()
                                         catalog = products
                                         catalogSource = displayName
                                         RefreshCatalogStatus()
                                         ShowContent(String.Format(Texts.ImportSuccess, displayName, products.Count))
                                     End Sub))
        Catch ex As Exception
            Dim message = If(String.IsNullOrEmpty(ex.Message), "خطای نامشخص", ex.Message)
            RunOnUiThread(New Action(Sub()
                                         ShowContent(String.Format(Texts.ImportFailed, message) & vbCrLf &
                                                     "لطفاً فایل .xlsx سالم و دارای ستون «نام» را انتخاب کنید.")
                                     End Sub))
        End Try
    End Sub

    Private Function QueryDisplayName(uri As Android.Net.Uri) As String
        Try
            Using cursor As ICursor = ContentResolver.Query(uri, Nothing, Nothing, Nothing, Nothing)
                If cursor IsNot Nothing AndAlso cursor.MoveToFirst() Then
                    Dim index = cursor.GetColumnIndex(OpenableColumns.DisplayName)
                    If index >= 0 AndAlso Not cursor.IsNull(index) Then
                        Return cursor.GetString(index)
                    End If
                End If
            End Using
        Catch ex As Exception
            ' نام فایل الزامی نیست؛ در صورت خطا نام پیش‌فرض استفاده می‌شود.
        End Try
        Return "فایل اکسل"
    End Function

    ' ---------- کمکی‌ها ----------

    Private Sub RefreshCatalogStatus()
        If catalog Is Nothing OrElse catalog.Count = 0 Then
            txtCatalogStatus.Text = GetString(Resource.String.catalog_empty)
            Return
        End If
        Dim sourceName As String
        If String.IsNullOrEmpty(catalogSource) Then
            sourceName = "اکسل"
        Else
            sourceName = catalogSource
        End If
        txtCatalogStatus.Text = String.Format("فهرست کالاها: {0} ({1} کالا)", sourceName, catalog.Count)
    End Sub

    Private Sub ShowContent(text As String)
        If IsFinishing Then Return
        txtOutput.Text = text
        txtOutput.Visibility = ViewStates.Visible
        scrollRoot.Post(New Action(Sub() scrollRoot.SmoothScrollTo(0, Math.Max(txtOutput.Top - 24, 0)) End Sub))
    End Sub

    Private Sub HideKeyboard()
        Try
            Dim manager = TryCast(GetSystemService("input_method"), InputMethodManager)
            If manager IsNot Nothing AndAlso CurrentFocus IsNot Nothing Then
                manager.HideSoftInputFromWindow(CurrentFocus.WindowToken, 0)
            End If
        Catch ex As Exception
            ' نادیده گرفته می‌شود؛ بستن کیبورد اجباری نیست.
        End Try
    End Sub
End Class
