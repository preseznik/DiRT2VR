#pragma once
#include <cmath>
#include <sstream>
#include <string>
#include <vector>

// A track pack's own sounds as the launcher lists them (ExternalSounds.List in tools/custom-tracks), and where
// and when each one sounds. Nothing of the game in here; pack_sounds.cpp plays them.
namespace vr {
struct PackSound {
    unsigned offset{},bytes{},rate{};    // its 16-bit mono samples in the file
    double nearest{},reach{},volume{};   // full volume up to nearest (m), silent from reach on; 0-1
    double place[3]{};                   // m, at second 0 of the moving scenery's clock
    double every{},at{};                 // s on the moving effects' clock; every 0 is a loop, below 0 a wrecking ball's hit
    double hub[3]{},axis[3]{},rpm{};     // the turn it takes part in, as a rotor's in scenery_motion.h
    std::wstring file;                   // in the pack's folder
};

// The first line is the pack's folder, then one line per sound. Nothing at all when a line does not read.
inline std::vector<PackSound> ReadPackSounds(const std::wstring& list,std::wstring& folder) {
    std::vector<PackSound> sounds;
    std::wistringstream lines(list);
    std::wstring line;
    std::getline(lines,folder);
    while(std::getline(lines,line)) {
        PackSound s;
        std::wistringstream in(line);
        in>>s.offset>>s.bytes>>s.rate>>s.nearest>>s.reach>>s.volume>>s.place[0]>>s.place[1]>>s.place[2]>>s.every>>s.at
          >>s.hub[0]>>s.hub[1]>>s.hub[2]>>s.axis[0]>>s.axis[1]>>s.axis[2]>>s.rpm;
        in.get();
        if(!std::getline(in,s.file) || !s.bytes || s.bytes%2 || !s.rate || !(s.reach>s.nearest) || !(s.volume>0))return {};
        sounds.push_back(std::move(s));
    }
    return sounds;
}

// Where a sound is after `seconds` of the moving scenery's clock, and how fast it moves (m/s).
inline void PlacePackSound(const PackSound& s,double seconds,float position[3],float velocity[3]) {
    const double speed=s.rpm*2*3.14159265358979323846/60,angle=speed*seconds,c=std::cos(angle),n=std::sin(angle);
    const double* k=s.axis;
    const double r[3]={s.place[0]-s.hub[0],s.place[1]-s.hub[1],s.place[2]-s.hub[2]};
    const double along=(k[0]*r[0]+k[1]*r[1]+k[2]*r[2])*(1-c);
    double p[3];
    for(int i=0;i<3;i++) {
        const int u=(i+1)%3,v=(i+2)%3;
        p[i]=r[i]*c+(k[u]*r[v]-k[v]*r[u])*n+k[i]*along;
    }
    for(int i=0;i<3;i++) {
        const int u=(i+1)%3,v=(i+2)%3;
        position[i]=float(s.hub[i]+p[i]);
        velocity[i]=float(speed*(k[u]*p[v]-k[v]*p[u]));
    }
}

// A timed sound goes off when the clock passes `at` and every `every` seconds after it. A clock that jumped
// (loading, a new race) sets nothing off.
inline bool PackSoundDue(const PackSound& s,double before,double now) {
    return s.every>0 && now>before && now-before<.5 && std::floor((now-s.at)/s.every)>std::floor((before-s.at)/s.every);
}
}
