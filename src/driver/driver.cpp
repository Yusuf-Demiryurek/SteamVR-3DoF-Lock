#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include "filter.h"
#include "shared.h"
using namespace vr;
static_assert(sizeof(DriverPose_t)==280,"OpenVR x64 ABI");
static Data *d;
static SRWLOCK gate=SRWLOCK_INIT;
static Lock filter;
static volatile LONG live;
using Update=void (*)(void*,uint32_t,const DriverPose_t&,uint32_t);
static Update original;
static void**entry;
static void update(void*host,uint32_t id,const DriverPose_t& pose,uint32_t size){
 if(id!=k_unTrackedDeviceIndex_Hmd || size!=sizeof(pose) || !live){
  original(host,id,pose,size); return;
 }
 DriverPose_t p=pose;
 AcquireSRWLockExclusive(&gate);
 DWORD t=GetTickCount();
 bool on=filter.apply(p, live && d->request,t-(DWORD)d->pulse,d->center);
 InterlockedIncrement(&d->seq);
 for(int i=0;i<3;i++){d->raw[i]=pose.vecPosition[i];d->out[i]=p.vecPosition[i];}
 d->active=on; d->valid=pose.poseIsValid && pose.deviceIsConnected;
 d->poseTick=t; InterlockedIncrement(&d->count);
 InterlockedIncrement(&d->seq);
 ReleaseSRWLockExclusive(&gate);
 original(host,id,on?p:pose,size);
}
// Windows x64 only. Change one shared OpenVR data slot, never executable code.
static bool exchangeSlot(void*from,void*to){
 MEMORY_BASIC_INFORMATION info={};
 if(!VirtualQuery(entry,&info,sizeof info) || info.Type!=MEM_IMAGE ||
   (info.Protect!=PAGE_READONLY && info.Protect!=PAGE_READWRITE)) return false;
 DWORD prev,discard;
 if(!VirtualProtect(entry,sizeof(void*),PAGE_READWRITE,&prev))return false;
 bool ok=InterlockedCompareExchangePointer(entry,to,from)==from;
 VirtualProtect(entry,sizeof(void*),prev,&discard);
 return ok;
}
struct Provider final:IServerTrackedDeviceProvider{
 EVRInitError Init(IVRDriverContext*c)override{
  if(!d){
   HANDLE h=CreateFileMappingW(INVALID_HANDLE_VALUE,NULL,PAGE_READWRITE,0,sizeof(Data),CHANNEL);
   if(!h)return VRInitError_Driver_Failed;
   d=(Data*)MapViewOfFile(h,FILE_MAP_ALL_ACCESS,0,0,sizeof(Data));CloseHandle(h);
   if(!d)return VRInitError_Driver_Failed;
  }
  d->request=0; d->count=d->active=d->poseTick=0;
  d->driverTick=GetTickCount(); d->online=-1;
  EVRInitError err;
  void*host=c->GetGenericInterface(IVRServerDriverHost_Version,&err);
  if(!host || err!=VRInitError_None)return VRInitError_None;
  // Slot 1 is IVRServerDriverHost_006::TrackedDevicePoseUpdated.
  entry=*(void***)host+1;
  HMODULE self;
  if(!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_PIN,
        (LPCWSTR)&update,&self))return VRInitError_None;
  if(*entry!=(void*)&update){
   original=(Update)*entry;
   if(!original || !exchangeSlot((void*)original,(void*)&update))return VRInitError_None;
  }
  filter.fixed=false;InterlockedExchange(&live,1); d->online=1;
  return VRInitError_None;
 }
 void Cleanup()override{
  if(InterlockedExchange(&live,0))exchangeSlot((void*)&update,(void*)original);
  if(d){d->online=0;d->request=0;}
 }
 const char*const*GetInterfaceVersions()override{return k_InterfaceVersions;}
 void RunFrame()override{if(d)d->driverTick=GetTickCount();}
 bool ShouldBlockStandbyMode()override{return false;}
 void EnterStandby()override{if(d)d->request=0;}
 void LeaveStandby()override{}
};
static Provider provider;
extern "C" __declspec(dllexport) void* HmdDriverFactory(const char*name,int*error){
 if(!strcmp(name,IServerTrackedDeviceProvider_Version))return &provider;
 if(error)*error=VRInitError_Init_InterfaceNotFound;
 return nullptr;
}
