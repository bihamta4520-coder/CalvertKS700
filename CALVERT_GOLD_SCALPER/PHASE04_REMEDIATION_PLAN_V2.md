# PHASE04_REMEDIATION_PLAN_V2.md

**تاریخ:** 2026-12-01  
**پروژه:** CALVERT GOLD SCALPER - MQL5 Expert Advisor  
**وضعیت:** FINAL — AWAITING USER APPROVAL  
**محدودیت مطلق:** هیچ فایل سورسی تغییر نمی‌کند، هیچ کامپایل/تستی اجرا نمی‌شود، هیچ قفل ایمنی تغییر نمی‌کند، Phase 05 آغاز نمی‌شود

---

## فهرست 선수ه (Executive Summary)

عیب‌یابی سورس ۹ نقص اصلی در Phase 04 شناسایی کرد. این برنامه V2 با ملاحظات شما بازطراحی شده و فقط یک **طرح** است. هیچ مرحله‌ای بدون تأیید صریح شما آغاز نمی‌شود.

---

## الف) طرح اصلاح Trailing Stop (A) — بازطراحی کامل

### A1. سیاست فعال‌سازی (Activation Policy) — نیاز به تصمیم کاربر

فعال‌سازی Trailing Stop می‌تواند بر اساس دو سیاست اعمال شود. انتخاب سیاست تاثیر مستقیم بر نتایج تست دارد و **نیاز به تأیید کاربر است**. هیچ السياسة به صورت خودکار انتخاب نمی‌شود.

#### گزینه ۱: فعال‌سازی بر اساس قیمت فعلی (Current Price)

فعال‌سازی وقتی قیمت فعلی از آستانه فعال‌سازی عبور می‌کند:
- **BUY:** `current_bid - open_price >= TRAILING_START_ATR × ATR`
- **SELL:** `open_price - current_ask >= TRAILING_START_ATR × ATR`

پس از فعال‌شدن، حالت Active تا Reset (بستن پوزیشن یا غیرفعال‌سازی صریح) حفظ می‌شود.
Peak Tracking فقط برای محاسبه Trailing SL استفاده می‌شود، نه برای Activation.

**پیامدها:**
- فعال شدن زودتر (بر اساس قیمت لحظه‌ای، نه Peak)
- در بازار نوسانی، ممکن است فعال شود و سپس قیمت بازگردد اما Trail همچنان فعال می‌ماند

#### گزینه ۲: فعال‌سازی بر اساس Peak Miaz (Favorable Peak)

فعال‌سازی وقتی Peak معین از آستانه فعال‌سازی عبور می‌کند:
- **BUY:** `m_peak_bid - open_price >= TRAILING_START_ATR × ATR`
- **SELL:** `open_price - m_peak_ask >= TRAILING_START_ATR × ATR`

پس از فعال‌شدن، حالت Active تا Reset حفظ می‌شود.
Peak Tracking هم برای Activation و هم برای محاسبه Trailing SL استفاده می‌شود.

**پیامدها:**
- فعال شدن دیرتر (نیاز به رسیدن قیمت به Peak معین Amount)
- ترایالینگ فقط زمانی شروع می‌شود که قیمت واقعاً به سود کافی رسیده باشد

**تصمیم مورد نیاز:** کاربر باید گزینه ۱ یا ۲ را انتخاب کند. تا زمان انتخاب، هیچ مقدار قطعی برای Activation در تست‌ها تعریف نمی‌شود.

#### جداسازی تست‌های P1 و P2
- تست‌های P1 (Current Price Activation) و P2 (Peak Favorable Activation) به صورت مجزا تعریف شده و اجرا می‌شوند.
- نتایج دو سیاست با یکدیگر مخلوط نمی‌شوند.
- هیچ سیاستی به‌عنوان انتخاب قطعی یا پیش‌فرض کاربر ثبت نمی‌شود.
- انتخاب سیاست نهایی فقط با تأیید صریح کاربر انجام می‌شود.

**حالت Active:**
- پس از اولین بار فعال‌شدن، `m_trailing_active = true` می‌شود تا تا Reset باقی بماند.
- در Harness: `MockTime` و `MockMarketData` برای سیطره بر قیمت و ATR استفاده می‌شود؛ `SetTrailingActive(true/false)` برای کنترل دستی حالت فعال/غیرفعال.

**پارامترهای مشترک:**
| پارامتر | مقدار/منبع | توضیح |
|----------|------------|-------|
| **شروع Trailing** | وقتی پوزیشن در سود حداقل `TRAILING_START_ATR × ATR` باشد | Config.mqh:76 = 1.5 ATR |
| **فاصله Trailing** | `TRAILING_STEP_ATR × ATR` | Config.mqh:77 = 0.5 ATR |
| **حداکثر فاصله** | `TRAILING_STOP_MAX_ATR × ATR` (اختیاری، پیش‌فرض 3.0) | جلوگیری از Stop خیلی دور |
| **ATR Source** | `g_market_data.GetATR(0)` — ATR(14) لحظه‌ای | MarketData.mqh |

### A2. Peak Price Tracking — طراحی کامل

#### متغیرهای عضو جدید در `CEntryExitLogic`:
```cpp
private:
    // Peak tracking برای Trailing Stop
    double m_peak_bid;           // بالاترین Bid برای پوزیشن BUY
    double m_peak_ask;           // پایین‌ترین Ask برای پوزیشن SELL
    ulong  m_trailing_ticket;    // Ticket پوزیشنی که Trailing فعال است
    bool   m_trailing_active;    // آیا Trailing برای این پوزیشن فعال شده؟
```

#### مقداردهی اولیه (Initialization):
```cpp
void OnTrailingStart(ulong ticket, ENUM_POSITION_TYPE type, double open_price)
{
    m_trailing_ticket = ticket;
    // m_trailing_active بر اساس Policy در UpdateTrailingPeaks تنظیم می‌شود
    if(type == POSITION_TYPE_BUY)
    {
        m_peak_bid = open_price;  // شروع از قیمت باز شدن
    }
    else
    {
        m_peak_ask = open_price;  // شروع از قیمت باز شدن
    }
}
```

#### به‌روزرسانی در هر تیک (Per-Tick Update) — ترتیب عملیات دقیق و مفاهیم SL Candidate / Active SL:

```cpp
// متغیرهای عضو برای تفکیک SL Candidate و Active SL
private:
    double m_peak_bid;               // بالاترین Bid برای BUY
    double m_peak_ask;               // پایین‌ترین Ask برای SELL
    ulong  m_trailing_ticket;        // Ticket پوزیشن تحت Trailing
    bool   m_trailing_active;        // آیا Trailing فعال شده؟
    double m_active_sl;              // Active SL: حد ضرری که در وضعیت شبیه‌سازی ثبت شده
    bool   m_active_sl_valid;        // آیا Active SL معتبر است؟

void UpdateTrailingPeaks(ulong ticket, SymbolInfoCache si, double atr, double open_price)
{
    if(ticket != m_trailing_ticket) return;
    
    if(!PositionSelectByTicket(ticket))
    {
        ResetTrailing();
        return;
    }
    
    ENUM_POSITION_TYPE type = (ENUM_POSITION_TYPE)PositionGetInteger(POSITION_TYPE);
    
    // ۱. Update Peak (همیشه، قبل از Activation Check)
    if(type == POSITION_TYPE_BUY)
    {
        m_peak_bid = MathMax(m_peak_bid, si.bid);
    }
    else
    {
        m_peak_ask = MathMin(m_peak_ask, si.ask);
    }
    
    // ۲. Activation Check (فقط اگر Active نیست)
    if(!m_trailing_active)
    {
        bool activate = CheckActivation(type, si, open_price, atr);
        if(activate)
        {
            m_trailing_active = true;
            // در لحظه فعال‌سازی، Active SL = Initial SL (از پوزیشن)
            m_active_sl = PositionGetDouble(POSITION_SL);
            m_active_sl_valid = true;
        }
    }
    
    // ۳. اگر Active نیست، ادامه نده
    if(!m_trailing_active) return;
    
    // ۴. محاسبه SL Candidate (بر اساس Peak، در هر تیک Active)
    double sl_candidate;
    if(type == POSITION_TYPE_BUY)
        sl_candidate = m_peak_bid - (TRAILING_STEP_ATR * atr);
    else
        sl_candidate = m_peak_ask + (TRAILING_STEP_ATR * atr);
    
    // ۵. اعتبارسنجی Candidate در برابر Peak (الزام — جلوگیری از ترقی Candidate نامعتبر)
    //    BUY: Candidate باید زیر Peak Bid باشد. SELL: Candidate باید بالای Peak Ask باشد.
    bool candidate_valid = false;
    if(type == POSITION_TYPE_BUY)
    {
        candidate_valid = (sl_candidate > 0.0)
                         && MathIsValidNumber(sl_candidate)
                         && (sl_candidate < m_peak_bid);
    }
    else
    {
        candidate_valid = (sl_candidate > 0.0)
                         && MathIsValidNumber(sl_candidate)
                         && (sl_candidate > m_peak_ask);
    }
    
    // ۶. بررسی sl_improves نسبت به Active SL — فقط اگر Candidate معتبر باشد
    bool sl_improves = false;
    if(candidate_valid && m_active_sl_valid)
    {
        if(type == POSITION_TYPE_BUY)
            sl_improves = (sl_candidate > m_active_sl);   // BUY: Candidate باید بالاتر باشد
        else
            sl_improves = (sl_candidate < m_active_sl);   // SELL: Candidate باید پایین‌تر باشد
    }
    else
    {
        // Fail-Closed: Candidate نامعتبر یا Active SL نامعتبر → sl_improves = false
        sl_improves = false;
    }
    
    // ۷. SL Update در شبیه‌سازی: اگر بهبود یافت، Active SL به‌روزرسانی می‌شود
    if(sl_improves)
    {
        LogTrailingSLUpdate(ticket, sl_candidate, m_active_sl);
        m_active_sl = sl_candidate;  // Active SL پیش می‌رود
    }
    
    // ۸. Hit Detection: همیشه نسبت به Active SL (نه SL Candidate همین تیک)
    //    دلیل: SL Candidate ممکن است در همین تیک بهبود نیافته باشد (sl_improves=false)
    //    اما قیمت ممکن است به Active SL قبلی رسیده باشد.
    //    Active SL نامعتبر نمی‌شود به دلیل تغییر رابطه با Peak؛ فقط اگر غیرمثبت یا غیرمقدار عددی معتبر باشد، نامعتبر است.
    //    ترتیب: ابتدا Active SL آپدیت شود (اگر sl_improves)، سپس Hit چک شود.
    bool sl_hit = false;
    if(m_active_sl_valid)
    {
        if(type == POSITION_TYPE_BUY)
            sl_hit = (si.bid <= m_active_sl);    // BUY: VALID_HIT اگر Bid <= Active SL
        else
            sl_hit = (si.ask >= m_active_sl);    // SELL: VALID_HIT اگر Ask >= Active SL
    }
    
    // ۹. Exit Decision: Hit تشخیص داده شده → خروج، بدون وابستگی به sl_improves این تیک
    if(sl_hit)
    {
        decision.should_exit = true;
        decision.exit_reason = "TRAILING_STOP_HIT";
        // قیمت خروج مجازی در Simulation:
        // BUY  → Bid تیک تشخیص Hit (si.bid)
        // SELL → Ask تیک تشخیص Hit (si.ask)
        // این قیمت‌های قابل‌دسترس در لحظه Hit هستند، نه Active SL
        if(type == POSITION_TYPE_BUY)
            decision.exit_price = si.bid;
        else
            decision.exit_price = si.ask;
    }
}
```

#### توضیح تفکیک SL Candidate vs Active SL و منطق Hit Detection:

| مفهوم | تعریف | زمان به‌روزرسانی |
|--------|--------|----------------|
| **SL Candidate** | حد ضرر پیشنهادی جدید محاسبه‌شده در این تیک بر اساس Peak و ATR | هر تیک در حالت Active |
| **Active SL** | حد ضرر فعال در شبیه‌سازی، آخرین مقداری که `sl_improves=true` داشته و لاگ شده | فقط وقتی `sl_improves=true` |

