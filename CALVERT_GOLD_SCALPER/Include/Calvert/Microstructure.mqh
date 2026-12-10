//+------------------------------------------------------------------+
//|                                           Microstructure.mqh     |
//|                        CALVERT GOLD SCALPER                      |
//|                    Market Microstructure Module                  |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_MICROSTRUCTURE_MQH
#define CALVERT_MICROSTRUCTURE_MQH

#include "Config.mqh"
#include "TickVelocity.mqh"
#include "TickMomentum.mqh"

//--- Spread Analysis
struct SpreadAnalysis
{
    double          current_spread;       // Current spread (points)
    double          avg_spread;           // Average spread (points)
    double          spread_ratio;         // Current / Average
    double          spread_velocity;      // Spread change per second
    double          spread_volatility;    // Spread volatility (std dev)
    int             spread_percentile;    // Current spread percentile (0-100)
    bool            is_wide;              // Spread wider than threshold
    bool            is_narrow;            // Spread narrower than normal
    bool            is_expanding;         // Spread expanding rapidly
    bool            is_contracting;       // Spread contracting
    datetime        last_update;
    bool            is_valid;

    void Reset()
    {
        current_spread     = 0.0;
        avg_spread         = 0.0;
        spread_ratio       = 1.0;
        spread_velocity    = 0.0;
        spread_volatility  = 0.0;
        spread_percentile  = 50;
        is_wide            = false;
        is_narrow          = false;
        is_expanding       = false;
        is_contracting     = false;
        last_update        = 0;
        is_valid           = false;
    }
};

//--- Bid/Ask Dynamics
struct BidAskDynamics
{
    double          bid_ask_imbalance;    // (BidVol - AskVol) / (BidVol + AskVol) - not directly available in MQL5
    double          bid_pressure;         // Bid side pressure
    double          ask_pressure;         // Ask side pressure
    double          mid_price;            // (Bid + Ask) / 2
    double          mid_price_velocity;   // Mid price change per second
    double          effective_spread;     // 2 * |TradePrice - MidPrice|
    double          quoted_spread;        // Ask - Bid
    double          realized_spread;      // Realized spread after trade
    int             trade_direction;      // Last trade direction (1=buy, -1=sell, 0=none)
    datetime        last_trade_time;
    bool            is_valid;

    void Reset()
    {
        bid_ask_imbalance   = 0.0;
        bid_pressure        = 0.0;
        ask_pressure        = 0.0;
        mid_price           = 0.0;
        mid_price_velocity  = 0.0;
        effective_spread    = 0.0;
        quoted_spread       = 0.0;
        realized_spread     = 0.0;
        trade_direction     = 0;
        last_trade_time     = 0;
        is_valid            = false;
    }
};

//--- Microstructure Reversal Signal
struct MicroReversalSignal
{
    bool            signal_detected;
    ENUM_SIGNAL_DIRECTION direction;
    double          strength;             // 0-100
    string          pattern_name;         // Pattern that triggered signal
    int             confirmation_ticks;   // Ticks since signal
    datetime        signal_time;
    double          entry_price_hint;     // Suggested entry
    double          stop_loss_hint;       // Suggested SL
    bool            is_valid;

    void Reset()
    {
        signal_detected     = false;
        direction           = SIGNAL_NONE;
        strength            = 0.0;
        pattern_name        = "";
        confirmation_ticks  = 0;
        signal_time         = 0;
        entry_price_hint    = 0.0;
        stop_loss_hint      = 0.0;
        is_valid            = false;
    }
};

//--- Microstructure Engine Class
class CMicrostructureEngine
{
private:
    // Pointers (MQL5 doesn't support reference members)
    CTickVelocityEngine *m_velocity_engine;
    CTickMomentumEngine *m_momentum_engine;

    // Analysis cache
    SpreadAnalysis          m_spread_analysis;
    BidAskDynamics          m_bid_ask_dynamics;
    MicroReversalSignal     m_reversal_signal;

    // Spread history for volatility/percentile
    double          m_spread_history[];
    int             m_spread_history_size;
    int             m_spread_history_count;
    int             m_spread_history_head;

    // Mid price history for velocity
    double          m_mid_price_history[];
    int             m_mid_price_count;
    int             m_mid_price_head;

    // Previous spread for velocity calculation
    double          m_prev_spread;
    datetime        m_prev_spread_time;

    // Tick-by-tick tracking for reversals
    int             m_consecutive_up_ticks;
    int             m_consecutive_down_ticks;
    double          m_last_bid;
    double          m_last_ask;
    double          m_last_mid;

