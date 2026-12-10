//+------------------------------------------------------------------+
//| MockEntryExitLogic.mqh                                           |
//| Test-only Entry/Exit Logic adapter using mock dependencies       |
//|                                                                  |
//| NOTICE: This is a TEST-ONLY adapter. It does NOT include or      |
//| reproduce the production EntryExitLogic.mqh or RiskGuardian.mqh, |
//| which cannot compile independently due to unresolved dependencies|
//| (CPortfolioManager, g_logger, GetAggregateRisk, etc.).           |
//|                                                                  |
//| Behaviors reproduced: rate limiting, entry validation (signal    |
//| validity, score threshold, conflict, risk guardian, spread),     |
//| exit checks (SL/TP hit, signal reversal, trailing stop, time).   |
//|                                                                  |
//| Behaviors NOT reproduced: PositionSelectByTicket,                |
//| PositionGetDouble/Integer (real MT5 position API),               |
//| real CMarketDataEngine / CSignalAggregator / CRiskGuardian.      |
//| All tests using this adapter are MOCK-ONLY and do not prove      |
//| production EA correctness.                                       |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockMarketData.mqh"
#include "MockSignalAggregator.mqh"
#include "MockRiskGuardian.mqh"
#include "MockAccountInfo.mqh"
#include "MockTime.mqh"

#ifndef CALVERT_MOCK_ENTRY_EXIT_LOGIC_MQH
#define CALVERT_MOCK_ENTRY_EXIT_LOGIC_MQH

//+------------------------------------------------------------------+
//| Entry Decision Structure (matches production shape)              |
//+------------------------------------------------------------------+
struct EntryDecision
{
    bool                  should_enter;
    ENUM_SIGNAL_DIRECTION direction;
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    double                lot_size;
    int                   final_score;
    string                decision_reason;
    string                quality_assessment;
    datetime              decision_time;

    void Reset()
    {
        should_enter = false;
        direction = SIGNAL_NONE;
        entry_price = 0.0;
        stop_loss = 0.0;
        take_profit = 0.0;
        lot_size = 0.0;
        final_score = 0;
        decision_reason = "";
        quality_assessment = "";
        decision_time = 0;
    }
};

//+------------------------------------------------------------------+
//| Exit Decision Structure (matches production shape)               |
//+------------------------------------------------------------------+
struct ExitDecision
{
    bool     should_exit;
    string   exit_reason;
    double   exit_price;
    datetime exit_time;

    void Reset()
    {
        should_exit = false;
        exit_reason = "";
        exit_price = 0.0;
        exit_time = 0;
    }
};

//+------------------------------------------------------------------+
//| CTestEntryExitLogic — Test-only System Under Test                |
//| Uses mock singletons instead of production extern globals.       |
//+------------------------------------------------------------------+
class CTestEntryExitLogic
{
private:
    // Decision tracking
    EntryDecision  m_last_entry_decision;
    ExitDecision   m_last_exit_decision;

    // Entry control
    datetime       m_last_entry_attempt;
    int            m_min_entry_interval;
    int            m_consecutive_rejections;

    // Exit control
    bool           m_trailing_stop_enabled;
    double         m_trailing_stop_distance;

public:
    CTestEntryExitLogic()
    {
        m_last_entry_decision.Reset();
        m_last_exit_decision.Reset();
        m_last_entry_attempt = 0;
        m_min_entry_interval = 60;
        m_consecutive_rejections = 0;
        m_trailing_stop_enabled = false;
        m_trailing_stop_distance = 1.5;
    }

    void Init()
    {
        Print("===== PHASE 04 TEST: CTestEntryExitLogic Initialized =====");
        m_last_entry_decision.Reset();
        m_last_exit_decision.Reset();
    }

    void Reset()
    {
        m_last_entry_decision.Reset();
        m_last_exit_decision.Reset();
        m_last_entry_attempt = 0;
        m_consecutive_rejections = 0;
    }

