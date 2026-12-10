# TEST MATRIX — Phase 04 Remediation Step 1

**Date:** 2026-12-01  
**Scope:** TT1–TT70 (Trailing Stop Tests) + TE1–TE8 (Entry) + TX1–TX9 (Exit) + RL1–RL3 (Rate Limit) + RG1–RG5 (Regression)  
**Source of Truth:** PHASE04_REMEDIATION_PLAN_V2.md (Sections A5, A5-2, A5-3, E7)  
**Constraints:** No production source changes, no compilation, no live trading, all safety flags remain false.

---

## 1. Test ID Mapping

| Test Group | IDs | Count | Description |
|------------|-----|-------|-------------|
| **Trailing Core** | TT1–TT12 | 12 | Activation, Hit, No Hit, SELL symmetry |
| **Initial SL Validation** | TT13–TT32 | 20 | Zero, Negative, NaN, ±Inf, SL=Open, SL>Open (BUY), SL<Open (SELL), boundary controls |
| **Active SL vs Peak** | TT33–TT50 | 18 | Zero, Negative, NaN, ±Inf, SL=Peak, SL>Peak (BUY), SL<Peak (SELL), valid controls |
| **Gap / Edge Cases** | TT51–TT70 | 20 | Gap-through-stop, Zero ATR, Negative ATR, Stop Level, Multi-Position, Hysteresis, Exit Priority, Spread Widening, Active SL Re-validation Removed, Candidate == Peak |
| **Policy P1 (Current Price)** | P1-TT1–P1-TT18 | 18 | Independent P1 activation matrix |
| **Policy P2 (Peak Favorable)** | P2-TT1–P2-TT18 | 18 | Independent P2 activation matrix |
| **Entry** | TE1–TE8 | 8 | Invalid signal, Low Score, Conflict, Valid (HIGH/GOOD/ACCEPTABLE), Rate Limit |
| **Exit** | TX1–TX9 | 9 | SL Hit, TP Hit, Reversal (High/Low Score), HOLD, Time Exit (Profit/Loss) |
| **Rate Limit** | RL1–RL3 | 3 | Block, Pass After Wait, Rejection Not Update |
| **Regression** | RG1–RG5 | 5 | Baseline vs After Fix comparison |

**Total Test Cases: 131** (70 trailing + 36 policy-specific + 8 entry + 9 exit + 3 rate limit + 5 regression)

---

## 2. Detailed TT1–TT70 Matrix

### 2.1 Core Trailing Tests (TT1–TT12)

Per PHASE04_REMEDIATION_PLAN_V2.md Section A5. Assumptions: Policy 1 (Current Price Activation), ATR=2.0, TRAILING_START_ATR=1.5 (Threshold=3.0), TRAILING_STEP_ATR=0.5 (Step=1.0), Open=3250.00 (BUY)/2000.00 (SELL), Initial SL=3245.00/2005.00.

| ID | Position | Active_Init | Open | Peak | Current Bid/Ask | Activation Result | SL Candidate | Active SL Before | sl_improves | Active SL After | sl_hit | Virtual Exit Price | Expected Result |
|----|----------|-------------|------|------|-----------------|-------------------|--------------|------------------|-------------|-----------------|--------|-------------------|-----------------|
| TT1 | BUY | False | 3250 | 3250 | Bid 3252 | False | — | 3245 | — | 3245 | — | — | No Exit, Inactive |
| TT2 | BUY | False | 3250 | 3250 | Bid 3254 | True | 3253 | 3245 | ✅ | 3253 | ❌ | — | Active, No Hit |
| TT3 | BUY | False | 3250 | 3250 | Bid 3255 | True | 3254 | 3245 | ✅ | 3254 | ❌ | — | Active, No Hit |
| TT4 | BUY | False | 3250 | 3255 | Bid 3253 | True | 3254 | 3245 | ✅ | 3254 | ✅ | 3253 (Bid) | Active, Hit |
| TT5 | BUY | True | 3250 | 3255 | Bid 3254 | N/A | 3254 | 3254 | ❌ | 3254 | ✅ | 3254 (Bid) | Active, Hit |
| TT6 | BUY | True | 3250 | 3256 | Bid 3256 | N/A | 3255 | 3254 | ✅ | 3255 | ❌ | — | Active, No Hit |
| TT7 | BUY | True | 3250 | 3255 | Bid 3253 | N/A | 3254 | 3254 | ❌ | 3254 | ✅ | 3253 (Bid) | Active, Hit |
| TT8 | SELL | False | 2000 | 2000 | Ask 1996 | True | 1997 | 2005 | ✅ | 1997 | ❌ | — | Active, No Hit |
| TT9 | SELL | False | 2000 | 2000 | Ask 1998 | False | — | 2005 | — | 2005 | — | — | No Exit, Inactive |
| TT10 | SELL | False | 2000 | 1995 | Ask 1995 | True | 1996 | 2005 | ✅ | 1996 | ❌ | — | Active, No Hit |
| TT11 | SELL | True | 2000 | 1995 | Ask 1997 | N/A | 1996 | 1996 | ❌ | 1996 | ✅ | 1997 (Ask) | Active, Hit |
| TT12 | BUY | True | 3250 | 3252 | Bid 3252 | N/A | 3251 | 3251 | ❌ | 3251 | ❌ | — | Active, No Hit |

### 2.2 Initial SL Validation (TT13–TT32) — Fail-Closed + VALID_INACTIVE

