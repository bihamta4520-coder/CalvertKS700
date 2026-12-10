# PHASE04_REMEDIATION_PLAN_V2.md — Audit Report

**Date:** 2026-12-01  
**Scope:** Audit of remediation plan against 6 explicit requirements + identification of missing test cases

---

## 1. Validation Rules — Current State vs Requirements

### Requirement 1: Separate validation rules for Initial / Candidate / Active SL

| SL Type | Current Rule (BUY) | Current Rule (SELL) | Status |
|---------|-------------------|---------------------|--------|
| **Initial SL** | `0 < SL < Open Price` | `SL > Open Price` | ✅ Defined (lines 286-290, 323-329) |
| **Candidate Trailing SL** | `0 < SL < Peak Bid` | `SL > Peak Ask` | ✅ Defined (lines 286-290, 323-329) |
| **Active SL** | `0 < SL < Peak Bid` | `SL > Peak Ask` | ✅ Defined (lines 286-290, 323-329) |

**Verdict:** Rules are correctly separated and documented in two tables (lines 286-290 and 323-329). Active SL correctly uses Peak Price, not Open Price.

---

### Requirement 2: Active SL must allow profitable trailing stop to cross entry price

| Scenario | Document Support | Evidence |
|----------|------------------|----------|
| BUY: Active SL > Open Price allowed | ✅ | Line 290: `0 < Active SL < Peak Bid`. Since Peak Bid > Open in profit, Active SL can exceed Open. |
| SELL: Active SL < Open Price allowed | ✅ | Line 290: `Active SL > Peak Ask`. Since Peak Ask < Open in profit, Active SL can be below Open. |
| Test confirmation | ✅ | TT40: BUY Open=3250, Peak=3255, Active SL=3254 (>Open) → VALID_ACTIVE<br>TT41: BUY Open=3250, Peak=3255, Active SL=3252 (>Open) → VALID_ACTIVE<br>TT49: SELL Open=2000, Peak=1995, Active SL=1996 (<Open) → VALID_ACTIVE<br>TT50: SELL Open=2000, Peak=1995, Active SL=1997 (<Open) → VALID_ACTIVE |

**Verdict:** ✅ Fully satisfied. Active SL validation against Peak Price naturally permits crossing Open Price.

---

### Requirement 3: Separate invalid-state detection from stop-hit detection

| Aspect | Current Implementation | Status |
|--------|----------------------|--------|
| BUY Hit: `Bid <= Active SL` | Line 184: `sl_hit = (si.bid <= m_active_sl)` | ✅ |
| SELL Hit: `Ask >= Active SL` | Line 186: `sl_hit = (si.ask >= m_active_sl)` | ✅ |
| Hit check uses Active SL (not Candidate) | Lines 176-179, 180-187 | ✅ |
| INVALID_STATE only for invalid SL *value* (zero, NaN, ±Inf, beyond reference) | Lines 296-303, 308-313, 316-320 | ✅ |
| Valid triggered stop never classified as INVALID_STATE | Lines 180-187, 316-320 | ✅ |

**Verdict:** ✅ Hit detection is separate from validation. INVALID_STATE only triggers on SL *value* invalidity, not on price crossing.

---

### Requirement 4: Validate candidate trailing stops against updated favorable peak

| Check | Current Implementation | Status |
|-------|----------------------|--------|
| BUY Candidate < Peak Bid | Formula: `sl_candidate = m_peak_bid - step*atr` (line 150). Since step*atr > 0, candidate < peak naturally. | ⚠️ **Implicit only** — no explicit validation guard |
| SELL Candidate > Peak Ask | Formula: `sl_candidate = m_peak_ask + step*atr` (line 152). Candidate > peak naturally. | ⚠️ **Implicit only** |
| BUY Improvement: `candidate > m_active_sl` | Line 159: `sl_improves = (sl_candidate > m_active_sl)` | ✅ |
| SELL Improvement: `candidate < m_active_sl` | Line 161: `sl_improves = (sl_candidate < m_active_sl)` | ✅ |
| Explicit candidate validation before sl_improves | Table line 328 says "Candidate رد می‌شود" but **code lacks validation** (lines 148-174) | ❌ **Gap** |

