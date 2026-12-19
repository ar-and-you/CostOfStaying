# تقييم توافق واجهات Vitality القديمة في Core — 2026-12-16

> تنفيذي لقرار ADR-109 (ACCEPTED): تقييم التوافق المستقل قبل أي إهلاك أو حذف. لا يغيّر هذا المستند أي كود ولا يجوز حذف أنواع بموجبه؛ الحذف يتطلب ADR منفصلاً ومعتمداً وفق [DOMAIN_CORE.md §4](DOMAIN_CORE.md).

**النطاق:** `VitalityAccount`, `IVitalityAccount`, `PlayerGameplayState`, `PlayerLifecycleState` في `src/CostOfStaying.Core/`

## 1. جرد المراجع الكامل (لقطة `main` — 2026-12-16)

### 1.1 التعريفات (المصدر)

| النوع | الملف | ملاحظات |
|---|---|---|
| `enum PlayerLifecycleState` | `src/CostOfStaying.Core/Domain/VitalityAccount.cs:7` | ملاصق لتعريف `VitalityAccount` — أي حذف للفئة يحذف الـ enum المستخدم في أماكن حية |
| `class VitalityAccount : IVitalityAccount` | `src/CostOfStaying.Core/Domain/VitalityAccount.cs:18` | مُنشئه `internal` — لا إنشاء خارج Core |
| `interface IVitalityAccount` | `src/CostOfStaying.Core/Contracts/IVitalityAccount.cs:9` | عقد عام |
| `readonly struct PlayerGameplayState` | `src/CostOfStaying.Core/Domain/PlayerGameplayState.cs:6` | قيمة (State, CurrentVitality, MaximumVitality) |

### 1.2 الاستخدام الحي في الإنتاج (src)

| الموقع | النوع المستخدم | حي؟ |
|---|---|---|
| `src/CostOfStaying.Core/Domain/MatchRosterSnapshot.cs:11,22,36-39` | `PlayerLifecycleState` | **حي** — `PlayerStateSnapshot.State` + `switch` دلالي (Alive/Spirit/Eliminated) |
| `src/CostOfStaying.Core/Services/MatchRosterSnapshotBuilder.cs:49` | `PlayerGameplayState` | **حي** — يستهلك `IMatchGameplayProjection.TryGet` |
| `src/CostOfStaying.Core/Contracts/IMatchGameplayProjection.cs:19` | `PlayerGameplayState` | **حي** — توقيع عام لعقد projection يُحقن من خارج Core (تطابق Domain) |
| `src/CostOfStaying.Core/Services/MatchCommandAuthorizationService.cs:11` | `VitalityAccount` | توثيقي فقط (doc-comment) — لا استخدام فعلي |
| factory `CoreComposition.CreateVitalityAccount` | — | **محذوف من src**؛ يوجد اختبار حراسة عكسي `tests/CostOfStaying.Core.Tests/CoreCompositionTests.cs:94` يتحقق من عدم وجوده |

### 1.3 الاستخدام في الاختبارات

| الملف | عدد المراجع |
|---|---|
| `tests/CostOfStaying.Core.Tests/VitalityAccountTests.cs` | 38 — تغطية مباشرة للفئة |
| `tests/CostOfStaying.Core.Tests/MatchRosterSnapshotBuilderTests.cs` | 15 |
| `tests/CostOfStaying.Core.Tests/CoreCompositionTests.cs` | 3 |
| `tests/CostOfStaying.Core.Tests/MatchCommandAdmissionServiceTests.cs` | 2 |
| `tests/CostOfStaying.Core.Tests/MatchPlayerRegistryTests.cs` | 2 |
| `tests/CostOfStaying.Core.Tests/MatchCommandAuthorizationServiceTests.cs` | 1 |
| `tests/CostOfStaying.Server.Runtime.Tests/DeterministicTransportAdmissionTests.cs` | 7 — projection اختباري يستخدم `PlayerGameplayState`/`PlayerLifecycleState` |

