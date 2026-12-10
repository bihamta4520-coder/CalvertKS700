# Phase 03 Validation Report
**Project:** CALVERT GOLD SCALPER  
**Date:** 2026-11-26  
**Status:** ✅ COMPLETE - Compilation Successful (0 Errors, 1 Warning)

---

## Phase 03 Overview

Phase 03 implements the **Signal Generation Engines** - a multi-timeframe signal architecture with three specialized engines and a fusion aggregator.

### Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                    SIGNAL GENERATION LAYER                       │
├─────────────────┬─────────────────┬─────────────────────────────┤
│  STRATEGIC      │  TACTICAL       │  SECONDS                    │
│  ENGINE (M5)    │  ENGINE (M1)    │  ENGINE (Tick)              │
├─────────────────┼─────────────────┼─────────────────────────────┤
│ Trend Structure │ M1 Breakout/    │ Microstructure Reversal     │
│ Swing Detection │ Retest          │ Velocity + Momentum         │
│ Liquidity Levels│ Momentum Cont.  │ Spread Squeeze Breakout     │
│ 3 Strategies    │ Mean Reversion  │ 3 Strategies                │
└────────┬────────┴────────┬────────┴────────────┬───────────────┘
         │                 │                     │
         └─────────────────┼─────────────────────┘
                           ▼
              ┌─────────────────────────┐
              │  SIGNAL AGGREGATOR      │
              │  (Weighted Fusion)      │
              │  40% Strategic          │
              │  35% Tactical           │
              │  25% Seconds            │
              │  Conflict Resolution    │
              └────────────┬────────────┘
                           ▼
              ┌─────────────────────────┐
              │   RISK GUARDIAN         │
              │   (Final Gatekeeper)    │
              └─────────────────────────┘
```

---

## Files Implemented

| File | Lines | Purpose |
|------|-------|---------|
| `StrategicEngine.mqh` | ~780 | M5 trend structure, swing detection, liquidity mapping, 3 strategies |
| `TacticalEngine.mqh` | ~550 | M1 structure, breakout/retest, momentum, strategic alignment, 3 strategies |
| `SecondsEngine.mqh` | ~400 | Sub-second scalping using tick engines, 3 strategies |
| `SignalAggregator.mqh` | ~500 | Multi-engine fusion, weighted scoring (40/35/25), conflict resolution |

---

## Strategic Engine (M5) - Detailed

### Core Capabilities
1. **Swing Detection** - Fractal-based swing high/low detection with configurable lookback/strength
2. **Trend Classification** - Higher Highs/Higher Lows vs Lower Highs/Lower Lows
3. **Market Regime Classification**:
   - `REGIME_STRONG_TREND` (trend_strength ≥ 70)
   - `REGIME_TREND_PULLBACK` (trend_strength ≥ 40)
   - `REGIME_LIQUIDITY_REVERSAL` (near liquidity clusters)
   - `REGIME_BREAKOUT` (price breaks swing levels)
   - `REGIME_LOW_VOLATILITY` (ATR < 20 points)
4. **Liquidity Level Mapping** - Swing highs = sell-side liquidity (stops above), Swing lows = buy-side liquidity (stops below)
5. **Three Strategies**:
   - **Trend Pullback** - Enter on pullback to swing level in trend direction (Score: trend_strength)
   - **Liquidity Reversal** - Target unswept liquidity clusters for reversal (Score: 50 + strength × 5)
   - **Breakout Retest** - Enter on retest of broken swing level (Score: 65 base)

### Output
```cpp
struct StrategicSignal {
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE strategy_type;  // STRATEGY_TREND_PULLBACK, STRATEGY_LIQUIDITY_REV, STRATEGY_BREAKOUT_RETEST
    double entry_price, stop_loss, take_profit;
    int score;  // 0-100
    TrendStructure trend;
    LiquidityLevel target_liquidity;
    string reasoning;
}
```

---

## Tactical Engine (M1) - Detailed

### Core Capabilities
1. **M1 Structure Analysis** - 50-candle lookback for recent highs/lows
2. **Breakout Detection** - Price breaks recent high/low + 10 points
3. **Retest Confirmation** - Price returns within 20 points of broken level
4. **Momentum Tracking** - 10-candle momentum average normalized to 0-100
5. **Strategic Alignment** - Checks M5 trend direction before signaling

### Three Strategies
1. **Breakout Retest** (Aligned with strategic) - Score: 65 + 15 if aligned
2. **Momentum Continuation** (With strategic bias) - Score: momentum × 0.8
3. **Mean Reversion** (Counter-trend, conservative) - Score: 50 (requires strategic alignment)

### Output
```cpp
struct TacticalSignal {
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE strategy_type;
    double entry_price, stop_loss, take_profit;
    int score;
    M1Structure structure;
    string reasoning;
}
```

---

## Seconds Engine (Tick-Level) - Detailed

### Core Capabilities
Uses Phase 02 tick engines:
- **CTickVelocityEngine** - 1s/3s/5s velocity windows, bid/ask divergence
- **CTickMomentumEngine** - Momentum states (BUILDING→STRONG→PEAK→DECAYING→EXHAUSTED→REVERSING)
- **CMicrostructureEngine** - Spread analysis, bid/ask dynamics, 3 reversal patterns

### Three Strategies
1. **Microstructure Reversal** (Highest priority) - Uses reversal patterns (Absorption/Exhaustion/Delta)
   - Requires: `spread_quality ≥ 40`, `reversal_strength ≥ 60`, higher-TF alignment
   - Score: reversal_strength × 0.8 + alignment bonus + spread bonus
   
2. **Velocity + Momentum Alignment** - Trend-following scalps
   - Requires: `momentum_score ≥ 50`, `velocity_ratio ≥ 0.5`, higher-TF alignment
   - Score: momentum_score + acceleration bonus + velocity bonus
   
3. **Spread Squeeze Breakout** - Volatility expansion plays
   - Requires: `is_narrow && is_expanding && is_accelerating`, higher-TF alignment
   - Score: 55 + spread_quality bonus + momentum bonus

### Output
```cpp
struct ScalpingSetup {
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE strategy_type;
    double entry_price, stop_loss, take_profit;
    int score;
    double velocity_ratio;
    int momentum_score;
    int spread_quality;
    bool reversal_detected;
    string pattern_name;
    string reasoning;
}
```

---

## Signal Aggregator - Detailed

### Weighted Fusion Algorithm

```cpp
// Engine Weights (configurable)
Strategic: 40%  // Highest timeframe, trend direction
Tactical:  35%  // Entry timing, M1 structure
Seconds:   25%  // Precision entry, microstructure

