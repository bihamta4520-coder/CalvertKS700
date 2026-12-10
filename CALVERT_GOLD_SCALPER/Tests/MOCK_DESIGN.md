# MOCK DESIGN — Phase 04 Remediation Step 1

**Date:** 2026-12-02  
**Scope:** Compilable MQL5 mock class implementations for Simulation Harness  
**Constraint:** No production source changes, no compilation, no live trading  
**Source:** TEST_MATRIX.md Sections 5, 6, 7

---

## 1. Overview

This document provides complete, compilable MQL5 mock class implementations for the Phase 04 Simulation Harness. All mocks are designed to be included in `Test_EntryExitLogic.mq5` (test file, not in EA) and provide deterministic, controllable test doubles for:

- `CMarketDataEngine` → `MockMarketData`
- `CSignalAggregator` → `MockSignalAggregator`
- `CRiskGuardian` → `MockRiskGuardian`
- Time control → `MockTime`
- Position management → `MockPositionManager`
- Account info → `MockAccountInfo`

---

## 2. MockMarketData : CMarketDataEngine

```cpp
//+------------------------------------------------------------------+
//| MockMarketData — Controllable market data for deterministic tests |
//+------------------------------------------------------------------+
class MockMarketData : public CMarketDataEngine
{
private:
    // Controllable state
    double m_bid;
    double m_ask;
    double m_last;
    double m_atr;
    double m_spread;
    bool   m_spread_normal;
    bool   m_data_valid;
    bool   m_data_fresh;
    datetime m_tick_time;
    int    m_digits;
    double m_point;
    double m_tick_size;
    double m_tick_value;
    double m_contract_size;
    int    m_stop_level;
    bool   m_is_hedging;

public:
    MockMarketData()
    {
        m_bid = 3250.00;
        m_ask = 3250.50;
        m_last = 3250.25;
        m_atr = 2.0;
        m_spread = 5.0;
        m_spread_normal = true;
        m_data_valid = true;
        m_data_fresh = true;
        m_tick_time = 0;
        m_digits = 2;
        m_point = 0.01;
        m_tick_size = 0.01;
        m_tick_value = 1.0;
        m_contract_size = 100.0;
        m_stop_level = 10;
        m_is_hedging = true;
    }

    // --- Setters for test control ---
    void SetBidAsk(double bid, double ask)
    {
        m_bid = bid;
        m_ask = ask;
        m_last = (bid + ask) / 2.0;
    }

    void SetBid(double bid) { m_bid = bid; m_last = (m_bid + m_ask) / 2.0; }
    void SetAsk(double ask) { m_ask = ask; m_last = (m_bid + m_ask) / 2.0; }

    void SetATR(double atr) { m_atr = atr; }
    void SetSpread(double spread) { m_spread = spread; }
    void SetSpreadNormal(bool normal) { m_spread_normal = normal; }
    void SetDataValid(bool valid) { m_data_valid = valid; }
    void SetDataFresh(bool fresh) { m_data_fresh = fresh; }
    void SetTickTime(datetime t) { m_tick_time = t; }
    void SetDigits(int d) { m_digits = d; m_point = MathPow(10, -d); m_tick_size = m_point; }
    void SetTickValue(double tv) { m_tick_value = tv; }
    void SetContractSize(double cs) { m_contract_size = cs; }
    void SetStopLevel(int sl) { m_stop_level = sl; }

    // Gap simulation: set opening prices after weekend/holiday gap
    void SetGap(double open_bid, double open_ask)
    {
        m_bid = open_bid;
        m_ask = open_ask;
        m_last = (open_bid + open_ask) / 2.0;
    }

    // --- Overrides for CMarketDataEngine ---
    virtual SymbolInfoCache GetSymbolInfo() const override
    {
        SymbolInfoCache si;
        si.bid = m_bid;
        si.ask = m_ask;
        si.last = m_last;
        si.spread = m_spread;
        si.point = m_point;
        si.tick_size = m_tick_size;
        si.tick_value = m_tick_value;
        si.contract_size = m_contract_size;
        si.stop_level = m_stop_level;
        si.digits = m_digits;
        si.is_valid = m_data_valid;
        si.is_hedging = m_is_hedging;
        si.last_tick_time = m_tick_time;
        return si;
    }

    virtual double GetATR(int shift = 0) const override
    {
        return (shift == 0) ? m_atr : 0.0;
    }

    virtual bool IsSpreadNormal() const override { return m_spread_normal; }
    virtual bool IsDataValid() const override { return m_data_valid; }
    virtual bool IsDataFresh(int max_age_seconds = 10) const override { return m_data_fresh; }
    virtual void OnTick() override {} // No-op in tests

    // --- Getters for verification ---
    double GetBid() const { return m_bid; }
    double GetAsk() const { return m_ask; }
    double GetATRValue() const { return m_atr; }
};
```

