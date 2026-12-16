# CostOfStaying — Brand Asset & Release Workflow

## Purpose
إدارة أصول الهوية والمواد التسويقية دون الخلط بينها وبين حالة تنفيذ اللعبة أو جاهزيتها للإنتاج.

## Workflow
1. INTAKE: حفظ المصدر وتاريخ التسليم واسم المورد وحقوق الاستخدام.
2. INVENTORY: جرد النوع والأبعاد والشفافية والألوان وSHA-256.
3. REVIEW: مراجعة تصميمية وفنية وحقوقية.
4. APPROVAL: موافقة مالك العلامة والمنتج كتابةً.
5. EXPORT: تجهيز SVG/PNG/Android/iOS/Store assets بحسب المنصات المعتمدة.
6. INTEGRATION: إدخال الأصول في التطبيق عند وجود مشروع المنصة.
7. VALIDATION: فحص العرض والأداء والبناء على الأجهزة الفعلية.
8. RELEASE: ربط كل مجموعة أصول بإصدار وmanifest وSHA-256.
9. ARCHIVE: حفظ ملفات المصدر والتصدير وسجل التغييرات.

## Proposed repository layout
```
docs/brand/
  BRAND_HANDOFF_AR.md
  RELEASE_AND_ASSET_WORKFLOW.md
  ASSET_REGISTER.csv
  approvals/
  references/
```
لا تنشئ مجلدات فارغة. أضف مجلدات التنفيذ فقط بعد استلام الملفات المعتمدة. لا تضمّن خطوطاً أو صوراً خارجية قبل التحقق من ترخيص إعادة التوزيع.

## Asset register fields
`asset_id,path,product,variant,format,width,height,color_space,alpha,source,license,approval_status,sha256,integrated_commit,notes`

## Quality gates
- مصدر وترخيص موثق لكل أصل.
- ملفات أصلية قابلة للتحرير وليست PNG فقط.
- وضوح في الأحجام الصغيرة وتباين كافٍ.
- عدم وجود أصول مكررة أو غير مستخدمة.
- ربط الملفات بموافقة وSHA-256.
- فحوص التطبيق والمنصات تسجل بشكل منفصل عن اختبارات Domain/Core/Python.

## Human review required
- حقوق العلامة والشعارات والخطوط.
- اعتماد الهوية والمواد التسويقية.
- اعتماد لقطات المتجر والادعاءات.
- أي تغيير في مفاهيم اللعب أو محتوى القصة.

## Branch and release policy
`main` هو خط التكامل الدائم. استخدم فروع عمل قصيرة وPRs للمراجعة. لا تحذف الفروع الموجودة أو تعيد كتابة التاريخ للوصول إلى فرع واحد. يمكن تنظيف الفروع بعد مراجعة PRs والحماية والنسخ المرجعية وموافقة المالك. لا دمج أو نشر تلقائي.
