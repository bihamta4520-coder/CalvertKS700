//+------------------------------------------------------------------+
//|                                              MockDemoExecutionGateway.mqh |
//|                        CALVERT GOLD SCALPER                      |
//|              Phase 04: Mock for DEMO Gateway Testing             |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Demo Enablement"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockAccountInfo.mqh"
#include "MockMarketData.mqh"
#include "MockRiskGuardian.mqh"
#include "MockTime.mqh"

//--- Self-contained mock structures
struct MockExecutionResult
{
    bool        success;
    ulong       order_ticket;
    ulong       position_ticket;
    double      fill_price;
    double      fill_volume;
    string      error_message;
    int         return_code;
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

struct MockPreTradeResult
{
    bool        passed;
    string      failure_reason;
    int         return_code;
    double      margin_required;
    double      free_margin_after;

    void Reset()
    {
        passed = false;
        failure_reason = "";
        return_code = 0;
        margin_required = 0.0;
        free_margin_after = 0.0;
    }
};

//--- Forward declaration
class MockAccountModeValidator;

class MockDemoExecutionGateway
{
private:
    MockAccountModeValidator*   m_account_validator;
    MockMarketData*             m_market_data;
    MockRiskGuardian*           m_risk_guardian;

    // Controllable state for testing
    bool                        m_gateway_enabled;
    bool                        m_simulate_success;
    string                      m_forced_error;
    int                         m_forced_return_code;

    // Statistics
    int                         m_total_calls;
    int                         m_success_count;
    int                         m_reject_account_mode;
    int                         m_reject_pretrade;
    int                         m_reject_risk;
    int                         m_reject_daily_limits;

    // Daily limits simulation
    int                         m_daily_trade_count;
    double                      m_daily_loss_pct;

public:
    MockDemoExecutionGateway()
    {
        m_account_validator = NULL;
        m_market_data = NULL;
        m_risk_guardian = NULL;
        m_gateway_enabled = true;
        m_simulate_success = true;
        m_forced_error = "";
        m_forced_return_code = 0;
        m_total_calls = 0;
        m_success_count = 0;
        m_reject_account_mode = 0;
        m_reject_pretrade = 0;
        m_reject_risk = 0;
        m_reject_daily_limits = 0;
        m_daily_trade_count = 0;
        m_daily_loss_pct = 0.0;
    }

    void SetDependencies(MockAccountModeValidator* validator,
                         MockMarketData* market_data,
                         MockRiskGuardian* risk_guardian)
    {
        m_account_validator = validator;
        m_market_data = market_data;
        m_risk_guardian = risk_guardian;
    }

    // Test control
    void SetGatewayEnabled(bool enabled) { m_gateway_enabled = enabled; }
    void SetSimulateSuccess(bool success) { m_simulate_success = success; }
    void SetForcedError(string error, int code = 0)
    {
        m_forced_error = error;
        m_forced_return_code = code;
    }
    void SetDailyCounters(int trades, double loss_pct)
    {
        m_daily_trade_count = trades;
        m_daily_loss_pct = loss_pct;
    }
    void SetAccountValidator(MockAccountModeValidator* v) { m_account_validator = v; }

