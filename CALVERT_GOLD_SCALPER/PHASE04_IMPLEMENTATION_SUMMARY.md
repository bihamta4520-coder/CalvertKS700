# Phase 04 Implementation Summary

**تاریخ تکمیل:** 2026-12-01  
**وضعیت:** تکمیل شده (منتظر کامپایل و تست)

---

## خلاصه کار انجام شده

### 1. ایجاد فایل Entry/Exit Logic Manager

**فایل جدید:** `Include/Calvert/EntryExitLogic.mqh`

این فایل حاوی کلاس `CEntryExitLogic` است که تمام منطق تصمیم‌گیری Phase 04 را متمرکز می‌کند:

#### ساختارها:
- **EntryDecision:** تصمیم نهایی ورود (should_enter, direction, prices, score, quality_assessment, decision_reason)
- **ExitDecision:** تصمیم نهایی خروج (should_exit, exit_reason, exit_price)

#### توابع اصلی:
- **EvaluateEntry():** ارزیابی کامل شرایط ورود
  - محدودیت زمانی بین سیگنال‌ها (rate limiting)
  - دریافت سیگنال از SignalAggregator
  - بررسی امتیاز حداقل (SIGNAL_MIN_SCORE)
  - بررسی تناقض جهتی
  - اعتبارسنجی Risk Guardian
  - بررسی spread
  - محاسبه کیفیت سیگنال (HIGH_QUALITY, GOOD_QUALITY, ACCEPTABLE)
  - لاگ کامل تصمیم با دلایل

- **EvaluateExit():** ارزیابی کامل شرایط خروج
  - Stop Loss Hit detection
  - Take Profit Hit detection
  - Signal Reversal detection (سیگنال معکوس با score بالا)
  - Trailing Stop (optional, با ATR)
  - Time-based Exit (بعد از 4 ساعت، فقط اگر در ضرر باشد)
  - لاگ کامل تصمیم با دلایل

#### ویژگی‌های کلیدی:
- **Rate Limiting:** حداقل 60 ثانیه بین تلاش‌های ورود
- **Consecutive Rejection Tracking:** شمارش تعداد رد شدن‌های متوالی
- **Trailing Stop Support:** فاصله 1.5 ATR (قابل تنظیم)
- **Quality Assessment:** ارزیابی کیفیت سیگنال در سه سطح
- **Detailed Logging:** لاگ جامع با جدول‌های خوانا

---

### 2. اتصال به Main EA

**فایل تغییر یافته:** `Experts/Calvert_Gold_Scalper.mq5`

#### تغییرات:
1. **Include:** افزودن `#include "../Include/Calvert/EntryExitLogic.mqh"`
2. **Global Instance:** افزودن `CEntryExitLogic g_entry_exit_logic;`
3. **OnInit():** افزودن `g_entry_exit_logic.Init();`
4. **ProcessTradingSignals():** بازنویسی کامل با استفاده از `EvaluateEntry()` و `ManageOpenPositions()`
5. **ManageOpenPositions():** تابع جدید برای مدیریت خروج از پوزیشن‌های باز با `EvaluateExit()`
6. **ValidateSignal():** پیاده‌سازی کامل با 9 لایه اعتبارسنجی

