# بناء Android عبر GitHub Actions

## المطلوب
1. ارفع الملف `AetherRift_Complete_Unity_Project_v1.3.1.zip` إلى جذر المستودع.
2. جهّز Unity Personal license بالطريقة الرسمية في GameCI، ثم أضف محتوى ملف `.ulf` إلى GitHub Actions Secret اسمه `UNITY_LICENSE`. لا تضع الترخيص أو كلمة المرور في الكود أو في محادثة عامة.
3. من تبويب Actions شغّل `Android APK Build`.
4. بعد نجاح Unity Build نزّل Artifact باسم `AetherRift-Android-APK`.

## ما الذي يفعله Workflow
- يفك ضغط حزمة Unity.
- يشغّل فحوصات Python البنيوية واختبارات قواعد اللعب الحتمية.
- يستخدم GameCI وUnity 6000.3 لإنشاء بيانات الأبطال والمشهد في Batch Mode ثم بناء APK ARM64/IL2CPP.
- يرفع APK كـArtifact عند نجاح البناء فقط.

## تنبيهات
- هذا المسار لا ينشئ النماذج الفنية أو الحركات المفقودة.
- فحوصات Python لا تعادل C# compilation أو Unity Play Mode.
- يجب تثبيت APK واختباره على Android قبل اعتباره صالحًا للاعتماد.

## مراجع
- https://game.ci/docs/github/activation/
- https://game.ci/docs/github/builder/
- https://docs.unity.cn/6000.3/Documentation/Manual/android-install-dependencies.html
