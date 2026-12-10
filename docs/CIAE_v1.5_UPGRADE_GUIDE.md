# راهنمای ارتقا CIAE v1.4.0 → v1.5.0

## 🎯 خلاصه تغییرات

نسخه 1.5.0 مخصوصاً برای **کاهش سیگنال‌های اشتباه در تایم‌فریم 1 دقیقه** طراحی شده است.

---

## 🆕 ویژگی‌های جدید

### 1. **فیلتر ATR Expansion (نوسان)**
**مشکل قدیمی**: در بازار رنج با نوسانات پایین، مدام سیگنال‌های اشتباه می‌داد.

**راه‌حل جدید**:
- ATR باید در حال رشد باشد (نشانه شروع حرکت واقعی)
- محاسبه شیب ATR در 5 کندل اخیر
- حداقل رشد 2% برای ورود

```pine
// قبل از ورود چک می‌شود:
atr_slope = (atr - atr[5]) / atr[5] * 100
if atr_slope < 2.0 → ورود رد می‌شود
```

**تنظیمات پیشنهادی**:
- 1 دقیقه کریپتو: `minAtrExpansion = 2-3%`
- 1 دقیقه فارکس: `minAtrExpansion = 1.5-2%`

---

### 2. **Bollinger Band Squeeze Filter**
**مشکل قدیمی**: در کانال‌های باریک افقی (squeeze)، EMA cross زیاد اتفاق می‌افتاد.

**راه‌حل جدید**:
- پهنای BB باید حداقل 70% میانگین تاریخی باشد
- در squeeze فعلی ورود نمی‌شود

```pine
bb_width = BB_upper - BB_lower
if bb_width < 70% of average → رد شود
```

**توصیه**: در بازارهای خیلی کم‌نوسان این را فعال نگه دارید.

---

### 3. **تایید تاخیری (Confirmation Delay)**
**مشکل قدیمی**: به محض crossover فوری وارد می‌شد (fake breakout زیاد).

**راه‌حل جدید**:
- تریگر شناسایی می‌شود اما ورود نمی‌شود
- 2 کندل بعد، اگر شرایط همچنان برقرار باشد → ورود
- اگر قیمت زیر/بالای EMA برگشت → تریگر کنسل می‌شود

**مثال Long**:
```
Bar 1: Close crosses above Fast EMA → Trigger recorded
Bar 2: Waiting...
Bar 3: Close still above Fast EMA + EMA stack valid → Entry ✓
```

**تنظیمات پیشنهادی**:
- 1 دقیقه: `confirmationBars = 2`
- 5 دقیقه: `confirmationBars = 1-2`

---

### 4. **HTF Strict Mode (تایم‌فریم بالاتر سخت‌گیرانه)**
**مشکل قدیمی**: فقط به EMA stack در HTF نگاه می‌کرد.

**راه‌حل جدید** (Strict Mode):
- ✅ EMA stack صعودی/نزولی
- ✅ ساختار HTF (Higher High/Higher Low)
- ✅ ADX در HTF بالای threshold

```pine
// HTF Strict Mode = ON
htf_bullish = (EMA stack) AND (HH + HL structure) AND (ADX > threshold)
```

**توصیه**: برای 1 دقیقه، HTF را روی 5m یا 15m بگذارید و Strict Mode فعال باشد.

---

### 5. **Dynamic ADX Threshold**
**مشکل قدیمی**: ADX=20 برای 1 دقیقه خیلی پایین بود (بازار رنج هم قبول می‌شد).

**راه‌حل جدید**:
```pine
// تایم‌فریم 1 دقیقه:
adx_threshold = 20 + 5 = 25

// تایم‌فریم‌های دیگر:
adx_threshold = 20
```

**تنظیمات پیشنهادی 1m**:
- Base ADX: 20
- 1m Boost: 5-7

---

### 6. **Stronger Range Penalty**
**مشکل قدیمی**: رژیم رنج فقط +10 امتیاز به حداقل اسکور اضافه می‌کرد.

