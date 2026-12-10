//+------------------------------------------------------------------+
//| MockRiskGuardian.mqh                                             |
//| Controllable risk validation for entry tests                     |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockMarketData.mqh"

// --- Self-contained MockSignalInfo and MockRiskCalculation for tests ---
struct MockSignalInfo
{
    ENUM_SIGNAL_DIRECTION direction;
    double entry_price;
    double stop_loss;
    double take_profit;
    ENUM_STRATEGY_TYPE strategy_type;
    ENUM_MARKET_REGIME market_regime;
    datetime signal_time;
    int score;
    double risk_amount;
    double lot_size;
    bool is_valid;

    void Reset()
    {
        direction = SIGNAL_NONE;
        entry_price = 0.0;
        stop_loss = 0.0;
        take_profit = 0.0;
        strategy_type = STRATEGY_NONE;
        market_regime = REGIME_UNKNOWN;
        signal_time = 0;
        score = 0;
        risk_amount = 0.0;
        lot_size = 0.0;
        is_valid = false;
    }
};

struct MockRiskCalculation
{
    double lot_size;
    double risk_amount;
    double sl_distance_points;
    double sl_distance_price;
    bool is_valid;
    string error_message;

    void Reset()
    {
        lot_size = 0.0;
        risk_amount = 0.0;
        sl_distance_points = 0.0;
        sl_distance_price = 0.0;
        is_valid = false;
        error_message = "";
    }
};

class MockRiskGuardian
{
private:
    bool m_validate_result;
    string m_error_message;
    double m_fixed_lot_size;
    double m_fixed_risk_amount;
    double m_fixed_sl_distance_price;

public:
    MockRiskGuardian()
    {
        m_validate_result = true;
        m_error_message = "";
        m_fixed_lot_size = 0.01;
        m_fixed_risk_amount = 25.0;
        m_fixed_sl_distance_price = 0.5;  // 50 points at 0.01 point
    }

    void SetValidateResult(bool result, string error = "")
    {
        m_validate_result = result;
        m_error_message = error;
    }

    void SetFixedLotSize(double lots) { m_fixed_lot_size = lots; }
    void SetFixedRiskAmount(double risk) { m_fixed_risk_amount = risk; }
    void SetFixedSLDistance(double price_dist) { m_fixed_sl_distance_price = price_dist; }

    // --- Overrides ---
    bool ValidateNewPosition(MockSignalInfo &signal, double balance, string &error_msg)
    {
        error_msg = m_error_message;
        return m_validate_result;
    }

    MockRiskCalculation CalculateLotSize(double entry, double sl, double balance)
    {
        MockRiskCalculation rc;
        rc.Reset();
        rc.lot_size = m_fixed_lot_size;
        rc.risk_amount = m_fixed_risk_amount;
        rc.sl_distance_points = (int)(m_fixed_sl_distance_price / 0.01);  // Assuming 0.01 point
        rc.sl_distance_price = m_fixed_sl_distance_price;
        rc.is_valid = true;
        return rc;
    }

    bool IsTradingBlocked(string &reason)
    {
        reason = "";
        return false;
    }

    void UpdateAggregateRisk(double balance)
    {
        // No-op in tests
    }

    // --- Getters for verification ---
    bool GetValidateResult() { return m_validate_result; }
    string GetErrorMessage() { return m_error_message; }

    // Singleton instance
    static MockRiskGuardian* Instance()
    {
        static MockRiskGuardian inst;
        return &inst;
    }
};