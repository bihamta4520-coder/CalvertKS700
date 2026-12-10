//+------------------------------------------------------------------+
//|                                             TacticalEngine.mqh   |
//|                        CALVERT GOLD SCALPER                      |
//|                    M1 Tactical Signal Engine                     |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_TACTICAL_ENGINE_MQH
#define CALVERT_TACTICAL_ENGINE_MQH

#include "Config.mqh"
#include "MarketData.mqh"
#include "StrategicEngine.mqh"

//--- Forward declarations for global instances
class CMarketDataEngine;
class CStrategicEngine;

extern CMarketDataEngine g_market_data;
extern CStrategicEngine  g_strategic_engine;

//--- M1 Market Structure
struct M1Structure
{
    ENUM_MARKET_REGIME    regime;
    ENUM_SIGNAL_DIRECTION bias;               // Directional bias from M5
    double                momentum_score;     // 0-100
    bool                  breakout_detected;
    double                breakout_level;
    bool                  retest_confirmed;
    datetime              breakout_time;
    bool                  is_valid;

    void Reset()
    {
        regime            = REGIME_UNKNOWN;
        bias              = SIGNAL_NONE;
        momentum_score    = 0.0;
        breakout_detected = false;
        breakout_level    = 0.0;
        retest_confirmed  = false;
        breakout_time     = 0;
        is_valid          = false;
    }
};

//--- Tactical Signal Output
struct TacticalSignal
{
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE    strategy_type;
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    int                   score;              // 0-100
    M1Structure           structure;
    string                reasoning;
    datetime              signal_time;
    bool                  is_valid;

    void Reset()
    {
        direction     = SIGNAL_NONE;
        strategy_type = STRATEGY_NONE;
        entry_price   = 0.0;
        stop_loss     = 0.0;
        take_profit   = 0.0;
        score         = 0;
        structure.Reset();
        reasoning     = "";
        signal_time   = 0;
        is_valid      = false;
    }
};

//--- M1 Tactical Engine Class
class CTacticalEngine
{
private:
    // Analysis cache
    M1Structure          m_m1_structure;
    CandleData           m_prev_m1_candle;
    bool                 m_has_prev_m1;

    // Breakout tracking
    double               m_recent_high;
    double               m_recent_low;
    datetime             m_high_time;
    datetime             m_low_time;
    int                  m_lookback_candles;

    // Momentum tracking (from M1 candles)
    double               m_momentum_values[];
    int                  m_momentum_count;

public:
    CTacticalEngine()
    {
        m_has_prev_m1 = false;
        m_lookback_candles = 50;
        m_momentum_count = 0;
        ArrayResize(m_momentum_values, 200);
        m_m1_structure.Reset();
    }

    ~CTacticalEngine()
    {
        ArrayFree(m_momentum_values);
    }

    void Init() {}

    //--- Main analysis - call on each new M1 candle
    void OnNewM1Candle()
    {
        if(!g_market_data.IsDataValid())
        {
            static datetime last_log = 0;
            if(TimeCurrent() - last_log > 30)
            {
                Print("TacticalEngine: Market data not valid, skipping M1 update");
                last_log = TimeCurrent();
            }
            return;
        }

        // Get strategic bias
        UpdateStrategicBias();

        // Analyze M1 structure
        AnalyzeM1Structure();

        // Update momentum
        UpdateMomentum();

        // Log tactical engine status periodically
        static datetime last_status_log = 0;
        if(TimeCurrent() - last_status_log > 30)
        {
            Print("TacticalEngine: M1Count=", g_market_data.GetM1Count(),
                  " RequiredLookback=", m_lookback_candles,
                  " StructureValid=", m_m1_structure.is_valid,
                  " Bias=", EnumToString(m_m1_structure.bias),
                  " Regime=", EnumToString(m_m1_structure.regime),
                  " Momentum=", DoubleToString(m_m1_structure.momentum_score, 1),
                  " Breakout=", (m_m1_structure.breakout_detected ? "Y" : "N"),
                  " Retest=", (m_m1_structure.retest_confirmed ? "Y" : "N"));
            last_status_log = TimeCurrent();
        }

        // Store current candle
        CandleData current;
        if(g_market_data.GetM1Candle(0, current))
        {
            m_prev_m1_candle = current;
            m_has_prev_m1 = true;
        }
    }

