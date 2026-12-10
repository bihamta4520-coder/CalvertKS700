//+------------------------------------------------------------------+
//|                                             SecondsEngine.mqh    |
//|                        CALVERT GOLD SCALPER                      |
//|                    Seconds Scalping Signal Engine                |
//+------------------------------------------------------------------+
#property copyright "CALVERT GOLD SCALPER"
#property version   "1.00"

#ifndef CALVERT_SECONDS_ENGINE_MQH
#define CALVERT_SECONDS_ENGINE_MQH

#include "Config.mqh"
#include "MarketData.mqh"
#include "TickVelocity.mqh"
#include "TickMomentum.mqh"
#include "Microstructure.mqh"
#include "StrategicEngine.mqh"
#include "TacticalEngine.mqh"

//--- Forward declarations for global instances
class CMarketDataEngine;
class CTickVelocityEngine;
class CTickMomentumEngine;
class CMicrostructureEngine;
class CStrategicEngine;
class CTacticalEngine;

extern CMarketDataEngine      g_market_data;
extern CTickVelocityEngine    g_tick_velocity;
extern CTickMomentumEngine    g_tick_momentum;
extern CMicrostructureEngine  g_microstructure;
extern CStrategicEngine       g_strategic_engine;
extern CTacticalEngine        g_tactical_engine;

//--- Seconds Scalping Setup
struct ScalpingSetup
{
    ENUM_SIGNAL_DIRECTION direction;
    ENUM_STRATEGY_TYPE    strategy_type;
    double                entry_price;
    double                stop_loss;
    double                take_profit;
    int                   score;              // 0-100
    double                velocity_ratio;     // From tick velocity
    int                   momentum_score;     // From tick momentum
    int                   spread_quality;     // From microstructure
    bool                  reversal_detected;  // From microstructure
    string                pattern_name;       // Microstructure pattern
    string                reasoning;
    datetime              signal_time;
    bool                  is_valid;

    void Reset()
    {
        direction          = SIGNAL_NONE;
        strategy_type      = STRATEGY_NONE;
        entry_price        = 0.0;
        stop_loss          = 0.0;
        take_profit        = 0.0;
        score              = 0;
        velocity_ratio     = 1.0;
        momentum_score     = 0;
        spread_quality     = 0;
        reversal_detected  = false;
        pattern_name       = "";
        reasoning          = "";
        signal_time        = 0;
        is_valid           = false;
    }
};

//--- Seconds Scalping Engine Class
class CSecondsEngine
{
private:
    // State tracking
    datetime               m_last_signal_time;
    int                    m_min_signal_interval; // Minimum seconds between signals
    int                    m_max_hold_seconds;    // Max hold time for scalping

    // Signal filtering
    ENUM_SIGNAL_DIRECTION  m_last_direction;
    int                    m_consecutive_signals;

public:
    CSecondsEngine()
    {
        m_last_signal_time = 0;
        m_min_signal_interval = 30; // 30 seconds minimum between signals
        m_max_hold_seconds = 300;   // 5 minutes max hold
        m_last_direction = SIGNAL_NONE;
        m_consecutive_signals = 0;
    }

    void Init() {}

    //--- Generate scalping signal (called on each tick)
    ScalpingSetup GenerateSignal()
    {
        ScalpingSetup setup;
        setup.Reset();

        if(!AreEnginesReady())
        {
            setup.reasoning = "Engines not ready";
            return setup;
        }

        // Rate limiting
        if(TimeCurrent() - m_last_signal_time < m_min_signal_interval)
        {
            setup.reasoning = "Signal rate limit";
            return setup;
        }

        SymbolInfoCache si = g_market_data.GetSymbolInfo();
        if(!si.is_valid)
        {
            setup.reasoning = "Invalid symbol info";
            return setup;
        }

        double current_price = si.bid;
        double atr = g_market_data.GetATR(0);

        // Get engine data using global instances
        VelocityData vd = g_tick_velocity.GetCurrentVelocity();
        MomentumData md = g_tick_momentum.GetCurrentMomentum();
        SpreadAnalysis sa = g_microstructure.GetSpreadAnalysis();
        MicroReversalSignal rs = g_microstructure.GetReversalSignal();

        setup.velocity_ratio = g_tick_velocity.GetVelocityRatio();
        setup.momentum_score = g_tick_momentum.GetMomentumScore();
        setup.spread_quality = g_microstructure.GetSpreadQualityScore();
        setup.reversal_detected = rs.signal_detected;
        setup.pattern_name = rs.pattern_name;

        // Require minimum spread quality for scalping
        if(setup.spread_quality < 40)
        {
            setup.reasoning = "Spread quality too low: " + IntegerToString(setup.spread_quality);
            return setup;
        }

        // Strategy 1: Microstructure Reversal (highest priority for scalping)
        if(rs.signal_detected && rs.is_valid && rs.strength >= 60)
        {
            setup = GenerateMicroReversalSignal(rs, current_price, atr, si);
            if(setup.is_valid)
                return setup;
        }

        // Strategy 2: Velocity + Momentum Alignment (Scalping with trend)
        if(vd.is_valid && md.is_valid)
        {
            setup = GenerateVelocityMomentumSignal(vd, md, current_price, atr, si);
            if(setup.is_valid)
                return setup;
        }

        // Strategy 3: Spread Squeeze Breakout (from microstructure)
        if(sa.is_narrow && sa.is_expanding && md.is_accelerating)
        {
            setup = GenerateSpreadSqueezeSignal(sa, md, current_price, atr, si);
            if(setup.is_valid)
                return setup;
        }

        setup.reasoning = "No valid scalping setup";
        return setup;
    }

