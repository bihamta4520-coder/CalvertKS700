//+------------------------------------------------------------------+
//| TestUtils.mqh                                                    |
//| Common test utilities, data structures, and shared functions     |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockEntryExitLogic.mqh"
#include "MockMarketData.mqh"
#include "MockSignalAggregator.mqh"
#include "MockRiskGuardian.mqh"
#include "MockPositionManager.mqh"
#include "MockAccountInfo.mqh"
#include "MockTime.mqh"
#include "MockTrailingState.mqh"
#include "TestResult.mqh"

// --- Safety Lock Macros (also defined in Config.mqh - included above) ---
//#define LIVE_ENABLED                 false
//#define REAL_TRADING_AUTHORIZED      false
//#define PRODUCTION_DEPLOYMENT        false

// --- Test Suite Structure ---
struct TestSuite
{
    string name;
    string category;
    int test_count;
    int passed;
    int failed;
    int skipped;
    double pass_rate;
    TestResult results[500];
    int count;

    void Reset(const string &n, const string &cat)
    {
        name = n;
        category = cat;
        test_count = 0;
        passed = 0;
        failed = 0;
        skipped = 0;
        pass_rate = 0.0;
        count = 0;
        ZeroMemory(results);
    }

    void AddResult(bool passed_result, string details)
    {
        test_count++;
        if(details == "PASS") passed++;
        else if(details == "SKIP") skipped++;
        else failed++;
        if(test_count > 0)
            pass_rate = (double)(passed) / (test_count - skipped) * 100.0;
    }

    void AddResult(const TestResult &r)
    {
        test_count++;
        count++;
        if(count < 500)
            results[count - 1] = r;
        if(r.details == "PASS") passed++;
        else if(r.details == "SKIP") skipped++;
        else failed++;
        if(test_count > 0)
            pass_rate = (double)(passed) / (test_count - skipped) * 100.0;
    }

    double PassRate() const
    {
        int total = test_count - skipped;
        if(total == 0) return 0.0;
        return (double)passed / total * 100.0;
    }
};

// --- Trailing Test Case ---
struct TrailingTestCase
{
    string test_id;
    string name;
    string category;        // "TRAILING_CORE", "INITIAL_SL", "ACTIVE_SL", "GAP_EDGE", "P1_POLICY", "P2_POLICY"
    string policy;          // "P1", "P2", "N/A"
    ENUM_POSITION_TYPE type;
    double open_price;
    double initial_sl;
    double peak_bid;
    double peak_ask;
    double current_bid;
    double current_ask;
    double atr;
    int activation_policy;  // 1 = P1 (Current Price), 2 = P2 (Peak Favorable)
    string expected_status; // Expected: "INVALID_STATE", "VALID_INACTIVE", "VALID_ACTIVE", "VALID_ACTIVE, Hit @ X", "Gap Hit @ X"
    double expected_exit;   // Expected exit price if hit
    string details;         // Additional test info

    // Extended fields used by AddTrailingCase / SimulateTrailingLogic / ValidateTrailingResult
    bool active_init;                      // Whether trailing starts already active
    double expected_active_sl_before;      // Expected active SL before update
    bool expected_sl_improves;             // Whether SL improves
    double expected_active_sl_after;       // Expected active SL after update
    bool expected_sl_hit;                  // Whether SL is hit
    double expected_virtual_exit_price;    // Expected virtual exit price if hit
    bool expected_test_pass;               // Whether this test is expected to pass

    TrailingTestCase()
    {
        test_id = "";
        name = "";
        category = "";
        policy = "N/A";
        type = POSITION_TYPE_BUY;
        open_price = 0;
        initial_sl = 0;
        peak_bid = 0;
        peak_ask = 0;
        current_bid = 0;
        current_ask = 0;
        atr = 2.0;
        activation_policy = 1;
        expected_status = "";
        expected_exit = -1;
        details = "";

        // Extended fields
        active_init = false;
        expected_active_sl_before = 0;
        expected_sl_improves = false;
        expected_active_sl_after = 0;
        expected_sl_hit = false;
        expected_virtual_exit_price = 0;
        expected_test_pass = true;
    }
};

// Type alias for test code compatibility
#define MockAggregatedSignal MockAggregatedSignal

