// Captured once before hooks. No request reread or native calls here.
rx_choice_v1::Frozen rxRequest;
char rxDriverName[16]{};
int requestedLaps=3;
int rxCollision{};
int RxLaps(){return requestedLaps;}
const rx_choice_v1::Request& RxRequest(){return rxRequest.Value();}
bool InitializeRxRequest(){
 const auto collisions=trace::Environment(L"DIRT2VR_ENGINE_PLAYER_COLLISIONS");
 if(collisions!=L"1" && collisions!=L"0")return false;
 // DiRT 2's native round enum is 0 for collisions on, 1 for off.
 rxCollision=collisions==L"1" ? 0 : 1;
 const auto driver=trace::Environment(L"DIRT2VR_ENGINE_DRIVER_NAME");
 if(driver.empty() || !WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,driver.c_str(),-1,
     rxDriverName,sizeof(rxDriverName),nullptr,nullptr))return false;
 wchar_t text[513]{};SetLastError(ERROR_SUCCESS);
 const DWORD length=GetEnvironmentVariableW(L"DIRT2VR_ENGINE_RX_REQUEST",text,513),error=GetLastError();
 if(length>=513)return false;
 if(!rxRequest.Capture(text,length,length!=0 || error!=ERROR_ENVVAR_NOT_FOUND))return false;
 wchar_t cars[direct_grid::Limit*6]{};SetLastError(ERROR_SUCCESS);
 const DWORD size=GetEnvironmentVariableW(L"DIRT2VR_ENGINE_GRID",cars,_countof(cars)),gridError=GetLastError();
 if((size || gridError!=ERROR_ENVVAR_NOT_FOUND) &&
    !direct_grid::Parse(cars,size,RxRequest().localCar,RxRequest().peerCar,direct_grid::active))return false;
 wchar_t laps[3]{};SetLastError(ERROR_SUCCESS);
 const DWORD lapLength=GetEnvironmentVariableW(L"DIRT2VR_ENGINE_LAPS",laps,3),lapError=GetLastError();
 if(lapLength==0 && lapError==ERROR_ENVVAR_NOT_FOUND)return true;
 return lapLength<3 && direct_laps::Parse(laps,lapLength,requestedLaps);
}
bool RxCatalogBound(U32 owner,bool capture);
// Data equality only. Callers retain their stronger phase-specific owner/type
// guards. False before initial request validation; no protected value is written.
bool RxEventMatches(U32 event){
 if(!rxRequest.Valid() || !(Read(At(0x147DE98))&1) || !(Read(At(0x147FC70))&1) ||
    Read(event)!=At(0x13366EC))return false;
 const U32 key=Read(At(0x147DE90)),round=event+0xA4;
 const auto value=[&](U32 address){return static_cast<int>(Read(address)^key);};
 return value(event+0x64)==RxRequest().race && value(event+0x68)==rx_choice_v1::Rounds &&
  value(event+0x6C)==rx_choice_v1::Teams && value(event+0x74)==RxRequest().vehicleClass && value(event+0x78)==rx_choice_v1::Grade &&
  value(event+0x1B4)==0 && Read(round)==At(0x1333840) && Read(round+4)==event && value(round+8)==RxRequest().race &&
  static_cast<short>((Read(round+0xC)^Read(At(0x147FC68)))&0xffff)==RxRequest().selected.model &&
  value(round+0x10)==RxRequest().selected.location && value(round+0x18)==RxLaps() && value(round+0x1C)==rxCollision;
}
