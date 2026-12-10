//+------------------------------------------------------------------+
//|                                             MarketData.mqh       |
//|                        CALVERT GOLD SCALPER                      |
//|                    Market Data Engine Module                     |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_MARKETDATA_MQH
#define CALVERT_MARKETDATA_MQH

#include "Config.mqh"

//--- Tick Data Structure
struct TickData
{
    datetime        time;
    double          bid;
    double          ask;
    double          last;
    ulong           volume;
    uint            flags;

    void Reset()
    {
        time   = 0;
        bid    = 0.0;
        ask    = 0.0;
        last   = 0.0;
        volume = 0;
        flags  = 0;
    }
};

//--- Circular Buffer for Tick Storage
class TickBuffer
{
private:
    TickData        m_buffer[];
    int             m_size;
    int             m_head;
    int             m_count;
    bool            m_is_full;

public:
    void Init(int size)
    {
        m_size = size;
        ArrayResize(m_buffer, m_size);
        m_head = 0;
        m_count = 0;
        m_is_full = false;
        for(int i = 0; i < m_size; i++)
            m_buffer[i].Reset();
    }

    void Add(const TickData &tick)
    {
        m_buffer[m_head] = tick;
        m_head = (m_head + 1) % m_size;
        if(m_count < m_size)
            m_count++;
        else
            m_is_full = true;
    }

    int Count() const { return m_count; }
    bool IsFull() const { return m_is_full; }
    int Size() const { return m_size; }

    bool GetTick(int index, TickData &tick) const
    {
        if(index < 0 || index >= m_count)
            return false;
        int real_index = (m_head - m_count + index + m_size) % m_size;
        tick = m_buffer[real_index];
        return true;
    }

    bool GetLatest(TickData &tick) const
    {
        if(m_count == 0)
            return false;
        int idx = (m_head - 1 + m_size) % m_size;
        tick = m_buffer[idx];
        return true;
    }

    bool GetTicksInWindow(datetime start_time, datetime end_time, TickData &ticks[], int &count) const
    {
        count = 0;
        if(m_count == 0)
            return false;

        for(int i = m_count - 1; i >= 0; i--)
        {
            TickData td;
            if(!GetTick(i, td))
                continue;

            if(td.time < start_time)
                break;

            if(td.time <= end_time)
            {
                if(count < ArraySize(ticks))
                {
                    ticks[count] = td;
                    count++;
                }
            }
        }
        return count > 0;
    }

    void Clear()
    {
        m_head = 0;
        m_count = 0;
        m_is_full = false;
    }
};

//--- M1/M5 Candle Data
struct CandleData
{
    datetime        time;
    double          open;
    double          high;
    double          low;
    double          close;
    long            tick_volume;
    long            real_volume;
    int             spread;

    void Reset()
    {
        time         = 0;
        open         = 0.0;
        high         = 0.0;
        low          = 0.0;
        close        = 0.0;
        tick_volume  = 0;
        real_volume  = 0;
        spread       = 0;
    }
};

//--- Market Data Engine Class
class CMarketDataEngine
{
private:
    // Symbol info
    SymbolInfoCache m_symbol_info;

    // Tick buffer
    TickBuffer      m_tick_buffer;

    // Candle buffers
    CandleData      m_m1_candles[];
    CandleData      m_m5_candles[];
    int             m_m1_count;
    int             m_m5_count;

    // ATR cache
    double          m_atr_values[];
    int             m_atr_count;
    datetime        m_last_atr_update;

    // Spread tracking
    double          m_spread_history[];
    int             m_spread_count;
    datetime        m_last_spread_update;

    // Validation
    bool            m_is_initialized;
    int             m_invalid_tick_count;
    int             m_stale_data_count;

public:
    CMarketDataEngine()
    {
        m_m1_count = 0;
        m_m5_count = 0;
        m_atr_count = 0;
        m_spread_count = 0;
        m_is_initialized = false;
        m_invalid_tick_count = 0;
        m_stale_data_count = 0;
        m_last_atr_update = 0;
        m_last_spread_update = 0;
    }