| ID | Position | Active_Init | Open | Current Bid/Ask | Active SL (Invalid) | Invalid Reason | Expected Status | Expected Test Result | Virtual Exit |
|----|----------|-------------|------|-----------------|---------------------|----------------|-----------------|---------------------|--------------|
| TT13 | BUY | False | 3250 | Bid 3252 | 0.0 | Zero | INVALID_STATE | FAIL | No Exit |
| TT14 | BUY | False | 3250 | Bid 3252 | -100 | Negative | INVALID_STATE | FAIL | No Exit |
| TT15 | BUY | False | 3250 | Bid 3252 | NaN | NaN | INVALID_STATE | FAIL | No Exit |
| TT16 | BUY | False | 3250 | Bid 3252 | +Inf | +Inf | INVALID_STATE | FAIL | No Exit |
| TT17 | BUY | False | 3250 | Bid 3252 | -Inf | -Inf | INVALID_STATE | FAIL | No Exit |
| TT18 | BUY | False | 3250 | Bid 3252 | 3250 | SL == Open (BUY) | INVALID_STATE | FAIL | No Exit |
| TT19 | BUY | False | 3250 | Bid 3252 | 3255 | SL > Open (BUY) | INVALID_STATE | FAIL | No Exit |
| TT20 | BUY | False | 3250 | Bid 3252 | 3260 | SL far above Open | INVALID_STATE | FAIL | No Exit |
| TT21 | SELL | False | 2000 | Ask 1996 | 0.0 | Zero | INVALID_STATE | FAIL | No Exit |
| TT22 | SELL | False | 2000 | Ask 1996 | -100 | Negative | INVALID_STATE | FAIL | No Exit |
| TT23 | SELL | False | 2000 | Ask 1996 | NaN | NaN | INVALID_STATE | FAIL | No Exit |
| TT24 | SELL | False | 2000 | Ask 1996 | +Inf | +Inf | INVALID_STATE | FAIL | No Exit |
| TT25 | SELL | False | 2000 | Ask 1996 | -Inf | -Inf | INVALID_STATE | FAIL | No Exit |
| TT26 | SELL | False | 2000 | Ask 1996 | 2000 | SL == Open (SELL) | INVALID_STATE | FAIL | No Exit |
| TT27 | SELL | False | 2000 | Ask 1996 | 1990 | SL < Open (SELL) | INVALID_STATE | FAIL | No Exit |
| TT28 | SELL | False | 2000 | Ask 1996 | 1980 | SL far below Open | INVALID_STATE | FAIL | No Exit |
| TT29 | BUY | False | 3250 | Bid 3252 | 3240 | Valid SL (0 < SL < Open) | VALID_INACTIVE | PASS | No Trailing Action |
| TT30 | SELL | False | 2000 | Ask 1996 | 2010 | Valid SL (SL > Open) | VALID_INACTIVE | PASS | No Trailing Action |
| TT31 | BUY | False | 3250 | Bid 3249 | 3248 | Valid SL at boundary (Open-2) | VALID_INACTIVE | PASS | No Trailing Action |
| TT32 | SELL | False | 2000 | Ask 2001 | 2002 | Valid SL at boundary (Open+2) | VALID_INACTIVE | PASS | No Trailing Action |

### 2.3 Active SL vs Peak Price (TT33–TT50) — VALID_ACTIVE / INVALID_STATE

| ID | Position | Active_Init | Open | Peak | Current Bid/Ask | Active SL (Invalid) | Invalid Reason | Expected Status | Test Result | Virtual Exit |
|----|----------|-------------|------|------|-----------------|---------------------|----------------|-----------------|-------------|--------------|
| TT33 | BUY | True | 3250 | 3255 | Bid 3253 | 0.0 | Zero | INVALID_STATE | FAIL | No Exit |
| TT34 | BUY | True | 3250 | 3255 | Bid 3253 | -100 | Negative | INVALID_STATE | FAIL | No Exit |
| TT35 | BUY | True | 3250 | 3255 | Bid 3253 | NaN | NaN | INVALID_STATE | FAIL | No Exit |
| TT36 | BUY | True | 3250 | 3255 | Bid 3253 | +Inf | +Inf | INVALID_STATE | FAIL | No Exit |
| TT37 | BUY | True | 3250 | 3255 | Bid 3253 | -Inf | -Inf | INVALID_STATE | FAIL | No Exit |
| TT38 | BUY | True | 3250 | 3255 | Bid 3253 | 3255 | SL == Peak Bid | INVALID_STATE | FAIL | No Exit |
| TT39 | BUY | True | 3250 | 3255 | Bid 3253 | 3258 | SL > Peak Bid | INVALID_STATE | FAIL | No Exit |
| TT40 | BUY | True | 3250 | 3255 | Bid 3253 | 3254 | Valid (0 < SL < Peak) | VALID_ACTIVE, Hit | PASS | Hit at Bid=3253 |
| TT41 | BUY | True | 3250 | 3255 | Bid 3256 | 3252 | Valid (0 < SL < Peak) | VALID_ACTIVE, No Hit | PASS | No Hit |
| TT42 | SELL | True | 2000 | 1995 | Ask 1997 | 0.0 | Zero | INVALID_STATE | FAIL | No Exit |
| TT43 | SELL | True | 2000 | 1995 | Ask 1997 | -100 | Negative | INVALID_STATE | FAIL | No Exit |
| TT44 | SELL | True | 2000 | 1995 | Ask 1997 | NaN | NaN | INVALID_STATE | FAIL | No Exit |
| TT45 | SELL | True | 2000 | 1995 | Ask 1997 | +Inf | +Inf | INVALID_STATE | FAIL | No Exit |
| TT46 | SELL | True | 2000 | 1995 | Ask 1997 | -Inf | -Inf | INVALID_STATE | FAIL | No Exit |
| TT47 | SELL | True | 2000 | 1995 | Ask 1997 | 1995 | SL == Peak Ask | INVALID_STATE | FAIL | No Exit |
| TT48 | SELL | True | 2000 | 1995 | Ask 1997 | 1990 | SL < Peak Ask | INVALID_STATE | FAIL | No Exit |
| TT49 | SELL | True | 2000 | 1995 | Ask 1994 | 1996 | Valid (SL > Peak Ask) | VALID_ACTIVE, Hit | PASS | Hit at Ask=1994 |
| TT50 | SELL | True | 2000 | 1995 | Ask 1998 | 1997 | Valid (SL > Peak Ask) | VALID_ACTIVE, Hit | PASS | Hit at Ask=1998 |

### 2.4 Gap / Edge Cases (TT51–TT70)

