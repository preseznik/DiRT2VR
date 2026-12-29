#pragma once
#include <cstddef>

// Captured before installing the role hooks. One process owns one race.
// The game's roster and mapping each have eight inline slots.
namespace direct_grid {
inline constexpr unsigned Limit=8;
struct Plan {
    unsigned count{2};
    int cars[Limit]{};
    unsigned guestSlot{};
};
inline Plan active;
inline bool reserved{};
inline unsigned physicalSize{};
inline unsigned PhysicalCount(){return reserved?physicalSize:active.count;}
inline unsigned PhysicalBytes(){return PhysicalCount()*4;}
inline unsigned PhysicalMask(){return (1u<<PhysicalCount())-1u;}
inline unsigned Count(){return active.count;}
inline unsigned Bytes(){return Count()*4;}
inline unsigned Mask(){return (1u<<Count())-1u;}

// The host reports zero at session +0x24. Guests can share a nonzero value.
// Pin it locally for this join. Only the native player ID identifies a driver.
inline bool BindGuestSlot(unsigned slot) {
    if(!slot || slot>=Count() || (active.guestSlot && active.guestSlot!=slot))return false;
    active.guestSlot=slot;
    return true;
}
inline bool MatchesSlot(unsigned slot,bool host) {
    return host ? slot==0 : slot!=0 && slot==active.guestSlot && slot<Count();
}

// A legacy pair can omit the list. An explicit list must include this PC's
// selection and the opposite selection from the role-specific request. A host
// alone in the warm-up arena names its own car for both.
inline bool Parse(const wchar_t* text,std::size_t length,int local,int peer,Plan& out) {
    if(!text || !length || length>Limit*6-1 || local<=0 || peer<=0)return false;
    Plan plan{};plan.count=0;
    unsigned value{},digits{};
    bool foundLocal{},foundPeer{};
    for(std::size_t i=0;i<=length;++i) {
        const wchar_t c=i==length ? L',' : text[i];
        if(c==L',') {
            if(!value || plan.count>=Limit)return false;
            const auto car=static_cast<int>(value);
            plan.cars[plan.count++]=car;
            if(car==local && !foundLocal)foundLocal=true;
            else if(car==peer)foundPeer=true;
            value=digits=0;
        } else {
            if(c<L'0' || c>L'9' || (!digits && c==L'0') || ++digits>5)return false;
            value=10*value+static_cast<unsigned>(c-L'0');
            if(value>32767)return false;
        }
    }
    if(!foundLocal || (plan.count==1 ? peer!=local : !foundPeer))return false;
    out=plan;return true;
}

// Same one-based ordering as the launcher's grid receipt, independent of
// the game's slot order and this machine's local player.
template<class Player> unsigned Ordinal(const Player* players,unsigned index) {
    unsigned position=1;
    for(unsigned i=0;i<Count();++i)
        if(players[i].nativeId<players[index].nativeId)++position;
    return position;
}

// Replication can reorder the participants, and several drivers can use the
// same model. Match each occurrence once, independently of native slot order.
inline bool TakeCar(int model,unsigned& used) {
    for(unsigned i=0;i<Count();++i)
        if(active.cars[i]==model && !(used&(1u<<i))) {used|=1u<<i;return true;}
    return false;
}
}
