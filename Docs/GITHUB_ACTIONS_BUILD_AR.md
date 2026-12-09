# بناء Android عبر GitHub Actions

## الحالة الحالية
ملفات إعداد البناء موجودة في المستودع، لكن يجب رفع حزمة Unity المصدرية المسماة `AetherRift_Complete_Unity_Project_v1.3.3_sourceonly.zip` إلى جذر المستودع قبل تشغيل البناء.

## أسرار Unity المطلوبة
أنشئ الأسرار التالية من Settings → Secrets and variables → Actions:

- `UNITY_LICENSE`: محتوى ملف ترخيص Unity بصيغة ULF.
- `UNITY_EMAIL`: البريد المرتبط بحساب Unity.
- `UNITY_PASSWORD`: كلمة مرور حساب Unity.

لا تكتب القيم في الكود أو Issues أو المحادثة.

## بناء APK
1. ارفع حزمة المصدر الصغيرة 1.3.3 إلى جذر المستودع.
2. أضف الأسرار الثلاثة.
3. افتح Actions ثم شغّل `Android APK Build`.
4. بعد نجاح Unity Build يظهر Artifact باسم `AetherRift-Android-APK`.

## ما يفعله Workflow
- يفك ضغط حزمة المصدر الصغيرة Unity 1.3.3.
- يشغّل الفحوصات البنيوية والمحاكاة الحتمية.
- يشغّل Unity 6000.3 عبر GameCI باستخدام نقطة الدخول `AetherRiftEditor.AetherRiftBuildPipeline.BuildAndroidApkBatch`.
- يبني Android APK بمعمارية ARM64 وIL2CPP ويتأكد من وجود الملف قبل رفعه.

## حدود مهمة
الفحوصات الساكنة لا تعادل C# compilation أو Unity Play Mode. كما أن المصدر الحالي لا يتضمن نماذج 3D نهائية ولا مقاطع حركة أصلية. يجب تثبيت APK واختباره على هاتف Android قبل اعتباره إصدارًا جاهزًا.

## متطلبات Android
Unity يتطلب Android Build Support وAndroid SDK وNDK وOpenJDK لبناء تطبيق Android.

## مراجع رسمية
- GameCI Activation: https://game.ci/docs/github/activation/
- GameCI Builder: https://game.ci/docs/github/builder/
- Unity Android dependencies: https://docs.unity.cn/6000.3/Documentation/Manual/android-install-dependencies.html
