# تدقيق الجاهزية للتوسع والاعتمادية — 2026-12-27

**الحالة:** تقرير تدقيق أولي موثق على `main@62ddf142ba6369ae35d4e44138979ffd6ff6f9de`.
**النطاق:** تكييف بنود قائمة التوسع العشرين مع البنية الموجودة فعلياً. هذا التقرير لا يدّعي تشغيل اختبار ضغط أو نشر خادم إنتاجي.
**الهدف:** تحويل القائمة إلى بوابات هندسية قابلة للقياس، ومنع إضافة خدمات غير لازمة قبل وجود متطلب وتشغيل فعلي.

## 1. خلاصة تنفيذية

المستودع لم يعد مجرد Domain/Core. يحتوي حالياً على:

- مكتبات `CostOfStaying.Domain` و`CostOfStaying.Core`.
- مشروع `CostOfStaying.Host` مع `TrustedMatchRuntime` وملكية Domain Match داخل Runtime.
- مشروع `CostOfStaying.Server.Runtime` مع bounded mailbox وresource budgets وingress limits وtoken-bucket rate limiter وlow-cardinality telemetry وعقد `ITransportAdapter`.
- اختبارات NUnit لطبقات Domain/Core/Host/Server Runtime، وأدوات Python والمحاكاة.
- Workflows منفصلة للبناء والاختبار والجودة والأمن، وWorkflow benchmark نقل حتمي محدود.

لكن لا يوجد في `main` حالياً Backend أو قاعدة بيانات أو مزود مصادقة أو تنفيذ فعلي لـTransport Adapter أو Dedicated Server قابل للنشر أو بيئة Staging/Production أو عميل Unity/Android مكتمل. لذلك فإن معظم بنود قاعدة البيانات والملفات والسحابة **غير منطبقة الآن**، وليست نواقص يجب ملؤها بخدمات افتراضية.

أحدث تشغيلات GitHub Actions التي فُحصت على SHA الحالي `62ddf142ba6369ae35d4e44138979ffd6ff6f9de` اكتملت بنجاح لخطوط Domain/Python وCore وServer Runtime وSecurity/Workflow Hardening وDocumentation Governance. هذه نتائج CI على ذلك SHA، وليست اختبار تحمل 1000 مستخدم ولا دليلاً على جاهزية الإنتاج.

## 2. تصنيف البنود العشرين

الحالات:
- **غير منطبق الآن:** لا توجد طبقة أو ميزة تستدعي البند في خط الأساس الحالي.
- **موجود جزئياً:** توجد primitives أو ضوابط، لكن التكامل أو القياس التشغيلي غير مكتمل.
- **بوابة مستقبلية:** مطلوب عند إدخال خدمة أو مكوّن محدد، وليس إضافة فورية.

