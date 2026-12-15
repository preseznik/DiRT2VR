#pragma once
#include <windows.h>
#include <objbase.h>
#include <cmath>
#include <cwchar>
#include <initializer_list>
#include <numbers>

namespace vr {
// The physical wheel's lock-to-lock range and signed, one-based DirectInput
// axis. A reversed binding makes decreasing device values turn right.
struct CockpitWheel {
    int degrees{},axis{};
    GUID device{};
    static CockpitWheel Parse(const wchar_t* text) {
        CockpitWheel result;
        wchar_t guid[40]{};
        if(!text || swscanf_s(text,L"%4d,%2d,%39ls",&result.degrees,&result.axis,guid,40u)!=3 ||
           result.degrees<180 || result.degrees>2520 || !result.axis || std::abs(result.axis)>8 ||
           wcslen(guid)!=38 || guid[0]!=L'{' || guid[37]!=L'}' ||
           FAILED(IIDFromString(guid,&result.device)) || result.device==GUID_NULL)return {};
        return result;
    }
    // The steering_wheel node rotates around local Z. Its parent steer_master
    // supplies the column tilt. Leave the pivot, translation and padding alone.
    bool Pose(float* m,float travel) const {
        if(!degrees || !std::isfinite(travel) || std::abs(travel)>1.f)return false;
        // Unsupported custom rigs keep their authored basis.
        for(int i:{2,6,8,9,10})if(!(std::abs(m[i]-(i==10?1.f:0.f))<.002f))return false;
        const float angle=travel*float(degrees)*(std::numbers::pi_v<float>/360.f);
        m[0]=m[5]=std::cos(angle);
        m[1]=std::sin(angle);m[4]=-m[1];
        return true;
    }
};
inline const CockpitWheel& BoundWheel() {
    static const auto wheel=[] {
        wchar_t text[64]{};
        const auto count=GetEnvironmentVariableW(L"DIRT2VR_COCKPIT_WHEEL",text,64);
        return count && count<64 ? CockpitWheel::Parse(text) : CockpitWheel{};
    }();
    return wheel;
}
float ReadWheelTravel();
}