**Critical Gap:** The pseudocode (lines 148-174) does **not** validate Candidate SL against Peak before `sl_improves` check. If `step*atr <= 0` (ATR=0, negative ATR, or zero step), Candidate could equal or exceed Peak, and `sl_improves` could incorrectly pass, promoting an invalid Candidate to Active SL.

**Required Fix:** Add explicit Candidate validation:
```cpp
// ۴-۵. Validate Candidate against Peak BEFORE sl_improves
bool candidate_valid = false;
if(type == POSITION_TYPE_BUY)
    candidate_valid = (sl_candidate < m_peak_bid && sl_candidate > 0 && MathIsValidNumber(sl_candidate));
else
    candidate_valid = (sl_candidate > m_peak_ask && sl_candidate > 0 && MathIsValidNumber(sl_candidate));

// ۵. sl_improves Check — ONLY if candidate valid
bool sl_improves = false;
if(candidate_valid && m_active_sl_valid)
{
    if(type == POSITION_TYPE_BUY)
        sl_improves = (sl_candidate > m_active_sl);
    else
        sl_improves = (sl_candidate < m_active_sl);
}
```

---

### Requirement 5: Explicit processing order

| Step | Current Order (Lines 260-264, 109-203) | Matches Requirement? |
|------|----------------------------------------|---------------------|
| 1. Update Peak | Line 122-129: `m_peak_bid = MathMax(m_peak_bid, si.bid)` | ✅ |
| 2. Activation Check | Lines 132-142 | ✅ |
| 3. Calculate SL Candidate | Lines 148-152 | ✅ |
| 4. Validate Candidate → sl_improves | Lines 154-167 (but **missing candidate validation**) | ⚠️ Partial |
| 5. Improve Active SL if appropriate | Lines 170-174 | ✅ |
| 6. Evaluate SL Hit (vs Active SL) | Lines 176-187 | ✅ |
| 7. Exit Decision | Lines 190-202 | ✅ |

**Verdict:** ✅ Order is correctly defined and implemented, **except** Candidate validation step is missing (see Requirement 4).

---

### Requirement 6: Review all 68 test cases + identify missing cases

#### Test Inventory (from document)
| Test Group | Count | IDs |
|------------|-------|-----|
| Core Trailing (TT1-TT12) | 12 | TT1-TT12 |
| Initial SL Validation (TT13-TT32) | 20 | TT13-TT32 |
| Active SL vs Peak (TT33-TT50) | 18 | TT33-TT50 |
| P1 Current Price Activation | 18 | P1-TT1 to P1-TT18 |
| P2 Peak Favorable Activation | 18 | P2-TT1 to P2-TT18 |
| **Total Documented** | **86** | (user cited 68; actual count 86 with overlap) |

#### Coverage Analysis of Documented Tests

| Requirement | Covered by Tests | Gaps |
|-------------|------------------|------|
| Initial SL validation (zero, neg, NaN, ±Inf, =Open, >Open BUY, <Open SELL) | TT13-TT32 ✅ | — |
| Active SL vs Peak (zero, neg, NaN, ±Inf, =Peak, >Peak BUY, <Peak SELL) | TT33-TT50 ✅ | — |
| VALID_INACTIVE (valid SL, not active) | TT29-TT32 ✅ | — |
| VALID_ACTIVE with Hit / No Hit | TT40, TT41, TT49, TT50 ✅ | — |
| Activation P1 / P2 separate | P1-TT1-18, P2-TT1-18 ✅ | — |
| Retracement hit after improvement | TT4, TT7, TT11, P1-TT5, P1-TT9, P1-TT14, P2-TT4, P2-TT6, P2-TT13-15 ✅ | — |
| Same-tick activation + hit | TT4 (P1 BUY), P2-TT4 (P2 BUY) ✅ | — |
| Candidate = Active SL (no improvement) | TT5, TT6, TT7, TT11, TT12, P1-TT7-9, P2-TT8-9, P2-TT16-18 ✅ | — |
| Active SL exactly at Peak (invalid) | TT38 (BUY), TT47 (SELL) ✅ | — |
| Active SL beyond Peak (invalid) | TT39 (BUY), TT48 (SELL) ✅ | — |

---

## 2. Missing Test Cases — Critical Gaps