    //--- Generate tactical signal
    TacticalSignal GenerateSignal()
    {
        TacticalSignal signal;
        signal.Reset();

        if(!g_market_data.IsDataValid() || !m_m1_structure.is_valid)
        {
            signal.reasoning = "Engine not initialized or data invalid";
            return signal;
        }

        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        if(!si.is_valid)
        {
            signal.reasoning = "Invalid symbol info";
            return signal;
        }

        double atr = g_market_data.GetATR(0);
        if(atr <= 0)
        {
            signal.reasoning = "ATR not available";
            return signal;
        }

        double current_price = si.bid;

        // Strategy 1: Breakout Retest (aligned with strategic)
        if(m_m1_structure.breakout_detected && m_m1_structure.retest_confirmed)
        {
            signal = GenerateBreakoutRetestSignal(current_price, atr);
            if(signal.is_valid)
                return signal;
        }

        // Strategy 2: Momentum Continuation (aligned with strategic trend)
        if(m_m1_structure.bias != SIGNAL_NONE && m_m1_structure.momentum_score > 60)
        {
            signal = GenerateMomentumContinuationSignal(current_price, atr);
            if(signal.is_valid)
                return signal;
        }

        // Strategy 3: Mean Reversion (counter-trend, lower score)
        if(m_m1_structure.regime == REGIME_LOW_VOLATILITY)
        {
            signal = GenerateMeanReversionSignal(current_price, atr);
            if(signal.is_valid)
                return signal;
        }

        signal.reasoning = "No valid tactical setup";
        return signal;
    }

    //--- Get current M1 structure
    M1Structure GetM1Structure() const { return m_m1_structure; }

    //--- Check alignment with strategic engine
    bool IsAlignedWithStrategic(ENUM_SIGNAL_DIRECTION direction) const
    {
        TrendStructure strategic_trend = g_strategic_engine.GetTrendStructure();
        if(strategic_trend.trend_direction == SIGNAL_NONE)
            return true; // No strategic bias, allow any

        return strategic_trend.trend_direction == direction;
    }

private:
    //--- Get strategic bias from M5 engine
    void UpdateStrategicBias()
    {
        TrendStructure trend = g_strategic_engine.GetTrendStructure();
        m_m1_structure.bias = trend.trend_direction;
        m_m1_structure.regime = trend.regime;
    }

