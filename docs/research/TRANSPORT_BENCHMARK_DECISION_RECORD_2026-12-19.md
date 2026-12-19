# سجل قرار قياس النقل — Benchmark الحتمي داخل الذاكرة — 2026-12-19

**الحالة:** PROPOSED — يوثّق نتائج تنفيذ [#34](https://github.com/ar-and-you/CostOfStaying/issues/34) ولا يعتمد أي مزود نقل.

**العقد المقاس:** [`tools/playtest/transport_scenario_v1.json`](../../tools/playtest/transport_scenario_v1.json) (`authoritative-loopback-v1`، schema 1) وفق [`docs/quality/TRANSPORT_PROTOTYPE_MEASUREMENT_CONTRACT.md`](../quality/TRANSPORT_PROTOTYPE_MEASUREMENT_CONTRACT.md).

## ما نُفّذ

- أداة `prototypes/CostOfStaying.TransportBenchmark` (console، .NET 10): تشغيل حتمي bounded للسيناريو عبر الحدود الحقيقية — Core admission (`CommandAdmissionQueue` + `IMatchCommandAdmissionService`) → `TrustedMatchRuntime` (mailbox أحادي المستهلك) → قراءة حالة Domain — مع نموذج اضطراب transport مبذور بالـseed (latency/jitter/loss/duplicate/reorder) وآلية reconnect (فصل جلسة + جلسة جديدة مُصادقة لنفس الـActor) منفصلة عن أي reconnect policy (بوابة D-R3 باقية).
- Guard للحتمية: كل تشغيل يُكرر مرتين ويُقارن الـcanonical snapshot hash — أي اختلاف = فشل صريح (exit 2).
- Guard للميزانيات: latency p95، reconnect p95، معدل الرسائل، memory peak، وميزانية wall-clock — قراءتها من عقد السيناريو نفسه؛ تجاوز أي بند = فشل صريح (exit 3/4).
- Evidence: `transport-benchmark-evidence.json` + `transport-benchmark-summary.md` بكل metadata الإلزامية (`source_commit`, `scenario_id`, `schema_version`, `seed`, `session_size`, `profile_id`, `runtime`, `platform`, `started_at`, `run_id`).
- CI: workflow `transport-benchmark.yml` يرفع الـevidence كـGitHub Actions Artifact بمدة احتفاظ 90 يومًا.

## نتائج التشغيل المرجعي (in-memory harness — ليست قياسات adapter حقيقي)

| size | profile | scheduled | dropped | accepted | latency p50/p95/max (ms) | reconnect p95 (ms) |
|---:|---|---:|---:|---:|---|---:|
| 2 | local-baseline | 480 | 0 | 480 | 0/0/0 | n/a |
| 2 | nominal-mobile | 480 | 4 | 476 | 50/50/150 | 50 |
| 2 | degraded-mobile | 480 | 22 | 456 | 150/200/250 | 150 |
| 4 | local-baseline | 960 | 0 | 960 | 0/0/0 | n/a |
| 4 | nominal-mobile | 960 | 14 | 945 | 50/50/150 | 550 |
| 4 | degraded-mobile | 960 | 53 | 904 | 150/200/300 | 150 |
| 8 | local-baseline | 1920 | 0 | 1920 | 0/0/0 | n/a |
| 8 | nominal-mobile | 1920 | 21 | 1898 | 50/50/150 | 50 |
| 8 | degraded-mobile | 1920 | 105 | 1811 | 150/200/300 | 150 |

- الحتمية: PASS (canonical snapshots متطابقة عبر تشغيلين لكل config).
- الميزانيات: PASS (أقصى p95 latency = 200ms مقابل 250/750؛ أقصى reconnect p95 = 550ms مقابل 2000/5000؛ memory peak ≈ 0.5MB مقابل 256MiB).
- `command_outcomes`: صفر unauthorized وصفر invalid في كل التشغيلات؛ كل أمر مقبول نُفّذ مرة واحدة عبر mailbox owner turn.

## القرار الموثق

1. **لا يُعتمد مزود نقل من هذه النتائج.** القياسات داخل الذاكرة على fixed-step clock محاكى؛ لا تقيس شبكة حقيقية ولا Unity/IL2CPP ولا جهازًا فعليًا. ADR-107 يبقى PROPOSED ويظل اختيار NGO/FishNet/WSS معلقًا بـprototype حقيقي وقياس وموافقة المالك (D5a/D5b).
2. **مسار Host/ingress الحالي كافٍ أداءً للسيناريو المعياري** ضمن ميزانيات العقد بهامش واسع؛ لا يوجد قياس مبرر لتغيير بنية admission/mailbox الآن.
3. **reconnect transport mechanics تعمل** (فصل/جلسة جديدة/رفض الأوامر القديمة على مستوى sequence) دون أي policy لعب — التوسع إلى policy حقيقي يبقى محجوبًا بـD-R3.
4. **التوصية:** إبقاء benchmark في CI كدليل دوري، وعند بناء adapter حقيقي (بعد اعتماد ADR-107) يُعاد تشغيل نفس العقد مقابل الـadapter الفعلي وتُقارن النتائج بهذا السجل كخط أساس in-memory.

## حدود هذا السجل

- لا يقيس rendering أو physics أو معدل إطارات Unity.
- لا يثبت قابلية إنتاج ولا يغني عن human playtest.
- أرقام latency/reconnect مُحاكاة بالـprofile وليست شبكة حقيقية (موثق في حقل `harness_model` داخل الـevidence).
