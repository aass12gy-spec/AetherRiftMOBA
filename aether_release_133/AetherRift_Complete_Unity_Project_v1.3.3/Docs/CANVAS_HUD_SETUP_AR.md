# واجهة Canvas — دليل الإعداد

## الهدف

الإصدار 0.8.0 ينشئ واجهة المباراة تلقائيًا عند بدء المشهد. لا تحتاج إلى سحب الأزرار يدويًا داخل Scene، لكن يجب أن تكون حزم الواجهة والإدخال موجودة في مشروع Unity.

## إعداد المشروع

1. أنشئ مشروع `Universal 3D (URP)` باستخدام Unity 6.3 LTS.
2. افتح Window > Package Manager وتأكد من تثبيت `Unity UI (com.unity.ugui)`.
3. استخدم `Input System (com.unity.inputsystem)` للمشاريع الجديدة، ثم افتح Project Settings > Player > Other Settings > Active Input Handling واجعله `Input System Package (New)` أو `Both`.
4. انسخ مجلد `Assets/AetherRift` من هذه الحزمة إلى مجلد `Assets` في المشروع.
5. شغّل `Aether Rift > 03 - Create Original Hero Catalog`، ثم `Aether Rift > 04 - Build Offline 5v5 Match Scene`.
6. افتح `Assets/AetherRift/Scenes/Aether_Rift_Playable_Match.unity` واضغط Play.

## مكونات الواجهة

- `AetherCanvasHUD`: يبني Canvas ولوحات الحالة والمتجر والمواهب والإيقاف والخريطة المصغرة.
- `AetherSafeAreaFitter`: يكيّف مساحة HUD مع safe area الخاصة بالشاشة.
- `AetherVirtualJoystick`: يستقبل Pointer Down / Drag / Up من EventSystem ويقود حركة اللاعب.
- `InputSystemUIInputModule`: يربط أحداث اللمس والماوس بالـEventSystem عند تفعيل Input System.
- `StandaloneInputModule`: مسار Legacy بديل إذا لم يكن Input System مفعلاً.

## التخطيط والتكيف

CanvasScaler يستخدم `Scale With Screen Size` ودقة مرجعية 1920×1080. تم وضع أزرار الحركة على اليسار، وأزرار المهارات والهجوم على اليمين، مع الحالة والخريطة في أعلى الشاشة. يلزم فحص safe areas على الأجهزة التي تحتوي على كاميرا أمامية أو حواف مستديرة.

## اختبار يدوي بعد الاستيراد

- تحقق من ظهور Canvas وEventSystem أثناء Play.
- اسحب عصا الحركة وتأكد من تحرك اللاعب مع الكاميرا.
- اضغط أزرار المهارات وتأكد من تحديث cooldown والطاقة وظهور أثر القدرة.
- افتح المتجر، اشتر عنصرًا، تحقق من الذهب والخانة، ثم بِعه وتأكد من عكس الإحصائيات.
- اختر موهبة واحدة ثم تحقق من تعطيل الاختيارات الأخرى.
- افتح نافذة الإيقاف وبدل إعداد الرسومات ثم استأنف المباراة.
- افحص الخريطة المصغرة عند تحرك الأبطال والوحدات.
- كرر الاختبارات على هاتف Android فعليًا قبل اعتماد APK.


## الخط واللغة

يستخدم إصدار 0.8.0 الخط المدمج `LegacyRuntime.ttf` مع Unity UI Text لتفادي المرجع القديم `Arial.ttf`. نصوص واجهة المباراة بالإنجليزية مؤقتًا. دعم العربية يحتاج Font Asset يدعم الحروف العربية وتشكيل/RTL مناسب؛ لا ينبغي الاعتماد على خط النظام وحده لعرض العربية بشكل صحيح.