    // Main execution method (mirrors CDemoExecutionGateway)
    MockExecutionResult ExecuteDemoTrade(ENUM_SIGNAL_DIRECTION direction,
                                          double entry_price,
                                          double stop_loss,
                                          double take_profit,
                                          double lot_size,
                                          string signal_reasoning)
    {
        MockExecutionResult result;
        result.Reset();
        result.execution_time = MockTime::Now();
        m_total_calls++;

        // Gate 1: Gateway enabled
        if(!m_gateway_enabled)
        {
            result.error_message = "DEMO gateway disabled";
            return result;
        }

        // Gate 2: Account mode (fail-closed)
        string account_error = "";
        if(!m_account_validator || !m_account_validator.IsDemoModeAllowed(account_error))
        {
            m_reject_account_mode++;
            result.error_message = "Account mode: " + account_error;
            return result;
        }

        // Gate 3: Pre-trade checks
        MockPreTradeResult pretrade;
        pretrade.Reset();
        if(!RunPreTradeChecks(direction, entry_price, stop_loss, take_profit, lot_size, pretrade))
        {
            m_reject_pretrade++;
            result.error_message = "Pre-trade: " + pretrade.failure_reason;
            result.return_code = pretrade.return_code;
            return result;
        }

        // Gate 4: Risk Guardian
        if(m_risk_guardian)
        {
            MockSignalInfo risk_signal;
            risk_signal.direction = direction;
            risk_signal.entry_price = entry_price;
            risk_signal.stop_loss = stop_loss;
            risk_signal.take_profit = take_profit;
            risk_signal.lot_size = lot_size;
            risk_signal.score = 100;
            risk_signal.is_valid = true;

            string risk_error = "";
            if(!m_risk_guardian.ValidateNewPosition(risk_signal, 10000.0, risk_error))
            {
                m_reject_risk++;
                result.error_message = "Risk: " + risk_error;
                return result;
            }
        }

        // Gate 5: Daily limits
        if(m_daily_trade_count >= DEMO_MAX_DAILY_TRADES || m_daily_loss_pct >= DEMO_MAX_DAILY_LOSS_PCT)
        {
            m_reject_daily_limits++;
            result.error_message = "Daily limits exceeded";
            return result;
        }

        // Forced error for testing
        if(m_forced_error != "")
        {
            result.error_message = m_forced_error;
            result.return_code = m_forced_return_code;
            return result;
        }

        // Success simulation
        if(m_simulate_success)
        {
            result.success = true;
            result.order_ticket = 999999 + m_total_calls;
            result.position_ticket = 888888 + m_total_calls;
            result.fill_price = entry_price;
            result.fill_volume = lot_size;
            m_success_count++;
            m_daily_trade_count++;
            return result;
        }

        result.error_message = "Simulated failure";
        return result;
    }

    // Pre-trade checks (mirrors real gateway)
    bool RunPreTradeChecks(ENUM_SIGNAL_DIRECTION direction,
                           double entry_price,
                           double stop_loss,
                           double take_profit,
                           double lot_size,
                           MockPreTradeResult &result)
    {
        result.Reset();
        MockSymbolInfoCache si = m_market_data.GetSymbolInfo();

        // Volume limits
        if(lot_size < 0.01 || lot_size > DEMO_MAX_VOLUME_PER_TRADE)
        {
            result.failure_reason = "Volume limit";
            return false;
        }

        // SL/TP Logic
        if(direction == SIGNAL_BUY)
        {
            if(!(stop_loss < entry_price && entry_price < take_profit))
            {
                result.failure_reason = "Invalid BUY SL/TP";
                return false;
            }
        }
        else
        {
            if(!(take_profit < entry_price && entry_price < stop_loss))
            {
                result.failure_reason = "Invalid SELL SL/TP";
                return false;
            }
        }

        // Prices positive
        if(entry_price <= 0 || stop_loss <= 0 || take_profit <= 0)
        {
            result.failure_reason = "Non-positive price";
            return false;
        }

        result.passed = true;
        return true;
    }

    // Statistics
    int GetTotalCalls() { return m_total_calls; }
    int GetSuccessCount() { return m_success_count; }
    int GetRejectAccountMode() { return m_reject_account_mode; }
    int GetRejectPretrade() { return m_reject_pretrade; }
    int GetRejectRisk() { return m_reject_risk; }
    int GetRejectDailyLimits() { return m_reject_daily_limits; }
    void ResetStats()
    {
        m_total_calls = 0; m_success_count = 0; m_reject_account_mode = 0;
        m_reject_pretrade = 0; m_reject_risk = 0; m_reject_daily_limits = 0;
    }
};

// Mock Account Mode Validator for testing
class MockAccountModeValidator
{
private:
    int m_trade_mode;  // ACCOUNT_TRADE_MODE_*
    bool m_api_error;
    string m_error_msg;

public:
    MockAccountModeValidator()
    {
        m_trade_mode = ACCOUNT_TRADE_MODE_DEMO;
        m_api_error = false;
        m_error_msg = "";
    }

    void SetTradeMode(int mode) { m_trade_mode = mode; }
    void SetApiError(bool error, string msg = "") { m_api_error = error; m_error_msg = msg; }

    bool IsDemoModeAllowed(string &error_message)
    {
        if(m_api_error)
        {
            error_message = "API Error: " + m_error_msg;
            return false;
        }

        switch(m_trade_mode)
        {
            case ACCOUNT_TRADE_MODE_DEMO:
                error_message = "";
                return true;
            case ACCOUNT_TRADE_MODE_REAL:
                error_message = "REAL account rejected";
                return false;
            case ACCOUNT_TRADE_MODE_CONTEST:
                error_message = "CONTEST account rejected";
                return false;
            default:
                error_message = "Unknown mode (fail-closed)";
                return false;
        }
    }
};