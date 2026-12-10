//+------------------------------------------------------------------+
//| MockPositionManager.mqh                                          |
//| Virtual positions with MQL5 API shims                            |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockMarketData.mqh"
#include "MockTime.mqh"

struct MockPosition
{
    ulong ticket;
    ENUM_POSITION_TYPE type;
    double open_price;
    double sl;
    double tp;
    datetime open_time;
    double current_profit;
    ulong magic;
    double volume;
    string symbol;
    string comment;

    MockPosition()
    {
        ticket = 0;
        type = POSITION_TYPE_BUY;
        open_price = 0;
        sl = 0;
        tp = 0;
        open_time = 0;
        current_profit = 0;
        magic = 0;
        volume = 0.01;
        symbol = "XAUUSD";
        comment = "";
    }
};

class MockPositionManager
{
private:
    // Using dynamic array since MQL5 doesn't have std::map
    MockPosition m_positions[1000];
    int m_position_count;
    ulong m_next_ticket;
    ulong m_current_selected_ticket;

    MockPositionManager()
    {
        Clear();
    }

    // Find index by ticket
    int FindIndex(ulong ticket) const
    {
        for(int i = 0; i < m_position_count; i++)
        {
            if(m_positions[i].ticket == ticket)
                return i;
        }
        return -1;
    }

public:
    void Clear()
    {
        m_position_count = 0;
        m_next_ticket = 1000;
        m_current_selected_ticket = 0;
        ZeroMemory(m_positions);
    }

    // Add position, return ticket
    ulong AddPosition(ENUM_POSITION_TYPE type,
                      double open_price,
                      double sl,
                      double tp,
                      datetime open_time = 0,
                      double volume = 0.01,
                      ulong magic = 123456,
                      string symbol = "XAUUSD",
                      string comment = "")
    {
        if(m_position_count >= 1000)
            return 0;

        MockPosition p;
        p.ticket = m_next_ticket++;
        p.type = type;
        p.open_price = open_price;
        p.sl = sl;
        p.tp = tp;
        p.open_time = (open_time == 0) ? MockTime::Now() : open_time;
        p.current_profit = 0.0;
        p.magic = magic;
        p.volume = volume;
        p.symbol = symbol;
        p.comment = comment;

        m_positions[m_position_count] = p;
        m_position_count++;
        return p.ticket;
    }

    // Select position for PositionGet* calls
    bool SelectByTicket(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
        {
            m_current_selected_ticket = ticket;
            return true;
        }
        m_current_selected_ticket = 0;
        return false;
    }

    // Get position index (for direct manipulation in tests)
    int GetPositionIndex(ulong ticket)
    {
        return FindIndex(ticket);
    }

    MockPosition GetPosition(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
            return m_positions[idx];
        MockPosition empty;
        return empty;
    }

    MockPosition GetSelectedPosition()
    {
        if(m_current_selected_ticket == 0)
        {
            MockPosition empty;
            return empty;
        }
        return GetPosition(m_current_selected_ticket);
    }

    void RemovePosition(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
        {
            // Shift remaining down
            for(int i = idx; i < m_position_count - 1; i++)
            {
                m_positions[i] = m_positions[i + 1];
            }
            m_position_count--;
            MockPosition empty;
            m_positions[m_position_count] = empty;
        }
    }

    int Count() const { return m_position_count; }
    ulong GetTicket(int index) const
    {
        if(index >= 0 && index < m_position_count)
            return m_positions[index].ticket;
        return 0;
    }

    // Update profit for time exit tests
    void UpdateProfit(ulong ticket, double profit)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
            m_positions[idx].current_profit = profit;
    }

    // --- MQL5 API Shims (static, called from test code) ---
    static bool PositionSelectByTicket(ulong ticket)
    {
        MockPositionManager* inst = MockPositionManager::Instance();
        return inst.SelectByTicket(ticket);
    }

    static double PositionGetDouble(int property)
    {
        MockPositionManager* inst = MockPositionManager::Instance();
        MockPosition p = inst.GetSelectedPosition();
        if(p.ticket == 0) return 0.0;

        MockMarketData* mkt = MockMarketData::Instance();

        switch(property)
        {
            case POSITION_PRICE_OPEN:    return p.open_price;
            case POSITION_SL:            return p.sl;
            case POSITION_TP:            return p.tp;
            case POSITION_PROFIT:        return p.current_profit;
            case POSITION_VOLUME:        return p.volume;
            case POSITION_PRICE_CURRENT: return (p.type == POSITION_TYPE_BUY) ?
                                                mkt.Bid() :
                                                mkt.Ask();
            default:                     return 0.0;
        }
    }

    static long PositionGetInteger(int property)
    {
        MockPositionManager* inst = MockPositionManager::Instance();
        MockPosition p = inst.GetSelectedPosition();
        if(p.ticket == 0) return 0;

        switch(property)
        {
            case POSITION_TICKET:        return (long)p.ticket;
            case POSITION_TYPE:          return (long)p.type;
            case POSITION_MAGIC:         return (long)p.magic;
            case POSITION_TIME:          return (long)p.open_time;
            case POSITION_TIME_MSC:      return (long)p.open_time * 1000;
            case POSITION_IDENTIFIER:    return (long)p.ticket;
            default:                     return 0;
        }
    }

    static string PositionGetString(int property)
    {
        MockPositionManager* inst = MockPositionManager::Instance();
        MockPosition p = inst.GetSelectedPosition();
        if(p.ticket == 0) return "";

        switch(property)
        {
            case POSITION_SYMBOL:        return p.symbol;
            case POSITION_COMMENT:       return p.comment;
            default:                     return "";
        }
    }

    // Singleton instance
    static MockPositionManager* Instance()
    {
        static MockPositionManager inst;
        return &inst;
    }
};