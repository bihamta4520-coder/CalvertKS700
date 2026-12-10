//+------------------------------------------------------------------+
//|                                             DemoExecutionGateway.mqh |
//|                        CALVERT GOLD SCALPER                      |
//|           Phase 04: Centralized DEMO-Only Execution Gateway      |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_DEMO_EXECUTION_GATEWAY_MQH
#define CALVERT_DEMO_EXECUTION_GATEWAY_MQH

#include "Config.mqh"
#include "AccountModeValidator.mqh"
#include "MarketData.mqh"
#include "RiskGuardian.mqh"
#include "Logger.mqh"
#include <Trade\Trade.mqh>  // For TRADE_RETCODE_* constants

//--- Forward declarations
class CTrade;
class CMarketDataEngine;
class CRiskGuardian;
class CLogger;

//+------------------------------------------------------------------+
//| Helper: Convert TRADE_RETCODE to string                          |
//+------------------------------------------------------------------+
string TradeRetcodeToString(int retcode)
{
    switch(retcode)
    {
        case TRADE_RETCODE_REQUOTE:           return "REQUOTE";
        case TRADE_RETCODE_DONE:              return "DONE";
        case TRADE_RETCODE_DONE_PARTIAL:      return "DONE_PARTIAL";
        case TRADE_RETCODE_REJECT:            return "REJECT";
        case TRADE_RETCODE_CANCEL:            return "CANCEL";
        case TRADE_RETCODE_PLACED:            return "PLACED";
        case TRADE_RETCODE_ERROR:             return "ERROR";
        case TRADE_RETCODE_TIMEOUT:           return "TIMEOUT";
        case TRADE_RETCODE_INVALID:           return "INVALID";
        case TRADE_RETCODE_INVALID_VOLUME:    return "INVALID_VOLUME";
        case TRADE_RETCODE_INVALID_PRICE:     return "INVALID_PRICE";
        case TRADE_RETCODE_INVALID_STOPS:     return "INVALID_STOPS";
        case TRADE_RETCODE_TRADE_DISABLED:    return "TRADE_DISABLED";
        case TRADE_RETCODE_MARKET_CLOSED:     return "MARKET_CLOSED";
        case TRADE_RETCODE_NO_MONEY:          return "NO_MONEY";
        case TRADE_RETCODE_PRICE_CHANGED:     return "PRICE_CHANGED";
        case TRADE_RETCODE_PRICE_OFF:         return "PRICE_OFF";
        case TRADE_RETCODE_INVALID_EXPIRATION: return "INVALID_EXPIRATION";
        case TRADE_RETCODE_ORDER_CHANGED:     return "ORDER_CHANGED";
        case TRADE_RETCODE_TOO_MANY_REQUESTS: return "TOO_MANY_REQUESTS";
        case TRADE_RETCODE_NO_CHANGES:        return "NO_CHANGES";
        case TRADE_RETCODE_SERVER_DISABLES_AT: return "SERVER_DISABLES_AT";
        case TRADE_RETCODE_CLIENT_DISABLES_AT: return "CLIENT_DISABLES_AT";
        case TRADE_RETCODE_LOCKED:            return "LOCKED";
        case TRADE_RETCODE_FROZEN:            return "FROZEN";
        case TRADE_RETCODE_INVALID_FILL:      return "INVALID_FILL";
        case TRADE_RETCODE_CONNECTION:        return "CONNECTION";
        case TRADE_RETCODE_ONLY_REAL:         return "ONLY_REAL";
        case TRADE_RETCODE_LIMIT_ORDERS:      return "LIMIT_ORDERS";
        case TRADE_RETCODE_LIMIT_VOLUME:      return "LIMIT_VOLUME";
        default:                              return "UNKNOWN(" + IntegerToString(retcode) + ")";
    }
}

//+------------------------------------------------------------------+
//| Pre-Trade Check Result                                           |
//+------------------------------------------------------------------+
struct PreTradeCheckResult
{
    bool        passed;
    string      failure_reason;
    int         return_code;        // MQL5 return code if applicable
    double      margin_required;    // Calculated margin for the trade
    double      free_margin_after;  // Projected free margin after trade

    void Reset()
    {
        passed = false;
        failure_reason = "";
        return_code = 0;
        margin_required = 0.0;
        free_margin_after = 0.0;
    }
};

//+------------------------------------------------------------------+
//| Execution Result                                                 |
//+------------------------------------------------------------------+
struct ExecutionResult
{
    bool        success;
    ulong       order_ticket;       // 0 if failed or simulation
    ulong       position_ticket;    // 0 if failed or simulation
    double      fill_price;
    double      fill_volume;
    string      error_message;
    int         return_code;        // OrderSend return code
    datetime    execution_time;

    void Reset()
    {
        success = false;
        order_ticket = 0;
        position_ticket = 0;
        fill_price = 0.0;
        fill_volume = 0.0;
        error_message = "";
        return_code = 0;
        execution_time = 0;
    }
};

//+------------------------------------------------------------------+
//| DEMO Execution Gateway Class                                     |
//+------------------------------------------------------------------+
class CDemoExecutionGateway
{
private:
    // Dependencies (injected via Init)
    CAccountModeValidator*  m_account_validator;
    CMarketDataEngine*      m_market_data;
    CRiskGuardian*          m_risk_guardian;
    CLogger*                m_logger;
    CTrade*                 m_trade;

    // State tracking
    int                     m_daily_trade_count;
    double                  m_daily_realized_pnl;
    datetime                m_last_reset_day;
    bool                    m_initialized;

    // Statistics
    int                     m_total_executions;
    int                     m_successful_executions;
    int                     m_rejected_pretrade;
    int                     m_rejected_account_mode;
    int                     m_rejected_risk;
    int                     m_partial_fills;
    int                     m_rejected_broker;

public:
    CDemoExecutionGateway()
    {
        m_account_validator = NULL;
        m_market_data = NULL;
        m_risk_guardian = NULL;
        m_logger = NULL;
        m_trade = NULL;
        m_daily_trade_count = 0;
        m_daily_realized_pnl = 0.0;
        m_last_reset_day = 0;
        m_initialized = false;
        m_total_executions = 0;
        m_successful_executions = 0;
        m_rejected_pretrade = 0;
        m_rejected_account_mode = 0;
        m_rejected_risk = 0;
        m_partial_fills = 0;
        m_rejected_broker = 0;
    }

