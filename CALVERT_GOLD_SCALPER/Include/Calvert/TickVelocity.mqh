//+------------------------------------------------------------------+
//|                                             TickVelocity.mqh     |
//|                        CALVERT GOLD SCALPER                      |
//|                    Tick Velocity Analysis Module                 |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_TICK_VELOCITY_MQH
#define CALVERT_TICK_VELOCITY_MQH

#include "Config.mqh"

//--- Velocity Data Structure
struct VelocityData
{
    double          velocity_1s;        // Ticks per second (1s window)
    double          velocity_3s;        // Ticks per second (3s window)
    double          velocity_5s;        // Ticks per second (5s window)
    double          bid_velocity_1s;    // Bid price change per second (1s)
    double          bid_velocity_3s;    // Bid price change per second (3s)
    double          bid_velocity_5s;    // Bid price change per second (5s)
    double          ask_velocity_1s;    // Ask price change per second (1s)
    double          ask_velocity_3s;    // Ask price change per second (3s)
    double          ask_velocity_5s;    // Ask price change per second (5s)
    double          volume_velocity_1s; // Volume per second (1s)
    double          volume_velocity_3s; // Volume per second (3s)
    double          volume_velocity_5s; // Volume per second (5s)
    int             tick_count_1s;      // Tick count in 1s window
    int             tick_count_3s;      // Tick count in 3s window
    int             tick_count_5s;      // Tick count in 5s window
    datetime        last_update;        // Last calculation time
    bool            is_valid;           // Sufficient data for calculation

    void Reset()
    {
        velocity_1s         = 0.0;
        velocity_3s         = 0.0;
        velocity_5s         = 0.0;
        bid_velocity_1s     = 0.0;
        bid_velocity_3s     = 0.0;
        bid_velocity_5s     = 0.0;
        ask_velocity_1s     = 0.0;
        ask_velocity_3s     = 0.0;
        ask_velocity_5s     = 0.0;
        volume_velocity_1s  = 0.0;
        volume_velocity_3s  = 0.0;
        volume_velocity_5s  = 0.0;
        tick_count_1s       = 0;
        tick_count_3s       = 0;
        tick_count_5s       = 0;
        last_update         = 0;
        is_valid            = false;
    }
};

//--- Tick Velocity Engine Class
class CTickVelocityEngine
{
private:
    // Configuration
    int             m_tick_velocity_window_1s;
    int             m_tick_velocity_window_3s;
    int             m_tick_velocity_window_5s;

    // Velocity cache
    VelocityData    m_current_velocity;
    VelocityData    m_velocity_history[];
    int             m_history_size;
    int             m_history_count;
    int             m_history_head;

    // Minimum ticks required for valid calculation
    int             m_min_ticks_1s;
    int             m_min_ticks_3s;
    int             m_min_ticks_5s;

public:
    CTickVelocityEngine()
    {
        m_tick_velocity_window_1s = TICK_VELOCITY_WINDOW_1S;
        m_tick_velocity_window_3s = TICK_VELOCITY_WINDOW_3S;
        m_tick_velocity_window_5s = TICK_VELOCITY_WINDOW_5S;
        m_history_size = 500;
        m_history_count = 0;
        m_history_head = 0;
        ArrayResize(m_velocity_history, m_history_size);
        m_min_ticks_1s = 2;
        m_min_ticks_3s = 3;
        m_min_ticks_5s = 5;
        m_current_velocity.Reset();
    }

    ~CTickVelocityEngine()
    {
        ArrayFree(m_velocity_history);
    }

    //--- Initialize with custom window sizes (optional)
    void Init(int window_1s = TICK_VELOCITY_WINDOW_1S, int window_3s = TICK_VELOCITY_WINDOW_3S, int window_5s = TICK_VELOCITY_WINDOW_5S)
    {
        m_tick_velocity_window_1s = window_1s;
        m_tick_velocity_window_3s = window_3s;
        m_tick_velocity_window_5s = window_5s;
        m_current_velocity.Reset();
    }

    //--- Calculate velocity from tick buffer
    // Note: Requires access to tick buffer from CMarketDataEngine
    VelocityData CalculateVelocity(TickData &ticks[], int tick_count)
    {
        VelocityData vd;
        vd.Reset();

        if(tick_count < 2)
        {
            vd.is_valid = false;
            return vd;
        }

        datetime current_time = TimeCurrent();

        // Calculate for each window
        vd.velocity_1s         = CalculateWindowVelocity(ticks, tick_count, current_time, m_tick_velocity_window_1s, vd.tick_count_1s);
        vd.velocity_3s         = CalculateWindowVelocity(ticks, tick_count, current_time, m_tick_velocity_window_3s, vd.tick_count_3s);
        vd.velocity_5s         = CalculateWindowVelocity(ticks, tick_count, current_time, m_tick_velocity_window_5s, vd.tick_count_5s);

        vd.bid_velocity_1s     = CalculatePriceVelocity(ticks, tick_count, current_time, m_tick_velocity_window_1s, true);
        vd.bid_velocity_3s     = CalculatePriceVelocity(ticks, tick_count, current_time, m_tick_velocity_window_3s, true);
        vd.bid_velocity_5s     = CalculatePriceVelocity(ticks, tick_count, current_time, m_tick_velocity_window_5s, true);

        vd.ask_velocity_1s     = CalculatePriceVelocity(ticks, tick_count, current_time, m_tick_velocity_window_1s, false);
        vd.ask_velocity_3s     = CalculatePriceVelocity(ticks, tick_count, current_time, m_tick_velocity_window_3s, false);
        vd.ask_velocity_5s     = CalculatePriceVelocity(ticks, tick_count, current_time, m_tick_velocity_window_5s, false);

        vd.volume_velocity_1s  = CalculateVolumeVelocity(ticks, tick_count, current_time, m_tick_velocity_window_1s);
        vd.volume_velocity_3s  = CalculateVolumeVelocity(ticks, tick_count, current_time, m_tick_velocity_window_3s);
        vd.volume_velocity_5s  = CalculateVolumeVelocity(ticks, tick_count, current_time, m_tick_velocity_window_5s);

        // Validation
        vd.is_valid = (vd.tick_count_1s >= m_min_ticks_1s &&
                       vd.tick_count_3s >= m_min_ticks_3s &&
                       vd.tick_count_5s >= m_min_ticks_5s);

        vd.last_update = current_time;

        // Store in history
        StoreVelocity(vd);

        m_current_velocity = vd;
        return vd;
    }