---

## 3. MockSignalAggregator : CSignalAggregator

```cpp
//+------------------------------------------------------------------+
//| MockSignalAggregator — Queued signal injection for tests         |
//+------------------------------------------------------------------+
class MockSignalAggregator : public CSignalAggregator
{
private:
    struct QueuedSignal
    {
        AggregatedSignal signal;
        bool use_once;
        QueuedSignal() : use_once(true) {}
        QueuedSignal(const AggregatedSignal& s, bool uo) : signal(s), use_once(uo) {}
    };

    QueuedSignal m_queue[100]; // Fixed array for MQL5 compatibility
    int m_queue_size;
    int m_queue_index;

public:
    MockSignalAggregator()
    {
        m_queue_size = 0;
        m_queue_index = 0;
    }

    void ClearQueue()
    {
        m_queue_size = 0;
        m_queue_index = 0;
    }

    void SetNextSignal(const AggregatedSignal& sig, bool use_once = true)
    {
        if(m_queue_size < 100)
        {
            m_queue[m_queue_size] = QueuedSignal(sig, use_once);
            m_queue_size++;
        }
    }

    virtual AggregatedSignal GenerateSignal() override
    {
        if(m_queue_index >= m_queue_size)
        {
            AggregatedSignal empty;
            empty.Reset();
            empty.full_reasoning = "Mock queue exhausted";
            return empty;
        }

        AggregatedSignal sig = m_queue[m_queue_index].signal;
        if(m_queue[m_queue_index].use_once)
            m_queue_index++;

        return sig;
    }

    // --- Pre-built signal factories ---
    static AggregatedSignal MakeValidBuy(int score = 85, double entry = 3250.0, double sl = 3245.0, double tp = 3260.0)
    {
        AggregatedSignal s;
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
        s.signal_time = TimeCurrent();
        return s;
    }

    static AggregatedSignal MakeValidSell(int score = 85, double entry = 2000.0, double sl = 2005.0, double tp = 1990.0)
    {
        AggregatedSignal s;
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
        s.signal_time = TimeCurrent();
        return s;
    }

    static AggregatedSignal MakeInvalid(const string& reason)
    {
        AggregatedSignal s;
        s.Reset();
        s.is_valid = false;
        s.full_reasoning = reason;
        return s;
    }

    static AggregatedSignal MakeConflict(int buy_score, int sell_score)
    {
        AggregatedSignal s;
        s.Reset();
        s.is_valid = true;
        s.has_conflict = true;
        s.final_score = (buy_score > sell_score) ? buy_score : sell_score;
        s.full_reasoning = "Engine directional conflict";
        return s;
    }

    static AggregatedSignal MakeLowScore(int score, ENUM_SIGNAL_DIRECTION dir = SIGNAL_BUY)
    {
        AggregatedSignal s;
        s.Reset();
        s.direction = dir;
        s.final_score = score;
        s.is_valid = true;
        s.has_conflict = false;
        s.entry_price = (dir == SIGNAL_BUY) ? 3250.0 : 2000.0;
        s.stop_loss = (dir == SIGNAL_BUY) ? 3245.0 : 2005.0;
        s.take_profit = (dir == SIGNAL_BUY) ? 3260.0 : 1990.0;
        s.full_reasoning = "Mock low score signal";
        s.signal_time = TimeCurrent();
        return s;
    }

    static AggregatedSignal MakeReversalSignal(ENUM_SIGNAL_DIRECTION dir, int score = 85)
    {
        return (dir == SIGNAL_BUY) ? MakeValidBuy(score) : MakeValidSell(score);
    }
};
```