// --- Entry Test Case ---
struct EntryTestCase
{
    string test_id;
    string name;
    MockAggregatedSignal input_signal;
    int signal_score;
    bool signal_valid;
    bool signal_conflict;
    bool spread_normal;
    bool risk_valid;
    string risk_error;
    int time_since_last_entry; // seconds
    string expected_status;    // "ENTRY_APPROVED", "RATE_LIMIT", "REJECT: Invalid signal", etc.
    bool expected_should_enter;
    string expected_reason_contains;
    string expected_quality;
    string details;

    EntryTestCase()
    {
        test_id = "";
        name = "";
        input_signal.Reset();
        signal_score = 85;
        signal_valid = true;
        signal_conflict = false;
        spread_normal = true;
        risk_valid = true;
        risk_error = "";
        time_since_last_entry = 61;
        expected_status = "";
        expected_should_enter = true;
        expected_reason_contains = "";
        expected_quality = "";
        details = "";
    }
};

// --- Exit Test Case ---
struct ExitTestCase
{
    string test_id;
    string name;
    ENUM_POSITION_TYPE type;
    double open_price;
    double sl;
    double tp;
    double current_price;
    double profit;
    int hold_time_minutes;
    MockAggregatedSignal current_signal;
    string expected_status; // "STOP_LOSS_HIT", "TAKE_PROFIT_HIT", "SIGNAL_REVERSAL", "TRAILING_STOP_HIT", "TIME_EXIT", "HOLD"
    double expected_exit;
    string details;

    ExitTestCase()
    {
        test_id = "";
        name = "";
        type = POSITION_TYPE_BUY;
        open_price = 0;
        sl = 0;
        tp = 0;
        current_price = 0;
        profit = 0;
        hold_time_minutes = 0;
        current_signal.Reset();
        expected_status = "";
        expected_exit = -1;
        details = "";
    }
};

// --- Rate Limit Test Case ---
struct RateLimitTestCase
{
    string test_id;
    string name;
    int time_since_last_entry;
    string expected_status;
    string details;

    RateLimitTestCase()
    {
        test_id = "";
        name = "";
        time_since_last_entry = 0;
        expected_status = "";
        details = "";
    }
};

// --- Test Harness Context (singleton holding all mocks) ---
class TestHarness
{
private:
    // Entry/exit logic (value type — MQL5 doesn't support -> on pointers)
    CTestEntryExitLogic m_entry_exit_logic;
    bool m_entry_logic_created;

public:
    TestHarness()
    {
        m_entry_logic_created = false;
    }

    void Setup()
    {
        // Create test-only entry/exit logic instance
        m_entry_exit_logic.Init();
        m_entry_logic_created = true;
    }

    void Teardown()
    {
        MockMarketData* mkt = MockMarketData::Instance();
        mkt.Reset();
        MockSignalAggregator* agg = MockSignalAggregator::Instance();
        agg.ClearQueue();
        MockRiskGuardian* risk = MockRiskGuardian::Instance();
        risk.SetValidateResult(true, "");
        MockPositionManager* pos = MockPositionManager::Instance();
        pos.Clear();
        MockAccountInfo* acc = MockAccountInfo::Instance();
        acc.Reset();
        MockTime::Reset();
        m_entry_logic_created = false;
    }

    // --- Quick access to mocks (call Instance() inline — MQL5 has no -> operator) ---
    // All callers use MockMarketData::Instance().Method() directly

    CTestEntryExitLogic* EntryExitLogic() { return &m_entry_exit_logic; }

