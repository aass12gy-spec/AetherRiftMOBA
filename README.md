# Aether Rift MOBA

مشروع لعبة MOBA للأندرويد، أوفلاين فردي 5 ضد 5: اللاعب مع أربعة حلفاء AI ضد خمسة خصوم AI.

## الحالة الحالية

- حزمة المصدر AetherRift_Complete_Unity_Project_v1.3.3_sourceonly.zip موجودة في جذر المستودع.
- تم تشغيل **Prepare Unity Cloud Build Source** تلقائيًا بنجاح في 9 ديسمبر 2026.
- تم فك الحزمة وتسجيل مجلد مشروع Unity في الفرع main:
  aether_release_133/AetherRift_Complete_Unity_Project_v1.3.3
- أضيفت دالة Unity Build Automation Pre-export لتوليد مشهد المباراة وضبط إعدادات Android قبل التصدير السحابي.
- لم يتم بعد تشغيل Unity Editor فعليًا أو إنتاج APK. نجاح Workflow التجهيز لا يساوي نجاح بناء اللعبة.

## الأنظمة الموجودة في المصدر البرمجي 1.3.3

- عشرة تعريفات أبطال، وأربع قدرات نشطة وقدرة سلبية لكل بطل.
- مباراة أوفلاين 5v5 وست درجات صعوبة للذكاء الاصطناعي.
- ثلاثة مسارات وأبراج وقواعد وموجات وحدات وزعيم غابة.
- تقدم ومهارات ومتجر ومواهب وواجهة لمس وخريطة مصغرة.
- ساحة 3D إجرائية ومجسمات أبطال بديلة، وجسر Animator ومسار استيراد Humanoid FBX.

## المطلوب للنسخة الفنية النهائية

نماذج 3D نهائية عالية التفاصيل، مقاطع أنيميشن أصلية لكل بطل، بيئة نهائية، خامات وإضاءة ومؤثرات مكتملة، وتعريب RTL كامل ما زالت مطلوبة. الحزمة الحالية لا تحتوي FBX أو ANIM أو خامات أو أصوات نهائية؛ المجسمات الحالية بدائل 3D وليست نماذج إنتاج نهائية.

## الخطوة المتبقية لبناء APK من الهاتف

1. افتح Unity Dashboard: https://cloud.unity.com/
2. من Development افتح Build Automation > Configurations.
3. أنشئ هدف Android واربط المستودع العام aass12gy-spec/AetherRiftMOBA.
4. استخدم مسار المشروع:
   aether_release_133/AetherRift_Complete_Unity_Project_v1.3.3
5. اضبط Unity 6000.3.0f1 وWindows 11 24H2 وAndroid SDK 36، ثم Pre-Export Method:
   AetherRiftCloudBuildHooks.PreExport
6. استخدم Debug keystore للاختبار، واترك بناء AAB مغلقًا للحصول على APK.

راجع Docs/UNITY_BUILD_AUTOMATION_MOBILE_AR.md للشرح الكامل. راقب الحصة المجانية ولا تضف بطاقة دفع أو تشترك في خطة مدفوعة من أجل الاختبار.

## بديل GitHub Actions

يوجد Workflow اختياري باسم **Optional GameCI Android APK Build**، لكنه يحتاج ملف ترخيص Unity ULF مُنشأ مسبقًا عبر Unity Hub، بالإضافة إلى UNITY_EMAIL وUNITY_PASSWORD في GitHub Secrets. هذا ليس المسار المفضل عندما يكون العمل من الهاتف فقط.

## التوثيق

- Docs/UNITY_BUILD_AUTOMATION_MOBILE_AR.md: بناء سحابي من الهاتف.
- Docs/GITHUB_ACTIONS_BUILD_AR.md: مسار GameCI البديل.
- Docs/QUALITY_AND_ART_ACCEPTANCE_AR.md: شروط الجرافيك والحركة والجودة.
- Docs/LOCAL_STATIC_VALIDATION_AR.md: نتائج الفحوصات الساكنة وحدودها.
- Docs/BUILD_READINESS_REPORT_AR.md: نتائج تدقيق الحزمة 1.3.3.

**لا يُعتبر APK جاهزًا إلا بعد ظهور ملف APK فعلي من خدمة البناء وتثبيته واختباره على Android.**
