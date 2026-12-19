---
name: dotnet-verification-loop
description: حلقة تحقق .NET حتمية لمشروع CostOfStaying: بناء واختبار Domain/Core/Host وتشغيل parity قبل وصف أي تغيير بأنه مكتمل. استخدمها بعد كل تعديل في src/ أو tests/ أو tools/.
---

# حلقة التحقق .NET (CostOfStaying)

## القاعدة
لا تُعلن اكتمال أي تغيير في الكود قبل تنفيذ هذه الحلقة فعلياً وتسجيل نتائج كل أمر.

## الخطوات

1. حدد ما تغير (Domain أم Core أم Host أم Server Runtime أم Python).
2. شغّل من جذر المستودع:

   ```bash
   dotnet restore CostOfStaying.sln
   dotnet build CostOfStaying.sln --configuration Release --no-restore
   dotnet test CostOfStaying.sln --configuration Release --no-build
   python3 tools/balance_simulator/test_parity.py
   ```

3. إذا لمس Core، شغّل من `tests/CostOfStaying.Core.Tests/`:

   ```bash
   dotnet test CostOfStaying.Core.Tests.csproj
   ```

4. إذا لمست اختبارات parity أو `ParityRunner` أو `MatchSim`، أعد سيناريوهات
   `tests/parity/` التسعة وتحقق من بقاء القفل الذهبي (golden-locked).

## الحدود
- SDK 10.0.100 من `global.json` الجذري؛ المكتبات `netstandard2.1`. لا تخلط بينهما.
- نجاح Python محلياً لا يثبت parity مع C# — المقارنة الرسمية في `tests/parity/`.
- لا تسجل نتيجة لم تنفذها. إن تعذر تشغيل أمر، وثّق السبب في تقرير الإنجاز.
