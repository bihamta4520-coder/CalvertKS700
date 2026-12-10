# CALVERT GOLD SCALPER - Project Memory

## Project Overview
MQL5 Expert Advisor for MetaTrader 5 - Gold (XAUUSD) scalping system with multi-timeframe analysis.

## Current Phase Status

| Phase | Status | Description |
|-------|--------|-------------|
| Phase 01 | ✅ COMPLETE | Core Infrastructure (Config, MarketData, Logger, RiskGuardian, PortfolioManager) |
| Phase 02 | ✅ COMPLETE | Tick-Level Engines (TickVelocity, TickMomentum, Microstructure) |
| Phase 03 | ✅ COMPLETE | Signal Generation Engines (Strategic M5, Tactical M1, Seconds Tick, SignalAggregator) |
| Phase 04 | ⏳ PENDING | Order Execution Engine |
| Phase 05 | ⏳ PENDING | Portfolio Manager |
| Phase 06 | ⏳ PENDING | Live Trading Integration |

## Phase 03 Details (Completed 2026-11-26)

### Modules Implemented
1. **StrategicEngine.mqh** (~780 lines) - M5 trend structure, swing detection, liquidity mapping, 3 strategies
2. **TacticalEngine.mqh** (~550 lines) - M1 structure, breakout/retest, momentum, 3 strategies
3. **SecondsEngine.mqh** (~400 lines) - Sub-second scalping using tick engines, 3 strategies
4. **SignalAggregator.mqh** (~500 lines) - Multi-engine fusion, weighted scoring (40/35/25), conflict resolution

### Architecture
```
Strategic (M5) ──┐
Tactical (M1) ───┼──► SignalAggregator (Weighted Fusion) ──► RiskGuardian (Gatekeeper)
Seconds (Tick) ──┘
```

### Compilation Result
- **0 errors, 1 warning** (double→long conversion in TacticalEngine.mqh:397)
- MetaEditor64 path: `/home/sajad/.mt5/drive_c/Program Files/MetaTrader 5/MetaEditor64.exe`
- All modules integrate with Phase 01 & 02

### Key Features
- **Multi-timeframe**: M5 strategic → M1 tactical → Tick seconds
- **Weighted fusion**: 40% Strategic, 35% Tactical, 25% Seconds
- **Conflict resolution**: Directional conflict detection + weighted tie-breaking
- **Risk-first**: RiskGuardian validates all signals before execution
- **Safety flags**: LIVE_ENABLED=false, REAL_TRADING_AUTHORIZED=false

## Development Safety
✅ HEDGING account mandatory (blocks on netting)
✅ No real trades executed in development
✅ All signals validated by RiskGuardian

## Next Steps
1. Create Phase03_Validation.md ✅ DONE
2. Run basic backtest in Strategy Tester
3. Phase 04: Order Execution Engine