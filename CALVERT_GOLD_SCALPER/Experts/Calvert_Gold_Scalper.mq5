//+------------------------------------------------------------------+
//|                                              Calvert_Gold_Scalper.mq5 |
//|                        CALVERT GOLD SCALPER                      |
//|                     Main Expert Advisor                          |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property link      ""
#property version   "1.00"
#property strict

#include <Trade\Trade.mqh>
#include "../Include/Calvert/Config.mqh"
#include "../Include/Calvert/MarketData.mqh"
#include "../Include/Calvert/Logger.mqh"
#include "../Include/Calvert/PortfolioManager.mqh"
#include "../Include/Calvert/RiskGuardian.mqh"
#include "../Include/Calvert/TickVelocity.mqh"
#include "../Include/Calvert/TickMomentum.mqh"
#include "../Include/Calvert/Microstructure.mqh"
#include "../Include/Calvert/StrategicEngine.mqh"
#include "../Include/Calvert/TacticalEngine.mqh"
#include "../Include/Calvert/SecondsEngine.mqh"
#include "../Include/Calvert/SignalAggregator.mqh"
#include "../Include/Calvert/EntryExitLogic.mqh"

//--- Global Instance Definitions
CMarketDataEngine        g_market_data;
CTrade                   g_trade;
CLogger                  g_logger;
CPortfolioManager        g_portfolio;
CRiskGuardian            g_risk_guardian;
// Tick Engine instances (Phase 02)
CTickVelocityEngine      g_tick_velocity;
CTickMomentumEngine      g_tick_momentum;
CMicrostructureEngine    g_microstructure;
// Signal Engines (Phase 03)
CStrategicEngine         g_strategic_engine;
CTacticalEngine          g_tactical_engine;
CSecondsEngine           g_seconds_engine;
CSignalAggregator        g_signal_aggregator;
// Entry/Exit Logic (Phase 04)
CEntryExitLogic          g_entry_exit_logic;

//--- Global State Variables
ENUM_SYSTEM_STATE   g_system_state = STATE_READY;
AccountInfoCache    g_account_info;
SignalInfo          g_last_signal;
datetime            g_last_signal_time = 0;
int                 g_consecutive_errors = 0;
datetime            g_last_error_time = 0;

//--- Input Parameters
input group "=== CALVERT GOLD SCALPER - Core Settings ==="
input string    Inp_Symbol             = TARGET_SYMBOL;     // Target Symbol
input int       Inp_MagicNumber        = MAGIC_NUMBER;      // Magic Number
input bool      Inp_EnableLiveTrading  = LIVE_ENABLED;      // Enable Live Trading (DEV: false)

//--- Risk Management
input group "=== Risk Management ==="
input double    Inp_RiskPerTrade       = RISK_PER_TRADE_PERCENT;      // Risk Per Trade (%)
input double    Inp_MaxAggregateRisk   = MAX_AGGREGATE_RISK_PERCENT;  // Max Aggregate Risk (%)
input int       Inp_MaxPositions       = MAX_POSITIONS_TOTAL;         // Max Total Positions

//--- Spread Protection
input group "=== Spread Protection ==="
input bool      Inp_SpreadCheck        = SPREAD_CHECK_ENABLED;        // Enable Spread Check
input double    Inp_MaxSpreadMult      = MAX_SPREAD_MULTIPLIER;       // Max Spread Multiplier
input int       Inp_MaxSpreadPoints    = MAX_SPREAD_POINTS;           // Max Spread (Points)

//--- Engine Selection
input group "=== Engine Selection ==="
input bool      Inp_UseM5Engine        = USE_M5_ENGINE;               // Use M5 Strategic Engine
input bool      Inp_UseM1Engine        = USE_M1_ENGINE;               // Use M1 Tactical Engine
input bool      Inp_UseSecondsEngine   = USE_SECONDS_ENGINE;          // Use Seconds Scalping Engine

//--- Signal Quality
input group "=== Signal Quality ==="
input int       Inp_MinSignalScore     = SIGNAL_MIN_SCORE;            // Minimum Signal Score
input int       Inp_WaitSignalScore    = SIGNAL_WAIT_SCORE;           // Wait Score Threshold
input int       Inp_QualitySignalScore = SIGNAL_QUALITY_SCORE;        // Quality Score Threshold

//--- Slippage & Execution
input group "=== Execution ==="
input int       Inp_MaxSlippage        = MAX_SLIPPAGE_POINTS;         // Max Slippage (Points)

