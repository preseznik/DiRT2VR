// The game describes a race to the other PCs with its laps cut off at ten, on
// the host too, so a longer race never matches the request. Both ends work out
// the field's width from the same limit: raise it in the writer and the reader.
namespace direct_lap_limit {
struct Site {U32 address;unsigned char code[12];};
// push limit; push 0; then the value or its place, and the stream.
constexpr Site sites[]{
    {0x82B58E,{0x6A,0x0A,0x6A,0x00,0x51,0x8B,0xCE,0xE8,0x26,0x43,0x69,0x00}},
    {0x82B7E4,{0x6A,0x0A,0x6A,0x00,0x8D,0x44,0x24,0x20,0x50,0x8B,0xCF,0xC7}}};
static_assert(direct_laps::Maximum>=10 && direct_laps::Maximum<=127);

bool Signatures() {
    for(const auto& site:sites)
        if(!trace::ReadableEqual(reinterpret_cast<void*>(At(site.address)),site.code,sizeof(site.code)))return false;
    return true;
}

// Runs before the game's own code does, so nothing can be reading these.
bool Raise() {
    if(!Signatures())return false;
    for(const auto& site:sites) {
        auto* limit=reinterpret_cast<unsigned char*>(At(site.address)+1);
        DWORD previous{},ignored{};
        if(!VirtualProtect(limit,1,PAGE_EXECUTE_READWRITE,&previous))return false;
        *limit=static_cast<unsigned char>(direct_laps::Maximum);
        if(!VirtualProtect(limit,1,previous,&ignored) || !FlushInstructionCache(GetCurrentProcess(),limit,1) ||
           *limit!=direct_laps::Maximum)return false;
    }
    char line[64]{};
    sprintf_s(line,"DIRECT_LAPS limit=%d\r\n",direct_laps::Maximum);Log(line);
    return true;
}
} // namespace direct_lap_limit