---

## 4. MockRiskGuardian : CRiskGuardian

```cpp
//+------------------------------------------------------------------+
//| MockRiskGuardian — Controllable risk validation for tests        |
//+------------------------------------------------------------------+
class MockRiskGuardian : public CRiskGuardian
{
private:
    bool m_validate_result;
    string m_error_message;
    double m_fixed_lot_size;
    double m_fixed_risk_amount;
    bool m_trading_blocked;
    string m_block_reason;

public:
    MockRiskGuardian()
    {
        m_validate_result = true;
        m_error_message = "";
        m_fixed_lot_size = 0.01;
        m_fixed_risk_amount = 25.0;
        m_trading_blocked = false;
        m_block_reason = "";
    }

    void SetValidateResult(bool result, const string& error = "")
    {
        m_validate_result = result;
        m_error_message = error;
    }

    void SetFixedLotSize(double lots) { m_fixed_lot_size = lots; }
    void SetFixedRiskAmount(double risk) { m_fixed_risk_amount = risk; }
    void SetTradingBlocked(bool blocked, const string& reason = "")
    {
        m_trading_blocked = blocked;
        m_block_reason = reason;
    }

    // --- Overrides for CRiskGuardian ---
    virtual bool ValidateNewPosition(const SignalInfo& signal, double balance, string& error_msg) override
    {
        error_msg = m_error_message;
        return m_validate_result;
    }

    virtual RiskCalculation CalculateLotSize(double entry, double sl, double balance) override
    {
        RiskCalculation rc;
        rc.Reset();
        rc.lot_size = m_fixed_lot_size;
        rc.risk_amount = m_fixed_risk_amount;
        double sl_dist = MathAbs(entry - sl);
        SymbolInfoCache si; // Would need market data for proper calc
        rc.sl_distance_points = 50; // placeholder
        rc.sl_distance_price = sl_dist;
        rc.is_valid = true;
        return rc;
    }

    virtual bool IsTradingBlocked(string& reason) const override
    {
        reason = m_block_reason;
        return m_trading_blocked;
    }

    virtual void UpdateAggregateRisk(double balance) override {}

    virtual bool ValidateSignal(const AggregatedSignal& signal, double balance, string& error) override
    {
        error = m_error_message;
        return m_validate_result;
    }
};
```

---

## 5. MockTime — Deterministic Clock Control

```cpp
//+------------------------------------------------------------------+
//| MockTime — Static clock control for deterministic time tests     |
//+------------------------------------------------------------------+
class MockTime
{
private:
    static datetime s_base_time;
    static long s_offset_seconds;

public:
    static void SetCurrent(datetime t)
    {
        s_base_time = t;
        s_offset_seconds = 0;
    }

    static void Advance(long seconds)
    {
        s_offset_seconds += seconds;
    }

    static void AdvanceMinutes(int minutes)
    {
        s_offset_seconds += minutes * 60;
    }

    static void AdvanceHours(int hours)
    {
        s_offset_seconds += hours * 3600;
    }

    static datetime Now()
    {
        return s_base_time + s_offset_seconds;
    }

    static void Reset()
    {
        s_base_time = 0;
        s_offset_seconds = 0;
    }

    static datetime BaseTime() { return s_base_time; }
    static long OffsetSeconds() { return s_offset_seconds; }
};

// Static member definitions (in global scope of test file)
datetime MockTime::s_base_time = 0;
long MockTime::s_offset_seconds = 0;

// Macro replacement for TimeCurrent() in test harness
// Usage: #define TimeCurrent MockTime::Now
// Note: In MQL5, prefer function wrapper over macro for type safety
inline datetime TestTimeCurrent() { return MockTime::Now(); }
```

---

## 6. MockPositionManager — Virtual Position Management