    //--- Check if engines are ready
    bool AreEnginesReady() const
    {
        if(!g_market_data.IsDataValid())
            return false;
        if(!g_tick_velocity.GetCurrentVelocity().is_valid)
            return false;
        if(!g_tick_momentum.GetCurrentMomentum().is_valid)
            return false;
        if(!g_microstructure.GetSpreadAnalysis().is_valid)
            return false;
        return true;
    }

    //--- Check alignment with higher timeframes
    bool IsAlignedWithHigherTimeframes(ENUM_SIGNAL_DIRECTION direction) const
    {
        // Check strategic (M5)
        TrendStructure trend = g_strategic_engine.GetTrendStructure();
        if(trend.is_valid && trend.trend_direction != SIGNAL_NONE)
        {
            if(trend.trend_direction != direction)
                return false; // Counter to strategic trend
        }

        // Check tactical (M1)
        if(!g_tactical_engine.IsAlignedWithStrategic(direction))
            return false;

        return true;
    }

private:
    //--- Generate signal from microstructure reversal
    ScalpingSetup GenerateMicroReversalSignal(const MicroReversalSignal &rs,
                                              double current_price, double atr,
                                              const SymbolInfoCache &si)
    {
        ScalpingSetup setup;
        setup.Reset();

        // Check alignment with higher timeframes
        if(!IsAlignedWithHigherTimeframes(rs.direction))
        {
            setup.reasoning = "Micro reversal counter to higher TF";
            return setup;
        }

        setup.direction = rs.direction;
        setup.strategy_type = STRATEGY_LIQUIDITY_REV; // Micro reversal = liquidity play
        setup.entry_price = rs.entry_price_hint > 0 ? rs.entry_price_hint : current_price;

        if(setup.direction == SIGNAL_BUY)
        {
            setup.stop_loss = rs.stop_loss_hint > 0 ? rs.stop_loss_hint : current_price - atr * 0.8;
            setup.take_profit = setup.entry_price + (setup.entry_price - setup.stop_loss) * 1.5;
        }
        else
        {
            setup.stop_loss = rs.stop_loss_hint > 0 ? rs.stop_loss_hint : current_price + atr * 0.8;
            setup.take_profit = setup.entry_price - (setup.stop_loss - setup.entry_price) * 1.5;
        }

        // Score: base from reversal strength + alignment bonus
        setup.score = (int)(rs.strength * 0.8);
        if(IsAlignedWithHigherTimeframes(rs.direction))
            setup.score += 10;

        // Bonus for good spread quality
        int sq = g_microstructure.GetSpreadQualityScore();
        if(sq > 70)
            setup.score += 5;

        setup.score = MathMin(95, MathMax(0, setup.score));
        setup.pattern_name = rs.pattern_name;
        setup.reasoning = "Micro Reversal: " + rs.pattern_name +
                         " Str=" + DoubleToString(rs.strength, 1) +
                         " Dir=" + EnumToString(rs.direction) +
                         " SpreadQual=" + IntegerToString(sq);
        setup.signal_time = TimeCurrent();
        setup.is_valid = (setup.score >= SIGNAL_MIN_SCORE);

        return setup;
    }

