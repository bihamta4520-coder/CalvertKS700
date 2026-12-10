//+------------------------------------------------------------------+
//|                                             TickMomentum.mqh     |
//|                        CALVERT GOLD SCALPER                      |
//|                    Tick Momentum Analysis Module                 |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_TICK_MOMENTUM_MQH
#define CALVERT_TICK_MOMENTUM_MQH

#include "Config.mqh"
#include "TickVelocity.mqh"

//--- Momentum Data Structure
struct MomentumData
{
    double          momentum_1s;        // Price momentum (1s)
    double          momentum_3s;        // Price momentum (3s)
    double          momentum_5s;        // Price momentum (5s)
    double          momentum_normalized;// Normalized momentum (-1 to 1)
    double          decay_rate;         // Momentum decay rate
    double          persistence;        // How long momentum has persisted (seconds)
    ENUM_SIGNAL_DIRECTION direction;  // Current momentum direction
    bool            is_accelerating;    // Momentum increasing
    bool            is_decelerating;    // Momentum decreasing
    bool            is_reversing;       // Signs of reversal
    bool            is_exhausted;       // Momentum exhausted (decay threshold)
    datetime        last_update;
    bool            is_valid;

    void Reset()
    {
        momentum_1s        = 0.0;
        momentum_3s        = 0.0;
        momentum_5s        = 0.0;
        momentum_normalized = 0.0;
        decay_rate         = 0.0;
        persistence        = 0.0;
        direction          = SIGNAL_NONE;
        is_accelerating    = false;
        is_decelerating    = false;
        is_reversing       = false;
        is_exhausted       = false;
        last_update        = 0;
        is_valid           = false;
    }
};

//--- Momentum State
enum ENUM_MOMENTUM_STATE
{
    MOMENTUM_NONE      = 0,
    MOMENTUM_BUILDING  = 1,  // Momentum starting to build
    MOMENTUM_STRONG    = 2,  // Strong sustained momentum
    MOMENTUM_PEAK      = 3,  // Momentum at peak
    MOMENTUM_DECAYING  = 4,  // Momentum decaying
    MOMENTUM_EXHAUSTED = 5,  // Momentum exhausted
    MOMENTUM_REVERSING = 6   // Reversal detected
};

//--- Tick Momentum Engine Class
class CTickMomentumEngine
{
private:
    // Pointer to velocity engine (MQL5 doesn't support reference members)
    CTickVelocityEngine *m_velocity_engine;

    // Momentum cache
    MomentumData    m_current_momentum;
    MomentumData    m_momentum_history[];
    int             m_history_size;
    int             m_history_count;
    int             m_history_head;

    // Previous momentum for decay calculation
    double          m_prev_momentum_1s;
    double          m_prev_momentum_3s;
    double          m_prev_momentum_5s;
    datetime        m_momentum_start_time;
    ENUM_SIGNAL_DIRECTION m_prev_direction;

    // Thresholds
    double          m_momentum_threshold;     // Minimum momentum to be considered valid
    double          m_decay_threshold;        // Decay threshold for exhaustion
    double          m_reversal_threshold;     // Threshold for reversal detection
    int             m_min_persistence_sec;    // Minimum persistence for strong momentum

public:
    CTickMomentumEngine()
    {
        m_velocity_engine = NULL;
        m_history_size = 500;
        m_history_count = 0;
        m_history_head = 0;
        ArrayResize(m_momentum_history, m_history_size);
        m_prev_momentum_1s = 0.0;
        m_prev_momentum_3s = 0.0;
        m_prev_momentum_5s = 0.0;
        m_momentum_start_time = 0;
        m_prev_direction = SIGNAL_NONE;
        m_momentum_threshold = 0.1;      // Minimum points per second
        m_decay_threshold = MOMENTUM_DECAY_THRESHOLD; // From Config (0.3)
        m_reversal_threshold = 0.5;      // Velocity divergence for reversal
        m_min_persistence_sec = 3;
        m_current_momentum.Reset();
    }

    //--- Initialize with velocity engine pointer
    void Init(CTickVelocityEngine *velocity_engine)
    {
        m_velocity_engine = velocity_engine;
    }

    ~CTickMomentumEngine()
    {
        ArrayFree(m_momentum_history);
    }