    //--- Analyze M1 price structure (using completed candles only)
    void AnalyzeM1Structure()
    {
        // Need m_lookback_candles completed candles (indices 1 to m_lookback_candles)
        // index 0 is the current forming candle
        int m1_count = g_market_data.GetM1Count();
        if(m1_count < m_lookback_candles + 1)
        {
            m_m1_structure.is_valid = false;
            static datetime last_warn = 0;
            if(TimeCurrent() - last_warn > 30)
            {
                Print("TacticalEngine: Need ", m_lookback_candles + 1, " M1 candles, have ", m1_count);
                last_warn = TimeCurrent();
            }
            return;
        }

        // Find recent high/low using completed candles only (start from index 1)
        m_recent_high = 0.0;
        m_recent_low = DBL_MAX;
        int valid_candles = 0;

        for(int i = 1; i <= m_lookback_candles; i++)
        {
            CandleData candle;
            if(!g_market_data.GetM1Candle(i, candle))
                continue;

            valid_candles++;
            if(candle.high > m_recent_high)
            {
                m_recent_high = candle.high;
                m_high_time = candle.time;
            }
            if(candle.low < m_recent_low)
            {
                m_recent_low = candle.low;
                m_low_time = candle.time;
            }
        }

        // Require minimum valid candles
        if(valid_candles < m_lookback_candles / 2)
        {
            m_m1_structure.is_valid = false;
            return;
        }

        // Detect breakout
        if(m_has_prev_m1)
        {
            SymbolInfoCache si = g_market_data.GetSymbolInfo();
            double current_price = si.bid;

            // Bullish breakout
            if(!m_m1_structure.breakout_detected && current_price > m_recent_high + si.point * 10)
            {
                m_m1_structure.breakout_detected = true;
                m_m1_structure.breakout_level = m_recent_high;
                m_m1_structure.breakout_time = TimeCurrent();
            }
            // Bearish breakout
            else if(!m_m1_structure.breakout_detected && current_price < m_recent_low - si.point * 10)
            {
                m_m1_structure.breakout_detected = true;
                m_m1_structure.breakout_level = m_recent_low;
                m_m1_structure.breakout_time = TimeCurrent();
            }

            // Check for retest (price returns to broken level)
            if(m_m1_structure.breakout_detected && !m_m1_structure.retest_confirmed)
            {
                double dist = fabs(current_price - m_m1_structure.breakout_level) / si.point;
                if(dist < 20) // Within 20 points of breakout level
                {
                    m_m1_structure.retest_confirmed = true;
                }
            }

            // Reset breakout if too much time passed (5 minutes)
            if(m_m1_structure.breakout_detected && TimeCurrent() - m_m1_structure.breakout_time > 300)
            {
                m_m1_structure.breakout_detected = false;
                m_m1_structure.retest_confirmed = false;
            }
        }

        m_m1_structure.is_valid = true;
    }

    //--- Update momentum from M1 candles
    void UpdateMomentum()
    {
        if(g_market_data.GetM1Count() < 10)
            return;

        m_momentum_count = 0;
        double sum_momentum = 0.0;

        for(int i = 0; i < 10 && i < g_market_data.GetM1Count(); i++)
        {
            CandleData current, prev;
            if(g_market_data.GetM1Candle(i, current) && g_market_data.GetM1Candle(i+1, prev))
            {
                double momentum = (current.close - prev.close) / (current.high - current.low + 0.00001);
                m_momentum_values[m_momentum_count] = momentum;
                sum_momentum += momentum;
                m_momentum_count++;
            }
        }

        if(m_momentum_count > 0)
        {
            double avg_momentum = sum_momentum / m_momentum_count;
            // Normalize to 0-100
            m_m1_structure.momentum_score = (int)MathMin(100.0, MathMax(0.0, 50.0 + avg_momentum * 100.0));
        }
    }

