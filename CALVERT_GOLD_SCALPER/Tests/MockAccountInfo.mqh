//+------------------------------------------------------------------+
//| MockAccountInfo.mqh                                              |
//| Controllable account state for risk calculations                 |
//+------------------------------------------------------------------+
#property copyright "Calvert Gold Scalper - Phase 04 Remediation"
#property link      "https://github.com/calvert-gold-scalper"
#property version   "1.0.0"

#include "..\Include\Calvert\Config.mqh"
#include "MockTime.mqh"

struct MockAccountInfoCache
{
    double balance;
    double equity;
    double profit;
    double margin;
    double free_margin;
    double margin_level;
    double margin_so_call;
    double margin_so_so;
    int    leverage;
    int    limit_orders;
    int    margin_mode;
    int    trade_mode;
    bool   fifo_close;
    bool   hedge_allowed;
    string currency;
    string company;
    string name;
    string server;
    long   login;
    datetime last_update;

    MockAccountInfoCache()
    {
        balance = 0;
        equity = 0;
        profit = 0;
        margin = 0;
        free_margin = 0;
        margin_level = 0;
        margin_so_call = 0;
        margin_so_so = 0;
        leverage = 0;
        limit_orders = 0;
        margin_mode = 0;
        trade_mode = 0;
        fifo_close = false;
        hedge_allowed = false;
        currency = "";
        company = "";
        name = "";
        server = "";
        login = 0;
        last_update = 0;
    }
};

class MockAccountInfo
{
private:
    MockAccountInfoCache m_info;

public:
    MockAccountInfo()
    {
        Reset();
    }

    void Reset()
    {
        m_info.balance = 10000.0;
        m_info.equity = 10000.0;
        m_info.profit = 0.0;
        m_info.margin = 0.0;
        m_info.free_margin = 5000.0;
        m_info.margin_level = 500.0;
        m_info.margin_so_call = 250.0;
        m_info.margin_so_so = 150.0;
        m_info.leverage = 100;
        m_info.limit_orders = 200;
        m_info.margin_mode = ACCOUNT_MARGIN_MODE_RETAIL_HEDGING;
        m_info.trade_mode = ACCOUNT_TRADE_MODE_DEMO;
        m_info.fifo_close = false;
        m_info.hedge_allowed = true;
        m_info.currency = "USD";
        m_info.company = "Mock Broker";
        m_info.name = "Mock Account";
        m_info.server = "Mock Server";
        m_info.login = 123456;
        m_info.last_update = MockTime::Now();
    }

    void SetBalance(double balance, double equity = 0, double free_margin = 0)
    {
        m_info.balance = balance;
        m_info.equity = (equity > 0) ? equity : balance;
        m_info.free_margin = (free_margin > 0) ? free_margin : balance / 2.0;
        m_info.margin = m_info.balance - m_info.free_margin;
        m_info.margin_level = (m_info.margin > 0) ? (m_info.equity / m_info.margin * 100.0) : 500.0;
        m_info.margin_so_call = m_info.margin_level * 0.5;
        m_info.margin_so_so = m_info.margin_level * 0.3;
        m_info.profit = m_info.equity - m_info.balance;
        m_info.last_update = MockTime::Now();
    }

    void SetLeverage(int lev) { m_info.leverage = lev; }
    void SetHedging(bool hedging) { m_info.hedge_allowed = hedging; }
    void SetMarginMode(int mode) { m_info.margin_mode = mode; }
    void SetTradeMode(int mode) { m_info.trade_mode = mode; }

    // MQL5 API Shim - AccountInfoDouble
    static bool AccountInfoDouble(int property, double &value)
    {
        MockAccountInfo* inst = MockAccountInfo::Instance();
        MockAccountInfoCache info = inst.Get();
        switch(property)
        {
            case ACCOUNT_BALANCE:      value = info.balance;      return true;
            case ACCOUNT_EQUITY:       value = info.equity;       return true;
            case ACCOUNT_PROFIT:       value = info.profit;       return true;
            case ACCOUNT_MARGIN:       value = info.margin;       return true;
            case ACCOUNT_MARGIN_FREE:  value = info.free_margin;  return true;
            case ACCOUNT_MARGIN_LEVEL: value = info.margin_level; return true;
            case ACCOUNT_MARGIN_SO_CALL: value = info.margin_so_call; return true;
            case ACCOUNT_MARGIN_SO_SO: value = info.margin_so_so; return true;
            default:                   return false;
        }
    }

    // MQL5 API Shim - AccountInfoInteger
    static bool AccountInfoInteger(int property, long &value)
    {
        MockAccountInfo* inst = MockAccountInfo::Instance();
        MockAccountInfoCache info = inst.Get();
        switch(property)
        {
            case ACCOUNT_LOGIN:        value = info.login;        return true;
            case ACCOUNT_LEVERAGE:     value = info.leverage;     return true;
            case ACCOUNT_LIMIT_ORDERS: value = info.limit_orders; return true;
            case ACCOUNT_MARGIN_MODE:  value = info.margin_mode;  return true;
            case ACCOUNT_TRADE_MODE:   value = info.trade_mode;   return true;
            case ACCOUNT_FIFO_CLOSE:   value = info.fifo_close;   return true;
            case ACCOUNT_HEDGE_ALLOWED: value = info.hedge_allowed; return true;
            default:                   return false;
        }
    }

    // MQL5 API Shim - AccountInfoString
    static bool AccountInfoString(int property, string &value)
    {
        MockAccountInfo* inst = MockAccountInfo::Instance();
        MockAccountInfoCache info = inst.Get();
        switch(property)
        {
            case ACCOUNT_CURRENCY:     value = info.currency;     return true;
            case ACCOUNT_COMPANY:      value = info.company;      return true;
            case ACCOUNT_NAME:         value = info.name;         return true;
            case ACCOUNT_SERVER:       value = info.server;       return true;
            default:                   return false;
        }
    }

    MockAccountInfoCache Get() const { return m_info; }

    // Singleton instance
    static MockAccountInfo* Instance()
    {
        static MockAccountInfo inst;
        return &inst;
    }
};