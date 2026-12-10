//+------------------------------------------------------------------+
//| MockTime.mqh                                                     |
//| Deterministic time control for Strategy Tester                   |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

class MockTime
{
private:
    static datetime s_base_time;
    static int      s_offset_seconds;

public:
    // Initialize to a fixed epoch (2024.01.01 00:00:00)
    static void Reset()
    {
        s_base_time = D'2024.01.01 00:00:00';
        s_offset_seconds = 0;
    }

    // Set absolute time for test scenario
    static void SetCurrent(datetime t)
    {
        s_base_time = t;
        s_offset_seconds = 0;
    }

    // Advance clock by N seconds (for rate limit, time exit tests)
    static void Advance(int seconds)
    {
        s_offset_seconds += seconds;
    }

    // Get current simulated time
    static datetime Now()
    {
        return s_base_time + s_offset_seconds;
    }

    // Helper: seconds since base
    static int ElapsedSeconds()
    {
        return s_offset_seconds;
    }
};

// Static member definitions
datetime MockTime::s_base_time = 0;
int      MockTime::s_offset_seconds = 0;

// Macro to intercept TimeCurrent() in test scope
// Usage: #define TimeCurrent MockTime::Now
// Place at TOP of Test_EntryExitLogic.mq5 before any includes that use TimeCurrent()