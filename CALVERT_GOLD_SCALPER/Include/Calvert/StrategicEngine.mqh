//+------------------------------------------------------------------+
//|                                           StrategicEngine.mqh    |
//|                        CALVERT GOLD SCALPER                      |
//|                    M5 Strategic Signal Engine                    |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_STRATEGIC_ENGINE_MQH
#define CALVERT_STRATEGIC_ENGINE_MQH

#include "Config.mqh"
#include "MarketData.mqh"

//--- Forward declaration for global instance
class CMarketDataEngine;
extern CMarketDataEngine g_market_data;

//--- Trend Structure Analysis
struct TrendStructure
{
    ENUM_MARKET_REGIME    regime;
    ENUM_SIGNAL_DIRECTION trend_direction;
    double                trend_strength;       // 0-100
    double                higher_high;
    double                lower_low;
    double                last_swing_high;
    double                last_swing_low;
    int                   swing_count;
    bool                  is_valid;

    void Reset()
    {
        regime           = REGIME_UNKNOWN;
        trend_direction  = SIGNAL_NONE;
        trend_strength   = 0.0;
        higher_high      = 0.0;
        lower_low        = 0.0;
        last_swing_high  = 0.0;
        last_swing_low   = 0.0;
        swing_count      = 0;
        is_valid         = false;
    }
};

//--- Liquidity Level
struct LiquidityLevel
{
    double          price;
    double          strength;         // Volume at level
    int             touches;          // Number of tests
    datetime        last_touch;
    bool            is_buy_side;      // true = buy side liquidity (above), false = sell side (below)
    bool            is_swept;         // Liquidity taken
    bool            is_valid;

    void Reset()
    {
        price       = 0.0;
        strength    = 0.0;
        touches     = 0;
        last_touch  = 0;
        is_buy_side = true;
        is_swept    = false;
        is_valid    = false;
    }
};

//--- Strategic Signal Output
struct StrategicSignal
{
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE    strategy_type;
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    int                   score;              // 0-100
    TrendStructure        trend;
    LiquidityLevel        target_liquidity;
    string                reasoning;
    datetime              signal_time;
    bool                  is_valid;

    void Reset()
    {
        direction      = SIGNAL_NONE;
        strategy_type  = STRATEGY_NONE;
        entry_price    = 0.0;
        stop_loss      = 0.0;
        take_profit    = 0.0;
        score          = 0;
        trend.Reset();
        target_liquidity.Reset();
        reasoning      = "";
        signal_time    = 0;
        is_valid       = false;
    }
};

//--- M5 Strategic Engine Class
class CStrategicEngine
{
private:
    // Analysis cache
    TrendStructure       m_trend_structure;
    LiquidityLevel       m_buy_liquidity[];
    LiquidityLevel       m_sell_liquidity[];
    int                  m_buy_liq_count;
    int                  m_sell_liq_count;
    int                  m_max_liquidity_levels;

    // Swing detection
    double               m_swing_highs[];
    double               m_swing_lows[];
    datetime             m_swing_high_times[];
    datetime             m_swing_low_times[];
    int                  m_swing_high_count;
    int                  m_swing_low_count;

    // Previous candle for structure analysis
    CandleData           m_prev_m5_candle;
    bool                 m_has_prev_candle;

    // Configuration
    int                  m_swing_lookback;
    int                  m_swing_strength;
    int                  m_min_swings_for_trend;

public:
    CStrategicEngine()
    {
        m_buy_liq_count = 0;
        m_sell_liq_count = 0;
        m_max_liquidity_levels = 20;
        ArrayResize(m_buy_liquidity, m_max_liquidity_levels);
        ArrayResize(m_sell_liquidity, m_max_liquidity_levels);
        m_swing_high_count = 0;
        m_swing_low_count = 0;
        ArrayResize(m_swing_highs, 100);
        ArrayResize(m_swing_lows, 100);
        ArrayResize(m_swing_high_times, 100);
        ArrayResize(m_swing_low_times, 100);
        m_has_prev_candle = false;
        m_swing_lookback = SWING_LOOKBACK;
        m_swing_strength = SWING_STRENGTH;
        m_min_swings_for_trend = 3;
        m_trend_structure.Reset();
    }

    ~CStrategicEngine()
    {
        ArrayFree(m_buy_liquidity);
        ArrayFree(m_sell_liquidity);
        ArrayFree(m_swing_highs);
        ArrayFree(m_swing_lows);
        ArrayFree(m_swing_high_times);
        ArrayFree(m_swing_low_times);
    }

    void Init() {}

    //--- Check if data is ready
    bool IsDataReady() const
    {
        return m_trend_structure.is_valid && g_market_data.IsDataValid();
    }

