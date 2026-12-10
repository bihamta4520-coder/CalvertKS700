//+------------------------------------------------------------------+
//|                                            RiskGuardian.mqh      |
//|                        CALVERT GOLD SCALPER                      |
//|                      Risk Management Module                      |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_RISK_GUARDIAN_MQH
#define CALVERT_RISK_GUARDIAN_MQH

// #include "Globals.mqh" - removed to avoid circular dependency
// Forward declare what we need
class CMarketDataEngine;
class CPortfolioManager;
extern CMarketDataEngine g_market_data;
extern CPortfolioManager g_portfolio;
extern ENUM_SYSTEM_STATE g_system_state;
extern AccountInfoCache g_account_info;
extern SignalInfo g_last_signal;

//--- Risk Guardian Class
class CRiskGuardian
{
private:
    double          m_risk_per_trade_percent;
    double          m_max_aggregate_risk_percent;
    double          m_max_spread_multiplier;
    int             m_max_positions;
    int             m_magic_number;

public:
    CRiskGuardian()
    {
        m_risk_per_trade_percent = RISK_PER_TRADE_PERCENT;
        m_max_aggregate_risk_percent = MAX_AGGREGATE_RISK_PERCENT;
        m_max_spread_multiplier = MAX_SPREAD_MULTIPLIER;
        m_max_positions = MAX_POSITIONS_TOTAL;
        m_magic_number = MAGIC_NUMBER;
    }

    void Init(double risk_per_trade, double max_aggregate_risk, int max_positions, int magic)
    {
        m_risk_per_trade_percent = risk_per_trade;
        m_max_aggregate_risk_percent = max_aggregate_risk;
        m_max_positions = max_positions;
        m_magic_number = magic;
    }

    //--- Calculate Position Size based on Risk
    RiskCalculation CalculateLotSize(double entry_price, double stop_loss, double balance)
    {
        RiskCalculation rc;
        rc.Reset();

        SymbolInfoCache si = g_market_data.GetSymbolInfo();

        if(!si.is_valid)
        {
            rc.error_message = "Invalid symbol info";
            return rc;
        }

        // Validate prices
        if(entry_price <= 0 || stop_loss <= 0)
        {
            rc.error_message = "Invalid entry or stop loss price";
            return rc;
        }

        // Calculate SL distance
        double sl_distance_price = fabs(entry_price - stop_loss);
        double sl_distance_points = sl_distance_price / si.point;

        if(sl_distance_points <= 0)
        {
            rc.error_message = "Stop loss distance is zero or negative";
            return rc;
        }

        // Check minimum stop distance (broker stop level)
        if(sl_distance_points < si.stop_level)
        {
            rc.error_message = "Stop loss too close: " + DoubleToString(sl_distance_points, 0) +
                              " points, minimum: " + IntegerToString(si.stop_level);
            return rc;
        }

        // Calculate risk amount
        double risk_amount = balance * (m_risk_per_trade_percent / 100.0);

        // Calculate lot size using OrderCalcProfit
        // Profit = (ClosePrice - OpenPrice) * Volume * ContractSize * TickValue / TickSize
        // For SL: Risk = SL_Distance * Volume * ContractSize * TickValue / TickSize
        // Volume = Risk / (SL_Distance * ContractSize * TickValue / TickSize)

        double tick_value_per_lot = si.tick_value * si.contract_size / si.tick_size;
        double risk_per_lot = sl_distance_points * tick_value_per_lot;

        if(risk_per_lot <= 0)
        {
            rc.error_message = "Invalid risk per lot calculation";
            return rc;
        }

        double raw_lot_size = risk_amount / risk_per_lot;

        // Normalize to volume step
        double lot_size = NormalizeDouble(raw_lot_size / si.volume_step, 0) * si.volume_step;

        // Clamp to min/max
        lot_size = MathMax(lot_size, si.volume_min);
        lot_size = MathMin(lot_size, si.volume_max);

        // Final validation with OrderCalcProfit
        double calculated_risk = 0;
        ENUM_ORDER_TYPE order_type = (entry_price > stop_loss) ? ORDER_TYPE_BUY : ORDER_TYPE_SELL;

        // Use OrderCalcProfit for accurate calculation
        double test_profit = 0;
        if(!OrderCalcProfit(order_type, _Symbol, lot_size, entry_price, stop_loss, test_profit))
        {
            rc.error_message = "OrderCalcProfit failed: " + IntegerToString(GetLastError());
            return rc;
        }

        double actual_risk = fabs(test_profit);
        double risk_percent = (actual_risk / balance) * 100.0;

        // Adjust if risk is too high (due to rounding)
        if(risk_percent > m_risk_per_trade_percent * 1.1) // Allow 10% buffer for rounding
        {
            // Reduce lot size
            double adjustment = (m_risk_per_trade_percent / 100.0 * balance) / actual_risk;
            lot_size = NormalizeDouble(lot_size * adjustment / si.volume_step, 0) * si.volume_step;
            lot_size = MathMax(lot_size, si.volume_min);

            // Recalculate
            if(!OrderCalcProfit(order_type, _Symbol, lot_size, entry_price, stop_loss, test_profit))
            {
                rc.error_message = "OrderCalcProfit failed after adjustment";
                return rc;
            }
            actual_risk = fabs(test_profit);
            risk_percent = (actual_risk / balance) * 100.0;
        }

        rc.lot_size = lot_size;
        rc.risk_amount = actual_risk;
        rc.sl_distance_points = sl_distance_points;
        rc.sl_distance_price = sl_distance_price;
        rc.is_valid = true;

        g_logger.Debug("RiskCalc: Entry=" + DoubleToString(entry_price, si.digits) +
                      " SL=" + DoubleToString(stop_loss, si.digits) +
                      " SL_Dist=" + DoubleToString(sl_distance_points, 1) + "pts" +
                      " Lot=" + DoubleToString(lot_size, 2) +
                      " Risk=$" + DoubleToString(actual_risk, 2) +
                      " (" + DoubleToString(risk_percent, 3) + "%)");

        return rc;
    }

