# تجهيز المشروع والبناء النهائي — Aether Rift MOBA 1.3.0

## ما تغير في 1.3.0

هذه الدفعة تحوّل الحزمة المصدرية السابقة إلى هيكل مشروع Unity قابل للفتح مباشرة:

- `ProjectSettings/ProjectVersion.txt` يثبت المحرك على Unity 6000.3 LTS.
- `Packages/manifest.json` يثبت URP 17.3.0 وInput System 1.20.2 وuGUI 2.0.0، وهي إصدارات تتوافق مع خط Unity 6000.3.
- أضيف مسار تجهيز شامل ينشئ بيانات الأبطال ومشهد المباراة، ويضيف المشهد إلى Build Settings، ويضبط تعريف Android والاتجاه الأفقي.
- أضيفت أداة بناء APK عبر واجهة Unity أو سطر الأوامر، وتتحقق من وجود Android Build Support قبل البدء.
- أضيفت ملفات تشغيل بناء مساعدة لـWindows وmacOS/Linux.
- يظل المشروع Offline 5v5 ولا يحتوي على خدمات شبكة أو تسجيل دخول.

## فتح المشروع

1. ثبّت Unity Hub وUnity 6.3 LTS (6000.3) مع Android Build Support، ويتضمن ذلك Android SDK & NDK Tools وOpenJDK.
2. فك ضغط الحزمة إلى مجلد ثابت على الكمبيوتر.
3. في Unity Hub اختر Add > Add project from disk ثم اختر مجلد المشروع الرئيسي الذي يحتوي على `Assets` و`Packages` و`ProjectSettings`.
4. افتحه باستخدام Unity 6000.3 LTS وانتظر انتهاء تنزيل الحزم واستيراد ملفات C#.
5. من القائمة `Aether Rift` اختر `00 - PREPARE COMPLETE PROJECT`. هذه العملية تنشئ بيانات الأبطال ومشهد المباراة وتضبط إعدادات البناء.
6. بعد اكتمال التجهيز يمكنك تشغيل المشهد `Assets/AetherRift/Scenes/Aether_Rift_Playable_Match.unity` داخل Unity.

## تجهيز URP

أداة التجهيز تبحث عن URP Asset موجود. إذا لم تجده، تحاول إنشاء `URP Asset (with Universal Renderer)` من قائمة Unity الرسمية، ثم تعيينه إلى Graphics وQuality Settings. إذا لم تنجح خطوة القائمة تلقائيًا، أنشئه يدويًا من:

`Assets > Create > Rendering > URP Asset (with Universal Renderer)`

ثم عيّنه في `Edit > Project Settings > Graphics`، واضبط Quality overrides عند الحاجة. هذه هي طريقة إعداد URP الموثقة من Unity.

## بناء APK

### من داخل Unity

بعد تثبيت Android Build Support وتشغيل تجهيز المشروع، اختر:

`Aether Rift > 06 - BUILD ANDROID APK`

الناتج المتوقع عند نجاح البناء:

`Build/Android/AetherRift-MOBA.apk`

ويكتب ملخص البناء في `Build/Android/BuildReport.txt`.

### من Windows

افتح Terminal في مجلد المشروع وشغّل `build_android_windows.bat`. إذا كان Unity Editor مثبتًا في مسار غير الافتراضي، عيّن متغير البيئة `UNITY_EDITOR_PATH` إلى المسار الكامل لملف `Unity.exe`.

### من macOS/Linux

اجعل `build_android_unix.sh` قابلًا للتنفيذ ثم شغّله. يمكن تعيين `UNITY_EDITOR_PATH` إلى مسار Unity التنفيذي.

## ما الذي يجب أن يكون مثبتًا خارجيًا؟

- Unity Editor 6000.3 LTS.
- Unity Android Build Support.
- Android SDK & NDK Tools وOpenJDK اللذان يوصي بهما Unity Hub.
- ترخيص/تفعيل Unity صالح على جهاز البناء.

لا تحتوي هذه الحزمة على Unity Editor أو SDK/NDK أو ملفات ترخيص. لا تضع كلمات مرور أو ملفات ترخيص خاصة في الحزمة أو مستودع عام.

## حدود التسليم الصريحة

النسخة 1.3.0 هي مشروع Unity منظم مع مصدر اللعبة، بيانات الإنشاء، وأداة بناء Android؛ لكنها ليست ملف APK. في بيئة الإنشاء الحالية لا يوجد Unity Editor ولا Android SDK/NDK، لذلك تعذر إجراء C# Compile أو Play Mode أو إخراج APK. يجب اعتماد أول Build من Unity على جهاز لديه وحدات Android مثبتة.

كذلك لا تزال مجسمات الأبطال البدائية هي بدائل مؤقتة إلى أن تضاف أصول FBX مرخصة فعلية. يوجد خط استيراد Humanoid وموضع إسقاط في `Assets/AetherRift/Characters/Incoming`، ولا ندّعي وجود عشرة نماذج نهائية عالية التفاصيل في الأرشيف الحالي.