    //--- Get current velocity
    VelocityData GetCurrentVelocity() { return m_current_velocity; }

    //--- Get velocity history
    bool GetVelocityHistory(int shift, VelocityData &vd) const
    {
        if(shift < 0 || shift >= m_history_count)
            return false;
        int idx = (m_history_head - 1 - shift + m_history_size) % m_history_size;
        vd = m_velocity_history[idx];
        return true;
    }

    int GetHistoryCount() { return m_history_count; }

    //--- Check if velocity is accelerating (comparing 1s vs 5s)
    bool IsVelocityAccelerating()
    {
        if(!m_current_velocity.is_valid)
            return false;
        return m_current_velocity.velocity_1s > m_current_velocity.velocity_5s * 1.5;
    }

    //--- Check if velocity is decelerating
    bool IsVelocityDecelerating()
    {
        if(!m_current_velocity.is_valid)
            return false;
        return m_current_velocity.velocity_1s < m_current_velocity.velocity_5s * 0.5;
    }

    //--- Get velocity ratio (1s / 5s) - >1 means accelerating
    double GetVelocityRatio()
    {
        if(!m_current_velocity.is_valid || m_current_velocity.velocity_5s <= 0)
            return 1.0;
        return m_current_velocity.velocity_1s / m_current_velocity.velocity_5s;
    }

    //--- Get bid/ask velocity divergence
    double GetBidAskVelocityDivergence()
    {
        if(!m_current_velocity.is_valid)
            return 0.0;
        return fabs(m_current_velocity.bid_velocity_1s - m_current_velocity.ask_velocity_1s);
    }

    //--- Reset engine
    void Reset()
    {
        m_current_velocity.Reset();
        m_history_count = 0;
        m_history_head = 0;
    }

private:
    //--- Calculate tick velocity (ticks per second) for a time window
    double CalculateWindowVelocity(TickData &ticks[], int tick_count, datetime current_time, int window_seconds, int &out_tick_count)
    {
        datetime window_start = current_time - window_seconds;
        out_tick_count = 0;

        // Count ticks in window (iterate backwards from newest)
        for(int i = tick_count - 1; i >= 0; i--)
        {
            if(ticks[i].time >= window_start)
                out_tick_count++;
            else
                break; // Ticks are ordered by time
        }

        if(out_tick_count < 2)
            return 0.0;

        return (double)out_tick_count / window_seconds;
    }

    //--- Calculate price velocity (price change per second)
    double CalculatePriceVelocity(TickData &ticks[], int tick_count, datetime current_time, int window_seconds, bool is_bid)
    {
        datetime window_start = current_time - window_seconds;

        double first_price = 0.0;
        double last_price = 0.0;
        bool first_found = false;
        int count = 0;

        for(int i = tick_count - 1; i >= 0; i--)
        {
            if(ticks[i].time < window_start)
                break;

            double price = is_bid ? ticks[i].bid : ticks[i].ask;

            if(!first_found)
            {
                first_price = price;
                first_found = true;
            }
            last_price = price;
            count++;
        }

        if(count < 2)
            return 0.0;

        // Price change per second (normalized to points)
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        double price_change_points = (last_price - first_price) / si.point;

        return price_change_points / window_seconds;
    }

    //--- Calculate volume velocity (volume per second)
    double CalculateVolumeVelocity(TickData &ticks[], int tick_count, datetime current_time, int window_seconds)
    {
        datetime window_start = current_time - window_seconds;

        ulong total_volume = 0;
        int count = 0;

        for(int i = tick_count - 1; i >= 0; i--)
        {
            if(ticks[i].time < window_start)
                break;
            total_volume += ticks[i].volume;
            count++;
        }

        if(count < 2)
            return 0.0;

        return (double)total_volume / window_seconds;
    }

    //--- Store velocity in history buffer
    void StoreVelocity(const VelocityData &vd)
    {
        m_velocity_history[m_history_head] = vd;
        m_history_head = (m_history_head + 1) % m_history_size;
        if(m_history_count < m_history_size)
            m_history_count++;
    }
};

//--- Global instance declaration (defined in main EA)
class CTickVelocityEngine;
extern CTickVelocityEngine g_tick_velocity;

#endif // CALVERT_TICK_VELOCITY_MQH