### A. Gap-Through-Stop Scenarios (Not Tested)

| ID | Scenario | Expected Behavior |
|----|----------|-------------------|
| **GT1** | BUY: Adverse gap down opens **below** Active SL. First tick Bid < Active SL. | **SL HIT** at gap open Bid. Exit price = first tick Bid. |
| **GT2** | SELL: Adverse gap up opens **above** Active SL. First tick Ask > Active SL. | **SL HIT** at gap open Ask. Exit price = first tick Ask. |
| **GT3** | BUY: Favorable gap up opens **above** Peak. Peak updates to gap open Bid. | **No Hit**. Trailing continues from new Peak. Candidate = new Peak - step*atr. |
| **GT4** | SELL: Favorable gap down opens **below** Peak. Peak updates to gap open Ask. | **No Hit**. Trailing continues from new Peak. Candidate = new Peak + step*atr. |
| **GT5** | BUY: Gap opens **between** Active SL and Peak. Bid > Active SL but < Peak. | **No Hit** (Bid > Active SL). Peak may or may not update. |

**Why Critical:** Document A4 (line 418) specifies gap behavior but no tests verify it. Gap-through-stop is a primary failure mode in live trading.

---

### B. Same-Tick Trailing Activation Edge Cases (Partially Tested)

| ID | Scenario | Why Missing |
|----|----------|-------------|
| **ST1** | **P2 Policy:** Peak already above threshold at tick start. Current price **below** Active SL in same tick. Activation + Hit same tick. | P2-TT4 covers Peak > threshold, Current < Active SL → Hit. ✅ Covered. |
| **ST2** | **P1 Policy:** Current price triggers activation AND Current ≤ Initial SL in same tick. | **Impossible with valid Initial SL** (Initial SL < Open, Current ≥ Open+threshold > Open > Initial SL). No test needed. |
| **ST3** | Activation + Improvement + Hit **all in same tick**. | Requires Candidate ≥ Current Price. With Candidate = Peak - step*atr and Peak = Current (new high), Candidate < Current always. **Impossible with step*atr > 0**. No test needed. |
| **ST4** | **Zero/Negative ATR:** Candidate = Peak (BUY) or Candidate = Peak (SELL). Candidate validation should reject. | **Missing** — no test for ATR ≤ 0. Candidate becomes invalid (not < Peak for BUY). |
| **ST5** | **Zero Step:** TRAILING_STEP_ATR = 0. Candidate = Peak. Should be invalid. | **Missing** — no test for zero step. |

---

### C. Candidate SL Explicit Validation (Not Tested)

| ID | Scenario | Expected |
|----|----------|----------|
| **CV1** | BUY: ATR = 0 → Candidate = Peak Bid → **Invalid** (not < Peak). sl_improves = false. | Candidate rejected, Active SL unchanged. |
| **CV2** | BUY: Negative ATR → Candidate > Peak → **Invalid**. | Candidate rejected. |
| **CV3** | SELL: ATR = 0 → Candidate = Peak Ask → **Invalid** (not > Peak). | Candidate rejected. |
| **CV4** | BUY: TRAILING_STEP_ATR = 0 → Candidate = Peak → **Invalid**. | Candidate rejected. |
| **CV5** | BUY: Candidate valid but ≤ Active SL → sl_improves = false. | No update (already tested in TT5, TT6, etc.). |

---

### D. Stop Level Compliance (Broker Minimum Distance)

| ID | Scenario | Expected |
|----|----------|----------|
| **SL1** | BUY: Candidate SL within `stop_level` points of current Bid. | Candidate rejected or adjusted per broker rules. `sl_improves = false`. |
| **SL2** | SELL: Candidate SL within `stop_level` points of current Ask. | Candidate rejected. |
| **SL3** | Active SL hit, but exit price would violate stop level. | Exit at market (gap), not at Active SL. Document A4 line 418 covers this but no test. |

---

### E. Hysteresis / Chattering Prevention

| ID | Scenario | Expected |
|----|----------|----------|
| **HC1** | BUY: Candidate within `TRAILING_STEP_ATR × ATR` of Active SL (e.g., Active=3250, Candidate=3250.2, Step=1.0). | No update logged, Active SL unchanged. Document A4 line 417 mentions this — **no test**. |

