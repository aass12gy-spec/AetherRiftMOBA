# Aether Rift MOBA — Unity Source Project 1.3.3

مشروع MOBA خيالي أوفلاين 5 ضد 5 للأندرويد. هذه **حزمة مصدر Unity** وليست APK جاهزًا.

## الموجود في المصدر
- 10 تعريفات أبطال، 40 قدرة نشطة و10 قدرات سلبية.
- لاعب مع أربعة حلفاء AI ضد خمسة خصوم AI، وست درجات صعوبة.
- ثلاثة مسارات، أبراج وقواعد وموجات وحدات وزعيم غابة.
- متجر ومواهب وتقدم ومهارات وواجهة لمس Canvas وكاميرا MOBA.
- مولّد ساحة 3D إجرائي ومجسمات أبطال بديلة من أشكال Unity الأساسية.
- جسر Animator ومسار FBX Humanoid لإنشاء Prefabs وAnimator Controllers عند استيراد نماذج ومقاطع حركة فعلية.
- نقطة تجهيز للمشهد وبيانات الأبطال في Batch Mode ونقطة بناء Android ARM64/IL2CPP.


## خطوات الفتح والبناء يدويًا
1. افتح مجلد المشروع في Unity Hub باستخدام Unity `6000.3.0f1`.
2. شغّل `Aether Rift > 00 - PREPARE COMPLETE PROJECT` لتوليد كتالوج الأبطال ومشهد المباراة.
3. بعد تثبيت Android Build Support وSDK/NDK وOpenJDK، شغّل `Aether Rift > 06 - BUILD ANDROID APK`.
4. ملف APK لا يوجد داخل هذه الحزمة قبل نجاح Unity Build؛ الحزمة الحالية ليست APK.

## حالة الجودة الفنية
الساحة الحالية Blockout إجرائي، والأبطال مجسمات بديلة وليست نماذج إنتاج عالية التفاصيل. لا توجد ملفات FBX أو OBJ أو BLEND أو ANIM أو Animator Controllers أو Materials أو Textures أو Audio نهائية في الحزمة. وجود جسر Animator لا يعني وجود مقاطع حركة جاهزة؛ يجب توفير أصول مرخصة وإدخالها في `Assets/AetherRift/Characters/Incoming`.

## فحوصات المصدر
تم تنفيذ فحوصات بنية المصدر وقواعد اللعب المحددة تحت `Tools/`. نجحت بعد إصلاح أسماء دوال قديمة في الفاحص. هذه الفحوصات لا تعادل C# compilation أو Unity Play Mode. التفاصيل في `Docs/BUILD_READINESS_REPORT_AR.md`.

## بناء APK
يحتاج البناء إلى Unity `6000.3.0f1` مع Android Build Support وAndroid SDK/NDK وOpenJDK وترخيص Unity صالح. يمكن استخدام `AetherRiftEditor.AetherRiftBuildPipeline.BuildAndroidApkBatch` عبر GameCI بعد تجهيز المستودع وأسرار Unity في GitHub Actions. لا يحتوي هذا الأرشيف على APK.

راجع `Docs/QUALITY_AND_ART_ACCEPTANCE_AR.md` لمتطلبات الجرافيك والأنيميشن النهائية و`Docs/GITHUB_ACTIONS_BUILD_AR.md` لإعداد CI.
