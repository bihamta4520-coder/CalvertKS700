//+------------------------------------------------------------------+
//|                                              Logger.mqh          |
//|                        CALVERT GOLD SCALPER                      |
//|                      Logging & Analytics Module                  |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_LOGGER_MQH
#define CALVERT_LOGGER_MQH

// #include "Globals.mqh" - removed to avoid circular dependency

//--- Log Levels
enum ENUM_LOG_LEVEL
{
    LOG_DEBUG    = 0,
    LOG_INFO     = 1,
    LOG_WARNING  = 2,
    LOG_ERROR    = 3,
    LOG_CRITICAL = 4
};

//--- Log Categories
enum ENUM_LOG_CATEGORY
{
    CAT_GENERAL        = 0,
    CAT_MARKET_DATA    = 1,
    CAT_SIGNAL         = 2,
    CAT_RISK           = 3,
    CAT_EXECUTION      = 4,
    CAT_POSITION_MGMT  = 5,
    CAT_SYSTEM         = 6,
    CAT_PERFORMANCE    = 7
};

//--- Log Entry Structure
struct LogEntry
{
    datetime        timestamp;
    ENUM_LOG_LEVEL  level;
    ENUM_LOG_CATEGORY category;
    string          message;
    string          context;     // Additional context (function, module, etc.)
    int             error_code;  // GetLastError() if applicable
};

//--- Performance Metrics
struct PerformanceMetrics
{
    // Trade Counts
    int             total_trades;
    int             winning_trades;
    int             losing_trades;
    int             buy_trades;
    int             sell_trades;
    int             seconds_engine_trades;
    int             m1_engine_trades;

    // P&L
    double          net_profit;
    double          gross_profit;
    double          gross_loss;
    double          profit_factor;
    double          max_drawdown;
    double          max_drawdown_percent;

    // Averages
    double          avg_win;
    double          avg_loss;
    double          avg_holding_time_minutes;
    double          expectancy;

    // By Strategy
    double          strategy_perf[5]; // Index by ENUM_STRATEGY_TYPE

    // Costs
    double          total_commission;
    double          total_swap;
    double          total_spread_cost;

    void Reset()
    {
        total_trades           = 0;
        winning_trades         = 0;
        losing_trades          = 0;
        buy_trades             = 0;
        sell_trades            = 0;
        seconds_engine_trades  = 0;
        m1_engine_trades       = 0;
        net_profit             = 0.0;
        gross_profit           = 0.0;
        gross_loss             = 0.0;
        profit_factor          = 0.0;
        max_drawdown           = 0.0;
        max_drawdown_percent   = 0.0;
        avg_win                = 0.0;
        avg_loss               = 0.0;
        avg_holding_time_minutes = 0.0;
        expectancy             = 0.0;
        total_commission       = 0.0;
        total_swap             = 0.0;
        total_spread_cost      = 0.0;
        ArrayInitialize(strategy_perf, 0.0);
    }
};

//--- Logger Class
class CLogger
{
private:
    ENUM_LOG_LEVEL  m_min_level;
    bool            m_log_to_file;
    string          m_log_file_prefix;
    int             m_file_handle;
    PerformanceMetrics m_metrics;
    datetime        m_session_start;

    // In-memory log buffer (for recent logs)
    LogEntry        m_log_buffer[];
    int             m_buffer_size;
    int             m_buffer_head;
    int             m_buffer_count;

public:
    CLogger()
    {
        m_min_level = LOG_INFO;
        m_log_to_file = false;
        m_log_file_prefix = "Calvert_Gold_Scalper";
        m_file_handle = INVALID_HANDLE;
        m_buffer_size = 1000;
        m_buffer_head = 0;
        m_buffer_count = 0;
        ArrayResize(m_log_buffer, m_buffer_size);
        m_session_start = TimeCurrent();
    }

    ~CLogger()
    {
        if(m_file_handle != INVALID_HANDLE)
            FileClose(m_file_handle);
    }