| # | البند | الحالة على main | النتيجة والإجراء |
|---:|---|---|---|
| 1 | فهارس قاعدة البيانات | غير منطبق الآن | لا توجد قاعدة بيانات أو SQL queries. لا تنشئ فهارس قبل اختيار مخزن واعتماد مخطط واستعلامات فعلية. |
| 2 | Pagination بحجم 20 | غير منطبق الآن | لا توجد API أو قوائم بيانات مخزنة. عند إنشاء API، استخدم pagination ملائمة للاستعلام وترتيباً مستقراً؛ لا تفرض 20 على تدفق أو قائمة لا تحتاجها. |
| 3 | إصلاح N+1 | غير منطبق الآن | لا توجد ORM أو طبقة استعلامات قاعدة بيانات. افحص N+1 عند إضافة persistence/ORM مع اختبارات عدد الاستعلامات. |
| 4 | Connection pooling | بوابة مستقبلية | لا يوجد اتصال قاعدة بيانات. فعّل pool الخاص بالمزود عند اختياره، واضبط الحد وفق ميزانية الاتصالات واختبار الحمل. |
| 5 | Selective projection | موجود جزئياً / بوابة مستقبلية | توجد عقود snapshots/projections في Core؛ يجب مراجعة الحقول وحجم الرسائل عند بناء Host adapter/API. لا توجد حالياً استعلامات DB لجلب أعمدة زائدة. |
| 6 | ضغط الصور وWebP | غير منطبق الآن | لا يوجد مسار رفع/تخزين صور أو عميل إنتاجي. لا تضف معالج صور أو تحويل WebP بلا ميزة صور فعلية. |
| 7 | CDN للصور والملفات | غير منطبق الآن | لا يوجد تخزين ملفات أو توزيع أصول إنتاجي. يراجع بعد تحديد أصول العميل ومكان استضافتها. |
| 8 | Caching | غير منطبق الآن / انتقائي | لا يوجد مصدر بيانات خارجي أو قراءة مكلفة متكررة مثبتة. لا تخزن حالة المباراة canonical في cache منفصل؛ Domain Match هو مصدر الحقيقة. يمكن لاحقاً cache للأصول أو بيانات مرجعية غير متغيرة مع TTL وإبطال واضح. |
| 9 | Background jobs | بوابة مستقبلية | لا توجد مهام بريد/تقارير/عمليات إنتاجية ثقيلة أو queue دائم. لا تضف worker infrastructure قبل ظهور workload حقيقي وسياسة retry/idempotency. |
| 10 | Timeout وRetry للخدمات الخارجية | بوابة مستقبلية | لا يوجد تكامل خدمة خارجية إنتاجي. عند إضافته: timeout إلزامي، retry محدود مع jitter/backoff فقط للأخطاء القابلة للإعادة، وcircuit breaker حيث يلزم، مع idempotency للعمليات ذات الأثر. |
| 11 | Sentry / Error tracking | موجود جزئياً | توجد ServerRuntimeTelemetry منخفضة cardinality، لكنها ليست منصة crash/error tracking ولا exporter أو dashboard. قرار منصة المراقبة مؤجل حتى اختيار الاستضافة والخصوصية والتكلفة. |
| 12 | الاستمرار عند تعطل خدمة خارجية | موجود جزئياً | bounded queues وexplicit outcomes وfail-stop للـHost موجودة. لا يوجد تكامل خارجي ليُختبر، ولا fallback provider. لا تخفِ فشل mutation أو تعِد محاولة Gameplay command بعد نتيجة غير مؤكدة. |
| 13 | Health checks | بوابة مستقبلية | لا يوجد process host منشور أو HTTP health endpoint. عند إنشاء Host قابل للتشغيل أضف liveness/readiness منفصلين؛ readiness يجب أن يتحقق من mailbox supervision والموارد والاعتماديات الضرورية فقط. |
| 14 | Backups واستعادة قاعدة البيانات | غير منطبق الآن | لا توجد قاعدة بيانات أو persistence إنتاجية. قبل persistence يجب اعتماد retention/schema/backup/restore RPO وRTO وإجراء restore drill موثق. |
| 15 | Load test لألف مستخدم | موجود جزئياً / غير مكتمل | يوجد transport benchmark حتمي bounded وtransport harness داخل الذاكرة؛ هذا ليس 1000 عميل متصل ولا end-to-end network load test. يجب عدم ادعاء سعة قبل تنفيذ حمل واقعي على Transport/Host. |
| 16 | حدود الفاتورة والتنبيهات | غير منطبق الآن | لا توجد Vercel أو Supabase أو خدمة استضافة مختارة. لا توجد فاتورة تشغيلية للخادم لقياسها. بعد الاختيار اضبط budgets/alerts/quotas واختبر سيناريو تجاوزها. |
| 17 | Cache لطلبات AI API | غير منطبق الآن | لا يوجد AI API في مسار تشغيل اللعبة. لا تضف cache لردود AI دون ميزة محددة، ومفاتيح cache آمنة، وسياسة خصوصية/تكلفة. |
| 18 | تنظيف logs والبيانات المؤقتة | موجود جزئياً / بوابة مستقبلية | توجد مدد احتفاظ لبعض CI artifacts، لكن لا توجد سجلات إنتاج أو بيانات تشغيل دائمة. سياسة الاحتفاظ والحذف/recovery ما زالت بوابة منفصلة؛ لا تحذف أدلة أمنية أو بيانات لازمة للتحقيق عشوائياً. |
| 19 | Realtime فقط حيث يلزم | غير منطبق الآن / تصميم مستقبلي | لا توجد صفحات أو Realtime backend. بث أحداث المباراة مستقبلاً سيكون جزءاً من transport/outbound contract وليس خدمة realtime إضافية تلقائياً. |
| 20 | تحليل نقطة الانهيار عند ×100 | غير محسوم دون قياس | أكبر فجوة مؤكدة هي غياب Transport/Authentication/Host process deployment end-to-end. بعد تنفيذها، أول نقطة ضغط مرشحة للاختبار هي single-consumer mailbox لكل Match وحدود queue/resource budgets؛ لا يمكن إعلان أنها أول نقطة انهيار قبل benchmark واقعي. |

