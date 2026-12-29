// Opponents can disconnect or be disqualified for standing still.
// Let the last driver reach the selected distance before awarding a win.
#include "direct-laps.h"
namespace direct_distance_rule {
using namespace direct_race_progress;
using LastDriverWin=bool(__thiscall*)(void*);
LastDriverWin originalLastDriverWin{};

using Disqualify=void(__thiscall*)(void*,int);
Disqualify originalDisqualify{};
bool freeDriving{};

void __fastcall ApplyPenalty(void* self,void*,int reason) {
    // The local timer loop dispatches five reasons. Skip only its stationary
    // timer before the game marks and broadcasts a DNF. Never rewrite results.
    // The warm-up arena has no route to keep to, so there none of them counts.
    if((reason==1 || (freeDriving && reason>=0 && reason<5)) && _ReturnAddress()==reinterpret_cast<void*>(At(0x86047B)) &&
       verifiedDrivingSession.load(std::memory_order_acquire)) {
        static std::atomic_flag reported=ATOMIC_FLAG_INIT;
        if(!reported.test_and_set())Log(freeDriving ? "DIRECT_RACE free_driving suppressed=1\r\n" : "DIRECT_RACE stationary_dq suppressed=1\r\n");
        return;
    }
    originalDisqualify(self,reason);
}

using SolidCheck=void(__thiscall*)(void*,int,int);
SolidCheck originalSolidCheck{};

void __fastcall KeepSolid(void* self,void*,int passed,int reason) {
    // The game turns a player's car into a ghost for nine reasons. Four suit
    // only a race: 1 the way along the route, 2 under 16 km/h for 2 s, 3 under
    // 48 km/h for 7 s, 4 a lap behind. The arena has no route and its drivers
    // bump each other, so there none of these counts.
    if((passed&255)==0 && reason>=0 && reason<9) {
        static std::atomic<unsigned> reported{};
        if(!(reported.fetch_or(1u<<reason)&(1u<<reason))) {
            char line[64]{};
            sprintf_s(line,"DIRECT_RACE ghost_reason=%d kept=%d\r\n",reason,reason<1 || reason>4);
            Log(line);
        }
        if(reason>=1 && reason<=4)passed=1;
    }
    originalSolidCheck(self,passed,reason);
}

bool InstallPenaltyRule() {
    const auto setting=trace::Environment(L"DIRT2VR_ENGINE_STATIONARY_DQ");
    if(setting.empty() || setting==L"1")return true;
    constexpr unsigned char disqualify[]{0x8B,0x41,0x64,0xC6,0x41,0x6E,0x01,0x8B,0x88,0xEC,0x01,0x00,0x00};
    constexpr unsigned char timerCall[]{0x76,0x08,0x57,0x8B,0xCE,0xE8,0x25,0x28,0xFF,0xFF,0x83,0xC7,0x01};
    constexpr unsigned char solidCheck[]{0x56,0x8B,0xF1,0x57,0x8B,0x7E,0x10,0x85,0xFF,0x0F,0x84,0xC8,0x00,0x00,0x00,0x53,0x8A,0x5C,0x24,0x10};
    freeDriving=setting==L"free";
    if(freeDriving && (!trace::ReadableEqual(reinterpret_cast<void*>(At(0x81E1E0)),solidCheck,sizeof(solidCheck)) ||
        MH_CreateHook(reinterpret_cast<void*>(At(0x81E1E0)),reinterpret_cast<void*>(KeepSolid),
                      reinterpret_cast<void**>(&originalSolidCheck))!=MH_OK))return false;
    return (setting==L"0" || freeDriving) &&
        trace::ReadableEqual(reinterpret_cast<void*>(At(0x852CA0)),disqualify,sizeof(disqualify)) &&
        trace::ReadableEqual(reinterpret_cast<void*>(At(0x860471)),timerCall,sizeof(timerCall)) &&
        MH_CreateHook(reinterpret_cast<void*>(At(0x852CA0)),reinterpret_cast<void*>(ApplyPenalty),
                      reinterpret_cast<void**>(&originalDisqualify))==MH_OK;
}

bool BeforeFinishLine(int target,const Crossing& clock,int local,int driverFlag) {
    return direct_laps::Valid(target) && clock.mode==1 && clock.stopped==0 && clock.listed[local]==0 &&
        clock.laps[local]>0 && clock.laps[local]<target && driverFlag==0;
}

bool __fastcall LastDriverWinAtDistance(void* playerState,void*) {
    const bool award=originalLastDriverWin(playerState);
    if(!award || _ReturnAddress()!=reinterpret_cast<void*>(At(0x8BEF86)))return award;
    const U32 state=reinterpret_cast<U32>(playerState);
    const U32 session=verifiedDrivingSession.load(std::memory_order_acquire);
    if(!session || Read(state+0x58)!=session || Read(state)!=At(0x1337120))return award;
    const auto& l=initial_load_v2::ledger;
    unsigned departed{};
    if(l.session!=session || !BoundRoster(l,&departed) || ConfigLaps(l)!=RxLaps())return award;
    const U32 root=Read(state+0x68);
    unsigned index{};
    while(index<direct_grid::Count() && l.players[index].root!=root)++index;
    if(index==direct_grid::Count() || (departed&(1u<<index)))return award;
    const U32 fsm=native_components::Find(Read,root,At(0x1490690));
    if(Read(fsm)!=At(0x1335C88) || Read(fsm+0x64)!=state)return award;

    const U32 clock=RaceClock(l);
    U32 key{};
    if(!clock || !(Read(At(0x147DE98))&1) || !LoadedAdapterRead(At(0x147DE90),key))return award;
    const int target=Protected(clock+0x14,key,0,254);
    if(target!=RxLaps())return award;
    const int local=static_cast<int>(ReportIndex(l,index));
    if(local>=static_cast<int>(direct_grid::Count()))return award;
    const Crossing crossing=ClockCrossing(l,clock,key);
    int driverFlag=-1,driverReason=-1;
    Policy(root,driverFlag,driverReason);
    if(!BeforeFinishLine(target,crossing,local,driverFlag))return award;
    for(unsigned i=0;i<direct_grid::Count();++i)if(i!=index) {
        // BoundRoster verified detached records and status 7/2. Their old
        // player objects no longer own a policy component we can consult.
        if(departed&(1u<<i))continue;
        int peerFlag=-1,peerReason=-1;
        Policy(l.players[i].root,peerFlag,peerReason);
        if(peerFlag!=1 || peerReason!=1)return award;
    }

    char line[128]{};
    sprintf_s(line,"DIRECT_RACE distance local=%d active_laps=%d clock_laps=%d\r\n",local,target,crossing.laps[local]);
    Log(line);
    return false;
}

bool Install() {
    // The new-lap handler has already recorded the lap before asking whether
    // to award a win by default. The ordinary VehicleFinished path is separate.
    constexpr unsigned char predicate[]{0x83,0xec,0x10,0x8b,0x41,0x58,0x53,0x55,0x56};
    constexpr unsigned char newLapCall[]{0x8b,0xcf,0xe8,0xda,0xb0,0xff,0xff,0x84,0xc0,0x74,0x49};
    return InstallPenaltyRule() &&
        trace::ReadableEqual(reinterpret_cast<void*>(At(0x8BA060)),predicate,sizeof(predicate)) &&
        trace::ReadableEqual(reinterpret_cast<void*>(At(0x8BEF7F)),newLapCall,sizeof(newLapCall)) &&
        MH_CreateHook(reinterpret_cast<void*>(At(0x8BA060)),reinterpret_cast<void*>(LastDriverWinAtDistance),
                      reinterpret_cast<void**>(&originalLastDriverWin))==MH_OK;
}
} // namespace direct_distance_rule