| ID | Position | Active_Init | Open | Peak | Current Bid/Ask | ATR | Scenario | SL Candidate | Active SL Before | sl_improves | Active SL After | sl_hit | Virtual Exit Price | Expected Status | Test Result |
|----|----------|-------------|------|------|-----------------|-----|----------|--------------|------------------|-------------|-----------------|--------|-------------------|-----------------|-------------|
| TT51 | BUY | True | 3250 | 3260 | Bid 3250 | 2.0 | Gap-down: Bid < Active SL | 3259 | 3259 | ❌ | 3259 | ✅ | 3250 (Bid) | VALID_ACTIVE, Gap Hit | PASS |
| TT52 | BUY | True | 3250 | 3260 | Bid 3255 | 2.0 | Gap-down partial | 3259 | 3259 | ❌ | 3259 | ✅ | 3255 (Bid) | VALID_ACTIVE, Gap Hit | PASS |
| TT53 | BUY | True | 3250 | 3260 | Bid 3261 | 2.0 | Gap-up: Bid > Active SL | 3259 | 3259 | ❌ | 3259 | ❌ | — | VALID_ACTIVE, No Hit | PASS |
| TT54 | SELL | True | 2000 | 1990 | Ask 2005 | 2.0 | Gap-up: Ask > Active SL | 1991 | 1991 | ❌ | 1991 | ✅ | 2005 (Ask) | VALID_ACTIVE, Gap Hit | PASS |
| TT55 | SELL | True | 2000 | 1990 | Ask 1999 | 2.0 | Gap-up partial | 1991 | 1991 | ❌ | 1991 | ✅ | 1999 (Ask) | VALID_ACTIVE, Gap Hit | PASS |
| TT56 | SELL | True | 2000 | 1990 | Ask 1988 | 2.0 | Gap-down: Ask < Active SL | 1991 | 1991 | ❌ | 1991 | ❌ | — | VALID_ACTIVE, No Hit | PASS |
| TT57 | BUY | True | 3250 | 3250 | Bid 3250 | 0.0 | Zero ATR | 3250 | 3245 | Candidate invalid | 3245 | ❌ | — | VALID_ACTIVE, No Hit | PASS |
| TT58 | BUY | True | 3250 | 3250 | Bid 3250 | 0.0 | Zero ATR, Active SL Negative | 3250 | -50 | Negative | — | -50 | — | INVALID_STATE | FAIL |
| TT59 | BUY | True | 3250 | 3250 | Bid 3250 | 2.0 | Stop Level: Candidate near price | 3249.5 | 3249.5 | ❌ | 3249.5 | ❌ | — | VALID_ACTIVE, No Hit | PASS |
| TT60 | SELL | True | 2000 | 2000 | Ask 2000 | 2.0 | Stop Level (SELL) | 2000.5 | 2000.5 | ❌ | 2000.5 | ❌ | — | VALID_ACTIVE, No Hit | PASS |
| TT61 | BUY | True | 3250 | 3250 | Bid 3250 | -1.0 | Negative ATR | 3251 | 3245 | ✅ | 3251 | ✅ | 3250 (Bid) | VALID_ACTIVE, Hit | PASS |
| TT62 | SELL | True | 2000 | 2000 | Ask 2000 | -1.0 | Negative ATR | 1999 | 2005 | ✅ | 1999 | ✅ | 2000 (Ask) | VALID_ACTIVE, Hit | PASS |
| TT63 | BUY | True | 3250 | 3255 | Bid 3253 | 2.0 | Multi-Position: Ticket mismatch | — | — | — | — | — | — | SKIP | SKIP |
| TT64 | BUY | True | 3250 | 3255 | Bid 3253 | 2.0 | Hysteresis: Candidate in Step range | 3254 | 3253.5 | ✅ | 3254 | ✅ | 3253 (Bid) | VALID_ACTIVE, Hit | PASS |
| TT65 | BUY | True | 3250 | 3250 | Bid 3245 | 2.0 | Exit Priority: Trailing before Time | 3249 | 3249 | ❌ | 3249 | ✅ | 3245 (Bid) | VALID_ACTIVE, Hit | PASS |
| TT66 | SELL | True | 2000 | 2000 | Ask 2005 | 2.0 | Exit Priority (SELL) | 2001 | 2001 | ❌ | 2001 | ✅ | 2005 (Ask) | VALID_ACTIVE, Hit | PASS |
| TT67 | BUY | True | 3250 | 3255 | Bid 3253 | 2.0 | Spread Widening | 3254 | 3254 | ❌ | 3254 | ✅ | 3253 (Bid) | VALID_ACTIVE, Hit | PASS |
| TT68 | BUY | True | 3250 | 3250 | Bid 3250 | 2.0 | Active SL Re-validation Removed | 3249 | 3249 | ❌ | 3249 | ❌ | — | VALID_ACTIVE, No Hit | PASS |
| TT69 | BUY | True | 3250 | 3255 | Bid 3253 | 2.0 | Candidate invalid: SL == Peak Bid | 3254 | 3254 | ❌ | 3254 | ✅ | 3253 (Bid) | VALID_ACTIVE, Hit | PASS |
| TT70 | SELL | True | 2000 | 1995 | Ask 1997 | 2.0 | Candidate invalid: SL == Peak Ask | 1996 | 1996 | ❌ | 1996 | ✅ | 1997 (Ask) | VALID_ACTIVE, Hit | PASS |

---

## 3. P1 / P2 Policy-Specific Matrices

### 3.1 P1 — Current Price Activation (18 Tests)

Per Section A5-2. Formula: BUY: `bid - open >= threshold`, SELL: `open - ask >= threshold`.

