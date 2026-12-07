# CostOfStaying Unity Prototype — Local Offline Only

هذه الحزمة تحتوي على سكربتات نموذج محلي فقط، وليست مشروع Unity كاملاً ولا مسار شبكة إنتاجياً.

## متطلبات قبل الاستخدام

- حدد Unity Editor version وplatform target أولاً؛ لا توجد حالياً `ProjectSettings/ProjectVersion.txt` أو `Packages/manifest.json` في هذا المجلد.
- ابنِ `CostOfStaying.Domain` واستورد DLL المتوافقة مع إصدار Unity المختار.
- أنشئ Unity project منفصلاً ومشهد اختبار واربط مكونات Text/Button يدوياً.
- لا تضف NGO/FishNet أو Relay؛ قرار D5b ما زال PROPOSED.

## حدود النموذج

- يشغل `Domain.Match` محلياً داخل Unity main thread لأغراض تجربة الحلقة والواجهة فقط.
- لا يوجد networking أو authentication أو matchmaking أو persistence.
- لا تستخدم هذا controller في multiplayer أو server-authoritative flow؛ كل عمليات Domain في الإنتاج يجب أن تمر عبر Host owner/mailbox.
- لا يعتبر Play Mode اختباراً بشرياً أو إثباتاً لتوازن القواعد.