    //+------------------------------------------------------------------+
    //| Main Entry Decision Logic (uses mock singletons)                 |
    //+------------------------------------------------------------------+
    EntryDecision EvaluateEntry()
    {
        EntryDecision decision;
        decision.Reset();
        decision.decision_time = MockTime::Now();

        // PHASE 04: Entry rate limiting
        if(MockTime::Now() - m_last_entry_attempt < m_min_entry_interval)
        {
            decision.decision_reason = "RATE_LIMIT: Too soon since last entry attempt (" +
                                      IntegerToString((int)(MockTime::Now() - m_last_entry_attempt)) + "s < " +
                                      IntegerToString(m_min_entry_interval) + "s)";
            return decision;
        }

        // PHASE 04: Get aggregated signal from mock aggregator singleton
        MockSignalAggregator* signal_agg = MockSignalAggregator::Instance();
        MockAggregatedSignal signal = signal_agg.GenerateSignal();

        if(!signal.is_valid)
        {
            m_consecutive_rejections++;
            decision.decision_reason = "REJECT: Invalid signal - " + signal.full_reasoning;
            LogEntryDecision(decision);
            return decision;
        }

        // PHASE 04: Minimum score threshold
        if(signal.final_score < SIGNAL_MIN_SCORE)
        {
            m_consecutive_rejections++;
            decision.decision_reason = "REJECT: Score too low (" +
                                      IntegerToString(signal.final_score) + " < " +
                                      IntegerToString(SIGNAL_MIN_SCORE) + ")";
            LogEntryDecision(decision);
            return decision;
        }

        // PHASE 04: Check for directional conflicts
        if(signal.has_conflict)
        {
            m_consecutive_rejections++;
            decision.decision_reason = "REJECT: Engine directional conflict detected";
            LogEntryDecision(decision);
            return decision;
        }

        // PHASE 04: Risk Guardian validation (using mock singleton)
        MockSignalInfo risk_signal;
        risk_signal.direction = signal.direction;
        risk_signal.entry_price = signal.entry_price;
        risk_signal.stop_loss = signal.stop_loss;
        risk_signal.take_profit = signal.take_profit;
        risk_signal.score = signal.final_score;
        risk_signal.is_valid = true;
        risk_signal.signal_time = MockTime::Now();

        // Calculate risk amount for this signal
        double sl_distance = MathAbs(signal.entry_price - signal.stop_loss);
        MockMarketData* market_data = MockMarketData::Instance();
        MockSymbolInfoCache si_risk = market_data.GetSymbolInfo();
        if(si_risk.tick_value > 0 && si_risk.tick_size > 0)
        {
            double sl_points = sl_distance / si_risk.point;
            risk_signal.risk_amount = sl_points * si_risk.tick_value * 0.01;
        }
        else
        {
            risk_signal.risk_amount = 100.0;
        }
        risk_signal.lot_size = 0.01;

        string risk_error = "";
        MockRiskGuardian* risk_guardian = MockRiskGuardian::Instance();
        MockAccountInfo* account_info = MockAccountInfo::Instance();
        if(!risk_guardian.ValidateNewPosition(risk_signal,
                                              account_info.Get().balance,
                                              risk_error))
        {
            m_consecutive_rejections++;
            decision.decision_reason = "REJECT: Risk Guardian validation failed - " + risk_error;
            LogEntryDecision(decision);
            return decision;
        }

        // PHASE 04: Spread check
        if(!market_data.IsSpreadNormal())
        {
            m_consecutive_rejections++;
            decision.decision_reason = "REJECT: Spread abnormal (" +
                                      DoubleToString(market_data.GetSymbolInfo().spread, 1) + " points)";
            LogEntryDecision(decision);
            return decision;
        }

        // PHASE 04: Final entry confirmation - all checks passed
        decision.should_enter = true;
        decision.direction = signal.direction;
        decision.entry_price = signal.entry_price;
        decision.stop_loss = signal.stop_loss;
        decision.take_profit = signal.take_profit;
        decision.final_score = signal.final_score;

        // PHASE 04: Quality assessment
        if(signal.final_score >= SIGNAL_QUALITY_SCORE)
            decision.quality_assessment = "HIGH_QUALITY";
        else if(signal.final_score >= SIGNAL_WAIT_SCORE)
            decision.quality_assessment = "GOOD_QUALITY";
        else
            decision.quality_assessment = "ACCEPTABLE";

        decision.decision_reason = "ENTRY_APPROVED: " + signal.full_reasoning +
                                  " | Strategic=" + IntegerToString(signal.strategic_score) +
                                  " | Tactical=" + IntegerToString(signal.tactical_score) +
                                  " | Seconds=" + IntegerToString(signal.seconds_score) +
                                  " | Final=" + IntegerToString(signal.final_score) +
                                  " | Quality=" + decision.quality_assessment;

        // Update tracking
        m_last_entry_decision = decision;
        m_last_entry_attempt = MockTime::Now();
        m_consecutive_rejections = 0;

        LogEntryDecision(decision);
        return decision;
    }

