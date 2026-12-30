// Check the local player, allocator and peer routing before each step of
// the game's transition from the lobby into an already running race.
namespace late_racer_transition_v1 {
using U32 = uint32_t;
enum class Phase : U32 { BeforeLookup=1, BeforeReady, BeforeTransition, AfterTransition, Closed };
enum class State : U32 { Empty, Failed, AwaitClosure, Complete };
enum class Failure : U32 { None, Current, Graph, Lookup, NotReady, Closure };
struct Owners {
    U32 image, game, session, data, localRoot, fsm, c28, ba0;
    U32 readiness, notifier, notifierArray, notifierCount;
    U32 thread, callback, scope, allocator, localId;
};
struct View {
    Owners owner;
    U32 current, currentDescriptor, sourceDescriptor, targetDescriptor;
    U32 sessionDescriptor, sourceSession, targetSession;
    U32 sourceRoot, targetRoot, targetFromSameMap;
    U32 sourceEnabled, targetEnabled, sourceActive, targetActive;
    U32 notifierArgument, scopeOpen;
};
struct Receipt {
    U32 attempted=0, currentChecks=0, lastPhase=0;
    U32 lookupEntered=0, lookupReturned=0, lookupValue=0;
    U32 readyEntered=0, readyReturned=0, readyValue=0;
    U32 transitionEntered=0, transitionReturned=0, closureAccepted=0;
    Failure failure=Failure::None;
};
inline bool Pointer(U32 v) { return v>=0x10000 && v<=0x7ffffffb; }
inline U32 At(const Owners& o,U32 preferred) { return o.image+preferred-0x400000; }
inline bool Same(const Owners& a,const Owners& b) {
    return a.image==b.image && a.game==b.game && a.session==b.session &&
        a.data==b.data && a.localRoot==b.localRoot && a.fsm==b.fsm &&
        a.c28==b.c28 && a.ba0==b.ba0 && a.readiness==b.readiness &&
        a.notifier==b.notifier && a.notifierArray==b.notifierArray &&
        a.notifierCount==b.notifierCount && a.thread==b.thread &&
        a.callback==b.callback && a.scope==b.scope &&
        a.allocator==b.allocator && a.localId==b.localId;
}
inline bool Input(const Owners& o) {
    return Pointer(o.image) && o.image<=0x60000000 && Pointer(o.game) &&
        Pointer(o.session) && Pointer(o.data) && Pointer(o.localRoot) &&
        Pointer(o.fsm) && Pointer(o.c28) && Pointer(o.ba0) && o.c28!=o.ba0 &&
        Pointer(o.readiness) && Pointer(o.notifier) && Pointer(o.notifierArray) &&
        o.notifierCount<=27 && o.thread && o.callback && Pointer(o.scope) &&
        Pointer(o.allocator) && o.localId>0 && o.localId<=255;
}
inline bool Graph(const Owners& o,const View& v,Phase phase) {
    const bool after=phase==Phase::AfterTransition || phase==Phase::Closed;
    return Same(o,v.owner) && v.current==(after?o.ba0:o.c28) &&
        v.currentDescriptor==At(o,after?0x1490ba0:0x1490c28) &&
        v.sourceDescriptor==At(o,0x1490c28) && v.targetDescriptor==At(o,0x1490ba0) &&
        v.sessionDescriptor==At(o,0x1490bd0) &&
        v.sourceSession==o.session && v.targetSession==o.session &&
        v.sourceRoot==o.localRoot && v.targetRoot==o.localRoot &&
        v.targetFromSameMap==o.ba0 && v.sourceEnabled==1 && v.targetEnabled==1 &&
        v.sourceActive==(after?0u:1u) && v.targetActive==(after?1u:0u) &&
        v.notifierArgument==o.fsm && v.scopeOpen==(phase==Phase::Closed?0u:1u);
}
class Attempt {
    Owners owner_{};
    State state_=State::Empty;
    Receipt receipt_{};
    template<class Permission> bool Check(Permission& p,Phase phase) {
        receipt_.lastPhase=static_cast<U32>(phase); ++receipt_.currentChecks;
        View v{};
        if(!p.Current(phase,owner_,v)) { receipt_.failure=Failure::Current; return false; }
        if(!Graph(owner_,v,phase)) { receipt_.failure=Failure::Graph; return false; }
        return true;
    }
public:
    State Status() const { return state_; }
    const Receipt& Result() const { return receipt_; }
    template<class Permission,class Native>
    bool Run(const Owners& owner,Permission& permission,Native& native) {
        if(state_!=State::Empty) return false;
        state_=State::Failed; receipt_.attempted=1; owner_=owner;
        if(!Input(owner_)) { receipt_.failure=Failure::Graph; return false; }
        if(!Check(permission,Phase::BeforeLookup)) return false;
        receipt_.lookupEntered=1;
        receipt_.lookupValue=native.Lookup(owner_.fsm,At(owner_,0x1490ba0));
        receipt_.lookupReturned=1;
        if(receipt_.lookupValue!=owner_.ba0) { receipt_.failure=Failure::Lookup; return false; }
        if(!Check(permission,Phase::BeforeReady)) return false;
        receipt_.readyEntered=1;
        receipt_.readyValue=native.Ready(owner_.readiness);
        receipt_.readyReturned=1;
        if(receipt_.readyValue!=1) { receipt_.failure=Failure::NotReady; return false; }
        if(!Check(permission,Phase::BeforeTransition)) return false;
        receipt_.transitionEntered=1;
        native.Transition(owner_.fsm,receipt_.lookupValue);
        receipt_.transitionReturned=1;
        if(!Check(permission,Phase::AfterTransition)) return false;
        state_=State::AwaitClosure;
        return true;
    }
    template<class Permission> bool Closed(Permission& permission) {
        if(state_!=State::AwaitClosure) return false;
        state_=State::Failed;
        if(!Check(permission,Phase::Closed)) return false;
        if(!permission.ScopeRestored(owner_)) { receipt_.failure=Failure::Closure; return false; }
        receipt_.closureAccepted=1; state_=State::Complete;
        return true;
    }
};
}


