//+------------------------------------------------------------------+
//|                                              EntryExitLogic.mqh  |
//|                        CALVERT GOLD SCALPER                      |
//|                     Phase 04: Entry/Exit Decision Logic          |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_ENTRY_EXIT_LOGIC_MQH
#define CALVERT_ENTRY_EXIT_LOGIC_MQH

#include "Config.mqh"
#include "MarketData.mqh"
#include "SignalAggregator.mqh"
#include "RiskGuardian.mqh"

//--- Forward declarations
extern CMarketDataEngine  g_market_data;
extern CSignalAggregator  g_signal_aggregator;
extern CRiskGuardian      g_risk_guardian;
extern AccountInfoCache   g_account_info;

//+------------------------------------------------------------------+
//| Entry Decision Structure                                          |
//+------------------------------------------------------------------+
struct EntryDecision
{
    bool                  should_enter;      // Final entry decision
    ENUM_SIGNAL_DIRECTION direction;         // BUY or SELL
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    double                lot_size;
    int                   final_score;
    string                decision_reason;   // Why enter or why reject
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
//| Exit Decision Structure                                           |
//+------------------------------------------------------------------+
struct ExitDecision
{
    bool     should_exit;
    string   exit_reason;      // SL_HIT, TP_HIT, SIGNAL_REVERSAL, TIME_EXIT, etc.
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
//| Entry/Exit Logic Manager Class                                   |
//+------------------------------------------------------------------+
class CEntryExitLogic
{
private:
    // Decision tracking
    EntryDecision  m_last_entry_decision;
    ExitDecision   m_last_exit_decision;

    // Entry control
    datetime       m_last_entry_attempt;
    int            m_min_entry_interval;      // Seconds between entry attempts
    int            m_consecutive_rejections;

    // Exit control
    bool           m_trailing_stop_enabled;
    double         m_trailing_stop_distance;  // In ATR multiples

public:
    CEntryExitLogic()
    {
        m_last_entry_decision.Reset();
        m_last_exit_decision.Reset();
        m_last_entry_attempt = 0;
        m_min_entry_interval = 60;  // 1 minute minimum
        m_consecutive_rejections = 0;
        m_trailing_stop_enabled = false;
        m_trailing_stop_distance = 1.5;  // 1.5 ATR
    }

    void Init()
    {
        Print("===== PHASE 04: Entry/Exit Logic Initialized =====");
        m_last_entry_decision.Reset();
        m_last_exit_decision.Reset();
    }