//+------------------------------------------------------------------+
//| Expert initialization function                                   |
//+------------------------------------------------------------------+
int OnInit()
{
    Print("==========================================");
    Print("CALVERT GOLD SCALPER v1.0.0 - Starting");
    Print("==========================================");

    //--- Safety Check: Development Mode
    if(!LIVE_ENABLED)
    {
        Print("MODE: DEVELOPMENT / BACKTEST ONLY");
        Print("LIVE_ENABLED = false - No real trades will be executed");
    }
    else
    {
        Print("WARNING: LIVE TRADING ENABLED!");
    }

    //--- Verify Symbol
    if(_Symbol != Inp_Symbol)
    {
        Print("WARNING: Running on ", _Symbol, ", configured for ", Inp_Symbol);
        // Continue anyway for testing
    }

    //--- Initialize Logger
    g_logger.Init(LOG_INFO, false); // Set to LOG_DEBUG for verbose output

    //--- Initialize Trade Object
    g_trade.SetExpertMagicNumber(Inp_MagicNumber);
    g_trade.SetDeviationInPoints(Inp_MaxSlippage);
    g_trade.SetAsyncMode(false); // Synchronous for reliability

    //--- Initialize Portfolio Manager
    g_portfolio.Init(Inp_MagicNumber);

    //--- Initialize Risk Guardian
    g_risk_guardian.Init(Inp_RiskPerTrade, Inp_MaxAggregateRisk, Inp_MaxPositions, Inp_MagicNumber);

    //--- Initialize Market Data Engine
    if(!g_market_data.Initialize())
    {
        g_logger.Critical("Market Data Engine initialization failed");
        g_system_state = STATE_DATA_INVALID;
        return INIT_FAILED;
    }

    //--- Initialize Tick Engine (Phase 02)
    g_tick_velocity.Init();
    g_tick_momentum.Init(&g_tick_velocity);
    g_microstructure.Init(&g_tick_velocity, &g_tick_momentum);
    g_tick_momentum.SetThresholds(0.1, 0.3, 0.5, 3);
    g_microstructure.SetThresholds(MAX_SPREAD_MULTIPLIER, 0.5, 2.0, MICRO_REVERSAL_TICKS);
    g_logger.Info("Tick Engine initialized (Velocity, Momentum, Microstructure)");

    //--- Initialize Signal Engines (Phase 03)
    g_strategic_engine.Init();
    g_tactical_engine.Init();
    g_seconds_engine.Init();
    g_signal_aggregator.Init();
    g_signal_aggregator.SetWeights(0.4, 0.35, 0.25); // Strategic:Tactical:Seconds
    g_logger.Info("Signal Engines initialized (Strategic M5, Tactical M1, Seconds Scalping, Aggregator)");

    //--- Initialize Entry/Exit Logic (Phase 04)
    g_entry_exit_logic.Init();
    g_logger.Info("Entry/Exit Logic initialized (Phase 04)");

    //--- Check Account Type (Hedging vs Netting)
    if(!CheckAccountType())
    {
        Print("FATAL: Account type check failed");
        g_system_state = STATE_BLOCKED;
        return INIT_FAILED;
    }

    //--- Update Account Info
    UpdateAccountInfo();

    //--- Validate Symbol Specifications
    if(!ValidateSymbolSpecs())
    {
        Print("FATAL: Symbol validation failed");
        g_system_state = STATE_DATA_INVALID;
        return INIT_FAILED;
    }

    //--- Initialize System State
    g_system_state = STATE_READY;
    g_consecutive_errors = 0;

    Print("Initialization Complete");
    Print("System State: ", EnumToString(g_system_state));
    Print("Account: ", (g_account_info.is_hedging ? "Hedging" : "Netting"));
    Print("Balance: ", DoubleToString(g_account_info.balance, 2));
    Print("Free Margin: ", DoubleToString(g_account_info.free_margin, 2));
    Print("Spread: ", DoubleToString(g_market_data.GetCurrentSpread(), 1), " points");
    Print("==========================================");

    return INIT_SUCCEEDED;
}

//+------------------------------------------------------------------+
//| Expert deinitialization function                                 |
//+------------------------------------------------------------------+
void OnDeinit(const int reason)
{
    Print("==========================================");
    Print("CALVERT GOLD SCALPER - Shutting Down");
    Print("Reason: ", reason);
    Print("System State: ", EnumToString(g_system_state));
    Print("==========================================");
}

//+------------------------------------------------------------------+
//| Expert tick function                                             |
//+------------------------------------------------------------------+
void OnTick()
{
    //--- Update Market Data
    g_market_data.OnTick();

    //--- Update Tick Engine (Phase 02)
    UpdateTickEngine();

    //--- Update Account Info periodically
    static datetime last_account_update = 0;
    if(TimeCurrent() - last_account_update > 30)
    {
        UpdateAccountInfo();
        last_account_update = TimeCurrent();
    }

    //--- Sync Portfolio
    g_portfolio.Sync();

    //--- Update Aggregate Risk
    g_risk_guardian.UpdateAggregateRisk(g_account_info.balance);

    //--- Check System Health
    if(!CheckSystemHealth())
    {
        return;
    }

    //--- Recovery Mode: Reconcile positions on restart
    if(g_system_state == STATE_RECOVERY)
    {
        if(RecoverPositions())
        {
            g_system_state = STATE_READY;
        }
        return;
    }

    //--- Signal Engine Updates (Phase 03)
    UpdateSignalEngines();

    //--- Generate and Log Signals (Phase 03) - ALWAYS runs, independent of LIVE_ENABLED
    GenerateAndLogSignals();

    //--- Process Trading Signals (Phase 03+) - LIVE ONLY
    if(Inp_EnableLiveTrading && LIVE_ENABLED)
    {
        ProcessTradingSignals();
    }

    //--- Logging
    static datetime last_log_time = 0;
    if(TimeCurrent() - last_log_time > 60) // Log every minute
    {
        LogMarketStatus();
        g_portfolio.PrintStatus();
        LogTickEngineStatus();
        LogSignalEngineStatus();
        last_log_time = TimeCurrent();
    }
}