**راه‌حل جدید**:
```pine
// تایم‌فریم 1 دقیقه در رنج:
required_score = base (60) + 25 = 85

// تایم‌فریم‌های دیگر:
required_score = base (60) + 15 = 75
```

یعنی در 1 دقیقه، ورود در رنج **خیلی سخت‌تر** شده است.

---

### 7. **Enhanced Volume Filter (Percentile-Based)**
**مشکل قدیمی**: فقط به میانگین حجم نگاه می‌کرد.

**راه‌حل جدید**:
- حجم فعلی باید در صدک 60+ تاریخ 20 کندل اخیر باشد
- یعنی حداقل بالاتر از 60% کندل‌های اخیر

```pine
volume_percentile = percentrank(volume, 20)
if volume_percentile < 60 → رد شود
```

---

### 8. **Dynamic Stop Buffer**
**مشکل قدیمی**: بافر استاپ ثابت بود (0.3 ATR).

**راه‌حل جدید**:
```pine
// ATR در حال رشد (نوسان بالا):
stop_buffer = 0.5 ATR (دورتر)

// ATR ثابت یا کاهشی:
stop_buffer = 0.3 ATR (نزدیک‌تر)
```

هدف: در حرکات volatile استاپ زودتر نخورد.

---

### 9. **Time-Based Stop**
**ویژگی جدید**: اگر معامله بعد از X کندل سودآور نشد، خارج می‌شود.

```pine
// تنظیمات پیش‌فرض:
max_bars_in_trade = 20 کندل
min_profit_to_hold = 0.3R

// یعنی اگر بعد از 20 کندل (20 دقیقه در 1m)
// سود کمتر از 0.3R است → خروج زمانی
```

**توصیه 1 دقیقه**:
- کریپتو: 15-20 کندل (حرکات سریع)
- فارکس: 20-30 کندل

---

### 10. **Circuit Breaker (محافظ ضررهای متوالی)**
**ویژگی جدید**: بعد از N معامله بازنده متوالی، معاملات متوقف می‌شوند.

```pine
// پیش‌فرض:
max_consecutive_losses = 3
breaker_cooldown = 10 کندل

// بعد از 3 ضرر متوالی:
→ 10 کندل (10 دقیقه) استراحت اجباری
→ Background در چارت قرمز می‌شود
```

**هدف**: جلوگیری از revenge trading و ضررهای زنجیره‌ای.

---

### 11. **Enhanced Candle Quality**
**مشکل قدیمی**: کندل‌های doji و spinning top هم قبول می‌شدند.

**راه‌حل جدید**:
```pine
// بادی کندل باید حداقل 40% رنج باشد:
body_ratio = abs(close - open) / (high - low)
if body_ratio < 0.4 → رد شود
```

یعنی فقط کندل‌های قوی و با جهت مشخص پذیرفته می‌شوند.

---

### 12. **Extended Pullback Lookback**
**مشکل قدیمی**: فقط 2 کندل عقب برای pullback نگاه می‌کرد.

**راه‌حل جدید**:
```pine
// حالا 3 کندل عقب چک می‌شود:
pullback_long = lowest(low, 3) <= fast_EMA AND close > fast_EMA
```

کمک می‌کند pullback واقعی از نویز تشخیص داده شود.

---

### 13. **Session Time Filter (اختیاری)**
فیلتر زمانی برای اجتناب از ساعات کم‌نوسان یا پرنویز:

```pine
// مثال: فقط London + NY session
session_start = 8:00 UTC
session_end = 17:00 UTC
```

**توصیه کریپتو 24/7**: این فیلتر را غیرفعال کنید (useTimeFilter = false).

---

## 📊 مقایسه رفتار v1.4 vs v1.5