    // Thresholds
    double          m_wide_spread_multiplier;
    double          m_narrow_spread_multiplier;
    double          m_spread_expansion_threshold;
    int             m_reversal_tick_threshold;

public:
    CMicrostructureEngine()
    {
        m_velocity_engine = NULL;
        m_momentum_engine = NULL;
        m_spread_history_size = 1000;
        m_spread_history_count = 0;
        m_spread_history_head = 0;
        ArrayResize(m_spread_history, m_spread_history_size);

        m_mid_price_count = 0;
        m_mid_price_head = 0;
        ArrayResize(m_mid_price_history, 500);

        m_prev_spread = 0.0;
        m_prev_spread_time = 0;
        m_consecutive_up_ticks = 0;
        m_consecutive_down_ticks = 0;
        m_last_bid = 0.0;
        m_last_ask = 0.0;
        m_last_mid = 0.0;

        m_wide_spread_multiplier = MAX_SPREAD_MULTIPLIER; // From Config (3.0)
        m_narrow_spread_multiplier = 0.5;
        m_spread_expansion_threshold = 2.0; // 2x average spread per second
        m_reversal_tick_threshold = MICRO_REVERSAL_TICKS; // From Config (10)

        m_spread_analysis.Reset();
        m_bid_ask_dynamics.Reset();
        m_reversal_signal.Reset();
    }

    //--- Initialize with engine pointers
    void Init(CTickVelocityEngine *vel_engine, CTickMomentumEngine *mom_engine)
    {
        m_velocity_engine = vel_engine;
        m_momentum_engine = mom_engine;
    }

    ~CMicrostructureEngine()
    {
        ArrayFree(m_spread_history);
        ArrayFree(m_mid_price_history);
    }

    //--- Update microstructure analysis on each tick
    void OnTick(const TickData &tick)
    {
        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        // Update bid/ask dynamics
        UpdateBidAskDynamics(tick, si);

        // Update spread analysis
        UpdateSpreadAnalysis(tick, si);

        // Check for reversal patterns
        CheckReversalPatterns(tick, si);

        m_last_bid = tick.bid;
        m_last_ask = tick.ask;
        m_last_mid = (tick.bid + tick.ask) / 2.0;
    }

    //--- Get current spread analysis
    SpreadAnalysis GetSpreadAnalysis() const { return m_spread_analysis; }

    //--- Get bid/ask dynamics
    BidAskDynamics GetBidAskDynamics() const { return m_bid_ask_dynamics; }

    //--- Get reversal signal
    MicroReversalSignal GetReversalSignal() const { return m_reversal_signal; }

    //--- Check if spread is normal for trading
    bool IsSpreadNormal() const
    {
        return m_spread_analysis.is_valid && !m_spread_analysis.is_wide && !m_spread_analysis.is_expanding;
    }

    //--- Get spread quality score (0-100, higher = better for scalping)
    int GetSpreadQualityScore() const
    {
        if(!m_spread_analysis.is_valid)
            return 0;

        int score = 100;

        // Penalize wide spread
        if(m_spread_analysis.is_wide)
            score -= 40;

        // Penalize expanding spread
        if(m_spread_analysis.is_expanding)
            score -= 30;

        // Bonus for narrow spread
        if(m_spread_analysis.is_narrow)
            score += 10;

        // Bonus for contracting spread
        if(m_spread_analysis.is_contracting)
            score += 5;

        // Adjust by spread ratio
        if(m_spread_analysis.spread_ratio > 1.5)
            score -= (int)((m_spread_analysis.spread_ratio - 1.5) * 20);

        return MathMax(0, MathMin(100, score));
    }

    //--- Check if microstructure supports direction
    bool SupportsDirection(ENUM_SIGNAL_DIRECTION direction)
    {
        if(!m_bid_ask_dynamics.is_valid)
            return true; // Neutral if no data

        // Check bid/ask pressure alignment
        if(direction == SIGNAL_BUY)
            return m_bid_ask_dynamics.bid_pressure > m_bid_ask_dynamics.ask_pressure;
        else if(direction == SIGNAL_SELL)
            return m_bid_ask_dynamics.ask_pressure > m_bid_ask_dynamics.bid_pressure;

        return true;
    }

    //--- Configure thresholds
    void SetThresholds(double wide_mult, double narrow_mult, double expansion_thresh, int reversal_ticks)
    {
        m_wide_spread_multiplier = wide_mult;
        m_narrow_spread_multiplier = narrow_mult;
        m_spread_expansion_threshold = expansion_thresh;
        m_reversal_tick_threshold = reversal_ticks;
    }

