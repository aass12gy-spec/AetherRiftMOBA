# بناء Android عبر GitHub Actions

## الحالة الحالية
ملفات إعداد البناء موجودة في المستودع، لكن حزمة Unity باسم `AetherRift_Complete_Unity_Project_v1.3.2.zip` لم تُرفع بعد. لن يبدأ بناء Unity قبل وجودها في جذر المستودع.

## أسرار Unity المطلوبة
أنشئ الأسرار التالية من:
`Settings → Secrets and variables → Actions`

- `UNITY_LICENSE`: محتوى ملف ترخيص Unity بصيغة ULF.
- `UNITY_EMAIL`: البريد المستخدم لحساب Unity.
- `UNITY_PASSWORD`: كلمة مرور حساب Unity.

لا تكتب القيم في الكود أو في Issues أو في المحادثة. لا تشاركها مع أي شخص.

## الحصول على ملف ULF
لـ Unity Personal، يمكنك إنشاء ملف الترخيص من Unity Hub ضمن Preferences ثم Licenses. كما أضفت Workflow باسم `Unity Personal License Activation` لطلب ملف التنشيط اليدوي كـArtifact عند الحاجة؛ بعد تنزيل ملف ALF، استخدم بوابة ترخيص Unity لتحويله إلى ULF. اتبع تعليمات GameCI الرسمية المرتبطة أدناه.

## بناء APK
1. أضف حزمة المصدر إلى جذر المستودع بالاسم المذكور أعلاه.
2. أضف الأسرار الثلاثة.
3. افتح تبويب Actions واختر `Android APK Build)، ثم اضغط Run workflow.
4. انتظر انتهاء Unity build؛ عند النجاح يظهر Artifact باسم `AetherRift-Android-APK`.

## ما الذي يتحقق منه Workflow؟
- يفك ضغط مشروع Unity 6.3.
- يشغّل اختبارات Python للبنية وقواعد اللعب والمحاكاة.
- يشغّل Unity عبر GameCI باستخدام نقطة الدخول `AetherRiftEditor.AetherRiftBuildPipeline.BuildAndroidApkBatch`.
- يطلب Android APK بدل AAB، ويتأكد أن الملف موجود وغير فارغ قبل رفعه كـArtifact.

## حدود مهمة
الفحوصات الساكنة لا تعادل تجميع C# داخل Unity أو Play Mode. كما أن مسار البناء لا ينشئ نماذج 3D نهائية ولا مقاطع حركة أصلية مفقودة. يجب تثبيت الناتج على هاتف Android وإجراء اختبار أداء وحرارة وذاكرة ولمس قبل اعتباره إصدارًا جاهزًا.

## مراجع رسمية
- GameCI activation: https://game.ci/docs/github/activation/
- GameCI builder: https://game.ci/docs/github/builder/
- Unity Android dependencies: https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/sdksetup/install-dependencies
