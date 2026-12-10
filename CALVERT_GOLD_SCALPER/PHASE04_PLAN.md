# Phase 04 Implementation Plan - Entry/Exit Logic

**تاریخ شروع:** 2026-12-01  
**وضعیت:** در حال پیاده‌سازی

---

## هدف Phase 04

پیاده‌سازی کامل منطق تصمیم‌گیری برای ورود و خروج از معاملات بر اساس سیگنال‌های تولید شده توسط موتورهای Phase 03.

---

## محدوده کار

### 1. Entry Logic (ورود به معامله)

**الف) Entry Conditions:**
- بررسی شرایط پیش‌نیاز برای ورود
- تأیید سیگنال از SignalAggregator
- بررسی امتیاز سیگنال (score >= threshold)
- بررسی تناقض‌های جهتی (conflict detection)

**ب) Entry Confirmation:**
- تأیید از Strategic Engine (trend alignment)
- تأیید از Tactical Engine (timing confirmation)
- تأیید از Tick Engines (momentum confirmation)
- بررسی volume و liquidity

**ج) Entry Timing:**
- Pullback depth detection
- Optimal entry point calculation
- Time window validation
- Market condition checks

**د) Entry Execution Logic:**
- تبدیل سیگنال به دستور ورود
- محاسبه entry price دقیق
- محاسبه stop loss
- محاسبه take profit
- محاسبه position size (استفاده از کد موجود)

### 2. Exit Logic (خروج از معامله)

**الف) Exit Conditions:**
- Stop Loss hit
- Take Profit hit
- Trailing Stop activation
- Signal reversal (counter-signal)
- Time-based exit
- Market condition deterioration

**ب) Exit Timing:**
- Partial profit taking
- Position scaling
- Break-even move
- Dynamic exit adjustment

**ج) Exit Strategies:**
- Fixed R:R (Risk:Reward)
- Dynamic TP based on market structure
- Trailing stop based on volatility
- Scale-out at targets

### 3. Signal Management

**الف) Signal Validation:**
- تکمیل ValidateSignal() function
- Multi-layer validation checks
- Risk checks integration
- Spread checks
- Market hours validation

**ب) Signal Conflict Resolution:**
- Directional conflicts
- Multi-engine disagreement
- Priority rules
- Waiting periods

**ج) Signal Rejection Tracking:**
- دلایل رد سیگنال
- آمار rejection
- Diagnostic logging

### 4. Decision Logic Integration

**الف) با Strategic Engine:**
- Trend pullback entry timing
- Liquidity reversal confirmation
- Breakout retest validation

**ب) با Tactical Engine:**
- M1 breakout confirmation
- M1 retest timing
- Mean reversion entry points

**ج) با Seconds Engine:**
- Tick-level entry precision
- Microstructure confirmation
- Velocity-based timing

### 5. Diagnostic & Logging

**الف) Entry Decisions:**
- چرا سیگنال پذیرفته شد
- چرا سیگنال رد شد
- امتیازات هر موتور
- شرایط بازار در زمان تصمیم

**ب) Exit Decisions:**
- دلیل خروج (SL/TP/Signal/Time)
- سود/زیان نهایی
- مدت زمان معامله
- کیفیت اجرا

---

## فایل‌های تحت تأثیر

1. **Calvert_Gold_Scalper.mq5** (main EA)
   - تکمیل ValidateSignal()
   - پیاده‌سازی Entry Decision Logic
   - پیاده‌سازی Exit Decision Logic
   - اتصال به موتورهای Phase 03

2. **StrategicEngine.mqh**
   - تکمیل شرایط دقیق entry در GenerateSignal()
   - افزودن entry confirmation logic
   - افزودن pullback depth calculation

3. **TacticalEngine.mqh**
   - تکمیل شرایط دقیق entry در GenerateSignal()
   - افزودن timing confirmation
   - افزودن breakout validation

4. **SecondsEngine.mqh**
   - تکمیل شرایط دقیق entry در GenerateSignal()
   - افزودن tick-level confirmation
   - افزودن microstructure validation

5. **SignalAggregator.mqh**
   - تکمیل GenerateSignal() logic
   - بهبود conflict resolution
   - افزودن validation layers

6. **Config.mqh**
   - افزودن entry/exit parameters
   - افزودن confirmation thresholds
   - افزودن timing parameters

---

## مراحل پیاده‌سازی

### مرحله 1: Entry Conditions (Strategic Engine)
- [ ] تکمیل GenerateTrendPullbackSignal() با شرایط دقیق
- [ ] تکمیل GenerateLiquidityReversalSignal() با شرایط دقیق
- [ ] تکمیل GenerateBreakoutRetestSignal() با شرایط دقیق
- [ ] افزودن pullback depth calculation
- [ ] افزودن confirmation candle patterns

### مرحله 2: Entry Conditions (Tactical Engine)
- [ ] تکمیل GenerateM1BreakoutSignal() با شرایط دقیق
- [ ] تکمیل GenerateM1RetestSignal() با شرایط دقیق
- [ ] تکمیل GenerateMeanReversionSignal() با شرایط دقیق
- [ ] افزودن timing windows
- [ ] افزودن volume confirmation

### مرحله 3: Entry Conditions (Seconds Engine)
- [ ] تکمیل GenerateVelocityScalpSignal() با شرایط دقیق
- [ ] تکمیل GenerateTickMomentumSignal() با شرایط دقیق
- [ ] تکمیل GenerateMicrostructureSignal() با شرایط دقیق
- [ ] افزودن tick-level validation

### مرحله 4: Signal Aggregator Enhancement
- [ ] تکمیل SelectBestSignal() logic
- [ ] بهبود conflict resolution
- [ ] افزودن multi-layer validation
- [ ] افزودن rejection tracking

### مرحله 5: Main EA Integration
- [ ] تکمیل ValidateSignal()
- [ ] پیاده‌سازی ProcessSignal()
- [ ] پیاده‌سازی ExecuteEntry()
- [ ] پیاده‌سازی ManageExits()

### مرحله 6: Exit Logic
- [ ] پیاده‌سازی CheckStopLoss()
- [ ] پیاده‌سازی CheckTakeProfit()
- [ ] پیاده‌سازی CheckTrailingStop()
- [ ] پیاده‌سازی CheckSignalReversal()
- [ ] پیاده‌سازی CheckTimeBasedExit()

### مرحله 7: Diagnostic & Logging
- [ ] افزودن entry decision logging
- [ ] افزودن exit decision logging
- [ ] افزودن rejection reason logging
- [ ] افزودن performance metrics

### مرحله 8: Testing & Validation
- [ ] کامپایل بدون خطا
- [ ] بررسی logic flows
- [ ] تست با داده‌های نمونه
- [ ] Code review

---

## Safety Rules

✅ **قفل‌های ایمنی باید false بمانند:**
```cpp
#define LIVE_ENABLED                 false
#define REAL_TRADING_AUTHORIZED      false
#define PRODUCTION_DEPLOYMENT        false
```

✅ **هیچ OrderSend واقعی فعال نشود**  
✅ **فقط Diagnostic Mode**  
✅ **تمام تصمیمات لاگ شوند**

---

## نتایج مورد انتظار

پس از تکمیل Phase 04:
- سیگنال‌های BUY/SELL با شرایط دقیق تولید شوند
- تعداد سیگنال‌ها > 0 (در شرایط مناسب بازار)
- همه تصمیمات entry/exit کاملاً مستند باشند
- Rejection reasons واضح باشند
- سیستم آماده برای Phase 05 (Order Execution) باشد

---

**شروع پیاده‌سازی...**
