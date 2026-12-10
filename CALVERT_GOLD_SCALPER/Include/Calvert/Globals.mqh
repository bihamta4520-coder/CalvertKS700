//+------------------------------------------------------------------+
//|                                             Globals.mqh          |
//|                        CALVERT GOLD SCALPER                      |
//|                   Global Instance Declarations                   |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_GLOBALS_MQH
#define CALVERT_GLOBALS_MQH

#include "Config.mqh"

//--- Forward Declarations
class CMarketDataEngine;
class CTrade;
class CLogger;
class CPortfolioManager;
class CRiskGuardian;

//--- Global Instance Declarations (extern - defined in main EA file)
extern CMarketDataEngine   g_market_data;
extern CTrade              g_trade;
extern CLogger             g_logger;
extern CPortfolioManager   g_portfolio;
extern CRiskGuardian       g_risk_guardian;

//--- Global State Variables
extern ENUM_SYSTEM_STATE   g_system_state;
extern AccountInfoCache    g_account_info;
extern SignalInfo          g_last_signal;
extern datetime            g_last_signal_time;
extern int                 g_consecutive_errors;
extern datetime            g_last_error_time;

//--- Helper function declarations (to avoid circular includes)
const SymbolInfoCache GetGlobalSymbolInfo();
bool IsGlobalDataFresh(int max_age_seconds = 10);
double GetGlobalAverageSpread(int count = 100);
double GetGlobalATR(int shift = 0);

#endif // CALVERT_GLOBALS_MQH