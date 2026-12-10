//+------------------------------------------------------------------+
//| MockSignalAggregator.mqh                                         |
//| Pre-programmed signal sequences for entry/exit tests             |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockTime.mqh"

// --- Self-contained MockAggregatedSignal for tests ---
struct MockAggregatedSignal
{
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE    strategy_type;
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    int                   final_score;
    int                   strategic_score;
    int                   tactical_score;
    int                   seconds_score;
    string                primary_reasoning;
    string                full_reasoning;
    datetime              signal_time;
    bool                  is_valid;
    bool                  has_conflict;

    void Reset()
    {
        direction = SIGNAL_NONE;
        strategy_type = STRATEGY_NONE;
        entry_price = 0.0;
        stop_loss = 0.0;
        take_profit = 0.0;
        final_score = 0;
        strategic_score = 0;
        tactical_score = 0;
        seconds_score = 0;
        primary_reasoning = "";
        full_reasoning = "";
        signal_time = 0;
        is_valid = false;
        has_conflict = false;
    }
};

class MockSignalAggregator
{
private:
    struct QueuedSignal
    {
        MockAggregatedSignal signal;
        bool use_once;
    };

    QueuedSignal m_queue[100];
    int m_queue_size;
    int m_queue_index;

public:
    MockSignalAggregator()
    {
        ClearQueue();
    }

    void ClearQueue()
    {
        m_queue_size = 0;
        m_queue_index = 0;
        ZeroMemory(m_queue);
    }

    // Add signal to queue (use_once=true consumes on first read)
    void EnqueueSignal(MockAggregatedSignal &sig, bool use_once = true)
    {
        if(m_queue_size < 100)
        {
            m_queue[m_queue_size].signal = sig;
            m_queue[m_queue_size].use_once = use_once;
            m_queue_size++;
        }
    }

    // Replace entire queue - arrays of objects must be passed by reference in MQL5
    void SetQueue(MockAggregatedSignal &signals[], int count, bool use_once = true)
    {
        ClearQueue();
        for(int i = 0; i < count && i < 100; i++)
        {
            EnqueueSignal(signals[i], use_once);
        }
    }

    // --- Override ---
    MockAggregatedSignal GenerateSignal()
    {
        if(m_queue_index >= m_queue_size)
        {
            MockAggregatedSignal empty;
            empty.Reset();
            empty.full_reasoning = "Mock queue exhausted";
            empty.is_valid = false;
            return empty;
        }

        MockAggregatedSignal sig = m_queue[m_queue_index].signal;
        if(m_queue[m_queue_index].use_once)
        {
            m_queue_index++;
        }
        return sig;
    }

    // --- Signal Factories ---
    static MockAggregatedSignal MakeValidBuy(int score = 85,
                                         double entry = 3250.0,
                                         double sl = 3245.0,
                                         double tp = 3260.0)
    {
        MockAggregatedSignal s;
        s.Reset();
        s.direction = SIGNAL_BUY;
        s.final_score = score;
        s.is_valid = true;
        s.has_conflict = false;
        s.entry_price = entry;
        s.stop_loss = sl;
        s.take_profit = tp;
        s.strategic_score = score;
        s.tactical_score = score;
        s.seconds_score = score;
        s.full_reasoning = "Mock BUY signal";
        s.signal_time = MockTime::Now();
        return s;
    }

    static MockAggregatedSignal MakeValidSell(int score = 85,
                                          double entry = 2000.0,
                                          double sl = 2005.0,
                                          double tp = 1990.0)
    {
        MockAggregatedSignal s;
        s.Reset();
        s.direction = SIGNAL_SELL;
        s.final_score = score;
        s.is_valid = true;
        s.has_conflict = false;
        s.entry_price = entry;
        s.stop_loss = sl;
        s.take_profit = tp;
        s.strategic_score = score;
        s.tactical_score = score;
        s.seconds_score = score;
        s.full_reasoning = "Mock SELL signal";
        s.signal_time = MockTime::Now();
        return s;
    }

    static MockAggregatedSignal MakeInvalid(string reason)
    {
        MockAggregatedSignal s;
        s.Reset();
        s.is_valid = false;
        s.full_reasoning = reason;
        s.signal_time = MockTime::Now();
        return s;
    }

    static MockAggregatedSignal MakeConflict(int buy_score, int sell_score)
    {
        MockAggregatedSignal s;
        s.Reset();
        s.is_valid = true;
        s.has_conflict = true;
        s.final_score = (buy_score > sell_score) ? buy_score : sell_score;
        s.full_reasoning = "Mock directional conflict";
        s.signal_time = MockTime::Now();
        return s;
    }

    static MockAggregatedSignal MakeLowScore(int score)
    {
        MockAggregatedSignal s;
        s.Reset();
        s.direction = SIGNAL_BUY;
        s.final_score = score;
        s.is_valid = true;
        s.has_conflict = false;
        s.entry_price = 3250.0;
        s.stop_loss = 3245.0;
        s.take_profit = 3260.0;
        s.strategic_score = score;
        s.tactical_score = score;
        s.seconds_score = score;
        s.full_reasoning = "Mock low score signal";
        s.signal_time = MockTime::Now();
        return s;
    }

    static MockAggregatedSignal MakeReversalSell(int score = 85, double entry = 3255.0)
    {
        MockAggregatedSignal s;
        s.Reset();
        s.direction = SIGNAL_SELL;
        s.final_score = score;
        s.is_valid = true;
        s.has_conflict = false;
        s.entry_price = entry;
        s.stop_loss = entry + 5.0;  // SL above entry for SELL
        s.take_profit = entry - 10.0;
        s.strategic_score = score;
        s.tactical_score = score;
        s.seconds_score = score;
        s.full_reasoning = "Mock reversal SELL signal";
        s.signal_time = MockTime::Now();
        return s;
    }

    // Set single next signal (replaces queue for simple test setup)
    void SetNextSignal(MockAggregatedSignal &sig)
    {
        ClearQueue();
        EnqueueSignal(sig, true);
    }

    // Singleton instance
    static MockSignalAggregator* Instance()
    {
        static MockSignalAggregator inst;
        return &inst;
    }
};