//+------------------------------------------------------------------+
//| Trade Transaction Event                                          |
//+------------------------------------------------------------------+
void OnTradeTransaction(const MqlTradeTransaction &trans,
                        const MqlTradeRequest &request,
                        const MqlTradeResult &result)
{
    // Log transaction for debugging
    Print("Transaction: Type=", trans.type, " Order=", trans.order, " Deal=", trans.deal, " Result=", result.retcode);
}

//+------------------------------------------------------------------+
//| Check Account Type (Hedging Required)                           |
//+------------------------------------------------------------------+
bool CheckAccountType()
{
    g_account_info.margin_mode = (ENUM_ACCOUNT_MARGIN_MODE)AccountInfoInteger(ACCOUNT_MARGIN_MODE);
    g_account_info.is_hedging = (g_account_info.margin_mode == ACCOUNT_MARGIN_MODE_RETAIL_HEDGING);

    if(!g_account_info.is_hedging)
    {
        Print("ERROR: Account is Netting mode. Hedging required for dual-direction trading.");
        Print("Dual-direction trading (BUY + SELL simultaneously) requires Hedging account.");
        Print("System will be BLOCKED. No trades will be executed.");
        return false;
    }

    Print("Account Type: Hedging - OK");
    return true;
}

//+------------------------------------------------------------------+
//| Validate Symbol Specifications                                   |
//+------------------------------------------------------------------+
bool ValidateSymbolSpecs()
{
    SymbolInfoCache si = g_market_data.GetSymbolInfo();

    if(!si.is_valid)
    {
        Print("ERROR: Invalid symbol info");
        return false;
    }

    if(si.volume_min <= 0 || si.volume_max <= 0 || si.volume_step <= 0)
    {
        Print("ERROR: Invalid volume specifications");
        return false;
    }

    if(si.tick_value <= 0 || si.tick_size <= 0 || si.point <= 0)
    {
        Print("ERROR: Invalid tick/point specifications");
        return false;
    }

    if(si.contract_size <= 0)
    {
        Print("ERROR: Invalid contract size");
        return false;
    }

    Print("Symbol Specs Validated:");
    Print("  Min Volume: ", DoubleToString(si.volume_min, 2));
    Print("  Max Volume: ", DoubleToString(si.volume_max, 2));
    Print("  Volume Step: ", DoubleToString(si.volume_step, 2));
    Print("  Tick Value: ", DoubleToString(si.tick_value, 2));
    Print("  Tick Size: ", DoubleToString(si.tick_size, 5));
    Print("  Point: ", DoubleToString(si.point, 5));
    Print("  Contract Size: ", DoubleToString(si.contract_size, 0));
    Print("  Stop Level: ", si.stop_level);
    Print("  Digits: ", si.digits);

    return true;
}

//+------------------------------------------------------------------+
//| Update Account Info Cache                                        |
//+------------------------------------------------------------------+
void UpdateAccountInfo()
{
    g_account_info.balance       = AccountInfoDouble(ACCOUNT_BALANCE);
    g_account_info.equity        = AccountInfoDouble(ACCOUNT_EQUITY);
    g_account_info.free_margin   = AccountInfoDouble(ACCOUNT_MARGIN_FREE);
    g_account_info.margin_level  = AccountInfoDouble(ACCOUNT_MARGIN_LEVEL);
    g_account_info.last_update   = TimeCurrent();
}

//+------------------------------------------------------------------+
//| Check System Health                                              |
//+------------------------------------------------------------------+
bool CheckSystemHealth()
{
    // Check connection
    if(!IsConnected())
    {
        if(g_system_state != STATE_DATA_INVALID)
        {
            Print("WARNING: Connection lost");
            g_system_state = STATE_DATA_INVALID;
        }
        return false;
    }

    // Check data freshness
    if(!g_market_data.IsDataFresh(10))
    {
        if(g_system_state != STATE_DATA_INVALID)
        {
            Print("WARNING: Stale market data");
            g_system_state = STATE_DATA_INVALID;
        }
        return false;
    }

    // Check spread
    if(Inp_SpreadCheck && !g_market_data.IsSpreadNormal())
    {
        if(g_system_state != STATE_ENTRY_BLOCKED)
        {
            Print("WARNING: Abnormal spread detected: ", DoubleToString(g_market_data.GetCurrentSpread(), 1), " points");
            g_system_state = STATE_ENTRY_BLOCKED;
        }
        return false;
    }

    // Check free margin
    if(g_account_info.free_margin < 100) // Minimum $100 free margin
    {
        if(g_system_state != STATE_RISK_BLOCKED)
        {
            Print("WARNING: Insufficient free margin: ", DoubleToString(g_account_info.free_margin, 2));
            g_system_state = STATE_RISK_BLOCKED;
        }
        return false;
    }

    // Check symbol validity
    if(!g_market_data.GetSymbolInfo().is_valid)
    {
        if(g_system_state != STATE_DATA_INVALID)
        {
            Print("WARNING: Invalid symbol data");
            g_system_state = STATE_DATA_INVALID;
        }
        return false;
    }

    // System healthy - update state if was blocked
    if(g_system_state == STATE_DATA_INVALID || g_system_state == STATE_ENTRY_BLOCKED || g_system_state == STATE_RISK_BLOCKED)
    {
        g_system_state = STATE_READY;
    }

    return true;
}

