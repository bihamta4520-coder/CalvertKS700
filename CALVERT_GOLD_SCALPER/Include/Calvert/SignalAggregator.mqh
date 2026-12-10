//+------------------------------------------------------------------+
//|                                           SignalAggregator.mqh   |
//|                        CALVERT GOLD SCALPER                      |
//|                    Multi-Engine Signal Fusion                    |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_SIGNAL_AGGREGATOR_MQH
#define CALVERT_SIGNAL_AGGREGATOR_MQH

#include "Config.mqh"
#include "MarketData.mqh"
#include "StrategicEngine.mqh"
#include "TacticalEngine.mqh"
#include "SecondsEngine.mqh"

//--- Forward declarations for global instances
class CMarketDataEngine;
class CStrategicEngine;
class CTacticalEngine;
class CSecondsEngine;

extern CMarketDataEngine  g_market_data;
extern CStrategicEngine   g_strategic_engine;
extern CTacticalEngine    g_tactical_engine;
extern CSecondsEngine     g_seconds_engine;

//--- Aggregated Signal Output
struct AggregatedSignal
{
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE    strategy_type;      // Primary strategy
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    int                   final_score;        // 0-100 (weighted aggregate)
    int                   strategic_score;    // From M5 engine
    int                   tactical_score;     // From M1 engine
    int                   seconds_score;      // From Seconds engine
    string                primary_reasoning;  // Primary engine reasoning
    string                full_reasoning;     // Combined reasoning
    datetime              signal_time;
    bool                  is_valid;
    bool                  has_conflict;       // Engines disagree

    void Reset()
    {
        direction        = SIGNAL_NONE;
        strategy_type    = STRATEGY_NONE;
        entry_price      = 0.0;
        stop_loss        = 0.0;
        take_profit      = 0.0;
        final_score      = 0;
        strategic_score  = 0;
        tactical_score   = 0;
        seconds_score    = 0;
        primary_reasoning = "";
        full_reasoning   = "";
        signal_time      = 0;
        is_valid         = false;
        has_conflict     = false;
    }
};

//--- SignalCandidate for signal selection (global scope)
struct SignalCandidate
{
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE    strategy_type;
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    double                weighted_score;
    int                   raw_score;
    string                reasoning;
    int                   engine_priority; // 0=strategic, 1=tactical, 2=seconds

    void Reset()
    {
        direction        = SIGNAL_NONE;
        strategy_type    = STRATEGY_NONE;
        entry_price      = 0.0;
        stop_loss        = 0.0;
        take_profit      = 0.0;
        weighted_score   = 0.0;
        raw_score        = 0;
        reasoning        = "";
        engine_priority  = 0;
    }
};

//--- Engine Weights (configurable)
struct EngineWeights
{
    double strategic_weight;  // M5 strategic
    double tactical_weight;   // M1 tactical
    double seconds_weight;    // Sub-second scalping

    void SetDefaults()
    {
        strategic_weight = 0.4; // 40% - highest timeframe, trend direction
        tactical_weight  = 0.35; // 35% - entry timing
        seconds_weight   = 0.25; // 25% - precision entry
    }
};

//--- Signal Aggregator Class
class CSignalAggregator
{
private:
    // Weights
    EngineWeights m_weights;

    // State
    AggregatedSignal m_last_signal;
    datetime         m_last_signal_time;
    int              m_min_signal_interval;

    // Conflict resolution
    ENUM_SIGNAL_DIRECTION m_last_conflict_direction;

public:
    CSignalAggregator()
    {
        m_weights.SetDefaults();
        m_last_signal.Reset();
        m_last_signal_time = 0;
        m_min_signal_interval = 60; // 1 minute minimum between signals
        m_last_conflict_direction = SIGNAL_NONE;
    }

    void Init() {}

    //--- Generate aggregated signal
    AggregatedSignal GenerateSignal()
    {
        AggregatedSignal agg;
        agg.Reset();

        if(!AreEnginesReady())
        {
            agg.full_reasoning = "Engines not ready";
            return agg;
        }

        // Rate limiting
        if(TimeCurrent() - m_last_signal_time < m_min_signal_interval)
        {
            agg.full_reasoning = "Signal rate limit";
            return agg;
        }

        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        if(!si.is_valid)
        {
            agg.full_reasoning = "Invalid symbol info";
            return agg;
        }

        double current_price = si.bid;

        // Get signals from all engines using global instances
        StrategicSignal strat_signal;
        TacticalSignal tact_signal;
        ScalpingSetup sec_signal;

        strat_signal = g_strategic_engine.GenerateSignal();
        tact_signal = g_tactical_engine.GenerateSignal();
        sec_signal = g_seconds_engine.GenerateSignal();

        // Store individual scores
        agg.strategic_score = strat_signal.is_valid ? strat_signal.score : 0;
        agg.tactical_score = tact_signal.is_valid ? tact_signal.score : 0;
        agg.seconds_score = sec_signal.is_valid ? sec_signal.score : 0;

        // Check for conflicts
        agg.has_conflict = CheckConflicts(strat_signal, tact_signal, sec_signal);

        // Find the best signal based on weights and alignment
        agg = SelectBestSignal(strat_signal, tact_signal, sec_signal, current_price, si);

        if(agg.is_valid)
        {
            m_last_signal = agg;
            m_last_signal_time = TimeCurrent();
        }

        return agg;
    }

