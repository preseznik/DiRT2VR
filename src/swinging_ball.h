#pragma once
#include <algorithm>
#include <array>
#include <cmath>

// A wrecking ball of an external track: how it swings, and what a car gets from it when the two meet. Nothing of the
// game in here; scenery_motion.cpp draws the ball and ball_hits.cpp gives the push to the game's cars.
namespace vr {
using Vec3=std::array<double,3>;
inline Vec3 operator+(const Vec3& a,const Vec3& b) { return {a[0]+b[0],a[1]+b[1],a[2]+b[2]}; }
inline Vec3 operator-(const Vec3& a,const Vec3& b) { return {a[0]-b[0],a[1]-b[1],a[2]-b[2]}; }
inline Vec3 operator*(const Vec3& a,double s) { return {a[0]*s,a[1]*s,a[2]*s}; }
inline double Dot(const Vec3& a,const Vec3& b) { return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]; }
inline Vec3 Cross(const Vec3& a,const Vec3& b) { return {a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]}; }
inline double Length(const Vec3& a) { return std::sqrt(Dot(a,a)); }

struct SwingingBall {
    static constexpr double Turn=2*3.14159265358979323846;
    Vec3 pivot{},axis{},centre{};                  // m; the axis is a unit vector, the centre is where the ball hangs at rest
    double amplitude{},period{1},phase{},radius{}; // radians, seconds, 0-1, m
    bool pushes{};
    bool Valid() const {
        for(double v:{amplitude,period,phase,radius,Dot(pivot,pivot),Dot(centre,centre)})if(!std::isfinite(v))return false;
        return period>=.5 && std::abs(amplitude)<3 && radius>=0 && radius<20 && std::abs(Dot(axis,axis)-1)<.01;
    }
    double Angle(double seconds) const { return amplitude*std::sin(Turn*(seconds/period+phase)); }
    double Rate(double seconds) const { return amplitude*Turn/period*std::cos(Turn*(seconds/period+phase)); }
    Vec3 Centre(double seconds) const {
        const double a=Angle(seconds),c=std::cos(a),s=std::sin(a);
        const Vec3 arm=centre-pivot;
        return pivot+arm*c+Cross(axis,arm)*s+axis*(Dot(axis,arm)*(1-c));
    }
    Vec3 Velocity(double seconds) const { return Cross(axis,Centre(seconds)-pivot)*Rate(seconds); }
};

// A car as a box on its body's axes, with its weight spread evenly over it.
struct CarBox {
    std::array<Vec3,3> axes{};                     // the body's own, in the world
    Vec3 middle{},half{};                          // of the box: in the world, and along the axes
    Vec3 mass{},velocity{},spin{};                 // the centre of mass and its speed (m/s), and radians a second
};
struct BallPush { Vec3 velocity{},spin{},place{};double speed{}; };  // what to add; where, and how fast they met

// The ball weighs far more than any car, so it goes on as if nothing had been in its way.
inline bool Push(const SwingingBall& ball,double seconds,const CarBox& car,BallPush& push) {
    constexpr double Bounce=.25,Most=16,MostSpin=5;
    const Vec3 centre=ball.Centre(seconds),apart=centre-car.middle;
    if(Dot(apart,apart)>std::pow(ball.radius+Length(car.half),2))return false;
    Vec3 nearest=car.middle;
    for(int i=0;i<3;++i)nearest=nearest+car.axes[i]*std::clamp(Dot(apart,car.axes[i]),-car.half[i],car.half[i]);
    Vec3 away=nearest-centre;
    double distance=Length(away);
    if(distance>=ball.radius)return false;
    if(distance<1e-4) {
        // The ball's middle is inside the car: out along the ground, the shortest way between the two middles.
        distance=0;away={-apart[0],0,-apart[2]};
        if(Length(away)<1e-4)away=car.axes[0];
    }
    away=away*(1/Length(away));
    // A car is weak up there and gives way, so the push works nearer to the height of its weight: it is knocked away, not just over.
    Vec3 arm=nearest-car.mass;
    arm=arm-car.axes[1]*(Dot(arm,car.axes[1])*.65);
    const double closing=Dot(car.velocity+Cross(car.spin,arm)-ball.Velocity(seconds),away);
    const double out=std::min((ball.radius-distance)*8,2.5);  // and out of the ball, gently
    const double wanted=closing<-1 ? std::max(-closing*Bounce,out) : out;
    if(closing>=wanted)return false;
    const Vec3 turning=Cross(arm,away);
    Vec3 spin{};
    for(int i=0;i<3;++i) {
        const double a=car.half[(i+1)%3],b=car.half[(i+2)%3];
        spin=spin+car.axes[i]*(Dot(turning,car.axes[i])*3/(a*a+b*b));
    }
    const double strength=std::min((wanted-closing)/(1+Dot(Cross(spin,arm),away)),Most);
    push={away*strength,spin*strength,nearest,std::max(-closing,0.)};
    if(const double turn=Length(push.spin);turn>MostSpin)push.spin=push.spin*(MostSpin/turn);
    return true;
}
}