---

### F. Multi-Position Trailing Interaction

| ID | Scenario | Expected |
|----|----------|----------|
| **MP1** | Position A trailing active. Position B opens. `OnTrailingStart` called for B. | Position A trailing **reset** (single `m_trailing_ticket`). Document line 76 shows single ticket tracker. **No test**. |
| **MP2** | Trailing active for Position A. Position A closes (TP/SL/Manual). | `ResetTrailing()` called. **No test**. |

---

### G. Exit Reason Priority (Trailing vs Signal Reversal vs Time Exit)

| ID | Scenario | Expected |
|----|----------|----------|
| **ER1** | Trailing SL Hit AND Signal Reversal in same tick. | Single exit, reason = TRAILING_STOP_HIT (or documented priority). TX3/TX4 test reversal but not with trailing active. **No test**. |
| **ER2** | Trailing SL Hit AND Time Exit (MAX_HOLD_HOURS) in same tick. | Priority defined. **No test**. |

---

### H. Peak Tracking Edge Cases

| ID | Scenario | Expected |
|----|----------|----------|
| **PK1** | BUY: Price makes new Peak, then retraces below Active SL **in same tick** (impossible in MQL5 single-tick model). | N/A — single tick = single price. |
| **PK2** | BUY: Price flat for many ticks. Peak unchanged. Active SL unchanged. | No hit, no improvement. Implicitly covered. |
| **PK3** | BUY: Spread widens dramatically. Bid drops, Ask rises. Peak tracks Bid only. | Peak unchanged (Bid didn't exceed). Hit uses Bid. **No explicit test**. |

---

## 3. Discrepancies: Spec Table vs Pseudocode

| # | Spec Table Claim | Pseudocode Reality | Impact |
|---|------------------|-------------------|--------|
| 1 | "Candidate SL validated before sl_improves" (line 328) | **No validation in code** (lines 148-174) | High — invalid Candidate could promote |
| 2 | "Active SL always validated against Peak before Hit Check" (line 334) | **Only checks `m_active_sl_valid` flag**, not value vs current Peak (lines 180-187) | Medium — stale Active SL could become invalid if Peak moves adversely (theoretically impossible for BUY/SELL monotonic peak, but gap could cause issues) |
| 3 | "Fail-Closed on INVALID_STATE: no hit, no improve" (lines 316-320) | Code checks `m_active_sl_valid` flag only. If flag=true but value invalid, hit check runs. | Medium — flag and value validity not re-synced |

---

## 4. Required Revisions to PHASE04_REMEDIATION_PLAN_V2.md

### Revision 1: Add Explicit Candidate Validation in Pseudocode (A2, lines 148-174)

```cpp
// ۴. محاسبه SL Candidate (بر اساس Peak، در هر تیک Active)
double sl_candidate;
if(type == POSITION_TYPE_BUY)
    sl_candidate = m_peak_bid - (TRAILING_STEP_ATR * atr);
else
    sl_candidate = m_peak_ask + (TRAILING_STEP_ATR * atr);

// ۴-۵. اعتبارسنجی Candidate در برابر Peak (الزام — جلوگیری از ترقی Candidate نامعتبر)
bool candidate_valid = false;
if(type == POSITION_TYPE_BUY)
{
    candidate_valid = (sl_candidate > 0.0) 
                     && MathIsValidNumber(sl_candidate)
                     && (sl_candidate < m_peak_bid);  // باید زیر Peak باشد
}
else
{
    candidate_valid = (sl_candidate > 0.0)
                     && MathIsValidNumber(sl_candidate)
                     && (sl_candidate > m_peak_ask);  // باید بالای Peak باشد
}

// ۵. بررسی sl_improves نسبت به Active SL — فقط اگر Candidate معتبر باشد
bool sl_improves = false;
if(candidate_valid && m_active_sl_valid)
{
    if(type == POSITION_TYPE_BUY)
        sl_improves = (sl_candidate > m_active_sl);
    else
        sl_improves = (sl_candidate < m_active_sl);
}
else
{
    sl_improves = false;  // Fail-Closed: Candidate نامعتبر یا Active SL نامعتبر → بهبود yok
}
```

### Revision 2: Add Active SL Re-Validation Before Hit Check (A2, lines 176-187)

```cpp
// ۷. Hit Detection: همیشه نسبت به Active SL
//    پیش از Hit Check: Active SL را در برابر Peak جاری اعتبارسنجی کن
bool sl_hit = false;
if(m_active_sl_valid)
{
    // Re-validate Active SL against CURRENT Peak (Fail-Closed if invalid)
    bool active_sl_still_valid = false;
    if(type == POSITION_TYPE_BUY)
        active_sl_still_valid = (m_active_sl > 0.0) && MathIsValidNumber(m_active_sl) && (m_active_sl < m_peak_bid);
    else
        active_sl_still_valid = (m_active_sl > 0.0) && MathIsValidNumber(m_active_sl) && (m_active_sl > m_peak_ask);
    
    if(active_sl_still_valid)
    {
        if(type == POSITION_TYPE_BUY)
            sl_hit = (si.bid <= m_active_sl);
        else
            sl_hit = (si.ask >= m_active_sl);
    }
    else
    {
        // Active SL became invalid (e.g., gap, external change) → Fail-Closed
        m_active_sl_valid = false;
        sl_hit = false;
    }
}
```

### Revision 3: Add Missing Test Cases to Test Matrix

Add new section **A5-4. Gap & Edge Case Test Matrix (TT51-TT70)**

| ID | Position | Policy | Active_Init | Open | Peak | Current Bid/Ask | ATR | Step | Scenario | Expected |
|----|----------|--------|-------------|------|------|-----------------|-----|------|----------|----------|
| TT51 | BUY | P1 | True | 3250 | 3255 | Bid 3240 (Gap) | 2.0 | 0.5 | **Adverse Gap Down**: Open 3250, Active SL 3245, Gap opens Bid 3240 | SL HIT at Bid 3240. Exit=3240. |
| TT52 | SELL | P1 | True | 2000 | 1995 | Ask 2010 (Gap) | 2.0 | 0.5 | **Adverse Gap Up**: Open 2000, Active SL 1996, Gap opens Ask 2010 | SL HIT at Ask 2010. Exit=2010. |
| TT53 | BUY | P1 | True | 3250 | 3255 | Bid 3260 (Gap) | 2.0 | 0.5 | **Favorable Gap Up**: Peak updates to 3260. Candidate=3259. No Hit. | Active, No Hit. Peak=3260. |
| TT54 | SELL | P1 | True | 2000 | 1995 | Ask 1990 (Gap) | 2.0 | 0.5 | **Favorable Gap Down**: Peak updates to 1990. Candidate=1991. No Hit. | Active, No Hit. Peak=1990. |
| TT55 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 0.0 | 0.5 | **Zero ATR**: Candidate = Peak = 3255 (Invalid). | Candidate rejected. Active SL unchanged. |
| TT56 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | -1.0 | 0.5 | **Negative ATR**: Candidate > Peak (Invalid). | Candidate rejected. |
| TT57 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.0 | **Zero Step**: Candidate = Peak = 3255 (Invalid). | Candidate rejected. |
| TT58 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Stop Level**: Candidate within stop_level of Bid. | Candidate rejected (or adjusted per broker). |
| TT59 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Hysteresis**: Candidate = Active SL + 0.2 (within Step×ATR=1.0). | No update logged. Active SL unchanged. |
| TT60 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Multi-Position**: Trailing active on Ticket 1. New position Ticket 2 opens. | Ticket 1 trailing Reset. Ticket 2 starts fresh. |
| TT61 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Position Close**: Trailing active. Position hits TP. | ResetTrailing() called. m_trailing_active=false. |
| TT62 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Reversal + Trailing Hit Same Tick**: Signal reversal + Bid ≤ Active SL. | Single exit. Reason = TRAILING_STOP_HIT (priority). |
| TT63 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Time Exit + Trailing Active**: Hold ≥ 4hrs + Bid ≤ Active SL. | Priority defined. Exit reason documented. |
| TT64 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Spread Widening at Hit**: Bid hits Active SL, Ask far away. | Hit uses Bid. Exit = Bid. |
| TT65 | BUY | P1 | True | 3250 | 3255 | Bid 3252 | 2.0 | 0.5 | **Active SL Re-Validation**: Peak drops (theoretical). Active SL now ≥ Peak. | Fail-Closed: m_active_sl_valid=false, No Hit. |
| TT66 | BUY | — | False | 3250 | 3250 | Bid 3253 | 2.0 | 0.5 | **Activation Threshold Exact**: Profit = 3.0, Threshold = 3.0. | Activate. (P1-TT2 covers) |
| TT67 | SELL | — | False | 2000 | 2000 | Ask 1997 | 2.0 | 0.5 | **Activation Threshold Exact**: Profit = 3.0, Threshold = 3.0. | Activate. (P1-TT11 covers) |
| TT68 | BUY | P2 | False | 3250 | 3253 | Bid 3251 | 2.0 | 0.5 | **P2 Activation**: Peak=3253 (profit 3.0), Current=3251 (< Peak). | Activate. Candidate=3252. Hit? 3251≤3252 → YES. |
| TT69 | BUY | P1 | True | 3250 | 3255 | Bid 3254 | 2.0 | 0.5 | **Candidate Valid but No Improve**: Candidate=3254, Active=3254. | sl_improves=false. Hit check vs Active=3254. |
| TT70 | SELL | P1 | True | 2000 | 1995 | Ask 1996 | 2.0 | 0.5 | **Candidate Valid but No Improve**: Candidate=1996, Active=1996. | sl_improves=false. Hit check vs Active=1996. |

---

### Revision 4: Update Test Count Summary (Final Report Section)

| Test Group | Current Count | Revised Count |
|------------|---------------|---------------|
| Core Trailing (TT1-TT12) | 12 | 12 |
| Initial SL Validation (TT13-TT32) | 20 | 20 |
| Active SL vs Peak (TT33-TT50) | 18 | 18 |
| **Gap & Edge Cases (TT51-TT70)** | **0** | **20** |
| P1 Current Price Activation | 18 | 18 |
| P2 Peak Favorable Activation | 18 | 18 |
| **Total** | **86** | **106** |

---

## 5. Concise Change Report

| # | Change | Location | Type |
|---|--------|----------|------|
| 1 | Add explicit Candidate SL validation against Peak before `sl_improves` | A2, UpdateTrailingPeaks pseudocode (lines 148-174) | **Critical Fix** |
| 2 | Add Active SL re-validation against current Peak before Hit Check | A2, UpdateTrailingPeaks pseudocode (lines 176-187) | **Critical Fix** |
| 3 | Add 20 Gap & Edge Case tests (TT51-TT70) | New section A5-4 | **Test Coverage** |
| 4 | Update Final Report test counts (86 → 106) | Section "گزارش نهایی تغییرات" | **Documentation** |
| 5 | Document Candidate validation in spec table (line 328) | Table A5, line 328 | **Consistency** |
| 6 | Document Active SL re-validation in spec table (line 334) | Table A5, line 334 | **Consistency** |

---

## 6. Safety Constraints — Verified Intact

| Constraint | Status |
|------------|--------|
| No source files modified | ✅ |
| No compilation executed | ✅ |
| No tests executed | ✅ |
| LIVE_ENABLED = false | ✅ |
| REAL_TRADING_AUTHORIZED = false | ✅ |
| PRODUCTION_DEPLOYMENT = false | ✅ |
| Inp_EnableLiveTrading not enabled | ✅ |
| No live orders simulated | ✅ |
| Phase 05 not started | ✅ |
| P1/P2 policy not selected | ✅ |

---

## 7. Summary

**The remediation plan correctly implements Requirements 1-3 and 5.** Active SL validation against Peak Price (not Open Price) is properly specified and tested.

**Two critical implementation gaps exist in the pseudocode:**
1. **Missing Candidate SL validation** — Table claims it exists; code lacks it.
2. **Missing Active SL re-validation** before Hit Check — Table claims it; code only checks boolean flag.

**20 missing test cases identified** covering gap-through-stop, zero/negative ATR, zero step, stop level, hysteresis, multi-position, exit priority, spread widening, and Active SL re-validation.

**Ready for your review.** Upon confirmation, I will apply the 6 revisions above to PHASE04_REMEDIATION_PLAN_V2.md.