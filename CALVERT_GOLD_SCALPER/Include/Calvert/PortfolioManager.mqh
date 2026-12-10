//+------------------------------------------------------------------+
//|                                           PortfolioManager.mqh   |
//|                        CALVERT GOLD SCALPER                      |
//|                    Portfolio Management Module                   |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_PORTFOLIO_MANAGER_MQH
#define CALVERT_PORTFOLIO_MANAGER_MQH

// #include "Globals.mqh" - removed to avoid circular dependency
// Forward declare what we need
class CMarketDataEngine;
extern CMarketDataEngine g_market_data;

//--- Portfolio Manager Class
class CPortfolioManager
{
private:
    int             m_magic_number;
    PositionInfo    m_positions[];
    int             m_position_count;
    int             m_buy_count;
    int             m_sell_count;
    double          m_total_volume;
    double          m_total_buy_volume;
    double          m_total_sell_volume;
    double          m_unrealized_pl;
    double          m_aggregate_risk;      // Current aggregate risk %
    datetime        m_last_sync;

public:
    CPortfolioManager()
    {
        m_magic_number = 0;
        m_position_count = 0;
        m_buy_count = 0;
        m_sell_count = 0;
        m_total_volume = 0.0;
        m_total_buy_volume = 0.0;
        m_total_sell_volume = 0.0;
        m_unrealized_pl = 0.0;
        m_aggregate_risk = 0.0;
        m_last_sync = 0;
        ArrayResize(m_positions, MAX_POSITIONS_TOTAL);
    }

    void Init(int magic_number)
    {
        m_magic_number = magic_number;
        Sync();
    }

    //--- Synchronize with Terminal Positions
    void Sync()
    {
        m_position_count = 0;
        m_buy_count = 0;
        m_sell_count = 0;
        m_total_volume = 0.0;
        m_total_buy_volume = 0.0;
        m_total_sell_volume = 0.0;
        m_unrealized_pl = 0.0;
        m_aggregate_risk = 0.0;

        for(int i = PositionsTotal() - 1; i >= 0; i--)
        {
            ulong ticket = PositionGetTicket(i);
            if(ticket == 0)
                continue;

            if(PositionGetInteger(POSITION_MAGIC) != m_magic_number)
                continue;

            if(PositionGetString(POSITION_SYMBOL) != _Symbol)
                continue;

            // Valid own position
            PositionInfo pi;
            pi.ticket = ticket;
            pi.direction = (ENUM_SIGNAL_DIRECTION)PositionGetInteger(POSITION_TYPE); // 0=BUY, 1=SELL
            pi.volume = PositionGetDouble(POSITION_VOLUME);
            pi.open_price = PositionGetDouble(POSITION_PRICE_OPEN);
            pi.stop_loss = PositionGetDouble(POSITION_SL);
            pi.take_profit = PositionGetDouble(POSITION_TP);
            pi.current_sl = pi.stop_loss;
            pi.current_tp = pi.take_profit;
            pi.open_time = (datetime)PositionGetInteger(POSITION_TIME);
            pi.magic = (int)PositionGetInteger(POSITION_MAGIC);
            pi.is_breakeven = (pi.current_sl != 0 &&
                ((pi.direction == SIGNAL_BUY && pi.current_sl >= pi.open_price) ||
                 (pi.direction == SIGNAL_SELL && pi.current_sl <= pi.open_price)));
            pi.is_trailing = false; // Will be updated by trade manager

            if(m_position_count < MAX_POSITIONS_TOTAL)
            {
                m_positions[m_position_count] = pi;
                m_position_count++;
            }

            m_total_volume += pi.volume;
            m_unrealized_pl += PositionGetDouble(POSITION_PROFIT);

            if(pi.direction == SIGNAL_BUY)
            {
                m_buy_count++;
                m_total_buy_volume += pi.volume;
            }
            else if(pi.direction == SIGNAL_SELL)
            {
                m_sell_count++;
                m_total_sell_volume += pi.volume;
            }
        }

        m_last_sync = TimeCurrent();
    }