    //+------------------------------------------------------------------+
    //| Initialize with dependencies                                     |
    //+------------------------------------------------------------------+
    void Init(CAccountModeValidator* validator,
              CMarketDataEngine* market_data,
              CRiskGuardian* risk_guardian,
              CLogger* logger,
              CTrade* trade)
    {
        m_account_validator = validator;
        m_market_data = market_data;
        m_risk_guardian = risk_guardian;
        m_logger = logger;
        m_trade = trade;

        ResetDailyCounters();
        m_initialized = true;

        if(m_logger)
        {
            m_logger.Log(LOG_INFO, CAT_SYSTEM, "CDemoExecutionGateway initialized - DEMO ONLY MODE", "Init", __LINE__);
        }
    }

    //+------------------------------------------------------------------+
    //| Main Entry Point: Execute DEMO Trade                            |
    //+------------------------------------------------------------------+
    ExecutionResult ExecuteDemoTrade(ENUM_SIGNAL_DIRECTION direction,
                                      double entry_price,
                                      double stop_loss,
                                      double take_profit,
                                      double lot_size,
                                      string signal_reasoning)
    {
        ExecutionResult result;
        result.Reset();
        result.execution_time = TimeCurrent();
        m_total_executions++;

        // ============================================================
        // GATE 1: DEMO Trading Enabled Check
        // ============================================================
        if(!DEMO_TRADING_ENABLED)
        {
            result.success = false;
            result.error_message = "DEMO_TRADING_ENABLED is false";
            bool r_success = result.success;
            datetime r_time = result.execution_time;
            string r_error = result.error_message;
            ulong r_oticket = result.order_ticket;
            ulong r_pticket = result.position_ticket;
            double r_fprice = result.fill_price;
            double r_fvol = result.fill_volume;
            int r_rcode = result.return_code;
            LogExecution("BLOCKED", r_success, r_time, r_error,
                         r_oticket, r_pticket, r_fprice, r_fvol,
                         r_rcode, "DEMO gateway disabled");
            return result;
        }

        // ============================================================
        // GATE 2: Account Mode Validation (FAIL-CLOSED) - IMMEDIATE REVALIDATION
        // ============================================================
        string account_error = "";
        if(!m_account_validator || !m_account_validator.ValidateNow(account_error))
        {
            m_rejected_account_mode++;
            result.success = false;
            result.error_message = "Account mode validation failed: " + account_error;
            bool r_success = result.success;
            datetime r_time = result.execution_time;
            string r_error = result.error_message;
            ulong r_oticket = result.order_ticket;
            ulong r_pticket = result.position_ticket;
            double r_fprice = result.fill_price;
            double r_fvol = result.fill_volume;
            int r_rcode = result.return_code;
            string log_context = "Account mode: " + account_error;
            LogExecution("REJECTED", r_success, r_time, r_error,
                         r_oticket, r_pticket, r_fprice, r_fvol,
                         r_rcode, log_context);
            return result;
        }

        // ============================================================
        // GATE 3: Comprehensive Pre-Trade Checks
        // ============================================================
        PreTradeCheckResult pretrade;
        pretrade.Reset();

        if(!RunPreTradeChecks(direction, entry_price, stop_loss, take_profit, lot_size, pretrade))
        {
            m_rejected_pretrade++;
            result.success = false;
            result.error_message = "Pre-trade checks failed: " + pretrade.failure_reason;
            result.return_code = pretrade.return_code;
            bool r_success = result.success;
            datetime r_time = result.execution_time;
            string r_error = result.error_message;
            ulong r_oticket = result.order_ticket;
            ulong r_pticket = result.position_ticket;
            double r_fprice = result.fill_price;
            double r_fvol = result.fill_volume;
            int r_rcode = result.return_code;
            string log_context = "Pre-trade: " + pretrade.failure_reason;
            LogExecution("REJECTED", r_success, r_time, r_error,
                         r_oticket, r_pticket, r_fprice, r_fvol,
                         r_rcode, log_context);
            return result;
        }

        // ============================================================
        // GATE 4: Risk Guardian Validation
        // ============================================================
        SignalInfo risk_signal;
        risk_signal.direction = direction;
        risk_signal.entry_price = entry_price;
        risk_signal.stop_loss = stop_loss;
        risk_signal.take_profit = take_profit;
        risk_signal.lot_size = lot_size;
        risk_signal.score = 100;  // Max score for gateway-initiated
        risk_signal.is_valid = true;
        risk_signal.signal_time = TimeCurrent();

        // Calculate risk amount
        double sl_distance = MathAbs(entry_price - stop_loss);
        SymbolInfoCache si = m_market_data.GetSymbolInfo();
        if(si.tick_value > 0 && si.tick_size > 0 && si.point > 0)
        {
            double sl_points = sl_distance / si.point;
            risk_signal.risk_amount = sl_points * si.tick_value * lot_size;
        }
        else
        {
            risk_signal.risk_amount = 100.0 * lot_size; // fallback
        }

        string risk_error = "";
        double equity = AccountInfoDouble(ACCOUNT_EQUITY);  // Return-value version
        if(!m_risk_guardian.ValidateNewPosition(risk_signal,
                                                 equity,
                                                 risk_error))
        {
            m_rejected_risk++;
            result.success = false;
            result.error_message = "Risk Guardian rejected: " + risk_error;
            bool r_success = result.success;
            datetime r_time = result.execution_time;
            string r_error = result.error_message;
            ulong r_oticket = result.order_ticket;
            ulong r_pticket = result.position_ticket;
            double r_fprice = result.fill_price;
            double r_fvol = result.fill_volume;
            int r_rcode = result.return_code;
            string log_context = "Risk: " + risk_error;
            LogExecution("REJECTED", r_success, r_time, r_error,
                         r_oticket, r_pticket, r_fprice, r_fvol,
                         r_rcode, log_context);
            return result;
        }

        // ============================================================
        // GATE 5: Daily Limits Check
        // ============================================================
        if(!CheckDailyLimits(lot_size, pretrade.margin_required))
        {
            result.success = false;
            result.error_message = "Daily limits exceeded (trades or loss)";
            bool r_success = result.success;
            datetime r_time = result.execution_time;
            string r_error = result.error_message;
            ulong r_oticket = result.order_ticket;
            ulong r_pticket = result.position_ticket;
            double r_fprice = result.fill_price;
            double r_fvol = result.fill_volume;
            int r_rcode = result.return_code;
            LogExecution("REJECTED", r_success, r_time, r_error,
                         r_oticket, r_pticket, r_fprice, r_fvol,
                         r_rcode, "Daily limits");
            return result;
        }

        // ============================================================
        // EXECUTE: Real OrderSend via CTrade on DEMO Account
        // ============================================================
        ENUM_ORDER_TYPE order_type = (direction == SIGNAL_BUY) ? ORDER_TYPE_BUY : ORDER_TYPE_SELL;

        // Get current market prices from tick data
        MqlTick current_tick;
        if(!SymbolInfoTick(_Symbol, current_tick))
        {
            result.success = false;
            result.error_message = "Failed to get current tick: " + IntegerToString(GetLastError());
            result.return_code = GetLastError();
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, 0, 0.0, 0.0, result.return_code, "SymbolInfoTick failed");
            return result;
        }