**الإجمالي:** ~52 مرجعاً في 15 ملفاً. **الخلاصة: ليست كوداً ميتاً** — `PlayerLifecycleState`/`PlayerGameplayState` في المسار الحي لبناء اللقطات وadmission الاختباري.

## 2. تحليل سطح API والاعتماديات

- **لا حزم منشورة:** لا يوجد `PackageId` أو `GeneratePackageOnBuild` في أي `csproj`؛ `Directory.Packages.props` يدير إصدارات الاعتماديات فقط. لا مستهلكين خارجيين عبر NuGet إطلاقاً.
- **لا serialization:** لا استخدام لـ `System.Text.Json` أو أي مسلسل على هذه الأنواع في `src/CostOfStaying.Core` (فحص grep — 2026-12-16). سطح الاختراق للتسلسل: صفر.
- **حد الحقول العامة:** الأنواع قيمية immutable؛ الحذف يكسر الترجمة فقط (compile break)، لا سلامة بيانات أو ترحيل حالة.
- **مستهلكون محتملون خارج المستودع:** forks فقط؛ غير مثبتة ولا يمكن إثباتها من المستودع نفسه — تُعامل كفرضية في خطة deprecation (إعلان + نافذة توافق).
- **عقد حي يتطلب بديلاً:** `IMatchGameplayProjection.TryGet(ActorId, out PlayerGameplayState)` — أي إزالة `PlayerGameplayState` تستلزم إما بقاءه أو تصميم بديل للعقد (مثلاً snapshot ذات الحقول) وتحديث المحقِّقين (Domain adapter + projections اختبارية ×2).

## 3. تصنيف الإزالة

| النوع | قابلية الإزالة | الشرط |
|---|---|---|
| `VitalityAccount` (الفئة) | منخفضة العقبة — بلا مستهلكين إنتاجيين | حذف `VitalityAccountTests` + نقل `enum PlayerLifecycleState` إلى ملف مستقل قبل أي حذف |
| `IVitalityAccount` | منخفضة العقبة | حذف العقد مع الفئة؛ تحديث doc-comment في `MatchCommandAuthorizationService` |
| `PlayerLifecycleState` | **عالية العقبة** — حي في `PlayerStateSnapshot` | بديل صريح (إبقاء الـ enum كنوع Core مستقل هو الأرجح) |
| `PlayerGameplayState` | **عالية العقبة** — توقيع عقد projection عام | قرار تصميمي: إبقاؤه نوع Core مشروعاً أو تصميم بديل للعقد |

## 4. خطة الانتقال المقترحة (لـ ADR-112 — غير منفذة)

1. **المرحلة 1 (تنظيمية، آمنة):** فصل `PlayerLifecycleState` من `VitalityAccount.cs` إلى ملفه الخاص — حركة إعلان فقط، صفر سلوك، تُغطيها الاختبارات الكاملة + parity 7/7.
2. **المرحلة 2:** إزالة `VitalityAccount`/`IVitalityAccount` + `VitalityAccountTests` — PR مستقل، build+test+parity.
3. **المرحلة 3:** قرار تصميمي منفصل لمصير `PlayerLifecycleState`/`PlayerGameplayState` (إبقاء كأنواع Core مشروعة أم استبدال عقد projection) — لا تنفيذ دون ADR إضافي.
4. **التراجع:** كل مرحلة PR مستقل قابل للتراجع؛ لا حذف واجهة قبل دمج المرحلة السابقة وخضراء CI.
5. **بوابات §4:** تحليل API (هذا المستند)، خطة قابلة للتراجع، اختبارات انحدار قائمة (482+)، CI على SHA الدمج، تحديث الفهارس والوثائق في الدفعة نفسها.

## 5. الحكم النهائي

- لا يصح حذف شامل دفعة واحدة. المسار الآمن: مرحلتان منفصلتان (2) ثم قرار تصميمي (3) بعقد projection.
- حتى إتمام المراحل: تبقى الأنواع كما هي؛ لا يُعدّل أي سلوك أو قيمة توازن.
