# فهرس وثائق CostOfStaying

هذا الفهرس يوجّه إلى الملفات الموجودة في `main`. يوضح `README.md` حالة المشروع المختصرة، ويحدد `CONTRIBUTING.md` و`AGENTS.md` طريقة العمل. يحتفظ `ROADMAP.md` بأولويات التنفيذ. المشروع في مرحلة ما قبل الإنتاج؛ وجود وثيقة أو كود لا يعني اعتماد قاعدة لعب أو قرار معماري.

## الحوكمة والسياسات

- [سياسة الإفصاح الأمني](../SECURITY.md) — طريقة الإبلاغ الخاص عن الثغرات وحدود الاستجابة.
- [مدونة قواعد السلوك](../CODE_OF_CONDUCT.md) — قواعد المشاركة والتواصل.
- [حوكمة المشروع ومصادر الحقيقة](governance/PROJECT_GOVERNANCE.md)
- [سجل السياسات المرجعية](governance/POLICY_REGISTER.md)
- [ضبط الوثائق والفهرسة](governance/DOCUMENT_CONTROL.md)
- [التحكم في التغيير والاعتماد](governance/CHANGE_CONTROL.md)
- [سياسة Git والدمج](governance/GIT_AND_MERGE_POLICY.md)
- [سياسة دورة حياة الفروع والحذف بعد الدمج](governance/BRANCH_LIFECYCLE_POLICY.md) — ACTIVE بعد دمج PR #61؛ الحذف التلقائي مفعّل. سجل حماية `main` ذي الثمانية checks يعكس لقطة تاريخية في 2026-12-19؛ إعادة التحقق في 2026-12-27 أظهرت عدم وجود حماية فرع فعالة عبر GitHub API. راجع [Issue #201](https://github.com/ar-and-you/CostOfStaying/issues/201)؛ لا تدمج PRs حتى يعيد مسؤول الإعدادات تفعيل القاعدة ويتحقق منها.
- [سجل قرارات سياسة Git: GOV-01 التاريخي وGOV-02 النافذ](governance/GIT_POLICY_RESOLUTION.md) — سياسة المشروع تفرض فروع العمل وPull Requests إلى `main`؛ لكن حماية GitHub الفعلية غير مفعّلة حسب آخر تحقق في 2026-12-27 (راجع [Issue #201](https://github.com/ar-and-you/CostOfStaying/issues/201)). GOV-01 محفوظ كسجل تاريخي مستبدل.
- [حزمة تدقيق خط الأساس التاريخي Phase 0 وملحق الحالة الحالية](audit/baseline-summary.md) — 19 وثيقة (10 تقارير baseline و9 وثائق ضبط تنفيذ)؛ يتضمن الملخص فهرس الروابط وقرارات المعالجة.
- [حالات العمل ومعايير الأدلة](governance/STATUS_AND_EVIDENCE.md)
- [سجل القرارات المفتوحة وبوابات الاعتماد](governance/OPEN_DECISION_REGISTER.md)
- [سياسة الوكلاء والأتمتة](governance/AI_AND_AUTOMATION_POLICY.md)
- [سجل الحالة المؤرخ للمشروع](governance/PROJECT_STATUS.md)
- [تدقيق كتالوج ADR وحدود Domain/Core — 2026-12-07](operations/ADR_CATALOGUE_AND_BOUNDARY_VALIDATION_2026-12-07.md) — تقرير تحقق تاريخي أولي؛ حالة الاعتماد الحالية موضحة في `adr/README.md`.
- [مصالحة طلبات السحب المغلقة دون دمج — 2026-12-07](operations/CLOSED_UNMERGED_PR_RECONCILIATION_2026-12-07.md) — جرد 41 PR مغلقاً دون دمج، مع تمييز البدائل المدمجة والعمل الجزئي والفجوات غير المحسومة.
- [خطة التنفيذ الشاملة — 2026-12-04 (PROPOSED)](plans/EXECUTION_PLAN_2026-12-04.md) — خطة التنفيذ والتدقيق والبوابات ومصفوفة التحقق.
- [خطة التكامل والتنفيذ الموحد — 2026-12-07 (PROPOSED)](plans/EXECUTION_WORKFLOW_2026-12-07.md) — لقطة Git الحية، تسوية PRs، بوابات CI، مراحل Host/Domain/الأمن/Unity، وسياسة الفرع الدائم الواحد.
- [تسلسل التنفيذ — 2026-12-07](plans/EXECUTION_SEQUENCE_2026-12-07.md) — ما نُفذ في D-03، ما بقي مغلقاً، وأين رُفع الفرع.
- [تصميم ملكية IdentityMappingRegistry الحصرية](superpowers/specs/2026-12-21-identity-mapping-exclusive-ownership-design.md) — حجز ملكية كل MatchId وDomain MatchId لمنع التعديل عبر aliases دون تعطيل المباريات الأخرى.
- [خطة تنفيذ ملكية IdentityMappingRegistry](superpowers/plans/2026-12-21-identity-mapping-exclusive-ownership.md) — شرائح TDD واختبارات Host المطلوبة قبل إغلاق هذه الفجوة.
- [خطة التنفيذ الاستشارية — 2026-11-26 (PROPOSED)](plans/ADVISORY_PLAN_2026-11-26.md)
- [سجل مصالحة الإصلاح — 2026-11-26](operations/RECONCILIATION_2026-11-26.md)
- [سجل متجاوز لخطة توحيد المستودع — 2026-12-16](operations/CONSOLIDATION_RUNBOOK_2026-12-16.md) — يحتفظ بالضوابط العامة؛ لا تستخدم ترتيب PR التاريخي.
- [تتبع المتطلبات وحدود التحقق](traceability/REQUIREMENTS_TRACEABILITY.md)

تسري السياسات الإجرائية التي يسجلها `POLICY_REGISTER.md` ضمن نطاقها اعتباراً من إدخالها إلى `main`. لا تعتمد هذه السياسات قرارات اللعب أو المعمارية المفتوحة.

## تشغيل الذكاء الاصطناعي والوكلاء

- [دليل تشغيل الذكاء الاصطناعي والمهارات والأدوار](ai/README.md)
- [نموذج تشغيل الوكلاء](ai/AI_AGENT_OPERATING_MODEL.md)
- [سياسة حوكمة الوكلاء والسلامة](ai/AI_AGENT_GOVERNANCE_POLICY.md)
- [سجل تكامل OpenCode وحدود مشاركة البيانات](ai/OPENCODE_REVIEW_INTEGRATION.md) — مراجعة يدوية للمستودع العام مع موافقة مشاركة صريحة لكل تشغيل.
- [بروتوكول تقييم النماذج والوكلاء](ai/AI_MODEL_EVALUATION_PROTOCOL.md)
- [سلسلة الأدوات والحزم](ai/AI_TOOLCHAIN_RECOMMENDATIONS.md)

هذه الوثائق لا تثبت اتصال مزود خارجي أو توفر نموذج/خطة أو اعتماد أداة مدفوعة. لا تُمنح صلاحيات الكتابة أو التنفيذ أو العمليات البعيدة تلقائياً.

## ميثاق وتصميم اللعبة

- [ميثاق المشروع](00_PROJECT_CHARTER.md)
- [وثيقة تصميم اللعبة](01_GAME_DESIGN_DOCUMENT.md)
- [مواصفة قواعد اللعبة](02_GAME_RULES_SPECIFICATION.md)
- [تجربة اللاعب والحلقة الأساسية](03_PLAYER_EXPERIENCE_AND_CORE_LOOP.md)
- [المصطلحات](GLOSSARY.md)
- [أنظمة اللعب](systems/)

قواعد اللعبة في حالة `PROPOSED FOR PLAYTEST`. تفاصيل النتائج الحدية والاتصال ودورة حياة اللاعب ما زالت بحاجة إلى قرار مالك؛ لا تُستنتج الموافقة من كود أو ملف تاريخي.

## المنتج والنمو

- [استراتيجية المنتج والنمو وفق مبادئ Hormozi — 2026-12-27](product/HORMOZI_PRODUCT_AND_GROWTH_STRATEGY.md) — فرضيات تموضع وعرض واكتساب واحتفاظ وتسييل، مع بوابات تحقق؛ ليست قراراً تجارياً أو اعتماداً لقواعد اللعب.

- [سجل إعادة استخدام التقنيات والحلول الجاهزة — 2026-12-22](research/TECHNOLOGY_REUSE_AND_REPLACEMENT_REGISTER_2026-12-22.md) — جرد أولي للإبقاء والاستبدال والتأجيل، مع مقارنة الشبكة وBackend وUnity والاختبارات والأصول والتراخيص؛ لا يعتمد مزوداً ولا يضيف تبعيات.

## المعمارية والقرارات

- [المعمارية التقنية المقترحة](architecture/TECHNICAL_ARCHITECTURE.md)
- [حدود Domain وCore والحالة الفعلية](architecture/DOMAIN_CORE.md)
- [سجل ربط هويات Host بين Core وDomain — D2 Option A APPROVED](architecture/IDENTITY_MAPPING_REGISTRY.md)
- [معمارية البيانات](architecture/DATA_ARCHITECTURE.md)
- [معمارية الشبكة المقترحة](architecture/NETWORK_ARCHITECTURE.md)
- [عقد حد تشغيل الخادم — خط أساس حي وتصميم تكامل مقترح](architecture/HOST_RUNTIME_BOUNDARY.md)
- [دلالات Echo في Domain — جرد مرجعي حي (مدخل قرار ADR-110)](architecture/ECHO_SEMANTICS.md)
- [التصميم الهندسي الشامل لـ Trusted Match Host](architecture/MATCH_HOST_ENGINEERING_BLUEPRINT.md) — يميز Host identity mapping وCore gate وServer.Runtime mailbox المدمجة عن Domain-owning Host والـactor loop والـauth/transport providers غير المنفذة؛ ويغطي ingress-to-commit، ownership، tick، failure/atomicity، snapshots، idempotency، security، tests، وخطة H0–H7. التصميم مقترح وليس ADR أو تنفيذًا.
- [الخلفية والاستضافة](architecture/BACKEND_AND_HOSTING.md)
- [معمارية النشر](architecture/DEPLOYMENT_ARCHITECTURE.md)
- [تخطيط المستودع — مسودة غير ملزمة](architecture/REPO_LAYOUT.md)
- [فهرس ADR وقواعد القبول](adr/README.md)
- [قالب ADR](adr/ADR_TEMPLATE.md)
- [ADR-105 — تغليف مجموعات Domain العامة (تسجيل قرار D-03 النافذ)](adr/ADR-105_DOMAIN_PUBLIC_COLLECTIONS_ENCAPSULATION.md) — ACCEPTED (2026-12-07)؛ القرار المصدر نافذ والتنفيذ مدمج عبر PR #106.
- [ADR-106 — سياسة Collapse عند تأخر Tick (D-06)](adr/ADR-106_COLLAPSE_CATCHUP_POLICY.md) — ACCEPTED (2026-12-07)؛ دلالات skip نافذة دون تغيير أي رقم توازن.
- [F-003 — سياسة الاحتفاظ وحدود الذاكرة وإعادة التشغيل](decisions/F-003_RETENTION_POLICY.md) — Proposed؛ مكملة لـD-04 ولا تعتمد eviction أو مدد احتفاظ.
- [D2 — عقد التوافق بين Domain وCore](decisions/D2_DOMAIN_CORE_CONTRACT.md) — المعتمد عبر [ADR-101](adr/ADR-101_DOMAIN_CORE_BOUNDARY.md) (ACCEPTED 2026-12-07): Option A للهوية + توصيات البنود الستة.
- [D-03 — تغليف مجموعات Domain العامة وخطة التوافق](decisions/D-03_DOMAIN_ENCAPSULATION.md) — DECIDED 2026-12-07؛ واجهات قراءة فقط داخل Domain، بلا تغيير لقواعد اللعب أو D-04.
- [D7 — الخصوصية والموافقة والاحتفاظ والحذف](decisions/D7_PRIVACY_POLICY.md) — APPROVED (LIMITED SCOPE)؛ اعتمدت معرفات جلسات مستعارة، ومهلة حذف قصوى 14 يوماً مع التحقق، والاحتفاظ بسجلات لعب مجهولة الهوية بصورة غير قابلة للعكس. بقية مسائل الخصوصية/القانون/التشغيل مفتوحة؛ ولا يسمح الاعتماد ببدء جلسات بشرية قبل تنفيذ واختبار الموافقة والانسحاب والحذف واستكمال المراجعات المطلوبة.
- [D8 — بروتوكول اختبار اللعب البشري](decisions/D8_HUMAN_PLAYTEST_PROTOCOL.md) — Proposed؛ لا جلسات بشرية قبل اعتماد المالك والتحقق التقني من الموافقة والحذف.
- [قائمة الخصوصية والموافقة — 2026-12-07](quality/PRIVACY_AND_CONSENT_CHECKLIST_2026-12-07.md) — ملخص تابع لـD7/D8، ولا يمنح إذناً بجمع البيانات.
- [ADR-107 — إطار شبكة Unity وحدود Domain Bridge](adr/ADR-107_UNITY_NETWORKING_AND_BRIDGE.md) — PROPOSED؛ اختيار NGO/FishNet مؤجل حتى تثبيت Unity Editor وقياس الخيارات.
- [المرحلة 71 — تطبيع فهرس ADR والمرشحات المتعارضة](operations/ARCHIVE_RECONCILIATION_STAGE71_ADR_CATALOGUE_NORMALIZATION_2026-11-27.md)
- [المرحلة 72 — جرد الاعتماديات وجاهزية Dependabot](operations/ARCHIVE_RECONCILIATION_STAGE72_DEPENDABOT_DEPENDENCY_READINESS_2026-11-27.md)
- [المرحلة 73 — تدقيق تاريخ Git للأسرار وحدود التنفيذ](operations/ARCHIVE_RECONCILIATION_STAGE73_GIT_HISTORY_SECRET_SCAN_BLOCKER_2026-11-27.md)
- [المرحلة 74 — التحقق النهائي من CI وربط النتائج بـ SHA](operations/ARCHIVE_RECONCILIATION_STAGE74_FINAL_CI_SHA_VERIFICATION_2026-11-27.md)
- [المرحلة 75 — دمج smoke test لمحاكاة اللعب وأدوات Audit في CI](operations/ARCHIVE_RECONCILIATION_STAGE75_PLAYTEST_AUDIT_CI_INTEGRATION_2026-11-27.md)
- [المرحلة 76 — إعادة فحص بوابات الأمن وصلاحيات المستودع](operations/ARCHIVE_RECONCILIATION_STAGE76_SECURITY_POSTURE_RECHECK_2026-11-27.md)
- [المرحلة 77 — تجهيز التقاط أدلة اختبار اللعب البشري](operations/ARCHIVE_RECONCILIATION_STAGE77_HUMAN_PLAYTEST_EVIDENCE_2026-11-27.md)
- [المرحلة 78 — حدود الثقة الأساسية لـCore](operations/ARCHIVE_RECONCILIATION_STAGE78_CORE_TRUST_BOUNDARIES_2026-11-27.md) — تقرير baseline؛ قرارات المنتج ما زالت مفتوحة.
- [بيان متابعة 2026-11-28](operations/FOLLOWUP_MANIFEST_2026-11-28.md) — بصمات ملفات هذه الحزمة وأدلة CI المؤرخة.
- [دليل Staging وRelease — 2026-12-07](operations/STAGING_RELEASE_RUNBOOK_2026-12-07.md) — بوابات مقترحة فقط؛ لا يثبت وجود بيئة staging.
- [مصالحة ملفات الأرشيف المرفوعة — 2026-12-07](operations/UPLOAD_ARCHIVE_RECONCILIATION_2026-12-07.md) — بصمات الحزم، ما رُفع، وما استُبعد وأسباب الاستبعاد.

اعتباراً من 2026-12-07 توجد على `main` سجلات ADR معتمدة (ADR-101 إلى ADR-106)، ومسودة ADR-107؛ راجع [فهرس ADR](adr/README.md) للحالة الدقيقة. القالب والفهرس لا يشكلان بحد ذاتهما قراراً معمارياً.

## المخططات وسير العمل

### تنفيذ ومراجعة 2026-12-22

- [تدقيق الاعتماديات والتراخيص وسلسلة التوريد — 2026-12-22](research/DEPENDENCY_AND_LICENSE_AUDIT_2026-12-22.md) — جرد فعلي لملفات المشاريع والحزم، مع توضيح MIT وتراخيص الاعتماديات.
- [دليل التنفيذ والتشغيل المرحلي — 2026-12-22](operations/EXECUTION_PLAYBOOK_2026-12-22.md) — مراحل P0–P3، بوابات الخبراء، سياسة الوكلاء، ومعايير الإنجاز.
- [مخططات التنفيذ والتسليم — 2026-12-22](diagrams/END_TO_END_DELIVERY_WORKFLOW_2026-12-22.md) — سير PR، حدود Domain/Host، بوابات الشبكة ومراحل التنفيذ.


- [الخطة التنفيذية الرئيسية للمستودع — 2026-12-11](operations/MASTER_EXECUTION_ROADMAP_2026-12-11.md) — مراحل التنفيذ، بوابات القبول، قرارات المراجعة البشرية، وسياسة الوصول إلى فرع دائم واحد.
- [تقرير تدقيق حالة المستودع وخطة التسوية — 2026-12-13](operations/REPOSITORY_CONSOLIDATION_AUDIT_2026-12-13.md) — جرد الفروع وPRs، أدلة CI الدقيقة لـ#128/#129، التداخلات، بوابات الدمج، وقيود الصلاحيات.
- [لقطة الحالة التشغيلية التاريخية — 2026-12-19](operations/REPOSITORY_STATE_2026-12-19.md) — توثق حماية main ذات الثمانية checks كما كانت في ذلك التاريخ، ونتائج التحقق على SHA `b2400bb`، وحدود قراءة التنبيهات. لا تصف إعدادات الحماية الحالية؛ راجع [Issue #201](https://github.com/ar-and-you/CostOfStaying/issues/201).
- [تدقيق الجاهزية للتوسع والاعتمادية — 2026-12-27](operations/SCALE_READINESS_AUDIT_2026-12-27.md) — تصنيف البنود العشرين، مخاطر Host/Transport، وخطة اختبارات الحمل والجاهزية التشغيلية.

مخططات وصفية مستمدة من الكود الحي وworkflows على `main`؛ لا تثبّت قرارات معمارية جديدة والمصادر المعتمدة تبقى في أقسامها.

- [المخطط العام للمعمارية وحدود الثقة — 2026-12-10](diagrams/ARCHITECTURE_OVERVIEW.md) — طبقات Domain/Core/Host/Server.Runtime والنقل وحدود الثقة المستمدة من عقود الكود.
- [آلة حالات دورة حياة المباراة — 2026-12-10](diagrams/MATCH_LIFECYCLE_STATE_MACHINE.md) — انتقالات MatchPhase الوحيدة المقبولة في MatchLifecycle.
- [تدفق دخول الأوامر من النقل إلى التنفيذ — 2026-12-10](diagrams/COMMAND_INGRESS_FLOW.md) — بوابات CommandIngressResult بالترتيب الفعلي وحتى حلقة TrustedMatchRuntime.
- [خريطة workflows وبوابات CI — 2026-12-10](diagrams/CI_WORKFLOW_MAP.md) — الـ16 workflow وأدوارها وسير PR إلى main.
- [مراجعة المتخصصين الخارجيين — 2026-12-10 (PROPOSED)](research/EXTERNAL_SPECIALIST_REVIEW_2026-12-10.md) — بحث موجّه للقرارات D2/D5b/D6؛ مرجع فقط ولا يخوّل قراراً.
- [ملحق مراجعة المتخصصين لقرار ADR-107 — 2026-12-15 (PROPOSED)](research/EXTERNAL_SPECIALIST_REVIEW_ADR107_ADDENDUM_2026-12-15.md) — تحديث NGO 3.x/UGS وترخيص FishNet Pro؛ مرجع فقط ولا يخوّل قراراً.
- [سجل قرار قياس النقل — Benchmark الحتمي — 2026-12-19 (PROPOSED)](research/TRANSPORT_BENCHMARK_DECISION_RECORD_2026-12-19.md) — تنفيذ #34: benchmark داخل الذاكرة بحدود العقد، ولا يعتمد أي مزود نقل.
- [نقل تقارير الجذر التاريخية إلى الأرشيف — 2026-12-10 (EXECUTED)](operations/ROOT_REPORTS_ARCHIVE_MOVE_2026-12-10.md) — تنفيذ تفريج §7.9: 12 ملفاً من الجذر إلى docs/archive/ مع تحقق الروابط.

## الهوية البصرية والعلامة

- [نظام الهوية البصرية](brand/) — دليل التصميم، التوكنز، سير الإنتاج، تدقيق التباين، وبوابات الجاهزية؛ تُفهرس تلقائياً من مجلد `docs/brand/`.


## البحث والتخطيط التنفيذي

- [مقارنة معمارية اللعب الجماعي](research/MULTIPLAYER_ARCHITECTURE_BENCHMARK_2026-12-01.md)
- [خطة الشريحة التجريبية](prototype/VERTICAL_SLICE_PLAN.md)
- [عقد مضيف المباراة الموثوق](prototype/TRUSTED_MATCH_HOST_CONTRACT.md)
- [تكامل تشغيل الخادم](architecture/SERVER_RUNTIME_INTEGRATION.md)
- [ملكية الحالة والاستعادة](architecture/STATE_OWNERSHIP_AND_RECOVERY.md)
- [كتالوج سياسات الأوامر الحساسة](security/SENSITIVE_COMMAND_POLICY_CATALOG.md)
- [جرد الاحتفاظ بالحالة](security/STATE_RETENTION_INVENTORY.md)

- [خطة التنفيذ والتكامل الحالية — 2026-12-03](research/CURRENT_EXECUTION_AND_PR_INTEGRATION_PLAN_2026-12-03.md) — لقطة فروع وPRs على SHA محدد، ترتيب دمج إصلاحات Domain المتداخلة، وخطوات إعادة تأسيس Server Runtime وPlaytest والبحث؛ لا تعتمد قرارات منتج أو مزود.

## أدلة F-001 وقرارات التفويض

- [F-001 — كتالوج أوامر Gameplay المقترح](decisions/F-001_COMMAND_CATALOG.md) — Proposed؛ بانتظار موافقة مالك المنتج، ولا يجيز تنفيذ Policies/Handlers.
- [F-001 — جرد أوامر Gameplay والسياسات ومصانع admission](evidence/F-001_INVENTORY.md) — Draft؛ جرد المصدر على SHA المرجعي.
- [F-001 — نموذج تهديد أوامر Gameplay والتفويض](evidence/F-001_THREAT_MODEL.md) — Draft؛ الجهات الفاعلة وسيناريوهات الرفض المطلوبة.

لا يحتوي هذا الفهرس على كتالوج أوامر معتمد؛ موافقة مالك المنتج بوابة منفصلة قبل تنفيذ Policies أو Handlers.


## الجودة والتحقق

- [استراتيجية الاختبارات](quality/TEST_STRATEGY.md)
- [عقد قياس نموذج النقل authoritative](quality/TRANSPORT_PROTOTYPE_MEASUREMENT_CONTRACT.md) — Draft مرتبط بالمهمة #31؛ عقد قياس قابل للتكرار، وليس اختياراً لمكتبة نقل أو دليلاً على جاهزية الإنتاج.
- [مصفوفة CI الفعلية](quality/CI_MATRIX.md) — مطابقة لملفات Workflows المتتبعة على SHA اللقطة.
- [خطة تكافؤ Python وC#](quality/PARITY_PLAN.md) — تغطية عامة ما زالت Planned؛ PR #114 أضاف مقارنة مباشرة لسيناريو Domain واحد فقط.
- [مقترح عقد التكافؤ العابر للغات — 2026-12-07](quality/PARITY_CONTRACT_PROPOSAL_2026-12-07.md) — PROPOSED؛ fixture أولي ولا يغطي جميع الانتقالات.
- [تقرير تشغيل مقارنة C# وPython — 2026-12-07](quality/PYTHON_CSHARP_PARITY_REPORT_2026-12-07.md) — نجح fixture واحد في CI على SHA `f0c5763147c0c83783e32dbc264b99650b6440b8`؛ التكافؤ العام غير مثبت.
- [نموذج تهديدات الشبكة — 2026-12-07](security/NETWORK_THREAT_MODEL_2026-12-07.md) — يميز primitives الموجودة عن Host/transport/auth غير المنفذة.
- [قائمة تدقيق سلسلة التوريد — 2026-12-07](security/SUPPLY_CHAIN_CHECKLIST_2026-12-07.md) — قائمة تحقق، وليست شهادة أمنية.
- [ملاحظات RIP المحلية — 2026-12-07](quality/PLAYTEST_RIP_NOTES_2026-12-07.md) — أسئلة تصميمية؛ ليست نتائج لعب بشري.
- [تدقيق ما قبل بوابة التكافؤ Python ↔ C# — 2026-11-30](quality/PYTHON_CSHARP_PARITY_AUDIT_2026-11-30.md) — PRE-FLIGHT / NO-GO تاريخي قبل PR #114؛ لا يصف حالة المقارنة الحالية.
- [بحث المنتديات والمشاريع المشابهة — 2026-12-04](research/FORUM_RESEARCH_AND_EXECUTION_BLUEPRINT_2026-12-04.md) — PROPOSED؛ مرجع بحث فقط. PR #51 مغلق وليس مرجع التنفيذ الحالي؛ ولا يمنح هذا البحث اعتماداً لخطة تنفيذ.
- [تدقيق حتمية محاكاة اللعب — 2026-11-30](quality/PLAYTEST_DETERMINISM_PREFLIGHT_2026-11-30.md) — يفصل result عن run metadata ويغطي same-seed في PR #19؛ تحقق runtime مربوط بفحوص SHA المحدد فقط، ولا يثبت parity أو human playtest.
- [مراجعة عيوب Domain والإصلاحات — 2026-11-25](quality/DOMAIN_DEFECT_REVIEW_2026-11-25.md)
- [مصالحة تقرير الفحص العميق الأرشيفي مع المصدر الحي — 2026-11-26](quality/DEEP_AUDIT_ARCHIVE_CROSSCHECK_2026-11-26.md)
- [خطة اختبار اللعب البشري](quality/PLAYTEST_PLAN.md)
- [تدقيق ما قبل حتمية محاكاة اللعب — 2026-11-30](quality/PLAYTEST_DETERMINISM_PREFLIGHT_2026-11-30.md) — PRE-FLIGHT؛ مراجعة ساكنة لقابلية إعادة الإنتاج، ولا تدّعي تحققاً وقت التشغيل.
- [نموذج توثيق أدلة جلسة اللعب البشرية](quality/PLAYTEST_EVIDENCE_TEMPLATE.md)
- [مراجعة مخاطر التوازن](quality/BALANCE_RISK_REVIEW.md)
- [افتراضات سياسة تصويت البوتات في المحاكي — 2026-12-07](quality/BOT_VOTING_ASSUMPTIONS_2026-12-07.md) — PROPOSED؛ يوثق سلوك البوتات المنفذ في `tools/balance_simulator/simulate.py` ويثبته اختبار انحدار في CI؛ توزيعات النتائج تبقى غير صالحة كدليل توازن.
- [ميزانية الأداء المقترحة](quality/PERFORMANCE_BUDGET.md)
- [بروتوكول قياس الأداء](quality/PERFORMANCE_TEST_PROTOCOL.md)
- [توافق الأجهزة](quality/DEVICE_COMPATIBILITY.md)
- [خطة اختبار الأمن](quality/SECURITY_TEST_PLAN.md)
- [نتائج التحقق المؤرخة 2026-11-23](quality/VERIFICATION_SCOPE_NOTE_2026-11-23.md)
- [نتائج التحقق التاريخية 2026-11-21](quality/VERIFICATION_SCOPE_NOTE_2026-11-21.md)
- [سجل تحقق 2026-11-20 التاريخي](quality/VERIFICATION_2026-11-20.md)

اختبار `test_parity.py` يتحقق من محاكي Python فقط. أضاف PR #114 مساراً منفصلاً يشغّل سيناريو Domain واحداً في C# وPython ويقارن snapshots عبر comparator؛ يظل نطاقه fixture واحداً ولا يثبت تكافؤ كل القواعد أو المحاكي أو الأداء الشبكي. وتشغيلات `run_sessions.py` محاكاة آلية لا تحل محل جلسات اللعب البشرية. كل نتيجة تحقق مقيدة بالـSHA والبيئة والتشغيل الذي أنتجها.

## الأمن والخصوصية

- [معمارية الأمن — أهداف مقترحة](security/SECURITY_ARCHITECTURE.md)
- [نموذج التهديد](security/THREAT_MODEL.md)
- [حدود الثقة](security/TRUST_BOUNDARIES.md)
- [حالة الأمان التاريخية](security/SECURITY_STATUS.md) — لقطة مؤرخة وليست حالة حية.
- [خطة فحص تاريخ Git](security/GIT_HISTORY_SCAN_PLAN.md) — Planned؛ لم يُنفذ المسح الكامل.
- [إدارة الأسرار](security/SECRETS_MANAGEMENT.md)
- [خصوصية البيانات — توجيه مقترح](security/DATA_PRIVACY.md)
- [الاستجابة للحوادث — خطة مقترحة](security/INCIDENT_RESPONSE.md)

في فحص 2026-12-19 تعذرت قراءة قوائم Dependabot وCode Scanning وSecret Scanning بسبب 403؛ لذلك لا يثبت غياب التنبيهات أو خلوها. إعداد Dependabot vulnerability alerts وautomated security fixes مفعّل، لكن ذلك لا يكشف محتوى القوائم. لا توجد في هذه الوثائق قناة إفصاح أو SLA مؤكدة ما لم تُحدّد وتُعتمد صراحةً؛ راجع [سجل الحالة التشغيلية](operations/REPOSITORY_STATE_2026-12-19.md).

## التشغيل والتكامل

- [المصالحة مع المستودع الحي](operations/RECONCILIATION_2026-11-21.md)
- [مصالحة التوثيق والحوكمة — 2026-11-25](operations/RECONCILIATION_2026-11-25.md)
- [سجل إصلاح التوثيق والحوكمة — 2026-11-26](operations/RECONCILIATION_2026-11-26.md)
- [تقرير مصالحة الأرشيفات المرفوعة وخطة التحقيق — 2026-11-26](operations/ARCHIVE_RECONCILIATION_2026-11-26.md)
- [المرحلة 8: مصالحة MASTER UNIFIED — 2026-11-26](operations/ARCHIVE_RECONCILIATION_STAGE8_MASTER_UNIFIED_2026-11-26.md)
- [تقدم المصالحة على مستوى الملفات — 2026-11-26](operations/FILE_LEVEL_RECONCILIATION_PROGRESS_2026-11-26.md)
- [استكمال مصالحة الأرشيفات — المراحل 5–7](operations/ARCHIVE_RECONCILIATION_STAGES_5_7_2026-11-26.md)
- [تصحيح تداخل جرد الأرشيفات — 2026-11-26](operations/ARCHIVE_INVENTORY_CORRECTION_2026-11-26.md)
- [تحقق CI وCodeQL على SHA c8250e7 — 2026-11-26](operations/CI_RECONCILIATION_C8250E7_2026-11-26.md)
- [المرحلة 9 — مصالحة MASTER UNIFIED مع main الحالي — 2026-11-26](operations/ARCHIVE_RECONCILIATION_STAGE9_MASTER_UNIFIED_LIVE_CROSSCHECK_2026-11-26.md)
- [المرحلة 10 — جرد حزمة FINAL-verified والتحقق من manifest — 2026-11-26](operations/ARCHIVE_RECONCILIATION_STAGE10_FINAL_VERIFIED_INVENTORY_2026-11-26.md)
- [المرحلة 11 — تدقيق حزمة FINAL-upload-package وتحذير تعليمات الرفع القديمة — 2026-11-26](operations/ARCHIVE_RECONCILIATION_STAGE11_FINAL_UPLOAD_PACKAGE_2026-11-26.md)
- [المرحلة 12 — تدقيق AI Documentation Toolkit وتصنيف النسخ القديمة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE12_AI_TOOLKIT_CLEANUP_2026-11-27.md)
- [المرحلة 13 — جرد CostOfStaying.zip ومصالحة مراجع الحزمة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE13_COSTOFSTAYING_ZIP_2026-11-27.md)
- [المرحلة 14 — تحقق تحليل.zip وتصنيف حزمة المرحلة الأولى — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE14_TAHLIL_ZIP_2026-11-27.md)
- [المرحلة 15 — جرد ملفات لعبة.zip والتحقق من عدم تكرار الفهرس — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE15_GAME_ARCHIVE_2026-11-27.md)
- [المرحلة 16 — إعادة بناء جرد main الحي عند رأس 27 نوفمبر — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE16_LIVE_MAIN_SNAPSHOT_2026-11-27.md)
- [المرحلة 17 — مطابقة Git blob لعينة من الأرشيف مع main — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE17_ARCHIVE_LIVE_BLOB_CROSSWALK_2026-11-27.md)
- [المرحلة 18 — مطابقة Git blob لملفات الاختبارات مع الأرشيف — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE18_TESTS_BLOB_CROSSWALK_2026-11-27.md)
- [المرحلة 19 — جرد مسارات المصدر الأرشيفية القديمة وتعدد نسخ المشاريع — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE19_SOURCE_BLOB_CROSSWALK_2026-11-27.md)
- [المرحلة 20 — تقاطع مسارات الوثائق الأرشيفية مع main — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE20_DOCS_PATH_CROSSWALK_2026-11-27.md)
- [المرحلة 21 — مطابقة Git blob للوثائق المشتركة مع الأرشيف — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE21_DOCS_BLOB_CROSSWALK_2026-11-27.md)
- [المرحلة 22 — مصالحة حوكمة الأرشيف وقرارات ADR المتنافسة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE22_GOVERNANCE_ADR_TRIAGE_2026-11-27.md)
- [المرحلة 23 — فرز تقارير التدقيق والتحقق الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE23_AUDIT_EVIDENCE_TRIAGE_2026-11-27.md)
- [المرحلة 24 — مصالحة سجلات محاكاة اللعب الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE24_SIMULATED_PLAYTEST_TRIAGE_2026-11-27.md)
- [المرحلة 25 — فرز خطط التنفيذ والمعمارية وحزم الرفع التاريخية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE25_ROADMAP_ARCHITECTURE_TRIAGE_2026-11-27.md)
- [المرحلة 26 — مصالحة ملفات الأرشيف التاريخية ولقطات المستودع القديمة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE26_LEGACY_ARCHIVE_TRIAGE_2026-11-27.md)
- [المرحلة 27 — مطابقة أدوات المشروع وفرز الأدوات الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE27_TOOLS_CROSSWALK_2026-11-27.md)
- [المرحلة 28 — مطابقة إعدادات GitHub وWorkflows الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE28_GITHUB_CONFIG_CROSSWALK_2026-11-27.md)
- [المرحلة 29 — مطابقة ملفات الجذر وإعدادات البناء العامة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE29_ROOT_CONFIG_CROSSWALK_2026-11-27.md)
- [المرحلة 30 — مراجعة دلالية لاختبارات Core القديمة الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE30_LEGACY_TEST_COVERAGE_2026-11-27.md)
- [المرحلة 31 — إغلاق مطابقة محتوى ملفات المصدر مع الأرشيف — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE31_SOURCE_FULL_BLOB_CROSSWALK_2026-11-27.md)
- [المرحلة 32 — مراجعة فروق محتوى اختبارات Domain الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE32_DOMAIN_TEST_SEMANTIC_CROSSWALK_2026-11-27.md)
- [المرحلة 33 — مصفوفة المصالحة الشاملة للمسارات الأرشيفية مع main — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE33_GLOBAL_PATH_CROSSWALK_2026-11-27.md)
- [المرحلة 34 — استخراج ضوابط CI الناضجة من الأرشيف ومقارنتها بالـWorkflows الحية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE34_CI_GUARDRAILS_SALVAGE_2026-11-27.md)
- [المرحلة 35 — مصالحة متطلبات التتبع الأرشيفية مع خريطة المتطلبات الحية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE35_REQUIREMENT_TRACEABILITY_SALVAGE_2026-11-27.md)
- [المرحلة 36 — مراجعة salvage لوثائق الأمن والخصوصية الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE36_SECURITY_DOCS_SALVAGE_2026-11-27.md)
- [المرحلة 37 — مراجعة salvage لوثائق الجودة والأداء واللعب الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE37_QUALITY_DOCS_SALVAGE_2026-11-27.md)
- [المرحلة 38 — مراجعة salvage لوثائق المعمارية والشبكة الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE38_ARCHITECTURE_DOCS_SALVAGE_2026-11-27.md)
- [المرحلة 39 — مراجعة salvage لوثائق أنظمة اللعب الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE39_GAME_SYSTEMS_SALVAGE_2026-11-27.md)
- [المرحلة 40 — تدقيق أصل الاستيراد وملف IMPORT_MANIFEST التاريخي — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE40_IMPORT_PROVENANCE_REVIEW_2026-11-27.md)
- [المرحلة 41 — سجل موحد لمرشحات الاستفادة من الأرشيف — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE41_SALVAGE_CANDIDATE_REGISTER_2026-11-27.md)
- [المرحلة 42 — إصلاح RequestId الفارغ في Suffering Transfer — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE42_TRANSFER_REQUEST_ID_FIX_2026-11-27.md)
- [المرحلة 43 — تصحيح اختبار RequestId وتدقيق حدود الثقة للمسافة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE43_TRANSFER_FIXTURE_AND_TRUST_BOUNDARY_2026-11-27.md)
- [المرحلة 44 — مطابقة أجسام الاختبارات وAssertions لملفات Domain الخمسة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE44_DOMAIN_TEST_BODY_ASSERTION_CROSSWALK_2026-11-27.md)
- [المرحلة 45 — مراجعة أجسام اختبارات Core القديمة مقابل Domain الحي — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE45_LEGACY_CORE_TEST_BODY_CROSSWALK_2026-11-27.md)
- [المرحلة 46 — مراجعة أدوات الأرشيف غير الموجودة في main — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE46_LEGACY_TOOLING_SALVAGE_2026-11-27.md)
- [المرحلة 47 — مراجعة إعدادات GitHub والقوالب الأرشيفية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE47_GITHUB_CONFIG_TEMPLATES_SALVAGE_2026-11-27.md)
- [المرحلة 48 — إغلاق فجوة تصويت Spirit وتقوية اختبارات النقل — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE48_SPIRIT_AND_TRANSFER_TEST_STRENGTHENING_2026-11-27.md)
- [المرحلة 49 — إغلاق تقاطع مسارات الوثائق الأرشيفية وتصنيف جميع المسارات غير الحية — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE49_DOCS_ARCHIVE_ONLY_COVERAGE_2026-11-27.md)
- [المرحلة 50 — مصفوفة إغلاق المسارات الأرشيفية غير المنقولة على مستوى المستودع — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE50_GLOBAL_ARCHIVE_PATH_CLOSURE_2026-11-27.md)
- [المرحلة 51 — مصالحة ميثاق وتصميم وقواعد اللعبة والمسرد — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE51_GAME_DESIGN_GLOSSARY_SALVAGE_2026-11-27.md)
- [المرحلة 52 — إضافة فحوص ثابتة لسلامة GitHub Actions — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE52_WORKFLOW_HYGIENE_TESTS_2026-11-27.md)
- [المرحلة 53 — تحديث سجل الأدلة التشغيلية والتحقق على SHA حديث — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE53_CURRENT_SHA_CI_EVIDENCE_2026-11-27.md)
- [المرحلة 54 — قراءة إعدادات حماية GitHub وحدود صلاحيات التكامل — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE54_GITHUB_SETTINGS_READONLY_2026-11-27.md)
- [المرحلة 55 — تدقيق قابلية تعديل حالة Domain وحدود الاحتفاظ — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE55_DOMAIN_MUTABILITY_RETENTION_REVIEW_2026-11-27.md)
- [المرحلة 56 — توضيح دلالات التصويت وCollapse catch-up — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE56_VOTE_COLLAPSE_SEMANTICS_2026-11-27.md)
- [المرحلة 57 — تصحيح تعليقات حدود الثقة والساعة والأحداث في Domain — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE57_DOMAIN_TRUST_BOUNDARY_DOCS_2026-11-27.md)
- [المرحلة 58 — مصفوفة توافق Domain/Core قبل أي ترحيل — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE58_DOMAIN_CORE_COMPATIBILITY_MATRIX_2026-11-27.md)
- [المرحلة 59 — إنشاء سجل مركزي للقرارات المفتوحة وبوابات الاعتماد — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE59_OPEN_DECISION_REGISTER_2026-11-27.md)
- [المرحلة 60 — مطابقة عقود ADR الأرشيفية 008–020 مع Core الحي — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE60_LEGACY_CORE_ADR_COVERAGE_2026-11-27.md)
- [المرحلة 61 — مراجعة backpressure وتنظيف جلسات Core — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE61_CORE_QUEUE_CLEANUP_REVIEW_2026-11-27.md)
- [المرحلة 62 — تقوية اختبارات فشل التفويض والتحقق بعد dequeue — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE62_FAIL_CLOSED_DEQUEUE_TESTS_2026-11-27.md)
- [المرحلة 63 — تحديث أدلة CI بعد اختبارات post-dequeue — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE63_CI_EVIDENCE_REFRESH_2026-11-27.md)
- [المرحلة 64 — مراجعة حدود السعة والاحتفاظ في Core — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE64_CORE_CAPACITY_RETENTION_REVIEW_2026-11-27.md)
- [المرحلة 65 — التحقق من عزل match scope في CoreComposition — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE65_CORECOMPOSITION_SCOPE_ISOLATION_2026-11-27.md)
- [المرحلة 66 — مراجعة دورة حياة Session وسياسة إعادة الاتصال — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE66_SESSION_RECONNECT_BOUNDARY_2026-11-27.md)
- [المرحلة 67 — مراجعة حدود المصادقة والجلسات Pending — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE67_AUTH_PENDING_SESSION_BOUNDARY_2026-11-27.md)
- [المرحلة 68 — مراجعة ترتيب command ingress وحدود الثقة — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE68_COMMAND_INGRESS_TRUST_CHAIN_2026-11-27.md)
- [المرحلة 69 — مصالحة نموذج التهديد وخطة الاختبار الأمني مع التنفيذ — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE69_SECURITY_DOCS_IMPLEMENTATION_CROSSWALK_2026-11-27.md)
- [المرحلة 70 — تحديث أدلة CI وCodeQL على رأس main الحالي — 2026-11-27](operations/ARCHIVE_RECONCILIATION_STAGE70_CURRENT_HEAD_CI_EVIDENCE_2026-11-27.md)
- [ملحق المرحلة 8 — مقارنة MASTER UNIFIED مع main وتحصين ignore — 2026-11-26](operations/ARCHIVE_RECONCILIATION_STAGE8_MAIN_CROSSCHECK_2026-11-26.md)
- [أدوات GitHub وحالة CI والأمن](operations/GITHUB_TOOLING.md)
- [خريطة الأدوات والفجوات](operations/TOOLING_MAP.md)
- [النسخ الاحتياطي والاستعادة — خطة مستقبلية](operations/BACKUP_AND_RECOVERY.md)
- [المراقبة والتسجيل — تصور مستقبلي](operations/MONITORING_AND_LOGGING.md)
- [تكامل Unity وCI المحمول — غير منفذ](operations/UNITY_MOBILE_CI.md)
- [تقرير الدمج الوثائقي المؤرخ](operations/MAIN_DOCUMENTATION_MERGE_2026-11-23.md)

## الأرشيف التاريخي

- [تنبيه الأرشيف وحدود سلطته](archive/README.md)
- [جرد مصادر ZIP وحدود التحقق](archive/SOURCE_ARCHIVE_INVENTORY.md)
- [جرد ملفات main الحية — لقطة 2026-11-26](archive/LIVE_MAIN_FILE_INVENTORY_2026-11-26.tsv)
- [جرد ملفات main الحية المحدّث — لقطة c4d333، 2026-11-26](archive/LIVE_MAIN_FILE_INVENTORY_2026-11-26_C4D333.tsv)

ملفات `docs/archive/` مواد تاريخية لا تمثل سياسة نافذة أو دليلاً على حالة `main` الحالية. لا تُستورد سجلات ADR منها إلى `docs/adr/` دون مراجعة وقرار موثق.

## Audit baseline and execution controls

- [Repository inventory](audit/repository-inventory.md)
- [Build and test baseline](audit/build-baseline.md)
- [Framework audit](audit/framework-audit.md)
- [Dependency audit](audit/dependency-audit.md)
- [Test audit](audit/test-audit.md)
- [CI audit](audit/ci-audit.md)
- [Documentation audit](audit/documentation-audit.md)
- [Architecture baseline](audit/architecture-baseline.md)
- [Initial risk register](audit/risk-register-initial.md)
- [Baseline summary and Phase 0 decision](audit/baseline-summary.md)
- [Findings review](audit/findings-review.md)
- [Findings approval](audit/findings-approval.md)
- [Approved work register](audit/approved-work-items.md)
- [Execution scope and change safety](audit/execution-scope.md)
- [Success metrics](audit/success-metrics.md)
- [Rollback validation](audit/rollback-validation.md)
- [Backup baseline](audit/backup-baseline.md)
- [Change impact matrix](audit/change-impact-matrix.md)
- [Execution readiness / Go-No-Go](audit/execution-readiness.md)


## مراجعة هندسية خارجية ومصادر متخصصة

- [ملاحظات المراجعة الهندسية والمصادر الأولية — 2026-12-07](architecture/EXTERNAL_ENGINEERING_REVIEW_NOTES_2026-12-07.md) — بحث استشاري في تنفيذ single-writer، bounded channels/backpressure، حدود Domain aggregates، idempotency، وبوابات المراجعة البشرية؛ لا يمثل اعتماد ADR أو مراجعة بشرية مستقلة.