//+------------------------------------------------------------------+
//| Connection Check                                                 |
//+------------------------------------------------------------------+
bool IsConnected()
{
    return !IsStopped() && TerminalInfoInteger(TERMINAL_CONNECTED);
}

//+------------------------------------------------------------------+
//| Recover Positions After Restart                                  |
//+------------------------------------------------------------------+
bool RecoverPositions()
{
    Print("Recovering positions...");

    int recovered = 0;
    for(int i = PositionsTotal() - 1; i >= 0; i--)
    {
        ulong ticket = PositionGetTicket(i);
        if(ticket > 0)
        {
            if(PositionGetInteger(POSITION_MAGIC) == Inp_MagicNumber)
            {
                if(PositionGetString(POSITION_SYMBOL) == _Symbol)
                {
                    recovered++;
                    Print("Recovered position: Ticket=", ticket, " Type=", PositionGetInteger(POSITION_TYPE), " Volume=", PositionGetDouble(POSITION_VOLUME));
                }
            }
        }
    }

    Print("Recovery complete: ", recovered, " positions found");
    return true;
}

//+------------------------------------------------------------------+
//| Log Market Status                                                |
//+------------------------------------------------------------------+
void LogMarketStatus()
{
    SymbolInfoCache si = g_market_data.GetSymbolInfo();

    Print("--- MARKET STATUS ---");
    Print("Time: ", TimeToString(TimeCurrent(), TIME_DATE | TIME_MINUTES | TIME_SECONDS));
    Print("Bid: ", DoubleToString(si.bid, si.digits), " Ask: ", DoubleToString(si.ask, si.digits));
    Print("Spread: ", DoubleToString(si.spread, 1), " points (Avg: ", DoubleToString(g_market_data.GetAverageSpread(), 1), ")");
    Print("ATR(14): ", DoubleToString(g_market_data.GetATR(), 5));
    Print("Positions: ", CountOwnPositions(), "/", Inp_MaxPositions);
    Print("System State: ", EnumToString(g_system_state));
    Print("Account: Balance=", DoubleToString(g_account_info.balance, 2), " Equity=", DoubleToString(g_account_info.equity, 2), " FreeMargin=", DoubleToString(g_account_info.free_margin, 2));
    Print("---------------------");
}

//+------------------------------------------------------------------+
//| Count Own Positions                                              |
//+------------------------------------------------------------------+
int CountOwnPositions()
{
    int count = 0;
    for(int i = PositionsTotal() - 1; i >= 0; i--)
    {
        ulong ticket = PositionGetTicket(i);
        if(ticket > 0)
        {
            if(PositionGetInteger(POSITION_MAGIC) == Inp_MagicNumber)
            {
                if(PositionGetString(POSITION_SYMBOL) == _Symbol)
                {
                    count++;
                }
            }
        }
    }
    return count;
}

//+------------------------------------------------------------------+
//| Placeholder: Calculate Position Size (Phase 06)                 |
//+------------------------------------------------------------------+
double CalculatePositionSize(double entry_price, double stop_loss)
{
    // Placeholder - Full implementation in Phase 06
    SymbolInfoCache si = g_market_data.GetSymbolInfo();

    double sl_distance = fabs(entry_price - stop_loss);
    if(sl_distance <= 0)
        return 0.0;

    double risk_amount = g_account_info.balance * (Inp_RiskPerTrade / 100.0);
    double sl_points = sl_distance / si.point;
    double tick_value = si.tick_value;
    double lot_size = risk_amount / (sl_points * tick_value);

    // Normalize to volume step
    lot_size = NormalizeDouble(lot_size / si.volume_step, 0) * si.volume_step;

    // Clamp to min/max
    lot_size = MathMax(lot_size, si.volume_min);
    lot_size = MathMin(lot_size, si.volume_max);

    return lot_size;
}

