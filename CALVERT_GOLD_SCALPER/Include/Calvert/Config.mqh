//+------------------------------------------------------------------+
//|                                              Config.mqh          |
//|                        CALVERT GOLD SCALPER                      |
//|                     Configuration Module                         |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_CONFIG_MQH
#define CALVERT_CONFIG_MQH

//--- Global Safety Flags (Development Only)
#define LIVE_ENABLED                 false
#define REAL_TRADING_AUTHORIZED      false
#define PRODUCTION_DEPLOYMENT        false

//--- Magic Number
#define MAGIC_NUMBER                 13276787  // 0xCA1VERT (CALVERT in hex-like)

//--- Symbol
#define TARGET_SYMBOL                "XAUUSD"

//--- Timeframes
#define TIMEFRAME_STRATEGIC          PERIOD_M5
#define TIMEFRAME_TACTICAL           PERIOD_M1

//--- Position Limits
#define MAX_POSITIONS_TOTAL          5
#define MAX_POSITIONS_PER_DIRECTION  5

//--- Risk Parameters
#define RISK_PER_TRADE_PERCENT       0.25      // 0.25% of balance
#define MAX_AGGREGATE_RISK_PERCENT   1.25      // 1.25% of balance
#define MAX_SPREAD_MULTIPLIER        3.0       // Max spread as multiple of average

//--- Signal Quality Thresholds
#define SIGNAL_MIN_SCORE             60
#define SIGNAL_WAIT_SCORE            70
#define SIGNAL_QUALITY_SCORE         80

//--- Score Weights (Total = 100)
#define WEIGHT_TREND                 20
#define WEIGHT_MARKET_STRUCTURE      20
#define WEIGHT_LIQUIDITY             15
#define WEIGHT_MOMENTUM              15
#define WEIGHT_ENTRY_QUALITY         20
#define WEIGHT_VOLATILITY_COST       10

//--- Engine Selection
#define USE_M5_ENGINE                true
#define USE_M1_ENGINE                true
#define USE_SECONDS_ENGINE           true

//--- Tick Engine Settings
#define TICK_BUFFER_SIZE             1000
#define TICK_VELOCITY_WINDOW_1S      1
#define TICK_VELOCITY_WINDOW_3S      3
#define TICK_VELOCITY_WINDOW_5S      5

//--- ATR Settings
#define ATR_PERIOD                   14
#define ATR_MULTIPLIER_SL            1.5
#define ATR_MULTIPLIER_TP            2.0

//--- Swing Detection
#define SWING_LOOKBACK               20
#define SWING_STRENGTH               2

//--- Microstructure
#define MICRO_REVERSAL_TICKS         10
#define MOMENTUM_DECAY_THRESHOLD     0.3

//--- Trade Management
#define BREAKEVEN_TRIGGER_ATR        1.0
#define TRAILING_START_ATR           1.5
#define TRAILING_STEP_ATR            0.5
#define MAX_HOLDING_TIME_MINUTES     240

//--- Spread Protection
#define MAX_SPREAD_POINTS            50
#define SPREAD_CHECK_ENABLED         true

//--- Slippage
#define MAX_SLIPPAGE_POINTS          10

//--- System States
enum ENUM_SYSTEM_STATE
{
    STATE_READY        = 0,  // System initialized, waiting for conditions
    STATE_ACTIVE       = 1,  // Actively trading
    STATE_WAITING      = 2,  // Waiting for better conditions
    STATE_ENTRY_BLOCKED = 3, // Entry blocked by conditions
    STATE_RISK_BLOCKED  = 4, // Entry blocked by risk limits
    STATE_DATA_INVALID  = 5, // Invalid or stale data
    STATE_EXECUTION_ERROR = 6, // Execution error occurred
    STATE_RECOVERY      = 7, // Recovering positions after restart
    STATE_BLOCKED       = 8  // Permanently blocked (e.g., netting account)
};

//--- Market Regimes
enum ENUM_MARKET_REGIME
{
    REGIME_UNKNOWN       = 0,
    REGIME_STRONG_TREND  = 1,
    REGIME_TREND_PULLBACK = 2,
    REGIME_FAST_MOMENTUM = 3,
    REGIME_BREAKOUT      = 4,
    REGIME_LIQUIDITY_REVERSAL = 5,
    REGIME_LOW_VOLATILITY = 6,
    REGIME_ABNORMAL_SPREAD = 7,
    REGIME_UNSTABLE      = 8
};