    //--- Validate New Position Against Risk Limits
    bool ValidateNewPosition(const SignalInfo &signal, double balance, string &error_msg)
    {
        error_msg = "";

        // Check portfolio capacity
        if(!g_portfolio.CanOpenPosition(signal.direction))
        {
            error_msg = "Portfolio full: " + IntegerToString(g_portfolio.GetTotalPositions()) +
                       "/" + IntegerToString(m_max_positions);
            g_logger.Risk("Entry blocked: " + error_msg);
            return false;
        }

        // Check aggregate risk
        double current_aggregate_risk = g_portfolio.GetAggregateRisk();
        double new_risk_percent = (signal.risk_amount / balance) * 100.0;
        double projected_aggregate = current_aggregate_risk + new_risk_percent;

        if(projected_aggregate > m_max_aggregate_risk_percent)
        {
            error_msg = "Aggregate risk limit: current=" + DoubleToString(current_aggregate_risk, 2) +
                       "% + new=" + DoubleToString(new_risk_percent, 2) +
                       "% = " + DoubleToString(projected_aggregate, 2) +
                       "% > max=" + DoubleToString(m_max_aggregate_risk_percent, 2) + "%";
            g_logger.Risk("Entry blocked: " + error_msg);
            return false;
        }

        // Check signal quality
        if(signal.score < SIGNAL_MIN_SCORE)
        {
            error_msg = "Signal score too low: " + IntegerToString(signal.score) +
                       " < " + IntegerToString(SIGNAL_MIN_SCORE);
            return false;
        }

        // Check spread
        if(SPREAD_CHECK_ENABLED && !g_market_data.IsSpreadNormal())
        {
            error_msg = "Abnormal spread: " + DoubleToString(g_market_data.GetCurrentSpread(), 1) + " points";
            g_logger.Risk("Entry blocked: " + error_msg);
            return false;
        }

        // Check free margin (need enough for margin + risk buffer)
        double required_margin = CalculateRequiredMargin(signal.lot_size, signal.entry_price);
        if(g_account_info.free_margin < required_margin * 2) // 2x buffer
        {
            error_msg = "Insufficient free margin: " + DoubleToString(g_account_info.free_margin, 2) +
                       " < required " + DoubleToString(required_margin * 2, 2);
            g_logger.Risk("Entry blocked: " + error_msg);
            return false;
        }

        // Check duplicate signals
        if(g_portfolio.HasSimilarPosition(signal))
        {
            error_msg = "Similar position already exists (duplicate signal)";
            g_logger.Risk("Entry blocked: " + error_msg);
            return false;
        }

        return true;
    }

