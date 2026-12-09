# Aether Rift MOBA

مشروع لعبة MOBA للأندرويد، أوفلاين فردي 5 ضد 5: اللاعب مع أربعة حلفاء AI ضد خمسة خصوم AI.

## الحالة الحالية

- حزمة المصدر AetherRift_Complete_Unity_Project_v1.3.3_sourceonly.zip موجودة في جذر المستودع.
- أُضيف Workflow باسم **Prepare Unity Cloud Build Source** لاستخراج مشروع Unity من الحزمة، وإضافة دالة تجهيز المشهد قبل التصدير السحابي.
- لم يتم تشغيل Unity Editor أو إكمال بناء APK بعد.
- الفحوصات الساكنة لا تُثبت وحدها أن المشروع يترجم داخل Unity أو يعمل على الهاتف.

## الأنظمة الموجودة في المصدر البرمجي 1.3.3

- عشرة تعريفات أبطال، وأربع قدرات نشطة وقدرة سلبية لكل بطل.
- مباراة أوفلاين 5v5 وست درجات صعوبة للذكاء الاصطناعي.
- ثلاثة مسارات وأبراج وقواعد وموجات وحدات وزعيم غابة.
- تقدم ومهارات ومتجر ومواهب وواجهة لمس وخريطة مصغرة.
- ساحة 3D إجرائية ومجسمات أبطال بديلة، وجسر Animator ومسار استيراد Humanoid FBX.

## المطلوب للنسخة الفنية النهائية

نماذج 3D نهائية عالية التفاصيل، مقاطع أنيميشن أصلية لكل بطل، بيئة نهائية، خامات وإضاءة ومؤثرات مكتملة، وتعريب RTL كامل ما زالت مطلوبة. الحزمة الحالية لا تحتوي FBX أو ANIM أو خامات أو أصوات نهائية؛ المجسمات الحالية بدائل 3D وليست نماذج إنتاج نهائية.

## المسار الأساسي لبناء APK من دون كمبيوتر محلي

1. افتح تبويب **Actions** في GitHub.
2. اختر **Prepare Unity Cloud Build Source** ثم **Run workflow** على الفرع main.
3. بعد نجاحه، سيظهر مجلد المشروع داخل aether_release_133/AetherRift_Complete_Unity_Project_v1.3.3.
4. افتح Unity Dashboard > Development > Build Automation، واربط المستودع العام، ثم أنشئ هدف Android كما في Docs/UNITY_BUILD_AUTOMATION_MOBILE_AR.md.
5. استخدم إعداد Debug للتجربة، ولا تضف وسيلة دفع أو بيانات بطاقة. راقب الحصة المجانية قبل بدء أي بناء.

## بديل GitHub Actions

يوجد Workflow اختياري باسم **Android APK Build** باستخدام GameCI، لكنه يحتاج ملف ترخيص Unity UNITY_LICENSE مُنشأ مسبقًا، بالإضافة إلى UNITY_EMAIL وUNITY_PASSWORD في GitHub Secrets. هذا ليس المسار المفضل عندما يكون العمل من الهاتف فقط.

## التوثيق

- Docs/UNITY_BUILD_AUTOMATION_MOBILE_AR.md: بناء سحابي من الهاتف.
- Docs/GITHUB_ACTIONS_BUILD_AR.md: مسار GameCI البديل.
- Docs/QUALITY_AND_ART_ACCEPTANCE_AR.md: شروط الجرافيك والحركة والجودة.
- Docs/LOCAL_STATIC_VALIDATION_AR.md: نتائج الفحوصات الساكنة وحدودها.
- Docs/BUILD_READINESS_REPORT_AR.md: نتائج تدقيق الحزمة 1.3.3.

**لا يُعتبر APK جاهزًا إلا بعد ظهور ملف APK فعلي من خدمة البناء وتثبيته واختباره على Android.**