// Pure DWORD reader. No process API, native calls, object writes or scope grant.
namespace late_racer_runtime_v1 {
using U32=uint32_t;
namespace t=late_racer_transition_v1;
enum class Gate:U32 { None, Input, Read, Budget, Pointer, Type, Field, Bound,
 Map, State, Notifier, OptionalTask, Peer, Changed, FirstReadinessUnknown,
 NotifierUnknown, Scope, Code, Call };
struct Failure { Gate gate{};U32 address{},actual{},expected{}; };
struct Cell { U32 address{},value{}; };
struct Observer { U32 pointer{},table{},callback{},target{},targetTable{},active{},targetCallback{}; };
struct Peer { U32 slot{},control{},refs{},owner{},payload{}; };
struct LocalRoute {
 U32 valid{},publisher{},pending{},destination{},peer{},tracked{},provider{},model{},body{},slot{},registrations{},map{},record{},roster{};
};
struct Facts {
 LocalRoute route{};
 t::Owners owner{};
 U32 localCar{},identity{},network{},networkAllocator{},container{},holder{},sessionRoot{},stateRoot{},boolSeed{},counterSeed{};
 U32 sessionFsm{},sessionState{},sessionMode{},timerTable{},timerCall{};
 U32 first{},firstTable{},firstCall{},firstContext{},firstLock{},firstProtectedOwner{},firstProtectedHandle{},firstProtectedIndex{},firstProtectedBuffer{},firstProtectedByte{},second{},secondTable{},secondCall{};
 U32 protectedOwner{},protectedHandle{},protectedIndex{},protectedBuffer{},protectedByte{};
 U32 task{},taskTable{},taskAllocator{},worker{},workerTable{},workerCallback{},workerData{},nested{},nestedTable{},nestedFlag{};
 U32 taskFlag{},taskFlagPointer{},timeout{},event[3]{},eventTable[3]{},eventHandle[3]{};
 U32 peerBegin{},peerEnd{},peerCount{},notifierUnknown{},entryChecks{},peerResetWords{};
 Observer observers[27]{};Peer peers[16]{};
 t::View view{};
};
inline bool Pointer(U32 p){return t::Pointer(p);}
inline U32 Rotate(U32 x,U32 n){return (x<<n)|(x>>(32-n));}
inline U32 Hash(U32 key){
 U32 a=0xdeadbef3u+key,b=0xdeadbef3u,c=0xdeadbef3u;
 c=(c^b)-Rotate(b,14);a=(a^c)-Rotate(c,11);b=(b^a)-Rotate(a,25);
 c=(c^b)-Rotate(b,16);a=(a^c)-Rotate(c,4);b=(b^a)-Rotate(a,14);
 return (c^b)-Rotate(b,24);
}
template<class Read> class Inspector {
 Read&read_;U32 image_{};
public:
 static constexpr U32 Limit=4096;
 Cell cells[Limit]{};U32 count{},calls{};Failure failure{};
 explicit Inspector(Read&read,U32 image):read_(read),image_(image){}
 U32 At(U32 p)const{return image_+p-0x400000;}
 bool Fail(Gate g,U32 a=0,U32 v=0,U32 e=0){if(failure.gate==Gate::None)failure={g,a,v,e};return false;}
 bool Word(U32 a,U32&v){
  if(!Pointer(a))return Fail(Gate::Pointer,a);
  // Every repeated lookup is an actual read; changed owner cells refuse.
  if(calls++>=Limit*4)return Fail(Gate::Budget,a,calls,Limit*4);
  if(!read_(a,v))return Fail(Gate::Read,a);
  for(U32 i=0;i<count;++i)if(cells[i].address==a)return cells[i].value==v||Fail(Gate::Changed,a,v,cells[i].value);
  if(count==Limit)return Fail(Gate::Budget,a,count,Limit);
  cells[count++]={a,v};return true;
 }
 bool Eq(U32 a,U32 e,Gate g=Gate::Field){U32 v{};return Word(a,v)&&(v==e||Fail(g,a,v,e));}
 bool Ptr(U32 a,U32&v){return Word(a,v)&&(Pointer(v)||Fail(Gate::Pointer,a,v));}
 bool Typed(U32 p,U32 table){return Pointer(p)&&Eq(p,At(table),Gate::Type);}
 bool Byte(U32 a,U32&v){if(!Word(a,v))return false;v&=255;return true;}
 bool Stable(){for(U32 i=0;i<count;++i){U32 v{};if(calls++>=Limit*4)return Fail(Gate::Budget,cells[i].address);if(!read_(cells[i].address,v))return Fail(Gate::Read,cells[i].address);if(v!=cells[i].value)return Fail(Gate::Changed,cells[i].address,v,cells[i].value);}return true;}
 // Matches the source hash bucket/lower-bound lookup. Traverses only this bucket.
 bool Component(U32 root,U32 preferred,U32&value){
  U32 begin{},end{},current{},stop{},size{};
  if(!Ptr(root+0x3c,begin)||!Word(root+0x40,end)||end<begin||(end-begin)%4)return Fail(Gate::Map,root+0x3c);
  size=(end-begin)/4;if(size<2||size>4097)return Fail(Gate::Bound,root+0x40,size,4097);
  const U32 key=At(preferred),index=Hash(key)%(size-1);
  if(!Word(begin+4*index,current)||!Word(begin+4*(index+1),stop))return false;
  U32 visited[256]{},n=0;
  while(current!=stop){
   if(!Pointer(current)||n==256)return Fail(Gate::Bound,current,n,256);
   for(U32 i=0;i<n;++i)if(visited[i]==current)return Fail(Gate::Map,current);
   visited[n++]=current;U32 name{};
   if(!Word(current+8,name))return false;
   if(name>=key)return name==key?Ptr(current+12,value):Fail(Gate::Map,current+8,name,key);
   if(!Word(current+4,current))return false;
  }
  return Fail(Gate::Map,root,key);
 }
 bool State(U32 state,U32 table,U32 desc,U32 session,U32 common,U32 root,U32 active){
  U32 flags{},getter{},op{};
  if(!Typed(state,table)||!Eq(state+0x58,session)||!Eq(state+0x64,common)||!Eq(state+0x68,root)||!Word(state+0x60,flags))return false;
  if((flags&0xffff)!=(1u+(active<<8)))return Fail(Gate::State,state+0x60,flags&0xffff,1u+(active<<8));
  if(!Ptr(At(table),getter)||!Word(getter,op)||(op&255)!=0xb8||!Eq(getter+1,At(desc))||!Word(getter+5,op)||(op&255)!=0xc3)return Fail(Gate::State,getter);
  U32 ancestor=At(desc),seen[16]{},countSeen=0;
  while(ancestor!=At(0x1490698)){
   if(!Pointer(ancestor)||countSeen==16)return Fail(Gate::State,ancestor);
   for(U32 i=0;i<countSeen;++i)if(seen[i]==ancestor)return Fail(Gate::State,ancestor);
   seen[countSeen++]=ancestor;if(!Word(ancestor,ancestor))return false;
  }
  return true;
 }
 bool Notifier(Facts&f){
  auto&o=f.owner;
  if(!Component(o.fsm,0x1490888,o.notifier)||!Typed(o.notifier,0x1335068)||!Eq(o.notifier+0x10,o.fsm)||
     !Word(o.notifier+0x20,o.notifierArray)||o.notifierArray!=o.notifier+0x30||!Eq(o.notifier+0x24,27)||!Word(o.notifier+0x28,o.notifierCount)||o.notifierCount>27)return Fail(Gate::Notifier,o.notifier);
  for(U32 i=0;i<o.notifierCount;++i){auto&v=f.observers[i];if(!Word(o.notifierArray+4*i,v.pointer))return false;if(!v.pointer)continue;
   for(U32 j=0;j<i;++j)if(f.observers[j].pointer==v.pointer)return Fail(Gate::Notifier,o.notifierArray+4*i,v.pointer);
   if(!Ptr(v.pointer,v.table)||!Ptr(v.table+8,v.callback)||!Ptr(v.pointer+4,v.target))return false;
   bool known=false;
   if(v.table==At(0x1336f38)&&v.callback==At(0x8c2ec0)){
    if(!Ptr(v.target,v.targetTable)||!Byte(v.target+0x61,v.active)||!Ptr(v.targetTable+0x2c,v.targetCallback))return false;
    // BA0's known no-op notification or any inactive state is inert. C28
    // will have exited before the reverse notifier loop. Its exact identity
    // has been independently pinned by State(), so no copied flags grant it.
    known=v.target==o.c28 || (v.target==o.ba0&&v.targetTable==At(0x1337120)&&v.targetCallback==At(0x8c5870));
    // Other inactive receivers are captured, but not assumed to remain inactive
    // across earlier observer calls. They require their own source qualification.
   }
   // Exact wrapper83E770 tests the notified FSM's current descriptor B74.
   // Both qualified phases here are C28/BA0, so its mutation arm is unreachable.
   if(v.table==At(0x13347dc)&&v.callback==At(0x8b4cc0))known=true;
   if(!known)++f.notifierUnknown;
  }
  return true;
 }
 bool Optional(Facts&f){
  if(!Word(f.owner.ba0+0xb0,f.task))return false;if(!f.task)return true;
  if(!Ptr(f.task,f.taskTable)||f.taskTable!=At(0x1375b4c)||!Ptr(f.task+8,f.taskAllocator)||
     !Ptr(f.task+0x10,f.workerTable)||f.workerTable!=At(0x13c95e8)||!Byte(f.task+0x8c,f.taskFlag)||!Word(f.task+0x88,f.nested))return Fail(Gate::OptionalTask,f.task);
  f.worker=f.task+0x10;
  // EB9E40 explicitly allows a null nested worker.
  if(!f.nested)return true;
  if(!Ptr(f.nested,f.nestedTable)||f.nestedTable!=At(0x1375a10)||
     !Word(f.worker+0x6c,f.workerCallback)||f.workerCallback!=At(0x6b1640)||
     !Word(f.worker+0x70,f.workerData)||f.workerData!=f.nested||
     !Word(f.nested+0x28,f.taskFlagPointer)||f.taskFlagPointer!=f.task+0x8c||
     !Byte(f.nested+0x2c,f.nestedFlag)||!Word(f.nested+0x30,f.timeout)||f.timeout!=10000)return Fail(Gate::OptionalTask,f.nested);
  const U32 offsets[]{8,0x10,0x20};
  for(U32 i=0;i<3;++i){f.event[i]=f.nested+offsets[i];if(!Ptr(f.event[i],f.eventTable[i])||f.eventTable[i]!=At(0x13c88a8)||!Word(f.event[i]+4,f.eventHandle[i])||!f.eventHandle[i]||f.eventHandle[i]==0xffffffff)return Fail(Gate::OptionalTask,f.event[i]);}
  return true;
 }
 bool Peers(Facts&f,bool after){
  const U32 receiver=f.owner.session+0x10;
  if(!Word(receiver+0x50,f.peerBegin)||!Word(receiver+0x54,f.peerEnd))return false;
  if(f.peerEnd<f.peerBegin||(f.peerEnd-f.peerBegin)%4||(!Pointer(f.peerBegin)&&f.peerEnd!=f.peerBegin))return Fail(Gate::Peer,receiver+0x50);
  f.peerCount=(f.peerEnd-f.peerBegin)/4;if(f.peerCount>16)return Fail(Gate::Bound,receiver+0x54,f.peerCount,16);
  for(U32 i=0;i<f.peerCount;++i){auto&p=f.peers[i];if(!Word(f.peerBegin+4*i,p.slot))return false;if(!p.slot)continue;
   if(!Word(p.slot,p.control))return false;if(!p.control)continue;
   if(!Word(p.control+4,p.refs)||!p.refs||p.refs>=0x7ffffffe||!Ptr(p.control+12,p.owner)||!Word(p.owner+0x88,p.payload))return Fail(Gate::Peer,p.control);
   if(p.payload){for(U32 off=8;off<=0x24;off+=4){U32 value{};if(!Word(p.payload+off,value))return false;if(after&&value)return Fail(Gate::Peer,p.payload+off,value,0);++f.peerResetWords;}}
  }
  return true;
 }
// Check the owning scope before every native call and again after the transition.
bool LocalRoutes(Facts&f,bool after){
 const auto&o=f.owner;
 auto&r=f.route;
 if(o.localId!=grid_spare::Incoming()||o.notifierCount!=3||f.peerCount!=grid_spare::LocalRow()+1)return Fail(Gate::Bound,o.notifier,o.notifierCount,3);
 constexpr U32 layouts[][4]={{0x1334824,0x86b2b0,0x1335ca8,0x8578c0},
                              {0x1334694,0x8b8220,0x1335ba8,0x853000},
                              {0x1333920,0x8b7eb0,0x1335a38,0x842a40}};
 for(U32 i=0;i<3;++i){
  auto&v=f.observers[i];const auto&row=layouts[i];
  if(!v.pointer||v.table!=At(row[0])||v.callback!=At(row[1])||
     !Ptr(v.target,v.targetTable)||v.targetTable!=At(row[2]))
   return Fail(Gate::NotifierUnknown,v.table+8,v.callback,At(row[1]));
  v.targetCallback=At(row[3]);
  for(U32 j=0;j<i;++j)if(f.observers[j].target==v.target)return Fail(Gate::Notifier,v.pointer+4,v.target);
 }
 // The local session client publishes its own ID to a single connected host.
 // Its slot is two in a race under way, one if only the host was in there. The join has recorded it.
 const auto&net=f.observers[0];
 U32 flag{};
 if(!Eq(net.targetTable+0x28,net.targetCallback)||!Eq(net.targetTable+0x10,At(0x816530))||
    !Eq(net.target+0x60,o.session)||!Eq(net.target+0x64,2)||!Eq(net.target+0x74,0)||
    !Byte(net.target+0x69,r.pending)||r.pending||!Ptr(net.target+0x58,r.publisher)||
    !Eq(o.session+0x24,direct_grid::active.guestSlot)||!Byte(o.session+0x6c,flag)||flag!=1||!Byte(o.session+0x74,flag)||flag||
    !Byte(o.session+0x32,r.destination)||!Eq(At(0x1336248)+0x40,At(0x83a0d0))||
    !Eq(At(0x1336248)+0x30,At(0x8118a0)))return Fail(Gate::Peer,net.target);
 U32 matches=0;
 for(U32 i=0;i<f.peerCount;++i){
  const auto&peer=f.peers[i];U32 id{};
  if(!peer.slot)continue;
  if(!Byte(peer.slot+8,id))return false;
  if(id==r.destination){
   if(!peer.control||!peer.owner||!Eq(peer.slot+4,4))return Fail(Gate::Peer,peer.slot);
   r.peer=peer.slot;++matches;
  }
 }
 if(matches!=1)return Fail(Gate::Peer,o.session+0x32,matches,1);
 // Resolve exactly the provider and physical model used by 853169. An empty
 // slot is required before entry. The stock code must register the pair once.
 const U32 progress=f.observers[1].target;
 if(!Eq(o.data+0x1294,progress)||!Eq(progress+0x64,o.session)||!Byte(progress+0x6c,flag)||flag!=1||
    !Word(progress+0x60,r.tracked)||r.tracked!=(after?f.localCar:0)||
    !Component(o.localRoot,0x14906c8,r.provider)||!Typed(r.provider,0x1334be0)||
    !Eq(r.provider+8,o.localRoot)||!Eq(r.provider+16,f.localCar)||
    !Ptr(f.localCar+0x30,r.model)||!Ptr(r.model+0x1180,r.body))return Fail(Gate::Field,progress+0x60,r.tracked,after?f.localCar:0);
 r.slot=11;
 for(U32 i=0;i<11;++i){
  U32 fn{},ctx{};
  if(!Word(r.model+0x34c00+4*i,fn)||!Word(r.model+0x34c2c+4*i,ctx))return false;
  if(!fn){if(!after&&r.slot==11)r.slot=i;continue;}
  if(fn==At(0x825b50)||ctx==progress){
   if(!after||fn!=At(0x825b50)||ctx!=progress||r.registrations++)return Fail(Gate::Notifier,r.model+0x34c00+4*i,fn);
   r.slot=i;
  }
 }
 if(r.slot==11)return Fail(Gate::Bound,r.model+0x34c00,r.slot,10);
 // The map observer looks up the current FSM's player by ID. Prove that the
 // lookup resolves the same record as the prior identity and car checks.
 const U32 mapOwner=f.observers[2].target;
 if(!Eq(o.data+0x1274,mapOwner)||!Ptr(o.data+0x126c,r.map)||!Eq(mapOwner+0x6c,r.map)||
    !Eq(o.fsm+0x90,o.localRoot)||!Eq(r.map+0x68,grid_spare::LocalRow()+1)||!Eq(At(0x1334b8c)+0x18,At(0x87ca10))||
    !Ptr(o.data+0x1060,r.roster)||!Eq(o.data+0x1068,grid_spare::LocalRow()+1))return false;
 U32 ids=0,rosterIds=0;
 for(U32 i=0;i<=grid_spare::LocalRow();++i){
  U32 record{},identity{},id{},root{},member{},number{};
  if(!Ptr(r.map+0x70+4*i,record)||!Ptr(record+16,identity)||!Typed(identity,0x1334b8c)||
     !Byte(identity+4,id)||id<1||id>8||!Ptr(r.roster+4*i,root)||!Typed(root,0x13359ac)||
     !Component(root,0x149077c,member)||!Typed(member,0x1334b8c)||!Byte(member+4,number)||number<1||number>8)
   return Fail(Gate::Map,r.map);
  ids|=1u<<id;rosterIds|=1u<<number;
  if(id==o.localId){r.record=record;if(identity!=f.identity||!Eq(record+8,f.localCar)||!Eq(record+12,o.localRoot))return false;}
  if(number==o.localId&&root!=o.localRoot)return Fail(Gate::Map,root);
 }
 // A vacant middle car retains its native ID. The seven live IDs need
 // not be consecutive, but both maps must cover exactly the same drivers.
 const U32 required=live_entry::vacantId ?
     (direct_grid::PhysicalMask()<<1)&~(1u<<live_entry::vacantId) : direct_grid::Mask()<<1;
 if(ids!=required||rosterIds!=ids)return Fail(Gate::Map,r.map,ids,required);
 r.valid=1;f.notifierUnknown=0;
 return true;
}

 bool Capture(const t::Owners&pin,U32 localCar,t::Phase phase,Facts&f){
  f={};f.owner=pin;f.localCar=localCar;auto&o=f.owner;
  const bool after=phase==t::Phase::AfterTransition||phase==t::Phase::Closed;
  if(!Pointer(image_)||image_!=pin.image||!Pointer(pin.game)||!Pointer(localCar)||!pin.localId||pin.localId>255)return Fail(Gate::Input);
  if(!Typed(o.game,0x1329a48)||!Ptr(o.game+0x2cf0,f.network)||!Typed(f.network,0x1336604)||!Ptr(f.network+0x2174,f.container)||!Typed(f.container,0x13364ec)||
     !Ptr(f.container+0x2450,f.holder)||!Typed(f.holder,0x133549c)||!Ptr(f.holder+0x18,o.session)||!Typed(o.session,0x1335844)||
     !Ptr(o.session+0x1ec,o.data)||!Typed(o.data,0x1336248)||!Ptr(o.data+0x1028,o.localRoot)||!Typed(o.localRoot,0x13359ac)||
     !Ptr(o.data+0x1024,f.sessionRoot)||!Typed(f.sessionRoot,0x1335b88)||!Component(o.localRoot,0x149077c,f.identity)||!Typed(f.identity,0x1334b8c))return false;
  U32 id{};if(!Byte(f.identity+4,id)||id!=o.localId)return Fail(Gate::Field,f.identity+4,id,o.localId);
  // Verify the actual local record and its car, not only the local ID component.
  U32 map{},countRows{},capacity{},matches=0;
  if(!Ptr(o.data+0x126c,map)||!Typed(map,0x1335da4)||!Eq(map+0x58,o.data)||!Eq(map+0x60,map+0x70)||!Word(map+0x64,capacity)||!Word(map+0x68,countRows)||!countRows||countRows>capacity||capacity>8)return Fail(Gate::Bound,map);
  for(U32 i=0;i<countRows;++i){U32 record{},root{},identity{},car{};
   if(!Ptr(map+0x70+4*i,record)||!Word(record+0xc,root)||!Word(record+0x10,identity))return false;
   if(root==o.localRoot&&identity==f.identity){if(!Word(record+8,car)||car!=localCar)return Fail(Gate::Field,record+8,car,localCar);++matches;}
  }
  if(matches!=1)return Fail(Gate::Field,map,matches,1);
  if(!Component(o.localRoot,0x1490690,o.fsm)||!Typed(o.fsm,0x1335c88)||!Component(o.fsm,0x1490c28,o.c28)||!Component(o.fsm,0x1490ba0,o.ba0)||!Ptr(o.c28+0x64,f.stateRoot))return false;
  //83EA20 must take the independently resolved notifier component branch,
  //not reinterpret this FSM itself as a notifier through corrupted ancestry.
  U32 ancestor=At(0x1490690),seen[16]{},n=0;
  while(ancestor){if(ancestor==At(0x1490888)||n==16)return Fail(Gate::State,ancestor);
   for(U32 i=0;i<n;++i)if(seen[i]==ancestor)return Fail(Gate::State,ancestor);
   seen[n++]=ancestor;if(!Word(ancestor,ancestor))return false;}
  if(!State(o.c28,0x13370c0,0x1490c28,o.session,f.stateRoot,o.localRoot,after?0:1)||!State(o.ba0,0x1337120,0x1490ba0,o.session,f.stateRoot,o.localRoot,after?1:0)||!Eq(o.fsm+0x64,after?o.ba0:o.c28))return false;
  if(!Component(f.sessionRoot,0x1490690,f.sessionFsm)||!Typed(f.sessionFsm,0x1335c88)||!Ptr(f.sessionFsm+0x64,f.sessionState)||!Typed(f.sessionState,0x1336dac)||!Eq(f.sessionState+0x58,o.session)||!Byte(o.session+0x6c,f.sessionMode))return false;
  if(!f.sessionMode)return Fail(Gate::State,o.session+0x6c,0,1);
  U32 initialized{};
  if(!Word(f.network+0x100c,f.networkAllocator)||f.networkAllocator!=o.allocator)return Fail(Gate::Scope,f.network+0x100c,f.networkAllocator,o.allocator);
  if(!Word(At(0x147e2c8),initialized)||!(initialized&1)||!Word(At(0x147e2c0),f.boolSeed)||
     !Word(At(0x147dea8),initialized)||!(initialized&1)||!Word(At(0x147dea0),f.counterSeed))return Fail(Gate::State,At(0x147e2c8));
  if(!Ptr(o.fsm+0x68,f.timerTable)||f.timerTable!=At(0x13c88e4)||!Word(f.timerTable+0xc,f.timerCall)||f.timerCall!=At(0x115b740))return Fail(Gate::Type,o.fsm+0x68,f.timerTable,At(0x13c88e4));
  if(!Component(f.stateRoot,0x1490744,o.readiness)||!Typed(o.readiness,0x1333a9c)||!Eq(o.readiness+4,o.game)||!Ptr(o.readiness+8,f.first)||!Eq(o.game+0x2d4c,f.first)||!Ptr(o.readiness+12,f.second)||!Eq(o.game+0x2d50,f.second)||!Typed(f.second,0x13216ac)||!Eq(At(0x13216ac)+0x14,At(0x69b2c0)))return false;
  f.secondTable=At(0x13216ac);f.secondCall=At(0x69b2c0);
  if(!Ptr(f.first,f.firstTable)||!Ptr(f.firstTable+0x10,f.firstCall)||!Word(f.first+4,f.firstContext)||
     !Ptr(f.second+0x10,f.protectedOwner)||!Ptr(f.protectedOwner+4,f.protectedHandle)||!Word(f.second+0x14,f.protectedIndex)||!Ptr(f.second+0x28,f.protectedBuffer)||!Byte(f.second+0x24,f.protectedByte))return false;
  // Constructor6BD4F0 and its CA6F4C/69E7B4 call sites establish the two
  // inline protected-byte objects. Index is not a Boolean readiness result.
  if(f.firstTable!=At(0x135d454))return Fail(Gate::FirstReadinessUnknown,f.first,f.firstTable,At(0x135d454));
  if(f.firstCall!=At(0xc962e0))return Fail(Gate::FirstReadinessUnknown,f.firstTable+0x10,f.firstCall,At(0xc962e0));
  if(!Word(f.first+0x58,f.firstLock)||f.firstLock!=f.first+0x5c||
     !Typed(f.first+0xc4,0x1320184)||!Ptr(f.first+0xc8,f.firstProtectedOwner)||f.firstProtectedOwner!=f.first+0x88||
     !Ptr(f.firstProtectedOwner+4,f.firstProtectedHandle)||!Word(f.first+0xcc,f.firstProtectedIndex)||
     !Word(f.first+0xe0,f.firstProtectedBuffer)||f.firstProtectedBuffer!=f.first+0xdc||!Byte(f.first+0xdc,f.firstProtectedByte)||
     !Typed(f.second+0xc,0x1320184)||!Eq(f.second+8,f.protectedOwner)||f.protectedBuffer!=f.second+0x24)return Fail(Gate::Field,f.first);
  U32 bufferSize{};
  if(!Word(f.protectedHandle,bufferSize)||!bufferSize||bufferSize>0x1000000||f.protectedIndex>=bufferSize||f.protectedHandle>0x7ffffff7-f.protectedIndex||
     !Word(f.firstProtectedHandle,bufferSize)||!bufferSize||bufferSize>0x1000000||f.firstProtectedIndex>=bufferSize||f.firstProtectedHandle>0x7ffffff7-f.firstProtectedIndex)return Fail(Gate::Bound,f.firstProtectedHandle);
  if(!Notifier(f)||!Optional(f)||!Peers(f,after)||!LocalRoutes(f,after))return false;
  if(after){
   if(!Eq(o.fsm+0x88,0)||!Eq(o.ba0+0x70,f.counterSeed)||!Eq(o.ba0+0x74,f.counterSeed))return false;
   f.entryChecks+=3;
   const U32 flags[]{0x7b,0x7c,0x78,0x79,0x7a,0x7d,0x7e,0x7f,0x80,0x82,0xac};
   for(U32 off:flags){U32 value{};if(!Byte(o.ba0+off,value)||value!=(f.boolSeed&1))return Fail(Gate::State,o.ba0+off,value,f.boolSeed&1);++f.entryChecks;}
   for(U32 i=0;i<8;++i){U32 value{};if(!Eq(o.ba0+0x84+4*i,0)||!Byte(o.ba0+0xa4+i,value)||value!=1)return Fail(Gate::State,o.ba0+0xa4+i,value,1);f.entryChecks+=2;}
   if(f.nested&&f.nestedFlag!=1)return Fail(Gate::OptionalTask,f.nested+0x2c,f.nestedFlag,1);
  }
  auto&v=f.view;v.owner=o;v.current=after?o.ba0:o.c28;v.currentDescriptor=At(after?0x1490ba0:0x1490c28);
  v.sourceDescriptor=At(0x1490c28);v.targetDescriptor=At(0x1490ba0);v.sessionDescriptor=At(0x1490bd0);
  v.sourceSession=v.targetSession=o.session;v.sourceRoot=v.targetRoot=o.localRoot;v.targetFromSameMap=o.ba0;
  v.sourceEnabled=v.targetEnabled=1;v.sourceActive=after?0:1;v.targetActive=after?1:0;v.notifierArgument=o.fsm;v.scopeOpen=phase==t::Phase::Closed?0:1;
  return Stable();
 }
 // All actually dispatched notifier entries must have the finite branch
 // qualification above. Captured unknown callbacks never become permission.
 bool DispatchQualified(const Facts&f){
  if(f.firstTable!=At(0x135d454)||f.firstCall!=At(0xc962e0))return Fail(Gate::FirstReadinessUnknown,f.firstTable+0x10,f.firstCall,At(0xc962e0));
  if(f.notifierUnknown){for(U32 i=0;i<f.owner.notifierCount;++i){const auto&v=f.observers[i];
   if(!v.pointer)continue;
   const bool wrapper=v.table==At(0x1336f38)&&v.callback==At(0x8c2ec0)&&
    (v.target==f.owner.c28||(v.target==f.owner.ba0&&v.targetTable==At(0x1337120)&&v.targetCallback==At(0x8c5870)));
   if(!wrapper&&!(v.table==At(0x13347dc)&&v.callback==At(0x8b4cc0)))return Fail(Gate::NotifierUnknown,v.table+8,v.callback,0);
  }return Fail(Gate::NotifierUnknown);}
  return true;
 }
};
}