**مقداردهی اولیه Active SL:**
- **منبع در EA:** `PositionGetDouble(POSITION_SL)` در لحظه فعال‌سازی (خط ۱۳۳)
- **منبع در Simulation Harness:** فقط از `MockPosition.sl` دریافت می‌شود — هیچ وابستگی به پوزیشن واقعی حساب MT5 وجود ندارد
- **هیچ API معاملاتی:** هیچ تابعی برای خواندن یا تغییر SL (OrderSend، PositionModify و غیره) استفاده نمی‌شود
- **معتبر بودن:** بلافاصله پس از فعال‌سازی `m_trailing_active=true`، `m_active_sl_valid=true` می‌شود
- **Fail-Closed:** اگر `m_active_sl_valid=false` (مقداردهی نشده یا ریست شده)، `sl_improves=false` و `sl_hit=false` فرض می‌شود. هیچ مقایسه‌ای انجام نمی‌شود تا خروج کاذب رخ ندههد.

#### اعتبارسنجی SLInitial برای BUY و SELL (در Harness)

| نوع پوزیشن | شرط معتبر بودن SL | شرط نامعتبر (INVALID_STATE) |
|------------|-------------------|------------------------------|
| **BUY** | `0 < sl < open_price` | `sl <= 0`، `sl >= open_price`، NaN، ±Inf |
| **SELL** | `sl > open_price` | `sl <= open_price`، `sl <= 0`، NaN، ±Inf |

**ساخت MockPosition و مقداردهی SL اولیه:**
```cpp
struct MockPosition
{
    ulong ticket;
    ENUM_POSITION_TYPE type;
    double open_price;
    double sl;          // مقدار اولیه SL فقط از اینجا دریافت می‌شود
    double tp;
    datetime open_time;
    double current_profit;
};

// مثال مقداردهی برای BUY:
MockPosition pos_buy;
pos_buy.ticket = 1001;
pos_buy.type = POSITION_TYPE_BUY;
pos_buy.open_price = 3250.00;
pos_buy.sl = 3245.00;   // معتبر: 0 < 3245 < 3250

// مثال مقداردهی برای SELL:
MockPosition pos_sell;
pos_sell.ticket = 1002;
pos_sell.type = POSITION_TYPE_SELL;
pos_sell.open_price = 2000.00;
pos_sell.sl = 2005.00;  // معتبر: 2005 > 2000
```
`PositionSelectByTicket`، `PositionGetDouble`، `PositionGetInteger` همه روی این ساختار Mock کار می‌کنند — هیچ پوزیشن واقعی از MT5 خوانده نمی‌شود.

**مقایسه Candidate و Active SL:**
- **BUY:** `sl_improves = (sl_candidate > m_active_sl)` — Candidate باید بالاتر از Active SL باشد
- **SELL:** `sl_improves = (sl_candidate < m_active_sl)` — Candidate باید پایین‌تر از Active SL باشد

**قوانین اصلی Hit Detection و آپدیت در همان تیک:**
1. **Hit Detection همیشه نسبت به Active SL است** — `sl_hit` با مقایسه `si.bid/ask` با `m_active_sl` محاسبه می‌شود، نه `sl_candidate`.
2. **آپدیت و Hit در همان تیک:** اگر `sl_improves=true`، Active SL بلافاصله به‌روزرسانی می‌شود (مرحله ۶)، و در همان تیک Hit مجدداً نسبت به Active SL جدید چک می‌شود (مرحله ۷). ترتیب: **Update → Hit**.
3. **در Tickهای بعدی** → `sl_hit` بدون نیاز به `sl_improves` چک می‌شود؛ هر وقت قیمت به Active SL برسد، خروج رخ می‌دهد.
4. **ترتیب عملیات در تیک:** (۱) Update Peak → (۲) Activation Check → (۳) Calculate SL Candidate → (۴) Candidate Validation → (۵) sl_improves Check → (۶) Active SL Update (اگر بهبود) → (۷) Hit Check نسبت به Active SL → (۸) Exit Decision.
5. **قیمت خروج مجازی (Simulation):**
   - **BUY:** `decision.exit_price = si.bid` (Bid تیک تشخیص Hit)
   - **SELL:** `decision.exit_price = si.ask` (Ask تیک تشخیص Hit)
   - این قیمت‌های واقعی قابل‌دسترس در لحظه Hit هستند، نه فرض `exit_price = m_active_sl`.

**نکته مهم:** این تفکیک مشکل "عدم تشخیص Hit در تیکهای بعد از بهبود SL" را حل می‌کند. در کد قبلی `if(sl_hit && sl_improves)` باعث می‌شد اگر SL در تیک قبل بهبود یافته باشد و در تیک فعلی قیمت به آن برسد اما `sl_improves=false` باشد، Hit نادیده گرفته شود.

#### سه وضعیت SL — تفکیک کامل (VALID_INACTIVE / VALID_ACTIVE / INVALID_STATE)

سیستم باید بین سه وضعیت SL تمایز قائل شود:

| وضعیت | تعریف | شرط | رفتار |
|--------|-------|-----|-------|
| **VALID_INACTIVE** | SL معتبر است اما Trailing هنوز فعال نشده | `m_active_sl_valid == false` **AND** `IsSLValueValid(sl, open_price, type) == true` | هیچ Trailing Action انجام نمی‌شود؛ Initial SL حفظ می‌شود؛ تست باید **PASS** باشد |
| **VALID_ACTIVE** | SL معتبر است و Trailing فعال است | `m_active_sl_valid == true` **AND** `IsSLValueValid(sl, reference_price, type) == true` | تراکم Trailing معمولی: Peak Tracking → Candidate → sl_improves → Active SL Update → Hit Check |
| **INVALID_STATE** | داده یا وضعیت واقعاً نامعتبر است | `IsSLValueValid(sl, reference_price, type) == false` | **Fail-Closed**: هیچ خروجی مجازی/واقعی؛ `sl_hit = false`، `sl_improves = false`؛ تست **FAIL** |

**نکته مهم:** `VALID_INACTIVE` با `INVALID_STATE` متفاوت است. در `VALID_INACTIVE`، مقدار SL معتبر است اما Trailing هنوز فعال نشده (Activation=false). این حالت طبیعی پیش از فعال‌سازی است و **خطا نیست**. تنها زمانی که خودِ مقدار SL نامعتبر باشد (صفر، منفی، NaN، ±Inf، یا نامعتبر نسبت به Reference Price)، سیستم به `INVALID_STATE` می‌رود.

#### اعتبارسنجی مقدار SL — جداگانه برای Initial / Candidate / Active

| نوع SL | قوانین اعتبارسنجی (BUY) | قوانین اعتبارسنجی (SELL) | زمان بررسی |
|--------|------------------------|------------------------|-------------|
| **Initial SL** | `0 < SL < Open Price` | `SL > Open Price` | در ورود پوزیشن (EvaluateEntry Layer 7) |
| **Candidate Trailing SL** | `0 < SL < Peak Bid` | `SL > Peak Ask` | در UpdateTrailingPeaks پیش از sl_improves |
| **Active SL** | `0 < SL < Peak Bid` | `SL > Peak Ask` | در لحظه فعال‌سازی و پیش از هر sl_improves |

```cpp
// اعتبارسنجی کلی مقدار SL (مستقل از وضعیت Active/Inactive)
// برای Initial SL: reference_price = قیمت باز شدن (POSITION_PRICE_OPEN)
// برای Candidate/Active SL: reference_price = Peak (m_peak_bid برای BUY، m_peak_ask برای SELL)
bool IsSLValueValid(double sl, double reference_price, ENUM_POSITION_TYPE type)
{
    if(sl <= 0.0) return false;                            // صفر یا منفی
    if(!MathIsValidNumber(sl)) return false;               // NaN / ±Inf
    if(type == POSITION_TYPE_BUY && sl >= reference_price) return false;   // SL ≥ Reference برای BUY
    if(type == POSITION_TYPE_SELL && sl <= reference_price) return false;  // SL ≤ Reference برای SELL
    return true;
}

// بررسی وضعیت کامل Active SL
enum SL_STATUS { SL_VALID_INACTIVE, SL_VALID_ACTIVE, SL_INVALID_STATE };

SL_STATUS GetActiveSLStatus(double active_sl, bool active_sl_valid, double reference_price, ENUM_POSITION_TYPE type)
{
    if(!IsSLValueValid(active_sl, reference_price, type)) return SL_INVALID_STATE;
    if(!active_sl_valid) return SL_VALID_INACTIVE;
    return SL_VALID_ACTIVE;
}
```

#### قوانینی Fail-Closed برای INVALID_STATE:
- در حالت `INVALID_STATE`، هیچ خروج مجازی یا واقعی انجام نمی‌شود.
- `sl_hit = false` و `sl_improves = false` فرض می‌شود.
- این وضعیت با `NO_HIT` اشتباه نمی‌گیرد — `INVALID_STATE` به عنوان خطای ورودی در گزارش Harness ثبت می‌شود.
- تست مربوطه باید نتیجه مشخص `FAIL` داشته باشد (نه `NO_HIT` و نه `PASS`).

#### اعتبارسنجی رسمی SL — جداگانه برای Initial / Candidate / Active SL

| نوع SL | قوانین اعتبارسنجی (BUY) | قوانین اعتبارسنجی (SELL) | زمان بررسی | رفتار در INVALID_STATE |
|--------|------------------------|------------------------|-------------|----------------------|
| **Initial SL** | `0 < SL < Open Price` (مثبت، زیر Open) | `SL > Open Price` (مثبت، بالای Open) | در ورود پوزیشن (EvaluateEntry Layer 7) | ورود رد می‌شود (REJECT: Invalid SL/TP Logic) |
| **Candidate Trailing SL** | `0 < SL < m_peak_bid` (مثبت، زیر Peak Bid) | `SL > m_peak_ask` (مثبت، بالای Peak Ask) | در UpdateTrailingPeaks پیش از sl_improves | `sl_improves = false`، Candidate رد می‌شود، Active SL تغییر نمی‌کند |
| **Active SL** | `0 < SL < Peak Bid` (مثبت، زیر Peak Bid) | `SL > Peak Ask` (مثبت، بالای Peak Ask) | در لحظه فعال‌سازی و پیش از هر sl_improves | `sl_hit = false`، `sl_improves = false`، هیچ خروج، تست FAIL |

**نکات کلیدی:**
- **Initial SL** باید در EvaluateEntry Layer 7 اعتبارسنجی شود. اگر نامعتبر باشد، پوزیشن باز نمی‌شود.
- **Candidate SL** در هر تیک محاسبه می‌شود. اگر نامعتبر باشد (مثلا Peak معتبر نباشد)، `sl_improves=false` و Active SL آپدیت نمی‌شود.
- **Active SL** در برابر **Peak Price** ارزیابی می‌شود (نه Open Price) در لحظه فعال‌سازی و پیش از هر ترقی (`sl_improves`). یک‌بار Active SL معتبر و ثبت شده، **معتبر می‌ماند** و در تیک‌های بعدی نسبت به Peak باز اعتبارسنجی **نمی‌شود**. Active SL فقط اگر مقدارش صفر، منفی، NaN، ±Inf شود نامعتبر می‌شود. این پیشگیری از انقضای کاذب Active SL هنگام تغییر رابطه با Peak است.
- **هیچ یک از سه حالت INVALID_STATE نمی‌تواند Virtual Exit تولید کند.** خروج فقط در VALID_ACTIVE با sl_hit=true رخ می‌دهد.

#### CheckActivation — Policy-based (تصمیم کاربر در A1):
```cpp
bool CheckActivation(ENUM_POSITION_TYPE type, SymbolInfoCache si, double open_price, double atr)
{
    double threshold = TRAILING_START_ATR * atr;
    if(type == POSITION_TYPE_BUY)
    {
        // Policy 1: Current Price (si.bid - open_price)
        // Policy 2: Peak Price (m_peak_bid - open_price)
        // انتخاب: m_use_peak_for_activation (تنظیم در Harness/Config)
        return (m_use_peak_for_activation ? m_peak_bid - open_price : si.bid - open_price) >= threshold;
    }
    else
    {
        return (m_use_peak_for_activation ? open_price - m_peak_ask : open_price - si.ask) >= threshold;
    }
}
```

