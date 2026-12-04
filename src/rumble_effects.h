#pragma once
#include <windows.h>
#include <xinput.h>
#include <algorithm>
#include <cmath>
#include <cstdlib>

// Controller rumble arithmetic, kept apart from the hooks for the native tests (see rumble.cpp).
namespace vr::rumble {
// Motion telemetry floats read: [0] game time, [7] speed m/s, [25-28] wheel speeds m/s,
// [29] throttle, [31] brake 0-1, [37] engine rate, [63] max and [64] idle engine rate when the
// packet is long enough to have them.
constexpr int Fields=66,MinimumFields=38;

// The game's own rumble at strength g (1 = unchanged): x (0-1) becomes 1 - (1 - x)^g. Zero stays
// zero; anything else is at least 1.
inline WORD Boosted(WORD speed,double strength) {
    if(!speed || strength==1.0) return speed;
    const double x=speed/65535.0;
    return WORD(std::clamp(std::lround((1.0-std::pow(1.0-x,strength))*65535.0),1L,65535L));
}
// A motor's speed: the strongest of the game's (after the strength) and the added rumble (0-1).
inline WORD Mixed(WORD game,double extra) {
    return std::max(game,WORD(std::clamp(std::lround(extra*65535.0),0L,65535L)));
}

// The engine rate's range: the packet's own max and idle, or learned while driving. Idle is the
// lowest rate seen standing still; max the highest seen, and at least idle x Floor until the
// revs have gone higher, so moderate revs early in an event do not already count as the limiter.
struct EngineRange {
    static constexpr double Floor=4.0;
    double idle{},highest{};
    bool fromPacket{};
    void Reset() { *this={}; }
    void Observe(const float* f,int fields) {
        if(fields>=Fields && f[64]>0.0f && f[63]>f[64]+1.0f) { idle=f[64]; highest=f[63]; fromPacket=true; return; }
        if(fromPacket) return;
        const double rate=f[37];
        if(!(rate>0.0)) return;
        if(std::fabs(double(f[7]))<0.5 && (!idle || rate<idle)) idle=rate;
        highest=std::max(highest,rate);
    }
    double Idle() const { return idle; }
    double Max() const { return fromPacket ? highest : std::max(highest,idle*Floor); }
};

// Engine and braking rumble now: heavy (left) and light (right) motor, 0-1. engineShare and
// brakeShare are the player's Engine and Braking (0-1); nowMs drives the pulses.
struct Extra { double heavy,light,engine,brake; bool locked; };
inline Extra Compute(const float* f,double idle,double max,double engineShare,double brakeShare,unsigned long long nowMs) {
    Extra extra{};
    const double speed=std::fabs(double(f[7])),throttle=std::clamp(double(f[29]),0.0,1.0),brake=std::clamp(double(f[31]),0.0,1.0);
    const double rate=f[37];
    if(engineShare>0.0 && max>idle+1.0 && rate>0.0) {
        const double r=std::clamp((rate-idle)/(max-idle),0.0,1.0);
        extra.engine=engineShare*(0.15+0.85*r*r);
        extra.light=extra.engine;
        // The limiter: an 8 Hz pulse on the heavy motor.
        if(r>0.97 && throttle>0.8 && (nowMs/62)%2) extra.heavy=engineShare*0.35;
    }
    if(brakeShare>0.0 && brake>0.05 && speed>1.0) {
        extra.brake=brakeShare*0.6*brake*std::min(1.0,speed/20.0);
        double slowest=1e9;
        for(int i=25;i<=28;++i) slowest=std::min(slowest,std::fabs(double(f[i])));
        // A wheel turning at under 60% of the car's speed: a lock, or ABS working. 12 Hz.
        if(brake>0.2 && speed>3.0 && slowest<0.6*speed) {
            extra.locked=true;
            const double pulse=brakeShare*((nowMs/40)%2 ? 1.0 : 0.35);
            extra.brake=std::max(extra.brake,pulse);
            extra.light=std::max(extra.light,pulse*0.8);
        }
        extra.heavy=std::max(extra.heavy,extra.brake);
    }
    return extra;
}

// The added rumble stops when no packet came for 0.2 s (menus, loading) or the game time stood
// still for 0.25 s (pause).
inline bool Live(unsigned long long nowMs,unsigned long long receivedMs,unsigned long long timeMovedMs) {
    return receivedMs && nowMs-receivedMs<=200 && nowMs-timeMovedMs<=250;
}

// A controller is in use when its buttons, triggers or sticks moved in the last 20 s. The game's
// own rumble is no sign of use: DiRT 2 keeps rumbling controller 0 while the player drives with a
// keyboard or wheel.
constexpr unsigned long long InputHoldMs=20000;
inline bool Moved(const XINPUT_GAMEPAD& pad) {
    return pad.wButtons || pad.bLeftTrigger>XINPUT_GAMEPAD_TRIGGER_THRESHOLD || pad.bRightTrigger>XINPUT_GAMEPAD_TRIGGER_THRESHOLD ||
           std::abs(pad.sThumbLX)>XINPUT_GAMEPAD_LEFT_THUMB_DEADZONE || std::abs(pad.sThumbLY)>XINPUT_GAMEPAD_LEFT_THUMB_DEADZONE ||
           std::abs(pad.sThumbRX)>XINPUT_GAMEPAD_RIGHT_THUMB_DEADZONE || std::abs(pad.sThumbRY)>XINPUT_GAMEPAD_RIGHT_THUMB_DEADZONE;
}
inline bool InUse(unsigned long long lastInputMs,unsigned long long nowMs) {
    return lastInputMs && nowMs-lastInputMs<InputHoldMs;
}
}