| وضعیت بازار | v1.4.0 | v1.5.0 |
|------------|--------|--------|
| Tight range, ATR flat | ✗ ورود می‌شود (fake) | ✓ رد می‌شود |
| BB Squeeze | ✗ ورود می‌شود | ✓ رد می‌شود |
| EMA cross فوری | ✗ ورود فوری | ✓ 2 کندل تایید |
| HTF مخالف | △ ورود با امتیاز کم | ✓ رد می‌شود (Strict Mode) |
| ADX=22 در 1m | ✓ قبول | ✓ قبول (threshold=25) |
| کندل doji | ✗ قبول می‌شد | ✓ رد می‌شود |
| حجم پایین | △ با فیلتر اختیاری | ✓ Percentile check |
| 3 ضرر متوالی | ✗ ادامه می‌دهد | ✓ توقف 10 کندل |
| معامله بی‌حرکت | ✗ باز می‌ماند | ✓ خروج زمانی |

---

## ⚙️ تنظیمات پیشنهادی برای تایم‌فریم 1 دقیقه

### 🔵 کریپتو (BTC, ETH)

```
=== جهت بازار ===
Fast EMA: 21
Slow EMA: 55
ADX Base: 20
ADX 1m Boost: 6
Min Direction Score: 40%

=== تایم‌فریم بالاتر ===
HTF: 5 دقیقه
HTF Strict Mode: ON ✓

=== فیلتر نوسان ===
Use Volatility Filter: ON ✓
Min ATR Expansion: 2.5%
Use BB Squeeze: ON ✓
Squeeze Threshold: 70%

=== کیفیت ورود ===
Min Signal Score: 65
Min Candle Quality: 0.65
Use Volume Filter: ON ✓
Volume Percentile: 65

=== تایید ورود ===
Use Confirmation Delay: ON ✓
Confirmation Bars: 2

=== مسیرهای ورود ===
EMA Cross: ON ✓
Pullback: ON ✓
Breakout: OFF ✗ (پرنویز در 1m)
Pullback Lookback: 3

=== ریسک ===
ATR Length: 14
Swing Length: 10
Stop Buffer: 0.30
Stop Buffer High Vol: 0.50
Min Risk ATR: 0.25
Max Risk ATR: 2.5

=== استاپ زمانی ===
Use Time Stop: ON ✓
Max Bars In Trade: 15 (15 دقیقه)
Min Profit To Hold: 0.3R

=== هزینه ===
Round Trip Cost: 2-4 تیک (بسته به صرافی)

=== اهداف ===
RR1: 1.0
RR2: 2.0
RR3: 3.0
TP1 Allocation: 40% (بیشتر)
TP2 Allocation: 30%
TP3 Allocation: 30%
Move to BE after TP1: ON ✓

=== خروج ===
Exit Confirm Bars: 3
Cooldown Bars: 4

=== محافظ ضرر ===
Use Circuit Breaker: ON ✓
Max Consecutive Losses: 3
Breaker Cooldown: 15

=== فیلتر زمانی ===
Use Time Filter: OFF (کریپتو 24/7)
```

---

### 🟢 فارکس (EUR/USD, GBP/USD)

```
=== جهت بازار ===
Fast EMA: 21
Slow EMA: 55
ADX Base: 20
ADX 1m Boost: 5
Min Direction Score: 35%

=== تایم‌فریم بالاتر ===
HTF: 15 دقیقه (فارکس کمی آرام‌تر است)
HTF Strict Mode: ON ✓

=== فیلتر نوسان ===
Use Volatility Filter: ON ✓
Min ATR Expansion: 1.5%
Use BB Squeeze: ON ✓
Squeeze Threshold: 65%

=== کیفیت ورود ===
Min Signal Score: 60
Min Candle Quality: 0.65
Use Volume Filter: OFF (volume در فارکس معتبر نیست)

=== تایید ورود ===
Use Confirmation Delay: ON ✓
Confirmation Bars: 2

=== مسیرهای ورود ===
EMA Cross: ON ✓
Pullback: ON ✓
Breakout: OFF ✗
Pullback Lookback: 3

=== ریسک ===
ATR Length: 14
Swing Length: 12
Stop Buffer: 0.35
Stop Buffer High Vol: 0.55
Min Risk ATR: 0.30
Max Risk ATR: 2.5

=== استاپ زمانی ===
Use Time Stop: ON ✓
Max Bars In Trade: 25
Min Profit To Hold: 0.25R

=== هزینه ===
Round Trip Cost: 1-2 پیپ (spread)

=== اهداف ===
RR1: 1.0
RR2: 1.8
RR3: 2.8
TP1 Allocation: 50% (محافظه‌کارانه‌تر)
TP2 Allocation: 30%
TP3 Allocation: 20%
Move to BE after TP1: ON ✓

=== خروج ===
Exit Confirm Bars: 3
Cooldown Bars: 3

=== محافظ ضرر ===
Use Circuit Breaker: ON ✓
Max Consecutive Losses: 3
Breaker Cooldown: 10

=== فیلتر زمانی (اختیاری) ===
Use Time Filter: ON (پیشنهادی)
Session Start: 7:00 UTC (London open)
Session End: 16:00 UTC (NY close)
→ از Asian session اجتناب کنید (نویز زیاد)
```

