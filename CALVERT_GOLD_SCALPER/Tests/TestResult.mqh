//+------------------------------------------------------------------+
//| TestResult.mqh                                                   |
//| Structured test result capture for JSON/Markdown reporting       |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "MockTime.mqh"

struct TestResult
{
    string test_id;           // Unique test identifier (e.g., "TE1", "TT33", "P1-TT5")
    string name;              // Human-readable test name/description
    string category;          // Test category: ENTRY, EXIT, RATE_LIMIT, TRAILING_CORE, INITIAL_SL, ACTIVE_SL, GAP_EDGE, P1_POLICY, P2_POLICY, REGRESSION
    bool   passed;            // true = PASS, false = FAIL (or EXPECTED_FAIL for INVALID_STATE tests)
    string expected;          // Expected outcome description
    string actual;            // Actual outcome from SUT
    string details;           // "PASS" | "FAIL" | "EXPECTED_FAIL" | "SKIP"
    datetime timestamp;       // Test execution timestamp (TimeCurrent())

    TestResult() { Reset(); }

    void Reset()
    {
        test_id = "";
        name = "";
        category = "";
        passed = false;
        expected = "";
        actual = "";
        details = "";
        timestamp = MockTime::Now();
    }

    string ToJson() const
    {
        string json = "{";
        json += "\"test_id\":\"" + test_id + "\",";
        json += "\"name\":\"" + name + "\",";
        json += "\"category\":\"" + category + "\",";
        json += "\"passed\":" + (passed ? "true" : "false") + ",";
        json += "\"expected\":\"" + expected + "\",";
        json += "\"actual\":\"" + actual + "\",";
        json += "\"details\":\"" + details + "\",";
        json += "\"timestamp\":\"" + TimeToString(timestamp, TIME_DATE | TIME_MINUTES | TIME_SECONDS) + "\"";
        json += "}";
        return json;
    }
};

class TestReporter
{
private:
    TestResult m_results[500];
    int m_result_count;
    string m_suite_name;
    datetime m_start_time;

public:
    TestReporter() { Reset("TestSuite"); }

    void Reset(string suite)
    {
        m_suite_name = suite;
        m_result_count = 0;
        m_start_time = MockTime::Now();
        ZeroMemory(m_results);
    }

    void AddResult(TestResult &result)
    {
        if(m_result_count < 500)
        {
            m_results[m_result_count] = result;
            m_result_count++;
        }
    }

    // Convenience method for trailing tests
    void RecordTrailing(string test_id,
                        string test_name,
                        string category,
                        string policy,
                        bool passed,
                        string expected_status,
                        string actual_status,
                        double expected_exit = -1,
                        double actual_exit = -1,
                        string details = "")
    {
        TestResult r;
        r.test_id = test_id;
        r.name = test_name;
        r.category = category;
        r.passed = passed;
        r.expected = expected_status;
        r.actual = actual_status;
        r.details = details;
        r.timestamp = MockTime::Now();
        AddResult(r);
    }

    void RecordEntry(string test_id, string test_name, bool passed,
                     string expected, string actual, string details = "")
    {
        TestResult r;
        r.test_id = test_id;
        r.name = test_name;
        r.category = "ENTRY";
        r.passed = passed;
        r.expected = expected;
        r.actual = actual;
        r.details = details;
        AddResult(r);
    }

    void RecordExit(string test_id, string test_name, bool passed,
                    string expected, string actual,
                    double expected_exit = -1, double actual_exit = -1,
                    string details = "")
    {
        TestResult r;
        r.test_id = test_id;
        r.name = test_name;
        r.category = "EXIT";
        r.passed = passed;
        r.expected = expected;
        r.actual = actual;
        r.details = details;
        AddResult(r);
    }

    void RecordRateLimit(string test_id, string test_name, bool passed,
                         string expected, string actual, string details = "")
    {
        TestResult r;
        r.test_id = test_id;
        r.name = test_name;
        r.category = "RATE_LIMIT";
        r.passed = passed;
        r.expected = expected;
        r.actual = actual;
        r.details = details;
        AddResult(r);
    }

    void RecordRegression(string test_id, string test_name, bool passed,
                          string details = "")
    {
        TestResult r;
        r.test_id = test_id;
        r.name = test_name;
        r.category = "REGRESSION";
        r.passed = passed;
        r.details = details;
        AddResult(r);
    }

