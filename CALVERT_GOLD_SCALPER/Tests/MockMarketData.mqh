//+------------------------------------------------------------------+
//| MockMarketData.mqh                                               |
//| Drop-in replacement for CMarketDataEngine in tests               |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockTime.mqh"

// --- Self-contained MockSymbolInfoCache for tests ---
struct MockSymbolInfoCache
{
    double bid;
    double ask;
    double last;
    double spread;
    double point;
    double tick_size;
    double tick_value;
    double contract_size;
    int    stop_level;
    int    digits;
    bool   is_valid;
    datetime last_tick_time;

    MockSymbolInfoCache()
    {
        bid = 0;
        ask = 0;
        last = 0;
        spread = 0;
        point = 0.01;
        tick_size = 0.01;
        tick_value = 1.0;
        contract_size = 100.0;
        stop_level = 10;
        digits = 2;
        is_valid = false;
        last_tick_time = 0;
    }
};

class MockMarketData
{
private:
    // Controllable state
    double m_bid;
    double m_ask;
    double m_last;
    double m_atr;
    double m_spread;
    bool   m_spread_normal;
    bool   m_data_valid;
    bool   m_data_fresh;
    datetime m_tick_time;
    int    m_digits;
    double m_point;
    double m_tick_size;
    double m_tick_value;
    double m_contract_size;
    int    m_stop_level;

public:
    // Constructor with sensible defaults for XAUUSD
    MockMarketData()
    {
        Reset();
    }

    void Reset()
    {
        m_bid = 3250.00;
        m_ask = 3250.50;
        m_last = 3250.25;
        m_atr = 2.0;
        m_spread = 5.0;
        m_spread_normal = true;
        m_data_valid = true;
        m_data_fresh = true;
        m_tick_time = MockTime::Now();
        m_digits = 2;
        m_point = 0.01;
        m_tick_size = 0.01;
        m_tick_value = 1.0;
        m_contract_size = 100.0;
        m_stop_level = 10;
    }

    // --- Setters for test control ---
    void SetBidAsk(double bid, double ask)
    {
        m_bid = bid;
        m_ask = ask;
        m_last = (bid + ask) / 2.0;
        m_spread = (ask - bid) / m_point;
    }

    void SetBid(double bid) { SetBidAsk(bid, bid + m_spread * m_point); }
    void SetAsk(double ask) { SetBidAsk(ask - m_spread * m_point, ask); }

    void SetATR(double atr) { m_atr = atr; }
    void SetSpread(double spread_points) { m_spread = spread_points; }
    void SetSpreadNormal(bool normal) { m_spread_normal = normal; }
    void SetDataValid(bool valid) { m_data_valid = valid; }
    void SetDataFresh(bool fresh) { m_data_fresh = fresh; }
    void SetTickTime(datetime t) { m_tick_time = t; }
    void SetDigits(int d) { m_digits = d; m_point = MathPow(10, -d); }
    void SetContractSize(double sz) { m_contract_size = sz; }
    void SetStopLevel(int level) { m_stop_level = level; }

    // Gap simulation: set bid/ask to simulate gap open
    void SimulateGap(double bid, double ask)
    {
        SetBidAsk(bid, ask);
        m_tick_time = MockTime::Now();
    }

    // --- Public Interface (matches CMarketDataEngine) ---
    MockSymbolInfoCache GetSymbolInfo() const
    {
        MockSymbolInfoCache si;
        si.bid = m_bid;
        si.ask = m_ask;
        si.last = m_last;
        si.spread = (int)m_spread;
        si.point = m_point;
        si.tick_size = m_tick_size;
        si.tick_value = m_tick_value;
        si.contract_size = m_contract_size;
        si.stop_level = m_stop_level;
        si.digits = m_digits;
        si.is_valid = m_data_valid;
        si.last_tick_time = m_tick_time;
        return si;
    }

    double GetATR(int shift = 0) const
    {
        return (shift == 0) ? m_atr : 0.0;
    }

    bool IsSpreadNormal() const
    {
        return m_spread_normal;
    }

    bool IsDataValid() const
    {
        return m_data_valid;
    }

    bool IsDataFresh(int max_age_seconds = 10) const
    {
        return m_data_fresh;
    }

    void OnTick()
    {
        // No-op: test controls time and prices explicitly
        m_tick_time = MockTime::Now();
    }

    // --- Getters for verification ---
    double Bid() const { return m_bid; }
    double Ask() const { return m_ask; }
    double Last() const { return m_last; }
    double ATR() const { return m_atr; }
    double Spread() const { return m_spread; }
    bool   IsSpreadNormalState() const { return m_spread_normal; }
    bool   IsDataValidState() const { return m_data_valid; }
    datetime TickTime() const { return m_tick_time; }

    // Singleton instance
    static MockMarketData* Instance()
    {
        static MockMarketData inst;
        return &inst;
    }
};