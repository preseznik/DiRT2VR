#pragma once
#include <windows.h>
#include <cstddef>
#include <cstdint>
#include <cstring>

namespace vr {
// The import-address-table slot of one ordinal import of a loaded 32-bit image (the game
// imports xinput1_3 and ws2_32 by ordinal). Every header, descriptor and thunk is checked
// against SizeOfImage; nothing outside the image is followed. nullptr when the image does
// not import that ordinal from that DLL, or is malformed.
inline void** FindImportSlot(uintptr_t image,const char* dll,WORD ordinal) noexcept {
    if(!image || !dll || !ordinal) return nullptr;
    const auto* dos=reinterpret_cast<const IMAGE_DOS_HEADER*>(image);
    if(dos->e_magic!=IMAGE_DOS_SIGNATURE || dos->e_lfanew<=0 || dos->e_lfanew>0x10000) return nullptr;
    const auto* nt=reinterpret_cast<const IMAGE_NT_HEADERS32*>(image+static_cast<uint32_t>(dos->e_lfanew));
    if(nt->Signature!=IMAGE_NT_SIGNATURE || nt->OptionalHeader.Magic!=IMAGE_NT_OPTIONAL_HDR32_MAGIC ||
       nt->OptionalHeader.NumberOfRvaAndSizes<=IMAGE_DIRECTORY_ENTRY_IMPORT) return nullptr;
    const uint32_t size=nt->OptionalHeader.SizeOfImage;
    const auto inside=[size](uint32_t rva,uint32_t bytes) { return rva<size && bytes<=size-rva; };
    const size_t nameLength=std::strlen(dll)+1;
    const auto directory=nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
    if(!directory.VirtualAddress || !inside(directory.VirtualAddress,directory.Size)) return nullptr;
    const auto count=directory.Size/sizeof(IMAGE_IMPORT_DESCRIPTOR);
    for(uint32_t i=0;i<count;++i) {
        const auto* entry=reinterpret_cast<const IMAGE_IMPORT_DESCRIPTOR*>(image+directory.VirtualAddress)+i;
        if(!entry->Name) break;
        if(!inside(entry->Name,static_cast<uint32_t>(nameLength)) ||
           _strnicmp(reinterpret_cast<const char*>(image+entry->Name),dll,nameLength)) continue;
        const uint32_t lookup=entry->OriginalFirstThunk ? entry->OriginalFirstThunk : entry->FirstThunk;
        for(uint32_t j=0;j<0x10000;++j) {
            const uint32_t at=lookup+j*sizeof(IMAGE_THUNK_DATA32),slot=entry->FirstThunk+j*sizeof(IMAGE_THUNK_DATA32);
            if(!inside(at,sizeof(IMAGE_THUNK_DATA32)) || !inside(slot,sizeof(IMAGE_THUNK_DATA32))) return nullptr;
            const auto value=reinterpret_cast<const IMAGE_THUNK_DATA32*>(image+at)->u1.Ordinal;
            if(!value) break;
            if((value&IMAGE_ORDINAL_FLAG32) && IMAGE_ORDINAL32(value)==ordinal) return reinterpret_cast<void**>(image+slot);
        }
    }
    return nullptr;
}
}