namespace late_racer_runtime_v1 {
template<class Read> bool KnownCode(Read&read,U32 image,Failure&failure){
    if(entry_code::transition(read,image))return true;
    if(failure.gate==Gate::None)failure.gate=Gate::Code;
    return false;
}
}


namespace late_racer_runtime_v1 {
struct Call {U32 target{},receiver{},arg{},entered{},returned{},value{};};
struct Native {
 U32 image{};Call calls[3]{};
 U32 Lookup(U32 fsm,U32 descriptor){
  auto&r=calls[0];r.target=image+0x831d40-0x400000;r.receiver=fsm;r.arg=descriptor;r.entered=1;
  using Fn=U32(__thiscall*)(U32,U32);r.value=reinterpret_cast<Fn>(r.target)(fsm,descriptor);r.returned=1;return r.value;
 }
 unsigned char Ready(U32 adapter){
  auto&r=calls[1];r.target=image+0x80f4a0-0x400000;r.receiver=adapter;r.entered=1;
  using Fn=unsigned char(__thiscall*)(U32);r.value=reinterpret_cast<Fn>(r.target)(adapter);r.returned=1;return static_cast<unsigned char>(r.value);
 }
 void Transition(U32 fsm,U32 state){
  auto&r=calls[2];r.target=image+0x83ea20-0x400000;r.receiver=fsm;r.arg=state;r.entered=1;
  using Fn=void(__thiscall*)(U32,U32);reinterpret_cast<Fn>(r.target)(fsm,state);r.returned=1;
 }
};
inline bool SameDependencies(const Facts&a,const Facts&b){
 {const auto&x=a.route;const auto&y=b.route;
 if(!x.valid||!y.valid||x.publisher!=y.publisher||x.peer!=y.peer||x.destination!=y.destination||
    x.provider!=y.provider||x.model!=y.model||x.body!=y.body||x.slot!=y.slot||
    x.map!=y.map||x.record!=y.record||x.roster!=y.roster)return false;}
 if(!t::Same(a.owner,b.owner)||a.localCar!=b.localCar||a.identity!=b.identity||a.network!=b.network||a.networkAllocator!=b.networkAllocator||a.boolSeed!=b.boolSeed||a.counterSeed!=b.counterSeed||
    a.container!=b.container||a.holder!=b.holder||a.sessionRoot!=b.sessionRoot||a.stateRoot!=b.stateRoot||
    a.sessionFsm!=b.sessionFsm||a.sessionState!=b.sessionState||a.sessionMode!=b.sessionMode||
    a.timerTable!=b.timerTable||a.timerCall!=b.timerCall||a.first!=b.first||a.firstTable!=b.firstTable||
    a.firstCall!=b.firstCall||a.firstContext!=b.firstContext||a.firstLock!=b.firstLock||a.firstProtectedOwner!=b.firstProtectedOwner||
    a.firstProtectedHandle!=b.firstProtectedHandle||a.firstProtectedIndex!=b.firstProtectedIndex||a.firstProtectedBuffer!=b.firstProtectedBuffer||a.second!=b.second||a.secondTable!=b.secondTable||
    a.secondCall!=b.secondCall||a.protectedOwner!=b.protectedOwner||a.protectedHandle!=b.protectedHandle||
    a.protectedIndex!=b.protectedIndex||a.protectedBuffer!=b.protectedBuffer||a.task!=b.task||a.taskTable!=b.taskTable||
    a.taskAllocator!=b.taskAllocator||a.worker!=b.worker||a.workerTable!=b.workerTable||a.workerCallback!=b.workerCallback||
    a.workerData!=b.workerData||a.nested!=b.nested||a.nestedTable!=b.nestedTable||a.taskFlagPointer!=b.taskFlagPointer||
    a.timeout!=b.timeout||a.peerBegin!=b.peerBegin||a.peerEnd!=b.peerEnd||a.peerCount!=b.peerCount)return false;
 for(U32 i=0;i<3;++i)if(a.event[i]!=b.event[i]||a.eventTable[i]!=b.eventTable[i]||a.eventHandle[i]!=b.eventHandle[i])return false;
 for(U32 i=0;i<a.owner.notifierCount;++i){const auto&x=a.observers[i];const auto&y=b.observers[i];
  if(x.pointer!=y.pointer||x.table!=y.table||x.callback!=y.callback||x.target!=y.target||x.targetTable!=y.targetTable||x.targetCallback!=y.targetCallback)return false;}
 for(U32 i=0;i<a.peerCount;++i){const auto&x=a.peers[i];const auto&y=b.peers[i];
  if(x.slot!=y.slot||x.control!=y.control||x.owner!=y.owner||x.payload!=y.payload)return false;}
 return true;
}
// Scope must be the concrete lexical timeline integration below. Inspector
// qualification refuses every unsupported current notifier callback.
template<class Read,class Scope,class Originals=Native> class Execution {
 Read&read_;Scope&scope_;U32 localCar_{};
public:
 t::Attempt attempt;Originals native;Facts initial{},samples[5]{};
 Inspector<Read> inspector;Failure failure{};U32 entered{},exception{},unbound{},closed{},checks{};
 Execution(Read&read,Scope&scope,U32 image,U32 localCar):read_(read),scope_(scope),localCar_(localCar),native{image},inspector(read,image){}
 bool Fail(Gate g){if(failure.gate==Gate::None)failure={g,0,0,0};return false;}
 bool Capture(const t::Owners&owners,t::Phase phase,Facts&facts){
  inspector.count=0;inspector.calls=0;inspector.failure={};
  if(!inspector.Capture(owners,localCar_,phase,facts)){if(failure.gate==Gate::None)failure=inspector.failure;return false;}
  return true;
 }
 bool Current(t::Phase phase,const t::Owners&owner,t::View&view){
  ++checks;const bool closing=phase==t::Phase::Closed;
  if(exception||!scope_.Current(closing)||!KnownCode(read_,owner.image,failure))return Fail(Gate::Scope);
  const U32 index=static_cast<U32>(phase)-1;
  if(index>=5||!Capture(owner,phase,samples[index]))return false;
  if(!SameDependencies(initial,samples[index]))return Fail(Gate::Changed);
  if(!scope_.Current(closing))return Fail(Gate::Scope);
  if(!inspector.DispatchQualified(samples[index])){if(failure.gate==Gate::None)failure=inspector.failure;return false;}
  view=samples[index].view;return true;
 }
 bool ScopeRestored(const t::Owners&){return unbound&&!exception&&scope_.Current(true);}
 bool Run(t::Owners seed){
  if(entered++)return false;
  if(!scope_.Current(false)||!KnownCode(read_,seed.image,failure))return Fail(Gate::Scope);
  if(!Capture(seed,t::Phase::BeforeLookup,initial)||!scope_.Current(false))return false;
  return attempt.Run(initial.owner,*this,native);
 }
 void Unbind(){unbound=1;}
 void Exception(U32 code){exception=code;Fail(Gate::Call);}
 bool Closed(){
  if(closed||exception||failure.gate!=Gate::None||!unbound)return false;
  if(!attempt.Closed(*this))return false;closed=1;return true;
 }
};
}