    //--- Update momentum from current velocity
    MomentumData UpdateMomentum()
    {
        MomentumData md;
        md.Reset();

        if(m_velocity_engine == NULL)
        {
            md.is_valid = false;
            return md;
        }

        VelocityData vd = m_velocity_engine.GetCurrentVelocity();

        if(!vd.is_valid)
        {
            md.is_valid = false;
            return md;
        }

        // Get bid/ask velocities (average for overall momentum)
        double bid_vel_1s = vd.bid_velocity_1s;
        double ask_vel_1s = vd.ask_velocity_1s;
        double bid_vel_3s = vd.bid_velocity_3s;
        double ask_vel_3s = vd.ask_velocity_3s;
        double bid_vel_5s = vd.bid_velocity_5s;
        double ask_vel_5s = vd.ask_velocity_5s;

        // Overall momentum = average of bid and ask velocity
        md.momentum_1s = (bid_vel_1s + ask_vel_1s) / 2.0;
        md.momentum_3s = (bid_vel_3s + ask_vel_3s) / 2.0;
        md.momentum_5s = (bid_vel_5s + ask_vel_5s) / 2.0;

        // Determine direction
        if(md.momentum_1s > m_momentum_threshold)
            md.direction = SIGNAL_BUY;
        else if(md.momentum_1s < -m_momentum_threshold)
            md.direction = SIGNAL_SELL;
        else
            md.direction = SIGNAL_NONE;

        // Normalize momentum (-1 to 1 based on 5s window as reference)
        double max_expected = 10.0; // 10 points per second as strong momentum
        md.momentum_normalized = MathMax(-1.0, MathMin(1.0, md.momentum_1s / max_expected));

        // Calculate decay rate (change in momentum)
        if(m_prev_momentum_1s != 0.0)
        {
            md.decay_rate = (md.momentum_1s - m_prev_momentum_1s) / m_prev_momentum_1s;
        }

        // Persistence tracking
        datetime current_time = TimeCurrent();
        if(md.direction != SIGNAL_NONE && md.direction == m_prev_direction)
        {
            if(m_momentum_start_time == 0)
                m_momentum_start_time = current_time;
            md.persistence = (double)(current_time - m_momentum_start_time);
        }
        else
        {
            m_momentum_start_time = (md.direction != SIGNAL_NONE) ? current_time : 0;
            md.persistence = 0.0;
        }

        // Acceleration/Deceleration
        md.is_accelerating = md.momentum_1s > m_prev_momentum_1s * 1.1 && fabs(md.momentum_1s) > m_momentum_threshold;
        md.is_decelerating = fabs(md.momentum_1s) < fabs(m_prev_momentum_1s) * 0.9 && m_prev_momentum_1s != 0.0;

        // Reversal detection
        md.is_reversing = DetectReversal(vd, md);

        // Exhaustion detection
        md.is_exhausted = DetectExhaustion(md);

        md.last_update = current_time;
        md.is_valid = true;

        // Store for next calculation
        m_prev_momentum_1s = md.momentum_1s;
        m_prev_momentum_3s = md.momentum_3s;
        m_prev_momentum_5s = md.momentum_5s;
        m_prev_direction = md.direction;

        // Store in history
        StoreMomentum(md);

        m_current_momentum = md;
        return md;
    }

    //--- Get current momentum
    MomentumData GetCurrentMomentum() { return m_current_momentum; }

    //--- Get momentum state
    ENUM_MOMENTUM_STATE GetMomentumState()
    {
        if(!m_current_momentum.is_valid)
            return MOMENTUM_NONE;

        if(m_current_momentum.is_exhausted)
            return MOMENTUM_EXHAUSTED;

        if(m_current_momentum.is_reversing)
            return MOMENTUM_REVERSING;

        if(m_current_momentum.is_decelerating && m_current_momentum.persistence > m_min_persistence_sec)
            return MOMENTUM_DECAYING;

        if(m_current_momentum.is_accelerating)
        {
            if(m_current_momentum.persistence < m_min_persistence_sec)
                return MOMENTUM_BUILDING;
            else
                return MOMENTUM_STRONG;
        }

        if(m_current_momentum.persistence >= m_min_persistence_sec && fabs(m_current_momentum.momentum_1s) > m_momentum_threshold * 2)
            return MOMENTUM_PEAK;

        return MOMENTUM_NONE;
    }