    //--- Generate Breakout Retest Signal (PHASE 04: Complete Entry Logic)
    TacticalSignal GenerateBreakoutRetestSignal(double current_price, double atr)
    {
        TacticalSignal signal;
        signal.Reset();

        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        // PHASE 04: Validate breakout level exists
        if(m_m1_structure.breakout_level <= 0)
        {
            signal.reasoning = "REJECT: No valid M1 breakout level";
            return signal;
        }

        // Direction from breakout
        if(current_price > m_m1_structure.breakout_level)
            signal.direction = SIGNAL_BUY;
        else
            signal.direction = SIGNAL_SELL;

        // PHASE 04: Check alignment with strategic (required)
        if(!IsAlignedWithStrategic(signal.direction))
        {
            signal.reasoning = "REJECT: M1 breakout not aligned with M5 strategic bias";
            return signal;
        }

        // PHASE 04: Validate retest distance (must be close to level)
        double dist_to_level = fabs(current_price - m_m1_structure.breakout_level) / si.point;
        if(dist_to_level > 30)
        {
            signal.reasoning = "REJECT: Too far from M1 breakout level (" +
                             DoubleToString(dist_to_level, 1) + " points > 30)";
            return signal;
        }

        // PHASE 04: Check for retest confirmation candle
        CandleData retest_candle;
        bool has_confirmation = false;
        if(g_market_data.GetM1Candle(1, retest_candle))
        {
            if(signal.direction == SIGNAL_BUY)
            {
                // Bullish retest: low touches level, closes above
                has_confirmation = (retest_candle.low <= m_m1_structure.breakout_level + si.point * 5) &&
                                 (retest_candle.close > m_m1_structure.breakout_level);
            }
            else
            {
                // Bearish retest: high touches level, closes below
                has_confirmation = (retest_candle.high >= m_m1_structure.breakout_level - si.point * 5) &&
                                 (retest_candle.close < m_m1_structure.breakout_level);
            }
        }

        if(!has_confirmation)
        {
            signal.reasoning = "WAIT: No M1 retest confirmation candle";
            return signal;
        }

        // PHASE 04: Entry confirmed
        signal.strategy_type = STRATEGY_BREAKOUT_RETEST;
        signal.entry_price = current_price;

        if(signal.direction == SIGNAL_BUY)
        {
            signal.stop_loss = m_m1_structure.breakout_level - atr * 0.5;
            signal.take_profit = current_price + (current_price - signal.stop_loss) * 1.5;
        }
        else
        {
            signal.stop_loss = m_m1_structure.breakout_level + atr * 0.5;
            signal.take_profit = current_price - (signal.stop_loss - current_price) * 1.5;
        }

        // PHASE 04: Calculate quality score
        int base_score = 60;
        int alignment_bonus = IsAlignedWithStrategic(signal.direction) ? 20 : 0;
        int proximity_bonus = (int)((30 - dist_to_level) / 3); // Closer = better
        int confirmation_bonus = has_confirmation ? 10 : 0;

        signal.score = base_score + alignment_bonus + proximity_bonus + confirmation_bonus;
        signal.score = MathMin(signal.score, 95);

        signal.structure = m_m1_structure;
        signal.signal_time = TimeCurrent();
        signal.reasoning = "ENTRY: M1 Breakout Retest | Level=" + DoubleToString(m_m1_structure.breakout_level, si.digits) +
                          " | Dir=" + EnumToString(signal.direction) +
                          " Aligned=" + (IsAlignedWithStrategic(signal.direction) ? "Yes" : "No");
        signal.is_valid = (signal.score >= SIGNAL_MIN_SCORE);

        return signal;
    }