## 3. أهم المخاطر الحالية — حسب الأولوية

### P0 — لا يمكن ادعاء خدمة مستخدمين حقيقيين بعد

1. **لا يوجد مسار شبكي إنتاجي كامل:** `ITransportAdapter` عقد فقط؛ لا socket implementation أو wire protocol أو serializer أو outbound delivery فعلي.
2. **لا يوجد اعتماد هوية/مصادقة إنتاجي:** Host لا يملك مزود credentials أو ربط حسابات موثوقاً موصولاً.
3. **لا يوجد نشر Host:** لا Dedicated Server executable/deployment أو staging/production environment أو orchestration.
4. **لا يوجد persistence/recovery معتمد:** تعطل العملية لا يملك مسار استعادة حالة مباراة دائمة؛ قرارات retention وreplay ما زالت مفتوحة.

هذه فجوات إطلاق/منتج، وليست أخطاء قاعدة بيانات أو CDN.

### P1 — مخاطر السعة والاعتمادية

1. **Single-consumer mailbox:** يحمي ترتيب mutation للمباراة لكنه يضع سقف throughput لكل Match. يجب قياس زمن المعالجة وqueue wait ورفض Full تحت حمل مختلط.
2. **Process-local ownership/resources:** registries وbudgets محلية للعملية؛ لا تثبت توزيع المباريات بين عمليات أو autoscaling أو fencing بين نسخ متعددة.
3. **غياب load/soak/fault tests end-to-end:** benchmark الحتمي الحالي لا يحاكي sockets أو clients أو latency/loss أو reconnect أو المصادقة.
4. **Observability غير تشغيلية بعد:** telemetry primitives لا تكفي دون exporter/metrics backend/dashboards/alerts وربط traces.
5. **Health/readiness غير موجودين كـendpoints:** لا يوجد orchestrator يمكنه التمييز بين process alive وHost ready.

### P2 — قرارات لا ينبغي استباقها

- مزود قاعدة البيانات، تخزين الملفات، CDN، منصة مراقبة، مزود النقل، والاستضافة.
- سياسة reconnect وmulti-session وretention وdurable idempotency.
- التكلفة لكل لاعب/مباراة والمنطقة الجغرافية وSLOs.
- سياسات البيانات الشخصية والموافقة والحذف وموقع البيانات.

## 4. خطة اختبار الضغط المطلوبة

لا يبدأ اختبار 1000 مستخدم على خدمة إنتاجية غير موجودة. ينفذ الاختبار تدريجياً بعد وجود Host + transport adapter runnable:

1. **Baseline:** تشغيل مباراة واحدة بعدد صغير من العملاء الافتراضيين، وتسجيل CPU وworking set وGC وtick duration وmailbox queue wait/depth وcommand outcomes.
2. **Ramp:** 10 ثم 50 ثم 100 ثم 250 ثم 500 ثم 1000 اتصال افتراضي؛ لا تقفز مباشرة إلى 1000.
3. **Mixed workload:** أوامر gameplay صحيحة، أوامر مرفوضة، اتصالات/انقطاعات، payload عند الحد الأقصى، واندفاعات burst.
4. **Soak:** حمل ثابت طويل بما يكفي لكشف نمو الذاكرة أو تسرب leases أو rate-limiter entries.
5. **Fault injection:** إيقاف transport، إبطاء outbound consumer، ملء mailbox، إلغاء consumer، وفشل اعتماد خارجي بعد إدخاله.
6. **Recovery:** إعادة تشغيل العملية والتحقق من السلوك المحدد للـmatch state؛ لا تفترض الاستعادة قبل تنفيذ persistence.
7. **Capacity report:** throughput، p50/p95/p99 latency، queue wait، rejection rates، CPU، memory، GC pauses، dropped sends، crash/fault count، والتكلفة لكل ساعة/مباراة بعد اختيار الاستضافة.