//+------------------------------------------------------------------+
//| Validate Signal (Phase 04 - Complete Implementation)            |
//+------------------------------------------------------------------+
bool ValidateSignal(const SignalInfo &signal)
{
    // PHASE 04: Complete multi-layer validation

    // Layer 1: Basic validity
    if(!signal.is_valid)
    {
        Print("REJECT: Signal marked as invalid");
        return false;
    }

    // Layer 2: Score threshold
    if(signal.score < Inp_MinSignalScore)
    {
        Print("REJECT: Signal score too low (", signal.score, " < ", Inp_MinSignalScore, ")");
        return false;
    }

    // Layer 3: Direction validation
    if(signal.direction != SIGNAL_BUY && signal.direction != SIGNAL_SELL)
    {
        Print("REJECT: Invalid signal direction (", EnumToString(signal.direction), ")");
        return false;
    }

    // Layer 4: Price validation
    SymbolInfoCache si = g_market_data.GetSymbolInfo();

    if(signal.entry_price <= 0 || signal.stop_loss <= 0 || signal.take_profit <= 0)
    {
        Print("REJECT: Invalid price levels (Entry=", signal.entry_price,
              " SL=", signal.stop_loss, " TP=", signal.take_profit, ")");
        return false;
    }

    // Layer 5: Stop Loss / Take Profit logic validation
    if(signal.direction == SIGNAL_BUY)
    {
        if(signal.stop_loss >= signal.entry_price)
        {
            Print("REJECT: BUY signal with invalid SL (SL >= Entry)");
            return false;
        }
        if(signal.take_profit <= signal.entry_price)
        {
            Print("REJECT: BUY signal with invalid TP (TP <= Entry)");
            return false;
        }
    }
    else // SIGNAL_SELL
    {
        if(signal.stop_loss <= signal.entry_price)
        {
            Print("REJECT: SELL signal with invalid SL (SL <= Entry)");
            return false;
        }
        if(signal.take_profit >= signal.entry_price)
        {
            Print("REJECT: SELL signal with invalid TP (TP >= Entry)");
            return false;
        }
    }

    // Layer 6: Risk:Reward ratio validation
    double sl_distance = MathAbs(signal.entry_price - signal.stop_loss);
    double tp_distance = MathAbs(signal.take_profit - signal.entry_price);
    double risk_reward_ratio = (sl_distance > 0) ? (tp_distance / sl_distance) : 0;

    if(risk_reward_ratio < 1.5)
    {
        Print("REJECT: Risk:Reward ratio too low (", DoubleToString(risk_reward_ratio, 2), " < 1.5)");
        return false;
    }

    // Layer 7: Spread check
    if(Inp_SpreadCheck && !g_market_data.IsSpreadNormal())
    {
        Print("REJECT: Abnormal spread (", DoubleToString(si.spread, 1), " points)");
        return false;
    }

    // Layer 8: Stop level compliance
    double price_distance_sl = MathAbs(signal.entry_price - signal.stop_loss) / si.point;
    double price_distance_tp = MathAbs(signal.take_profit - signal.entry_price) / si.point;

    if(price_distance_sl < si.stop_level)
    {
        Print("REJECT: SL too close to entry (", price_distance_sl, " < ", si.stop_level, " points)");
        return false;
    }

    if(price_distance_tp < si.stop_level)
    {
        Print("REJECT: TP too close to entry (", price_distance_tp, " < ", si.stop_level, " points)");
        return false;
    }

    // Layer 9: Time validity
    if(signal.signal_time > 0 && TimeCurrent() - signal.signal_time > 10)
    {
        Print("REJECT: Signal too old (", TimeCurrent() - signal.signal_time, "s > 10s)");
        return false;
    }

    // All validation layers passed
    Print("VALIDATE: Signal passed all validation layers (score=", signal.score,
          " RR=", DoubleToString(risk_reward_ratio, 2), ")");
    return true;
}

//+------------------------------------------------------------------+
//| Update Tick Engine (Phase 02)                                   |
//+------------------------------------------------------------------+
void UpdateTickEngine()
{
    // Get ticks from market data buffer
    TickBuffer tick_buffer = g_market_data.GetTickBuffer();
    int tick_count = tick_buffer.Count();

    if(tick_count < 2)
        return;

    // Copy recent ticks to array for processing
    TickData ticks[];
    ArrayResize(ticks, tick_count);
    int copied = 0;

    // TickBuffer.GetTick(i) returns: i=0 (oldest), i=count-1 (newest)
    // Copy all ticks in order (oldest to newest)
    for(int i = 0; i < tick_count; i++)
    {
        TickData td;
        if(tick_buffer.GetTick(i, td))
        {
            ticks[copied] = td;
            copied++;
        }
    }

    if(copied < 2)
        return;

    // Verify data order: ticks[] should be oldest-first
    // CalculateVelocity expects: ticks[0] = oldest, ticks[count-1] = newest
    // The function iterates backwards from newest, which is correct for time-window analysis

    // Update velocity engine
    VelocityData vd = g_tick_velocity.CalculateVelocity(ticks, copied);

    // Update momentum engine
    MomentumData md = g_tick_momentum.UpdateMomentum();

    // Update microstructure with latest tick
    TickData latest_tick;
    if(tick_buffer.GetLatest(latest_tick))
    {
        g_microstructure.OnTick(latest_tick);
    }

    // Log tick engine status periodically (every 30 seconds)
    static datetime last_tick_log = 0;
    if(TimeCurrent() - last_tick_log > 30)
    {
        if(vd.is_valid)
        {
            g_logger.MarketData("Tick Velocity: 1s=" + DoubleToString(vd.velocity_1s, 2) +
                                " 3s=" + DoubleToString(vd.velocity_3s, 2) +
                                " 5s=" + DoubleToString(vd.velocity_5s, 2) +
                                " Ratio=" + DoubleToString(g_tick_velocity.GetVelocityRatio(), 2),
                                LOG_DEBUG);
        }

        if(md.is_valid)
        {
            g_logger.MarketData("Tick Momentum: State=" + EnumToString(g_tick_momentum.GetMomentumState()) +
                                " Dir=" + EnumToString(md.direction) +
                                " Score=" + IntegerToString(g_tick_momentum.GetMomentumScore()) +
                                " Persist=" + DoubleToString(md.persistence, 0) + "s",
                                LOG_DEBUG);
        }

        SpreadAnalysis sa = g_microstructure.GetSpreadAnalysis();
        if(sa.is_valid)
        {
            g_logger.MarketData("Microstructure: Spread=" + DoubleToString(sa.current_spread, 1) +
                                " Ratio=" + DoubleToString(sa.spread_ratio, 2) +
                                " Quality=" + IntegerToString(g_microstructure.GetSpreadQualityScore()) +
                                " Expanding=" + (sa.is_expanding ? "Y" : "N"),
                                LOG_DEBUG);
        }

        MicroReversalSignal rs = g_microstructure.GetReversalSignal();
        if(rs.is_valid && rs.signal_detected)
        {
            g_logger.Signal("Microstructure Reversal: " + rs.pattern_name +
                            " Dir=" + EnumToString(rs.direction) +
                            " Strength=" + DoubleToString(rs.strength, 1) +
                            " Entry=" + DoubleToString(rs.entry_price_hint, 2));
        }

        // Tick Engine Diagnostics (every 30 seconds)
        VelocityData vd_diag = g_tick_velocity.GetCurrentVelocity();
        MomentumData md_diag = g_tick_momentum.GetCurrentMomentum();
        SpreadAnalysis sa_diag = g_microstructure.GetSpreadAnalysis();
        bool market_valid = g_market_data.IsDataValid();
        bool engines_ready = g_seconds_engine.AreEnginesReady();

        Print("=== TICK ENGINE DIAGNOSTICS ===");
        Print("TickBuffer: count=", tick_count, " copied=", copied);
        Print("TickVelocity: 1s_cnt=", vd_diag.tick_count_1s, " 3s_cnt=", vd_diag.tick_count_3s, " 5s_cnt=", vd_diag.tick_count_5s,
              " valid=", vd_diag.is_valid ? "YES" : "NO",
              " vel_1s=", DoubleToString(vd_diag.velocity_1s, 2),
              " vel_3s=", DoubleToString(vd_diag.velocity_3s, 2),
              " vel_5s=", DoubleToString(vd_diag.velocity_5s, 2));
        Print("TickMomentum: valid=", md_diag.is_valid ? "YES" : "NO",
              " dir=", EnumToString(md_diag.direction),
              " state=", EnumToString(g_tick_momentum.GetMomentumState()),
              " score=", g_tick_momentum.GetMomentumScore(),
              " accel=", md_diag.is_accelerating ? "Y" : "N");
        Print("Microstructure: valid=", sa_diag.is_valid ? "YES" : "NO",
              " spread=", DoubleToString(sa_diag.current_spread, 1),
              " ratio=", DoubleToString(sa_diag.spread_ratio, 2),
              " quality=", g_microstructure.GetSpreadQualityScore());
        Print("MarketData: valid=", market_valid ? "YES" : "NO",
              " M1_count=", g_market_data.GetM1Count(),
              " M5_count=", g_market_data.GetM5Count());
        Print("SecondsEngine: ready=", engines_ready ? "YES" : "NO");
        Print("Errors: invalid_ticks=", g_market_data.GetInvalidTickCount(),
              " stale_data=", g_market_data.GetStaleDataCount());
        Print("================================");

        last_tick_log = TimeCurrent();
    }
}

