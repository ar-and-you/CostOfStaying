# تسلسل التنفيذ — 2026-12-07

**الحالة:** سجل تشغيل. ليس ADR، ولا اعتماد توازن، ولا إذن دمج إلى `main`.  
**الفرع الدائم:** `main` فقط. العمل يتم على فرع قصير ثم Pull Request. لا دفع مباشر إلى `main`.

## ما نُفذ في هذا التسلسل

تغليف مجموعات Domain العامة (D-03) على الفرع `refactor/domain-readonly-collections-2026-12-07`:

- `Match.Players` و`Match.Votes`: `ReadOnlyDictionary`.
- `Match.Events` و`Player.Debuffs`: `ReadOnlyCollection`.
- `Player.CollectedEchoIds` أُزيلت من السطح العام؛ الاستعلام عبر `HasCollectedEcho` و`CollectedEchoCount`.
- لا تغيير لقيم Vitality أو Betrayal أو Spirit أو نتائج المباراة.

الدفع المباشر إلى `ar-and-you/CostOfStaying` رُفض بـ403 لأن التكامل لا يملك إنشاء refs أو Pull Requests. الالتزام رُفع إلى `live-egypt/CostOfStaying` على الفرع نفسه. فتح طلب السحب نحو `main` الأصلي ما زال يحتاج صلاحية `pull_requests: write` أو فتح المقارنة يدوياً.

## تحقق محلي على `fe7c99ea01196dc8d88d4ad35dc160e77d7e4e9e`

شُغّلت هذه الأوامر فعلاً باستخدام SDK `10.0.100`. ليست دليل GitHub Actions.

| الأمر | النتيجة |
|---|---|
| Domain tests، Release | 91 نجحت، 0 فشلت |
| Core tests، Release | 293 نجحت، 0 فشلت |
| Host tests، Release | 12 نجحت، 0 فشلت |
| Server.Runtime tests، Release | 62 نجحت، 0 فشلت |
| بناء Playtest، Release | نجح، 0 تحذيرات |
| `bash tools/docs_audit.sh` | 203 وثيقة، بلا روابط مكسورة |

## سير العمل التالي

1. مراجعة بشرية واحدة على الأقل قبل أي دمج، وفق ruleset الفرع `main`.
2. لا يُحذف فرع عمل مفتوح له طلب سحب غير مدموج؛ `main` يبقى الفرع الدائم الوحيد.
3. بعد دمج D-03، لا يبدأ سقف احتفاظ (D-04) ولا دمج Domain/Core (D2) ولا Unity ولا جلسات لعب بشري.
4. مسودة PR #91 (سلطة Domain على اللعب) تبقى خطاً منفصلاً حتى تُعاد مواءمتها مع `main`؛ لا تُنسخ في فرع ثانٍ.
5. كل تغيير لاحق: فرع قصير، اختبار محلي، ثم PR. لا تُكتب كلمة تحقق إلا بعد تشغيل الأمر على SHA محدد.

## ما يبقى مفتوحاً عمداً

- D-04 سقوف الأحداث ومفاتيح النقل.
- D2 / D-07 حد Domain وCore ووحدات Vitality.
- D-R1..D-R7 قواعد الفوز والتصويت وإعادة الاتصال واقتصاد Spirit.
- F-001-B كتالوج الأوامر لم يُعتمد، لذلك لا تُضاف Policies جديدة.
- Unity والنقل والاستضافة خارج النطاق.