---

## 🧪 مراحل تست و بهینه‌سازی

### فاز 1: تست اولیه (1 هفته)
1. ✅ تنظیمات پیشنهادی بالا را پیاده کنید
2. ✅ فقط Demo/Paper Trading
3. ✅ لاگ کامل بگیرید:
   - تعداد سیگنال‌ها در روز
   - Win Rate
   - Average R
   - Max Consecutive Losses

### فاز 2: تنظیم Fine-Tuning (2 هفته)
بسته به نتایج فاز 1:

**اگر سیگنال‌های اشتباه همچنان زیاد است**:
- ✅ Min Signal Score +5 (60→65)
- ✅ Min ATR Expansion +0.5% (2→2.5)
- ✅ Confirmation Bars +1 (2→3)
- ✅ Pullback Lookback +1 (3→4)

**اگر سیگنال‌ها خیلی کم است**:
- ⚠️ Min Signal Score -5
- ⚠️ Min ATR Expansion -0.5%
- ⚠️ BB Squeeze را غیرفعال کنید

**اگر استاپ خیلی زود می‌خورد**:
- ✅ Stop Buffer +0.05
- ✅ Stop Buffer High Vol +0.10

**اگر معاملات خیلی طولانی می‌شوند**:
- ✅ Max Bars In Trade -5
- ✅ Exit Confirm Bars -1

### فاز 3: بک‌تست تاریخی
در TradingView:
1. Strategy Tester را باز کنید
2. تنظیمات نهایی را اعمال کنید
3. بک‌تست روی حداقل 3 ماه گذشته
4. معیارهای موفقیت:
   - **Win Rate**: >40%
   - **Profit Factor**: >1.3
   - **Avg R**: >0.2
   - **Max Drawdown**: <20%
   - **Max Consecutive Losses**: <6

### فاز 4: Forward Testing (1 ماه)
Real money با حجم کوچک:
- فقط 0.1-0.5% حساب در هر معامله
- هر هفته نتایج را مرور کنید
- Compare با بک‌تست (آیا مطابقت دارند؟)

---

## 🎯 معیارهای موفقیت مورد انتظار

| Metric | v1.4.0 (قدیم) | v1.5.0 (هدف) | v1.5.0 (عالی) |
|--------|---------------|--------------|---------------|
| Signals/Day (1m) | 20-40 | 8-15 | 5-10 |
| Win Rate | 30-40% | 42-48% | >50% |
| Profit Factor | 0.8-1.2 | 1.3-1.6 | >1.8 |
| Avg R per Trade | -0.1 ~ 0.1 | 0.2-0.4 | >0.5 |
| Max Consec. Loss | 8-12 | 4-6 | <4 |
| False Signals | زیاد | -50% | -70% |

---

## ⚠️ نکات مهم

### 1. صبر کنید!
نسخه 1.5 **کمتر** سیگنال می‌دهد اما **باکیفیت‌تر**. اگر روزی فقط 3-5 سیگنال دیدید، طبیعی است.

