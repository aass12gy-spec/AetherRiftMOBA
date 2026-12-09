# بناء Aether Rift MOBA من الموبايل عبر Unity Build Automation

## لماذا هذا المسار؟

هذا المسار يستخدم خوادم Unity لبناء مشروع Unity من مستودع GitHub، لذلك لا يحتاج تثبيت Unity Editor أو Android SDK/NDK على هاتفك. Unity Build Automation يدعم Android ويتيح تحديد مجلد المشروع داخل المستودع.

## حالة المشروع قبل التشغيل

- المستودع: https://github.com/aass12gy-spec/AetherRiftMOBA
- الفرع: main
- أرشيف المصدر: AetherRift_Complete_Unity_Project_v1.3.3_sourceonly.zip في جذر المستودع.
- مجلد مشروع Unity بعد تشغيل Workflow التجهيز:
  aether_release_133/AetherRift_Complete_Unity_Project_v1.3.3
- إصدار Unity في ProjectVersion.txt: 6000.3.0f1 (Unity 6.3).
- أُضيفت دالة UBA Pre-export لإنشاء مشهد المباراة وتسجيله في Build Settings قبل التصدير.

## الجزء الأول: تجهيز المجلد في GitHub

1. افتح تبويب Actions في المستودع.
2. اختر Prepare Unity Cloud Build Source.
3. اختر Run workflow على الفرع main.
4. افتح تشغيل Workflow وتأكد أن كل الخطوات خضراء.
5. ارجع إلى Code وتأكد من ظهور مجلد aether_release_133.

هذه الخطوة تفك الحزمة وتضيف كود Pre-export إلى المشروع. لا تُنتج APK.

## الجزء الثاني: إعداد Unity Build Automation

1. افتح https://cloud.unity.com/ وسجّل الدخول إلى Unity ID.
2. اختر أو أنشئ مشروع Unity Cloud باسم Aether Rift MOBA.
3. من Development افتح Build Automation ثم Configurations.
4. أنشئ Build Configuration جديدًا لنظام Android.
5. في إعداد Source Control اختر Git، وأدخل رابط المستودع:
   https://github.com/aass12gy-spec/AetherRiftMOBA.git
6. المستودع عام. توضح وثائق Unity أن المستودعات العامة يمكن ربطها من دون إعداد Personal Access Token. لا تنشئ Token إلا إذا طلبت واجهة Unity ذلك صراحة.
7. اختر الفرع main.
8. في Project subfolder path أدخل:
   aether_release_133/AetherRift_Complete_Unity_Project_v1.3.3
9. فعّل Auto detect Unity version أو اختر 6000.3.0f1 إذا طُلب اختيار يدوي.
10. اختر Builder OS المتوافق مع Android: Windows 11 24H2. لا تختَر Linux لأن جدول دعم Unity الحالي لا يدرج Android على Linux builder.
11. في Android SDK version اختر أعلى إصدار يتيحه الهدف لهذا المحرر؛ الوثائق الحالية تعرض SDK 36 لإصدارات Unity 6000.3.0f1 إلى 6000.3.25f1.
12. اترك خيار Build app bundles (.aab) مغلقًا حتى يكون الناتج APK.
13. في Credentials اختر Auto-generated debug keystore للاختبار فقط. لا نحتاج مفتاح نشر Google Play في هذه المرحلة.
14. افتح Advanced Settings، وفي Script Hooks > Pre-Export Method أدخل:
    AetherRiftCloudBuildHooks.PreExport
15. اترك قائمة Scenes على إعداد Build Settings الافتراضي؛ دالة Pre-export تضيف مشهد المباراة إلى Build Settings قبل التصدير.
16. احفظ إعداد الهدف.

## الجزء الثالث: تشغيل البناء وتنزيل APK

1. افتح Build History أو هدف البناء الذي أنشأته.
2. اضغط Build لبدء بناء Android.
3. تابع سجل البناء. إذا فشل، احتفظ برسالة الخطأ أو صورة واضحة منها؛ لا تعتبر بدء العملية نجاحًا.
4. بعد ظهور Succeeded، نزّل ملف APK من Artifact الخاص بالبناء.
5. ثبّت النسخة على هاتف Android واختبر فتح اللعبة والتحكم ومباراة كاملة قبل اعتبارها جاهزة.

## الحصة المجانية والتكلفة

Unity تذكر حصة DevOps مجانية شهرية تتضمن 200 دقيقة Windows Micro و100 دقيقة Mac Standard و100 دقيقة Linux Micro، إضافة إلى حصة التخزين ونقل البيانات. Android يتطلب في قائمة الدعم الحالية Windows 11 24H2 أو macOS Sequoia/Tahoe؛ لذلك المسار المقترح هنا Windows Micro.

عند تجاوز حدود المجاني، قد يتوقف الوصول إلى الخدمة. **لا تضف بطاقة دفع ولا تشترك في خطة مدفوعة من أجل هذا الاختبار.** تحقق من Usage allowance وCost and usage داخل Unity Dashboard قبل تشغيل البناء.

## حدود النسخة الحالية

نجاح بناء APK لا يعني اكتمال جودة اللعبة. المصدر الحالي يحتوي على ساحة إجرائية ومجسمات 3D بديلة، ولا يحتوي بعد على نماذج أبطال FBX نهائية أو مقاطع Animator أصلية أو خامات وأصوات نهائية. هذه أعمال فنية لازمة قبل إصدار لعبة بمستوى إنتاجي. كما أن الفحوصات الساكنة السابقة لا تعادل تجميع Unity أو اختبار Play Mode.

## مراجع Unity الرسمية

- ربط مستودع Git: https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system
- إعداد هدف البناء ومجلد المشروع: https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview
- Pre-export methods: https://docs.unity.com/en-us/build-automation/advanced-build-configuration/run-custom-scripts-during-the-build-process
- أنظمة التشغيل المدعومة لكل منصة: https://docs.unity.com/en-us/build-automation/reference/supported-platforms-on-each-builder-os
- إصدارات Android SDK المتاحة: https://docs.unity.com/en-us/build-automation/reference/available-android-sdk-versions
- حدود الاستخدام المجاني: https://unity.com/products/pricing-updates