| ID | Position | Open | Initial SL | Current Bid/Ask | Peak | ATR | Threshold | Activation Profit | Activation Result | Active SL (Init) | SL Candidate | sl_improves | Active SL (After) | sl_hit | Virtual Exit | Expected |
|----|----------|------|------------|-----------------|------|-----|-----------|-------------------|-------------------|------------------|--------------|-------------|-------------------|--------|--------------|----------|
| P1-TT1 | BUY | 3250 | 3245 | Bid 3252 | 3252 | 2.0 | 3.0 | 2.0 | False | 3245 | — | — | 3245 | — | — | No Exit, Inactive |
| P1-TT2 | BUY | 3250 | 3245 | Bid 3253 | 3253 | 2.0 | 3.0 | 3.0 | True (Exact) | 3245 | 3252 | ✅ | 3252 | ❌ | — | Active, No Hit |
| P1-TT3 | BUY | 3250 | 3245 | Bid 3254 | 3254 | 2.0 | 3.0 | 4.0 | True | 3245 | 3253 | ✅ | 3253 | ❌ | — | Active, No Hit |
| P1-TT4 | BUY | 3250 | 3245 | Bid 3255 | 3255 | 2.0 | 3.0 | 5.0 | True | 3245 | 3254 | ✅ | 3254 | ❌ | — | Active, No Hit |
| P1-TT5 | BUY | 3250 | 3245 | Bid 3253 | 3256 | 2.0 | 3.0 | 3.0 | True | 3245 | 3255 | ✅ | 3255 | ✅ | 3253 (Bid) | Active, Hit (Retrace) |
| P1-TT6 | BUY | 3250 | 3245 | Bid 3252 | 3255 | 2.0 | 3.0 | 2.0 | False | 3245 | — | — | 3245 | — | — | No Exit, Inactive |
| P1-TT7 | BUY | 3250 | 3245 | Bid 3254 | 3255 | 2.0 | 3.0 | N/A | N/A | 3245 | 3254 | ✅ | 3254 | ✅ | 3254 (Bid) | Active, Hit (Already Active) |
| P1-TT8 | BUY | 3250 | 3245 | Bid 3255 | 3255 | 2.0 | 3.0 | N/A | N/A | 3245 | 3254 | ✅ | 3254 | ❌ | — | Active, No Hit |
| P1-TT9 | BUY | 3250 | 3245 | Bid 3252 | 3255 | 2.0 | 3.0 | N/A | N/A | 3245 | 3254 | ✅ | 3254 | ✅ | 3252 (Bid) | Active, Hit (Retrace) |
| P1-TT10 | SELL | 2000 | 2005 | Ask 1998 | 1998 | 2.0 | 3.0 | 2.0 | False | 2005 | — | — | 2005 | — | — | No Exit, Inactive |
| P1-TT11 | SELL | 2000 | 2005 | Ask 1997 | 1997 | 2.0 | 3.0 | 3.0 | True (Exact) | 2005 | 1998 | ✅ | 1998 | ❌ | — | Active, No Hit |
| P1-TT12 | SELL | 2000 | 2005 | Ask 1996 | 1996 | 2.0 | 3.0 | 4.0 | True | 2005 | 1997 | ✅ | 1997 | ❌ | — | Active, No Hit |
| P1-TT13 | SELL | 2000 | 2005 | Ask 1995 | 1995 | 2.0 | 3.0 | 5.0 | True | 2005 | 1996 | ✅ | 1996 | ❌ | — | Active, No Hit |
| P1-TT14 | SELL | 2000 | 2005 | Ask 1997 | 1994 | 2.0 | 3.0 | 3.0 | True | 2005 | 1995 | ✅ | 1995 | ✅ | 1997 (Ask) | Active, Hit (Retrace) |
| P1-TT15 | SELL | 2000 | 2005 | Ask 1998 | 1995 | 2.0 | 3.0 | 2.0 | False | 2005 | — | — | 2005 | — | — | No Exit, Inactive |
| P1-TT16 | SELL | 2000 | 2002 | Ask 1996 | 1996 | 2.0 | 3.0 | N/A | N/A | 2002 | 1997 | ✅ | 1997 | ❌ | — | Active, No Hit |
| P1-TT17 | SELL | 2000 | 2002 | Ask 1997 | 1996 | 2.0 | 3.0 | N/A | N/A | 2002 | 1997 | ✅ | 1997 | ✅ | 1997 (Ask) | Active, Hit |
| P1-TT18 | SELL | 2000 | 2002 | Ask 1995 | 1995 | 2.0 | 3.0 | N/A | N/A | 2002 | 1996 | ✅ | 1996 | ❌ | — | Active, No Hit |

### 3.2 P2 — Peak Favorable Activation (18 Tests)

Per Section A5-3. Formula: BUY: `peak_bid - open >= threshold`, SELL: `open - peak_ask >= threshold`.

| ID | Position | Open | Initial SL | Current Bid/Ask | Peak | ATR | Threshold | Activation Profit | Activation Result | Active SL (Init) | SL Candidate | sl_improves | Active SL (After) | sl_hit | Virtual Exit | Expected |
|----|----------|------|------------|-----------------|------|-----|-----------|-------------------|-------------------|------------------|--------------|-------------|-------------------|--------|--------------|----------|
| P2-TT1 | BUY | 3250 | 3245 | Bid 3252 | 3252 | 2.0 | 3.0 | 2.0 | False | 3245 | — | — | 3245 | — | — | No Exit, Inactive |
| P2-TT2 | BUY | 3250 | 3245 | Bid 3253 | 3253 | 2.0 | 3.0 | 3.0 | True (Exact) | 3245 | 3252 | ✅ | 3252 | ❌ | — | Active, No Hit |
| P2-TT3 | BUY | 3250 | 3245 | Bid 3254 | 3254 | 2.0 | 3.0 | 4.0 | True | 3245 | 3253 | ✅ | 3253 | ❌ | — | Active, No Hit |
| P2-TT4 | BUY | 3250 | 3245 | Bid 3252 | 3255 | 2.0 | 3.0 | 5.0 | True | 3245 | 3254 | ✅ | 3254 | ✅ | 3252 (Bid) | Active, Hit (Current < Active) |
| P2-TT5 | BUY | 3250 | 3245 | Bid 3255 | 3255 | 2.0 | 3.0 | 5.0 | True | 3245 | 3254 | ✅ | 3254 | ❌ | — | Active, No Hit |
| P2-TT6 | BUY | 3250 | 3245 | Bid 3253 | 3256 | 2.0 | 3.0 | 6.0 | True | 3245 | 3255 | ✅ | 3255 | ✅ | 3253 (Bid) | Active, Hit |
| P2-TT7 | BUY | 3250 | 3245 | Bid 3252 | 3252 | 2.0 | 3.0 | 2.0 | False | 3245 | — | — | 3245 | — | — | No Exit, Inactive |
| P2-TT8 | BUY | 3250 | 3245 | Bid 3254 | 3255 | 2.0 | 3.0 | N/A | N/A | 3245 | 3254 | ✅ | 3254 | ✅ | 3254 (Bid) | Active, Hit |
| P2-TT9 | BUY | 3250 | 3245 | Bid 3255 | 3255 | 2.0 | 3.0 | N/A | N/A | 3245 | 3254 | ✅ | 3254 | ❌ | — | Active, No Hit |
| P2-TT10 | SELL | 2000 | 2005 | Ask 1998 | 1998 | 2.0 | 3.0 | 2.0 | False | 2005 | — | — | 2005 | — | — | No Exit, Inactive |
| P2-TT11 | SELL | 2000 | 2005 | Ask 1997 | 1997 | 2.0 | 3.0 | 3.0 | True (Exact) | 2005 | 1998 | ✅ | 1998 | ❌ | — | Active, No Hit |
| P2-TT12 | SELL | 2000 | 2005 | Ask 1996 | 1996 | 2.0 | 3.0 | 4.0 | True | 2005 | 1997 | ✅ | 1997 | ❌ | — | Active, No Hit |
| P2-TT13 | SELL | 2000 | 2005 | Ask 1998 | 1995 | 2.0 | 3.0 | 5.0 | True | 2005 | 1996 | ✅ | 1996 | ✅ | 1998 (Ask) | Active, Hit |
| P2-TT14 | SELL | 2000 | 2005 | Ask 1997 | 1994 | 2.0 | 3.0 | 6.0 | True | 2005 | 1995 | ✅ | 1995 | ✅ | 1997 (Ask) | Active, Hit |
| P2-TT15 | SELL | 2000 | 2005 | Ask 1998 | 1995 | 2.0 | 3.0 | 5.0 | True | 2005 | 1996 | ✅ | 1996 | ✅ | 1998 (Ask) | Active, Hit |
| P2-TT16 | SELL | 2000 | 2002 | Ask 1996 | 1996 | 2.0 | 3.0 | N/A | N/A | 2002 | 1997 | ✅ | 1997 | ❌ | — | Active, No Hit |
| P2-TT17 | SELL | 2000 | 2002 | Ask 1997 | 1996 | 2.0 | 3.0 | N/A | N/A | 2002 | 1997 | ✅ | 1997 | ✅ | 1997 (Ask) | Active, Hit |
| P2-TT18 | SELL | 2000 | 2002 | Ask 1995 | 1995 | 2.0 | 3.0 | N/A | N/A | 2002 | 1996 | ✅ | 1996 | ❌ | — | Active, No Hit |