    //--- Check if momentum supports direction
    bool SupportsDirection(ENUM_SIGNAL_DIRECTION direction)
    {
        if(!m_current_momentum.is_valid || m_current_momentum.direction == SIGNAL_NONE)
            return false;

        return m_current_momentum.direction == direction;
    }

    //--- Get momentum strength (0-100)
    int GetMomentumScore()
    {
        if(!m_current_momentum.is_valid)
            return 0;

        double strength = fabs(m_current_momentum.momentum_normalized) * 100;

        // Boost for persistence
        if(m_current_momentum.persistence > 10)
            strength *= 1.2;

        // Boost for acceleration
        if(m_current_momentum.is_accelerating)
            strength *= 1.15;

        // Penalty for decay
        if(m_current_momentum.is_decelerating)
            strength *= 0.7;

        // Penalty for exhaustion
        if(m_current_momentum.is_exhausted)
            strength *= 0.3;

        return (int)MathMin(100.0, MathMax(0.0, strength));
    }

    //--- Get momentum history
    bool GetMomentumHistory(int shift, MomentumData &md)
    {
        if(shift < 0 || shift >= m_history_count)
            return false;
        int idx = (m_history_head - 1 - shift + m_history_size) % m_history_size;
        md = m_momentum_history[idx];
        return true;
    }

    int GetHistoryCount() const { return m_history_count; }

    //--- Configure thresholds
    void SetThresholds(double momentum_thresh, double decay_thresh, double reversal_thresh, int min_persistence)
    {
        m_momentum_threshold = momentum_thresh;
        m_decay_threshold = decay_thresh;
        m_reversal_threshold = reversal_thresh;
        m_min_persistence_sec = min_persistence;
    }

    //--- Reset engine
    void Reset()
    {
        m_current_momentum.Reset();
        m_history_count = 0;
        m_history_head = 0;
        m_prev_momentum_1s = 0.0;
        m_prev_momentum_3s = 0.0;
        m_prev_momentum_5s = 0.0;
        m_momentum_start_time = 0;
        m_prev_direction = SIGNAL_NONE;
    }

private:
    //--- Detect reversal signs
    bool DetectReversal(const VelocityData &vd, const MomentumData &md)
    {
        // 1. Velocity divergence (bid vs ask moving opposite) - only if engine available
        if(m_velocity_engine != NULL)
        {
            double divergence = m_velocity_engine.GetBidAskVelocityDivergence();
            if(divergence > m_reversal_threshold)
                return true;
        }

        // 2. Momentum direction change with velocity still strong
        if(m_prev_direction != SIGNAL_NONE && md.direction != SIGNAL_NONE && md.direction != m_prev_direction)
        {
            if(fabs(md.momentum_1s) > m_momentum_threshold)
                return true;
        }

        // 3. Sharp deceleration after sustained momentum
        if(md.is_decelerating && m_prev_momentum_1s != 0.0)
        {
            double decel_ratio = fabs(md.momentum_1s) / fabs(m_prev_momentum_1s);
            if(decel_ratio < 0.3 && m_current_momentum.persistence > 5)
                return true;
        }

        return false;
    }

    //--- Detect momentum exhaustion
    bool DetectExhaustion(const MomentumData &md)
    {
        // Exhausted if decay rate exceeds threshold
        if(md.decay_rate < -m_decay_threshold)
            return true;

        // Exhausted if momentum is very weak after being strong
        if(m_prev_momentum_1s != 0.0 && fabs(md.momentum_1s) < m_momentum_threshold * 0.5)
        {
            if(fabs(m_prev_momentum_1s) > m_momentum_threshold * 2)
                return true;
        }

        // Exhausted if velocity ratio shows extreme deceleration - only if engine available
        if(m_velocity_engine != NULL)
        {
            double vel_ratio = m_velocity_engine.GetVelocityRatio();
            if(vel_ratio < 0.3 && m_current_momentum.persistence > 3)
                return true;
        }

        return false;
    }

    //--- Store momentum in history
    void StoreMomentum(const MomentumData &md)
    {
        m_momentum_history[m_history_head] = md;
        m_history_head = (m_history_head + 1) % m_history_size;
        if(m_history_count < m_history_size)
            m_history_count++;
    }
};

//--- Global instance declarations (defined in main EA)
class CTickVelocityEngine;
class CTickMomentumEngine;
extern CTickVelocityEngine g_tick_velocity;
extern CTickMomentumEngine g_tick_momentum;

#endif // CALVERT_TICK_MOMENTUM_MQH