    //--- Reset engine
    void Reset()
    {
        m_spread_analysis.Reset();
        m_bid_ask_dynamics.Reset();
        m_reversal_signal.Reset();
        m_spread_history_count = 0;
        m_spread_history_head = 0;
        m_mid_price_count = 0;
        m_mid_price_head = 0;
        m_prev_spread = 0.0;
        m_prev_spread_time = 0;
        m_consecutive_up_ticks = 0;
        m_consecutive_down_ticks = 0;
        m_last_bid = 0.0;
        m_last_ask = 0.0;
        m_last_mid = 0.0;
    }

private:
    //--- Update bid/ask dynamics
    void UpdateBidAskDynamics(const TickData &tick, const SymbolInfoCache &si)
    {
        m_bid_ask_dynamics.mid_price = (tick.bid + tick.ask) / 2.0;
        m_bid_ask_dynamics.quoted_spread = (tick.ask - tick.bid) / si.point;

        // Mid price velocity
        if(m_mid_price_count > 0)
        {
            double prev_mid = m_mid_price_history[(m_mid_price_head - 1 + 500) % 500];
            m_bid_ask_dynamics.mid_price_velocity = (m_bid_ask_dynamics.mid_price - prev_mid) / si.point; // points per tick
        }

        // Store mid price
        m_mid_price_history[m_mid_price_head] = m_bid_ask_dynamics.mid_price;
        m_mid_price_head = (m_mid_price_head + 1) % 500;
        if(m_mid_price_count < 500)
            m_mid_price_count++;

        // Pressure estimation based on tick direction
        // Since we don't have volume breakdown, use price movement as proxy
        if(m_last_mid > 0)
        {
            if(tick.bid > m_last_bid && tick.ask > m_last_ask)
            {
                // Both bid and ask moved up - buying pressure
                m_bid_ask_dynamics.bid_pressure = MathMin(1.0, m_bid_ask_dynamics.bid_pressure + 0.1);
                m_bid_ask_dynamics.ask_pressure = MathMax(0.0, m_bid_ask_dynamics.ask_pressure - 0.05);
                m_bid_ask_dynamics.trade_direction = 1;
            }
            else if(tick.bid < m_last_bid && tick.ask < m_last_ask)
            {
                // Both moved down - selling pressure
                m_bid_ask_dynamics.ask_pressure = MathMin(1.0, m_bid_ask_dynamics.ask_pressure + 0.1);
                m_bid_ask_dynamics.bid_pressure = MathMax(0.0, m_bid_ask_dynamics.bid_pressure - 0.05);
                m_bid_ask_dynamics.trade_direction = -1;
            }
            else
            {
                // Mixed or unchanged - decay pressures
                m_bid_ask_dynamics.bid_pressure *= 0.95;
                m_bid_ask_dynamics.ask_pressure *= 0.95;
                m_bid_ask_dynamics.trade_direction = 0;
            }
        }

        m_bid_ask_dynamics.last_trade_time = tick.time;
        m_bid_ask_dynamics.is_valid = true;
    }

    //--- Update spread analysis
    void UpdateSpreadAnalysis(const TickData &tick, const SymbolInfoCache &si)
    {
        double current_spread_points = (tick.ask - tick.bid) / si.point;
        double avg_spread = g_market_data.GetAverageSpread();

        m_spread_analysis.current_spread = current_spread_points;
        m_spread_analysis.avg_spread = avg_spread;
        m_spread_analysis.spread_ratio = (avg_spread > 0) ? current_spread_points / avg_spread : 1.0;

        // Spread velocity (change per second)
        if(m_prev_spread > 0 && m_prev_spread_time > 0)
        {
            int time_diff = (int)(tick.time - m_prev_spread_time);
            if(time_diff > 0)
            {
                m_spread_analysis.spread_velocity = (current_spread_points - m_prev_spread) / time_diff;
            }
        }

        m_prev_spread = current_spread_points;
        m_prev_spread_time = tick.time;

        // Store spread for volatility/percentile
        m_spread_history[m_spread_history_head] = current_spread_points;
        m_spread_history_head = (m_spread_history_head + 1) % m_spread_history_size;
        if(m_spread_history_count < m_spread_history_size)
            m_spread_history_count++;

        // Calculate spread volatility (std dev)
        if(m_spread_history_count > 10)
        {
            m_spread_analysis.spread_volatility = CalculateSpreadVolatility();
        }

        // Calculate percentile
        m_spread_analysis.spread_percentile = CalculateSpreadPercentile(current_spread_points);

        // Flags
        m_spread_analysis.is_wide = m_spread_analysis.spread_ratio > m_wide_spread_multiplier;
        m_spread_analysis.is_narrow = m_spread_analysis.spread_ratio < m_narrow_spread_multiplier;
        m_spread_analysis.is_expanding = m_spread_analysis.spread_velocity > m_spread_expansion_threshold;
        m_spread_analysis.is_contracting = m_spread_analysis.spread_velocity < -m_spread_expansion_threshold;

        m_spread_analysis.last_update = tick.time;
        m_spread_analysis.is_valid = true;
    }