### 2. Circuit Breaker را جدی بگیرید
وقتی بعد از 3 ضرر متوالی توقف می‌کند، **دستی هم وارد نشوید**. به بازار فرصت دهید تا تغییر کند.

### 3. هزینه‌ها را فراموش نکنید
در 1 دقیقه، اسپرد/کمیسیون خیلی مهم است:
```
Example: BTC/USDT
Entry: 50000
Spread: 2 USDT
Risk: 100 USDT (1R)
Cost impact: 2/100 = 0.02R per trade
Over 100 trades: -2R
```

### 4. بک‌تست ≠ واقعیت
بک‌تست همیشه بهتر از نتایج واقعی است چون:
- Slippage ندارد
- Latency ندارد
- Emotional decisions ندارد

### 5. مدیریت پول
حتی با بهترین اندیکاتور:
- هرگز بیش از 1-2% حساب در یک معامله
- هرگز بیش از 5% کل حساب در معاملات همزمان
- استاپ لاس = خط قرمز (هرگز حذف نکنید)

---

## 🚀 مراحل بعدی (آینده)

پس از 1 ماه تست موفق:

### ✅ ویژگی‌های احتمالی v1.6:
1. **Multi-Timeframe Confluence Score** (امتیاز همسویی چند تایم‌فریم)
2. **Machine Learning Candle Pattern Recognition**
3. **Volume Profile Integration** (برای کریپتو)
4. **Dynamic TP Adjustment** (اهداف دینامیک بر اساس volatility)
5. **Partial Entry** (ورود تدریجی به 2 مرحله)

---

## 📞 راهنمای عیب‌یابی

### مشکل: سیگنال اصلاً نمی‌دهد

**علت‌های احتمالی**:
1. ✅ Warmup period هنوز تمام نشده (صبر کنید تا 55+ کندل)
2. ✅ همه فیلترها فعال هستند → بعضی را غیرفعال کنید
3. ✅ Min Signal Score خیلی بالاست → 65→60
4. ✅ HTF Strict Mode خیلی سخت است → غیرفعال کنید
5. ✅ Circuit Breaker فعال است → صبر کنید تا Cooldown تمام شود

### مشکل: سیگنال‌ها هنوز اشتباه زیاد است

**علت‌های احتمالی**:
1. ✅ Confirmation Delay غیرفعال است → فعال کنید
2. ✅ Min ATR Expansion خیلی پایین → 2→3%
3. ✅ Volume Filter غیرفعال است (کریپتو) → فعال کنید
4. ✅ HTF نامناسب (خیلی پایین) → 1m→5m یا 15m
5. ✅ بازار sideways شدید است → صبر کنید تا روند شکل بگیرد

### مشکل: استاپ زیاد می‌خورد

**علت‌های احتمالی**:
1. ✅ Stop Buffer خیلی کوچک → 0.3→0.4
2. ✅ Swing Length کوتاه → 10→15
3. ✅ نوسانات بازار خیلی زیاد → تریدنکنید یا Buffer را بالا ببرید

---

## 📄 چک‌لیست قبل از استفاده Real Money

- [ ] حداقل 2 هفته Paper Trading
- [ ] Win Rate > 40%
- [ ] Profit Factor > 1.3
- [ ] بک‌تست 3 ماه گذشته انجام شده
- [ ] تنظیمات بهینه برای بازار خودتان
- [ ] Circuit Breaker فعال است
- [ ] مدیریت پول مشخص شده (% حساب)
- [ ] استاپ لاس در همه معاملات الزامی
- [ ] Trading plan نوشته شده
- [ ] Emotional control تمرین شده

---

## 📚 منابع بیشتر

- `CIAE_ANALYSIS.md` - تحلیل کامل مشکلات
- `CIAE_v1.5.0_Enhanced.pine` - کد نسخه جدید
- TradingView Strategy Tester - بک‌تست
- این پروژه در GitHub - بروزرسانی‌ها

---

**نسخه سند**: 1.0  
**تاریخ**: 2026-12-01  
**نویسنده**: CIAE Development Team  
**مخصوص**: 1-minute Crypto & Forex Trading