    void Init(ENUM_LOG_LEVEL min_level = LOG_INFO, bool log_to_file = false)
    {
        m_min_level = min_level;
        m_log_to_file = log_to_file;
        m_session_start = TimeCurrent();

        if(m_log_to_file)
        {
            string filename = m_log_file_prefix + "_" + TimeToString(TimeCurrent(), TIME_DATE | TIME_MINUTES) + ".log";
            m_file_handle = FileOpen(filename, FILE_WRITE | FILE_TXT | FILE_ANSI);
            if(m_file_handle == INVALID_HANDLE)
            {
                Print("Logger: Failed to open log file: ", GetLastError());
                m_log_to_file = false;
            }
            else
            {
                Log(LOG_INFO, CAT_SYSTEM, "Logger initialized", "Session started");
            }
        }
    }

    void SetMinLevel(ENUM_LOG_LEVEL level) { m_min_level = level; }
    void EnableFileLogging(bool enable) { m_log_to_file = enable; }

    //--- Core Logging
    void Log(ENUM_LOG_LEVEL level, ENUM_LOG_CATEGORY category, string message, string context = "", int error_code = 0)
    {
        if(level < m_min_level)
            return;

        LogEntry entry;
        entry.timestamp = TimeCurrent();
        entry.level = level;
        entry.category = category;
        entry.message = message;
        entry.context = context;
        entry.error_code = error_code;

        // Add to buffer
        m_log_buffer[m_buffer_head] = entry;
        m_buffer_head = (m_buffer_head + 1) % m_buffer_size;
        if(m_buffer_count < m_buffer_size)
            m_buffer_count++;

        // Format output
        string level_str = GetLevelString(level);
        string cat_str = GetCategoryString(category);
        string time_str = TimeToString(entry.timestamp, TIME_DATE | TIME_MINUTES | TIME_SECONDS);
        string output = "[" + time_str + "] [" + level_str + "] [" + cat_str + "] " + message;

        if(StringLen(context) > 0)
            output += " | " + context;

        if(error_code != 0)
            output += " | Error: " + IntegerToString(error_code);

        // Print to Expert log
        Print(output);

        // Write to file
        if(m_log_to_file && m_file_handle != INVALID_HANDLE)
        {
            FileWriteString(m_file_handle, output + "\r\n");
            FileFlush(m_file_handle);
        }
    }

    //--- Convenience Methods
    void Debug(string message, string context = "") { Log(LOG_DEBUG, CAT_GENERAL, message, context); }
    void Info(string message, string context = "") { Log(LOG_INFO, CAT_GENERAL, message, context); }
    void Warning(string message, string context = "") { Log(LOG_WARNING, CAT_GENERAL, message, context); }
    void Error(string message, string context = "", int error_code = 0) { Log(LOG_ERROR, CAT_GENERAL, message, context, error_code); }
    void Critical(string message, string context = "", int error_code = 0) { Log(LOG_CRITICAL, CAT_GENERAL, message, context, error_code); }

    //--- Category-specific
    void MarketData(string message, ENUM_LOG_LEVEL level = LOG_INFO) { Log(level, CAT_MARKET_DATA, message); }
    void Signal(string message, ENUM_LOG_LEVEL level = LOG_INFO) { Log(level, CAT_SIGNAL, message); }
    void Risk(string message, ENUM_LOG_LEVEL level = LOG_INFO) { Log(level, CAT_RISK, message); }
    void Execution(string message, ENUM_LOG_LEVEL level = LOG_INFO) { Log(level, CAT_EXECUTION, message); }
    void PositionMgmt(string message, ENUM_LOG_LEVEL level = LOG_INFO) { Log(level, CAT_POSITION_MGMT, message); }
    void System(string message, ENUM_LOG_LEVEL level = LOG_INFO) { Log(level, CAT_SYSTEM, message); }
    void Performance(string message, ENUM_LOG_LEVEL level = LOG_INFO) { Log(level, CAT_PERFORMANCE, message); }