    AggregatedSignal GetLastSignal() const { return m_last_signal; }

    bool AreEnginesReady() const
    {
        if(!g_market_data.IsDataValid())
            return false;
        // At least one engine must be ready
        bool strat_ready = g_strategic_engine.IsDataReady();
        bool tact_ready = g_tactical_engine.GetM1Structure().is_valid;
        bool sec_ready = g_seconds_engine.AreEnginesReady();
        return strat_ready || tact_ready || sec_ready;
    }

    void SetWeights(double strategic, double tactical, double seconds)
    {
        double total = strategic + tactical + seconds;
        if(total > 0)
        {
            m_weights.strategic_weight = strategic / total;
            m_weights.tactical_weight = tactical / total;
            m_weights.seconds_weight = seconds / total;
        }
    }

private:
    //--- Check for directional conflicts between engines
    bool CheckConflicts(const StrategicSignal &strat,
                        const TacticalSignal &tact,
                        const ScalpingSetup &sec)
    {
        int buy_count = 0;
        int sell_count = 0;
        int valid_count = 0;

        if(strat.is_valid)
        {
            valid_count++;
            if(strat.direction == SIGNAL_BUY) buy_count++;
            else if(strat.direction == SIGNAL_SELL) sell_count++;
        }

        if(tact.is_valid)
        {
            valid_count++;
            if(tact.direction == SIGNAL_BUY) buy_count++;
            else if(tact.direction == SIGNAL_SELL) sell_count++;
        }

        if(sec.is_valid)
        {
            valid_count++;
            if(sec.direction == SIGNAL_BUY) buy_count++;
            else if(sec.direction == SIGNAL_SELL) sell_count++;
        }

        // Conflict if both directions have valid signals
        return (buy_count > 0 && sell_count > 0);
    }