        double market_price = (direction == SIGNAL_BUY) ? current_tick.ask : current_tick.bid;

        // Determine supported filling mode from symbol
        ENUM_ORDER_TYPE_FILLING filling_mode = GetSupportedFillingMode();
        if(filling_mode == ORDER_FILLING_FOK && !IsFillingModeSupported(filling_mode))
        {
            filling_mode = ORDER_FILLING_IOC;
        }

        // Set up CTrade parameters
        if(m_trade)
        {
            m_trade.SetExpertMagicNumber(MAGIC_NUMBER);
            m_trade.SetDeviationInPoints(10);  // 10 points slippage tolerance
            m_trade.SetAsyncMode(false);       // Synchronous for deterministic execution
            m_trade.SetTypeFilling(filling_mode);
        }

        // Build MqlTradeRequest
        MqlTradeRequest request = {};
        request.action = TRADE_ACTION_DEAL;
        request.magic = MAGIC_NUMBER;
        request.symbol = _Symbol;
        request.volume = lot_size;
        request.type = order_type;
        request.price = market_price;
        request.sl = stop_loss;
        request.tp = take_profit;
        request.deviation = 10;
        request.type_filling = filling_mode;
        request.type_time = ORDER_TIME_GTC;
        request.comment = "CALVERT_DEMO";

        // Execute OrderSend
        MqlTradeResult trade_result = {};
        bool send_ok = false;
        if(m_trade)
        {
            send_ok = m_trade.OrderSend(request, trade_result);
        }
        else
        {
            // Fallback direct call if m_trade not initialized
            send_ok = OrderSend(request, trade_result);
        }

        int retcode = (int)trade_result.retcode;
        result.return_code = retcode;

        // Classify execution result
        bool is_filled = (retcode == TRADE_RETCODE_DONE);
        bool is_partial = (retcode == TRADE_RETCODE_DONE_PARTIAL);
        bool is_placed = (retcode == TRADE_RETCODE_PLACED);
        bool is_rejected = !is_filled && !is_partial && !is_placed;

        // Handle position ticket correctly for hedging accounts
        ulong position_ticket = 0;
        if(is_filled || is_partial)
        {
            // For hedging accounts, use DEAL_POSITION_ID from the deal
            // If trade_result.deal > 0, we can get position ID via HistorySelect
            position_ticket = GetPositionTicketFromDeal(trade_result.deal);
            if(position_ticket == 0 && trade_result.deal > 0)
            {
                // Fallback: deal ticket itself for reference
                position_ticket = trade_result.deal;
            }
        }

        if(is_filled)
        {
            result.success = true;
            result.order_ticket = trade_result.order;
            result.position_ticket = position_ticket;
            result.fill_price = trade_result.price;
            result.fill_volume = trade_result.volume;
            result.error_message = "";
            m_successful_executions++;
            m_daily_trade_count++;
        }
        else if(is_partial)
        {
            result.success = true;  // Partial fill is still a success
            result.order_ticket = trade_result.order;
            result.position_ticket = position_ticket;
            result.fill_price = trade_result.price;
            result.fill_volume = trade_result.volume;
            result.error_message = "PARTIAL FILL: " + TradeRetcodeToString(retcode);
            m_successful_executions++;
            m_partial_fills++;
            m_daily_trade_count++;
        }
        else if(is_placed)
        {
            // PLACED means order is pending, not filled - NOT a confirmed position
            result.success = false;
            result.order_ticket = trade_result.order;
            result.position_ticket = 0;
            result.fill_price = 0.0;
            result.fill_volume = 0.0;
            result.error_message = "ORDER PLACED (not filled): " + TradeRetcodeToString(retcode);
            m_rejected_broker++;
        }
        else
        {
            // All other return codes are rejections/failures
            result.success = false;
            result.order_ticket = trade_result.order;
            result.position_ticket = 0;
            result.fill_price = 0.0;
            result.fill_volume = 0.0;
            result.error_message = "OrderSend failed: " + TradeRetcodeToString(retcode) +
                                   " | Requested: vol=" + DoubleToString(lot_size, 2) +
                                   " price=" + DoubleToString(market_price, 5) +
                                   " SL=" + DoubleToString(stop_loss, 5) +
                                   " TP=" + DoubleToString(take_profit, 5);
            m_rejected_broker++;
        }

        // Log execution with full details
        bool r_success = result.success;
        datetime r_time = result.execution_time;
        string r_error = result.error_message;
        ulong r_oticket = result.order_ticket;
        ulong r_pticket = result.position_ticket;
        double r_fprice = result.fill_price;
        double r_fvol = result.fill_volume;
        int r_rcode = result.return_code;
        string log_action = is_filled ? "FILLED" : (is_partial ? "PARTIAL" : (is_placed ? "PLACED" : "REJECTED"));
        string log_context = signal_reasoning + " | RetCode=" + TradeRetcodeToString(retcode) +
                             " | ReqVol=" + DoubleToString(lot_size, 2) + " ExeVol=" + DoubleToString(result.fill_volume, 2) +
                             " ReqPrice=" + DoubleToString(market_price, 5) + " ExePrice=" + DoubleToString(result.fill_price, 5);
        LogExecution(log_action, r_success, r_time, r_error,
                     r_oticket, r_pticket, r_fprice, r_fvol,
                     r_rcode, log_context);