---

## 4. Entry / Exit / Rate Limit / Regression Matrices

### 4.1 Entry Tests (TE1–TE8)

| ID | Scenario | Signal Config | Expected Decision | Expected Reason |
|----|----------|---------------|-------------------|-----------------|
| TE1 | Invalid Signal | `is_valid=false` | REJECT | "Invalid signal - ..." |
| TE2 | Score Below Min | `score=50 < 60` | REJECT | "Score too low (50 < 60)" |
| TE3 | Directional Conflict | `has_conflict=true` | REJECT | "Engine directional conflict" |
| TE4 | Valid BUY HIGH | `score=85, dir=BUY, valid, no conflict` | APPROVE | Quality=HIGH_QUALITY |
| TE5 | Valid BUY GOOD | `score=75, dir=BUY, valid, no conflict` | APPROVE | Quality=GOOD_QUALITY |
| TE6 | Valid BUY ACCEPTABLE | `score=65, dir=BUY, valid, no conflict` | APPROVE | Quality=ACCEPTABLE |
| TE7 | Rate Limit Active | `TimeCurrent - last_attempt < 60s` | RATE_LIMIT | "Too soon since last entry" |
| TE8 | Risk Guardian Block | `ValidateNewPosition=false` | REJECT | "Risk Guardian validation failed" |

### 4.2 Exit Tests (TX1–TX9)

| ID | Scenario | Position | Market | Expected Decision | Exit Reason | Exit Price |
|----|----------|----------|--------|-------------------|-------------|------------|
| TX1 | SL Hit BUY | BUY, SL=3245 | Bid=3244 | EXIT | STOP_LOSS_HIT | 3245 |
| TX2 | TP Hit BUY | BUY, TP=3260 | Bid=3261 | EXIT | TAKE_PROFIT_HIT | 3260 |
| TX3 | Signal Reversal High | BUY, counter SELL score=85 | Bid=3255 | EXIT | SIGNAL_REVERSAL | 3255 (Bid) |
| TX4 | Signal Reversal Low | BUY, counter SELL score=55 | Bid=3255 | HOLD | (no exit) | — |
| TX5 | SL Hit SELL | SELL, SL=2005 | Ask=2006 | EXIT | STOP_LOSS_HIT | 2005 |
| TX6 | No Exit HOLD | BUY, SL=3245, TP=3260 | Bid=3255 | HOLD | HOLD | — |
| TX7 | Time Exit No Profit | BUY, held 5h, profit=-$10 | Bid=3250 | EXIT | TIME_EXIT | 3250 (Bid) |
| TX8 | Time Exit Profit | BUY, held 5h, profit=+$50 | Bid=3260 | HOLD | HOLD | — |
| TX9 | Trailing Hit | BUY, trailing active, SL=3254 | Bid=3253 | EXIT | TRAILING_STOP_HIT | 3253 (Bid) |

### 4.3 Rate Limit Tests (RL1–RL3)

| ID | Scenario | m_last_entry_attempt | m_consecutive_rejections | Expected |
|----|----------|---------------------|-------------------------|----------|
| RL1 | Rate Limit Block | `TimeCurrent - 30s` | 0 | RATE_LIMIT |
| RL2 | Pass After Wait | `TimeCurrent - 61s` | 0 | Normal evaluation |
| RL3 | Rejection Not Update | `TimeCurrent - 10s` (after reject) | 1→2 | m_last_entry_attempt unchanged |

### 4.4 Regression Tests (RG1–RG5)

| ID | Comparison | Baseline File | Post-Fix File | Pass Criteria |
|----|------------|---------------|---------------|---------------|
| RG1 | Entry Decisions | baseline_entry.json | fixed_entry.json | All TE1–TE8 match expected |
| RG2 | Exit Decisions | baseline_exit.json | fixed_exit.json | All TX1–TX9 match expected |
| RG3 | Trailing Core | baseline_trailing.json | fixed_trailing.json | TT1–TT12 match |
| RG4 | Trailing Invalid | baseline_invalid.json | fixed_invalid.json | TT13–TT50 match |
| RG5 | Trailing Gap/Edge | baseline_gap.json | fixed_gap.json | TT51–TT70 match |

