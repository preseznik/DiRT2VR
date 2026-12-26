#pragma once
#include <algorithm>
#include <array>
#include <cmath>
namespace vr {
// How the driver of a foot-powered car pack moves: running on the road under the car, on the spot when it is revved before a start,
// standing when it stands, with the heels dug in when it brakes. Pure arithmetic, no game memory (running_feet.cpp has that).
// Metres and seconds, seen from the side: z forward from the middle of the wheelbase, y up from the road.
struct FootPlace { float y{},z{},pitch{}; };            // the ankle joint; pitch in radians, 0 = the sole flat, toes up positive
struct RunnerInput { float seconds{},speed{},revs{},brake{}; }; // speed forwards in m/s, revs as a share of the limit, brake 0-1

class RunningGait {
public:
    // The game's driver: the ankle joint over the road, and from it the heel, the ball and the tip of the shoe, with the sole flat.
    static constexpr float AnkleHeight=.1015f;
    static constexpr std::array<std::array<float,2>,3> Sole{{{-.060f,-.097f},{.168f,-.1015f},{.250f,-.088f}}};
    static constexpr float StandingAnkle=.500f;

    void Advance(const RunnerInput& now) {
        const float along=std::clamp(now.seconds,-.1f,.1f),dt=std::abs(along); // a replay may run backwards
        const float speed=std::abs(now.speed),steps=Steps(now.revs);
        const auto follow=[dt](float& value,float target,float time) { value+=(target-value)*(1-std::exp(-dt/time)); };
        follow(cadence_,steps*.5f,.10f);
        follow(run_,std::max(Smooth(speed,.3f,1.3f),Smooth(now.revs,.24f,.33f)),.12f); // the revs from which the steps are heard
        follow(brake_,Smooth(speed,.8f,3.f)*Smooth(now.brake,.15f,.60f),.07f);
        // On the road a foot goes back as fast as the road does, as far as a leg reaches: longer strides first, then shorter
        // touches. Revs run away from the speed at a standing start, and the feet with them.
        const float touch=std::max(speed,.1f)/std::max(cadence_,.1f); // the way the car goes in one round of a leg
        stroke_=std::clamp(touch*.5f,.24f,LongestStroke);
        share_=std::clamp(stroke_/touch,.22f,.5f);
        phase_+=(now.speed<0?-1.f:1.f)*cadence_*along;
        phase_-=std::floor(phase_);
        shake_+=dt*13.f;
        shake_-=std::floor(shake_);
        speed_=speed;
    }

    // side: 0 left, 1 right. road: how far the road under this foot has come up, the car being down on its springs. The foot then
    // flies lower over it, so the knee bends no further than on a level road: it would come up through what covers the driver's lap.
    FootPlace Foot(int side,float road=0) const {
        float t=phase_+(side?.5f:0.f);
        t-=std::floor(t);
        Step pose=Running(t,share_,stroke_);
        const Step standing{StandingAnkle+Sole[1][0],0,0};
        // Heels dug in ahead of the driver, scraping.
        const float scrape=std::min(speed_*.05f,1.f)*std::sin(6.2831853f*(shake_+(side?.37f:0.f)));
        const Step braking{.865f+(side?.020f:0.f)+.006f*scrape,.42f+.05f*scrape,.004f*std::abs(scrape)};
        pose=Mix(standing,pose,run_);
        pose=Mix(pose,braking,brake_);
        const FootPlace foot=Ankle(pose);
        const float room=HighestAnkle-road;
        if(foot.y<=room || foot.y<=AnkleHeight)return foot;
        const float share=std::max(0.f,(room-AnkleHeight)/(foot.y-AnkleHeight));
        return Ankle({pose.ball,pose.pitch*share,pose.lift*share});
    }

    float Phase() const { return phase_; }
    float Cadence() const { return cadence_; }
    float Share() const { return share_; }
    float Stroke() const { return stroke_; }
    float Running() const { return run_; }
    float Braking() const { return brake_; }

