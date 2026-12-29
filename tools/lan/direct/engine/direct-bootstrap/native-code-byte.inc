// Changes one byte of the game's code. Only before that code can run.
bool SetCodeByte(U32 address,unsigned char value) {
    auto* site=reinterpret_cast<unsigned char*>(At(address));
    DWORD previous{},ignored{};
    if(!VirtualProtect(site,1,PAGE_EXECUTE_READWRITE,&previous))return false;
    *site=value;
    return VirtualProtect(site,1,previous,&ignored) && FlushInstructionCache(GetCurrentProcess(),site,1) && *site==value;
}
