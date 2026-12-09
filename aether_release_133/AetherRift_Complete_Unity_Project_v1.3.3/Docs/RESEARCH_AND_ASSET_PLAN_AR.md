# بحث تقني وخطة الأصول — Aether Rift MOBA

تاريخ مراجعة الروابط: 9 ديسمبر 2026.

## 1) قرار المحرك

الاختيار الحالي هو Unity 6.3 LTS مع Universal Render Pipeline (URP). Unity تصف إصدارات LTS بأنها مناسبة للمشروعات التي تحتاج إلى خط أساس مستقر ودعم طويل، وتذكر أن Unity 6.3 LTS مدعوم حتى ديسمبر 2027:

- https://unity.com/releases/unity-6/support
- https://unity.com/blog/unity-6-3-lts-is-now-available

URP هو الاختيار الصحيح لمشروع Android؛ لا نستخدم HDRP لأنه موجه لفئات أجهزة أعلى وليس خط أساس عملياً للموبايل.

## 2) استراتيجية الرسومات

الهدف الفني: شخصيات 3D ذات silhouette واضح، خامات PBR، تفاصيل وجه وملابس، حركات rigged، مؤثرات طاقة، وبيئة خيالية متعددة الطبقات.

يتم إبقاء ثلاث درجات جودة:

- Performance: تقليل مسافة الظلال ودقتها، مؤثرات أقل، هدف 30 FPS.
- High: ظلال متوسطة، LOD متوازن، هدف 45 FPS كبداية قابلة للقياس.
- Ultra: تفاصيل ومسافة ظلال أعلى، هدف 60 FPS عند سماح الجهاز.

هذه أهداف إعداد وليست نتائج Benchmark. لا نعتمد أي ادعاء أداء قبل القياس على جهاز فعلي.

إرشادات Unity الرسمية لخفض كلفة URP تتضمن تقليل/تعطيل الإضاءة الإضافية والظلال الناعمة، خفض دقة خرائط الظلال، تقليل HDR/SSA0 عند عدم الحاجة، وتفعيل SRP Batcher مع خامات متوافقة:

- https://docs.unity.cn/Manual/urp/configure-for-better-performance.html
- https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/introduction/configure-for-better-performance
- https://docs.unity.cn/Documentation/Manual/urp/universalrp-asset.html

## 3) مصادر أصول يمكن استخدامها بعد فحص كل حزمة

- ambientCG: خامات ومواد وبيئات منشورة تحت CC0 1.0 حسب صفحة الترخيص. https://docs.ambientcg.com/license/
- Kenney: صفحة الدعم توضح أن أصوله المنشورة على صفحات الأصول مرخصة كـCC0. https://kenney.nl/support
- Quaternius — Universal Base Characters: ست شخصيات أساس بملفات FBX/GLTF وHumanoid rig، مرخصة CC0، وبمتوسط يقارب 13 ألف مثلث للنموذج بحسب صفحة الحزمة. مناسبة كنقطة بداية للـrig والتجارب، وليست وحدها مستوى التفاصيل النهائي المطلوب. https://quaternius.com/packs/universalbasecharacters.html

حزمة الشخصيات تصلح لمرحلة اختبار الـrig والتوافق فقط، ولا تعني أن أي نموذج بطل عالي التفاصيل أصبح مضمناً في هذه الحزمة. حركات المشي والجري والمهارات النهائية يجب اعتمادها لكل بطل على حدة قبل إدخالها. قبل إدخال أي أصل نهائي نسجل رابط الأصل وصاحب العمل ونص الترخيص في ملف Credits.

## 4) خط إنتاج البطل النهائي

1. تصميم concept أصلي خاص باللعبة.
2. نمذجة 3D وUV ومواد PBR.
3. Rigging وSkin Weights.
4. أنيميشن idle / run / cast / hit / victory.
5. إعداد LODs وخامات مضغوطة ونسخ Android.
6. اختبار وضوح silhouette من كاميرا MOBA والمسافة البعيدة.

المجسمات الموجودة في معاينة المرحلة الأولى مجرد proxies هندسية لتثبيت المقياس والتكوين. لا تُقدم على أنها أبطال مكتملون.

## 5) قيود حالية يجب إغلاقها قبل APK

- بيئة العمل الحالية لا تحتوي على Unity Editor أو Android SDK/NDK أو Gradle؛ لذلك لم يتم تنفيذ Build أو اختبار تشغيل على جهاز.
- يلزم مشروع Unity URP مفتوح في Unity Hub لتوليد المشهد من قائمة Aether Rift.
- يلزم لاحقاً تفعيل Android Build Support في Unity Hub.
- بناء APK عبر GitHub Actions يتطلب مستودعاً مستقلاً وإعداد ترخيص Unity/بيانات البناء في GitHub Secrets عند استخدام طريقة تتطلب ذلك. لا نضع مفاتيح أو أسراراً في ملفات المصدر.

## 6) إعداد المشروع في الإصدار 1.3.0

أصبح الأرشيف نفسه منظمًا كمشروع Unity بدلاً من حزمة Assets فقط. تم تثبيت إصدار المشروع على عائلة Unity 6000.3، وتثبيت الحزم التالية في `Packages/manifest.json`:

- `com.unity.render-pipelines.universal` 17.3.0.
- `com.unity.inputsystem` 1.20.2.
- `com.unity.ugui` 2.0.0.

تتوافق هذه الإصدارات مع خط Unity 6000.3 وفق بيانات الحزم المنشورة من Unity ومشروعات Unity 6.3. توثيق Unity يحدد مسار إنشاء URP Asset من `Assets > Create > Rendering > URP Asset (with Universal Renderer)`، ويجب تعيين الأصل في Graphics Settings حتى يصبح URP هو خط العرض النشط.

مراجع الإعداد:
- Unity 6.3 LTS والدعم: https://unity.com/releases/unity-6/support
- Unity 6000.3 دليل المشروع: https://docs.unity.com/en-us/engine/6000.3/manual
- إنشاء URP Asset: https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/urp-quality-settings/urp-asset-create
- Input System 1.20.2 لـUnity 6000.3: https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-inputsystem
- Android Player Settings: https://docs.unity.cn/6000.3/Documentation/Manual/class-PlayerSettingsAndroid.html