    //+------------------------------------------------------------------+
    //| Main Exit Decision Logic (uses mock singletons + virtual position|
    //+------------------------------------------------------------------+
    ExitDecision EvaluateExit(ulong ticket)
    {
        ExitDecision decision;
        decision.Reset();
        decision.exit_time = MockTime::Now();

        // In test-only mode, position state is provided virtually by the
        // test harness via EvaluateExitVirtual. The base EvaluateExit
        // returns HOLD (no real MT5 position API available in tests).
        decision.exit_reason = "HOLD: No exit condition met (test-only base)";
        return decision;
    }

    // Test helper: evaluate exit with virtual position data
    // Reproduces production exit behavior using mock price/signal data.
    ExitDecision EvaluateExitVirtual(bool is_buy, double open_price, double sl, double tp,
                                     double current_bid, double current_ask)
    {
        ExitDecision decision;
        decision.Reset();
        decision.exit_time = MockTime::Now();

        double current_price = is_buy ? current_bid : current_ask;

        // Exit Condition 1 - Stop Loss Hit
        if(is_buy && current_price <= sl)
        {
            decision.should_exit = true;
            decision.exit_reason = "STOP_LOSS_HIT";
            decision.exit_price = sl;
            LogExitDecision(decision, 0);
            return decision;
        }
        if(!is_buy && current_price >= sl)
        {
            decision.should_exit = true;
            decision.exit_reason = "STOP_LOSS_HIT";
            decision.exit_price = sl;
            LogExitDecision(decision, 0);
            return decision;
        }

        // Exit Condition 2 - Take Profit Hit
        if(is_buy && current_price >= tp)
        {
            decision.should_exit = true;
            decision.exit_reason = "TAKE_PROFIT_HIT";
            decision.exit_price = tp;
            LogExitDecision(decision, 0);
            return decision;
        }
        if(!is_buy && current_price <= tp)
        {
            decision.should_exit = true;
            decision.exit_reason = "TAKE_PROFIT_HIT";
            decision.exit_price = tp;
            LogExitDecision(decision, 0);
            return decision;
        }

        // Exit Condition 3 - Signal Reversal
        MockSignalAggregator* signal_agg2 = MockSignalAggregator::Instance();
        MockAggregatedSignal current_signal = signal_agg2.GenerateSignal();
        if(current_signal.is_valid)
        {
            bool signal_reversed = false;
            if(is_buy && current_signal.direction == SIGNAL_SELL)
                signal_reversed = true;
            else if(!is_buy && current_signal.direction == SIGNAL_BUY)
                signal_reversed = true;

            if(signal_reversed && current_signal.final_score >= SIGNAL_QUALITY_SCORE)
            {
                decision.should_exit = true;
                decision.exit_reason = "SIGNAL_REVERSAL (counter-signal score=" +
                                      IntegerToString(current_signal.final_score) + ")";
                decision.exit_price = current_price;
                LogExitDecision(decision, 0);
                return decision;
            }
        }

        // Exit Condition 4 - Trailing Stop (if enabled)
        if(m_trailing_stop_enabled)
        {
            MockMarketData* market_data = MockMarketData::Instance();
            double atr = market_data.GetATR(0);
            double trailing_distance = atr * m_trailing_stop_distance;

            if(is_buy)
            {
                double trailing_sl = current_price - trailing_distance;
                if(trailing_sl > sl && current_price <= trailing_sl)
                {
                    decision.should_exit = true;
                    decision.exit_reason = "TRAILING_STOP_HIT";
                    decision.exit_price = trailing_sl;
                    LogExitDecision(decision, 0);
                    return decision;
                }
            }
            else
            {
                double trailing_sl = current_price + trailing_distance;
                if(trailing_sl < sl && current_price >= trailing_sl)
                {
                    decision.should_exit = true;
                    decision.exit_reason = "TRAILING_STOP_HIT";
                    decision.exit_price = trailing_sl;
                    LogExitDecision(decision, 0);
                    return decision;
                }
            }
        }

        decision.exit_reason = "HOLD: No exit condition met";
        return decision;
    }