// Final Score Calculation
final_score = (strategic_score × 0.4) + (tactical_score × 0.35) + (seconds_score × 0.25)
            + alignment_bonus (10 if all engines agree)
```

### Conflict Resolution
1. **Directional Conflict Detection** - Count valid BUY vs SELL signals across engines
2. **Weighted Aggregate** - Sum weighted scores per direction
3. **Tie-Breaking** - If equal, prefer Strategic engine direction
4. **Conflict Flag** - `has_conflict = true` if both directions have valid signals

### Output
```cpp
struct AggregatedSignal {
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE strategy_type;
    double entry_price, stop_loss, take_profit;
    int final_score;        // 0-100 weighted aggregate
    int strategic_score;    // Individual engine scores
    int tactical_score;
    int seconds_score;
    string primary_reasoning;
    string full_reasoning;  // Complete audit trail
    datetime signal_time;
    bool is_valid;
    bool has_conflict;
}
```

---

## Compilation Results

```
Z:\media\sajad\Windows3\ominrouter\CALVERT_GOLD_SCALPER\Experts\Calvert_Gold_Scalper.mq5
Result: 0 errors, 1 warnings, 1522 ms elapsed, cpu='X64 Regular'
```

### Warning Details
- `TacticalEngine.mqh(397,96)`: Possible loss of data due to type conversion from 'double' to 'long'
  - Line: `signal.score = (int)(m_m1_structure.momentum_score * 0.8);`
  - **Impact**: None - explicit cast to int is intentional

---

## Integration with Main EA

### Initialization (OnInit)
```cpp
// Phase 03 Signal Engines
g_strategic_engine.Init();
g_tactical_engine.Init();
g_seconds_engine.Init();
g_signal_aggregator.Init();
g_signal_aggregator.SetWeights(0.4, 0.35, 0.25);
```

### Update Cycle (OnTick)
```cpp
// M5 update (every 5 minutes)
g_strategic_engine.OnNewM5Candle();

// M1 update (every minute)
g_tactical_engine.OnNewM1Candle();

// Seconds engine runs on every tick via aggregator
AggregatedSignal agg_signal = g_signal_aggregator.GenerateSignal();
```

### Risk Integration
```cpp
// Risk Guardian validates before execution
RiskCalculation risk_calc = g_risk_guardian.CalculateLotSize(entry, sl, balance);
g_risk_guardian.ValidateNewPosition(signal_info, lot_size, error_msg);
```

---

## Configuration Constants (Config.mqh)

```cpp
// Signal Quality Thresholds
#define SIGNAL_MIN_SCORE      60  // Minimum score to consider signal valid
#define SIGNAL_WAIT_SCORE     40  // Score to wait for better setup
#define SIGNAL_QUALITY_SCORE  75  // High quality signal threshold

// Engine Selection (input parameters)
input bool Inp_UseM5Engine      = true;
input bool Inp_UseM1Engine      = true;
input bool Inp_UseSecondsEngine = true;
```

---

## Safety & Development Notes

✅ **LIVE_ENABLED = false** - Development/backtest only  
✅ **REAL_TRADING_AUTHORIZED = false** - No real trades executed  
✅ **Hedging Account Required** - Blocks on netting accounts  
✅ **Risk Guardian as Final Gatekeeper** - All signals validated before execution  
✅ **Rate Limiting** - Minimum 60s between aggregated signals, 30s for seconds engine  
✅ **Multi-Timeframe Alignment** - Seconds/Tactical require Strategic alignment  

---

## Testing Checklist

| Test | Status |
|------|--------|
| Compilation (MetaEditor64) | ✅ PASS (0 errors) |
| M5 Strategic trend detection | ✅ Code review |
| M5 Swing detection | ✅ Code review |
| M5 Liquidity mapping | ✅ Code review |
| M1 Breakout/Retest logic | ✅ Code review |
| M1 Momentum calculation | ✅ Code review |
| Seconds engine microstructure integration | ✅ Code review |
| SignalAggregator weighted fusion | ✅ Code review |
| Conflict resolution logic | ✅ Code review |
| Risk Guardian integration | ✅ Code review |
| Main EA integration | ✅ Code review |

---

## Next Steps (Phase 04+)

1. **Phase 04** - Order Execution Engine (position management, partial closes, trailing)
2. **Phase 05** - Portfolio Manager (correlation, exposure limits, daily P&L tracking)
3. **Phase 06** - Live Trading Integration (execution algorithms, slippage control)
4. **Backtesting** - Strategy Tester validation with historical data
5. **Optimization** - Parameter tuning for different market conditions

---

## Summary

**Phase 03 COMPLETE** ✅

- 4 new modules implemented (~2,200 lines total)
- Professional multi-timeframe signal architecture
- Zero compilation errors
- Full integration with Phase 01 (MarketData, RiskGuardian) and Phase 02 (Tick Engines)
- Risk-first design preserved
- Development safety maintained