#### Reset هنگام تغییر/بستن پوزیشن:
```cpp
void ResetTrailing()
{
    m_trailing_ticket = 0;
    m_trailing_active = false;
    m_peak_bid = 0.0;
    m_peak_ask = 0.0;
    m_active_sl = 0.0;
    m_active_sl_valid = false;
}
```

### A3. محاسبه Trailing Stop — خلاصه فرمول‌ها (مرجع سریع)

ترتیب عملیات کامل در `UpdateTrailingPeaks` در A2 تعریف شده است. این بخش فقط فرمول‌های محاسبه را جمع‌آوری می‌کند.

#### فرمول‌های BUY:
```cpp
// Activation (Policy-based — تصمیم در A1)
activate = (Policy==1 ? si.bid - open_price : m_peak_bid - open_price) >= TRAILING_START_ATR * atr;

// SL Candidate بر اساس Peak
sl_candidate = m_peak_bid - TRAILING_STEP_ATR * atr;

// شرط بهبود نسبت به Active SL
sl_improves = m_active_sl_valid ? (sl_candidate > m_active_sl) : false;

// Active SL Update (اگر بهبود)
if(sl_improves) m_active_sl = sl_candidate;

// Hit Detection نسبت به Active SL
sl_hit = m_active_sl_valid ? (si.bid <= m_active_sl) : false;

// خروج: Hit تشخیص داده شد → خروج، بدون شرط sl_improves
// قیمت خروج مجازی = Bid تیک Hit
if(sl_hit) { Exit: TRAILING_STOP_HIT; exit_price = si.bid; }
```

#### فرمول‌های SELL:
```cpp
activate = (Policy==1 ? open_price - si.ask : open_price - m_peak_ask) >= TRAILING_START_ATR * atr;

sl_candidate = m_peak_ask + TRAILING_STEP_ATR * atr;
sl_improves = m_active_sl_valid ? (sl_candidate < m_active_sl) : false;
if(sl_improves) m_active_sl = sl_candidate;
sl_hit = m_active_sl_valid ? (si.ask >= m_active_sl) : false;
if(sl_hit) { Exit: TRAILING_STOP_HIT; exit_price = si.ask; }
```

### A4. رفتار Gap، Bid/Ask و مرز دقیق در Simulation (Simulation-only)

| موقعیت | رفتار Simulation |
|--------|------------------|
| **Gap باز شدن هفته** | Peak Tracking بر اساس اولین تیک بعد از Gap ادامه می‌یابد؛ Trailing SL از Peak جدید محاسبه می‌شود |
| **Spread ناگهانی** | از `si.bid` (BUY) و `si.ask` (SELL) استفاده می‌شود؛ شرط Hit روی قیمت واقعی معامله است |
| **Stop Level بروکر** | Trailing SL باید حداقل `stop_level` نقطه از قیمت فعلی فاصله داشته باشد؛ در Simulation چک می‌شود و در `sl_improves` لحاظ می‌شود اما هیچ Order API فراخوانی نمی‌شود |
| **اتقای مداوم (Chattering)** | اگر `sl_candidate` در محدوده `TRAILING_STEP_ATR × ATR` از Active SL باشد، تغییر لاگ نمی‌شود (Hysteresis) |
| **خروج در Gap/Fast Market** | در Simulation، قیمت خروج مجازی بر اساس **قیمت قابل‌دسترس در تیک Hit** محاسبه می‌شود: BUY → `si.bid`، SELL → `si.ask`. اگر Gap باعث شود قیمت بازار فراتر از Active SL باز شود، P/L بر اساس `exit_price = si.bid/ask` محاسبه می‌شود (نه `m_active_sl` و نه Market Price فرضی). Harness می‌تواند `MockMarketData.SetGap(open_bid, open_ask)` برای تست سناریوهای Gap ارائه دهد. |
| **هیچ اجرای Live** | **تمام ارجاعات به PositionModify، OrderSend، PositionClose، Trade API از محدوده اجرایی این برنامه خارج هستند.** Harness تنها از `MockPositionManager` و `MockPosition` برای پوزیشن‌های مجازی استفاده می‌کند. هیچ Trade API در کد تست صدا زده نمی‌شود. |

### A5. Test Matrix بازطراحی‌شده — TT1 تا TT12 (نمایش کامل با تمام ستون‌ها و قیمت خروج مجازی)

پاک‌سازی تمام تناقض‌های قبلی. هر تست Position Type، Activation Policy، Active_Init، Open Price، Peak Price، Current Bid/Ask، ATR، Activation Threshold، Activation Result، SL Candidate، Active SL Before، Active SL After، sl_improves، sl_hit، Virtual Exit Price و Expected Result دارد.
**مفروض:** Policy 1 (Current Price Activation)، ATR=2.0، TRAILING_START_ATR=1.5 (Activation Threshold=3.0)، TRAILING_STEP_ATR=0.5 (Step=1.0)، Open Price=3250.00 (BUY) / 2000.00 (SELL)، Initial SL=3245.00 (BUY) / 2005.00 (SELL)

| ID | Position Type | Activation Policy | Active_Init | Open Price | Peak Price | Current Bid/Ask | ATR | Activation Threshold | Activation Result | SL Candidate | Active SL Before | sl_improves | Active SL After | sl_hit | Virtual Exit Price | Expected Result | توضیح |
|----|---------------|-------------------|-------------|------------|------------|------------|------------|-----------------|-----|----------------------|-------------------|--------------|------------------|-------------|-----------------|--------|--------------------|-----------------|-------|
| TT1 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | 3245.00 | — | 3245.00 | — | — | **No Exit, Inactive** | سود 2.0 < Threshold 3.0 → Active نمی‌شود، Active SL=Initial SL=3245 |
| TT2 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3254.00 | 2.0 | 3.0 | **True** | 3254-1.0=3253.0 | 3245.00 | 3253>3245 ✅ | 3253.00 | 3254≤3253 ❌ | — | **Active, No Hit** | فعال شد (سود 4≥3)، Candidate=3253، Active SL→3253، Bid 3254>3253 → Hit نیست |
| TT3 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3255.00 | 2.0 | 3.0 | **True** | 3255-1.0=3254.0 | 3245.00 | 3254>3245 ✅ | 3254.00 | 3255≤3254 ❌ | — | **Active, No Hit** | فعال شد، Candidate=3254، Active SL→3254، Bid 3255>3254 → Hit نیست |
| TT4 | BUY | P1 | False | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | **True** | 3255-1.0=3254.0 | 3245.00 | 3254>3245 ✅ | 3254.00 | 3253≤3254 ✅ | 3253.00 (Bid) | **Active, Hit** | فعال شد (سود 3≥3)، Peak=3255 → Candidate=3254، Active SL→3254، Bid 3253≤3254 → Hit، Virtual Exit Price=Bid=3253 |
| TT5 | BUY | — | True | 3250.00 | 3255.00 | Bid 3254.00 | 2.0 | 3.0 | N/A (Already Active) | 3255-1.0=3254.0 | 3254.00 | 3254>3254 ❌ | 3254.00 | 3254≤3254 ✅ | 3254.00 (Bid) | **Active, Hit** | از قبل Active، Active SL=3254، Candidate=3254 (بدون بهبود)، Bid=3254 ≤ Active SL=3254 → Hit، Virtual Exit Price=Bid=3254 |
| TT6 | BUY | — | True | 3250.00 | 3256.00 | Bid 3256.00 | 2.0 | 3.0 | N/A | 3256-1.0=3255.0 | 3254.00 | 3255>3254 ✅ | 3255.00 | 3256≤3255 ❌ | — | **Active, No Hit** | از قبل Active، Peak آپدیت شد: max(3255,3256)=3256 → Candidate=3255، Active SL→3255، Bid 3256>3255 → Hit نیست |
| TT7 | BUY | — | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A | 3255-1.0=3254.0 | 3254.00 | 3254>3254 ❌ | 3254.00 | 3253≤3254 ✅ | 3253.00 (Bid) | **Active, Hit** | Retracement: Bid 3253 به Active SL=3254 رسید → Hit، Virtual Exit Price=Bid=3253 (بدون نیاز به sl_improves) |
| TT8 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **True** | 1996+1.0=1997.0 | 2005.00 | 1997<2005 ✅ | 1997.00 | 1996≥1997 ❌ | — | **Active, No Hit** | فعال شد (سود 4≥3)، Peak=1996 → Candidate=1997، Active SL→1997، Ask 1996<1997 → Hit نیست |
| TT9 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1998.00 | 2.0 | 3.0 | **False** | — (Inactive) | 2005.00 | — | 2005.00 | — | — | **No Exit, Inactive** | سود 2.0 < 3.0 → Active نمی‌شود، Active SL=Initial SL=2005 |
| TT10 | SELL | P1 | False | 2000.00 | 1995.00 | Ask 1995.00 | 2.0 | 3.0 | **True** | 1995+1.0=1996.0 | 2005.00 | 1996<2005 ✅ | 1996.00 | 1995≥1996 ❌ | — | **Active, No Hit** | فعال شد، Peak=1995 → Candidate=1996، Active SL→1996، Ask 1995<1996 → Hit نیست |
| TT11 | SELL | — | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A | 1995+1.0=1996.0 | 1996.00 | 1996<1996 ❌ | 1996.00 | 1997≥1996 ✅ | 1997.00 (Ask) | **Active, Hit** | از قبل Active، Active SL=1996، Candidate=1996 (بدون بهبود)، Ask=1997 ≥ Active SL=1996 → Hit، Virtual Exit Price=Ask=1997 |
| TT12 | BUY | — | True | 3250.00 | 3252.00 | Bid 3252.00 | 2.0 | 3.0 | N/A | 3252-1.0=3251.0 | 3251.00 | 3251>3251 ❌ | 3251.00 | 3252≤3251 ❌ | — | **Active, No Hit** | از قبل Active، Active SL=3251، Peak=3252 → Candidate=3251 (بدون بهبود)، Bid 3252>3251 → Hit نیست |

#### تست‌های وضعیت SL (TT13 تا TT32) — Fail-Closed + VALID_INACTIVE — پوشش کامل

این تست‌ها سه وضعیت را پوشش می‌دهند:
- **TT13-TT28**: SL نامعتبر → `INVALID_STATE` → Test **FAIL** (هیچ خروجی)
- **TT29-TT30**: SL معتبر اما Trailing غیرفعال → `VALID_INACTIVE` → Test **PASS** (No Trailing Action)
- **TT31-TT32**: کنترل‌های اضافی برای VALID_INACTIVE در شرایط مرزی

| ID | Position Type | Activation Policy | Active_Init | Open Price | Peak Price | Current Bid/Ask | ATR | Activation Threshold | Activation Result | SL Candidate | Active SL Before (Invalid) | Invalid Reason | sl_improves | Active SL After | sl_hit | Virtual Exit Price | Expected Status | Expected Test Result | Virtual Exit Behavior |
|----|---------------|-------------------|-------------|------------|------------|------------|------------|-----------------|-----|----------------------|-------------------|--------------|--------------------------|----------------|-------------|-----------------|--------|--------------------|-----------------|---------------------|----------------------|
| TT13 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | 0.0 | **Zero** | — | 0.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT14 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | -100.0 | **Negative** | — | -100.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT15 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | NaN | **NaN** | — | NaN | — | — | INVALID_STATE | FAIL | No Exit |
| TT16 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | +Inf | **Positive Infinity** | — | +Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT17 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | -Inf | **Negative Infinity** | — | -Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT18 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | 3250.00 | **SL == Open Price (BUY)** | — | 3250.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT19 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | 3255.00 | **SL > Open Price (BUY)** | — | 3255.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT20 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | 3260.00 | **SL far above Open (BUY)** | — | 3260.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT21 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | 0.0 | **Zero** | — | 0.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT22 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | -100.0 | **Negative** | — | -100.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT23 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | NaN | **NaN** | — | NaN | — | — | INVALID_STATE | FAIL | No Exit |
| TT24 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | +Inf | **Positive Infinity** | — | +Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT25 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | -Inf | **Negative Infinity** | — | -Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT26 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | 2000.00 | **SL == Open Price (SELL)** | — | 2000.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT27 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | 1990.00 | **SL < Open Price (SELL)** | — | 1990.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT28 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | 1980.00 | **SL far below Open (SELL)** | — | 1980.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT29 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3252.00 | 2.0 | 3.0 | **False** | — (Inactive) | 3240.00 | **Valid SL (BUY: 0 < SL < Open)** | — | 3240.00 | — | — | VALID_INACTIVE | PASS | No Trailing Action |
| TT30 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 1996.00 | 2.0 | 3.0 | **False** | — (Inactive) | 2010.00 | **Valid SL (SELL: SL > Open)** | — | 2010.00 | — | — | VALID_INACTIVE | PASS | No Trailing Action |
| TT31 | BUY | P1 | False | 3250.00 | 3250.00 | Bid 3249.00 | 2.0 | 3.0 | **False** | — (Inactive) | 3248.00 | **Valid SL at boundary (BUY: SL = Open-2)** | — | 3248.00 | — | — | VALID_INACTIVE | PASS | No Trailing Action |
| TT32 | SELL | P1 | False | 2000.00 | 2000.00 | Ask 2001.00 | 2.0 | 3.0 | **False** | — (Inactive) | 2002.00 | **Valid SL at boundary (SELL: SL = Open+2)** | — | 2002.00 | — | — | VALID_INACTIVE | PASS | No Trailing Action |