    // --- Helper: Run trailing simulation ---
    string SimulateTrailing(const TrailingTestCase &tc)
    {
        // Setup market data
        MockMarketData* market = MockMarketData::Instance();
        market.SetBidAsk(tc.current_bid, tc.current_ask);
        market.SetATR(tc.atr);

        // Inline trailing state (avoid MockTrailingManager reference return issue)
        MockTrailingState state;
        state.Reset(12345, tc.type, tc.open_price, tc.initial_sl, tc.activation_policy);
        state.peak_bid = tc.peak_bid;
        state.peak_ask = tc.peak_ask;
        state.trailing_active = (tc.peak_bid > tc.open_price && tc.type == POSITION_TYPE_BUY) ||
                                  (tc.peak_ask < tc.open_price && tc.type == POSITION_TYPE_SELL);

        // Simulate UpdateTrailingPeaks logic
        double bid = tc.current_bid;
        double ask = tc.current_ask;
        double atr = tc.atr;
        double step = 0.5 * atr;      // TRAILING_STEP_ATR
        double threshold = 1.5 * atr; // TRAILING_START_ATR

        // Initial SL validation (vs Open Price)
        bool initial_sl_valid = false;
        if(tc.type == POSITION_TYPE_BUY)
        {
            initial_sl_valid = (tc.initial_sl > 0 && tc.initial_sl < tc.open_price);
        }
        else
        {
            initial_sl_valid = (tc.initial_sl > 0 && tc.initial_sl > tc.open_price);
        }

        if(!initial_sl_valid)
        {
            return "INVALID_STATE: Initial SL invalid";
        }

        // Active SL validation (vs Peak Price)
        double active_sl = state.active_sl;
        bool active_sl_valid = false;

        if(tc.type == POSITION_TYPE_BUY)
        {
            active_sl_valid = (active_sl > 0 && active_sl <= tc.peak_bid);
        }
        else
        {
            active_sl_valid = (active_sl > 0 && active_sl >= tc.peak_ask);
        }

        if(!active_sl_valid)
        {
            return "INVALID_STATE: Active SL invalid vs peak";
        }

        // Check activation
        bool should_activate = false;
        if(tc.activation_policy == 1) // P1: Current Price
        {
            if(tc.type == POSITION_TYPE_BUY)
                should_activate = (bid - tc.open_price) >= threshold;
            else
                should_activate = (tc.open_price - ask) >= threshold;
        }
        else // P2: Peak Favorable
        {
            if(tc.type == POSITION_TYPE_BUY)
                should_activate = (tc.peak_bid - tc.open_price) >= threshold;
            else
                should_activate = (tc.open_price - tc.peak_ask) >= threshold;
        }

        if(!should_activate)
        {
            return "VALID_INACTIVE";
        }

        // Active - check hit
        bool hit = false;
        double hit_price = 0;

        if(tc.type == POSITION_TYPE_BUY)
        {
            if(bid <= active_sl)
            {
                hit = true;
                hit_price = active_sl; // Virtual exit at SL price
            }
        }
        else
        {
            if(ask >= active_sl)
            {
                hit = true;
                hit_price = active_sl;
            }
        }

        if(hit)
        {
            return "VALID_ACTIVE, Hit @ " + DoubleToString(hit_price, 2);
        }

        return "VALID_ACTIVE, No Hit";
    }

    // --- Helper: Run entry test ---
    string SimulateEntry(const EntryTestCase &tc)
    {
        // Setup mocks
        MockMarketData* market = MockMarketData::Instance();
        market.SetSpreadNormal(tc.spread_normal);

        MockSignalAggregator* signal_agg = MockSignalAggregator::Instance();
        signal_agg.ClearQueue();

        if(tc.signal_valid)
        {
            MockAggregatedSignal sig = MockSignalAggregator::MakeValidBuy(tc.signal_score);
            signal_agg.EnqueueSignal(sig);
        }
        else
        {
            MockAggregatedSignal sig = MockSignalAggregator::MakeInvalid("Mock invalid signal");
            signal_agg.EnqueueSignal(sig);
        }

        MockRiskGuardian* risk_guardian = MockRiskGuardian::Instance();
        risk_guardian.SetValidateResult(tc.risk_valid, tc.risk_error);

        // Advance time if needed
        if(tc.time_since_last_entry > 0)
        {
            MockTime::Advance(tc.time_since_last_entry);
        }

        // Run entry logic
        EntryDecision decision = m_entry_exit_logic.EvaluateEntry();

        if(decision.should_enter)
            return "ENTRY_APPROVED: " + decision.decision_reason;
        else
            return decision.decision_reason;
    }