//+------------------------------------------------------------------+
//| Log Tick Engine Status                                           |
//+------------------------------------------------------------------+
void LogTickEngineStatus()
{
    VelocityData vd = g_tick_velocity.GetCurrentVelocity();
    MomentumData md = g_tick_momentum.GetCurrentMomentum();
    SpreadAnalysis sa = g_microstructure.GetSpreadAnalysis();

    Print("--- TICK ENGINE STATUS ---");
    Print("Velocity: 1s=" + DoubleToString(vd.velocity_1s, 2) + " 3s=" + DoubleToString(vd.velocity_3s, 2) + " 5s=" + DoubleToString(vd.velocity_5s, 2) +
          " Ratio=" + DoubleToString(g_tick_velocity.GetVelocityRatio(), 2) +
          " BidAskDiv=" + DoubleToString(g_tick_velocity.GetBidAskVelocityDivergence(), 2));
    Print("Momentum: State=" + EnumToString(g_tick_momentum.GetMomentumState()) +
          " Dir=" + EnumToString(md.direction) +
          " Score=" + IntegerToString(g_tick_momentum.GetMomentumScore()) +
          " 1s=" + DoubleToString(md.momentum_1s, 2) +
          " Persist=" + DoubleToString(md.persistence, 0) + "s" +
          " Accel=" + (md.is_accelerating ? "Y" : "N") +
          " Decel=" + (md.is_decelerating ? "Y" : "N") +
          " Exhausted=" + (md.is_exhausted ? "Y" : "N"));
    Print("Microstructure: Spread=" + DoubleToString(sa.current_spread, 1) + "pts" +
          " Avg=" + DoubleToString(sa.avg_spread, 1) +
          " Ratio=" + DoubleToString(sa.spread_ratio, 2) +
          " Quality=" + IntegerToString(g_microstructure.GetSpreadQualityScore()) +
          " Vel=" + DoubleToString(sa.spread_velocity, 2) +
          " Expanding=" + (sa.is_expanding ? "Y" : "N") +
          " Contracting=" + (sa.is_contracting ? "Y" : "N"));

    MicroReversalSignal rs = g_microstructure.GetReversalSignal();
    if(rs.signal_detected)
    {
        Print("Reversal Signal: " + rs.pattern_name + " Dir=" + EnumToString(rs.direction) +
              " Str=" + DoubleToString(rs.strength, 1) + " Entry=" + DoubleToString(rs.entry_price_hint, 2));
    }
    Print("--------------------------");
}