    //--- Performance Tracking
    void RecordTrade(const SignalInfo &signal, double profit, double commission, double swap, int holding_minutes)
    {
        m_metrics.total_trades++;

        if(profit > 0)
        {
            m_metrics.winning_trades++;
            m_metrics.gross_profit += profit;
            m_metrics.avg_win = (m_metrics.avg_win * (m_metrics.winning_trades - 1) + profit) / m_metrics.winning_trades;
        }
        else
        {
            m_metrics.losing_trades++;
            m_metrics.gross_loss += fabs(profit);
            m_metrics.avg_loss = (m_metrics.avg_loss * (m_metrics.losing_trades - 1) + fabs(profit)) / m_metrics.losing_trades;
        }

        m_metrics.net_profit = m_metrics.gross_profit - m_metrics.gross_loss;
        m_metrics.total_commission += commission;
        m_metrics.total_swap += swap;

        if(m_metrics.gross_loss > 0)
            m_metrics.profit_factor = m_metrics.gross_profit / m_metrics.gross_loss;

        // Direction tracking
        if(signal.direction == SIGNAL_BUY)
            m_metrics.buy_trades++;
        else if(signal.direction == SIGNAL_SELL)
            m_metrics.sell_trades++;

        // Engine tracking
        if(signal.strategy_type == STRATEGY_LIQUIDITY_REV || signal.strategy_type == STRATEGY_BREAKOUT_RETEST)
            m_metrics.seconds_engine_trades++;
        else
            m_metrics.m1_engine_trades++;

        // Strategy performance
        int strat_idx = (int)signal.strategy_type;
        if(strat_idx >= 0 && strat_idx < 5)
            m_metrics.strategy_perf[strat_idx] += profit;

        // Holding time
        m_metrics.avg_holding_time_minutes = (m_metrics.avg_holding_time_minutes * (m_metrics.total_trades - 1) + holding_minutes) / m_metrics.total_trades;

        // Expectancy
        if(m_metrics.total_trades > 0)
        {
            double win_rate = (double)m_metrics.winning_trades / m_metrics.total_trades;
            double loss_rate = 1.0 - win_rate;
            m_metrics.expectancy = (win_rate * m_metrics.avg_win) - (loss_rate * m_metrics.avg_loss);
        }

        Log(LOG_INFO, CAT_PERFORMANCE, "Trade Closed",
            "Dir=" + EnumToString(signal.direction) +
            " Strat=" + EnumToString(signal.strategy_type) +
            " Profit=" + DoubleToString(profit, 2) +
            " Hold=" + IntegerToString(holding_minutes) + "m");
    }

    void UpdateDrawdown(double current_equity, double peak_equity)
    {
        double dd = peak_equity - current_equity;
        if(dd > m_metrics.max_drawdown)
        {
            m_metrics.max_drawdown = dd;
            if(peak_equity > 0)
                m_metrics.max_drawdown_percent = (dd / peak_equity) * 100.0;
        }
    }

