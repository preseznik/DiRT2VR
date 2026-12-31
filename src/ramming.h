#pragma once
#include "swinging_ball.h"
#include <vector>

// The warm-up arena's crashes: when another car has rammed this player's, how hard, and which side of each met. Nothing of
// the game in here; ball_hits.cpp feeds it and the lobby's host makes health and points of it (ArenaScore.cs).
namespace vr {
enum class Face { Front=1,Rear,Side,Top };
struct Ram {
    int by{};                    // the other driver's number; 0: a wrecking ball
    double speed{},approach{};   // m/s: how fast they met, and how much of that the other one brought
    Face own{Face::Side},other{Face::Front};
};
struct OtherCar { int id{};CarBox box{};double seconds{}; };

// The side of a car that a direction points out of. For the car that rams, a corner first is still its front.
inline Face FaceTowards(const CarBox& car,const Vec3& out,bool ramming) {
    const double x=std::abs(Dot(out,car.axes[0])),y=std::abs(Dot(out,car.axes[1])),z=Dot(out,car.axes[2]);
    if(y>=.75)return Face::Top;
    if(ramming ? std::abs(z)>=.5 : std::abs(z)>=x)return z>0?Face::Front:Face::Rear;
    return Face::Side;
}
// Whether two cars are within reach of each other, and the way out of the other car: along the side they overlap least on.
inline bool Within(const CarBox& own,const CarBox& other,double reach,Vec3& away) {
    const Vec3 apart=own.middle-other.middle;
    double least=1e9;
    for(const auto* box:{&own,&other})for(const auto& axis:box->axes) {
        double room=reach;
        for(int i=0;i<3;++i)room+=std::abs(Dot(own.axes[i],axis))*own.half[i]+std::abs(Dot(other.axes[i],axis))*other.half[i];
        const double along=Dot(apart,axis),overlap=room-std::abs(along);
        if(overlap<=0)return false;
        if(overlap<least){least=overlap;away=axis*(along<0?-1:1);}
    }
    return true;
}

// Follows this player's car step by step. Being close and fast is not yet a crash: the car also has to be thrown off its way
// within a few steps, more than tyres and brakes can do. How far it is thrown tells a square hit from a graze.
class RamWatch {
    static constexpr double Reach=.4,Least=2,Apart=.5,Jump=3;
    static constexpr int Back=4,Settle=8;
    struct Meeting { bool near{},hit{},done{};double apartAt{-10},closing{},push{};Vec3 away{},before{};int steps{};Ram ram; };
    std::array<Meeting,16> meetings{};
    std::array<Vec3,Back> speeds{};
    Vec3 last{};
    int steps{};
    static void Finish(Meeting& m,std::vector<Ram>& found) {
        m.done=true;
        m.ram.speed=std::min(m.closing,m.push*2.2); // Two cars alike share the blow, so each takes about half of it.
        if(m.ram.speed>=Least)found.push_back(m.ram);
    }
public:
    void Step(const CarBox& own,const std::vector<OtherCar>& others,double seconds,std::vector<Ram>& found) {
        // Put somewhere else by the game: nothing that was going on goes on.
        if(steps && Length(own.middle-last)>Jump){steps=0;for(auto& m:meetings){m={};m.done=true;m.apartAt=seconds;}}
        last=own.middle;
        const Vec3 before=steps<Back?own.velocity:speeds[steps%Back];
        for(const auto& other:others) {
            if(other.id<=0 || other.id>=int(meetings.size()) || std::abs(seconds-other.seconds)>.25)continue;
            auto& m=meetings[other.id];
            Vec3 away;
            if(!Within(own,other.box,Reach,away)) {
                if(m.near) {
                    if(m.hit && !m.done)Finish(m,found);
                    m.near=false;m.apartAt=seconds;
                }
                if(m.done && seconds-m.apartAt>Apart)m={};
                continue;
            }
            m.near=true;
            if(m.done)continue;
            const double closing=Dot(other.box.velocity-own.velocity,away);
            if(!m.hit && closing>m.closing) {
                m.closing=closing;m.away=away;
                m.ram={other.id,0,Dot(other.box.velocity,away),FaceTowards(own,away*-1,false),FaceTowards(other.box,away,true)};
            }
            if(m.closing<Least)continue;
            if(!m.hit && Dot(own.velocity-before,m.away)>=std::max(.8,m.closing*.15)){m.hit=true;m.before=before;}
            if(!m.hit)continue;
            m.push=std::max(m.push,Dot(own.velocity-m.before,m.away));
            if(++m.steps>=Settle)Finish(m,found);
        }
        speeds[steps%Back]=own.velocity;
        // The number only has to tell "too few yet" and the place in the ring.
        steps=steps+1<Back*1000?steps+1:Back;
    }
};
}