        return result;
    }

    //+------------------------------------------------------------------+
    //| Get supported filling mode for the symbol                        |
    //+------------------------------------------------------------------+
    ENUM_ORDER_TYPE_FILLING GetSupportedFillingMode()
    {
        long filling_modes = 0;
        if(SymbolInfoInteger(_Symbol, SYMBOL_FILLING_MODE, filling_modes))
        {
            // Prefer FOK, then IOC, then RETURN
            if((filling_modes & ORDER_FILLING_FOK) != 0) return ORDER_FILLING_FOK;
            if((filling_modes & ORDER_FILLING_IOC) != 0) return ORDER_FILLING_IOC;
            if((filling_modes & ORDER_FILLING_RETURN) != 0) return ORDER_FILLING_RETURN;
        }
        // Default fallback
        return ORDER_FILLING_FOK;
    }

    //+------------------------------------------------------------------+
    //| Check if filling mode is supported                               |
    //+------------------------------------------------------------------+
    bool IsFillingModeSupported(ENUM_ORDER_TYPE_FILLING mode)
    {
        long filling_modes = 0;
        if(SymbolInfoInteger(_Symbol, SYMBOL_FILLING_MODE, filling_modes))
        {
            return (filling_modes & mode) != 0;
        }
        return false;
    }

    //+------------------------------------------------------------------+
    //| Get position ticket from deal (hedging account compatible)      |
    //+------------------------------------------------------------------+
    ulong GetPositionTicketFromDeal(ulong deal_ticket)
    {
        if(deal_ticket == 0) return 0;

        // Select the deal in history - use recent history range
        datetime to_date = TimeCurrent();
        datetime from_date = to_date - 86400;  // Last 24 hours
        if(HistorySelect(from_date, to_date))
        {
            ulong deal_type = HistoryDealGetInteger(deal_ticket, DEAL_TYPE);
            if(deal_type == DEAL_TYPE_BUY || deal_type == DEAL_TYPE_SELL)
            {
                long position_id = HistoryDealGetInteger(deal_ticket, DEAL_POSITION_ID);
                if(position_id > 0)
                {
                    return (ulong)position_id;
                }
            }
        }
        return 0;
    }

    //+------------------------------------------------------------------+
    //| Comprehensive Pre-Trade Validation Checks                        |
    //+------------------------------------------------------------------+
    bool RunPreTradeChecks(ENUM_SIGNAL_DIRECTION direction,
                           double entry_price,
                           double stop_loss,
                           double take_profit,
                           double lot_size,
                           PreTradeCheckResult &result)
    {
        result.Reset();
        SymbolInfoCache si = m_market_data.GetSymbolInfo();
        string symbol_name = _Symbol;  // Use predefined _Symbol

        // ---- Check 1: Symbol Trading Permissions ----
        if(PRETRADE_CHECK_SYMBOL_PERMISSIONS)
        {
            long trade_mode = 0;
            if(!SymbolInfoInteger(symbol_name, SYMBOL_TRADE_MODE, trade_mode))
            {
                result.failure_reason = "Cannot read SYMBOL_TRADE_MODE";
                result.return_code = GetLastError();
                return false;
            }
            if(trade_mode == SYMBOL_TRADE_MODE_DISABLED)
            {
                result.failure_reason = "Symbol trading disabled by broker";
                return false;
            }
            if(trade_mode == SYMBOL_TRADE_MODE_CLOSEONLY)
            {
                result.failure_reason = "Symbol close-only mode";
                return false;
            }
        }

        // ---- Check 2: Volume Limits ----
        if(PRETRADE_CHECK_VOLUME_LIMITS)
        {
            double volume_min = 0, volume_max = 0, volume_step = 0;
            SymbolInfoDouble(symbol_name, SYMBOL_VOLUME_MIN, volume_min);
            SymbolInfoDouble(symbol_name, SYMBOL_VOLUME_MAX, volume_max);
            SymbolInfoDouble(symbol_name, SYMBOL_VOLUME_STEP, volume_step);

            if(lot_size < volume_min)
            {
                result.failure_reason = "Volume below minimum: " + DoubleToString(lot_size, 2) +
                                       " < " + DoubleToString(volume_min, 2);
                return false;
            }
            if(lot_size > volume_max)
            {
                result.failure_reason = "Volume above maximum: " + DoubleToString(lot_size, 2) +
                                       " > " + DoubleToString(volume_max, 2);
                return false;
            }
            if(volume_step > 0 && MathAbs(lot_size - MathRound(lot_size / volume_step) * volume_step) > 0.00001)
            {
                result.failure_reason = "Volume not aligned to step: " + DoubleToString(lot_size, 2) +
                                       " step=" + DoubleToString(volume_step, 2);
                return false;
            }
            // DEMO-specific max volume
            if(lot_size > DEMO_MAX_VOLUME_PER_TRADE)
            {
                result.failure_reason = "DEMO volume limit exceeded: " + DoubleToString(lot_size, 2) +
                                       " > " + DoubleToString(DEMO_MAX_VOLUME_PER_TRADE, 2);
                return false;
            }
        }

        // ---- Check 3: Tick Size Alignment ----
        if(PRETRADE_CHECK_TICK_SIZE)
        {
            double tick_size = si.tick_size;
            if(tick_size > 0)
            {
                // Check SL/TP align to tick size
                if(!IsPriceAligned(stop_loss, tick_size))
                {
                    result.failure_reason = "Stop Loss not aligned to tick size: " +
                                           DoubleToString(stop_loss, 5) + " tick=" + DoubleToString(tick_size, 5);
                    return false;
                }
                if(!IsPriceAligned(take_profit, tick_size))
                {
                    result.failure_reason = "Take Profit not aligned to tick size: " +
                                           DoubleToString(take_profit, 5) + " tick=" + DoubleToString(tick_size, 5);
                    return false;
                }
                if(!IsPriceAligned(entry_price, tick_size))
                {
                    result.failure_reason = "Entry price not aligned to tick size: " +
                                           DoubleToString(entry_price, 5) + " tick=" + DoubleToString(tick_size, 5);
                    return false;
                }
            }
        }

        // ---- Check 4: Stop Level (Minimum Distance) ----
        if(PRETRADE_CHECK_STOP_LEVEL)
        {
            long stop_level_points = si.stop_level;
            double stop_level_price = stop_level_points * si.point;

            double current_price = (direction == SIGNAL_BUY) ? si.ask : si.bid;

            // SL distance from current price
            double sl_distance = MathAbs(current_price - stop_loss);
            if(sl_distance < stop_level_price)
            {
                result.failure_reason = "Stop Loss too close to market: " +
                                       DoubleToString(sl_distance, 5) + " < " +
                                       DoubleToString(stop_level_price, 5) + " (stop_level=" +
                                       IntegerToString(stop_level_points) + " pts)";
                return false;
            }

            // TP distance from current price
            double tp_distance = MathAbs(take_profit - current_price);
            if(tp_distance < stop_level_price)
            {
                result.failure_reason = "Take Profit too close to market: " +
                                       DoubleToString(tp_distance, 5) + " < " +
                                       DoubleToString(stop_level_price, 5);
                return false;
            }
        }

        // ---- Check 5: Freeze Level ----
        if(PRETRADE_CHECK_FREEZE_LEVEL)
        {
            long freeze_level_points = 0;
            if(!SymbolInfoInteger(symbol_name, SYMBOL_TRADE_FREEZE_LEVEL, freeze_level_points))
                freeze_level_points = 0;
            double freeze_level_price = freeze_level_points * si.point;

            if(freeze_level_price > 0)
            {
                double current_price = (direction == SIGNAL_BUY) ? si.ask : si.bid;

                // Cannot modify SL/TP within freeze level of current price
                // For new orders, check SL/TP not within freeze level
                double sl_distance = MathAbs(current_price - stop_loss);
                double tp_distance = MathAbs(take_profit - current_price);

                if(sl_distance < freeze_level_price || tp_distance < freeze_level_price)
                {
                    result.failure_reason = "SL/TP within freeze level: freeze=" +
                                           DoubleToString(freeze_level_price, 5) +
                                           " sl_dist=" + DoubleToString(sl_distance, 5) +
                                           " tp_dist=" + DoubleToString(tp_distance, 5);
                    return false;
                }
            }
        }

        // ---- Check 6: SL/TP Validity (Direction Logic) ----
        if(PRETRADE_CHECK_SL_TP_VALIDITY)
        {
            if(direction == SIGNAL_BUY)
            {
                // BUY: SL < Entry < TP
                if(!(stop_loss < entry_price && entry_price < take_profit))
                {
                    result.failure_reason = "Invalid BUY SL/TP logic: SL=" + DoubleToString(stop_loss, 5) +
                                           " Entry=" + DoubleToString(entry_price, 5) +
                                           " TP=" + DoubleToString(take_profit, 5) +
                                           " (require SL < Entry < TP)";
                    return false;
                }
            }
            else
            {
                // SELL: TP < Entry < SL
                if(!(take_profit < entry_price && entry_price < stop_loss))
                {
                    result.failure_reason = "Invalid SELL SL/TP logic: TP=" + DoubleToString(take_profit, 5) +
                                           " Entry=" + DoubleToString(entry_price, 5) +
                                           " SL=" + DoubleToString(stop_loss, 5) +
                                           " (require TP < Entry < SL)";
                    return false;
                }
            }

            // All prices must be positive
            if(entry_price <= 0 || stop_loss <= 0 || take_profit <= 0)
            {
                result.failure_reason = "Non-positive price: Entry=" + DoubleToString(entry_price, 5) +
                                       " SL=" + DoubleToString(stop_loss, 5) +
                                       " TP=" + DoubleToString(take_profit, 5);
                return false;
            }
        }

        // ---- Check 7: Margin Requirements ----
        if(PRETRADE_CHECK_MARGIN)
        {
            double margin_required = 0.0;
            // Use MQL5 OrderCalcMargin for accurate calculation (return-value version)
            ENUM_ORDER_TYPE order_type = (direction == SIGNAL_BUY) ? ORDER_TYPE_BUY : ORDER_TYPE_SELL;

            bool margin_ok = OrderCalcMargin(order_type, symbol_name, lot_size, entry_price, margin_required);
            if(!margin_ok || margin_required <= 0)
            {
                result.failure_reason = "OrderCalcMargin failed: " + IntegerToString(GetLastError());
                result.return_code = GetLastError();
                return false;
            }

            result.margin_required = margin_required;

            // Check free margin
            double free_margin = AccountInfoDouble(ACCOUNT_MARGIN_FREE);
            result.free_margin_after = free_margin - margin_required;

            if(result.free_margin_after < 0)
            {
                result.failure_reason = "Insufficient margin: required=" + DoubleToString(margin_required, 2) +
                                       " free=" + DoubleToString(free_margin, 2) +
                                       " after=" + DoubleToString(result.free_margin_after, 2);
                return false;
            }

            // Check margin level after trade
            double equity = AccountInfoDouble(ACCOUNT_EQUITY);
            double used_margin = AccountInfoDouble(ACCOUNT_MARGIN);
            double new_margin = used_margin + margin_required;
            double new_margin_level = (new_margin > 0) ? (equity / new_margin * 100.0) : 500.0;

            double margin_call = AccountInfoDouble(ACCOUNT_MARGIN_SO_CALL);

            if(new_margin_level < margin_call)
            {
                result.failure_reason = "Margin level would breach margin call: " +
                                       DoubleToString(new_margin_level, 1) + "% < " +
                                       DoubleToString(margin_call, 1) + "%";
                return false;
            }
        }

        // ---- Check 8: Return Code Validation (Simulated) ----
        if(PRETRADE_CHECK_RETURN_CODES)
        {
            // In simulation, we validate that our parameters would produce valid return codes
            // Actual return codes checked after OrderSend in live mode
            // Here we do parameter validation that prevents known error codes

            // Check for common error conditions
            if(lot_size <= 0)
            {
                result.failure_reason = "Invalid volume (<= 0)";
                result.return_code = TRADE_RETCODE_INVALID_VOLUME;
                return false;
            }

            if(!MathIsValidNumber(entry_price) || !MathIsValidNumber(stop_loss) || !MathIsValidNumber(take_profit))
            {
                result.failure_reason = "Invalid price (NaN/Inf)";
                result.return_code = TRADE_RETCODE_INVALID_PRICE;
                return false;
            }
        }

        // All checks passed
        result.passed = true;
        return true;
    }

    //+------------------------------------------------------------------+
    //| Helper: Check price alignment to tick size                       |
    //+------------------------------------------------------------------+
    bool IsPriceAligned(double price, double tick_size)
    {
        if(tick_size <= 0) return true;
        double remainder = MathMod(price, tick_size);
        return (remainder < 0.0000001 || MathAbs(remainder - tick_size) < 0.0000001);
    }

    //+------------------------------------------------------------------+
    //| Daily Limits Check                                               |
    //+------------------------------------------------------------------+
    bool CheckDailyLimits(double lot_size, double margin_required)
    {
        // Reset daily counters if new day
        datetime today = TimeCurrent();
        MqlDateTime today_dt, last_dt;
        TimeToStruct(today, today_dt);
        TimeToStruct(m_last_reset_day, last_dt);
        if(today_dt.day_of_week != last_dt.day_of_week || m_last_reset_day == 0)
        {
            ResetDailyCounters();
        }

        // Check trade count
        if(m_daily_trade_count >= DEMO_MAX_DAILY_TRADES)
        {
            return false;
        }

        // Check daily loss limit (simplified - uses realized P&L)
        double equity = AccountInfoDouble(ACCOUNT_EQUITY);
        double balance = AccountInfoDouble(ACCOUNT_BALANCE);
        double daily_loss_pct = (balance > 0) ? ((balance - equity) / balance * 100.0) : 0.0;

        if(daily_loss_pct >= DEMO_MAX_DAILY_LOSS_PCT)
        {
            return false;
        }

        return true;
    }

    //+------------------------------------------------------------------+
    //| Reset Daily Counters                                             |
    //+------------------------------------------------------------------+
    void ResetDailyCounters()
    {
        m_daily_trade_count = 0;
        m_daily_realized_pnl = 0.0;
        m_last_reset_day = TimeCurrent();
    }

    //+------------------------------------------------------------------+
    //| Logging                                                          |
    //+------------------------------------------------------------------+
    void LogExecution(string action, bool success, datetime exec_time, string error_message,
                      ulong order_ticket, ulong position_ticket, double fill_price, double fill_volume,
                      int return_code, string context)
    {
        if(!m_logger) return;

        ENUM_LOG_LEVEL level = success ? LOG_INFO : LOG_WARNING;
        m_logger.Log(level, CAT_EXECUTION, "═══════════════════════════════════════════════════════════");
        m_logger.Log(level, CAT_EXECUTION, "DEMO GATEWAY: " + action, context);
        m_logger.Log(level, CAT_EXECUTION, "  Time: " + TimeToString(exec_time, TIME_DATE | TIME_SECONDS));
        m_logger.Log(level, CAT_EXECUTION, "  Success: " + (success ? "YES" : "NO"));

        if(success)
        {
            m_logger.Log(level, CAT_EXECUTION, "  Order Ticket: " + IntegerToString(order_ticket));
            m_logger.Log(level, CAT_EXECUTION, "  Position Ticket: " + IntegerToString(position_ticket));
            m_logger.Log(level, CAT_EXECUTION, "  Fill Price: " + DoubleToString(fill_price, 5));
            m_logger.Log(level, CAT_EXECUTION, "  Fill Volume: " + DoubleToString(fill_volume, 2));
        }
        else
        {
            m_logger.Log(level, CAT_EXECUTION, "  Error: " + error_message);
            m_logger.Log(level, CAT_EXECUTION, "  Return Code: " + IntegerToString(return_code));
        }

        m_logger.Log(level, CAT_EXECUTION, "  Daily Trades: " + IntegerToString(m_daily_trade_count) + "/" + IntegerToString(DEMO_MAX_DAILY_TRADES));
        m_logger.Log(level, CAT_EXECUTION, "═══════════════════════════════════════════════════════════");
    }

    //+------------------------------------------------------------------+
    //| Statistics Getters                                               |
    //+------------------------------------------------------------------+
    int GetTotalExecutions() const { return m_total_executions; }
    int GetSuccessfulExecutions() const { return m_successful_executions; }
    int GetRejectedPretrade() const { return m_rejected_pretrade; }
    int GetRejectedAccountMode() const { return m_rejected_account_mode; }
    int GetRejectedRisk() const { return m_rejected_risk; }
    int GetDailyTradeCount() const { return m_daily_trade_count; }
    bool IsInitialized() const { return m_initialized; }

    //+------------------------------------------------------------------+
    //| Close DEMO Position (Same Validation Gates)                      |
    //+------------------------------------------------------------------+
    ExecutionResult CloseDemoPosition(ulong position_ticket, string reason)
    {
        ExecutionResult result;
        result.Reset();
        result.execution_time = TimeCurrent();
        m_total_executions++;

        // Gate 1: DEMO Trading Enabled Check
        if(!DEMO_TRADING_ENABLED)
        {
            result.success = false;
            result.error_message = "DEMO_TRADING_ENABLED is false";
            LogExecution("BLOCKED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, 0, "DEMO gateway disabled: " + reason);
            return result;
        }

        // Gate 2: Account Mode Validation (IMMEDIATE REVALIDATION)
        string account_error = "";
        if(!m_account_validator || !m_account_validator.ValidateNow(account_error))
        {
            m_rejected_account_mode++;
            result.success = false;
            result.error_message = "Account mode validation failed: " + account_error;
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, 0, "Account mode: " + account_error + " | " + reason);
            return result;
        }

        // Verify position exists and is ours
        if(!PositionSelectByTicket(position_ticket))
        {
            result.success = false;
            result.error_message = "Position not found: " + IntegerToString(position_ticket);
            result.return_code = GetLastError();
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, result.return_code, "PositionSelectByTicket failed: " + reason);
            return result;
        }

        long pos_magic = PositionGetInteger(POSITION_MAGIC);
        if(pos_magic != MAGIC_NUMBER)
        {
            result.success = false;
            result.error_message = "Position magic mismatch: " + IntegerToString(pos_magic) + " != " + IntegerToString(MAGIC_NUMBER);
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, 10016, "Magic mismatch: " + reason);
            return result;
        }

        double pos_volume = PositionGetDouble(POSITION_VOLUME);
        ENUM_POSITION_TYPE pos_type = (ENUM_POSITION_TYPE)PositionGetInteger(POSITION_TYPE);

        // Get current market prices
        MqlTick current_tick;
        if(!SymbolInfoTick(_Symbol, current_tick))
        {
            result.success = false;
            result.error_message = "Failed to get current tick: " + IntegerToString(GetLastError());
            result.return_code = GetLastError();
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, result.return_code, "SymbolInfoTick failed: " + reason);
            return result;
        }

        double close_price = (pos_type == POSITION_TYPE_BUY) ? current_tick.bid : current_tick.ask;

        // Determine supported filling mode
        ENUM_ORDER_TYPE_FILLING filling_mode = GetSupportedFillingMode();

        // Set up CTrade
        if(m_trade)
        {
            m_trade.SetExpertMagicNumber(MAGIC_NUMBER);
            m_trade.SetDeviationInPoints(10);
            m_trade.SetAsyncMode(false);
            m_trade.SetTypeFilling(filling_mode);
        }

        // Build close request
        MqlTradeRequest request = {};
        request.action = TRADE_ACTION_DEAL;
        request.magic = MAGIC_NUMBER;
        request.symbol = _Symbol;
        request.volume = pos_volume;
        request.type = (pos_type == POSITION_TYPE_BUY) ? ORDER_TYPE_SELL : ORDER_TYPE_BUY;
        request.position = position_ticket;
        request.price = close_price;
        request.deviation = 10;
        request.type_filling = filling_mode;
        request.type_time = ORDER_TIME_GTC;
        request.comment = "CALVERT_DEMO_CLOSE";

        // Execute
        MqlTradeResult trade_result = {};
        bool send_ok = false;
        if(m_trade)
        {
            send_ok = m_trade.OrderSend(request, trade_result);
        }
        else
        {
            send_ok = OrderSend(request, trade_result);
        }

        int retcode = (int)trade_result.retcode;
        result.return_code = retcode;

        bool is_filled = (retcode == TRADE_RETCODE_DONE);
        bool is_partial = (retcode == TRADE_RETCODE_DONE_PARTIAL);

        if(is_filled || is_partial)
        {
            result.success = true;
            result.order_ticket = trade_result.order;
            result.position_ticket = position_ticket;
            result.fill_price = trade_result.price;
            result.fill_volume = trade_result.volume;
            result.error_message = is_partial ? "PARTIAL CLOSE: " + TradeRetcodeToString(retcode) : "";
            m_successful_executions++;
            if(is_partial) m_partial_fills++;
        }
        else
        {
            result.success = false;
            result.order_ticket = trade_result.order;
            result.position_ticket = 0;
            result.fill_price = 0.0;
            result.fill_volume = 0.0;
            result.error_message = "Close failed: " + TradeRetcodeToString(retcode);
            m_rejected_broker++;
        }

        LogExecution(is_filled ? "CLOSED" : (is_partial ? "PARTIAL_CLOSE" : "CLOSE_REJECTED"),
                     result.success, result.execution_time, result.error_message,
                     result.order_ticket, result.position_ticket, result.fill_price, result.fill_volume,
                     result.return_code, reason + " | RetCode=" + TradeRetcodeToString(retcode));

        return result;
    }

    //+------------------------------------------------------------------+
    //| Modify DEMO Position SL/TP (Same Validation Gates)               |
    //+------------------------------------------------------------------+
    ExecutionResult ModifyDemoPosition(ulong position_ticket,
                                        double new_stop_loss,
                                        double new_take_profit,
                                        string reason)
    {
        ExecutionResult result;
        result.Reset();
        result.execution_time = TimeCurrent();
        m_total_executions++;

        // Gate 1: DEMO Trading Enabled Check
        if(!DEMO_TRADING_ENABLED)
        {
            result.success = false;
            result.error_message = "DEMO_TRADING_ENABLED is false";
            LogExecution("BLOCKED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, 0, "DEMO gateway disabled: " + reason);
            return result;
        }

        // Gate 2: Account Mode Validation (IMMEDIATE REVALIDATION)
        string account_error = "";
        if(!m_account_validator || !m_account_validator.ValidateNow(account_error))
        {
            m_rejected_account_mode++;
            result.success = false;
            result.error_message = "Account mode validation failed: " + account_error;
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, 0, "Account mode: " + account_error + " | " + reason);
            return result;
        }

        // Verify position exists and is ours
        if(!PositionSelectByTicket(position_ticket))
        {
            result.success = false;
            result.error_message = "Position not found: " + IntegerToString(position_ticket);
            result.return_code = GetLastError();
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, result.return_code, "PositionSelectByTicket failed: " + reason);
            return result;
        }

        long pos_magic = PositionGetInteger(POSITION_MAGIC);
        if(pos_magic != MAGIC_NUMBER)
        {
            result.success = false;
            result.error_message = "Position magic mismatch: " + IntegerToString(pos_magic) + " != " + IntegerToString(MAGIC_NUMBER);
            LogExecution("REJECTED", false, result.execution_time, result.error_message,
                         0, position_ticket, 0.0, 0.0, 10016, "Magic mismatch: " + reason);
            return result;
        }

        double pos_volume = PositionGetDouble(POSITION_VOLUME);
        ENUM_POSITION_TYPE pos_type = (ENUM_POSITION_TYPE)PositionGetInteger(POSITION_TYPE);
        double open_price = PositionGetDouble(POSITION_PRICE_OPEN);
        double current_sl = PositionGetDouble(POSITION_SL);
        double current_tp = PositionGetDouble(POSITION_TP);

        // Validate new SL/TP
        if(new_stop_loss > 0 && new_take_profit > 0)
        {
            if(pos_type == POSITION_TYPE_BUY)
            {
                if(!(new_stop_loss < open_price && open_price < new_take_profit))
                {
                    result.success = false;
                    result.error_message = "Invalid BUY SL/TP: require SL < Open < TP";
                    LogExecution("REJECTED", false, result.execution_time, result.error_message,
                                 0, position_ticket, 0.0, 0.0, TRADE_RETCODE_INVALID_STOPS, reason);
                    return result;
                }
            }
            else
            {
                if(!(new_take_profit < open_price && open_price < new_stop_loss))
                {
                    result.success = false;
                    result.error_message = "Invalid SELL SL/TP: require TP < Open < SL";
                    LogExecution("REJECTED", false, result.execution_time, result.error_message,
                                 0, position_ticket, 0.0, 0.0, TRADE_RETCODE_INVALID_STOPS, reason);
                    return result;
                }
            }
        }
        else if(new_stop_loss > 0)
        {
            if(pos_type == POSITION_TYPE_BUY && !(new_stop_loss < open_price))
            {
                result.success = false;
                result.error_message = "Invalid BUY SL: require SL < Open";
                LogExecution("REJECTED", false, result.execution_time, result.error_message,
                             0, position_ticket, 0.0, 0.0, 10017, reason);
                return result;
            }
            else if(pos_type == POSITION_TYPE_SELL && !(new_stop_loss > open_price))
            {
                result.success = false;
                result.error_message = "Invalid SELL SL: require SL > Open";
                LogExecution("REJECTED", false, result.execution_time, result.error_message,
                             0, position_ticket, 0.0, 0.0, 10017, reason);
                return result;
            }
        }
        else if(new_take_profit > 0)
        {
            if(pos_type == POSITION_TYPE_BUY && !(new_take_profit > open_price))
            {
                result.success = false;
                result.error_message = "Invalid BUY TP: require TP > Open";
                LogExecution("REJECTED", false, result.execution_time, result.error_message,
                             0, position_ticket, 0.0, 0.0, 10017, reason);
                return result;
            }
            else if(pos_type == POSITION_TYPE_SELL && !(new_take_profit < open_price))
            {
                result.success = false;
                result.error_message = "Invalid SELL TP: require TP < Open";
                LogExecution("REJECTED", false, result.execution_time, result.error_message,
                             0, position_ticket, 0.0, 0.0, 10017, reason);
                return result;
            }
        }

        // Check stop level and freeze level
        SymbolInfoCache si = m_market_data.GetSymbolInfo();
        double current_price = (pos_type == POSITION_TYPE_BUY) ? si.ask : si.bid;
        long stop_level_points = si.stop_level;
        double stop_level_price = stop_level_points * si.point;

        if(new_stop_loss > 0)
        {
            double sl_distance = MathAbs(current_price - new_stop_loss);
            if(sl_distance < stop_level_price)
            {
                result.success = false;
                result.error_message = "New SL within stop level";
                LogExecution("REJECTED", false, result.execution_time, result.error_message,
                             0, position_ticket, 0.0, 0.0, 10017, reason);
                return result;
            }
        }
        if(new_take_profit > 0)
        {
            double tp_distance = MathAbs(new_take_profit - current_price);
            if(tp_distance < stop_level_price)
            {
                result.success = false;
                result.error_message = "New TP within stop level";
                LogExecution("REJECTED", false, result.execution_time, result.error_message,
                             0, position_ticket, 0.0, 0.0, 10017, reason);
                return result;
            }
        }

        // Check freeze level
        long freeze_level_points = 0;
        SymbolInfoInteger(_Symbol, SYMBOL_TRADE_FREEZE_LEVEL, freeze_level_points);
        double freeze_level_price = freeze_level_points * si.point;
        if(freeze_level_price > 0)
        {
            if(new_stop_loss > 0)
            {
                double sl_distance = MathAbs(current_price - new_stop_loss);
                if(sl_distance < freeze_level_price)
                {
                    result.success = false;
                    result.error_message = "New SL within freeze level";
                    LogExecution("REJECTED", false, result.execution_time, result.error_message,
                                 0, position_ticket, 0.0, 0.0, 10018, reason);
                    return result;
                }
            }
            if(new_take_profit > 0)
            {
                double tp_distance = MathAbs(new_take_profit - current_price);
                if(tp_distance < freeze_level_price)
                {
                    result.success = false;
                    result.error_message = "New TP within freeze level";
                    LogExecution("REJECTED", false, result.execution_time, result.error_message,
                                 0, position_ticket, 0.0, 0.0, 10018, reason);
                    return result;
                }
            }
        }

        // Set up CTrade
        if(m_trade)
        {
            m_trade.SetExpertMagicNumber(MAGIC_NUMBER);
            m_trade.SetDeviationInPoints(10);
            m_trade.SetAsyncMode(false);
        }

        // Build modify request
        MqlTradeRequest request = {};
        request.action = TRADE_ACTION_SLTP;
        request.magic = MAGIC_NUMBER;
        request.symbol = _Symbol;
        request.position = position_ticket;
        request.sl = new_stop_loss > 0 ? new_stop_loss : current_sl;
        request.tp = new_take_profit > 0 ? new_take_profit : current_tp;
        request.deviation = 10;
        request.type_time = ORDER_TIME_GTC;
        request.comment = "CALVERT_DEMO_MODIFY";

        // Execute
        MqlTradeResult trade_result = {};
        bool send_ok = false;
        if(m_trade)
        {
            send_ok = m_trade.OrderSend(request, trade_result);
        }
        else
        {
            send_ok = OrderSend(request, trade_result);
        }

        int retcode = (int)trade_result.retcode;
        result.return_code = retcode;

        bool is_modified = (retcode == TRADE_RETCODE_DONE);

        if(is_modified)
        {
            result.success = true;
            result.order_ticket = trade_result.order;
            result.position_ticket = position_ticket;
            result.fill_price = trade_result.price;
            result.fill_volume = pos_volume;
            result.error_message = "";
            m_successful_executions++;
        }
        else
        {
            result.success = false;
            result.order_ticket = trade_result.order;
            result.position_ticket = 0;
            result.fill_price = 0.0;
            result.fill_volume = 0.0;
            result.error_message = "Modify failed: " + TradeRetcodeToString(retcode);
            m_rejected_broker++;
        }

        LogExecution(is_modified ? "MODIFIED" : "MODIFY_REJECTED",
                     result.success, result.execution_time, result.error_message,
                     result.order_ticket, result.position_ticket, result.fill_price, result.fill_volume,
                     result.return_code, reason + " | SL=" + DoubleToString(request.sl, 5) + " TP=" + DoubleToString(request.tp, 5));

        return result;
    }
};

#endif // CALVERT_DEMO_EXECUTION_GATEWAY_MQH