    // Such a pack's engine sound is the patter of feet, at this many steps a second over the revs (EXTERNAL_PACKS.md tells pack makers).
    static float Steps(float revs) {
        constexpr std::array<std::array<float,2>,8> table{{{.20f,2.2f},{.35f,3.0f},{.50f,4.2f},{.63f,5.4f},{.76f,6.8f},{.90f,8.8f},{1.00f,10.0f},{1.10f,11.2f}}};
        if(!(revs>table.front()[0]))return table.front()[1];
        for(size_t i=1;i<table.size();++i)if(revs<table[i][0]) {
            const float part=(revs-table[i-1][0])/(table[i][0]-table[i-1][0]);
            return table[i-1][1]+(table[i][1]-table[i-1][1])*part;
        }
        return table.back()[1];
    }

private:
    static constexpr float LongestStroke=.45f,Middle=.660f,HighestAnkle=.23f;
    struct Step { float ball{},pitch{},lift{}; };       // where the ball of the foot is, the foot's pitch, its height over the road
    float phase_{},cadence_{1.1f},share_{.5f},stroke_{.24f},run_{},brake_{},shake_{},speed_{};

    static float Smooth(float x,float from,float to) { const float t=std::clamp((x-from)/(to-from),0.f,1.f);return t*t*(3-2*t); }
    static Step Mix(const Step& a,const Step& b,float t) {
        return {a.ball+(b.ball-a.ball)*t,a.pitch+(b.pitch-a.pitch)*t,a.lift+(b.lift-a.lift)*t};
    }
    // A smooth way through values at given times.
    template<size_t N> static float Along(const std::array<std::array<float,2>,N>& keys,float t) {
        if(t<=keys.front()[0])return keys.front()[1];
        for(size_t i=1;i<N;++i)if(t<keys[i][0]) {
            const auto slope=[&](size_t k) { return k==0||k==N-1?0.f:(keys[k+1][1]-keys[k-1][1])/(keys[k+1][0]-keys[k-1][0]); };
            const float span=keys[i][0]-keys[i-1][0],s=(t-keys[i-1][0])/span,a=1-s;
            return keys[i-1][1]*(1+2*s)*a*a+slope(i-1)*span*s*a*a+keys[i][1]*s*s*(3-2*s)-slope(i)*span*s*s*a;
        }
        return keys.back()[1];
    }
    // One round of a foot, from the moment it touches the road.
    static Step Running(float t,float share,float stroke) {
        const float front=Middle+stroke*.5f,back=Middle-stroke*.5f,size=stroke/LongestStroke;
        if(t<share) {
            const float s=t/share;                     // down on the heel, back with the road; the heel comes up
            return {front+(back-front)*s,Along<4>({{{0.f,.16f},{.30f,0.f},{.65f,-.17f},{1.f,-.54f}}},s)*(.4f+.6f*size),0};
        }
        const float u=(t-share)/(1-share),a=1-u;       // up, forwards and down again, still moving back at both ends
        const float pull=-.8f*stroke;
        const float ball=back*(1+2*u)*a*a+pull*u*a*a+front*u*u*(3-2*u)-pull*u*u*a;
        const float pitch=Along<5>({{{0.f,-.54f},{.20f,-.66f},{.52f,-.33f},{.82f,.19f},{1.f,.16f}}},u)*(.4f+.6f*size);
        const float lift=Along<5>({{{0.f,0.f},{.22f,.012f},{.55f,.055f},{.82f,.035f},{1.f,0.f}}},u)*(.5f+.5f*size);
        return {ball,pitch,lift};
    }
    static FootPlace Ankle(const Step& step) {
        const float c=std::cos(step.pitch),s=std::sin(step.pitch);
        float lowest=1;
        for(const auto& p:Sole)lowest=std::min(lowest,p[0]*s+p[1]*c);
        return {step.lift-lowest,step.ball-(Sole[1][0]*c-Sole[1][1]*s),step.pitch};
    }
};
}