#### لایه‌های اعتبارسنجی ValidateSignal():
1. Basic validity check
2. Score threshold (>= Inp_MinSignalScore)
3. Direction validation (BUY/SELL)
4. Price validation (> 0)
5. Stop Loss / Take Profit logic (BUY: SL < Entry < TP, SELL: TP < Entry < SL)
6. Risk:Reward ratio (>= 1.5)
7. Spread check (normal spread required)
8. Stop level compliance (distance >= broker's stop level)
9. Time validity (signal age < 10 seconds)

---

### 3. منطق Entry Decision (EvaluateEntry)

```
┌─────────────────────────────────────┐
│   دریافت زمان فعلی                 │
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   بررسی Rate Limit (60s)           │◄─── REJECT: Too soon
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   دریافت سیگنال از Aggregator      │
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   بررسی اعتبار سیگنال              │◄─── REJECT: Invalid signal
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   بررسی امتیاز (>= MIN_SCORE)      │◄─── REJECT: Score too low
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   بررسی تناقض جهتی                 │◄─── REJECT: Conflict detected
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   اعتبارسنجی Risk Guardian          │◄─── REJECT: Risk validation failed
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   بررسی Spread                      │◄─── REJECT: Spread abnormal
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   ✓ Entry Approved                  │
│   - Set prices (Entry/SL/TP)        │
│   - Calculate quality               │
│   - Build detailed reasoning        │
│   - Log decision                    │
└─────────────────────────────────────┘
```

---

### 4. منطق Exit Decision (EvaluateExit)

```
┌─────────────────────────────────────┐
│   بررسی وجود Position               │◄─── ERROR: Position not found
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   دریافت اطلاعات Position           │
│   (Open, SL, TP, Type)              │
└──────────┬──────────────────────────┘
           │
           ▼
┌─────────────────────────────────────┐
│   بررسی Stop Loss Hit               │──► EXIT: STOP_LOSS_HIT
└──────────┬──────────────────────────┘
           │ No
           ▼
┌─────────────────────────────────────┐
│   بررسی Take Profit Hit             │──► EXIT: TAKE_PROFIT_HIT
└──────────┬──────────────────────────┘
           │ No
           ▼
┌─────────────────────────────────────┐
│   بررسی Signal Reversal             │──► EXIT: SIGNAL_REVERSAL
│   (counter-signal با score >= 80)   │    (if strong opposite signal)
└──────────┬──────────────────────────┘
           │ No
           ▼
┌─────────────────────────────────────┐
│   بررسی Trailing Stop               │──► EXIT: TRAILING_STOP_HIT
│   (1.5 ATR distance)                │    (if enabled & hit)
└──────────┬──────────────────────────┘
           │ No
           ▼
┌─────────────────────────────────────┐
│   بررسی Time Exit                   │──► EXIT: TIME_EXIT
│   (> 4 hours و در ضرر)              │    (if held too long)
└──────────┬──────────────────────────┘
           │ No
           ▼
┌─────────────────────────────────────┐
│   HOLD: نگه داری Position            │
└─────────────────────────────────────┘
```

---

### 5. نمونه خروجی Diagnostic

#### نمونه Entry Approval:
```
═══════════════════════════════════════════════════════════
PHASE 04 ENTRY DECISION:
  Time: 2026.12.01 08:15:30
  Should Enter: YES
  Direction: SIGNAL_BUY
  Entry Price: 2635.45
  Stop Loss: 2633.20
  Take Profit: 2639.95
  Final Score: 85
  Quality: HIGH_QUALITY
  Reason: ENTRY_APPROVED: Trend pullback + liquidity confluence | Strategic=75 | Tactical=80 | Seconds=70 | Final=85 | Quality=HIGH_QUALITY
  Consecutive Rejections: 0
═══════════════════════════════════════════════════════════
```

#### نمونه Entry Rejection:
```
═══════════════════════════════════════════════════════════
PHASE 04 ENTRY DECISION:
  Time: 2026.12.01 08:16:45
  Should Enter: NO
  Reason: REJECT: Score too low (45 < 60)
  Consecutive Rejections: 3
═══════════════════════════════════════════════════════════
```

#### نمونه Exit Decision:
```
═══════════════════════════════════════════════════════════
PHASE 04 EXIT DECISION:
  Ticket: 123456789
  Time: 2026.12.01 08:30:15
  Should Exit: YES
  Reason: TAKE_PROFIT_HIT
  Exit Price: 2639.95
  Profit/Loss: 125.50 USD
═══════════════════════════════════════════════════════════
```

---

### 6. قفل‌های ایمنی (بدون تغییر)

**تأیید مستقیم از سورس کد:**

```cpp
// Include/Calvert/Config.mqh (lines 13-15)
#define LIVE_ENABLED                 false
#define REAL_TRADING_AUTHORIZED      false
#define PRODUCTION_DEPLOYMENT        false
```

**وضعیت:** ✅ **تمام قفل‌ها FALSE هستند**

**هیچ تغییری در این فایل انجام نشده است.**

---

### 7. فایل‌های تغییر یافته

1. ✅ **EntryExitLogic.mqh** (جدید - 416 خط)
2. ✅ **Calvert_Gold_Scalper.mq5** (تغییر یافته)
   - افزودن include
   - افزودن global instance
   - تغییر OnInit()
   - بازنویسی ProcessTradingSignals()
   - افزودن ManageOpenPositions()
   - تکمیل ValidateSignal()

---

### 8. فایل‌های Phase 03 (بدون تغییر در Phase 04)

فایل‌های زیر در Phase 03 تکمیل شده‌اند و در Phase 04 تغییری نیافته‌اند:
- ✅ StrategicEngine.mqh
- ✅ TacticalEngine.mqh
- ✅ SecondsEngine.mqh
- ✅ SignalAggregator.mqh

این موتورها سیگنال‌های خود را تولید می‌کنند و `CEntryExitLogic` آنها را از طریق `SignalAggregator` دریافت و ارزیابی می‌کند.

---

## تفاوت‌های کلیدی Phase 03 vs Phase 04

| جنبه | Phase 03 | Phase 04 |
|------|----------|----------|
| **هدف** | شناسایی شرایط بازار | تصمیم‌گیری ورود/خروج |
| **خروجی** | سیگنال‌های BUY/SELL با score | تصمیم نهایی: Enter/Reject/Exit |
| **اعتبارسنجی** | بررسی داده‌های تکنیکال | بررسی Risk, Spread, Timing |
| **Logic Location** | داخل موتورهای سیگنال | متمرکز در EntryExitLogic |
| **تعداد سیگنال** | چندین سیگنال ممکن | یک تصمیم نهایی |
| **Rejection Tracking** | ندارد | دارد (consecutive rejections) |
| **Exit Management** | ندارد | دارد (5 شرط خروج) |

---

## آمار کد Phase 04

- **فایل‌های جدید:** 1 (EntryExitLogic.mqh)
- **فایل‌های تغییر یافته:** 1 (Calvert_Gold_Scalper.mq5)
- **خطوط کد جدید:** ~600 خط
- **توابع جدید:**
  - `EvaluateEntry()` - Entry decision logic
  - `EvaluateExit()` - Exit decision logic
  - `LogEntryDecision()` - Entry logging
  - `LogExitDecision()` - Exit logging
  - `ManageOpenPositions()` - Position management loop
  - `ValidateSignal()` - 9-layer validation

---

## مراحل باقی‌مانده

### کارهای فنی:
1. ⏳ **کامپایل:** نیاز به اصلاح مسیر MetaEditor یا کامپایل دستی
2. ⏳ **تست Static:** بررسی logic flows بدون اجرا
3. ⏳ **تست Strategy Tester:** اجرا در محیط backtest (اگر امکان‌پذیر باشد)

### مستندات:
1. ⏳ **PHASE04_FINAL_REVIEW.md** - بررسی نهایی و نتیجه‌گیری
2. ⏳ **PHASE04_FINAL_DIFF.txt** - diff کامل تغییرات
3. ⏳ **compile_phase04_final.log** - لاگ کامپایل نهایی

---

## نتیجه‌گیری

Phase 04 از نظر کد کامل شده است:
- ✅ Entry Logic پیاده‌سازی شد
- ✅ Exit Logic پیاده‌سازی شد
- ✅ Validation Layers کامل شد
- ✅ Diagnostic Logging افزوده شد
- ✅ Safety Locks حفظ شدند
- ✅ Main EA به EntryExitLogic متصل شد

**منتظر کامپایل و تست هستیم.**

---

**نکات مهم:**
- هیچ OrderSend() واقعی فعال نشده است
- تمام تصمیمات فقط لاگ می‌شوند (SIMULATION ONLY)
- سه قفل ایمنی همچنان false هستند
- سیستم آماده Phase 05 است (Order Execution)