    //--- Calculate Required Margin for a Position
    double CalculateRequiredMargin(double volume, double price)
    {
        // Use OrderCalcMargin for accurate calculation
        double margin = 0;
        ENUM_ORDER_TYPE order_type = ORDER_TYPE_BUY; // Same margin for BUY/SELL typically
        if(!OrderCalcMargin(order_type, _Symbol, volume, price, margin))
        {
            // Fallback calculation
            SymbolInfoCache si = g_market_data.GetSymbolInfo();
            long leverage = AccountInfoInteger(ACCOUNT_LEVERAGE);
            if(leverage > 0)
            {
                margin = (volume * si.contract_size * price) / leverage;
            }
            else
            {
                margin = volume * si.contract_size * price * 0.01; // 1% default
            }
        }
        return margin;
    }

    //--- Update Aggregate Risk from Current Positions
    void UpdateAggregateRisk(double balance)
    {
        double total_risk = 0.0;

        for(int i = 0; i < g_portfolio.GetTotalPositions(); i++)
        {
            PositionInfo pos;
            if(g_portfolio.GetPosition(i, pos))
            {
                // Calculate risk to SL for this position
                double sl_distance = fabs(pos.open_price - pos.current_sl);
                if(sl_distance > 0)
                {
                    SymbolInfoCache si = g_market_data.GetSymbolInfo();
                    double sl_points = sl_distance / si.point;
                    double tick_value_per_lot = si.tick_value * si.contract_size / si.tick_size;
                    double position_risk = sl_points * tick_value_per_lot * pos.volume;
                    total_risk += position_risk;
                }
            }
        }

        double aggregate_percent = (balance > 0) ? (total_risk / balance) * 100.0 : 0.0;
        g_portfolio.UpdateAggregateRisk(aggregate_percent);
    }

    //--- Check if Trading Should Be Blocked
    bool IsTradingBlocked(string &reason) const
    {
        reason = "";

        // Check system state
        if(g_system_state == STATE_BLOCKED)
        {
            reason = "System permanently blocked (netting account)";
            return true;
        }

        if(g_system_state == STATE_DATA_INVALID)
        {
            reason = "Invalid or stale market data";
            return true;
        }

        if(g_system_state == STATE_ENTRY_BLOCKED)
        {
            reason = "Entry blocked by conditions (spread, etc.)";
            return true;
        }

        if(g_system_state == STATE_RISK_BLOCKED)
        {
            reason = "Entry blocked by risk limits";
            return true;
        }

        if(g_system_state == STATE_EXECUTION_ERROR)
        {
            reason = "Execution error occurred";
            return true;
        }

        // Check connection
        if(!TerminalInfoInteger(TERMINAL_CONNECTED))
        {
            reason = "Terminal not connected";
            return true;
        }

        // Check if trading allowed
        if(!TerminalInfoInteger(TERMINAL_TRADE_ALLOWED))
        {
            reason = "Trading not allowed in terminal";
            return true;
        }

        // Check EA trading allowed
        if(!MQLInfoInteger(MQL_TRADE_ALLOWED))
        {
            reason = "EA trading not allowed";
            return true;
        }

        return false;
    }

    //--- Getters
    double GetRiskPerTrade() const { return m_risk_per_trade_percent; }
    double GetMaxAggregateRisk() const { return m_max_aggregate_risk_percent; }
    int GetMaxPositions() const { return m_max_positions; }
};

#endif // CALVERT_RISK_GUARDIAN_MQH