    //--- Check for microstructure reversal patterns
    void CheckReversalPatterns(const TickData &tick, const SymbolInfoCache &si)
    {
        m_reversal_signal.Reset();

        if(m_consecutive_up_ticks == 0 && m_consecutive_down_ticks == 0)
        {
            // Initialize
            if(tick.bid > m_last_bid)
                m_consecutive_up_ticks = 1;
            else if(tick.bid < m_last_bid)
                m_consecutive_down_ticks = 1;
            return;
        }

        // Track consecutive same-direction ticks
        if(tick.bid > m_last_bid && tick.ask > m_last_ask)
        {
            m_consecutive_up_ticks++;
            m_consecutive_down_ticks = 0;
        }
        else if(tick.bid < m_last_bid && tick.ask < m_last_ask)
        {
            m_consecutive_down_ticks++;
            m_consecutive_up_ticks = 0;
        }
        else
        {
            // Reset on mixed/flat
            m_consecutive_up_ticks = 0;
            m_consecutive_down_ticks = 0;
        }

        // Check for reversal after extended run - only if engines are initialized
        if(m_velocity_engine == NULL || m_momentum_engine == NULL)
            return;

        VelocityData vd = m_velocity_engine.GetCurrentVelocity();
        MomentumData md = m_momentum_engine.GetCurrentMomentum();

        // Pattern 1: Exhaustion Reversal (extended run + momentum decay + spread contraction)
        if(m_consecutive_up_ticks >= m_reversal_tick_threshold)
        {
            if(md.is_decelerating && m_spread_analysis.is_contracting)
            {
                m_reversal_signal.signal_detected = true;
                m_reversal_signal.direction = SIGNAL_SELL;
                m_reversal_signal.pattern_name = "Exhaustion Reversal (Long Run Up)";
                m_reversal_signal.strength = CalculateReversalStrength(md, m_spread_analysis);
                m_reversal_signal.signal_time = tick.time;
                m_reversal_signal.entry_price_hint = tick.bid;
                m_reversal_signal.stop_loss_hint = tick.ask + (m_reversal_tick_threshold * si.point);
                m_reversal_signal.is_valid = true;
                m_reversal_signal.confirmation_ticks = 0;
                return;
            }
        }

        if(m_consecutive_down_ticks >= m_reversal_tick_threshold)
        {
            if(md.is_decelerating && m_spread_analysis.is_contracting)
            {
                m_reversal_signal.signal_detected = true;
                m_reversal_signal.direction = SIGNAL_BUY;
                m_reversal_signal.pattern_name = "Exhaustion Reversal (Long Run Down)";
                m_reversal_signal.strength = CalculateReversalStrength(md, m_spread_analysis);
                m_reversal_signal.signal_time = tick.time;
                m_reversal_signal.entry_price_hint = tick.ask;
                m_reversal_signal.stop_loss_hint = tick.bid - (m_reversal_tick_threshold * si.point);
                m_reversal_signal.is_valid = true;
                m_reversal_signal.confirmation_ticks = 0;
                return;
            }
        }

        // Pattern 2: Spread Squeeze Reversal (spread narrows then expands with momentum)
        if(m_spread_analysis.is_narrow && m_spread_analysis.is_expanding)
        {
            if(md.direction != SIGNAL_NONE && md.is_accelerating)
            {
                m_reversal_signal.signal_detected = true;
                m_reversal_signal.direction = md.direction;
                m_reversal_signal.pattern_name = "Spread Squeeze Breakout";
                m_reversal_signal.strength = CalculateReversalStrength(md, m_spread_analysis) * 1.2;
                m_reversal_signal.signal_time = tick.time;
                m_reversal_signal.entry_price_hint = (md.direction == SIGNAL_BUY) ? tick.ask : tick.bid;
                double sl_dist = m_reversal_tick_threshold * si.point * 1.5;
                m_reversal_signal.stop_loss_hint = (md.direction == SIGNAL_BUY) ?
                    tick.bid - sl_dist : tick.ask + sl_dist;
                m_reversal_signal.is_valid = true;
                m_reversal_signal.confirmation_ticks = 0;
                return;
            }
        }

        // Pattern 3: Bid/Ask Imbalance Reversal
        double pressure_diff = m_bid_ask_dynamics.bid_pressure - m_bid_ask_dynamics.ask_pressure;
        if(fabs(pressure_diff) > 0.6) // Strong imbalance
        {
            if(pressure_diff > 0 && md.direction == SIGNAL_SELL && md.is_decelerating)
            {
                // Bid pressure building but momentum selling - potential bullish reversal
                m_reversal_signal.signal_detected = true;
                m_reversal_signal.direction = SIGNAL_BUY;
                m_reversal_signal.pattern_name = "Bid Pressure Reversal";
                m_reversal_signal.strength = fabs(pressure_diff) * 50;
                m_reversal_signal.signal_time = tick.time;
                m_reversal_signal.entry_price_hint = tick.ask;
                m_reversal_signal.stop_loss_hint = tick.bid - (m_reversal_tick_threshold * si.point);
                m_reversal_signal.is_valid = true;
                m_reversal_signal.confirmation_ticks = 0;
            }
            else if(pressure_diff < 0 && md.direction == SIGNAL_BUY && md.is_decelerating)
            {
                // Ask pressure building but momentum buying - potential bearish reversal
                m_reversal_signal.signal_detected = true;
                m_reversal_signal.direction = SIGNAL_SELL;
                m_reversal_signal.pattern_name = "Ask Pressure Reversal";
                m_reversal_signal.strength = fabs(pressure_diff) * 50;
                m_reversal_signal.signal_time = tick.time;
                m_reversal_signal.entry_price_hint = tick.bid;
                m_reversal_signal.stop_loss_hint = tick.ask + (m_reversal_tick_threshold * si.point);
                m_reversal_signal.is_valid = true;
                m_reversal_signal.confirmation_ticks = 0;
            }
        }
    }