//+------------------------------------------------------------------+
//| Update Signal Engines (Phase 03)                                |
//+------------------------------------------------------------------+
void UpdateSignalEngines()
{
    // Update Strategic Engine on new M5 candle
    static datetime last_m5_update = 0;
    datetime current_m5_time = TimeCurrent() - (TimeCurrent() % 300); // M5 boundary
    if(current_m5_time > last_m5_update)
    {
        g_strategic_engine.OnNewM5Candle();
        last_m5_update = current_m5_time;
    }

    // Update Tactical Engine on new M1 candle
    static datetime last_m1_update = 0;
    datetime current_m1_time = TimeCurrent() - (TimeCurrent() % 60); // M1 boundary
    if(current_m1_time > last_m1_update)
    {
        g_tactical_engine.OnNewM1Candle();
        last_m1_update = current_m1_time;
    }

    // Seconds engine runs on every tick (via GenerateSignal in aggregation)
}

//+------------------------------------------------------------------+
//| Generate and Log Signals (Independent of Live Trading)          |
//+------------------------------------------------------------------+
void GenerateAndLogSignals()
{
    // Generate signals from all engines
    StrategicSignal strat_signal = g_strategic_engine.GenerateSignal();
    TacticalSignal tact_signal = g_tactical_engine.GenerateSignal();
    ScalpingSetup sec_signal = g_seconds_engine.GenerateSignal();
    AggregatedSignal agg_signal = g_signal_aggregator.GenerateSignal();

    // Log individual engine signals
    if(strat_signal.is_valid)
    {
        g_logger.Signal("STRATEGIC: " + EnumToString(strat_signal.direction) + " score=" + IntegerToString(strat_signal.score) +
                        " (" + EnumToString(strat_signal.strategy_type) + ") " + strat_signal.reasoning);
    }
    else
    {
        static datetime last_strat_log = 0;
        if(TimeCurrent() - last_strat_log > 60)
        {
            Print("Strategic (M5): Not ready - " + strat_signal.reasoning);
            last_strat_log = TimeCurrent();
        }
    }

    if(tact_signal.is_valid)
    {
        g_logger.Signal("TACTICAL: " + EnumToString(tact_signal.direction) + " score=" + IntegerToString(tact_signal.score) +
                        " (" + EnumToString(tact_signal.strategy_type) + ") " + tact_signal.reasoning);
    }
    else
    {
        static datetime last_tact_log = 0;
        if(TimeCurrent() - last_tact_log > 60)
        {
            Print("Tactical (M1): Not ready - " + tact_signal.reasoning);
            last_tact_log = TimeCurrent();
        }
    }

    if(sec_signal.is_valid)
    {
        g_logger.Signal("SECONDS: " + EnumToString(sec_signal.direction) + " score=" + IntegerToString(sec_signal.score) +
                        " (" + EnumToString(sec_signal.strategy_type) + ") " + sec_signal.reasoning);
    }
    else
    {
        static datetime last_sec_log = 0;
        if(TimeCurrent() - last_sec_log > 60)
        {
            Print("Seconds Engine: Not ready - " + sec_signal.reasoning);
            last_sec_log = TimeCurrent();
        }
    }

    // Log aggregated signal
    if(agg_signal.is_valid)
    {
        g_logger.Signal("AGGREGATED: " + EnumToString(agg_signal.direction) + " score=" + IntegerToString(agg_signal.final_score) +
                        " (M5=" + IntegerToString(agg_signal.strategic_score) +
                        " M1=" + IntegerToString(agg_signal.tactical_score) +
                        " SEC=" + IntegerToString(agg_signal.seconds_score) + ")" +
                        " CONFLICT=" + (agg_signal.has_conflict ? "YES" : "NO") +
                        " | " + agg_signal.full_reasoning);
    }
    else
    {
        static datetime last_agg_log = 0;
        if(TimeCurrent() - last_agg_log > 60)
        {
            Print("SignalAggregator: No valid signal - " + agg_signal.full_reasoning);
            last_agg_log = TimeCurrent();
        }
    }
}

//+------------------------------------------------------------------+
//| Process Trading Signals (Phase 04) - LIVE ONLY                   |
//+------------------------------------------------------------------+
void ProcessTradingSignals()
{
    // PHASE 04: Use Entry/Exit Logic Manager
    EntryDecision entry_decision = g_entry_exit_logic.EvaluateEntry();

    // Entry decision already logged in EvaluateEntry()

    if(!entry_decision.should_enter)
    {
        // Decision already logged with rejection reason
        return;
    }

    // PHASE 04: Entry approved - simulate execution (NO REAL OrderSend)
    Print("╔════════════════════════════════════════════════════════════╗");
    Print("║ PHASE 04: ENTRY SIGNAL APPROVED (SIMULATION ONLY)         ║");
    Print("╠════════════════════════════════════════════════════════════╣");
    Print("║ Direction:     ", EnumToString(entry_decision.direction));
    Print("║ Entry Price:   ", DoubleToString(entry_decision.entry_price, 5));
    Print("║ Stop Loss:     ", DoubleToString(entry_decision.stop_loss, 5));
    Print("║ Take Profit:   ", DoubleToString(entry_decision.take_profit, 5));
    Print("║ Final Score:   ", entry_decision.final_score);
    Print("║ Quality:       ", entry_decision.quality_assessment);
    Print("╠════════════════════════════════════════════════════════════╣");
    Print("║ SAFETY LOCK: LIVE_ENABLED = false                         ║");
    Print("║ NO REAL OrderSend() EXECUTED                               ║");
    Print("╚════════════════════════════════════════════════════════════╝");

    // In development mode, just log - don't execute
    if(!LIVE_ENABLED)
    {
        Print("DEVELOPMENT MODE: Entry signal approved but NOT executed (safety lock active)");
    }

    // PHASE 04: Manage open positions (exit logic)
    ManageOpenPositions();
}

