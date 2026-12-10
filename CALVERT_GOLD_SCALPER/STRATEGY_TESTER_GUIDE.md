# راهنمای اجرای Strategy Tester - CALVERT GOLD SCALPER

## 📋 پارامترهای تست

| پارامتر | مقدار |
|----------|-------|
| **نماد** | `XAUUSD` (یا `GOLD` بسته به بروکر) |
| **تایم‌فریم** | `M1` |
| **مدل تست** | `Real Ticks` (مهم: تیک‌های واقعی) |
| ** بازه زمانی** | حداقل ۱ ماه اخیر (پیشنهاد: ۳ ماه) |
| **فایل EA** | `Calvert_Gold_Scalper.ex5` |
| **حساب** | **Hedging** (تنظیمات: `REQUIRE_HEDGING_ACCOUNT=true`) |
| **لورچ** | پیش‌فرض بروکر (معمولاً 1:100 یا 1:500 برای گُلد) |
| **دپازیت اولیه** | $10,000 (یا دلخواه) |

---

## ⚙️ تنظیمات EA در Strategy Tester

```
Inputs:
  Risk Settings:
    BASE_RISK_PER_TRADE      = 1.0      (٪ ریسک در هر معامله)
    MAX_DAILY_DRAWDOWN       = 5.0      (حداکثر DD روزانه٪)
    MAX_TOTAL_DRAWDOWN       = 10.0     (حداکثر DD کل٪)
    MAX_SPREAD_POINTS        = 30       (حداکثر اسپرد مجاز به پوینت)
    MAX_SPREAD_MULTIPLIER    = 2.0      (مضرب اسپرد نسبت به میانگین)

  Safety Flags (تغییر ندهید):
    LIVE_ENABLED             = false    // ❌ لايو غیرفعال
    REAL_TRADING_AUTHORIZED  = false    // ❌ معامله واقعی غیرفعال
    REQUIRE_HEDGING_ACCOUNT  = true     // ✅ حسابداری هجینگ الزامی

  Signal Thresholds:
    SIGNAL_MIN_SCORE         = 60       // حداقل امتیاز سیگنال
    SIGNAL_WAIT_SCORE        = 40       // امتیاز انتظار
    SIGNAL_QUALITY_SCORE     = 75       // آستانه سیگنال باکیفیت
```

---

## 📊 خروجی‌های لاگ مورد انتظار (در تب **Journal**)

### ۱. بارگذاری اولیه کندل‌ها
```
CMarketDataEngine: Loaded 500 M1 candles (index 0 = newest)
CMarketDataEngine: Loaded 500 M5 candles (index 0 = newest)
```

### ۲. تشخیصی موتور استراتژیک (هر ۳۰ ثانیه)
```
StrategicEngine Diag: M5Count=500 RequiredLookback=20 MinSwingsForTrend=3 DataValid=true TrendValid=false
StrategicEngine: Insufficient swings - High=2 Low=2 Required=3
```
**یا وقتی آماده شد:**
```
StrategicEngine Diag: M5Count=500 RequiredLookback=20 MinSwingsForTrend=3 DataValid=true TrendValid=true
StrategicEngine: TrendValid=true Regime=STRONG_TREND Direction=BUY Strength=80.0 SwingHigh=5 SwingLow=4 LastSwingHigh=2650.25 LastSwingLow=2640.10
```

### ۳. تشخیصی موتور تاکتیکال (هر ۳۰ ثانیه)
```
TacticalEngine: M1Count=500 RequiredLookback=50 StructureValid=true Bias=BUY Regime=TREND_PULLBACK Momentum=72.5 Breakout=N Retest=N
```

### ۴. سیگنال‌های تولیدشده (در **Journal** یا **Experts**)
```
SignalAggregator: STRATEGIC: BUY score=80 (TREND_PULLBACK)
SignalAggregator: TACTICAL: BUY score=68 (MOMENTUM_EXP)
SignalAggregator: SECONDS: BUY score=75 (MOMENTUM_SCALP)
SignalAggregator: AGGREGATED: BUY score=74 WEIGHT=0.74 CONFLICT=NONE
RiskGuardian: VALIDATED lot=0.10 SL=2645.50 TP=2665.50
```

---

## ✅ چک‌لیست موفقیت

| مورد | مورد انتظار | تأیید؟ |
|------|-------------|--------|
| M5 کندل‌ها بارگذاری شد | `Loaded 500 M5 candles` | ☐ |
| M1 کندل‌ها بارگذاری شد | `Loaded 500 M1 candles` | ☐ |
| موتور استراتژیک Ready شد | `TrendValid=true` | ☐ |
| حداقل ۳ سوینگ های/لو | `SwingHigh≥3` و `SwingLow≥3` | ☐ |
| رژیم بازار شناسایی شد | `Regime≠UNKNOWN` | ☐ |
| موتور تاکتیکال Ready شد | `StructureValid=true` | ☐ |
| سیگنالAggregated تولید شد | `AGGREGATED: BUY/SELL score≥60` | ☐ |
| ریسک‌گاردین تأیید کرد | `VALIDATED lot=...` | ☐ |
| معامله‌ای باز شد | در تب **Results/Trades** | ☐ |

---

## 🔍 عیب‌یابی رایج

| مشکل | دلیل | راه‌حل |
|-------|------|--------|
| `M5Count < 20` | داده M5 ناکافی | بازه زمانی را genişتر کنید |
| `SwingHigh < 3` | بازار رینج/بدون سوینگ | طبیعی در بازارهای بدون روند - صبر کنید |
| `Regime=UNKNOWN` | روند ضعیف/رینج | طبیعی - سیگنال تولید نمی‌شود |
| `StructureValid=false` | M1Count < 50 | صبر کنید تا کندل‌های کافی جمع شود |
| `Spread abnormal` | اسپرد بالا | 정상 در اخبار - EA معامله نمی‌کند |
| `REQUIRE_HEDGING_ACCOUNT` | حساب Netting است | در MT5: Account → Hedging account بسازید |

---

## 📁 فایل‌های خروجی برای تحلیل

پس از تست، این فایل‌ها را بررسی کنید:

1. **Report.html** - گزارش کامل نتایج (Profit Factor, DD, Win Rate, ...)
2. **Journal** - لاگ‌های تشخیصی (کپی کنید برای تحلیل)
3. **Results/Trades** - لیست معاملات با SL/TP/زمان
4. **Graph** - نمودار_balance/equity

---

## 🎯 اهداف آنالیز فاز ۳

1. **M5 Engine Readiness**: چند ثانیه/دقیقه طول می‌کشد که `TrendValid=true` شود؟
2. **Swing Detection**: تعداد سوینگ‌های واقعی در بازارهای رونددار vs رینج
3. **Signal Quality**: توزیع امتیاز سیگنال‌ها (چند٪ بالای 75؟)
4. **Alignment**: چقدر Strategic/Tactical/Seconds هم‌سو هستند؟
5. **Risk Validation**: چند سیگنال توسط RiskGuardian رد می‌شوند؟

---

**نکته مهم**: چون `LIVE_ENABLED=false`، EA در تستر **فقط سیگنال لاگ می‌کند و معامله واقعی باز نمی‌کند** مگر در حالت Visual Mode. برای دیدن اجرا، **Visual Mode** را بزنید.