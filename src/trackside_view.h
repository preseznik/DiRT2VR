#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <string_view>
namespace vr {
// The game's trackside cameras: camera_<route>_<n>, and initial_camera_<route>_<n> for the opening
// shot. Its replay_ cameras ride on the car (replay_driver2, for one) and are not places to stand.
inline bool TracksideCameraName(std::string_view name) {
    return name.starts_with("camera_") || name.starts_with("initial_camera_");
}
// The game's replay cameras mounted on the car: shown as they are, riding with the car like the
// cockpit view when driving, with head tracking. (The replay chase views are chase_close/chase_far.)
// drift_cam_rear, a follow camera behind and to the side, is in every car's cameras.xml and joins
// the cinematic shots about once a lap.
inline bool CarCameraName(std::string_view name) {
    return name.starts_with("replay_") || name=="drift_cam_rear";
}
// The car's own views a replay can show when you pick them (Replay Next Camera): hood, bumper and
// driver. They ride with the car too, like the cockpit view when driving.
inline bool OnboardViewName(std::string_view name) {
    return name=="bonnet" || name=="bumper" || name=="head-cam";
}
// A replay's cinematic (trackside) camera as a place to stand in VR. The view keeps the camera's
// position but stays level and faces the way the camera looked when the shot began, with at least
// a normal field of view: the camera's own zoom and turning are left out, and your head does the
// looking around. A new shot (another camera, a jump of more than a few metres, or a pause in the
// export) turns the view again. Records are the engine's 28 floats: up at 4, left at 8, forward at
// 12, position at 16, field of view, near and far at 20-22.
struct TracksideView {
    static constexpr float JumpMetres=8;
    static constexpr unsigned long long GapMs=500;
    const void* camera{};
    float position[3]{};
    float heading[2]{}; // Level forward, x and z.
    unsigned long long tick{};
    unsigned shots{};
    bool active{},started{};
    void Reset() { *this={}; }
    // The next update starts a new shot (another camera was shown, or the game renamed this one).
    void Cut() { active=false; }
    // Fills out from the native record; false (native view kept) when it cannot.
    bool Update(const void* object,const float* native,unsigned long long now,std::array<float,28>& out,float minimumFov) {
        started=false;
        for(int i:{4,5,6,8,9,10,12,13,14,16,17,18,20,21,22})if(!std::isfinite(native[i]))return false;
        const float dx=native[16]-position[0],dy=native[17]-position[1],dz=native[18]-position[2];
        if(!active || object!=camera || now-tick>GapMs || dx*dx+dy*dy+dz*dz>JumpMetres*JumpMetres) {
            const float length=std::sqrt(native[12]*native[12]+native[14]*native[14]);
            // Looking almost straight up or down: no heading to keep, unless one is known.
            if(length<.2f && !active)return false;
            if(length>=.2f){heading[0]=native[12]/length;heading[1]=native[14]/length;}
            camera=object;active=true;started=true;++shots;
        }
        for(int i=0;i<3;++i)position[i]=native[16+i];
        tick=now;
        // Keep the record's handedness: h = sign((up x forward) . right), with left = -right.
        const float* up=native+4;const float* forward=native+12;const float* left=native+8;
        const float cross[3]{up[1]*forward[2]-up[2]*forward[1],up[2]*forward[0]-up[0]*forward[2],up[0]*forward[1]-up[1]*forward[0]};
        const float h=-(cross[0]*left[0]+cross[1]*left[1]+cross[2]*left[2])>=0?1.f:-1.f;
        for(int i=0;i<28;++i)out[i]=native[i];
        out[4]=0;out[5]=1;out[6]=0;
        // right = h * (world up x forward); the record stores left.
        out[8]=-h*heading[1];out[9]=0;out[10]=h*heading[0];
        out[12]=heading[0];out[13]=0;out[14]=heading[1];
        out[20]=std::max(native[20],minimumFov);
        return true;
    }
};
}