---

## 5. Mock Interface Specification

### 5.1 MockMarketData : CMarketDataEngine

```cpp
class MockMarketData : public CMarketDataEngine
{
public:
    // Controllable state
    double m_bid = 3250.0, m_ask = 3250.5, m_last = 3250.25;
    double m_atr = 2.0;
    double m_spread = 5.0;
    bool m_spread_normal = true;
    bool m_data_valid = true;
    bool m_data_fresh = true;
    datetime m_tick_time = 0;

    // Setters for test control
    void SetBidAsk(double bid, double ask) { m_bid = bid; m_ask = ask; }
    void SetATR(double atr) { m_atr = atr; }
    void SetSpread(double spread) { m_spread = spread; }
    void SetSpreadNormal(bool normal) { m_spread_normal = normal; }
    void SetDataValid(bool valid) { m_data_valid = valid; }
    void SetDataFresh(bool fresh) { m_data_fresh = fresh; }
    void SetTickTime(datetime t) { m_tick_time = t; }
    void SetGap(double open_bid, double open_ask) { m_bid = open_bid; m_ask = open_ask; }

    // Overrides
    virtual SymbolInfoCache GetSymbolInfo() const override
    {
        SymbolInfoCache si;
        si.bid = m_bid; si.ask = m_ask; si.last = m_last;
        si.spread = m_spread; si.point = 0.01; si.tick_size = 0.01;
        si.tick_value = 1.0; si.contract_size = 100.0;
        si.stop_level = 10; si.digits = 2; si.is_valid = m_data_valid;
        si.last_tick_time = m_tick_time;
        return si;
    }
    virtual double GetATR(int shift = 0) const override { return (shift == 0) ? m_atr : 0.0; }
    virtual bool IsSpreadNormal() const override { return m_spread_normal; }
    virtual bool IsDataValid() const override { return m_data_valid; }
    virtual bool IsDataFresh(int max_age_seconds = 10) const override { return m_data_fresh; }
    virtual void OnTick() override {} // No-op in tests
};
```

### 5.2 MockSignalAggregator : CSignalAggregator

```cpp
class MockSignalAggregator : public CSignalAggregator
{
public:
    struct QueuedSignal { AggregatedSignal signal; bool use_once; };
    std::vector<QueuedSignal> m_queue;
    size_t m_queue_index = 0;

    void SetNextSignal(const AggregatedSignal &sig, bool use_once = true)
    {
        m_queue.push_back({sig, use_once});
    }
    void ClearQueue() { m_queue.clear(); m_queue_index = 0; }

    virtual AggregatedSignal GenerateSignal() override
    {
        if(m_queue_index >= m_queue.size())
        {
            AggregatedSignal empty; empty.Reset(); empty.full_reasoning = "Mock queue exhausted";
            return empty;
        }
        AggregatedSignal sig = m_queue[m_queue_index].signal;
        if(m_queue[m_queue_index].use_once) m_queue_index++;
        return sig;
    }

    // Pre-built signal factories
    static AggregatedSignal MakeValidBuy(int score = 85, double entry = 3250, double sl = 3245, double tp = 3260)
    {
        AggregatedSignal s; s.Reset();
        s.direction = SIGNAL_BUY; s.final_score = score; s.is_valid = true; s.has_conflict = false;
        s.entry_price = entry; s.stop_loss = sl; s.take_profit = tp;
        s.strategic_score = score; s.tactical_score = score; s.seconds_score = score;
        s.full_reasoning = "Mock BUY signal"; s.signal_time = TimeCurrent();
        return s;
    }
    static AggregatedSignal MakeValidSell(int score = 85, double entry = 2000, double sl = 2005, double tp = 1990)
    {
        AggregatedSignal s; s.Reset();
        s.direction = SIGNAL_SELL; s.final_score = score; s.is_valid = true; s.has_conflict = false;
        s.entry_price = entry; s.stop_loss = sl; s.take_profit = tp;
        s.strategic_score = score; s.tactical_score = score; s.seconds_score = score;
        s.full_reasoning = "Mock SELL signal"; s.signal_time = TimeCurrent();
        return s;
    }
    static AggregatedSignal MakeInvalid(const string &reason)
    {
        AggregatedSignal s; s.Reset(); s.is_valid = false; s.full_reasoning = reason; return s;
    }
    static AggregatedSignal MakeConflict(int buy_score, int sell_score)
    {
        AggregatedSignal s; s.Reset(); s.is_valid = true; s.has_conflict = true;
        s.final_score = MathMax(buy_score, sell_score); s.full_reasoning = "Conflict"; return s;
    }
};
```

### 5.3 MockRiskGuardian : CRiskGuardian

```cpp
class MockRiskGuardian : public CRiskGuardian
{
public:
    bool m_validate_result = true;
    string m_error_message = "";

    void SetValidateResult(bool result, const string &error = "")
    {
        m_validate_result = result; m_error_message = error;
    }

    virtual bool ValidateNewPosition(const SignalInfo &signal, double balance, string &error_msg) override
    {
        error_msg = m_error_message;
        return m_validate_result;
    }

    virtual RiskCalculation CalculateLotSize(double entry, double sl, double balance) override
    {
        RiskCalculation rc; rc.Reset();
        rc.lot_size = 0.01; rc.risk_amount = 25.0; rc.sl_distance_points = 50;
        rc.sl_distance_price = 0.5; rc.is_valid = true;
        return rc;
    }
    virtual bool IsTradingBlocked(string &reason) const override { reason = ""; return false; }
    virtual void UpdateAggregateRisk(double balance) override {}
};
```

### 5.4 MockTime — Clock Control

```cpp
class MockTime
{
    static datetime s_current_time;
    static int s_offset_seconds;

public:
    static void SetCurrent(datetime t) { s_current_time = t; s_offset_seconds = 0; }
    static void Advance(int seconds) { s_offset_seconds += seconds; }
    static datetime Now() { return s_current_time + s_offset_seconds; }
    static void Reset() { s_current_time = 0; s_offset_seconds = 0; }
};

// In test harness, replace TimeCurrent() calls with MockTime::Now()
#define TimeCurrent() MockTime::Now()
```