    ~CMarketDataEngine()
    {
        m_tick_buffer.Clear();
    }

    //--- Initialization
    bool Initialize()
    {
        // Initialize tick buffer
        m_tick_buffer.Init(TICK_BUFFER_SIZE);

        // Initialize candle arrays
        ArrayResize(m_m1_candles, 500);
        ArrayResize(m_m5_candles, 500);
        ArrayResize(m_atr_values, 500);
        ArrayResize(m_spread_history, 1000);

        // Load initial symbol info
        if(!RefreshSymbolInfo())
        {
            Print("CMarketDataEngine: Failed to initialize symbol info");
            return false;
        }

        // Load initial candles
        if(!RefreshCandles())
        {
            Print("CMarketDataEngine: Failed to load initial candles");
            return false;
        }

        // Calculate initial ATR
        CalculateATR();

        m_is_initialized = true;
        Print("CMarketDataEngine: Initialized successfully");
        return true;
    }

    //--- OnTick handler
    void OnTick()
    {
        if(!m_is_initialized)
            return;

        // Get current tick
        MqlTick tick;
        if(!SymbolInfoTick(_Symbol, tick))
        {
            m_invalid_tick_count++;
            return;
        }

        // Validate tick
        if(!ValidateTick(tick))
        {
            m_invalid_tick_count++;
            return;
        }

        // Store tick
        TickData td;
        td.time   = tick.time;
        td.bid    = tick.bid;
        td.ask    = tick.ask;
        td.last   = tick.last;
        td.volume = tick.volume;
        td.flags  = tick.flags;
        m_tick_buffer.Add(td);

        // Update symbol info cache
        UpdateSymbolCache(tick);

        // Update spread history
        UpdateSpreadHistory();

        // Check for new M1/M5 candles
        CheckNewCandles();
    }

    //--- Symbol Info Management
    bool RefreshSymbolInfo()
    {
        m_symbol_info.bid           = SymbolInfoDouble(_Symbol, SYMBOL_BID);
        m_symbol_info.ask           = SymbolInfoDouble(_Symbol, SYMBOL_ASK);
        m_symbol_info.last          = SymbolInfoDouble(_Symbol, SYMBOL_LAST);
        m_symbol_info.point         = SymbolInfoDouble(_Symbol, SYMBOL_POINT);
        m_symbol_info.tick_size     = SymbolInfoDouble(_Symbol, SYMBOL_TRADE_TICK_SIZE);
        m_symbol_info.tick_value    = SymbolInfoDouble(_Symbol, SYMBOL_TRADE_TICK_VALUE);
        m_symbol_info.contract_size = SymbolInfoDouble(_Symbol, SYMBOL_TRADE_CONTRACT_SIZE);
        m_symbol_info.volume_min    = SymbolInfoDouble(_Symbol, SYMBOL_VOLUME_MIN);
        m_symbol_info.volume_max    = SymbolInfoDouble(_Symbol, SYMBOL_VOLUME_MAX);
        m_symbol_info.volume_step   = SymbolInfoDouble(_Symbol, SYMBOL_VOLUME_STEP);
        m_symbol_info.stop_level    = (int)SymbolInfoInteger(_Symbol, SYMBOL_TRADE_STOPS_LEVEL);
        m_symbol_info.digits        = (int)SymbolInfoInteger(_Symbol, SYMBOL_DIGITS);
        m_symbol_info.spread        = (m_symbol_info.ask - m_symbol_info.bid) / m_symbol_info.point;
        m_symbol_info.is_valid      = (m_symbol_info.bid > 0 && m_symbol_info.ask > 0);
        m_symbol_info.last_tick_time = TimeCurrent();

        return m_symbol_info.is_valid;
    }

    void UpdateSymbolCache(const MqlTick &tick)
    {
        m_symbol_info.bid = tick.bid;
        m_symbol_info.ask = tick.ask;
        m_symbol_info.last = tick.last;
        m_symbol_info.spread = (tick.ask - tick.bid) / m_symbol_info.point;
        m_symbol_info.last_tick_time = tick.time;
    }