    //+------------------------------------------------------------------+
    //| Main Entry Decision Logic                                         |
    //+------------------------------------------------------------------+
    EntryDecision EvaluateEntry()
    {
        EntryDecision decision;
        decision.Reset();
        decision.decision_time = TimeCurrent();

        // PHASE 04: Entry rate limiting
        if(TimeCurrent() - m_last_entry_attempt < m_min_entry_interval)
        {
            decision.decision_reason = "RATE_LIMIT: Too soon since last entry attempt (" +
                                      IntegerToString(TimeCurrent() - m_last_entry_attempt) + "s < " +
                                      IntegerToString(m_min_entry_interval) + "s)";
            return decision;
        }

        // PHASE 04: Get aggregated signal from Phase 03 engines
        AggregatedSignal signal = g_signal_aggregator.GenerateSignal();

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

        // PHASE 04: Risk Guardian validation
        SignalInfo risk_signal;
        risk_signal.direction = signal.direction;
        risk_signal.entry_price = signal.entry_price;
        risk_signal.stop_loss = signal.stop_loss;
        risk_signal.take_profit = signal.take_profit;
        risk_signal.score = signal.final_score;
        risk_signal.is_valid = true;
        risk_signal.signal_time = TimeCurrent();

        // Calculate risk amount for this signal
        double sl_distance = MathAbs(signal.entry_price - signal.stop_loss);
        SymbolInfoCache si_risk = g_market_data.GetSymbolInfo();
        if(si_risk.tick_value > 0 && si_risk.tick_size > 0)
        {
            double sl_points = sl_distance / si_risk.point;
            risk_signal.risk_amount = sl_points * si_risk.tick_value * 0.01; // 0.01 lots as base
        }
        else
        {
            risk_signal.risk_amount = 100.0; // fallback
        }
        risk_signal.lot_size = 0.01; // Will be calculated by Risk Guardian

        string risk_error = "";
        if(!g_risk_guardian.ValidateNewPosition(risk_signal, g_account_info.balance, risk_error))
        {
            m_consecutive_rejections++;
            decision.decision_reason = "REJECT: Risk Guardian validation failed - " + risk_error;
            LogEntryDecision(decision);
            return decision;
        }

        // PHASE 04: Spread check
        if(!g_market_data.IsSpreadNormal())
        {
            m_consecutive_rejections++;
            decision.decision_reason = "REJECT: Spread abnormal (" +
                                      DoubleToString(g_market_data.GetSymbolInfo().spread, 1) + " points)";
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
        m_last_entry_attempt = TimeCurrent();
        m_consecutive_rejections = 0;

        LogEntryDecision(decision);
        return decision;
    }

    //+------------------------------------------------------------------+
    //| Main Exit Decision Logic                                          |
    //+------------------------------------------------------------------+
    ExitDecision EvaluateExit(ulong ticket)
    {
        ExitDecision decision;
        decision.Reset();
        decision.exit_time = TimeCurrent();

        // PHASE 04: Validate position exists
        if(!PositionSelectByTicket(ticket))
        {
            decision.exit_reason = "ERROR: Position not found (ticket=" + IntegerToString(ticket) + ")";
            return decision;
        }

        double position_open = PositionGetDouble(POSITION_PRICE_OPEN);
        double position_sl = PositionGetDouble(POSITION_SL);
        double position_tp = PositionGetDouble(POSITION_TP);
        ENUM_POSITION_TYPE position_type = (ENUM_POSITION_TYPE)PositionGetInteger(POSITION_TYPE);

        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        double current_price = (position_type == POSITION_TYPE_BUY) ? si.bid : si.ask;

        // PHASE 04: Exit Condition 1 - Stop Loss Hit
        if(position_type == POSITION_TYPE_BUY && current_price <= position_sl)
        {
            decision.should_exit = true;
            decision.exit_reason = "STOP_LOSS_HIT";
            decision.exit_price = position_sl;
            LogExitDecision(decision, ticket);
            return decision;
        }

        if(position_type == POSITION_TYPE_SELL && current_price >= position_sl)
        {
            decision.should_exit = true;
            decision.exit_reason = "STOP_LOSS_HIT";
            decision.exit_price = position_sl;
            LogExitDecision(decision, ticket);
            return decision;
        }

        // PHASE 04: Exit Condition 2 - Take Profit Hit
        if(position_type == POSITION_TYPE_BUY && current_price >= position_tp)
        {
            decision.should_exit = true;
            decision.exit_reason = "TAKE_PROFIT_HIT";
            decision.exit_price = position_tp;
            LogExitDecision(decision, ticket);
            return decision;
        }

        if(position_type == POSITION_TYPE_SELL && current_price <= position_tp)
        {
            decision.should_exit = true;
            decision.exit_reason = "TAKE_PROFIT_HIT";
            decision.exit_price = position_tp;
            LogExitDecision(decision, ticket);
            return decision;
        }

        // PHASE 04: Exit Condition 3 - Signal Reversal
        AggregatedSignal current_signal = g_signal_aggregator.GenerateSignal();

        if(current_signal.is_valid)
        {
            bool signal_reversed = false;

            if(position_type == POSITION_TYPE_BUY && current_signal.direction == SIGNAL_SELL)
                signal_reversed = true;
            else if(position_type == POSITION_TYPE_SELL && current_signal.direction == SIGNAL_BUY)
                signal_reversed = true;

            if(signal_reversed && current_signal.final_score >= SIGNAL_QUALITY_SCORE)
            {
                decision.should_exit = true;
                decision.exit_reason = "SIGNAL_REVERSAL (counter-signal score=" +
                                      IntegerToString(current_signal.final_score) + ")";
                decision.exit_price = current_price;
                LogExitDecision(decision, ticket);
                return decision;
            }
        }

        // PHASE 04: Exit Condition 4 - Trailing Stop (if enabled)
        if(m_trailing_stop_enabled)
        {
            double atr = g_market_data.GetATR(0);
            double trailing_distance = atr * m_trailing_stop_distance;

            if(position_type == POSITION_TYPE_BUY)
            {
                double trailing_sl = current_price - trailing_distance;
                if(trailing_sl > position_sl && current_price <= trailing_sl)
                {
                    decision.should_exit = true;
                    decision.exit_reason = "TRAILING_STOP_HIT";
                    decision.exit_price = trailing_sl;
                    LogExitDecision(decision, ticket);
                    return decision;
                }
            }
            else
            {
                double trailing_sl = current_price + trailing_distance;
                if(trailing_sl < position_sl && current_price >= trailing_sl)
                {
                    decision.should_exit = true;
                    decision.exit_reason = "TRAILING_STOP_HIT";
                    decision.exit_price = trailing_sl;
                    LogExitDecision(decision, ticket);
                    return decision;
                }
            }
        }

        // PHASE 04: Exit Condition 5 - Time-based exit (optional)
        datetime position_time = (datetime)PositionGetInteger(POSITION_TIME);
        int max_hold_time = 3600 * 4; // 4 hours max hold

        if(TimeCurrent() - position_time > max_hold_time)
        {
            // Only exit on time if not in profit
            double profit = PositionGetDouble(POSITION_PROFIT);
            if(profit < 0)
            {
                decision.should_exit = true;
                decision.exit_reason = "TIME_EXIT (held " +
                                      IntegerToString((TimeCurrent() - position_time) / 60) + " min, no profit)";
                decision.exit_price = current_price;
                LogExitDecision(decision, ticket);
                return decision;
            }
        }

        // No exit condition met
        decision.exit_reason = "HOLD: No exit condition met";
        return decision;
    }

    //+------------------------------------------------------------------+
    //| Logging Functions                                                 |
    //+------------------------------------------------------------------+
    void LogEntryDecision(const EntryDecision &decision)
    {
        Print("═══════════════════════════════════════════════════════════");
        Print("PHASE 04 ENTRY DECISION:");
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
        Print("PHASE 04 EXIT DECISION:");
        Print("  Ticket: ", ticket);
        Print("  Time: ", TimeToString(decision.exit_time, TIME_DATE | TIME_SECONDS));
        Print("  Should Exit: ", (decision.should_exit ? "YES" : "NO"));
        Print("  Reason: ", decision.exit_reason);

        if(decision.should_exit)
        {
            Print("  Exit Price: ", DoubleToString(decision.exit_price, 5));

            if(PositionSelectByTicket(ticket))
            {
                double profit = PositionGetDouble(POSITION_PROFIT);
                Print("  Profit/Loss: ", DoubleToString(profit, 2), " ", AccountInfoString(ACCOUNT_CURRENCY));
            }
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

#endif // CALVERT_ENTRY_EXIT_LOGIC_MQH