    // --- Helper: Run exit test (uses virtual position data) ---
    string SimulateExit(const ExitTestCase &tc)
    {
        // Setup market
        MockMarketData* market = MockMarketData::Instance();
        market.SetBidAsk(tc.current_price, tc.current_price);

        // Setup signal
        MockSignalAggregator* signal_agg = MockSignalAggregator::Instance();
        signal_agg.ClearQueue();
        if(tc.current_signal.is_valid)
        {
            MockAggregatedSignal sig = tc.current_signal;
            signal_agg.EnqueueSignal(sig);
        }

        // Advance time
        MockTime::SetCurrent(MockTime::Now() + tc.hold_time_minutes * 60);

        // Run exit logic using virtual position
        ExitDecision decision = m_entry_exit_logic.EvaluateExitVirtual(
            tc.type == POSITION_TYPE_BUY,
            tc.open_price, tc.sl, tc.tp,
            tc.current_price, tc.current_price
        );

        if(decision.should_exit)
            return decision.exit_reason + " @ " + DoubleToString(decision.exit_price, 2);
        else
            return decision.exit_reason;
    }

    // Singleton
    static TestHarness* Instance()
    {
        static TestHarness inst;
        return &inst;
    }
};

// --- Test Runner Base Class ---
class TestRunnerBase
{
protected:
    TestHarness* m_harness;
    TestReporter* m_reporter;

public:
    TestRunnerBase()
    {
        m_harness = TestHarness::Instance();
        m_reporter = TestReporter::Instance();
    }

    virtual void RunAll() = 0;

    void LogStart(string suite_name)
    {
        Print("===== Starting Test Suite: ", suite_name, " =====");
        TestReporter* reporter = m_reporter;
        reporter.Reset(suite_name);
    }

    void LogEnd(string suite_name)
    {
        Print("===== Completed Test Suite: ", suite_name, " =====");
        TestReporter* reporter = m_reporter;
        Print("Total: ", reporter.Total(), " Passed: ", reporter.CountPassed(), " Failed: ", reporter.CountFailed());
    }

    // Assert helper
    bool AssertEquals(string test_id, string test_name, string category,
                      string expected, string actual, string details = "")
    {
        bool passed = (expected == actual);
        string detail = passed ? "PASS" : "FAIL";
        if(StringLen(details) > 0) detail += ": " + details;

        TestResult r;
        r.test_id = test_id;
        r.name = test_name;
        r.category = category;
        r.passed = passed;
        r.expected = expected;
        r.actual = actual;
        r.details = detail;
        r.timestamp = MockTime::Now();
        TestReporter* reporter = m_reporter;
        reporter.AddResult(r);

        if(!passed)
        {
            Print("  FAIL [", test_id, "] Expected: ", expected, " | Actual: ", actual);
        }
        return passed;
    }

    bool AssertContains(string test_id, string test_name, string category,
                        string expected_substring, string actual, string details = "")
    {
        bool passed = StringFind(actual, expected_substring) >= 0;
        string detail = passed ? "PASS" : "FAIL";
        if(StringLen(details) > 0) detail += ": " + details;

        TestResult r;
        r.test_id = test_id;
        r.name = test_name;
        r.category = category;
        r.passed = passed;
        r.expected = "contains: " + expected_substring;
        r.actual = actual;
        r.details = detail;
        r.timestamp = MockTime::Now();
        TestReporter* reporter = m_reporter;
        reporter.AddResult(r);

        if(!passed)
        {
            Print("  FAIL [", test_id, "] Expected to contain: ", expected_substring, " | Actual: ", actual);
        }
        return passed;
    }
};

// --- Global test runner entry point ---
void RunAllTests()
{
    TestHarness* harness = TestHarness::Instance();
    TestHarness* h = harness;
    h.Setup();

    Print("===========================================");
    Print("PHASE 04 REMEDIATION - SIMULATION HARNESS");
    Print("===========================================");
    Print("Safety Locks: LIVE_ENABLED=FALSE, REAL_TRADING_AUTHORIZED=FALSE, PRODUCTION_DEPLOYMENT=FALSE");
    Print("");

    // TODO: Run all test suites here

    h.Teardown();

    // Output reports
    TestReporter* r = TestReporter::Instance();
    string json_report = r.ToJson();
    string md_report = r.ToMarkdown();

    Print("\n=== JSON REPORT ===");
    Print(json_report);
    Print("\n=== MARKDOWN REPORT ===");
    Print(md_report);
}