// The game's session stays in its lobby until a second player is there, and ends
// again when a race would start with a single car. The warm-up arena also opens for
// a host alone: on a grid of one driver these checks are content with one. With
// more drivers on the grid the game's code stays as it is.
namespace direct_lone_driver {
struct Site {U32 address;unsigned char size,two;unsigned char code[11];};
constexpr Site sites[]{
    {0x8BCE7B,5,2,{0x83,0xF8,0x02,0x7C,0x47}},                          // waiting for players
    {0x8BCE99,5,2,{0x83,0xF8,0x02,0x7C,0x29}},
    {0x8BD3D6,11,4,{0x83,0x7C,0x24,0x18,0x02,0x0F,0x8C,0x86,0,0,0}},    // lobby
    {0x8BD47A,7,4,{0x83,0x7C,0x24,0x18,0x02,0x7C,0xE6}},
    {0x8BD4DE,5,2,{0x83,0xF8,0x02,0x7C,0x5A}},                          // and its steps up to the car selection
    {0x8BDE6A,5,2,{0x83,0xF8,0x02,0x7C,0x5D}},
    {0x8BE018,5,2,{0x83,0xFF,0x02,0x7D,0x12}},
    {0x8BE346,5,2,{0x83,0xF8,0x02,0x7C,0x5A}},
    {0x8BE259,9,2,{0x83,0xFD,0x02,0x0F,0x8C,0x90,0,0,0}},               // cars on the grid
    {0x8BE2EB,7,4,{0x83,0x7C,0x24,0x14,0x02,0x7D,0x05}}};

bool Signatures() {
    for(const auto& site:sites)
        if(!trace::ReadableEqual(reinterpret_cast<void*>(At(site.address)),site.code,site.size))return false;
    return true;
}

// Runs before the game's own code does, so nothing can be reading these.
bool Allow() {
    if(direct_grid::Count()!=1)return true;
    if(!Signatures())return false;
    for(const auto& site:sites)if(!SetCodeByte(site.address+site.two,1))return false;
    Log("DIRECT_LONE_DRIVER the session opens for one player\r\n");
    return true;
}
} // namespace direct_lone_driver