//+------------------------------------------------------------------+
//| Manage Open Positions - Exit Logic (Phase 04)                    |
//+------------------------------------------------------------------+
void ManageOpenPositions()
{
    // PHASE 04: Check all open positions for exit conditions
    for(int i = PositionsTotal() - 1; i >= 0; i--)
    {
        ulong ticket = PositionGetTicket(i);
        if(ticket <= 0)
            continue;

        // Only manage our positions
        if(PositionGetInteger(POSITION_MAGIC) != Inp_MagicNumber)
            continue;

        if(PositionGetString(POSITION_SYMBOL) != _Symbol)
            continue;

        // Evaluate exit decision
        ExitDecision exit_decision = g_entry_exit_logic.EvaluateExit(ticket);

        if(exit_decision.should_exit)
        {
            Print("╔════════════════════════════════════════════════════════════╗");
            Print("║ PHASE 04: EXIT SIGNAL DETECTED (SIMULATION ONLY)          ║");
            Print("╠════════════════════════════════════════════════════════════╣");
            Print("║ Ticket:        ", ticket);
            Print("║ Exit Reason:   ", exit_decision.exit_reason);
            Print("║ Exit Price:    ", DoubleToString(exit_decision.exit_price, 5));
            Print("╠════════════════════════════════════════════════════════════╣");
            Print("║ SAFETY LOCK: LIVE_ENABLED = false                         ║");
            Print("║ NO REAL PositionClose() EXECUTED                          ║");
            Print("╚════════════════════════════════════════════════════════════╝");
        }
        // Exit decision already logged in EvaluateExit()
    }
}

//+------------------------------------------------------------------+
//| Log Signal Engine Status                                        |
//+------------------------------------------------------------------+
void LogSignalEngineStatus()
{
    Print("--- SIGNAL ENGINE STATUS ---");

    // Strategic Engine
    TrendStructure trend = g_strategic_engine.GetTrendStructure();
    if(trend.is_valid)
    {
        Print("Strategic (M5): Regime=" + EnumToString(trend.regime) +
              " Trend=" + EnumToString(trend.trend_direction) +
              " Strength=" + DoubleToString(trend.trend_strength, 1) +
              " Swings=" + IntegerToString(trend.swing_count) +
              " LastHigh=" + DoubleToString(trend.last_swing_high, 2) +
              " LastLow=" + DoubleToString(trend.last_swing_low, 2));
    }
    else
    {
        Print("Strategic (M5): Not ready");
    }

    // Tactical Engine
    M1Structure m1_struct = g_tactical_engine.GetM1Structure();
    if(m1_struct.is_valid)
    {
        Print("Tactical (M1): Regime=" + EnumToString(m1_struct.regime) +
              " Bias=" + EnumToString(m1_struct.bias) +
              " Momentum=" + DoubleToString(m1_struct.momentum_score, 1) +
              " Breakout=" + (m1_struct.breakout_detected ? "Y" : "N") +
              " Retest=" + (m1_struct.retest_confirmed ? "Y" : "N"));
    }
    else
    {
        Print("Tactical (M1): Not ready");
    }

    // Seconds Engine
    if(g_seconds_engine.AreEnginesReady())
    {
        VelocityData vd = g_tick_velocity.GetCurrentVelocity();
        MomentumData md = g_tick_momentum.GetCurrentMomentum();
        SpreadAnalysis sa = g_microstructure.GetSpreadAnalysis();

        Print("Seconds Engine: Ready | VelRatio=" + DoubleToString(g_tick_velocity.GetVelocityRatio(), 2) +
              " MomState=" + EnumToString(g_tick_momentum.GetMomentumState()) +
              " MomScore=" + IntegerToString(g_tick_momentum.GetMomentumScore()) +
              " SpreadQual=" + IntegerToString(g_microstructure.GetSpreadQualityScore()) +
              " SpreadRatio=" + DoubleToString(sa.spread_ratio, 2));
    }
    else
    {
        Print("Seconds Engine: Not ready");
    }

    // Aggregated Signal
    AggregatedSignal last_sig = g_signal_aggregator.GetLastSignal();
    if(last_sig.is_valid)
    {
        Print("Last Aggregated: Dir=" + EnumToString(last_sig.direction) +
              " Score=" + IntegerToString(last_sig.final_score) +
              " (M5=" + IntegerToString(last_sig.strategic_score) +
              " M1=" + IntegerToString(last_sig.tactical_score) +
              " SEC=" + IntegerToString(last_sig.seconds_score) + ")" +
              " Conflict=" + (last_sig.has_conflict ? "YES" : "NO"));
    }
    else
    {
        Print("Last Aggregated: No valid signal");
    }

    Print("----------------------------");
}