#### تست‌های اعتبارسنجی Active SL در برابر Peak Price (TT33 تا TT50) — VALID_ACTIVE / INVALID_STATE

این تست‌ها وضعیت Active SL را در حالت **Active_Init = True** پوشش می‌دهند، جایی که Active SL باید در برابر **Peak Price** (نه Open Price) اعتبارسنجی شود:

| ID | Position Type | Activation Policy | Active_Init | Open Price | Peak Price | Current Bid/Ask | ATR | Activation Threshold | Activation Result | SL Candidate | Active SL Before (Invalid) | Invalid Reason | sl_improves | Active SL After | sl_hit | Virtual Exit Price | Expected Status | Expected Test Result | Virtual Exit Behavior |
|----|---------------|-------------------|-------------|------------|------------|------------|------------|------------|-----------------|-----|----------------------|-------------------|--------------|--------------------------|----------------|-------------|-----------------|--------|--------------------|-----------------|---------------------|----------------------|
| TT33 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | 0.0 | **Zero** | — | 0.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT34 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | -100.0 | **Negative** | — | -100.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT35 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | NaN | **NaN** | — | NaN | — | — | INVALID_STATE | FAIL | No Exit |
| TT36 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | +Inf | **Positive Infinity** | — | +Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT37 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | -Inf | **Negative Infinity** | — | -Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT38 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | 3255.00 | **Active SL == Peak Bid (BUY)** | — | 3255.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT39 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | 3258.00 | **Active SL > Peak Bid (BUY)** | — | 3258.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT40 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | 3254.00 | **Valid Active SL (BUY: 0 < SL < Peak Bid)** | — | 3254.00 | 3253≤3254 ✅ | 3253.00 (Bid) | VALID_ACTIVE, Hit | PASS | Hit (Virtual Exit at Bid=3253) |
| TT41 | BUY | P1 | True | 3250.00 | 3255.00 | Bid 3256.00 | 2.0 | 3.0 | N/A (Active) | 3255-1=3254.0 | 3252.00 | **Valid Active SL (BUY: 0 < SL < Peak Bid)** | — | 3252.00 | 3256≤3252 ❌ | — | VALID_ACTIVE, No Hit | PASS | No Hit |
| TT42 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | 0.0 | **Zero** | — | 0.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT43 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | -100.0 | **Negative** | — | -100.0 | — | — | INVALID_STATE | FAIL | No Exit |
| TT44 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | NaN | **NaN** | — | NaN | — | — | INVALID_STATE | FAIL | No Exit |
| TT45 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | +Inf | **Positive Infinity** | — | +Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT46 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | -Inf | **Negative Infinity** | — | -Inf | — | — | INVALID_STATE | FAIL | No Exit |
| TT47 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | 1995.00 | **Active SL == Peak Ask (SELL)** | — | 1995.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT48 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | 1990.00 | **Active SL < Peak Ask (SELL)** | — | 1990.00 | — | — | INVALID_STATE | FAIL | No Exit |
| TT49 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1994.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | 1996.00 | **Valid Active SL (SELL: SL > Peak Ask)** | — | 1996.00 | 1994≥1996 ✅ | 1994.00 (Ask) | VALID_ACTIVE, Hit | PASS | Hit (Virtual Exit at Ask=1994) |
| TT50 | SELL | P1 | True | 2000.00 | 1995.00 | Ask 1998.00 | 2.0 | 3.0 | N/A (Active) | 1995+1=1996.0 | 1997.00 | **Valid Active SL (SELL: SL > Peak Ask)** | — | 1997.00 | 1998≥1997 ✅ | 1998.00 (Ask) | VALID_ACTIVE, Hit | PASS | Hit (Virtual Exit at Ask=1998) |

> **نکته مهم TT33-TT39 و TT42-TT48:** نشان می‌دهند که Active SL در حالت Active، در برابر **Peak Price** (نه Open Price) اعتبارسنجی می‌شود. برای BUY: `0 < Active SL < m_peak_bid`، برای SELL: `Active SL > m_peak_ask`. این باعث می‌شود Active SL معتبر بتواند از Open Price فراتر برود (BUY: SL > Open، SELL: SL < Open) که حالت طبیعی Trailing است.
> **نکته:** TT40، TT41، TT49، TT50 نشان می‌دهند که با Active SL معتبر نسبت به Peak، سیستم به حالت VALID_ACTIVE می‌رود و Hit Detection به درستی کار می‌کند.
> **نکته:** TT29-TT32 نشان می‌دهند که با SL معتبر و Activation=false، وضعیت **VALID_INACTIVE** برقرار است (نه INVALID_STATE). این حالت طبیعی پیش از فعال‌سازی Trailing است و تست باید **PASS** باشد. هیچ Trailing Action انجام نمی‌شود.
> **نکته:** Policy 2 (Peak-based Activation) با تغییر `Activation Threshold = Peak - Open` تست می‌شود. تست‌های Policy 2 در مرحله Harness Addendum جداگانه پوشش داده می‌شود.
> **نکته:** مقادیر Peak، قیمت فعلی و Stop باید منطبق باشند (Peak ≥ Bid برای BUY، Peak ≤ Ask برای SELL).
> **نکته:** در تست‌های Already Active (TT5-TT7, TT11-TT12)، Peak مقدار قبلی است که در تیک‌های قبلی ثبت شده و Active SL مقدار به‌روزشده پس از بهبودهای قبلی است.
> **نکته:** انتخاب Policy P1 یا P2 همچنان به کاربر واگذار شده است. هیچ سیاستی به‌صورت پیش‌فرض قطعی انتخاب نشده است.

#### تست‌های Gap، حاشیه و پروفایل فرضی قیمت-filled (TT51 تا TT70) —Gap-through-Stop / Edge Cases

این تست‌ها سناریوهای مرزی و Gap را پوشش می‌دهند که در PHASE04_AUDIT_REPORT.md به عنوان شکاف شناسایی شده‌اند. **مفروض:** Policy 1 (Current Price Activation)، ATR=2.0، TRAILING_START_ATR=1.5 (Threshold=3.0)، TRAILING_STEP_ATR=0.5 (Step=1.0)، Open Price=3250.00 (BUY) / 2000.00 (SELL)

**مفروض Gap/Fill در Simulation:** وقتی Gap باعث می‌شود قیمت بازار از Active SL فراتر رود (فاصله شدند)، قیمت خروج مجازی **در تیک Hit** ثبت شده است (BUY → Bid تیک Hit، SELL → Ask تیک Hit)، نه Active SL و نه قیمت fictionalé بازار. اگر Gap بدون تیک Hit معمولی پیش آید (مثلاً لاک لیمیت، fasting market)، Harness `MockMarketData.SetGap(open_bid, open_ask)` را فراخوانی می‌کند و Virtual Exit بر اساس قیمت gap'ouverture محاسبه می‌شود. در هر صورت، قیمت خروج **همیشه** قیمت واقعی قابل‌دسترس در لحظه تشخیص است، نه فرض `exit_price = m_active_sl`.