### 5.5 MockPositionManager — Virtual Positions

```cpp
struct MockPosition
{
    ulong ticket;
    ENUM_POSITION_TYPE type;
    double open_price;
    double sl;
    double tp;
    datetime open_time;
    double current_profit;
    ulong magic = MAGIC_NUMBER;

    MockPosition() : ticket(0), type(POSITION_TYPE_BUY), open_price(0), sl(0), tp(0), open_time(0), current_profit(0) {}
};

class MockPositionManager
{
    std::map<ulong, MockPosition> m_positions;
    ulong m_next_ticket = 1000;

public:
    ulong AddPosition(ENUM_POSITION_TYPE type, double open, double sl, double tp, datetime time = 0)
    {
        MockPosition p; p.ticket = m_next_ticket++; p.type = type; p.open_price = open; p.sl = sl; p.tp = tp;
        p.open_time = (time == 0) ? TimeCurrent() : time; m_positions[p.ticket] = p; return p.ticket;
    }
    bool SelectByTicket(ulong ticket) { return m_positions.count(ticket) > 0; }
    MockPosition& GetPosition(ulong ticket) { return m_positions[ticket]; }
    void RemovePosition(ulong ticket) { m_positions.erase(ticket); }
    void Clear() { m_positions.clear(); m_next_ticket = 1000; }
    size_t Count() const { return m_positions.size(); }

    // MQL5 API shims
    static bool PositionSelectByTicket(ulong ticket) { return Instance().SelectByTicket(ticket); }
    static double PositionGetDouble(int prop) { auto &p = Instance().GetPosition(Instance().m_current_ticket); return GetPositionProperty(p, prop); }
    static long PositionGetInteger(int prop) { auto &p = Instance().GetPosition(Instance().m_current_ticket); return GetPositionPropertyInt(p, prop); }
    static ulong m_current_ticket;

private:
    static MockPositionManager& Instance() { static MockPositionManager inst; return inst; }
    static double GetPositionProperty(const MockPosition& p, int prop);
    static long GetPositionPropertyInt(const MockPosition& p, int prop);
};
```

### 5.6 MockAccountInfo

```cpp
class MockAccountInfo
{
public:
    AccountInfoCache m_info;

    MockAccountInfo()
    {
        m_info.balance = 10000.0; m_info.equity = 10000.0; m_info.free_margin = 5000.0;
        m_info.margin_level = 500.0; m_info.is_hedging = true; m_info.margin_mode = ACCOUNT_MARGIN_MODE_RETAIL_HEDGING;
        m_info.last_update = TimeCurrent();
    }
    void SetBalance(double balance, double equity = 0, double free_margin = 0)
    {
        m_info.balance = balance; m_info.equity = (equity > 0) ? equity : balance; m_info.free_margin = (free_margin > 0) ? free_margin : balance / 2;
    }
    AccountInfoCache Get() const { return m_info; }
};
```

---

## 6. Deterministic Test-Data Design

### 6.1 Test Case Data Structure

```cpp
struct TrailingTestCase
{
    string test_id;
    ENUM_POSITION_TYPE position_type;
    bool active_init;
    double open_price;
    double peak_price;
    double current_bid;
    double current_ask;
    double atr;
    double initial_sl;
    double expected_active_sl_before;
    bool expected_sl_improves;
    double expected_active_sl_after;
    bool expected_sl_hit;
    double expected_virtual_exit_price;
    string expected_status; // "No Exit, Inactive", "Active, No Hit", "Active, Hit", "INVALID_STATE", "VALID_INACTIVE", "VALID_ACTIVE, Hit", "VALID_ACTIVE, No Hit", "SKIP"
    bool expected_test_pass; // true = PASS, false = FAIL
    string description;
};
```

### 6.2 Input Value Ranges (Deterministic)

| Parameter | Values Used | Rationale |
|-----------|-------------|-----------|
| ATR | 0.0, -1.0, 2.0 | Zero, Negative, Normal |
| TRAILING_START_ATR | 1.5 (fixed) | Config constant |
| TRAILING_STEP_ATR | 0.5 (fixed) | Config constant |
| Open Price (BUY) | 3250.00 | Representative XAUUSD |
| Open Price (SELL) | 2000.00 | Representative XAUUSD |
| Initial SL (BUY) | 3245.00 (valid), 0/-100/NaN/+Inf/-Inf/3250/3255/3260 | Cover all INVALID_STATE + valid |
| Initial SL (SELL) | 2005.00 (valid), 0/-100/NaN/+Inf/-Inf/2000/1990/1980 | Cover all INVALID_STATE + valid |
| Peak (BUY) | 3250–3260 | ≥ Bid |
| Peak (SELL) | 1990–2000 | ≤ Ask |
| Current Bid (BUY) | 3245–3261 | Around Peak/Open |
| Current Ask (SELL) | 1988–2005 | Around Peak/Open |
| Activation Threshold | 3.0 (1.5 × 2.0 ATR) | Fixed per plan |

### 6.3 Expected Output Validation

Each test validates:
1. **Activation Result** (bool) — matches expected
2. **Active SL Before** (double) — matches expected
3. **SL Candidate** (double) — matches formula `Peak ± Step×ATR`
4. **sl_improves** (bool) — `Candidate > Active` (BUY) / `Candidate < Active` (SELL)
5. **Active SL After** (double) — updated only if `sl_improves`
6. **sl_hit** (bool) — `Bid ≤ Active SL` (BUY) / `Ask ≥ Active SL` (SELL)
6. **Virtual Exit Price** — Bid (BUY) / Ask (SELL) at Hit tick; absent if No Hit
7. **Status String** — exact match to expected_status
8. **Test Pass/Fail** — PASS for expected_status in {No Exit, Active No Hit, Active Hit, VALID_INACTIVE, VALID_ACTIVE}, FAIL for INVALID_STATE, SKIP for ticket mismatch

---

## 7. Test Sequencing and Dependency Map

### 7.1 Execution Order