    //--- Candle Management
    bool RefreshCandles()
    {
        // M1 candles
        MqlRates rates_m1[];
        int copied_m1 = CopyRates(_Symbol, TIMEFRAME_TACTICAL, 0, 500, rates_m1);
        if(copied_m1 <= 0)
        {
            Print("CMarketDataEngine: Failed to copy M1 rates, error: ", GetLastError());
            return false;
        }

        m_m1_count = copied_m1;
        ArrayResize(m_m1_candles, m_m1_count);
        for(int i = 0; i < m_m1_count; i++)
        {
            m_m1_candles[i].time         = rates_m1[i].time;
            m_m1_candles[i].open         = rates_m1[i].open;
            m_m1_candles[i].high         = rates_m1[i].high;
            m_m1_candles[i].low          = rates_m1[i].low;
            m_m1_candles[i].close        = rates_m1[i].close;
            m_m1_candles[i].tick_volume  = rates_m1[i].tick_volume;
            m_m1_candles[i].real_volume  = rates_m1[i].real_volume;
            m_m1_candles[i].spread       = rates_m1[i].spread;
        }

        Print("CMarketDataEngine: Loaded ", m_m1_count, " M1 candles (index 0 = newest)");

        // M5 candles
        MqlRates rates_m5[];
        int copied_m5 = CopyRates(_Symbol, TIMEFRAME_STRATEGIC, 0, 500, rates_m5);
        if(copied_m5 <= 0)
        {
            Print("CMarketDataEngine: Failed to copy M5 rates, error: ", GetLastError());
            return false;
        }

        m_m5_count = copied_m5;
        ArrayResize(m_m5_candles, m_m5_count);
        for(int i = 0; i < m_m5_count; i++)
        {
            m_m5_candles[i].time         = rates_m5[i].time;
            m_m5_candles[i].open         = rates_m5[i].open;
            m_m5_candles[i].high         = rates_m5[i].high;
            m_m5_candles[i].low          = rates_m5[i].low;
            m_m5_candles[i].close        = rates_m5[i].close;
            m_m5_candles[i].tick_volume  = rates_m5[i].tick_volume;
            m_m5_candles[i].real_volume  = rates_m5[i].real_volume;
            m_m5_candles[i].spread       = rates_m5[i].spread;
        }

        Print("CMarketDataEngine: Loaded ", m_m5_count, " M5 candles (index 0 = newest)");
        return true;
    }

    void CheckNewCandles()
    {
        datetime current_time = TimeCurrent();

        // Check M1
        if(m_m1_count > 0)
        {
            datetime last_m1_time = m_m1_candles[0].time;
            if(current_time >= last_m1_time + PeriodSeconds(TIMEFRAME_TACTICAL))
            {
                RefreshCandles();
            }
        }

        // Check M5
        if(m_m5_count > 0)
        {
            datetime last_m5_time = m_m5_candles[0].time;
            if(current_time >= last_m5_time + PeriodSeconds(TIMEFRAME_STRATEGIC))
            {
                RefreshCandles();
            }
        }
    }

    //--- ATR Calculation
    void CalculateATR()
    {
        if(m_m1_count < ATR_PERIOD + 1)
            return;

        m_atr_count = m_m1_count;
        ArrayResize(m_atr_values, m_atr_count);

        double tr_sum = 0.0;
        for(int i = 0; i < ATR_PERIOD; i++)
        {
            double tr = MathMax(
                m_m1_candles[i].high - m_m1_candles[i].low,
                MathMax(
                    fabs(m_m1_candles[i].high - m_m1_candles[i+1].close),
                    fabs(m_m1_candles[i].low - m_m1_candles[i+1].close)
                )
            );
            tr_sum += tr;
        }
        m_atr_values[0] = tr_sum / ATR_PERIOD;

        for(int i = 1; i < m_atr_count - ATR_PERIOD; i++)
        {
            double tr = MathMax(
                m_m1_candles[i].high - m_m1_candles[i].low,
                MathMax(
                    fabs(m_m1_candles[i].high - m_m1_candles[i+1].close),
                    fabs(m_m1_candles[i].low - m_m1_candles[i+1].close)
                )
            );
            m_atr_values[i] = (m_atr_values[i-1] * (ATR_PERIOD - 1) + tr) / ATR_PERIOD;
        }

        m_last_atr_update = TimeCurrent();
    }