| ID | Position Type | Active_Init | Open Price | Peak Price | Current Bid/Ask | ATR | Scenario | SL Candidate | Active SL Before | sl_improves | Active SL After | sl_hit | Virtual Exit Price | Expected Status | Expected Test Result | Virtual Exit Behavior |
|----|---------------|-------------|------------|------------|------------|-----------------|-----|----------|--------------|------------------|-------------|------------------|--------|--------------------|-----------------|---------------------|----------------------|
| TT51 | BUY | True | 3250.00 | 3260.00 | Bid 3250.00 | 2.0 | **Gap-down: Bid فراتر از Active SL** | 3260-1=3259.0 | 3259.00 | 3259>3259 ❌ | 3259.00 | 3250≤3259 ✅ | 3250.00 (Bid) | VALID_ACTIVE, Gap Hit | PASS | Gap-down: Bid 3250 < Active SL=3259 → Hit، Virtual Exit=Bid=3250 (نه 3259) |
| TT52 | BUY | True | 3250.00 | 3260.00 | Bid 3255.00 | 2.0 | **Gap-down جزئی: Bid همچنان بالای Active SL** | 3260-1=3259.0 | 3259.00 | 3259>3259 ❌ | 3259.00 | 3255≤3259 ✅ | 3255.00 (Bid) | VALID_ACTIVE, Gap Hit | PASS | Gap-down جزئی: Bid 3255 < Active SL=3259 → Hit، Virtual Exit=Bid=3255 |
| TT53 | BUY | True | 3250.00 | 3260.00 | Bid 3261.00 | 2.0 | **Gap-up: Bid بالاتر از Active SL (بدون Hit)** | 3260-1=3259.0 | 3259.00 | 3259>3259 ❌ | 3259.00 | 3261≤3259 ❌ | — | VALID_ACTIVE, No Hit | PASS | Gap-up: Bid 3261 > Active SL=3259 → بدون Hit، پوزیشن preserved می‌شود |
| TT54 | SELL | True | 2000.00 | 1990.00 | Ask 2005.00 | 2.0 | **Gap-up: Ask فراتر از Active SL** | 1990+1=1991.0 | 1991.00 | 1991<1991 ❌ | 1991.00 | 2005≥1991 ✅ | 2005.00 (Ask) | VALID_ACTIVE, Gap Hit | PASS | Gap-up: Ask 2005 > Active SL=1991 → Hit، Virtual Exit=Ask=2005 (نه 1991) |
| TT55 | SELL | True | 2000.00 | 1990.00 | Ask 1999.00 | 2.0 | **Gap-up جزئی: Ask همچنان پایین‌تر از Active SL** | 1990+1=1991.0 | 1991.00 | 1991<1991 ❌ | 1991.00 | 1999≥1991 ✅ | 1999.00 (Ask) | VALID_ACTIVE, Gap Hit | PASS | Gap-up جزئی: Ask 1999 > Active SL=1991 → Hit، Virtual Exit=Ask=1999 |
| TT56 | SELL | True | 2000.00 | 1990.00 | Ask 1988.00 | 2.0 | **Gap-down: Ask پایین‌تر از Active SL (بدون Hit)** | 1990+1=1991.0 | 1991.00 | 1991<1991 ❌ | 1991.00 | 1988≥1991 ❌ | — | VALID_ACTIVE, No Hit | PASS | Gap-down: Ask 1988 < Active SL=1991 → بدون Hit، پوزیشن preserved می‌شود |
| TT57 | BUY | True | 3250.00 | 3250.00 | Bid 3250.00 | 0.0 | **Zero ATR (بدون نوسان)** | 3250-0=3250.0 | 3245.00 | Candidate invalid (SL==Peak) | 3245.00 | 3250≤3245 ❌ | — | VALID_ACTIVE, No Hit | PASS | ATR=0 → sl_candidate=3250=Peak → Candidate نامعتبر (SL<Peak می‌بایست) → sl_improves=false، Active SL=Initial=3245، Bid 3250>3245 → No Hit |
| TT58 | BUY | True | 3250.00 | 3250.00 | Bid 3250.00 | 0.0 | **Zero ATR، Active SL نامعتبر (Negative)** | 3250-0=3250.0 | -50.0 | **Negative** | — | -50.0 | — | — | INVALID_STATE | FAIL | Active SL منفی →INVALID_STATE، هیچ خروجی |
| TT59 | BUY | True | 3250.00 | 3250.00 | Bid 3250.00 | 2.0 | **Stop Level: Candidate خیلی نزدیک قیمت فعلی** | 3250-0.5=3249.5 | 3249.50 | 3249.5>3249.5 ❌ | 3249.50 | 3250≤3249.5 ❌ | — | VALID_ACTIVE, No Hit | PASS | Stop Level: Candidate=3249.5 در حد Stop Level از Bid 3250، Improvement خ्वایند false (برابر)، بدون Hit |
| TT60 | SELL | True | 2000.00 | 2000.00 | Ask 2000.00 | 2.0 | **Stop Level: Candidate خیلی نزدیک قیمت فعلی (SELL)** | 2000+0.5=2000.5 | 2000.50 | 2000.5<2000.5 ❌ | 2000.50 | 2000≥2000.5 ❌ | — | VALID_ACTIVE, No Hit | PASS | Stop Level: Candidate=2000.5 در حد Stop Level از Ask 2000، Improvement خُوايند false (برابر)، بدون Hit |
| TT61 | BUY | True | 3250.00 | 3250.00 | Bid 3250.00 | -1.0 | **Negative ATR (ورودی نامعتبر)** | 3250-(-1)=3251.0 | 3245.00 | 3251>3245 ✅ | 3251.00 | 3250≤3251 ✅ | 3250.00 (Bid) | VALID_ACTIVE, Hit | PASS | ATR منفی: sl_candidate=3251>3245 → sl_improves=true، Active SL=3251، Bid 3250≤3251 → Hit، Virtual Exit=Bid=3250 |
| TT62 | SELL | True | 2000.00 | 2000.00 | Ask 2000.00 | -1.0 | **Negative ATR (ورودی نامعتبر)** | 2000-(-1)=1999.0 | 2005.00 | 1999<2005 ✅ | 1999.00 | 2000≥1999 ✅ | 2000.00 (Ask) | VALID_ACTIVE, Hit | PASS | ATR منفی: sl_candidate=1999<2005 → sl_improves=true، Active SL=1999، Ask 2000≥1999 → Hit، Virtual Exit=Ask=2000 |
| TT63 | BUY | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | **Multi-Position: بدون تطابق Ticket (م-orang)** | — (Skip) | — | — | — | — | — | — | SKIP | SKIP | Ticket mismatch → ResetTrailing()، هیچ Process نشده، تست SKIP می‌شود |
| TT64 | BUY | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | **Hysteresis: Candidate در محدوده Step از Active SL** | 3255-1=3254.0 | 3253.50 | 3254>3253.5 ✅ | 3254.00 | 3253≤3254 ✅ | 3253.00 (Bid) | VALID_ACTIVE, Hit | PASS | Hysteresis: Candidate=3254 > Active SL=3253.5 (بهبود 0.5 < Step=1.0)، با این حال Update می‌شود (فرض بدون Hysteresis Hard-Block)، سپس Bid 3253≤3254 → Hit |
| TT65 | BUY | True | 3250.00 | 3250.00 | Bid 3245.00 | 2.0 | **Exit Priority: Trailing Hit قبل از Time Exit** | 3250-1=3249.0 | 3249.00 | 3249>3249 ❌ | 3249.00 | 3245≤3249 ✅ | 3245.00 (Bid) | VALID_ACTIVE, Hit | PASS | Trailing Hit (Bid=3245≤Active SL=3249) اولویت دارد، Time Exit checking نمی‌شود |
| TT66 | SELL | True | 2000.00 | 2000.00 | Ask 2005.00 | 2.0 | **Exit Priority: Trailing Hit قبل از Time Exit (SELL)** | 2000+1=2001.0 | 2001.00 | 2001<2001 ❌ | 2001.00 | 2005≥2001 ✅ | 2005.00 (Ask) | VALID_ACTIVE, Hit | PASS | Trailing Hit (Ask=2005≥Active SL=2001) اولویت دارد، Time Exit checking نمی‌شود |
| TT67 | BUY | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | **Spread Widening: Bid پایین، Peak بالا** | 3255-1=3254.0 | 3254.00 | 3254>3254 ❌ | 3254.00 | 3253≤3254 ✅ | 3253.00 (Bid) | VALID_ACTIVE, Hit | PASS | Spread Widening: Bid 3253 به Active SL=3254 رسید، Hit، Virtual Exit=Bid=3253 (حقیقی‌ترین قیمت قابل‌دسترس) |
| TT68 | BUY | True | 3250.00 | 3250.00 | Bid 3250.00 | 2.0 | **Active SL Re-validation حذف شده: Active SL معتبر می‌ماند** | 3250-1=3249.0 | 3249.00 | 3249>3249 ❌ | 3249.00 | 3250≤3249 ❌ | — | VALID_ACTIVE, No Hit | PASS | Active SL=3249، Peak=3250 (Active SL < Peak → معتبر)، در تیک بعدی Peak تغییر کند اما Active SL معتبر می‌ماند، بدون re-validation، sl_hit=false |
| TT69 | BUY | True | 3250.00 | 3255.00 | Bid 3253.00 | 2.0 | **Candidate نامعتبر به دلیل SL == Peak Bid** | 3255-1=3254.0 | 3254.00 | 3254>3254 ❌ | 3254.00 | 3253≤3254 ✅ | 3253.00 (Bid) | VALID_ACTIVE, Hit | PASS | Candidate=3254 < Peak=3255 (معتبر)، Improvement خُوايند false (برابر)، Active SL=3254 معتبر، Bid 3253≤3254 → Hit |
| TT70 | SELL | True | 2000.00 | 1995.00 | Ask 1997.00 | 2.0 | **Candidate نامعتبر به دلیل SL == Peak Ask** | 1995+1=1996.0 | 1996.00 | 1996<1996 ❌ | 1996.00 | 1997≥1996 ✅ | 1997.00 (Ask) | VALID_ACTIVE, Hit | PASS | Candidate=1996 > Peak=1995 (معتبر)، Improvement خُوايند false (برابر)، Active SL=1996 معتبر، Ask 1997≥1996 → Hit |

> **نکته مهم TT51-TT56:** Gap-through-stop سناریوها — وقتی Gap باعث می‌شود قیمت از Active SL فراتر رود، قیمت خروج مجازی **در تیک Hit** ثبت شده است (BUY → Bid، SELL → Ask)، نه Active SL. این واقعیت P/L simulation را دقیق‌تر می‌کند و از فرض `exit_price = m_active_sl` جلوگیری می‌کند.
> **نکته TT57-TT58:** Zero ATR و ATR منفی به عنوان ورودی نامعتبر، سیستم Fail-Closed می‌روید.
> **نکته TT59-TT60:** Stop Level مرز — Candidate در همان محدوده Stop Level، improvement 명백 نیست، بدون Hit.
> **نکته TT61-TT62:** ATR منفی (ورودی نامعتبر) — در Simulation بدون Validate، محاسبات ادامه می‌یابد اما در EA اصلی باید رفض شود.
> **نکته TT63:** Ticket mismatch → ResetTrailing()، هیچ Processing نشده، SKIP.
> **نکته TT64:** Hysteresis margin — Candidate در محدوده Step از Active SL. در این‌재 پشتیبانی Hard-Block ندارد (بهینه‌سازی phase 5).
> **نکته TT65-TT66:** Exit Priority — Trailing Hit قبل از Time Exit می‌overleden.
> **نکته TT67:** Spread Widening — Bid پایین‌تر از Peak، Hit detection بر اساس Bid، Virtual Exit=Bid.
> **نکته TT68:** **Active SL Re-validation حذف شده:** یک‌بار Active SL معتبر ثبت شد، در تیک‌های بعدی نسبت به Peak باز اعتبارسنجی نمی‌شود. فقط مقدار نامعتبر (صفر، منفی، NaN، ±Inf) باعث INVALID_STATE می‌شود.
> **نکته TT69-TT70:** Candidate نامعتبر به دلیل SL == Peak (BUY) / SL == Peak Ask (SELL) — مرزی نامعتبر، Improvement خُوايند false.

> **نکته:** Policy 2 (Peak-based Activation) با تغییر `Activation Threshold = Peak - Open` تست می‌شود. تست‌های Policy 2 در مرحله Harness Addendum جداگانه پوشش داده می‌شود. نتایج دو سیاست مخلوط نمی‌شوند.

### A5-2. P1 — Current Price Activation Test Matrix (جدول مستقل)

**مفروض:** ATR=2.0، TRAILING_START_ATR=1.5 (Threshold=3.0)، TRAILING_STEP_ATR=0.5 (Step=1.0)
**فرمول Activation:** BUY: `current_bid - open_price >= threshold` | SELL: `open_price - current_ask >= threshold`

| ID | Position Type | Open Price | Initial SL | Current Bid/Ask | Peak Price | ATR | Threshold | Activation Profit | Activation Result | Active SL (Init) | SL Candidate | sl_improves | Active SL (After) | sl_hit | Virtual Exit Price | Expected Result |
|----|---------------|------------|------------|-----------------|------------|-----|-----------|-------------------|-------------------|------------------|--------------|-------------|-------------------|--------|--------------------|-----------------|
| P1-TT1 | BUY | 3250.00 | 3245.00 | Bid 3252.00 | 3252.00 | 2.0 | 3.0 | 2.0 | **False** | 3245.00 | — | — | 3245.00 | — | — | No Exit, Inactive |
| P1-TT2 | BUY | 3250.00 | 3245.00 | Bid 3253.00 | 3253.00 | 2.0 | 3.0 | 3.0 | **True** (Exact) | 3245.00 | 3253-1=3252.0 | 3252>3245 ✅ | 3252.00 | 3253≤3252 ❌ | — | Active, No Hit |
| P1-TT3 | BUY | 3250.00 | 3245.00 | Bid 3254.00 | 3254.00 | 2.0 | 3.0 | 4.0 | **True** | 3245.00 | 3254-1=3253.0 | 3253>3245 ✅ | 3253.00 | 3254≤3253 ❌ | — | Active, No Hit |
| P1-TT4 | BUY | 3250.00 | 3245.00 | Bid 3255.00 | 3255.00 | 2.0 | 3.0 | 5.0 | **True** | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3255≤3254 ❌ | — | Active, No Hit |
| P1-TT5 | BUY | 3250.00 | 3245.00 | Bid 3253.00 | 3256.00 | 2.0 | 3.0 | 3.0 | **True** | 3245.00 | 3256-1=3255.0 | 3255>3245 ✅ | 3255.00 | 3253≤3255 ✅ | 3253.00 (Bid) | Active, Hit (Retracement) |
| P1-TT6 | BUY | 3250.00 | 3245.00 | Bid 3252.00 | 3255.00 | 2.0 | 3.0 | 2.0 | **False** | 3245.00 | — (Inactive) | — | 3245.00 | — | — | No Exit, Inactive |
| P1-TT7 | BUY | 3250.00 | 3245.00 | Bid 3254.00 | 3255.00 | 2.0 | 3.0 | N/A (Active) | N/A | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3254≤3254 ✅ | 3254.00 (Bid) | Active, Hit (Already Active) |
| P1-TT8 | BUY | 3250.00 | 3245.00 | Bid 3255.00 | 3255.00 | 2.0 | 3.0 | N/A (Active) | N/A | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3255≤3254 ❌ | — | Active, No Hit (Already Active) |
| P1-TT9 | BUY | 3250.00 | 3245.00 | Bid 3252.00 | 3255.00 | 2.0 | 3.0 | N/A (Active) | N/A | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3252≤3254 ✅ | 3252.00 (Bid) | Active, Hit (Already Active, Retracement) |
| P1-TT10 | SELL | 2000.00 | 2005.00 | Ask 1998.00 | 1998.00 | 2.0 | 3.0 | 2.0 | **False** | 2005.00 | — | — | 2005.00 | — | — | No Exit, Inactive |
| P1-TT11 | SELL | 2000.00 | 2005.00 | Ask 1997.00 | 1997.00 | 2.0 | 3.0 | 3.0 | **True** (Exact) | 2005.00 | 1997+1=1998.0 | 1998<2005 ✅ | 1998.00 | 1997≥1998 ❌ | — | Active, No Hit |
| P1-TT12 | SELL | 2000.00 | 2005.00 | Ask 1996.00 | 1996.00 | 2.0 | 3.0 | 4.0 | **True** | 2005.00 | 1996+1=1997.0 | 1997<2005 ✅ | 1997.00 | 1996≥1997 ❌ | — | Active, No Hit |
| P1-TT13 | SELL | 2000.00 | 2005.00 | Ask 1995.00 | 1995.00 | 2.0 | 3.0 | 5.0 | **True** | 2005.00 | 1995+1=1996.0 | 1996<2005 ✅ | 1996.00 | 1995≥1996 ❌ | — | Active, No Hit |
| P1-TT14 | SELL | 2000.00 | 2005.00 | Ask 1997.00 | 1994.00 | 2.0 | 3.0 | 3.0 | **True** | 2005.00 | 1994+1=1995.0 | 1995<2005 ✅ | 1995.00 | 1997≥1995 ✅ | 1997.00 (Ask) | Active, Hit (Retracement) |
| P1-TT15 | SELL | 2000.00 | 2005.00 | Ask 1998.00 | 1995.00 | 2.0 | 3.0 | 2.0 | **False** | 2005.00 | — (Inactive) | — | 2005.00 | — | — | No Exit, Inactive |
| P1-TT16 | SELL | 2000.00 | 2002.00 | Ask 1996.00 | 1996.00 | 2.0 | 3.0 | N/A (Active) | N/A | 2002.00 | 1996+1=1997.0 | 1997<2002 ✅ | 1997.00 | 1996≥1997 ❌ | — | Active, No Hit (Already Active) |
| P1-TT17 | SELL | 2000.00 | 2002.00 | Ask 1997.00 | 1996.00 | 2.0 | 3.0 | N/A (Active) | N/A | 2002.00 | 1996+1=1997.0 | 1997<2002 ✅ | 1997.00 | 1997≥1997 ✅ | 1997.00 (Ask) | Active, Hit (Already Active) |
| P1-TT18 | SELL | 2000.00 | 2002.00 | Ask 1995.00 | 1995.00 | 2.0 | 3.0 | N/A (Active) | N/A | 2002.00 | 1995+1=1996.0 | 1996<2002 ✅ | 1996.00 | 1995≥1996 ❌ | — | Active, No Hit (Already Active, Retracement) |