    //+------------------------------------------------------------------+
    //| Logging Functions                                                |
    //+------------------------------------------------------------------+
    void LogEntryDecision(const EntryDecision &decision)
    {
        Print("═══════════════════════════════════════════════════════════");
        Print("PHASE 04 TEST ENTRY DECISION:");
        Print("  Time: ", TimeToString(decision.decision_time, TIME_DATE | TIME_SECONDS));
        Print("  Should Enter: ", (decision.should_enter ? "YES" : "NO"));

        if(decision.should_enter)
        {
            Print("  Direction: ", EnumToString(decision.direction));
            Print("  Entry Price: ", DoubleToString(decision.entry_price, 5));
            Print("  Stop Loss: ", DoubleToString(decision.stop_loss, 5));
            Print("  Take Profit: ", DoubleToString(decision.take_profit, 5));
            Print("  Final Score: ", decision.final_score);
            Print("  Quality: ", decision.quality_assessment);
        }

        Print("  Reason: ", decision.decision_reason);

        if(!decision.should_enter)
        {
            Print("  Consecutive Rejections: ", m_consecutive_rejections);
        }

        Print("═══════════════════════════════════════════════════════════");
    }

    void LogExitDecision(const ExitDecision &decision, ulong ticket)
    {
        Print("═══════════════════════════════════════════════════════════");
        Print("PHASE 04 TEST EXIT DECISION:");
        Print("  Ticket: ", ticket);
        Print("  Time: ", TimeToString(decision.exit_time, TIME_DATE | TIME_SECONDS));
        Print("  Should Exit: ", (decision.should_exit ? "YES" : "NO"));
        Print("  Reason: ", decision.exit_reason);

        if(decision.should_exit)
        {
            Print("  Exit Price: ", DoubleToString(decision.exit_price, 5));
        }

        Print("═══════════════════════════════════════════════════════════");
    }

    // Getters
    EntryDecision GetLastEntryDecision() const { return m_last_entry_decision; }
    ExitDecision GetLastExitDecision() const { return m_last_exit_decision; }
    int GetConsecutiveRejections() const { return m_consecutive_rejections; }

    // Configuration
    void SetMinEntryInterval(int seconds) { m_min_entry_interval = seconds; }
    void EnableTrailingStop(bool enable) { m_trailing_stop_enabled = enable; }
    void SetTrailingStopDistance(double atr_multiple) { m_trailing_stop_distance = atr_multiple; }
};

#endif // CALVERT_MOCK_ENTRY_EXIT_LOGIC_MQH