    //--- Generate Momentum Continuation Signal (PHASE 04: Complete Entry Logic)
    TacticalSignal GenerateMomentumContinuationSignal(double current_price, double atr)
    {
        TacticalSignal signal;
        signal.Reset();

        signal.direction = m_m1_structure.bias;

        if(signal.direction == SIGNAL_NONE)
        {
            signal.reasoning = "REJECT: No directional M1 bias";
            return signal;
        }

        // PHASE 04: Require strong momentum score
        if(m_m1_structure.momentum_score < 60)
        {
            signal.reasoning = "REJECT: Insufficient momentum (score=" +
                             IntegerToString(m_m1_structure.momentum_score) + " < 60)";
            return signal;
        }

        // PHASE 04: Check alignment with strategic
        if(!IsAlignedWithStrategic(signal.direction))
        {
            signal.reasoning = "REJECT: M1 momentum not aligned with M5 strategic";
            return signal;
        }

        // PHASE 04: Validate recent price action supports momentum
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        CandleData last_candle;
        bool momentum_confirmed = false;

        if(g_market_data.GetM1Candle(1, last_candle))
        {
            if(signal.direction == SIGNAL_BUY)
            {
                // Bullish momentum: last candle should be bullish and strong
                double candle_body = last_candle.close - last_candle.open;
                double candle_range = last_candle.high - last_candle.low;
                momentum_confirmed = (candle_body > 0) && (candle_body / candle_range > 0.6);
            }
            else
            {
                // Bearish momentum: last candle should be bearish and strong
                double candle_body = last_candle.open - last_candle.close;
                double candle_range = last_candle.high - last_candle.low;
                momentum_confirmed = (candle_body > 0) && (candle_body / candle_range > 0.6);
            }
        }

        if(!momentum_confirmed)
        {
            signal.reasoning = "WAIT: Last M1 candle does not confirm momentum";
            return signal;
        }

        // PHASE 04: Entry confirmed
        signal.strategy_type = STRATEGY_MOMENTUM_EXP;
        signal.entry_price = current_price;

        // SL based on recent M1 structure
        if(signal.direction == SIGNAL_BUY)
        {
            signal.stop_loss = m_recent_low - atr * 0.3;
            signal.take_profit = current_price + (current_price - signal.stop_loss) * 2.0;
        }
        else
        {
            signal.stop_loss = m_recent_high + atr * 0.3;
            signal.take_profit = current_price - (signal.stop_loss - current_price) * 2.0;
        }

        // PHASE 04: Calculate quality score
        int base_score = m_m1_structure.momentum_score;
        int alignment_bonus = IsAlignedWithStrategic(signal.direction) ? 15 : 0;
        int confirmation_bonus = momentum_confirmed ? 10 : 0;

        signal.score = base_score + alignment_bonus + confirmation_bonus;
        signal.score = MathMin(signal.score, 95);

        signal.structure = m_m1_structure;
        signal.signal_time = TimeCurrent();
        signal.reasoning = "ENTRY: M1 Momentum | Score=" + IntegerToString(m_m1_structure.momentum_score) +
                          " | Bias=" + EnumToString(signal.direction) +
                          " | Confirmed=" + (momentum_confirmed ? "YES" : "NO") +
                          " | FinalScore=" + IntegerToString(signal.score);
        signal.is_valid = (signal.score >= SIGNAL_MIN_SCORE);

        return signal;
    }

    //--- Generate Mean Reversion Signal (counter-trend, conservative)
    TacticalSignal GenerateMeanReversionSignal(double current_price, double atr)
    {
        TacticalSignal signal;
        signal.Reset();

        // Only take mean reversion if at extremes
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        double range = m_recent_high - m_recent_low;
        double position_in_range = (range > 0) ? (current_price - m_recent_low) / range : 0.5;

        // Buy at bottom 20%, Sell at top 20%
        if(position_in_range < 0.2)
            signal.direction = SIGNAL_BUY;
        else if(position_in_range > 0.8)
            signal.direction = SIGNAL_SELL;
        else
        {
            signal.reasoning = "Price not at range extreme";
            return signal;
        }

        // Mean reversion is counter-trend, require strong strategic support
        if(!IsAlignedWithStrategic(signal.direction))
        {
            signal.reasoning = "Mean reversion not aligned with strategic";
            return signal;
        }

        signal.strategy_type = STRATEGY_LIQUIDITY_REV; // Treat as liquidity reversal
        signal.entry_price = current_price;

        if(signal.direction == SIGNAL_BUY)
        {
            signal.stop_loss = m_recent_low - atr * 0.5;
            signal.take_profit = current_price + range * 0.5; // Target middle of range
        }
        else
        {
            signal.stop_loss = m_recent_high + atr * 0.5;
            signal.take_profit = current_price - range * 0.5;
        }

        signal.score = 50; // Conservative base score
        signal.structure = m_m1_structure;
        signal.signal_time = TimeCurrent();
        signal.reasoning = "M1 Mean Reversion: PosInRange=" + DoubleToString(position_in_range, 2) +
                          " Dir=" + EnumToString(signal.direction);
        signal.is_valid = (signal.score >= SIGNAL_MIN_SCORE);

        return signal;
    }
};

//--- Global instance declaration
extern CTacticalEngine g_tactical_engine;

#endif // CALVERT_TACTICAL_ENGINE_MQH