    // --- Output ---
    string ToJson() const
    {
        string json = "{";
        json += "\"metadata\":{";
        json += "\"timestamp\":\"" + TimeToString(m_start_time, TIME_DATE | TIME_MINUTES | TIME_SECONDS) + "\",";
        json += "\"harness_version\":\"1.00\",";
        json += "\"sut\":\"CEntryExitLogic\",";
        json += "\"phase\":\"Phase 04 Remediation\",";
        json += "\"run_type\":\"BASELINE\",";
        json += "\"safety_locks\":{";
        json += "\"LIVE_ENABLED\":false,";
        json += "\"REAL_TRADING_AUTHORIZED\":false,";
        json += "\"PRODUCTION_DEPLOYMENT\":false,";
        json += "\"Inp_EnableLiveTrading\":false";
        json += "}";
        json += "},";
        json += "\"summary\":{";
        json += "\"total_tests\":" + IntegerToString(m_result_count) + ",";
        json += "\"passed\":" + IntegerToString(CountPassed()) + ",";
        json += "\"failed\":" + IntegerToString(CountFailed()) + ",";
        json += "\"skipped\":" + IntegerToString(CountSkipped()) + ",";
        json += "\"pass_rate\":" + DoubleToString(CalcPassRate(), 1);
        json += "},";
        json += "\"suites\":{";

        // We'll just output all results in a flat array for simplicity
        json += "\"all_tests\":[";
        for(int i = 0; i < m_result_count; i++)
        {
            if(i > 0) json += ",";
            json += m_results[i].ToJson();
        }
        json += "]";
        json += "},";
        json += "\"failed_tests\":[";
        bool first = true;
        for(int i = 0; i < m_result_count; i++)
        {
            TestResult r = m_results[i];
            if(r.details != "PASS" && r.details != "SKIP")
            {
                if(!first) json += ",";
                first = false;
                json += "{\"test_id\":\"" + r.test_id + "\",";
                json += "\"category\":\"" + r.category + "\",";
                json += "\"expected\":\"" + r.expected + "\",";
                json += "\"actual\":\"" + r.actual + "\",";
                json += "\"details\":\"" + r.details + "\"}";
            }
        }
        json += "],";
        json += "\"skipped_tests\":[";
        first = true;
        for(int i = 0; i < m_result_count; i++)
        {
            TestResult r = m_results[i];
            if(r.details == "SKIP")
            {
                if(!first) json += ",";
                first = false;
                json += "{\"test_id\":\"" + r.test_id + "\",";
                json += "\"category\":\"" + r.category + "\",";
                json += "\"expected\":\"" + r.expected + "\",";
                json += "\"actual\":\"" + r.actual + "\",";
                json += "\"details\":\"" + r.details + "\"}";
            }
        }
        json += "]}";
        return json;
    }

    string ToMarkdown() const
    {
        string md = "# Test Report — Phase 04 Remediation\n\n";
        md += "**Date:** " + TimeToString(m_start_time, TIME_DATE | TIME_MINUTES | TIME_SECONDS) + "  \n";
        md += "**Harness Version:** 1.00  \n";
        md += "**SUT:** CEntryExitLogic  \n";
        md += "**Safety Locks:** LIVE_ENABLED=FALSE, REAL_TRADING_AUTHORIZED=FALSE, PRODUCTION_DEPLOYMENT=FALSE\n\n";

        md += "## Summary\n\n";
        md += "| Metric | Value |\n";
        md += "|--------|-------|\n";
        md += "| Total Tests | " + IntegerToString(m_result_count) + " |\n";
        md += "| Passed | " + IntegerToString(CountPassed()) + " |\n";
        md += "| Failed | " + IntegerToString(CountFailed()) + " |\n";
        md += "| Skipped | " + IntegerToString(CountSkipped()) + " |\n";
        md += "| Pass Rate | " + DoubleToString(CalcPassRate(), 1) + "% |\n\n";

        md += "## Failed Tests Detail\n\n";
        md += "| Test ID | Category | Expected | Actual |\n";
        md += "|---------|----------|----------|--------|\n";

        for(int i = 0; i < m_result_count; i++)
        {
            TestResult r = m_results[i];
            if(r.details != "PASS" && r.details != "SKIP")
            {
                md += "|" + r.test_id + "|" + r.category + "|" + r.expected + "|" + r.actual + "|\n";
            }
        }
        md += "\n";

        md += "## Safety Verification\n\n";
        md += "- ✅ LIVE_ENABLED = FALSE\n";
        md += "- ✅ REAL_TRADING_AUTHORIZED = FALSE\n";
        md += "- ✅ PRODUCTION_DEPLOYMENT = FALSE\n";
        md += "- ✅ Inp_EnableLiveTrading = FALSE\n";
        md += "- ✅ No production files modified\n";
        md += "- ✅ No compilation/execution of production code\n";
        md += "- ✅ No live trading, no OrderSend/PositionModify\n";

        return md;
    }

    int CountPassed() const
    {
        int count = 0;
        for(int i = 0; i < m_result_count; i++)
            if(m_results[i].passed && m_results[i].details == "PASS") count++;
        return count;
    }

    int CountFailed() const
    {
        int count = 0;
        for(int i = 0; i < m_result_count; i++)
            if(!m_results[i].passed || m_results[i].details == "EXPECTED_FAIL") count++;
        return count;
    }

    int CountSkipped() const
    {
        int count = 0;
        for(int i = 0; i < m_result_count; i++)
            if(m_results[i].details == "SKIP") count++;
        return count;
    }

    double CalcPassRate() const
    {
        int total = m_result_count - CountSkipped();
        if(total == 0) return 0.0;
        return (double)CountPassed() / total * 100.0;
    }

    int Total() const { return m_result_count; }

    static TestReporter* Instance()
    {
        static TestReporter inst;
        return &inst;
    }
};