### A5-3. P2 — Peak Favorable Activation Test Matrix (جدول مستقل)

**مفروض:** ATR=2.0، TRAILING_START_ATR=1.5 (Threshold=3.0)، TRAILING_STEP_ATR=0.5 (Step=1.0)
**فرمول Activation:** BUY: `peak_bid - open_price >= threshold` | SELL: `open_price - peak_ask >= threshold`
**نکته:** در P2، Activation بر اساس Peak است، نه قیمت فعلی. Peak همیشه ≥ Bid (BUY) یا ≤ Ask (SELL) است.

| ID | Position Type | Open Price | Initial SL | Current Bid/Ask | Peak Price | ATR | Threshold | Activation Profit (Peak-Open) | Activation Result | Active SL (Init) | SL Candidate | sl_improves | Active SL (After) | sl_hit | Virtual Exit Price | Expected Result |
|----|---------------|------------|------------|-----------------|------------|-----|-----------|-------------------------------|-------------------|------------------|--------------|-------------|-------------------|--------|--------------------|-----------------|
| P2-TT1 | BUY | 3250.00 | 3245.00 | Bid 3252.00 | 3252.00 | 2.0 | 3.0 | 2.0 | **False** | 3245.00 | — | — | 3245.00 | — | — | No Exit, Inactive |
| P2-TT2 | BUY | 3250.00 | 3245.00 | Bid 3253.00 | 3253.00 | 2.0 | 3.0 | 3.0 | **True** (Exact) | 3245.00 | 3253-1=3252.0 | 3252>3245 ✅ | 3252.00 | 3253≤3252 ❌ | — | Active, No Hit |
| P2-TT3 | BUY | 3250.00 | 3245.00 | Bid 3254.00 | 3254.00 | 2.0 | 3.0 | 4.0 | **True** | 3245.00 | 3254-1=3253.0 | 3253>3245 ✅ | 3253.00 | 3254≤3253 ❌ | — | Active, No Hit |
| P2-TT4 | BUY | 3250.00 | 3245.00 | Bid 3252.00 | 3255.00 | 2.0 | 3.0 | 5.0 | **True** | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3252≤3254 ✅ | 3252.00 (Bid) | Active, Hit (Current Bid < Active SL) |
| P2-TT5 | BUY | 3250.00 | 3245.00 | Bid 3255.00 | 3255.00 | 2.0 | 3.0 | 5.0 | **True** | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3255≤3254 ❌ | — | Active, No Hit |
| P2-TT6 | BUY | 3250.00 | 3245.00 | Bid 3253.00 | 3256.00 | 2.0 | 3.0 | 6.0 | **True** | 3245.00 | 3256-1=3255.0 | 3255>3245 ✅ | 3255.00 | 3253≤3255 ✅ | 3253.00 (Bid) | Active, Hit |
| P2-TT7 | BUY | 3250.00 | 3245.00 | Bid 3252.00 | 3252.00 | 2.0 | 3.0 | 2.0 | **False** | 3245.00 | — (Inactive) | — | 3245.00 | — | — | No Exit, Inactive |
| P2-TT8 | BUY | 3250.00 | 3245.00 | Bid 3254.00 | 3255.00 | 2.0 | 3.0 | N/A (Active) | N/A | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3254≤3254 ✅ | 3254.00 (Bid) | Active, Hit (Already Active) |
| P2-TT9 | BUY | 3250.00 | 3245.00 | Bid 3255.00 | 3255.00 | 2.0 | 3.0 | N/A (Active) | N/A | 3245.00 | 3255-1=3254.0 | 3254>3245 ✅ | 3254.00 | 3255≤3254 ❌ | — | Active, No Hit (Already Active) |
| P2-TT10 | SELL | 2000.00 | 2005.00 | Ask 1998.00 | 1998.00 | 2.0 | 3.0 | 2.0 | **False** | 2005.00 | — | — | 2005.00 | — | — | No Exit, Inactive |
| P2-TT11 | SELL | 2000.00 | 2005.00 | Ask 1997.00 | 1997.00 | 2.0 | 3.0 | 3.0 | **True** (Exact) | 2005.00 | 1997+1=1998.0 | 1998<2005 ✅ | 1998.00 | 1997≥1998 ❌ | — | Active, No Hit |
| P2-TT12 | SELL | 2000.00 | 2005.00 | Ask 1996.00 | 1996.00 | 2.0 | 3.0 | 4.0 | **True** | 2005.00 | 1996+1=1997.0 | 1997<2005 ✅ | 1997.00 | 1996≥1997 ❌ | — | Active, No Hit |
| P2-TT13 | SELL | 2000.00 | 2005.00 | Ask 1998.00 | 1995.00 | 2.0 | 3.0 | 5.0 | **True** | 2005.00 | 1995+1=1996.0 | 1996<2005 ✅ | 1996.00 | 1998≥1996 ✅ | 1998.00 (Ask) | Active, Hit (Current Ask > Active SL) |
| P2-TT14 | SELL | 2000.00 | 2005.00 | Ask 1997.00 | 1994.00 | 2.0 | 3.0 | 6.0 | **True** | 2005.00 | 1994+1=1995.0 | 1995<2005 ✅ | 1995.00 | 1997≥1995 ✅ | 1997.00 (Ask) | Active, Hit |
| P2-TT15 | SELL | 2000.00 | 2005.00 | Ask 1998.00 | 1995.00 | 2.0 | 3.0 | 5.0 | **True** | 2005.00 | 1995+1=1996.0 | 1996<2005 ✅ | 1996.00 | 1998≥1996 ✅ | 1998.00 (Ask) | Active, Hit |
| P2-TT16 | SELL | 2000.00 | 2002.00 | Ask 1996.00 | 1996.00 | 2.0 | 3.0 | N/A (Active) | N/A | 2002.00 | 1996+1=1997.0 | 1997<2002 ✅ | 1997.00 | 1996≥1997 ❌ | — | Active, No Hit (Already Active) |
| P2-TT17 | SELL | 2000.00 | 2002.00 | Ask 1997.00 | 1996.00 | 2.0 | 3.0 | N/A (Active) | N/A | 2002.00 | 1996+1=1997.0 | 1997<2002 ✅ | 1997.00 | 1997≥1997 ✅ | 1997.00 (Ask) | Active, Hit (Already Active) |
| P2-TT18 | SELL | 2000.00 | 2002.00 | Ask 1995.00 | 1995.00 | 2.0 | 3.0 | N/A (Active) | N/A | 2002.00 | 1995+1=1996.0 | 1996<2002 ✅ | 1996.00 | 1995≥1996 ❌ | — | Active, No Hit (Already Active, Retracement) |

> **نکته مهم:** جداول P1 و P2 کاملاً مستقل هستند. نتایج دو سیاست با یکدیگر مخلوط نمی‌شوند. انتخاب سیاست نهایی فقط با تأیید صریح کاربر انجام می‌شود.

### A6. هیچ Trailing Stop در EA اصلی فعال نمی‌شود

`m_trailing_stop_enabled` در Constructor پیش‌فرض `false` باقی می‌ماند. فعال‌سازی تنها از طریق Test Harness و برای تست انجام می‌شود.

---

## ب) طرح اعتبارسنجی (B) — مسیر واحد

### B1. اصل: EvaluateEntry() مسیر اصلی و واحد باقی می‌ماند

`ValidateSignal()` به عنوان **Pre-Filter جداگانه** یا **Helper Function** باقی می‌ماند، اما مسیر تصمیم‌گیری ورود فقط `EvaluateEntry()` است.

### B2. قوانین ValidateSignal که در EvaluateEntry وجود ندارند

| # | قانون | وضعیت در EvaluateEntry | اقدام |
|---|-------|----------------------|-------|
| V1 | `signal.is_valid` | ✅ Layer 2 | حفظ |
| V2 | `score >= SIGNAL_MIN_SCORE` | ✅ Layer 3 | حفظ |
| V3 | **Direction Validation** (BUY/SELL فقط) | ❌ | **افزودن** |
| V4 | **Price > 0 و NaN/Infinity Check** | ❌ | **افزودن** |
| V5 | **SL/TP Logic** (BUY: SL<Entry<TP, SELL: TP<Entry<SL) | ❌ | **افزودن** |
| V6 | **Risk:Reward ≥ 1.5** | ❌ | **افزودن** |
| V7 | **Spread Normality** | ✅ Layer 6 | حفظ (حذف تکرار از ValidateSignal) |
| V8 | **Stop Level Compliance** (SL/TP distance ≥ stop_level) | ❌ | **افزودن** |
| V9 | **Signal Age ≤ 10s** | ❌ | **افزودن** |
| V10 | **Risk Guardian Validation** | ✅ Layer 5 | حفظ |

### B3. جدول ترتیب نهایی Validation در EvaluateEntry (12 لایه)

| لایه | نام | شرط بررسی | منبع |Fail Message |
|------|-----|-----------|------|-------------|
| 1 | Rate Limit | `TimeCurrent() - m_last_entry_attempt < 60s` | EvaluateEntry | RATE_LIMIT |
| 2 | Signal Validity | `signal.is_valid == true` | EvaluateEntry + V1 | Invalid signal |
| 3 | Score Threshold | `signal.final_score >= 60` | EvaluateEntry + V2 | Score too low |
| 4 | Directional Conflict | `!signal.has_conflict` | EvaluateEntry | Engine conflict |
| 5 | Direction Valid | `direction == BUY || SELL` | **V3** | Invalid direction |
| 6 | Price Levels | `entry>0 && sl>0 && tp>0 && !NaN/Inf` | **V4** | Invalid prices |
| 7 | SL/TP Logic | `BUY: sl<entry<tp, SELL: tp<entry<sl` | **V5** | Invalid SL/TP |
| 8 | Risk Guardian | `ValidateNewPosition() == true` | EvaluateEntry + V10 | Risk blocked |
| 9 | Spread Normality | `IsSpreadNormal() == true` | EvaluateEntry + V7 | Abnormal spread |
| 10 | Risk:Reward | `RR >= 1.5` | **V6** | RR too low |
| 11 | Stop Level | `SL/TP distance >= stop_level` | **V8** | Too close |
| 12 | Signal Freshness | `signal_age <= 10s` | **V9** | Signal too old |