    //--- Position Queries
    int GetTotalPositions() const { return m_position_count; }
    int GetBuyPositions() const { return m_buy_count; }
    int GetSellPositions() const { return m_sell_count; }
    double GetTotalVolume() const { return m_total_volume; }
    double GetBuyVolume() const { return m_total_buy_volume; }
    double GetSellVolume() const { return m_total_sell_volume; }
    double GetUnrealizedPL() const { return m_unrealized_pl; }
    double GetAggregateRisk() const { return m_aggregate_risk; }

    bool HasPosition(ENUM_SIGNAL_DIRECTION direction) const
    {
        for(int i = 0; i < m_position_count; i++)
        {
            if(m_positions[i].direction == direction)
                return true;
        }
        return false;
    }

    int GetPositionCount(ENUM_SIGNAL_DIRECTION direction) const
    {
        int count = 0;
        for(int i = 0; i < m_position_count; i++)
        {
            if(m_positions[i].direction == direction)
                count++;
        }
        return count;
    }

    //--- Capacity Checks
    bool CanOpenPosition(ENUM_SIGNAL_DIRECTION direction) const
    {
        // Check total limit
        if(m_position_count >= MAX_POSITIONS_TOTAL)
            return false;

        // Check per-direction limit (optional, but good for balance)
        int dir_count = (direction == SIGNAL_BUY) ? m_buy_count : m_sell_count;
        if(dir_count >= MAX_POSITIONS_PER_DIRECTION)
            return false;

        return true;
    }

    bool CanOpenBuy() const { return CanOpenPosition(SIGNAL_BUY); }
    bool CanOpenSell() const { return CanOpenPosition(SIGNAL_SELL); }

    //--- Get Position Info
    bool GetPosition(int index, PositionInfo &pos) const
    {
        if(index < 0 || index >= m_position_count)
            return false;
        pos = m_positions[index];
        return true;
    }

    bool GetPositionByTicket(ulong ticket, PositionInfo &pos) const
    {
        for(int i = 0; i < m_position_count; i++)
        {
            if(m_positions[i].ticket == ticket)
            {
                pos = m_positions[i];
                return true;
            }
        }
        return false;
    }

    //--- Update Aggregate Risk (called by Risk Guardian)
    void UpdateAggregateRisk(double risk_percent)
    {
        m_aggregate_risk = risk_percent;
    }

    //--- Check if position exists for signal (deduplication)
    bool HasSimilarPosition(const SignalInfo &signal, double entry_tolerance_points = 50) const
    {
        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        double tolerance_price = entry_tolerance_points * si.point;

        for(int i = 0; i < m_position_count; i++)
        {
            if(m_positions[i].direction != signal.direction)
                continue;

            double price_diff = fabs(m_positions[i].open_price - signal.entry_price);
            if(price_diff <= tolerance_price)
            {
                // Same direction, similar entry price - likely duplicate
                return true;
            }
        }
        return false;
    }

    //--- Check signal overlap (same direction, overlapping risk)
    bool HasOverlappingRisk(const SignalInfo &signal, double overlap_threshold = 0.8) const
    {
        for(int i = 0; i < m_position_count; i++)
        {
            if(m_positions[i].direction != signal.direction)
                continue;

            // Check if stop losses would overlap significantly
            // This is a simplified check - full implementation needs price levels
            if(m_positions[i].strategy_type == signal.strategy_type)
            {
                // Same strategy type - likely correlated
                return true;
            }
        }
        return false;
    }

    //--- Print Portfolio Status
    void PrintStatus() const
    {
        Print("Portfolio Status: Total=" + IntegerToString(m_position_count) +
                     " Buy=" + IntegerToString(m_buy_count) +
                     " Sell=" + IntegerToString(m_sell_count) +
                     " Vol=" + DoubleToString(m_total_volume, 2) +
                     " uPL=" + DoubleToString(m_unrealized_pl, 2) +
                     " AggRisk=" + DoubleToString(m_aggregate_risk, 2) + "%");
    }
};

#endif // CALVERT_PORTFOLIO_MANAGER_MQH