    //--- Report Generation
    string GenerateReport() const
    {
        string report = "\n";
        report += "==========================================\n";
        report += "CALVERT GOLD SCALPER - PERFORMANCE REPORT\n";
        report += "==========================================\n";
        report += "Session Duration: " + TimeToString(TimeCurrent() - m_session_start, TIME_MINUTES | TIME_SECONDS) + "\n";
        report += "\n";
        report += "--- TRADE STATISTICS ---\n";
        report += "Total Trades:        " + IntegerToString(m_metrics.total_trades) + "\n";
        report += "Winning Trades:      " + IntegerToString(m_metrics.winning_trades) + "\n";
        report += "Losing Trades:       " + IntegerToString(m_metrics.losing_trades) + "\n";
        if(m_metrics.total_trades > 0)
            report += "Win Rate:            " + DoubleToString((double)m_metrics.winning_trades / m_metrics.total_trades * 100, 1) + "%\n";
        report += "\n";
        report += "--- P&L ---\n";
        report += "Net Profit:          " + DoubleToString(m_metrics.net_profit, 2) + "\n";
        report += "Gross Profit:        " + DoubleToString(m_metrics.gross_profit, 2) + "\n";
        report += "Gross Loss:          " + DoubleToString(m_metrics.gross_loss, 2) + "\n";
        report += "Profit Factor:       " + DoubleToString(m_metrics.profit_factor, 2) + "\n";
        report += "Max Drawdown:        " + DoubleToString(m_metrics.max_drawdown, 2) + " (" + DoubleToString(m_metrics.max_drawdown_percent, 1) + "%)\n";
        report += "\n";
        report += "--- AVERAGES ---\n";
        report += "Avg Win:             " + DoubleToString(m_metrics.avg_win, 2) + "\n";
        report += "Avg Loss:            " + DoubleToString(m_metrics.avg_loss, 2) + "\n";
        report += "Avg Hold Time:       " + DoubleToString(m_metrics.avg_holding_time_minutes, 1) + " min\n";
        report += "Expectancy:          " + DoubleToString(m_metrics.expectancy, 2) + "\n";
        report += "\n";
        report += "--- BY DIRECTION ---\n";
        report += "BUY Trades:          " + IntegerToString(m_metrics.buy_trades) + "\n";
        report += "SELL Trades:         " + IntegerToString(m_metrics.sell_trades) + "\n";
        report += "\n";
        report += "--- BY ENGINE ---\n";
        report += "Seconds Engine:      " + IntegerToString(m_metrics.seconds_engine_trades) + "\n";
        report += "M1 Engine:           " + IntegerToString(m_metrics.m1_engine_trades) + "\n";
        report += "\n";
        report += "--- BY STRATEGY ---\n";
        string strat_names[5] = {"None", "Liquidity Rev", "Breakout Retest", "Trend Pullback", "Momentum Exp"};
        for(int i = 0; i < 5; i++)
        {
            if(m_metrics.strategy_perf[i] != 0)
                report += strat_names[i] + ": " + DoubleToString(m_metrics.strategy_perf[i], 2) + "\n";
        }
        report += "\n";
        report += "--- COSTS ---\n";
        report += "Total Commission:    " + DoubleToString(m_metrics.total_commission, 2) + "\n";
        report += "Total Swap:          " + DoubleToString(m_metrics.total_swap, 2) + "\n";
        report += "Total Spread Cost:   " + DoubleToString(m_metrics.total_spread_cost, 2) + "\n";
        report += "\n";
        report += "==========================================\n";

        return report;
    }

    void PrintReport()
    {
        Print(GenerateReport());
    }

    PerformanceMetrics GetMetrics() const { return m_metrics; }

    //--- Buffer Access
    int GetLogCount() const { return m_buffer_count; }
    bool GetLogEntry(int index, LogEntry &entry) const
    {
        if(index < 0 || index >= m_buffer_count)
            return false;
        int real_idx = (m_buffer_head - m_buffer_count + index + m_buffer_size) % m_buffer_size;
        entry = m_log_buffer[real_idx];
        return true;
    }

private:
    string GetLevelString(ENUM_LOG_LEVEL level) const
    {
        switch(level)
        {
            case LOG_DEBUG:    return "DEBUG";
            case LOG_INFO:     return "INFO ";
            case LOG_WARNING:  return "WARN ";
            case LOG_ERROR:    return "ERROR";
            case LOG_CRITICAL: return "CRIT ";
            default:           return "UNK  ";
        }
    }

    string GetCategoryString(ENUM_LOG_CATEGORY cat) const
    {
        switch(cat)
        {
            case CAT_GENERAL:       return "GEN   ";
            case CAT_MARKET_DATA:   return "MKT   ";
            case CAT_SIGNAL:        return "SIG   ";
            case CAT_RISK:          return "RISK  ";
            case CAT_EXECUTION:     return "EXEC  ";
            case CAT_POSITION_MGMT: return "POS   ";
            case CAT_SYSTEM:        return "SYS   ";
            case CAT_PERFORMANCE:   return "PERF  ";
            default:                return "UNK   ";
        }
    }
};

//--- Global Logger Instance

#endif // CALVERT_LOGGER_MQH