    //--- Calculate spread volatility
    double CalculateSpreadVolatility() const
    {
        if(m_spread_history_count < 2)
            return 0.0;

        int count = MathMin(m_spread_history_count, 100);
        double sum = 0.0;
        double sum_sq = 0.0;

        for(int i = 0; i < count; i++)
        {
            int idx = (m_spread_history_head - 1 - i + m_spread_history_size) % m_spread_history_size;
            double val = m_spread_history[idx];
            sum += val;
            sum_sq += val * val;
        }

        double mean = sum / count;
        double variance = (sum_sq / count) - (mean * mean);
        return MathMax(0.0, sqrt(variance));
    }

    //--- Calculate spread percentile
    int CalculateSpreadPercentile(double current_spread) const
    {
        if(m_spread_history_count < 10)
            return 50;

        int count = MathMin(m_spread_history_count, 200);
        int below = 0;

        for(int i = 0; i < count; i++)
        {
            int idx = (m_spread_history_head - 1 - i + m_spread_history_size) % m_spread_history_size;
            if(m_spread_history[idx] < current_spread)
                below++;
        }

        return (int)((double)below / count * 100);
    }

    //--- Calculate reversal signal strength
    double CalculateReversalStrength(const MomentumData &md, const SpreadAnalysis &sa) const
    {
        double strength = 50.0; // Base

        // Momentum decay contribution
        if(md.is_decelerating)
        {
            double decay_factor = 1.0 - (fabs(md.momentum_1s) / MathMax(0.001, fabs(md.momentum_5s)));
            strength += decay_factor * 30;
        }

        // Spread behavior contribution
        if(sa.is_contracting)
            strength += 15;
        if(sa.is_narrow)
            strength += 10;

        // Velocity ratio contribution - only if engine available
        if(m_velocity_engine != NULL)
        {
            double vel_ratio = m_velocity_engine.GetVelocityRatio();
            if(vel_ratio < 0.5)
                strength += (0.5 - vel_ratio) * 40;
        }

        return MathMin(100.0, MathMax(0.0, strength));
    }
};

//--- Global instance declarations (defined in main EA)
class CTickVelocityEngine;
class CTickMomentumEngine;
class CMicrostructureEngine;
extern CTickVelocityEngine g_tick_velocity;
extern CTickMomentumEngine g_tick_momentum;
extern CMicrostructureEngine g_microstructure;

#endif // CALVERT_MICROSTRUCTURE_MQH