```
Phase 0: Environment Setup
  ├─ MockTime.Reset()
  ├─ MockMarketData.Initialize() [SetBidAsk, SetATR, SetSpreadNormal, SetDataValid]
  ├─ MockSignalAggregator.ClearQueue()
  ├─ MockRiskGuardian.SetValidateResult(true)
  ├─ MockPositionManager.Clear()
  └─ MockAccountInfo.SetBalance(10000)

Phase 1: Entry Tests (TE1–TE8) — Independent
  Each: MockSignalAggregator.SetNextSignal() → EvaluateEntry() → Verify

Phase 2: Exit Tests (TX1–TX9) — Require Position
  Each: MockPositionManager.AddPosition() → EvaluateExit(ticket) → Verify

Phase 3: Rate Limit Tests (RL1–RL3) — Require Time Control
  Each: MockTime.SetCurrent/Advance → EvaluateEntry() → Verify m_last_entry_attempt behavior

Phase 4: Trailing Core (TT1–TT12) — Require Position + Active Tracking
  Each: MockPositionManager.AddPosition(sl=initial) → UpdateTrailingPeaks() → Verify

Phase 5: Initial SL Validation (TT13–TT32) — No Active
  Each: MockPositionManager.AddPosition(sl=invalid) → UpdateTrailingPeaks() → Verify INVALID_STATE/VALID_INACTIVE

Phase 6: Active SL vs Peak (TT33–TT50) — Active_Init=True
  Each: AddPosition(sl=invalid_or_valid) + MockTime.Advance → UpdateTrailingPeaks() → Verify

Phase 7: Gap/Edge (TT51–TT70) — Special Market Conditions
  Each: MockMarketData.SetGap() or SetATR(0/-1) → UpdateTrailingPeaks() → Verify

Phase 8: Policy P1 (P1-TT1–P1-TT18)
  Each: MockMarketData.SetBidAsk() per current price activation formula

Phase 9: Policy P2 (P2-TT1–P2-TT18)
  Each: MockMarketData.SetBidAsk() + peak tracking per peak activation formula

Phase 10: Regression (RG1–RG5)
  Compare Phase 1–9 results against baseline JSON
```

### 7.2 Dependency Graph

```
MockTime ──► Rate Limit (RL) ◄── EvaluateEntry
    │
    ├─► MockMarketData (bid/ask/atr/spread) ──► EvaluateEntry/EvaluateExit/UpdateTrailingPeaks
    │
    ├─► MockSignalAggregator ──► EvaluateEntry
    │
    ├─► MockRiskGuardian ──► EvaluateEntry (Layer 8)
    │
    ├─► MockPositionManager ──► EvaluateExit/UpdateTrailingPeaks
    │       │
    │       └─► MockAccountInfo (for risk calc)
    │
    └─► UpdateTrailingPeaks ◄── Trailing Tests (TT1–TT70, P1, P2)
```

**Key:** All mocks are independent; no test modifies shared state except via explicit Reset/Clear between tests.

---

## 8. Coverage Gaps and Risks

### 8.1 Identified Gaps

| Gap | Impact | Mitigation |
|-----|--------|------------|
| No P1/P2 decision yet | Cannot lock activation tests to single policy | Run both matrices independently; user decides later |
| ATR=0 edge case handling | Candidate == Peak → invalid | TT57 covers; verify candidate validation logic |
| Negative ATR behavior | Not validated in production | TT61–TT62 document simulation behavior; EA should reject |
| Spread widening during trailing | Uses current bid/ask | TT67 covers; verify virtual exit uses tick price |
| Hysteresis not implemented | Candidate in Step range still updates | TT64 documents; no hard-block in Phase 04 |
| Multi-position ticket handling | Reset on mismatch | TT63 covers; verify ResetTrailing() called |
| TimeExit vs Trailing priority | Trailing wins | TT65–TT66 cover; verify order in EvaluateExit |
| Strategy Tester date mismatch | Config dates stale | Not a code issue; test harness uses mock time |

### 8.2 Risks

| Risk | Likelihood | Severity | Action |
|------|------------|----------|--------|
| MockTime macro collision with MQL5 TimeCurrent() | Medium | High | Use unique namespace or function wrapper |
| PositionSelectByTicket mock not intercepted | Medium | High | Verify MQL5 API shim works in Strategy Tester |
| Floating-point comparison in sl_improves/sl_hit | Low | Medium | Use epsilon (0.01) for double equality |
| ATR=0 division by zero in production | Low | High | Validate ATR>0 before use; TT57 tests simulation behavior |
| Peak tracking initialization on position open | Medium | Medium | Ensure OnTrailingStart sets peak = open_price |

---

## 9. Files Created / Modified

| File | Status | Description |
|------|--------|-------------|
| `/Tests/TEST_MATRIX.md` | **CREATED** | This document — complete test matrix, mock interfaces, test data, sequencing, gaps |
| `/Tests/MOCK_DESIGN.md` | **TO CREATE** | Detailed mock class implementations with MQL5-compilable code |
| `/Tests/TEST_RUNNER.mq5` | **TO CREATE** | Harness entry point — orchestrates all test phases, produces reports |
| `/Tests/TEST_REPORT_TEMPLATE.md` | **TO CREATE** | Markdown/JSON output format for baseline and regression |
| `/Tests/Test_EntryExitLogic.mq5` | **PLANNED** | Main test file (per PHASE04_REMEDIATION_PLAN_V2.md E2) — includes all mocks + runner |

**No production source files modified.**  
**No compilation executed.**  
**All safety flags unchanged (LIVE_ENABLED=false, REAL_TRADING_AUTHORIZED=false, PRODUCTION_DEPLOYMENT=false).**  
**P1/P2 policy not selected.**  
**Phase 05 not started.**

---

## 10. Next Steps (Phase 04 — Remediation Step 2)

Upon approval of this design:
1. Create `MOCK_DESIGN.md` with compilable mock class code.
2. Create `TEST_RUNNER.mq5` with test orchestration and reporting.
3. Create `TEST_REPORT_TEMPLATE.md` for baseline/regression JSON + Markdown.
4. Assemble `Test_EntryExitLogic.mq5` as single compilable test file (not included in EA).
5. Execute **Baseline Run (Step 3)** on current production code to capture existing behavior.

---

**End of Test Matrix & Mock Design Document**  
**Status:** READY FOR REVIEW — Awaiting user confirmation to proceed to Step 2 (Simulation Harness Implementation).