    //--- Main analysis function - call on each new M5 candle
    void OnNewM5Candle()
    {
        if(!g_market_data.IsDataValid())
        {
            static datetime last_log = 0;
            if(TimeCurrent() - last_log > 30)
            {
                Print("StrategicEngine: Market data not valid, skipping M5 update");
                last_log = TimeCurrent();
            }
            return;
        }

        // Update trend structure
        AnalyzeTrendStructure();

        // Log trend structure status periodically
        static datetime last_status_log = 0;
        if(TimeCurrent() - last_status_log > 30)
        {
            Print("StrategicEngine: TrendValid=", m_trend_structure.is_valid,
                  " Regime=", EnumToString(m_trend_structure.regime),
                  " Direction=", EnumToString(m_trend_structure.trend_direction),
                  " Strength=", DoubleToString(m_trend_structure.trend_strength, 1),
                  " SwingHigh=", m_swing_high_count,
                  " SwingLow=", m_swing_low_count,
                  " LastSwingHigh=", DoubleToString(m_trend_structure.last_swing_high, 2),
                  " LastSwingLow=", DoubleToString(m_trend_structure.last_swing_low, 2));
            last_status_log = TimeCurrent();
        }

        // Update liquidity levels
        UpdateLiquidityLevels();

        // Store current candle as previous for next iteration
        CandleData current;
        if(g_market_data.GetM5Candle(0, current))
        {
            m_prev_m5_candle = current;
            m_has_prev_candle = true;
        }
    }

