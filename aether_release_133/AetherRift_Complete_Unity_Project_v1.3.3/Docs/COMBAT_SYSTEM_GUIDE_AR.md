# دليل نظام القتال والعودة — عربي

## إعداد البطل
1. أضف `AetherUnitVitals` للبطل واضبط الفريق ونوع الوحدة وقيم الصحة والمقاومة.
2. أضف `AetherHeroRespawnController` للبطل فقط، ثم استدعِ `Configure(team, lane, slot)`.
3. أضف `AetherCombatFeedback` واربطه بعد تحميل الموديل عبر `BindModel()`.
4. أضف `AetherAbilityCombatResolver` مع `AetherAbilityController` لتطبيق تأثيرات القدرات.

## أنواع الضرر
- `Physical`: يستخدم قيمة resilience.
- `Arcane`: يستخدم arcaneResilience.
- `True`: لا يطبق تخفيف مقاومة.

للتوافق، `Configure()` ينسخ قيمة resilience إلى arcaneResilience افتراضيًا. ويمكن تغييرها لاحقًا بواسطة `SetArcaneResilience()`.

## أحداث الصحة
- `HealthChanged(vitals, oldHealth, newHealth)` لتحديث أشرطة الصحة.
- `DamageTaken(vitals, source, appliedDamage, remainingHealth)` لعرض أرقام الضرر أو سجلات القتال.
- `Died(vitals, source)` للأحداث عند الموت.
- `Revived(vitals)` عند عودة البطل.

## العودة
المتحكم يحسب تأخير العودة من مستوى البطل؛ يضع البطل في نقطة فريقه على المسار الذي بدأ فيه، ويعيد صحته وطاقة المهارات وحالة التصادم، ثم يمنحه حماية قصيرة من الضرر.

## تحسينات الأداء
تستخدم فحوصات مناطق التأثير `Physics.OverlapSphereNonAlloc` مع مخازن ثابتة. عند امتلاء المخزن يظهر تحذير حتى يمكن رفع السعة حسب كثافة القتال.
