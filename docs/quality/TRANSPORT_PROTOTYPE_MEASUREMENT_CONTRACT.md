# عقد قياس نموذج نقل authoritative — الإصدار 1

**الحالة:** Draft تنفيذية مرتبطة بالمهمة [#31](https://github.com/ar-and-you/CostOfStaying/issues/31)

**العقد canonical:** [`tools/playtest/transport_scenario_v1.json`](../../tools/playtest/transport_scenario_v1.json)

## الهدف والنطاق

يحدد هذا العقد سيناريو صغيرًا ثابتًا لقياس طبقة نقل authoritative خلف حدود `Domain/Core`. الغرض هو مقارنة adapter implementations بالأرقام، وليس اختيار Unity Netcode أو FishNet أو Mirror أو Nakama مسبقًا. السيناريو يعمل محليًا وبـCI دون خدمة خارجية أو dependency شبكية إنتاجية.

لا يغيّر هذا العقد قواعد اللعبة ولا يمنح العميل authority. يظل الخادم مصدر الحقيقة، وتبقى command admission وauthorization وsequence/idempotency داخل الحدود الحالية لـCore.

## السيناريو الأساسي

| الحقل | القيمة |
|---|---:|
| `scenario_id` | `authoritative-loopback-v1` |
| `schema_version` | `1` |
| معدل الساعة | fixed-step، 20 tick/s |
| مدة الجلسة | 120 ثانية |
| seed الافتراضي | `1` |
| معدل الأوامر | 2 أمر/لاعب/ثانية كحد إنتاجي للسيناريو |
| أحجام الجلسة | 2 و4 و8 لاعبين |

كل تشغيل يثبت `scenario_id` و`schema_version` و`seed` وحجم الجلسة وprofile. لا تُستخدم timestamps أو randomness غير مرتبطة بالـseed داخل snapshot المقارن.

## Profiles

| profile | one-way latency | jitter | loss | duplicate | reorder | reconnect |
|---|---:|---:|---:|---:|---:|---:|
| `local-baseline` | 0 ms | 0 ms | 0% | 0% | 0% | 0 |
| `nominal-mobile` | 50 ms | 10 ms | 1% | 0% | 1% | 1 |
| `degraded-mobile` | 150 ms | 30 ms | 5% | 2% | 5% | 2 |

القيم هي مدخلات harness قابلة للتحكم، وليست ادعاءً بأنها تمثل كل الأجهزة أو الشبكات. أي benchmark حقيقي لاحق يجب أن يسجل profile الفعلي بدل إخفائه خلف متوسط واحد.

## Metrics والميزانيات

كل metric يجب أن يسجل `unit` وaggregation. الحد الأدنى:

- `command_latency`: `p50` و`p95` و`max` بالميلي ثانية. ميزانية `p95`: 250ms في `nominal-mobile` و750ms في `degraded-mobile`.
- `reconnect_time`: `p50` و`p95` و`max` بالميلي ثانية. ميزانية `p95`: ثانيتان و5 ثوانٍ على الترتيب.
- `packet_loss_observed`: ratio بين 0 و1.
- `messages_sent`: مجموع الرسائل ومعدلها لكل لاعب/ثانية؛ الحد التشغيلي 20 رسالة/لاعب/ثانية.
- `memory_peak`: bytes؛ سقف الجلسة الأولي 256 MiB.
- `command_outcomes`: accepted/rejected/duplicate/unauthorized/invalid. mutations غير المصرح بها أو غير الصالحة يجب أن تكون صفرًا.

تُعد النتيجة **فاشلة** إذا تجاوزت أي ميزانية معلنة، أو تعذر إعادة تشغيلها بنفس snapshot، أو نتج mutation عن command غير مصرح به أو invalid أو duplicate أو replay.

## Metadata الإلزامية

كل evidence يجب أن يحتوي على:

`source_commit`, `scenario_id`, `schema_version`, `seed`, `session_size`, `profile_id`, `runtime`, `platform`, و`started_at`.

`started_at` للتدقيق الزمني فقط ولا يدخل في canonical replay hash. يجب أن يظل commit المصدر صالحًا للتحقق، وألا تُسجل أسرار أو بيانات شخصية في evidence.

## Invariants وقواعد الحتمية

1. نفس المدخلات (`scenario_id`, `seed`, `session_size`, `profile_id`, `source_commit`) تنتج snapshot canonical متطابقًا.
2. command غير مصرح به أو invalid أو duplicate أو replay لا يغير الحالة.
3. الانفصال لا يمنح العميل authority، وإعادة الاتصال تستأنف من state يملكه الخادم.
4. التشغيل bounded بمدة الجلسة ولا يتطلب خدمة خارجية.
5. أي فرق في snapshot يعرض diff قابلًا للتنزيل، ولا يُختزل إلى نجاح/فشل نصي عام.

## حدود هذا العقد

هذا الإصدار لا يختار مكتبة نقل، ولا يقيس Unity rendering أو physics، ولا يثبت قابلية الإنتاج، ولا يستبدل human playtest. اختيار implementation أو dependency لا يبدأ إلا بعد إكمال benchmark وتقرير القرار في المهمة #34.