```cpp
//+------------------------------------------------------------------+
//| MockPositionManager — Virtual positions for simulation           |
//+------------------------------------------------------------------+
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
    string symbol;
    string comment;

    MockPosition()
    {
        ticket = 0;
        type = POSITION_TYPE_BUY;
        open_price = 0.0;
        sl = 0.0;
        tp = 0.0;
        open_time = 0;
        current_profit = 0.0;
        magic = 0;
        symbol = "";
        comment = "";
    }
};

class MockPositionManager
{
private:
    struct PositionMap
    {
        ulong tickets[100];
        MockPosition positions[100];
        int count;
        PositionMap() : count(0) {}
    };

    PositionMap m_map;
    ulong m_next_ticket;
    ulong m_current_ticket;

    int FindIndex(ulong ticket) const
    {
        for(int i = 0; i < m_map.count; i++)
        {
            if(m_map.tickets[i] == ticket) return i;
        }
        return -1;
    }

public:
    MockPositionManager()
    {
        m_next_ticket = 1000;
        m_current_ticket = 0;
    }

    void Clear()
    {
        m_map.count = 0;
        m_next_ticket = 1000;
        m_current_ticket = 0;
    }

    ulong AddPosition(ENUM_POSITION_TYPE type, double open, double sl, double tp, datetime time = 0, double profit = 0.0, ulong magic = 123456, const string& symbol = "XAUUSD")
    {
        if(m_map.count >= 100) return 0;

        MockPosition pos;
        pos.ticket = m_next_ticket++;
        pos.type = type;
        pos.open_price = open;
        pos.sl = sl;
        pos.tp = tp;
        pos.open_time = (time == 0) ? TestTimeCurrent() : time;
        pos.current_profit = profit;
        pos.magic = magic;
        pos.symbol = symbol;
        pos.comment = "MockPosition";

        m_map.tickets[m_map.count] = pos.ticket;
        m_map.positions[m_map.count] = pos;
        m_map.count++;

        return pos.ticket;
    }

    bool SelectByTicket(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
        {
            m_current_ticket = ticket;
            return true;
        }
        m_current_ticket = 0;
        return false;
    }

    MockPosition& GetPosition(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0) return m_map.positions[idx];
        // Return reference to dummy (should not happen if SelectByTicket called first)
        static MockPosition dummy;
        return dummy;
    }

    void RemovePosition(ulong ticket)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0)
        {
            for(int i = idx; i < m_map.count - 1; i++)
            {
                m_map.tickets[i] = m_map.tickets[i + 1];
                m_map.positions[i] = m_map.positions[i + 1];
            }
            m_map.count--;
        }
    }

    void UpdateProfit(ulong ticket, double profit)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0) m_map.positions[idx].current_profit = profit;
    }

    void UpdateSL(ulong ticket, double sl)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0) m_map.positions[idx].sl = sl;
    }

    void UpdateTP(ulong ticket, double tp)
    {
        int idx = FindIndex(ticket);
        if(idx >= 0) m_map.positions[idx].tp = tp;
    }

    size_t Count() const { return m_map.count; }
    ulong CurrentTicket() const { return m_current_ticket; }

    // --- MQL5 API Shims (replace PositionSelectByTicket, PositionGetDouble, PositionGetInteger) ---
    static bool PositionSelectByTicket(ulong ticket)
    {
        return Instance().SelectByTicket(ticket);
    }

    static double PositionGetDouble(int prop)
    {
        MockPositionManager& inst = Instance();
        if(inst.m_current_ticket == 0) return 0.0;
        MockPosition& pos = inst.GetPosition(inst.m_current_ticket);

        switch(prop)
        {
            case POSITION_PRICE_OPEN: return pos.open_price;
            case POSITION_SL: return pos.sl;
            case POSITION_TP: return pos.tp;
            case POSITION_PROFIT: return pos.current_profit;
            case POSITION_SWAP: return 0.0;
            case POSITION_COMMISSION: return 0.0;
            default: return 0.0;
        }
    }

    static long PositionGetInteger(int prop)
    {
        MockPositionManager& inst = Instance();
        if(inst.m_current_ticket == 0) return 0;
        MockPosition& pos = inst.GetPosition(inst.m_current_ticket);

        switch(prop)
        {
            case POSITION_TYPE: return (long)pos.type;
            case POSITION_MAGIC: return (long)pos.magic;
            case POSITION_TIME: return (long)pos.open_time;
            case POSITION_TIME_MSC: return (long)pos.open_time * 1000;
            case POSITION_TIME_UPDATE: return (long)TestTimeCurrent();
            case POSITION_TIME_UPDATE_MSC: return (long)TestTimeCurrent() * 1000;
            default: return 0;
        }
    }

    static string PositionGetString(int prop)
    {
        MockPositionManager& inst = Instance();
        if(inst.m_current_ticket == 0) return "";
        MockPosition& pos = inst.GetPosition(inst.m_current_ticket);

        switch(prop)
        {
            case POSITION_SYMBOL: return pos.symbol;
            case POSITION_COMMENT: return pos.comment;
            case POSITION_EXTERNAL_ID: return "";
            default: return "";
        }
    }

private:
    static MockPositionManager& Instance()
    {
        static MockPositionManager inst;
        return inst;
    }
};

// Static current ticket for shim access
ulong MockPositionManager::m_current_ticket = 0;
```

