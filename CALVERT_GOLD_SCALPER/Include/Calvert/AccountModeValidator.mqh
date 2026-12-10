//+------------------------------------------------------------------+
//|                                              AccountModeValidator.mqh |
//|                        CALVERT GOLD SCALPER                      |
//|              Phase 04: Fail-Closed Account Mode Validation       |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_ACCOUNT_MODE_VALIDATOR_MQH
#define CALVERT_ACCOUNT_MODE_VALIDATOR_MQH

#include "Config.mqh"

// Cache TTL in seconds (file-scope define for MQL5 compatibility)
#define CACHE_TTL_SECONDS 60

//+------------------------------------------------------------------+
//| Account Mode Validation Result                                   |
//+------------------------------------------------------------------+
enum ACCOUNT_MODE_STATUS
{
    ACCOUNT_MODE_VALID_DEMO,      // ACCOUNT_TRADE_MODE_DEMO - ONLY accepted mode
    ACCOUNT_MODE_INVALID_REAL,    // ACCOUNT_TRADE_MODE_REAL - REJECTED
    ACCOUNT_MODE_INVALID_CONTEST, // ACCOUNT_TRADE_MODE_CONTEST - REJECTED
    ACCOUNT_MODE_UNKNOWN,         // Unknown/unrecognized mode - REJECTED (fail-closed)
    ACCOUNT_MODE_ERROR            // API error reading mode - REJECTED (fail-closed)
};

//+------------------------------------------------------------------+
//| Account Mode Validator Class                                     |
//+------------------------------------------------------------------+
class CAccountModeValidator
{
private:
    ACCOUNT_MODE_STATUS m_last_status;
    string              m_last_error;
    datetime            m_last_check_time;

    // Cache to avoid repeated API calls
    int                 m_cached_trade_mode;
    bool                m_cache_valid;
    datetime            m_cache_time;

public:
    CAccountModeValidator()
    {
        m_last_status = ACCOUNT_MODE_UNKNOWN;
        m_last_error = "";
        m_last_check_time = 0;
        m_cached_trade_mode = -1;
        m_cache_valid = false;
        m_cache_time = 0;
    }

    //+------------------------------------------------------------------+
    //| Initialize (called from main EA OnInit)                         |
    //+------------------------------------------------------------------+
    void Init()
    {
        // Initialize cache state
        m_cached_trade_mode = -1;
        m_cache_valid = false;
        m_cache_time = 0;
        m_last_status = ACCOUNT_MODE_UNKNOWN;
        m_last_error = "";
        m_last_check_time = 0;
    }

    //+------------------------------------------------------------------+
    //| Main Validation: Returns true ONLY for DEMO mode                |
    //+------------------------------------------------------------------+
    bool IsDemoModeAllowed(string &error_message)
    {
        ACCOUNT_MODE_STATUS status = GetAccountModeStatus();
        m_last_status = status;

        switch(status)
        {
            case ACCOUNT_MODE_VALID_DEMO:
                error_message = "";
                return true;

            case ACCOUNT_MODE_INVALID_REAL:
                error_message = "REJECTED: REAL account mode not permitted for DEMO gateway";
                return false;

            case ACCOUNT_MODE_INVALID_CONTEST:
                error_message = "REJECTED: CONTEST account mode not permitted for DEMO gateway";
                return false;

            case ACCOUNT_MODE_UNKNOWN:
                error_message = "REJECTED: Unknown account trade mode (fail-closed)";
                return false;

            case ACCOUNT_MODE_ERROR:
                error_message = "REJECTED: Failed to read account trade mode: " + m_last_error;
                return false;
        }

        // Fail-closed default
        error_message = "REJECTED: Unhandled account mode status (fail-closed)";
        return false;
    }

    //+------------------------------------------------------------------+
    //| Get detailed status for logging/audit                           |
    //+------------------------------------------------------------------+
    ACCOUNT_MODE_STATUS GetAccountModeStatus()
    {
        // Check cache first
        if(m_cache_valid && (TimeCurrent() - m_cache_time < CACHE_TTL_SECONDS))
        {
            return MapTradeModeToStatus(m_cached_trade_mode);
        }

        // Read from MQL5 API - use 1-param version for compatibility
        long trade_mode = AccountInfoInteger(ACCOUNT_TRADE_MODE);
        int last_err = (int)GetLastError();
        if(trade_mode == -1L && last_err != 0)
        {
            m_last_error = "AccountInfoInteger(ACCOUNT_TRADE_MODE) failed: " +
                           IntegerToString(last_err);
            m_cache_valid = false;
            return ACCOUNT_MODE_ERROR;
        }

        // Update cache
        m_cached_trade_mode = (int)trade_mode;
        m_cache_valid = true;
        m_cache_time = TimeCurrent();
        m_last_error = "";

        return MapTradeModeToStatus(m_cached_trade_mode);
    }

    //+------------------------------------------------------------------+
    //| Map MQL5 trade mode to our status enum                          |
    //+------------------------------------------------------------------+
    ACCOUNT_MODE_STATUS MapTradeModeToStatus(int trade_mode)
    {
        switch(trade_mode)
        {
            case ACCOUNT_TRADE_MODE_DEMO:
                return ACCOUNT_MODE_VALID_DEMO;
            case ACCOUNT_TRADE_MODE_REAL:
                return ACCOUNT_MODE_INVALID_REAL;
            case ACCOUNT_TRADE_MODE_CONTEST:
                return ACCOUNT_MODE_INVALID_CONTEST;
            default:
                return ACCOUNT_MODE_UNKNOWN;  // Fail-closed for any unknown mode
        }
    }

    //+------------------------------------------------------------------+
    //| Getters for audit/logging                                       |
    //+------------------------------------------------------------------+
    ACCOUNT_MODE_STATUS GetLastStatus() const { return m_last_status; }
    string GetLastError() const { return m_last_error; }
    datetime GetLastCheckTime() const { return m_last_check_time; }

    // Force cache refresh (e.g., after account switch)
    void InvalidateCache()
    {
        m_cache_valid = false;
        m_cache_time = 0;
    }

    //+------------------------------------------------------------------+
    //| IMMEDIATE REVALIDATION - Bypass Cache, Fresh Read               |
    //| Called immediately before EVERY order execution/close/modify    |
    //+------------------------------------------------------------------+
    bool ValidateNow(string &error_message)
    {
        InvalidateCache();  // Force fresh read from MQL5 API
        return IsDemoModeAllowed(error_message);  // Re-use existing logic
    }

    // Human-readable status for logs
    string StatusToString(ACCOUNT_MODE_STATUS status) const
    {
        switch(status)
        {
            case ACCOUNT_MODE_VALID_DEMO:    return "VALID_DEMO";
            case ACCOUNT_MODE_INVALID_REAL:  return "INVALID_REAL";
            case ACCOUNT_MODE_INVALID_CONTEST: return "INVALID_CONTEST";
            case ACCOUNT_MODE_UNKNOWN:       return "UNKNOWN";
            case ACCOUNT_MODE_ERROR:         return "ERROR";
            default:                         return "UNHANDLED";
        }
    }
};

#endif // CALVERT_ACCOUNT_MODE_VALIDATOR_MQH