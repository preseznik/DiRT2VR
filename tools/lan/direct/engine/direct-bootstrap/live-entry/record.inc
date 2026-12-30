// Consume the top record only. Other released records must stay in the pool.
namespace grid_stage {
template<class Current>
const char* Publish(U32 session,U32 candidate,const View& v,U32 map,U32 roster,U32 ids,
                    U32 detail,U32 attr,U32 identity,const U32 (&pool)[7],const U32 (&before)[7],Current current) {
    const auto n=Read(map+0x68);
    const auto target=candidate==committedPlayer?grid_spare::Incoming():grid_spare::Target();
    if(!current() || v.candidate!=target || !detail || !attr || !identity || !candidate ||
       (n<live_entry::Least() || n>7) || Read(map+0x98)!=8-n || Read(roster+0x64)!=n)return "publish";
    const U32 data=Read(session+0x1EC);
    const U32 tail=Read(map+0xA0),spare=Read(map+0xA0+4*(7-n)),key=Read(At(0x147DE90));
    const auto intact=[&](bool appended) {
        if(!current() || Read(data+0x126C)!=map || Read(map+0x68)!=n+1 || Read(map+0x98)!=7-n || (n<7 && Read(map+0xA0)!=tail) ||
           Read(map+0x70+n*4)!=spare || Read(roster+0x5C)!=ids || Read(roster+0x64)!=n+unsigned(appended))return false;
        for(unsigned i=0;i<n;i++)if(Read(map+0x70+4*i)!=pool[i] || Read(ids+4*i)!=before[i])return false;
        return true;
    };
    const auto record=reinterpret_cast<U32(__thiscall*)(void*)>(At(0x827F10))(reinterpret_cast<void*>(map));
    if(record!=spare || !intact(false))return "spare";
    const unsigned at=candidate==committedPlayer?grid_spare::LocalRow():grid_spare::index;
    auto row=reinterpret_cast<void*>(record);
    reinterpret_cast<void(__thiscall*)(void*,U32)>(At(0x8305A0))(row,session);
    if(!intact(false) || Read(record+12) || Read(record+16) || Read(record+0x4C)!=session)return "reset";
    reinterpret_cast<void(__thiscall*)(void*,U32,U32,U32)>(At(0x84EBC0))(row,at,detail,candidate);
    if(!intact(false) || Read(record+8) || Read(record+12)!=candidate || Read(record+16)!=identity ||
       Read(record+0x38)!=Read(attr+0x18) || Read(record+0x3C)!=Read(attr+0x1C) ||
       (Read(record+0x40)^key)!=at || Read(record+0x44)!=Read(detail+0x54+4*v.candidate) ||
       (Read(record+0x48)^key)!=U32(v.liveries[v.candidate-1]) ||
       (Read(record+0x59)&255)!=U32(candidate==committedPlayer))return "bind";
    reinterpret_cast<void(__thiscall*)(void*,unsigned char)>(At(0x80F990))(reinterpret_cast<void*>(roster),static_cast<unsigned char>(v.candidate));
    return intact(true) && Read(ids+4*n)==v.candidate ? nullptr : "roster";
}
}