### B4.Threshold و سیاست ریسک — بدون تغییر

| پارامتر | مقدار | منبع | تغییر؟ |
|---------|-------|------|--------|
| SIGNAL_MIN_SCORE | 60 | Config.mqh:37 | ❌ خیر |
| SIGNAL_WAIT_SCORE | 70 | Config.mqh:38 | ❌ خیر |
| SIGNAL_QUALITY_SCORE | 80 | Config.mqh:39 | ❌ خیر |
| MIN_RR_RATIO | 1.5 | ValidateSignal:598 | ❌ خیر |
| MAX_HOLD_HOURS | 4 | EntryExitLogic:354 | ❌ خیر |
| TRAILING_START_ATR | 1.5 | Config.mqh:76 | ❌ خیر |
| TRAILING_STEP_ATR | 0.5 | Config.mqh:77 | ❌ خیر |

---

## ج) طرح Safety Architecture (C) — بدون تغییر قفل‌ها

### C1. سه Flag — بدون تغییر و false

| Flag | مقدار | فایل:خط | تغییر؟ |
|------|-------|---------|--------|
| LIVE_ENABLED | false | Config.mqh:13 | ❌ خیر |
| REAL_TRADING_AUTHORIZED | false | Config.mqh:14 | ❌ خیر |
| PRODUCTION_DEPLOYMENT | false | Config.mqh:15 | ❌ خیر |

### C2. Inp_EnableLiveTrading — فعال نمی‌شود

```cpp
// Calvert_Gold_Scalper.mq5:56
input bool Inp_EnableLiveTrading  = LIVE_ENABLED;  // false
```

### C3. هیچ Gate اجرایی جدید به EA اصلی اضافه نمی‌شود

Gate فعلی در `OnTick()` خط 249 باقی می‌ماند:
```cpp
if(Inp_EnableLiveTrading && LIVE_ENABLED)
{
    ProcessTradingSignals();  // هرگز اجرا نمی‌شود چون هر دو false
}
```

### C4. هیچ OrderSend/Buy/Sell/PositionClose — مجاز نیست

- `g_trade` در EA Include شده اما هرگز برای اجرا استفاده نمی‌شود
- تمام مسیرها Simulation Logging هستند
- Test Harness هم از `PositionSelectByTicket` واقعی استفاده نمی‌کند (Mock)

### C5. هیچ برنامه‌ای برای Phase 05 — ارائه یا اجرا نمی‌شود

---

## د) طرح Rate Limit (D) — مستندسازی بدون تغییر

### D1. رفتار فعلی

| رویداد | m_last_entry_attempt | m_consecutive_rejections |
|--------|---------------------|-------------------------|
| **Accepted** (Entry موفق) | به‌روز به `TimeCurrent()` | Reset به 0 |
| **Rejected** (Layer 2-12 fail) | **تغییر نمی‌کند** | Increment |
| **Rate Limit Hit** | **تغییر نمی‌کند** | **Increment نمی‌شود** |

### D2. تست‌ها از Clock کنترل‌شده استفاده می‌کنند

Test Harness باید `TimeCurrent()` را Mock کند یا wrapper بدهد تا:
- تست Rate Limit بدون انتظار واقعی ۶۰ ثانیه اجرا شود
- تست‌های Deterministic و Repeatable باشند

### D3. تغییر سیاست Rate Limit — تصمیم جداگانه

هرگونه تغییر (مثلا آپدیت `m_last_entry_attempt` در هر فراخوانی) نیازمند تأیید جداگانه است و در این برنامه含まれ نمی‌شود.

---

## ه) Simulation Harness — اولویت اصلی (E)

### E1. اصل: Harness قبل از اصلاح منطق

Test Harness **مستقل** ساخته می‌شود، تست‌های Baseline ثبت می‌شوند، **سپس** اصلاحات اعمال می‌شوند.

### E2. معماری Harness

```
Test_EntryExitLogic.mq5 (فایل تست جداگانه، در EA اصلی Include نمی‌شود)
├── Mock Classes
│   ├── MockMarketData : CMarketDataEngine
│   ├── MockSignalAggregator : CSignalAggregator
│   ├── MockRiskGuardian : CRiskGuardian
│   ├── MockAccountInfo : AccountInfoCache
│   └── MockPositionManager : مدیریت پوزیشن‌های مجازی
├── Test Runner
│   ├── EntryTests (TE1-TE8)
│   ├── ExitTests (TX1-TX9)
│   ├── TrailingTests (TT1-TT70)
│   ├── RateLimitTests (RL1-RL3)
│   └── RegressionTests (RG1-RG5)
└── Reporter
    ├── Pass/Fail per test
    ├── Summary report (Markdown)
    └── JSON output for CI
```

### E3. Mock Dependencies — مشخصات

| وابستگی | Mock Strategy |
|----------|---------------|
| **Market Data** | `MockMarketData.SetBidAsk(bid, ask)`, `SetATR(value)`, `SetSpread(value)`, `SetSpreadNormal(true/false)` |
| **Signal Aggregator** | `MockSignalAggregator.SetNextSignal(AggregatedSignal)` — очередی از سیگنال‌های پیش‌تعریف شده |
| **Risk Guardian** | `MockRiskGuardian.SetValidateResult(bool, error_msg)` — کنترل Pass/Fail |
| **Time** | `MockTime.SetCurrent(datetime)` — کنترل کامل ساعت برای Rate Limit و Signal Age |
| **Positions** | `MockPositionManager.AddPosition(MockPosition)` — پوزیشن‌های مجازی با Ticket تصاعدی |
| **Account** | `MockAccountInfo.SetBalance(equity, free_margin)` |

### E4. پوزیشن‌های Virtual/Mock — هیچ پوزیشن واقعی

```cpp
struct MockPosition
{
    ulong ticket;
    ENUM_POSITION_TYPE type;
    double open_price;
    double sl;
    double tp;
    datetime open_time;
    double current_profit;  // برای تست Time Exit
};
```

`PositionSelectByTicket`، `PositionGetDouble`، `PositionGetInteger` همه روی این ساختار Mock کار می‌کنند.

### E5. معیار Pass/Fail و خروجی ممیزی

```cpp
struct TestResult
{
    string test_id;
    string name;
    bool passed;
    string expected;
    string actual;
    string details;
};

class TestReporter
{
    void AddResult(const TestResult& r);
    void PrintSummary();  // کنسول
    void SaveMarkdown("TestReport.md");  // فایل
    void SaveJSON("TestReport.json");    // برای CI
};
```

**خروجی مثال:**
```
=== TEST SUMMARY ===
TE1  Signal Invalid        PASS
TE2  Score Below Min       PASS
TE3  Conflict Reject       PASS
TE4  Valid BUY HIGH        PASS
TE5  Valid BUY GOOD        PASS
TE6  Valid BUY ACCEPTABLE  PASS
TX1  SL Hit BUY            PASS
TX2  TP Hit BUY            PASS
TX3  Signal Reversal       PASS
TX4  Reversal Low Score    PASS
TX5  SL Hit SELL           PASS
TX6  No Exit HOLD          PASS
TX7  Time Exit No Profit   PASS
TX8  Time Exit Profit      PASS (HOLD)
TT1  Trailing Not Active   PASS
TT2  Trailing Hit          PASS
TT3  Trailing No Hit       PASS
TT4  Trailing SELL Hit     PASS
RL1  Rate Limit Block      PASS
RL2  Rate Limit Pass       PASS
RG1  Regression Baseline   PASS
---
TOTAL: 20/20 PASS
```

### E6. ثبت Baseline — تست وضعیت فعلی اول

قبل از هر اصلاحی، Harness روی کد **actuall** اجرا می‌شود تا:
- باگ‌های موجود (Trailing Stop، ValidateSignal غیرفعال، Rate Limit) مستند شوند
- نتایج Baseline به عنوان مرجع برای Regression Test ذخیره شود

### E7. پوشش کامل سناریوها

| دسته | تست‌ها | توضیح |
|------|--------|-------|
| Entry | TE1-TE8 | Invalid، Low Score، Conflict، Valid (HIGH/GOOD/ACCEPTABLE)، Rate Limit |
| Exit | TX1-TX9 | SL، TP، Reversal (High/Low Score)، HOLD، Time Exit (Profit/Loss) |
| Trailing | TT1-TT70 | Inactive، Hit، No Hit، SELL، Activation Threshold، Invalid States، Peak Validation، Gap/Edge Cases |
| Rate Limit | RL1-RL3 | Block، Pass After Wait، Rejection Not Update |
| Regression | RG1-RG5 | Baseline vs After Fix Comparison |

### E8. استقلال کامل

- هیچ Live Trading فعال نمی‌شود
- هیچ بازار زنده، داده تصادفی، ساعت واقعی
- هیچ OrderSend، PositionClose، PositionModify
- قابل اجرا در Strategy Tester یا اسکریپت مستقل MQL5

---

## و) اصلاح ترتیب مراحل (F) — بازطراحی شده

مراحل زیر مراحل داخلی **Phase 04 — Remediation** هستند و نباید با فازهای اصلی توسعه پروژه (Phase 01 تا Phase 05) اشتباه شوند.

| Remediation Step | نام | توصیفات | خروجی | تأیید لازم؟ |
|------------------|-----|----------|-------|-------------|
| **Phase 04 — Remediation Step 1** | تکمیل Test Matrix و Mock Design | نهایی کردن تمام سناریوها، تعریف Interface Mock‌ها، تأیید با شما | `TEST_MATRIX.md`، `MOCK_DESIGN.md` | ✅ بله |
| **Phase 04 — Remediation Step 2** | طراحی Simulation Harness مستقل | پیاده‌سازی Mock Classes، Test Runner، Reporter در فایل `Test_EntryExitLogic.mq5` | فایل Harness کامل | ✅ بله |
| **Phase 04 — Remediation Step 3** | ثبت Baseline از رفتار فعلی | اجرای Harness روی کد فعلی، ذخیره نتایج Baseline | `BASELINE_REPORT.md`، `Baseline.json` | ✅ بله |
| **Phase 04 — Remediation Step 4** | بررسی و تأیید نتایج Baseline | شما نتایج Baseline را بررسی و تأیید می‌کنید (باگ‌ها مستند شده) | تأیید/تغییر درخواست | ✅ بله |
| **Phase 04 — Remediation Step 5** | اصلاح Validation | ادغام قوانین V3-V9 در EvaluateEntry، حذف تکرار، حفظ Thresholdها | `EntryExitLogic.mqh` تغییر یافته | ✅ بله |
| **Phase 04 — Remediation Step 6** | اصلاح Trailing Stop | Peak Tracking، Activation Logic، Hit/Improve Separation | `EntryExitLogic.mqh` تغییر یافته | ✅ بله |
| **Phase 04 — Remediation Step 7** | Regression Test | اجرای مجدد Harness، مقایسه با Baseline، گزارش تفاوت | `REGRESSION_REPORT.md` | ✅ بله |
| **Phase 04 — Remediation Step 8** | Final Review و گزارش نهایی | کامپایل، بررسی Safety Locks، گزارش Phase 04 Final | `PHASE04_FINAL_REPORT_V2.md` | ✅ بله |

**هیچ مرحله‌ای بدون تأیید صریح شما آغاز نمی‌شود.**
**این مراحل داخلی فاز ۰۴ هستند و هیچ ارتباطی با Phase 01 تا Phase 05 توسعه اصلی پروژه ندارند.**

---

## ز) تفکیک Scope (G)

### G1. Must Fix (الزاماً باید اصلاح شود)

| مورد | فایل | دلیل |
|------|------|------|
| Trailing Stop باگ منطقی و Peak Tracking | EntryExitLogic.mqh | ویژگی کار نمی‌کند |
| ValidateSignal قوانین در مسیر اصلی | EntryExitLogic.mqh | ۶ لایه ناقص است |
| Test Harness برای ممیزی | Test_EntryExitLogic.mq5 (جدید) | بدون تست، اصلاح اعتبارسنجی نمی‌شود |

### G2. Optional (اختیاری — نیازمند تصمیم جداگانه)