**معايير إيقاف الاختبار:** نمو غير محدود للطوابير/الذاكرة، تجاوز resource budgets دون رفض واضح، خرق ترتيب الأوامر، نجاح كاذب بعد فشل mutation، فقدان lease أو عدم تحريره، أو تدهور p99 يتجاوز SLO الذي سيعتمده مالك المنتج.

لا نضع أرقام SLA أو حد اتصالات نهائي قبل الحصول على baseline على بيئة مماثلة للاستضافة المستهدفة.

## 5. شروط الانتقال إلى التنفيذ

| البوابة | شرط الدخول | مخرج قابل للتحقق |
|---|---|---|
| G1 — Runnable Host | استكمال Host composition وtyped handlers وقرار transport/auth | تشغيل محلي متصل واختبارات lifecycle/ingress |
| G2 — Network safety | framing/decompression/serializer limits وbounded outbound | اختبارات fuzz/limits/rate-limit/backpressure |
| G3 — Operations | health/readiness وmetrics exporter وstructured redacted logs | dashboard/alerts وfault drill |
| G4 — Persistence | اعتماد مخطط وretention/recovery/region/provider | backup + restore drill مع RPO/RTO |
| G5 — Load | بيئة مماثلة للإنتاج ومولد عملاء قابل للتكرار | تقرير 1000-client مع النتائج الخام وSHA |
| G6 — Cost | أسعار المزود وخطة الاستخدام والحدود متاحة | تكلفة لكل مباراة/لاعب وتنبيهات ميزانية |
| G7 — Release | نجاح جميع البوابات ومراجعة أمن/خصوصية | قرار إطلاق موثق وrollback plan |

## 6. أدلة ومراجع داخل المستودع

- `docs/architecture/BACKEND_AND_HOSTING.md` — لم يتم اختيار Backend أو مزود استضافة.
- `docs/architecture/DATA_ARCHITECTURE.md` — لا توجد قاعدة بيانات/خدمة تخزين إنتاجية معتمدة.
- `docs/architecture/DEPLOYMENT_ARCHITECTURE.md` — لا Unity/Android build أو Dedicated Server أو Staging/Production.
- `docs/architecture/SERVER_RUNTIME_INTEGRATION.md` — حدود mailbox والموارد والـingress وعقد النقل وما ينقص للتشغيل.
- `docs/architecture/HOST_RUNTIME_BOUNDARY.md` — ما هو مدمج في Host وما بقي من فجوات atomicity/snapshot/revision/integration.
- `docs/architecture/MATCH_HOST_ENGINEERING_BLUEPRINT.md` — تسلسل Host من ingress إلى Domain mutation.
- `.github/workflows/transport-benchmark.yml` — benchmark حتمي محدود، وليس اختبار 1000 عميل.
- `docs/quality/CI_MATRIX.md` — نطاق الاختبارات وقيود ما تثبته Workflows.

## 7. حدود التقرير

- لم يتم إنشاء قاعدة بيانات أو مزود سحابي أو secrets أو خدمة مدفوعة.
- لم يتم تشغيل 1000 مستخدم أو اختبار sockets؛ لا توجد بيئة Host شبكية قابلة للتشغيل.
- لا توجد أرقام throughput أو latency أو CPU/memory capacity في هذا التقرير.
- نجاح GitHub Actions يثبت الوظائف التي نفذتها على SHA المحدد فقط.
- هذا التقرير لا يغلق Issues #30 أو #66 ولا يعتمد مزود نقل أو مصادقة أو persistence.
