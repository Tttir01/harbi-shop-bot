''' <summary>
''' متن‌های فارسی برنامه؛ همان متن‌های ربات تلگرام حربی.
''' </summary>
Public NotInheritable Class Texts
    Private Sub New()
    End Sub

    Public Const Welcome As String =
        "سلام و خوش آمدید 🌷" & vbCrLf &
        "به برنامه کافی‌نت و لوازم‌التحریر حربی خوش آمدید." & vbCrLf &
        "از گزینه‌های بالا یکی را انتخاب کنید یا نام کالا را جست‌وجو کنید."

    Public Const About As String =
        "🌟 کافی‌نت و لوازم‌التحریر حربی" & vbCrLf & vbCrLf &
        "💻 خدمات کافی‌نت: تایپ، پرینت، کپی، اسکن و خدمات اینترنتی." & vbCrLf &
        "✏️ لوازم‌التحریر: انواع دفتر، خودکار، مداد و نوشت‌افزار دانش‌آموزی و اداری." & vbCrLf & vbCrLf &
        "❤️ رضایت شما، افتخار ماست."

    Public Const Services As String =
        "💻 خدمات کافی‌نت حربی" & vbCrLf & vbCrLf &
        "• تایپ و آماده‌سازی فایل" & vbCrLf &
        "• پرینت و چاپ مدارک" & vbCrLf &
        "• کپی و اسکن" & vbCrLf &
        "• راهنمایی برای خدمات اینترنتی و ثبت‌نام‌های آنلاین" & vbCrLf & vbCrLf &
        "برای هماهنگی درباره خدمت موردنظر، با ما تماس بگیرید."

    Public Const Stationery As String =
        "✏️ لوازم‌التحریر حربی" & vbCrLf & vbCrLf &
        "نام کالای موردنظر را در کادر جست‌وجو بنویسید تا در فهرست اکسل بارگذاری‌شده جست‌وجو شود." & vbCrLf &
        "برای بارگذاری فهرست کالاها، دکمه «بارگذاری فایل اکسل کالاها» را بزنید و فایل .xlsx را انتخاب کنید." & vbCrLf &
        "قیمت یا موجودی خالی حدس زده نمی‌شود."

    Public Const Contact As String =
        "📞 تماس با کافی‌نت و لوازم‌التحریر حربی" & vbCrLf & vbCrLf &
        "برای ثبت سفارش، استعلام قیمت یا هماهنگی خدمات، با ما تماس بگیرید یا در فروشگاه حاضر شوید." & vbCrLf &
        "ساعت کاری: روزهای شنبه تا پنجشنبه."

    Public Const AskName As String = "نام کالا را در کادر جست‌وجو بنویسید."

    Public Const NoCatalog As String =
        "هنوز فایل اکسل کالاها بارگذاری نشده است." & vbCrLf &
        "دکمه «بارگذاری فایل اکسل کالاها» را بزنید و فایل .xlsx را انتخاب کنید؛ سپس نام کالا را جست‌وجو کنید."

    Public Const NotFound As String =
        "کالای «{0}» در فایل اکسل پیدا نشد. نام کالا را دقیق‌تر بنویسید یا فایل به‌روز را بارگذاری کنید."

    Public Const Multiple As String = "چند کالا با این عبارت پیدا شد. نام دقیق‌تر را بنویسید:"

    Public Const NotRecorded As String = "ثبت نشده"

    Public Const Importing As String = "در حال خواندن فایل اکسل ..."

    Public Const ImportSuccess As String =
        "✅ فایل «{0}» خوانده شد." & vbCrLf &
        "تعداد کالاهای شناسایی‌شده: {1}" & vbCrLf & vbCrLf &
        "حالا نام کالا را جست‌وجو کنید تا قیمت و موجودی ثبت‌شده در اکسل نمایش داده شود. مقادیر خالی حدس زده نمی‌شود."

    Public Const ImportFailed As String = "خواندن فایل ناموفق بود: {0}"

    Public Const SearchingOnline As String = "در حال بررسی قیمت آنلاین از فروشگاه‌های ایرانی ..."
End Class