    double GetATR(int shift = 0) const
    {
        if(shift < 0 || shift >= m_atr_count)
            return 0.0;
        return m_atr_values[shift];
    }

    //--- Spread History
    void UpdateSpreadHistory()
    {
        if(m_spread_count >= ArraySize(m_spread_history))
        {
            // Shift array
            for(int i = 1; i < m_spread_count; i++)
                m_spread_history[i-1] = m_spread_history[i];
            m_spread_count--;
        }

        m_spread_history[m_spread_count] = m_symbol_info.spread;
        m_spread_count++;
        m_last_spread_update = TimeCurrent();
    }

    double GetAverageSpread(int count = 100) const
    {
        if(m_spread_count == 0)
            return m_symbol_info.spread;

        int use_count = MathMin(count, m_spread_count);
        double sum = 0.0;
        for(int i = m_spread_count - use_count; i < m_spread_count; i++)
            sum += m_spread_history[i];

        return sum / use_count;
    }

    //--- Tick Validation
    bool ValidateTick(const MqlTick &tick)
    {
        // Check for zero prices
        if(tick.bid <= 0 || tick.ask <= 0)
            return false;

        // Check spread
        double spread = (tick.ask - tick.bid) / m_symbol_info.point;
        double avg_spread = GetAverageSpread();
        if(SPREAD_CHECK_ENABLED && spread > avg_spread * MAX_SPREAD_MULTIPLIER)
        {
            // Allow but flag as abnormal
            return true; // Still valid, just abnormal spread
        }

        // Check for stale data (older than 5 seconds)
        if(TimeCurrent() - tick.time > 5)
        {
            m_stale_data_count++;
            return false;
        }

        return true;
    }

    //--- Public Accessors
    SymbolInfoCache GetSymbolInfo() const { return m_symbol_info; }
    TickBuffer GetTickBuffer() const { return m_tick_buffer; }

    bool GetM1Candle(int shift, CandleData &candle) const
    {
        if(shift < 0 || shift >= m_m1_count)
            return false;
        candle = m_m1_candles[shift];
        return true;
    }

    bool GetM5Candle(int shift, CandleData &candle) const
    {
        if(shift < 0 || shift >= m_m5_count)
            return false;
        candle = m_m5_candles[shift];
        return true;
    }

    int GetM1Count() const { return m_m1_count; }
    int GetM5Count() const { return m_m5_count; }

    bool IsInitialized() const { return m_is_initialized; }
    bool IsDataValid() const
    {
        return m_is_initialized && m_symbol_info.is_valid && m_m1_count > 0 && m_m5_count > 0;
    }

    int GetInvalidTickCount() const { return m_invalid_tick_count; }
    int GetStaleDataCount() const { return m_stale_data_count; }

    //--- Data Freshness Check
    bool IsDataFresh(int max_age_seconds = 10) const
    {
        if(m_symbol_info.last_tick_time == 0)
            return false;
        return (TimeCurrent() - m_symbol_info.last_tick_time) <= max_age_seconds;
    }

    //--- Spread Check
    bool IsSpreadNormal() const
    {
        if(!SPREAD_CHECK_ENABLED)
            return true;

        double current_spread = m_symbol_info.spread;
        double avg_spread = GetAverageSpread();
        return current_spread <= avg_spread * MAX_SPREAD_MULTIPLIER && current_spread <= MAX_SPREAD_POINTS;
    }

    double GetCurrentSpread() const { return m_symbol_info.spread; }
    double GetCurrentSpreadPoints() const { return m_symbol_info.spread * m_symbol_info.point; }
};

#endif // CALVERT_MARKETDATA_MQH