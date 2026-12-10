//+------------------------------------------------------------------+
//| MockTrailingState.mqh                                            |
//| Per-position trailing state for UpdateTrailingPeaks tests        |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockTime.mqh"

struct MockTrailingState
{
    ulong ticket;
    bool trailing_active;
    double peak_bid;       // BUY: highest bid seen
    double peak_ask;       // SELL: lowest ask seen
    double active_sl;      // Current active trailing SL
    double initial_sl;     // Original SL at entry
    double open_price;     // Position open price
    ENUM_POSITION_TYPE type;
    int activation_policy; // 1 = Current Price (P1), 2 = Peak Favorable (P2)
    datetime last_update;

    MockTrailingState()
    {
        ticket = 0;
        trailing_active = false;
        peak_bid = 0;
        peak_ask = 0;
        active_sl = 0;
        initial_sl = 0;
        open_price = 0;
        type = POSITION_TYPE_BUY;
        activation_policy = 1;
        last_update = 0;
    }

    void Reset(ulong tkt, ENUM_POSITION_TYPE tp, double open, double sl, int policy = 1)
    {
        ticket = tkt;
        type = tp;
        open_price = open;
        initial_sl = sl;
        active_sl = sl;
        activation_policy = policy;
        trailing_active = false;

        if(type == POSITION_TYPE_BUY)
        {
            peak_bid = open;
            peak_ask = 0;
        }
        else
        {
            peak_bid = 0;
            peak_ask = open;
        }
        last_update = MockTime::Now();
    }

    void UpdatePeak(double bid, double ask)
    {
        if(type == POSITION_TYPE_BUY)
        {
            if(bid > peak_bid) peak_bid = bid;
        }
        else
        {
            if(ask < peak_ask || peak_ask == 0) peak_ask = ask;
        }
        last_update = MockTime::Now();
    }

    bool IsBuy() const { return type == POSITION_TYPE_BUY; }
    bool IsSell() const { return type == POSITION_TYPE_SELL; }
    double CurrentPeak() const { return IsBuy() ? peak_bid : peak_ask; }
    double StepSize(double atr) const { return 0.5 * atr; }  // TRAILING_STEP_ATR = 0.5
    double Threshold(double atr) const { return 1.5 * atr; } // TRAILING_START_ATR = 1.5
};

class MockTrailingManager
{
private:
    MockTrailingState m_states[100];
    int m_state_count;

    int FindIndex(ulong ticket) const
    {
        for(int i = 0; i < m_state_count; i++)
        {
            if(m_states[i].ticket == ticket)
                return i;
        }
        return -1;
    }

public:
    MockTrailingManager() { m_state_count = 0; ZeroMemory(m_states); }

    void Clear() { m_state_count = 0; ZeroMemory(m_states); }

    MockTrailingState GetOrCreate(ulong ticket, ENUM_POSITION_TYPE type, double open, double sl, int policy = 1)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
            return m_states[idx];

        if(m_state_count >= 100)
        {
            MockTrailingState empty;
            return empty;
        }

        MockTrailingState s;
        s.Reset(ticket, type, open, sl, policy);
        m_states[m_state_count] = s;
        m_state_count++;
        return s;
    }

    MockTrailingState Get(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
            return m_states[idx];
        MockTrailingState empty;
        return empty;
    }

    void Remove(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
        {
            for(int i = idx; i < m_state_count - 1; i++)
                m_states[i] = m_states[i + 1];
            m_state_count--;
            MockTrailingState empty;
            m_states[m_state_count] = empty;
        }
    }

    // Singleton instance
    static MockTrailingManager* Instance()
    {
        static MockTrailingManager inst;
        return &inst;
    }
};