    //--- Select best signal from engines
    AggregatedSignal SelectBestSignal(const StrategicSignal &strat,
                                      const TacticalSignal &tact,
                                      const ScalpingSetup &sec,
                                      double current_price,
                                      const SymbolInfoCache &si)
    {
        AggregatedSignal agg;
        agg.Reset();
        agg.signal_time = TimeCurrent();

        // Collect all valid signals with their weighted scores
        SignalCandidate candidates[3];
        int candidate_count = 0;

        // Strategic signal
        if(strat.is_valid)
        {
            SignalCandidate c;
            c.Reset();
            c.direction = strat.direction;
            c.strategy_type = strat.strategy_type;
            c.entry_price = strat.entry_price;
            c.stop_loss = strat.stop_loss;
            c.take_profit = strat.take_profit;
            c.weighted_score = strat.score * m_weights.strategic_weight;
            c.raw_score = strat.score;
            c.reasoning = strat.reasoning;
            c.engine_priority = 0;
            candidates[candidate_count] = c;
            candidate_count++;
        }

        // Tactical signal
        if(tact.is_valid)
        {
            SignalCandidate c;
            c.Reset();
            c.direction = tact.direction;
            c.strategy_type = tact.strategy_type;
            c.entry_price = tact.entry_price;
            c.stop_loss = tact.stop_loss;
            c.take_profit = tact.take_profit;
            c.weighted_score = tact.score * m_weights.tactical_weight;
            c.raw_score = tact.score;
            c.reasoning = tact.reasoning;
            c.engine_priority = 1;
            candidates[candidate_count] = c;
            candidate_count++;
        }

        // Seconds signal
        if(sec.is_valid)
        {
            SignalCandidate c;
            c.Reset();
            c.direction = sec.direction;
            c.strategy_type = sec.strategy_type;
            c.entry_price = sec.entry_price;
            c.stop_loss = sec.stop_loss;
            c.take_profit = sec.take_profit;
            c.weighted_score = sec.score * m_weights.seconds_weight;
            c.raw_score = sec.score;
            c.reasoning = sec.reasoning;
            c.engine_priority = 2;
            candidates[candidate_count] = c;
            candidate_count++;
        }

        if(candidate_count == 0)
        {
            agg.full_reasoning = "No valid signals from any engine";
            return agg;
        }

        // Group by direction and find strongest
        double buy_weighted = 0, sell_weighted = 0;
        SignalCandidate best_buy, best_sell;
        best_buy.Reset();
        best_sell.Reset();
        best_buy.weighted_score = -1;
        best_sell.weighted_score = -1;

        for(int i = 0; i < candidate_count; i++)
        {
            if(candidates[i].direction == SIGNAL_BUY)
            {
                buy_weighted += candidates[i].weighted_score;
                if(candidates[i].weighted_score > best_buy.weighted_score)
                    best_buy = candidates[i];
            }
            else if(candidates[i].direction == SIGNAL_SELL)
            {
                sell_weighted += candidates[i].weighted_score;
                if(candidates[i].weighted_score > best_sell.weighted_score)
                    best_sell = candidates[i];
            }
        }

        // Select direction with higher weighted aggregate
        int selected_idx = -1;
        bool conflict_resolved = false;

        if(buy_weighted > sell_weighted && best_buy.weighted_score >= 0)
        {
            selected_idx = 0; // 0 for buy
            agg.direction = SIGNAL_BUY;
        }
        else if(sell_weighted > buy_weighted && best_sell.weighted_score >= 0)
        {
            selected_idx = 1; // 1 for sell
            agg.direction = SIGNAL_SELL;
        }
        else if(buy_weighted == sell_weighted && buy_weighted > 0)
        {
            // Tie - prefer strategic engine direction
            if(strat.is_valid)
            {
                if(strat.direction == SIGNAL_BUY)
                {
                    selected_idx = 0;
                    agg.direction = SIGNAL_BUY;
                }
                else if(strat.direction == SIGNAL_SELL)
                {
                    selected_idx = 1;
                    agg.direction = SIGNAL_SELL;
                }
                conflict_resolved = true;
            }
        }

        if(selected_idx < 0)
        {
            agg.full_reasoning = "No clear directional consensus";
            return agg;
        }

        // Get the selected candidate
        SignalCandidate selected;
        if(selected_idx == 0)
            selected = best_buy;
        else
            selected = best_sell;

        // Build aggregated signal
        agg.direction = selected.direction;
        agg.strategy_type = selected.strategy_type;
        agg.entry_price = selected.entry_price;
        agg.stop_loss = selected.stop_loss;
        agg.take_profit = selected.take_profit;
        agg.primary_reasoning = selected.reasoning;

        // Final score = weighted sum + alignment bonus
        double alignment_bonus = 0;
        if(IsAligned(strat, tact, sec, agg.direction))
            alignment_bonus = 10;

        agg.final_score = (int)MathMin(100.0, MathMax(0.0, buy_weighted + sell_weighted + alignment_bonus));

        // Build full reasoning
        agg.full_reasoning = BuildReasoning(strat, tact, sec, selected, conflict_resolved, buy_weighted, sell_weighted, agg.has_conflict);

        // Validate
        agg.is_valid = (agg.final_score >= SIGNAL_MIN_SCORE &&
                        agg.entry_price > 0 &&
                        agg.stop_loss > 0 &&
                        agg.take_profit > 0);

        return agg;
    }

    //--- Check if all valid engines align with direction
    bool IsAligned(const StrategicSignal &strat,
                   const TacticalSignal &tact,
                   const ScalpingSetup &sec,
                   ENUM_SIGNAL_DIRECTION direction) const
    {
        if(strat.is_valid && strat.direction != direction && strat.direction != SIGNAL_NONE)
            return false;
        if(tact.is_valid && tact.direction != direction && tact.direction != SIGNAL_NONE)
            return false;
        if(sec.is_valid && sec.direction != direction && sec.direction != SIGNAL_NONE)
            return false;
        return true;
    }

    //--- Build comprehensive reasoning string
    string BuildReasoning(const StrategicSignal &strat,
                          const TacticalSignal &tact,
                          const ScalpingSetup &sec,
                          const SignalCandidate &selected,
                          bool conflict_resolved,
                          double buy_weighted,
                          double sell_weighted,
                          bool has_conflict)
    {
        string reasoning = "AGGREGATED: ";

        if(conflict_resolved)
            reasoning += "[CONFLICT RESOLVED] ";

        reasoning += "Dir=" + EnumToString(selected.direction) +
                     " Score=" + IntegerToString((int)(buy_weighted + sell_weighted)) +
                     " (BuyW=" + DoubleToString(buy_weighted, 1) +
                     " SellW=" + DoubleToString(sell_weighted, 1) + ")" +
                     " Primary=[" + selected.reasoning + "]";

        // Add individual engine contributions
        if(strat.is_valid)
            reasoning += " | M5: " + EnumToString(strat.direction) + "(" + IntegerToString(strat.score) + ")";
        if(tact.is_valid)
            reasoning += " | M1: " + EnumToString(tact.direction) + "(" + IntegerToString(tact.score) + ")";
        if(sec.is_valid)
            reasoning += " | SEC: " + EnumToString(sec.direction) + "(" + IntegerToString(sec.score) + ")";

        if(has_conflict)
            reasoning += " | CONFLICT DETECTED";

        return reasoning;
    }
};

//--- Global instance
extern CSignalAggregator g_signal_aggregator;

#endif // CALVERT_SIGNAL_AGGREGATOR_MQH