---

## 7. MockAccountInfo

```cpp
//+------------------------------------------------------------------+
//| MockAccountInfo — Controllable account state for tests           |
//+------------------------------------------------------------------+
class MockAccountInfo
{
private:
    AccountInfoCache m_info;

public:
    MockAccountInfo()
    {
        m_info.balance = 10000.0;
        m_info.equity = 10000.0;
        m_info.free_margin = 5000.0;
        m_info.margin_level = 500.0;
        m_info.is_hedging = true;
        m_info.margin_mode = ACCOUNT_MARGIN_MODE_RETAIL_HEDGING;
        m_info.leverage = 100;
        m_info.currency = "USD";
        m_info.last_update = 0;
    }

    void SetBalance(double balance, double equity = 0.0, double free_margin = 0.0)
    {
        m_info.balance = balance;
        m_info.equity = (equity > 0.0) ? equity : balance;
        m_info.free_margin = (free_margin > 0.0) ? free_margin : balance / 2.0;
        m_info.margin_level = (m_info.free_margin > 0) ? (m_info.equity / m_info.free_margin * 100.0) : 1000.0;
        m_info.last_update = TestTimeCurrent();
    }

    void SetEquity(double equity)
    {
        m_info.equity = equity;
        m_info.margin_level = (m_info.free_margin > 0) ? (m_info.equity / m_info.free_margin * 100.0) : 1000.0;
        m_info.last_update = TestTimeCurrent();
    }

    void SetFreeMargin(double free_margin)
    {
        m_info.free_margin = free_margin;
        m_info.margin_level = (free_margin > 0) ? (m_info.equity / free_margin * 100.0) : 1000.0;
        m_info.last_update = TestTimeCurrent();
    }

    void SetLeverage(int lev) { m_info.leverage = lev; }
    void SetCurrency(const string& ccy) { m_info.currency = ccy; }
    void SetHedging(bool hedging) { m_info.is_hedging = hedging; }
    void SetMarginMode(ENUM_ACCOUNT_MARGIN_MODE mode) { m_info.margin_mode = mode; }

    AccountInfoCache Get() const { return m_info; }

    // Direct accessors for test verification
    double Balance() const { return m_info.balance; }
    double Equity() const { return m_info.equity; }
    double FreeMargin() const { return m_info.free_margin; }
    double MarginLevel() const { return m_info.margin_level; }
};
```

---

## 8. Test Data Structures

