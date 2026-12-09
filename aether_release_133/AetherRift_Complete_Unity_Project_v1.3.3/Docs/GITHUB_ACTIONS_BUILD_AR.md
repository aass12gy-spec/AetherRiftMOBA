# بناء Android عبر GitHub Actions

## ما يفعله المسار
- يفك حزمة المشروع المرفوعة إلى جذر المستودع.
- يشغّل فحوصات المصدر وقواعد اللعب الحتمية.
- يستخدم GameCI وUnity 6000.3 لإنشاء بيانات الأبطال والمشهد في Batch Mode، ثم يبني APK بنظام ARM64/IL2CPP.
- يرفع APK كـArtifact فقط عندما تنجح خطوة البناء.

## التجهيز المطلوب في المستودع
1. ارفع الملف `AetherRift_Complete_Unity_Project_v1.3.1.zip` إلى جذر المستودع.
2. جهّز Unity Personal license بالطريقة الرسمية في توثيق GameCI، ثم أضف محتوى ملف `.ulf` إلى GitHub Actions Secret اسمه `UNITY_LICENSE`. لا تضع بيانات الترخيص أو كلمات المرور داخل الكود أو في محادثة عامة.
3. من تبويب Actions شغّل `Android APK Build`.
4. بعد نجاح العملية افتح Artifact باسم `AetherRift-Android-APK` من نتيجة التشغيل.

## تحذيرات صريحة
- هذا المسار لا يصنع النماذج الفنية أو الحركات المفقودة؛ هو يبني ما هو موجود في المصدر فقط.
- نجاح فحوصات Python لا يعادل نجاح تجميع Unity أو اختبار Play Mode.
- لا تعتبر APK صالحًا للاعتماد قبل تثبيته واختباره فعليًا على Android.

## مراجع رسمية
- GameCI Activation: https://game.ci/docs/github/activation/
- GameCI Builder: https://game.ci/docs/github/builder/
- Unity Android dependencies: https://docs.unity.cn/6000.3/Documentation/Manual/android-install-dependencies.html