//--- Strategy Types
enum ENUM_STRATEGY_TYPE
{
    STRATEGY_NONE           = 0,
    STRATEGY_LIQUIDITY_REV  = 1,
    STRATEGY_BREAKOUT_RETEST = 2,
    STRATEGY_TREND_PULLBACK = 3,
    STRATEGY_MOMENTUM_EXP   = 4
};

//--- Signal Direction (matches MQL5 POSITION_TYPE: 0=BUY, 1=SELL)
enum ENUM_SIGNAL_DIRECTION
{
    SIGNAL_NONE  = -1,
    SIGNAL_BUY   = 0,  // POSITION_TYPE_BUY
    SIGNAL_SELL  = 1   // POSITION_TYPE_SELL
};

//--- Signal Quality
struct SignalInfo
{
    ENUM_SIGNAL_DIRECTION direction;
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    ENUM_STRATEGY_TYPE    strategy_type;
    ENUM_MARKET_REGIME    market_regime;
    datetime              signal_time;
    int                   score;              // 0-100
    double                risk_amount;        // Account currency
    double                lot_size;
    bool                  is_valid;

    void Reset()
    {
        direction     = SIGNAL_NONE;
        entry_price   = 0.0;
        stop_loss     = 0.0;
        take_profit   = 0.0;
        strategy_type = STRATEGY_NONE;
        market_regime = REGIME_UNKNOWN;
        signal_time   = 0;
        score         = 0;
        risk_amount   = 0.0;
        lot_size      = 0.0;
        is_valid      = false;
    }
};

//--- Position Tracking
struct PositionInfo
{
    ulong           ticket;
    ENUM_SIGNAL_DIRECTION direction;
    double          volume;
    double          open_price;
    double          stop_loss;
    double          take_profit;
    double          current_sl;
    double          current_tp;
    datetime        open_time;
    ENUM_STRATEGY_TYPE strategy_type;
    int             magic;
    bool            is_breakeven;
    bool            is_trailing;

    void Reset()
    {
        ticket        = 0;
        direction     = SIGNAL_NONE;
        volume        = 0.0;
        open_price    = 0.0;
        stop_loss     = 0.0;
        take_profit   = 0.0;
        current_sl    = 0.0;
        current_tp    = 0.0;
        open_time     = 0;
        strategy_type = STRATEGY_NONE;
        magic         = 0;
        is_breakeven  = false;
        is_trailing   = false;
    }
};

//--- Account Info Cache
struct AccountInfoCache
{
    double          balance;
    double          equity;
    double          free_margin;
    double          margin_level;
    bool            is_hedging;
    ENUM_ACCOUNT_MARGIN_MODE margin_mode;
    datetime        last_update;

    void Reset()
    {
        balance       = 0.0;
        equity        = 0.0;
        free_margin   = 0.0;
        margin_level  = 0.0;
        is_hedging    = false;
        margin_mode   = ACCOUNT_MARGIN_MODE_RETAIL_NETTING;
        last_update   = 0;
    }
};

//--- Symbol Info Cache
struct SymbolInfoCache
{
    double          bid;
    double          ask;
    double          last;
    double          spread;
    double          spread_avg;
    double          point;
    double          tick_size;
    double          tick_value;
    double          contract_size;
    double          volume_min;
    double          volume_max;
    double          volume_step;
    int             stop_level;
    int             digits;
    bool            is_valid;
    datetime        last_tick_time;

    void Reset()
    {
        bid           = 0.0;
        ask           = 0.0;
        last          = 0.0;
        spread        = 0.0;
        spread_avg    = 0.0;
        point         = 0.0;
        tick_size     = 0.0;
        tick_value    = 0.0;
        contract_size = 0.0;
        volume_min    = 0.0;
        volume_max    = 0.0;
        volume_step   = 0.0;
        stop_level    = 0;
        digits        = 0;
        is_valid      = false;
        last_tick_time = 0;
    }
};

//--- Risk Calculation Result
struct RiskCalculation
{
    double          lot_size;
    double          risk_amount;
    double          sl_distance_points;
    double          sl_distance_price;
    bool            is_valid;
    string          error_message;

    void Reset()
    {
        lot_size           = 0.0;
        risk_amount        = 0.0;
        sl_distance_points = 0.0;
        sl_distance_price  = 0.0;
        is_valid           = false;
        error_message      = "";
    }
};

//--- Engine Score
struct EngineScore
{
    ENUM_STRATEGY_TYPE engine_type;
    int                score;
    bool               is_available;
    string             reason;

    void Reset()
    {
        engine_type  = STRATEGY_NONE;
        score        = 0;
        is_available = false;
        reason       = "";
    }
};

#endif // CALVERT_CONFIG_MQH