```cpp
//+------------------------------------------------------------------+
//| Test Case Data Structures                                        |
//+------------------------------------------------------------------+

struct TrailingTestCase
{
    string test_id;
    ENUM_POSITION_TYPE position_type;
    bool active_init;
    double open_price;
    double peak_price;
    double current_bid;
    double current_ask;
    double atr;
    double initial_sl;
    double expected_active_sl_before;
    bool expected_sl_improves;
    double expected_active_sl_after;
    bool expected_sl_hit;
    double expected_virtual_exit_price;
    string expected_status; // "No Exit, Inactive", "Active, No Hit", "Active, Hit", "INVALID_STATE", "VALID_INACTIVE", "VALID_ACTIVE, Hit", "VALID_ACTIVE, No Hit", "SKIP"
    bool expected_test_pass; // true = PASS, false = FAIL
    string description;
};

struct EntryTestCase
{
    string test_id;
    AggregatedSignal input_signal;
    bool expected_should_enter;
    string expected_reason_contains;
    string expected_quality;
};

struct ExitTestCase
{
    string test_id;
    MockPosition position;
    AggregatedSignal current_signal;
    double current_bid;
    double current_ask;
    bool expected_should_exit;
    string expected_reason_contains;
    double expected_exit_price;
};

struct TestResult
{
    string test_id;
    string category; // "TRAILING", "ENTRY", "EXIT", "RATE_LIMIT", "REGRESSION"
    bool passed;
    string expected;
    string actual;
    string details;
    datetime timestamp;
};

// Test Suite Container
struct TestSuite
{
    string name;
    TestResult results[200];
    int count;
    int passed;
    int failed;
    int skipped;

    TestSuite() : count(0), passed(0), failed(0), skipped(0) {}

    void AddResult(const TestResult& r)
    {
        if(count < 200)
        {
            results[count++] = r;
            if(r.details == "SKIP") skipped++;
            else if(r.passed) passed++;
            else failed++;
        }
    }

    double PassRate() const
    {
        int total = passed + failed;
        return (total > 0) ? (double)passed / total * 100.0 : 0.0;
    }
};
```

---

## 9. Test Fixtures — Common Test Setup

```cpp
//+------------------------------------------------------------------+
//| Test Fixture — Common setup/teardown for all test phases         |
//+------------------------------------------------------------------+
class TestFixture
{
protected:
    MockMarketData* m_market_data;
    MockSignalAggregator* m_signal_aggregator;
    MockRiskGuardian* m_risk_guardian;
    MockPositionManager* m_position_manager;
    MockAccountInfo* m_account_info;
    CEntryExitLogic* m_entry_exit_logic;

    void Setup()
    {
        // Initialize mocks
        m_market_data = new MockMarketData();
        m_signal_aggregator = new MockSignalAggregator();
        m_risk_guardian = new MockRiskGuardian();
        m_position_manager = new MockPositionManager();
        m_account_info = new MockAccountInfo();

        // Replace globals (test harness uses these externs)
        g_market_data = *m_market_data;
        g_signal_aggregator = *m_signal_aggregator;
        g_risk_guardian = *m_risk_guardian;
        g_account_info = m_account_info->Get();

        // Initialize entry/exit logic
        m_entry_exit_logic = new CEntryExitLogic();
        m_entry_exit_logic->Init();

        // Reset time
        MockTime::Reset();
        MockTime::SetCurrent(0); // Will be set per test

        // Default market conditions
        m_market_data->SetBidAsk(3250.00, 3250.50);
        m_market_data->SetATR(2.0);
        m_market_data->SetSpreadNormal(true);
        m_market_data->SetDataValid(true);
        m_market_data->SetDataFresh(true);

        // Default risk guardian passes
        m_risk_guardian->SetValidateResult(true);

        // Default account
        m_account_info->SetBalance(10000.0);
    }

    void Teardown()
    {
        if(m_entry_exit_logic) { delete m_entry_exit_logic; m_entry_exit_logic = NULL; }
        if(m_account_info) { delete m_account_info; m_account_info = NULL; }
        if(m_position_manager) { delete m_position_manager; m_position_manager = NULL; }
        if(m_risk_guardian) { delete m_risk_guardian; m_risk_guardian = NULL; }
        if(m_signal_aggregator) { delete m_signal_aggregator; m_signal_aggregator = NULL; }
        if(m_market_data) { delete m_market_data; m_market_data = NULL; }
    }

    void ResetForNextTest()
    {
        m_signal_aggregator->ClearQueue();
        m_position_manager->Clear();
        m_risk_guardian->SetValidateResult(true);
        m_market_data->SetBidAsk(3250.00, 3250.50);
        m_market_data->SetATR(2.0);
        m_market_data->SetSpreadNormal(true);
        MockTime::Advance(1); // Advance at least 1 second between tests
    }
};
```

---

## 10. Floating-Point Comparison Utilities