    //--- Generate signal from velocity + momentum alignment
    ScalpingSetup GenerateVelocityMomentumSignal(const VelocityData &vd,
                                                 const MomentumData &md,
                                                 double current_price, double atr,
                                                 const SymbolInfoCache &si)
    {
        ScalpingSetup setup;
        setup.Reset();

        // Need momentum in clear direction
        if(md.direction == SIGNAL_NONE || g_tick_momentum.GetMomentumScore() < 50)
        {
            setup.reasoning = "Momentum unclear or weak";
            return setup;
        }

        // Check alignment
        if(!IsAlignedWithHigherTimeframes(md.direction))
        {
            setup.reasoning = "Velocity/Momentum counter to higher TF";
            return setup;
        }

        // Velocity should be accelerating or at least not decelerating sharply
        double vel_ratio = g_tick_velocity.GetVelocityRatio();
        if(vel_ratio < 0.5) // Strong deceleration
        {
            setup.reasoning = "Velocity decelerating sharply";
            return setup;
        }

        setup.direction = md.direction;
        setup.strategy_type = STRATEGY_MOMENTUM_EXP;
        setup.entry_price = current_price;

        if(setup.direction == SIGNAL_BUY)
        {
            setup.stop_loss = current_price - atr * 0.6;
            setup.take_profit = current_price + (current_price - setup.stop_loss) * 2.0;
        }
        else
        {
            setup.stop_loss = current_price + atr * 0.6;
            setup.take_profit = current_price - (setup.stop_loss - current_price) * 2.0;
        }

        // Score: momentum score + velocity alignment
        setup.score = g_tick_momentum.GetMomentumScore();
        if(md.is_accelerating)
            setup.score += 10;
        if(vel_ratio > 1.2)
            setup.score += 5;

        setup.score = MathMin(90, setup.score);
        setup.reasoning = "Vel/Mom Alignment: MomScore=" + IntegerToString(g_tick_momentum.GetMomentumScore()) +
                         " VelRatio=" + DoubleToString(vel_ratio, 2) +
                         " Dir=" + EnumToString(md.direction) +
                         " State=" + EnumToString(g_tick_momentum.GetMomentumState());
        setup.signal_time = TimeCurrent();
        setup.is_valid = (setup.score >= SIGNAL_MIN_SCORE);

        return setup;
    }

    //--- Generate signal from spread squeeze breakout
    ScalpingSetup GenerateSpreadSqueezeSignal(const SpreadAnalysis &sa,
                                              const MomentumData &md,
                                              double current_price, double atr,
                                              const SymbolInfoCache &si)
    {
        ScalpingSetup setup;
        setup.Reset();

        if(md.direction == SIGNAL_NONE)
        {
            setup.reasoning = "Spread squeeze but no momentum direction";
            return setup;
        }

        if(!IsAlignedWithHigherTimeframes(md.direction))
        {
            setup.reasoning = "Spread squeeze counter to higher TF";
            return setup;
        }

        setup.direction = md.direction;
        setup.strategy_type = STRATEGY_BREAKOUT_RETEST; // Squeeze breakout
        setup.entry_price = current_price;

        if(setup.direction == SIGNAL_BUY)
        {
            setup.stop_loss = current_price - atr * 0.7;
            setup.take_profit = current_price + (current_price - setup.stop_loss) * 1.8;
        }
        else
        {
            setup.stop_loss = current_price + atr * 0.7;
            setup.take_profit = current_price - (setup.stop_loss - current_price) * 1.8;
        }

        // Score based on spread quality + momentum
        setup.score = 55 + (g_microstructure.GetSpreadQualityScore() > 60 ? 10 : 0) + (g_tick_momentum.GetMomentumScore() > 60 ? 10 : 0);
        setup.score = MathMin(85, setup.score);

        setup.pattern_name = "Spread Squeeze Breakout";
        setup.reasoning = "Spread Squeeze: Ratio=" + DoubleToString(sa.spread_ratio, 2) +
                         " Vel=" + DoubleToString(sa.spread_velocity, 2) +
                         " MomScore=" + IntegerToString(g_tick_momentum.GetMomentumScore()) +
                         " Dir=" + EnumToString(md.direction);
        setup.signal_time = TimeCurrent();
        setup.is_valid = (setup.score >= SIGNAL_MIN_SCORE);

        return setup;
    }
};

//--- Global instance declaration
extern CSecondsEngine g_seconds_engine;

#endif // CALVERT_SECONDS_ENGINE_MQH