| مورد | فایل | دلیل |
|------|------|------|
| Rate Limit برای Reject‌ها | EntryExitLogic.mqh | تغییر رفتار، نیاز به Design Review |
| استفاده REAL_TRADING_AUTHORIZED/PRODUCTION_DEPLOYMENT | Calvert_Gold_Scalper.mqh | فقط برای Phase 05 |
| تراکم‌های Hysteresis در Trailing | EntryExitLogic.mqh | بهینه‌سازی، نه باگ |

### G3. خارج از Scope (در این فاز انجام نمی‌شود)

| مورد | دلیل |
|------|------|
| Phase 05 پیاده‌سازی | غیرمجاز |
| تغییر Thresholdهای ریسک/سیگنال | نیاز به تأیید جداگانه |
| بهینه‌سازی عملکرد (Performance) | اولویت پایین |
| تغییرات UI/پارامترهای Input | اولویت پایین |

### G4. موارد نیازمند تصمیم کاربر

| تصمیم | توضیح |
|--------|-------|
| آیا Rate Limit در Reject‌ها هم آپدیت شود؟ | تاثیر بر رفتار در بازار نوسانی |
| آیا Trailing Stop پیش‌فرض در EA فعال شود؟ | فعلاً false، فقط Test Harness |
| آیا ValidateSignal به عنوان تابع عمومی باقی بماند؟ | برای استفاده‌های احتمالی دیگر |

---

## ح) تاریخ Strategy Tester — بررسی محیط/اعتبار گزارش

**وضعیت:** فایل تنظیمات `backtest_phase04_config.set` تاریخ `2026.03.01-15` دارد اما لاگ‌های تستر `2026.11.25-30` و `2026.11.20-25` را نشان می‌دهند.

**تحلیل:**
- فایل Config به‌روزرسانی نشده برای تاریخ‌های جدید
- داده‌های تیک XAUUSD از `2026.02.04` موجود است (لاگ: "ticks data begins from 2026.02.04")
- تستر تحت Wine headless گزارش HTML/XML تولید نمی‌کند — فقط لاگ متنی
- **این مشکل محیط/رپورتینگ است، نه باگ سورس** — نیازی به تغییر سورس نیست

**اقدام پیشنهادی:** در مرحله تست (مرحله ۳)، Config با تاریخ معتبر (مثلاً 2026.03.01-15 که تیک دارد) به‌روزرسانی شود و تستر مجدداً اجرا شود برای ثبت گزارش کامل.

---

## ط) محدودیت‌های قطعی — تأیید مجدد

| محدودیت | وضعیت |
|---------|-------|
| هیچ فایل سورسی تغییر نمی‌کند | ✅ |
| هیچ کامپایل اجرا نمی‌شود | ✅ |
| هیچ تست اجرا نمی‌شود | ✅ |
| LIVE_ENABLED = false | ✅ |
| REAL_TRADING_AUTHORIZED = false | ✅ |
| PRODUCTION_DEPLOYMENT = false | ✅ |
| Inp_EnableLiveTrading فعال نمی‌شود | ✅ |
| هیچ سفارش واقعی/آزمایشی ارسال نمی‌شود | ✅ |
| هیچ معامله اجرا نمی‌شود | ✅ |
| هیچ قفل ایمنی تغییر/حذف نمی‌شود | ✅ |
| Phase 05 آغاز نمی‌شود | ✅ |

---

## منتظر تأیید نهایی

این سند `PHASE04_REMEDIATION_PLAN_V2.md` کامل است و برای بازبینی نهایی شما آماده است.

### خلاصه آنچه اصلاح شد در V2:

| بخش | تغییر در V2 |
|------|-------------|
| **Trailing Stop** | منطق فعال‌سازی دقیق (P1/P2 جداگانه)، Peak Tracking کامل با Init/Update/Reset، جدا کردن Hit از Improve، وضعیت INVALID_STATE با Fail-Closed، رفتار Gap/Bid-Ask، سناریوهای تست منطبق |
| **Invalid Active SL** | وضعیت INVALID_STATE تعریف شده، Fail-Closed برای صفر/منفی/NaN/±Inf/نامعتبر نسبت به Reference Price، تست‌های TT13-TT70 اضافه شده (Initial SL، Active SL vs Peak، Gap/Edge Cases) |
| **Activation Policy** | P1 (Current Price) و P2 (Peak Favorable) به صورت مجزا قابل تست، هیچ کدام به عنوان پیش‌فرض ثبت نشده، انتخاب نهایی با تأیید کاربر |
| **Validation** | جدول ۱۲ لایه کامل با منبع هر قانون، Thresholdها ثابت، مسیر واحد EvaluateEntry |
| **Safety** | تأکید صریح عدم تغییر هر سه Flag، عدم اضافه Gate، عدم Phase 05 |
| **Rate Limit** | مستندسازی کامل رفتار فعلی، Clock کنترل‌شده برای تست، تغییر سیاست به عنوان تصمیم جداگانه |
| **Simulation Harness** | معماری کامل با Mock Dependencies، MockPosition فقط برای SL اولیه، پوزیشن‌های Virtual، معیار Pass/Fail، Baseline → Regression، پوشش کامل |
| **ترتیب مراحل** | Phase 04 — Remediation Step 1 تا Step 8 (داخل فاز ۰۴، قابلة اشتباه با فازهای اصلی توسعه) |
| **Scope** | Must Fix / Optional / Out of Scope / User Decision — تفکیک صریح |
| **Strategy Tester Date** | به عنوان مشکل محیط شناسایی، نه باگ سورس |

### ابهام‌های باقی‌مانده (نیاز به تصمیم شما):

1. **Rate Limit Policy:** آیا `m_last_entry_attempt` در هر فراخوانی (نه فقط موفقیت) آپدیت شود؟
2. **Trailing Stop Default:** آیا در EA اصلی بعد از تست فعال شود (Config input)؟
3. **ValidateSignal Retention:** آیا تابع `ValidateSignal()` به عنوان API عمومی باقی بماند؟
4. **Test Harness Location:** فایل تست در کجا قرار بگیرد؟ (`Tests/` folder یا کنار EA؟)

### ترتیب اجرای پیشنهادی (پس از تأیید):

1. **مرحله ۱:** Test Matrix و Mock Design → تأیید شما
2. **مرحله ۲:** Simulation Harness پیاده‌سازی → تأیید شما
3. **مرحله ۳:** Baseline Run → تأیید نتایج شما
4. **مرحله ۵-۶:** اصلاح Validation و Trailing Stop → تأیید شما
5. **مرحله ۷:** Regression Test → تأیید شما
6. **مرحله ۸:** Final Report

**آیا این برنامه برای بازبینی نهایی شما آماده است؟**  
منتظر تایید شما برای آغاز **Phase 04 — Remediation Step 1** می‌مانم.

---

### گزارش نهایی تغییرات (Final Report)

**۱. اصلاحات دقیق انجام‌شده در سند:**

| # | بخش | اصلاح |
|---|------|--------|
| ۱ | A1 — Activation Policy | افزودن جداسازی صریح تست‌های P1 و P2؛ هیچ سیاست به عنوان پیش‌فرض ثبت نشد؛ انتخاب نهایی فقط با تأیید کاربر |
| ۲ | A2 — Active SL | **اصلاح اساسی: Active SL validation به Peak Price تغییر یافت (نه Open Price)**؛ افزودن وضعیت `INVALID_STATE` با Fail-Closed؛ اعتبارسنجی SL برای صفر/منفی/NaN/±Inf/نامعتبر نسبت به Reference Price؛ توضیح منبع MockPosition برای Harness |
| ۳ | A4 — Gap/Bid-Ask | تأکید بر قیمت خروج مجازی = Bid (BUY) / Ask (SELL) از تیک Hit؛ عدم استفاده از SL فرض به عنوان قیمت خروج |
| ۴ | A5 — Test Matrix | بازسازی جدول TT1-TT12 با ستون‌های دقیق؛ **افزودن TT13-TT70 (58 تست)**: TT13-TT32 برای Initial SL (VALID_INACTIVE/INVALID_STATE)، TT33-TT50 برای Active SL در برابر Peak Price (VALID_ACTIVE/INVALID_STATE)، TT51-TT70 برای Gap/Edge Cases**؛ جداسازی P1/P2 |
| ۵ | F — Remediation Phas | تغییر نام‌گذاری به `Phase 04 — Remediation Step 1` تا `Step 8`؛ توضیح عدم اشتباه با فازهای اصلی توسعه |
| ۶ | C — Safety Constraints | تأیید مجدد سه قفل ایمنی بدون تغییر؛ عدم فعال‌سازی `Inp_EnableLiveTrading`؛ عدم اضافه کردن OrderSend/PositionClose |

**۲. جدول کامل TT1 تا TT12:**
متوفر در بخش A5 این سند (TT1-TT12 در جدول اصلی، TT13-TT32 در تست‌های Invalid SL).

**۳. تست‌های Invalid Active SL (Initial SL validation):**
TT13-TT32 (20 تست کامل: 8 Invalid BUY + 8 Invalid SELL + 4 Valid SL but Inactive control) — پوشش کامل Zero، Negative، NaN، +Inf، -Inf، SL=Open Price، SL>Open (BUY)، SL<Open (SELL)، SL far above/below Open، و کنترل‌های معتبر-but-inactive. همه با نتیجه `FAIL (INVALID_STATE)` یا `PASS (VALID_INACTIVE)`.

**۳-ب. تست‌های Active SL در برابر Peak Price (Active_Init = True):**
TT33-TT50 (18 تست کامل: 7 Invalid BUY + 7 Invalid SELL + 4 Valid Active SL control) — پوشش کامل Active SL validation در برابر Peak Price. برای BUY: `0 < Active SL < Peak Bid`، برای SELL: `Active SL > Peak Ask`. نشانه اینکه Active SL معتبر می‌تواند از Open Price فراتر برود (BUY: SL > Open، SELL: SL < Open).

**۳-ج. تست‌های Gap، حاشیه و Edge Case (TT51-TT70):**
TT51-TT70 (20 تست کامل) — پوشش Gap-through-Stop (TT51-TT56)، Zero ATR (TT57)، Negative ATR (TT61-TT62)، Stop Level (TT59-TT60)، Ticket Mismatch (TT63)، Hysteresis (TT64)، Exit Priority (TT65-TT66)، Spread Widening (TT67)، Active SL Re-validation حذف شده (TT68)، Candidate SL == Peak (TT69-TT70). همه با Expect Result و Virtual Exit Price مشخص.

**۴. تست‌های جداگانه P1 و P2:**
P1 (Current Price Activation): P1-TT1 تا P1-TT18 (18 تست).
P2 (Peak Favorable Activation): P2-TT1 تا P2-TT18 (18 تست).
نتایج دو سیاست مخلوط نمی‌شوند.

**۵. وضعیت تمام محدودیت‌های ایمنی:**
| محدودیت | وضعیت |
|---------|-------|
| LIVE_ENABLED = false | ✅ بدون تغییر |
| REAL_TRADING_AUTHORIZED = false | ✅ بدون تغییر |
| PRODUCTION_DEPLOYMENT = false | ✅ بدون تغییر |
| Inp_EnableLiveTrading فعال نمی‌شود | ✅ |
| هیچ سفارش واقعی/آزمایشی ارسال نمی‌شود | ✅ |
| هیچ OrderSend/Buy/Sell/PositionClose/PositionModify در مسیر اجرایی | ✅ |
| Simulation Harness فقط از Virtual Position و Mock استفاده می‌کند | ✅ |
| Phase 05 آغاز نمی‌شود | ✅ |

**۶. فهرست فایل‌های تغییرکرده:**
- `PHASE04_REMEDIATION_PLAN_V2.md` (فایل واحد تغییر یافته)

**۷. تأیید عدم دستکاری/اجرا:**
✅ هیچ فایل سورس MQL5 تغییر نکرده است.
✅ هیچ کامپایل اجرا نشده است.
✅ هیچ تست اجرا نشده است.
✅ هیچ Simulation Harness ساخته نشده است.
✅ هیچ فایل دیگری تغییر نکرده است.
✅ هیچ تصمیمی به‌جای کاربر گرفته نشده است.
✅ این مأموریت صرفاً برای نهایی‌سازی مستندات Phase 04 است.

**آیا این برنامه برای بازبینی نهایی شما آماده است؟**  
منتظر تایید صریح شما برای آغاز **Phase 04 — Remediation Step 1** می‌مانم.