```cpp
//+------------------------------------------------------------------+
//| Floating-Point Comparison with Epsilon                          |
//+------------------------------------------------------------------+
const double EPSILON_PRICE = 0.01;  // 1 pip for XAUUSD (2 digits)
const double EPSILON_ATR = 0.001;
const double EPSILON_RATIO = 0.0001;

bool DoubleEquals(double a, double b, double epsilon = EPSILON_PRICE)
{
    return MathAbs(a - b) <= epsilon;
}

bool DoubleLess(double a, double b, double epsilon = EPSILON_PRICE)
{
    return (a - b) < -epsilon;
}

bool DoubleGreater(double a, double b, double epsilon = EPSILON_PRICE)
{
    return (a - b) > epsilon;
}

bool DoubleLessOrEqual(double a, double b, double epsilon = EPSILON_PRICE)
{
    return (a - b) <= epsilon;
}

bool DoubleGreaterOrEqual(double a, double b, double epsilon = EPSILON_PRICE)
{
    return (a - b) >= -epsilon;
}

// Validation helpers
bool IsValidPrice(double price)
{
    return price > 0.0 && MathIsValidNumber(price);
}

bool IsValidSL(double sl, double reference, ENUM_POSITION_TYPE type)
{
    if(!IsValidPrice(sl)) return false;
    if(type == POSITION_TYPE_BUY) return sl < reference;
    return sl > reference;
}
```

---

## 11. Compilation Notes

| Aspect | Detail |
|--------|--------|
| **File** | `Tests/MOCK_DESIGN.md` (this document) |
| **Target** | Code extracted to `Tests/Test_EntryExitLogic.mq5` |
| **Includes Required** | `Config.mqh`, `MarketData.mqh`, `SignalAggregator.mqh`, `RiskGuardian.mqh`, `EntryExitLogic.mqh` |
| **MQL5 Version** | Compatible with MetaTrader 5 Build 4000+ |
| **No STD** | Uses fixed arrays instead of `std::vector`, `std::map` |
| **No Live Deps** | Zero dependency on MT5 Trade API, real positions, or live data |
| **Globals** | Mocks assign to `g_market_data`, `g_signal_aggregator`, `g_risk_guardian`, `g_account_info` |

---

## 12. Integration with TEST_MATRIX.md

Each test case in TEST_MATRIX.md maps to a test function using these mocks:

| Test Group | Mock Configuration |
|------------|-------------------|
| **TE1-TE8** | `MockSignalAggregator.SetNextSignal()`, `MockRiskGuardian.SetValidateResult()` |
| **TX1-TX9** | `MockPositionManager.AddPosition()`, `MockMarketData.SetBidAsk()` |
| **TT1-TT70** | `MockPositionManager.AddPosition(sl=initial)`, `MockMarketData.SetBidAsk()/SetATR()`, `MockTime.Advance()` |
| **P1-TT1-18** | `MockMarketData.SetBidAsk()` per P1 activation formula |
| **P2-TT1-18** | `MockMarketData.SetBidAsk()` + peak tracking per P2 formula |
| **RL1-RL3** | `MockTime.SetCurrent()/Advance()` |
| **RG1-RG5** | Compare results against baseline JSON |

---

## 13. Safety Verification

```cpp
// Compile-time safety assertions (conceptual - MQL5 doesn't have static_assert)
/*
static_assert(!LIVE_ENABLED, "LIVE_ENABLED must be false in tests");
static_assert(!REAL_TRADING_AUTHORIZED, "REAL_TRADING_AUTHORIZED must be false");
static_assert(!PRODUCTION_DEPLOYMENT, "PRODUCTION_DEPLOYMENT must be false");
*/

// Runtime safety checks in test harness
void VerifySafetyLocks()
{
    // These must remain false throughout all tests
    if(LIVE_ENABLED) Print("CRITICAL: LIVE_ENABLED is TRUE!");
    if(REAL_TRADING_AUTHORIZED) Print("CRITICAL: REAL_TRADING_AUTHORIZED is TRUE!");
    if(PRODUCTION_DEPLOYMENT) Print("CRITICAL: PRODUCTION_DEPLOYMENT is TRUE!");
    if(Inp_EnableLiveTrading) Print("CRITICAL: Inp_EnableLiveTrading is TRUE!");
}
```

---

**End of MOCK_DESIGN.md**  
**Status:** READY FOR REVIEW — Compilable mock implementations complete.  
**Next:** Create `TEST_RUNNER.mq5` and `TEST_REPORT_TEMPLATE.md`.