    //--- Generate strategic signal
    StrategicSignal GenerateSignal()
    {
        StrategicSignal signal;
        signal.Reset();

        if(!g_market_data.IsDataValid() || !m_trend_structure.is_valid)
        {
            signal.reasoning = "Engine not initialized or invalid trend";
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

        double current_price = si.bid; // Use bid as reference

        // Strategy 1: Trend Pullback (STRATEGY_TREND_PULLBACK)
        if(m_trend_structure.regime == REGIME_STRONG_TREND || m_trend_structure.regime == REGIME_TREND_PULLBACK)
        {
            signal = GenerateTrendPullbackSignal(current_price, atr);
            if(signal.is_valid)
                return signal;
        }

        // Strategy 2: Liquidity Reversal (STRATEGY_LIQUIDITY_REV)
        if(m_trend_structure.regime == REGIME_LIQUIDITY_REVERSAL)
        {
            signal = GenerateLiquidityReversalSignal(current_price, atr);
            if(signal.is_valid)
                return signal;
        }

        // Strategy 3: Breakout Retest (STRATEGY_BREAKOUT_RETEST)
        if(m_trend_structure.regime == REGIME_BREAKOUT)
        {
            signal = GenerateBreakoutRetestSignal(current_price, atr);
            if(signal.is_valid)
                return signal;
        }

        signal.reasoning = "No valid strategic setup found";
        return signal;
    }

    //--- Get current trend structure
    TrendStructure GetTrendStructure() const { return m_trend_structure; }

    //--- Get liquidity levels
    int GetBuyLiquidityCount() const { return m_buy_liq_count; }
    int GetSellLiquidityCount() const { return m_sell_liq_count; }

    bool GetBuyLiquidity(int index, LiquidityLevel &level) const
    {
        if(index < 0 || index >= m_buy_liq_count)
            return false;
        level = m_buy_liquidity[index];
        return true;
    }

    bool GetSellLiquidity(int index, LiquidityLevel &level) const
    {
        if(index < 0 || index >= m_sell_liq_count)
            return false;
        level = m_sell_liquidity[index];
        return true;
    }

    //--- Check if price is near liquidity
    bool IsNearBuyLiquidity(double price, double threshold_points)
    {
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        for(int i = 0; i < m_buy_liq_count; i++)
        {
            if(!m_buy_liquidity[i].is_swept)
            {
                double dist = fabs(price - m_buy_liquidity[i].price) / si.point;
                if(dist <= threshold_points)
                    return true;
            }
        }
        return false;
    }

    bool IsNearSellLiquidity(double price, double threshold_points)
    {
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        for(int i = 0; i < m_sell_liq_count; i++)
        {
            if(!m_sell_liquidity[i].is_swept)
            {
                double dist = fabs(price - m_sell_liquidity[i].price) / si.point;
                if(dist <= threshold_points)
                    return true;
            }
        }
        return false;
    }

private:
    //--- Analyze trend structure from M5 candles
    void AnalyzeTrendStructure()
    {
        int m5_count = g_market_data.GetM5Count();

        // Log diagnostic info for debugging
        static datetime last_diag_log = 0;
        if(TimeCurrent() - last_diag_log > 30) // Log every 30 seconds
        {
            Print("StrategicEngine Diag: M5Count=", m5_count,
                  " RequiredLookback=", m_swing_lookback,
                  " MinSwingsForTrend=", m_min_swings_for_trend,
                  " DataValid=", g_market_data.IsDataValid(),
                  " TrendValid=", m_trend_structure.is_valid);
            last_diag_log = TimeCurrent();
        }

        if(m5_count < m_swing_lookback)
        {
            m_trend_structure.is_valid = false;
            return;
        }

        // Detect swings
        DetectSwings();

        // Use configured minimum swings instead of hardcoded 2
        if(m_swing_high_count < m_min_swings_for_trend || m_swing_low_count < m_min_swings_for_trend)
        {
            static datetime last_swing_log = 0;
            if(TimeCurrent() - last_swing_log > 30)
            {
                Print("StrategicEngine: Insufficient swings - High=", m_swing_high_count,
                      " Low=", m_swing_low_count,
                      " Required=", m_min_swings_for_trend);
                last_swing_log = TimeCurrent();
            }
            m_trend_structure.is_valid = false;
            return;
        }

        // Determine trend direction and strength
        DetermineTrend();

        // Classify market regime
        ClassifyRegime();

        m_trend_structure.is_valid = true;
    }

    //--- Detect swing highs and lows (using completed candles only)
    void DetectSwings()
    {
        m_swing_high_count = 0;
        m_swing_low_count = 0;

        int m5_count = g_market_data.GetM5Count();
        // Exclude index 0 (current forming candle) - use only completed candles
        // Need at least m_swing_lookback + 1 candles (1 forming + m_swing_lookback completed)
        // Plus 2*m_swing_strength for valid swing detection window
        int min_candles_required = m_swing_lookback + 1 + 2 * m_swing_strength;

        if(m5_count < min_candles_required)
        {
            // Not enough completed candles for swing detection
            static datetime last_warn = 0;
            if(TimeCurrent() - last_warn > 30)
            {
                Print("DetectSwings: Need ", min_candles_required, " candles, have ", m5_count);
                last_warn = TimeCurrent();
            }
            return;
        }

        // Loop over completed candles only (index 0 is forming, start from index 1)
        // We need m_swing_strength candles on each side
        // First valid center: 1 + m_swing_strength (to have m_swing_strength before it)
        // Last valid center: m_swing_lookback (within lookback window)
        int start_index = 1 + m_swing_strength;
        int end_index = m_swing_lookback;

        // Ensure end_index has enough candles on the right side
        if(end_index + m_swing_strength >= m5_count)
            end_index = m5_count - 1 - m_swing_strength;

        for(int i = start_index; i <= end_index; i++)
        {
            CandleData candle;
            if(!g_market_data.GetM5Candle(i, candle))
                continue;

            // Check for swing high (compare with m_swing_strength candles on each side)
            bool is_swing_high = true;
            for(int j = 1; j <= m_swing_strength; j++)
            {
                CandleData left, right;
                if(g_market_data.GetM5Candle(i - j, left) && g_market_data.GetM5Candle(i + j, right))
                {
                    if(left.high >= candle.high || right.high >= candle.high)
                    {
                        is_swing_high = false;
                        break;
                    }
                }
                else
                {
                    is_swing_high = false;
                    break;
                }
            }

            if(is_swing_high && m_swing_high_count < 100)
            {
                m_swing_highs[m_swing_high_count] = candle.high;
                m_swing_high_times[m_swing_high_count] = candle.time;
                m_swing_high_count++;
            }

            // Check for swing low (compare with m_swing_strength candles on each side)
            bool is_swing_low = true;
            for(int j = 1; j <= m_swing_strength; j++)
            {
                CandleData left, right;
                if(g_market_data.GetM5Candle(i - j, left) && g_market_data.GetM5Candle(i + j, right))
                {
                    if(left.low <= candle.low || right.low <= candle.low)
                    {
                        is_swing_low = false;
                        break;
                    }
                }
                else
                {
                    is_swing_low = false;
                    break;
                }
            }

            if(is_swing_low && m_swing_low_count < 100)
            {
                m_swing_lows[m_swing_low_count] = candle.low;
                m_swing_low_times[m_swing_low_count] = candle.time;
                m_swing_low_count++;
            }
        }

        // Store last swings (most recent completed swing = index 0 in swing arrays)
        if(m_swing_high_count > 0)
            m_trend_structure.last_swing_high = m_swing_highs[0];
        if(m_swing_low_count > 0)
            m_trend_structure.last_swing_low = m_swing_lows[0];
    }

    //--- Determine trend direction and strength
    void DetermineTrend()
    {
        if(m_swing_high_count < 2 || m_swing_low_count < 2)
        {
            m_trend_structure.trend_direction = SIGNAL_NONE;
            m_trend_structure.trend_strength = 0;
            return;
        }

        // Compare recent swings
        double recent_high_1 = m_swing_highs[0];
        double recent_high_2 = (m_swing_high_count > 1) ? m_swing_highs[1] : recent_high_1;
        double recent_low_1 = m_swing_lows[0];
        double recent_low_2 = (m_swing_low_count > 1) ? m_swing_lows[1] : recent_low_1;

        bool higher_highs = recent_high_1 > recent_high_2;
        bool higher_lows = recent_low_1 > recent_low_2;
        bool lower_highs = recent_high_1 < recent_high_2;
        bool lower_lows = recent_low_1 < recent_low_2;

        if(higher_highs && higher_lows)
        {
            m_trend_structure.trend_direction = SIGNAL_BUY;
            m_trend_structure.trend_strength = 80;
        }
        else if(lower_highs && lower_lows)
        {
            m_trend_structure.trend_direction = SIGNAL_SELL;
            m_trend_structure.trend_strength = 80;
        }
        else if(higher_highs && !higher_lows)
        {
            m_trend_structure.trend_direction = SIGNAL_BUY;
            m_trend_structure.trend_strength = 60; // Weaker - only HH
        }
        else if(lower_lows && !lower_highs)
        {
            m_trend_structure.trend_direction = SIGNAL_SELL;
            m_trend_structure.trend_strength = 60; // Weaker - only LL
        }
        else
        {
            m_trend_structure.trend_direction = SIGNAL_NONE;
            m_trend_structure.trend_strength = 0;
        }

        // Count valid swings
        m_trend_structure.swing_count = m_swing_high_count + m_swing_low_count;
    }

    //--- Classify market regime
    void ClassifyRegime()
    {
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        double atr = g_market_data.GetATR(0);

        // Check for low volatility
        if(atr > 0 && atr < si.point * 20) // Very low ATR
        {
            m_trend_structure.regime = REGIME_LOW_VOLATILITY;
            return;
        }

        // Check for breakout
        if(IsBreakoutDetected(si.bid))
        {
            m_trend_structure.regime = REGIME_BREAKOUT;
            return;
        }

        // Check for liquidity reversal setup
        if(IsNearLiquidityCluster(si.bid))
        {
            m_trend_structure.regime = REGIME_LIQUIDITY_REVERSAL;
            return;
        }

        // Standard trend classification
        if(m_trend_structure.trend_strength >= 70)
        {
            m_trend_structure.regime = REGIME_STRONG_TREND;
        }
        else if(m_trend_structure.trend_strength >= 40)
        {
            m_trend_structure.regime = REGIME_TREND_PULLBACK;
        }
        else
        {
            m_trend_structure.regime = REGIME_UNKNOWN;
        }
    }

    //--- Update liquidity levels (swing highs/lows as stop clusters)
    void UpdateLiquidityLevels()
    {
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        double current_price = si.bid;

        // Add new swing highs as sell-side liquidity (stops above)
        for(int i = 0; i < m_swing_high_count; i++)
        {
            double level_price = m_swing_highs[i];
            bool exists = false;

            for(int j = 0; j < m_sell_liq_count; j++)
            {
                if(fabs(m_sell_liquidity[j].price - level_price) < si.point * 5)
                {
                    m_sell_liquidity[j].touches++;
                    m_sell_liquidity[j].strength += 1.0;
                    m_sell_liquidity[j].last_touch = m_swing_high_times[i];
                    exists = true;
                    break;
                }
            }

            if(!exists && m_sell_liq_count < m_max_liquidity_levels)
            {
                m_sell_liquidity[m_sell_liq_count].price = level_price;
                m_sell_liquidity[m_sell_liq_count].strength = 1.0;
                m_sell_liquidity[m_sell_liq_count].touches = 1;
                m_sell_liquidity[m_sell_liq_count].last_touch = m_swing_high_times[i];
                m_sell_liquidity[m_sell_liq_count].is_buy_side = false;
                m_sell_liquidity[m_sell_liq_count].is_swept = false;
                m_sell_liquidity[m_sell_liq_count].is_valid = true;
                m_sell_liq_count++;
            }
        }

        // Add new swing lows as buy-side liquidity (stops below)
        for(int i = 0; i < m_swing_low_count; i++)
        {
            double level_price = m_swing_lows[i];
            bool exists = false;

            for(int j = 0; j < m_buy_liq_count; j++)
            {
                if(fabs(m_buy_liquidity[j].price - level_price) < si.point * 5)
                {
                    m_buy_liquidity[j].touches++;
                    m_buy_liquidity[j].strength += 1.0;
                    m_buy_liquidity[j].last_touch = m_swing_low_times[i];
                    exists = true;
                    break;
                }
            }

            if(!exists && m_buy_liq_count < m_max_liquidity_levels)
            {
                m_buy_liquidity[m_buy_liq_count].price = level_price;
                m_buy_liquidity[m_buy_liq_count].strength = 1.0;
                m_buy_liquidity[m_buy_liq_count].touches = 1;
                m_buy_liquidity[m_buy_liq_count].last_touch = m_swing_low_times[i];
                m_buy_liquidity[m_buy_liq_count].is_buy_side = true;
                m_buy_liquidity[m_buy_liq_count].is_swept = false;
                m_buy_liquidity[m_buy_liq_count].is_valid = true;
                m_buy_liq_count++;
            }
        }

        // Sort by strength
        SortLiquidityByStrength();

        // Check if price swept through liquidity
        // Check sell liquidity (above price)
        for(int i = m_sell_liq_count - 1; i >= 0; i--)
        {
            if(!m_sell_liquidity[i].is_swept && current_price > m_sell_liquidity[i].price + si.point * 5)
            {
                m_sell_liquidity[i].is_swept = true;
            }
        }

        // Check buy liquidity (below price)
        for(int i = m_buy_liq_count - 1; i >= 0; i--)
        {
            if(!m_buy_liquidity[i].is_swept && current_price < m_buy_liquidity[i].price - si.point * 5)
            {
                m_buy_liquidity[i].is_swept = true;
            }
        }
    }

    void SortLiquidityByStrength()
    {
        // Simple bubble sort for buy liquidity
        for(int i = 0; i < m_buy_liq_count - 1; i++)
        {
            for(int j = 0; j < m_buy_liq_count - i - 1; j++)
            {
                if(m_buy_liquidity[j].strength < m_buy_liquidity[j+1].strength)
                {
                    LiquidityLevel temp = m_buy_liquidity[j];
                    m_buy_liquidity[j] = m_buy_liquidity[j+1];
                    m_buy_liquidity[j+1] = temp;
                }
            }
        }

        // Sort sell liquidity
        for(int i = 0; i < m_sell_liq_count - 1; i++)
        {
            for(int j = 0; j < m_sell_liq_count - i - 1; j++)
            {
                if(m_sell_liquidity[j].strength < m_sell_liquidity[j+1].strength)
                {
                    LiquidityLevel temp = m_sell_liquidity[j];
                    m_sell_liquidity[j] = m_sell_liquidity[j+1];
                    m_sell_liquidity[j+1] = temp;
                }
            }
        }
    }

    bool IsNearLiquidityCluster(double price)
    {
        int cluster_count = 0;
        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        for(int i = 0; i < m_buy_liq_count; i++)
        {
            if(!m_buy_liquidity[i].is_swept)
            {
                double dist = fabs(price - m_buy_liquidity[i].price) / si.point;
                if(dist < 50) // Within 50 points
                    cluster_count++;
            }
        }

        for(int i = 0; i < m_sell_liq_count; i++)
        {
            if(!m_sell_liquidity[i].is_swept)
            {
                double dist = fabs(price - m_sell_liquidity[i].price) / si.point;
                if(dist < 50)
                    cluster_count++;
            }
        }

        return cluster_count >= 2;
    }

    bool IsBreakoutDetected(double price)
    {
        if(!m_has_prev_candle)
            return false;

        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        // Check if price broke recent swing high/low with volume
        if(price > m_trend_structure.last_swing_high + si.point * 20)
            return true;
        if(price < m_trend_structure.last_swing_low - si.point * 20)
            return true;

        return false;
    }

    //--- Generate Trend Pullback Signal (PHASE 04: Complete Entry Logic)
    StrategicSignal GenerateTrendPullbackSignal(double current_price, double atr)
    {
        StrategicSignal signal;
        signal.Reset();

        if(m_trend_structure.trend_direction == SIGNAL_NONE)
        {
            signal.reasoning = "REJECT: No clear trend for pullback";
            return signal;
        }

        // PHASE 04: Validate trend strength threshold
        if(m_trend_structure.trend_strength < 50)
        {
            signal.reasoning = "REJECT: Trend too weak for pullback (strength=" +
                             DoubleToString(m_trend_structure.trend_strength, 1) + " < 50)";
            return signal;
        }

        // PHASE 04: Calculate pullback depth
        double pullback_depth = 0.0;
        double expected_min_pullback = 0.0;
        double expected_max_pullback = 0.0;

        if(m_trend_structure.trend_direction == SIGNAL_BUY)
        {
            // For uptrend: check how far price pulled back from recent high
            if(m_trend_structure.last_swing_high > 0)
            {
                pullback_depth = (m_trend_structure.last_swing_high - current_price) / atr;
                expected_min_pullback = 0.3; // At least 30% of ATR
                expected_max_pullback = 1.5; // Max 150% of ATR (not too deep)
            }
        }
        else if(m_trend_structure.trend_direction == SIGNAL_SELL)
        {
            // For downtrend: check how far price pulled back from recent low
            if(m_trend_structure.last_swing_low > 0)
            {
                pullback_depth = (current_price - m_trend_structure.last_swing_low) / atr;
                expected_min_pullback = 0.3;
                expected_max_pullback = 1.5;
            }
        }

        // PHASE 04: Validate pullback depth
        if(pullback_depth < expected_min_pullback)
        {
            signal.reasoning = "REJECT: Insufficient pullback depth (" +
                             DoubleToString(pullback_depth, 2) + " ATR < " +
                             DoubleToString(expected_min_pullback, 2) + " min)";
            return signal;
        }

        if(pullback_depth > expected_max_pullback)
        {
            signal.reasoning = "REJECT: Excessive pullback - possible reversal (" +
                             DoubleToString(pullback_depth, 2) + " ATR > " +
                             DoubleToString(expected_max_pullback, 2) + " max)";
            return signal;
        }

        // PHASE 04: Check for support/resistance confluence
        bool has_confluence = false;
        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        if(m_trend_structure.trend_direction == SIGNAL_BUY)
        {
            // Buy setup: look for support near swing low
            has_confluence = IsNearBuyLiquidity(current_price, 50); // Within 50 points of liquidity
        }
        else
        {
            // Sell setup: look for resistance near swing high
            has_confluence = IsNearSellLiquidity(current_price, 50);
        }

        // PHASE 04: Require confluence for higher quality
        if(!has_confluence)
        {
            signal.reasoning = "WAIT: No liquidity confluence at pullback level";
            signal.score = 35; // Below minimum threshold
            return signal;
        }

        // PHASE 04: Entry confirmed - calculate precise levels
        signal.direction = m_trend_structure.trend_direction;
        signal.strategy_type = STRATEGY_TREND_PULLBACK;
        signal.entry_price = current_price;

        if(signal.direction == SIGNAL_BUY)
        {
            signal.stop_loss = m_trend_structure.last_swing_low - atr * 0.5;
            signal.take_profit = current_price + (current_price - signal.stop_loss) * 2.0; // 2:1 R:R
        }
        else
        {
            signal.stop_loss = m_trend_structure.last_swing_high + atr * 0.5;
            signal.take_profit = current_price - (signal.stop_loss - current_price) * 2.0;
        }

        // PHASE 04: Calculate quality score
        int base_score = (int)m_trend_structure.trend_strength;
        int confluence_bonus = has_confluence ? 15 : 0;
        int depth_bonus = (int)((1.0 - MathAbs(pullback_depth - 0.618)) * 10); // Optimal at 0.618 Fib

        signal.score = base_score + confluence_bonus + depth_bonus;
        signal.score = MathMin(signal.score, 100); // Cap at 100

        signal.trend = m_trend_structure;
        signal.signal_time = TimeCurrent();
        signal.reasoning = "ENTRY: Trend Pullback | Dir=" + EnumToString(m_trend_structure.trend_direction) +
                          " | Strength=" + DoubleToString(m_trend_structure.trend_strength, 1) +
                          " | Pullback=" + DoubleToString(pullback_depth, 2) + " ATR" +
                          " | Confluence=" + (has_confluence ? "YES" : "NO") +
                          " | Score=" + IntegerToString(signal.score);

        signal.is_valid = (signal.score >= SIGNAL_MIN_SCORE);

        return signal;
    }

    //--- Generate Liquidity Reversal Signal (PHASE 04: Complete Entry Logic)
    StrategicSignal GenerateLiquidityReversalSignal(double current_price, double atr)
    {
        StrategicSignal signal;
        signal.Reset();

        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        // PHASE 04: Find nearest unswept liquidity with strength validation
        LiquidityLevel target_liq;
        target_liq.Reset();
        double best_distance = DBL_MAX;
        bool found_valid_target = false;

        // Check buy-side liquidity (below price - for reversal up)
        for(int i = 0; i < m_buy_liq_count; i++)
        {
            if(!m_buy_liquidity[i].is_swept && m_buy_liquidity[i].strength >= 1.5)
            {
                double dist_points = fabs(current_price - m_buy_liquidity[i].price) / si.point;
                double dist_atr = fabs(current_price - m_buy_liquidity[i].price) / atr;

                // Within 100 points AND within 1.5 ATR
                if(dist_points < 100 && dist_atr < 1.5 && dist_points < best_distance)
                {
                    target_liq = m_buy_liquidity[i];
                    signal.direction = SIGNAL_BUY;
                    best_distance = dist_points;
                    found_valid_target = true;
                }
            }
        }

        // Check sell-side liquidity (above price - for reversal down)
        for(int i = 0; i < m_sell_liq_count; i++)
        {
            if(!m_sell_liquidity[i].is_swept && m_sell_liquidity[i].strength >= 1.5)
            {
                double dist_points = fabs(current_price - m_sell_liquidity[i].price) / si.point;
                double dist_atr = fabs(current_price - m_sell_liquidity[i].price) / atr;

                if(dist_points < 100 && dist_atr < 1.5 && dist_points < best_distance)
                {
                    target_liq = m_sell_liquidity[i];
                    signal.direction = SIGNAL_SELL;
                    best_distance = dist_points;
                    found_valid_target = true;
                }
            }
        }

        if(!found_valid_target || !target_liq.is_valid)
        {
            signal.reasoning = "REJECT: No nearby strong liquidity for reversal";
            return signal;
        }

        // PHASE 04: Check if price has swept the liquidity (must be past it)
        bool liquidity_swept = false;
        if(signal.direction == SIGNAL_BUY)
        {
            // For BUY reversal: price must have dropped below/to the liquidity level
            liquidity_swept = (current_price <= target_liq.price + si.point * 10);
        }
        else
        {
            // For SELL reversal: price must have risen above/to the liquidity level
            liquidity_swept = (current_price >= target_liq.price - si.point * 10);
        }

        if(!liquidity_swept)
        {
            signal.reasoning = "WAIT: Liquidity not yet swept (price=" +
                             DoubleToString(current_price, si.digits) +
                             " target=" + DoubleToString(target_liq.price, si.digits) + ")";
            return signal;
        }

        // PHASE 04: Check for reversal confirmation (price starting to move away from liquidity)
        CandleData last_candle;
        bool has_reversal_candle = false;

        if(g_market_data.GetM5Candle(1, last_candle)) // Last completed candle
        {
            if(signal.direction == SIGNAL_BUY)
            {
                // For BUY: last candle should close above its open (bullish)
                has_reversal_candle = (last_candle.close > last_candle.open);
            }
            else
            {
                // For SELL: last candle should close below its open (bearish)
                has_reversal_candle = (last_candle.close < last_candle.open);
            }
        }

        if(!has_reversal_candle)
        {
            signal.reasoning = "WAIT: No reversal candle confirmation yet";
            return signal;
        }

        // PHASE 04: Entry confirmed
        signal.strategy_type = STRATEGY_LIQUIDITY_REV;
        signal.entry_price = current_price;

        if(signal.direction == SIGNAL_BUY)
        {
            signal.stop_loss = target_liq.price - atr * 1.0;
            signal.take_profit = current_price + (current_price - signal.stop_loss) * 1.5; // 1.5:1 R:R
        }
        else
        {
            signal.stop_loss = target_liq.price + atr * 1.0;
            signal.take_profit = current_price - (signal.stop_loss - current_price) * 1.5;
        }

        // PHASE 04: Calculate quality score
        int base_score = 50;
        int strength_bonus = (int)(target_liq.strength * 5);
        int touches_bonus = MathMin(target_liq.touches * 3, 15);
        int confirmation_bonus = has_reversal_candle ? 10 : 0;

        signal.score = base_score + strength_bonus + touches_bonus + confirmation_bonus;
        signal.score = MathMin(signal.score, 95);

        signal.target_liquidity = target_liq;
        signal.trend = m_trend_structure;
        signal.signal_time = TimeCurrent();
        signal.reasoning = "ENTRY: Liquidity Reversal | Target=" + DoubleToString(target_liq.price, si.digits) +
                          " | Touches=" + IntegerToString(target_liq.touches) +
                          " | Strength=" + DoubleToString(target_liq.strength, 1) +
                          " | Dir=" + EnumToString(signal.direction) +
                          " | Score=" + IntegerToString(signal.score);
        signal.is_valid = (signal.score >= SIGNAL_MIN_SCORE);

        return signal;
    }

    //--- Generate Breakout Retest Signal (PHASE 04: Complete Entry Logic)
    StrategicSignal GenerateBreakoutRetestSignal(double current_price, double atr)
    {
        StrategicSignal signal;
        signal.Reset();

        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        // PHASE 04: Validate swing levels exist
        if(m_trend_structure.last_swing_high <= 0 || m_trend_structure.last_swing_low <= 0)
        {
            signal.reasoning = "REJECT: No valid swing levels for breakout detection";
            return signal;
        }

        // Determine breakout direction with stricter criteria
        bool bullish_breakout = false;
        bool bearish_breakout = false;
        double breakout_distance = 0;

        // PHASE 04: Require clear breakout (at least 20 points beyond swing)
        if(current_price > m_trend_structure.last_swing_high)
        {
            breakout_distance = (current_price - m_trend_structure.last_swing_high) / si.point;
            if(breakout_distance >= 20)
                bullish_breakout = true;
        }

        if(current_price < m_trend_structure.last_swing_low)
        {
            breakout_distance = (m_trend_structure.last_swing_low - current_price) / si.point;
            if(breakout_distance >= 20)
                bearish_breakout = true;
        }

        if(!bullish_breakout && !bearish_breakout)
        {
            signal.reasoning = "REJECT: No clear breakout detected (need 20+ points beyond swing)";
            return signal;
        }

        // PHASE 04: Identify broken level and validate retest distance
        double broken_level = bullish_breakout ? m_trend_structure.last_swing_high : m_trend_structure.last_swing_low;
        double dist_to_level_points = fabs(current_price - broken_level) / si.point;
        double dist_to_level_atr = fabs(current_price - broken_level) / atr;

        // PHASE 04: Validate retest window (not too far, not too close)
        double min_retest_dist = atr * 0.3; // At least 30% ATR away
        double max_retest_dist = atr * 1.2; // Max 120% ATR away

        if(dist_to_level_atr < 0.3)
        {
            signal.reasoning = "REJECT: Too close to broken level - still breaking out (" +
                             DoubleToString(dist_to_level_atr, 2) + " ATR)";
            return signal;
        }

        if(dist_to_level_atr > 1.2)
        {
            signal.reasoning = "REJECT: Too far from broken level - retest window passed (" +
                             DoubleToString(dist_to_level_atr, 2) + " ATR > 1.2)";
            return signal;
        }

        // PHASE 04: Check for retest confirmation candle
        CandleData retest_candle;
        bool has_retest_confirmation = false;

        if(g_market_data.GetM5Candle(1, retest_candle))
        {
            if(bullish_breakout)
            {
                // For bullish breakout retest: last candle should bounce off broken level
                // Low touches/goes below level, but closes back above
                bool touched_level = (retest_candle.low <= broken_level + si.point * 10);
                bool closed_above = (retest_candle.close > broken_level);
                has_retest_confirmation = touched_level && closed_above;
            }
            else
            {
                // For bearish breakout retest: last candle should reject from broken level
                // High touches/goes above level, but closes back below
                bool touched_level = (retest_candle.high >= broken_level - si.point * 10);
                bool closed_below = (retest_candle.close < broken_level);
                has_retest_confirmation = touched_level && closed_below;
            }
        }

        if(!has_retest_confirmation)
        {
            signal.reasoning = "WAIT: No retest confirmation candle yet (need bounce/rejection)";
            return signal;
        }

        // PHASE 04: Validate volume spike on breakout (using tick count as proxy)
        // Note: MQL5 volume in ticks for Forex
        bool has_volume_confirmation = false;
        if(g_market_data.GetM5Candle(1, retest_candle))
        {
            CandleData prev_candle;
            if(g_market_data.GetM5Candle(2, prev_candle))
            {
                // Volume should be higher than previous candle
                has_volume_confirmation = (retest_candle.tick_volume > prev_candle.tick_volume);
            }
        }

        // PHASE 04: Entry confirmed
        signal.direction = bullish_breakout ? SIGNAL_BUY : SIGNAL_SELL;
        signal.strategy_type = STRATEGY_BREAKOUT_RETEST;
        signal.entry_price = current_price;

        if(signal.direction == SIGNAL_BUY)
        {
            signal.stop_loss = broken_level - atr * 0.5;
            signal.take_profit = current_price + (current_price - signal.stop_loss) * 2.0; // 2:1 R:R
        }
        else
        {
            signal.stop_loss = broken_level + atr * 0.5;
            signal.take_profit = current_price - (signal.stop_loss - current_price) * 2.0;
        }

        // PHASE 04: Calculate quality score
        int base_score = 60;
        int retest_quality = (int)((1.0 - dist_to_level_atr) * 15); // Closer = better
        int confirmation_bonus = has_retest_confirmation ? 15 : 0;
        int volume_bonus = has_volume_confirmation ? 10 : 0;

        signal.score = base_score + retest_quality + confirmation_bonus + volume_bonus;
        signal.score = MathMin(signal.score, 95);

        signal.trend = m_trend_structure;
        signal.signal_time = TimeCurrent();
        signal.reasoning = "ENTRY: Breakout Retest | Level=" + DoubleToString(broken_level, si.digits) +
                          " | Dir=" + EnumToString(signal.direction) +
                          " | Dist=" + DoubleToString(dist_to_level_atr, 2) + " ATR" +
                          " | Confirm=" + (has_retest_confirmation ? "YES" : "NO") +
                          " | Volume=" + (has_volume_confirmation ? "YES" : "NO") +
                          " | Score=" + IntegerToString(signal.score);
        signal.is_valid = (signal.score >= SIGNAL_MIN_SCORE);

        return signal;
    }
};

//--- Global instance declaration
extern CStrategicEngine g_strategic_engine;

#endif // CALVERT_STRATEGIC_ENGINE_MQH