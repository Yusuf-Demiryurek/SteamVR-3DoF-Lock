#include "driver.cpp"
#include <cassert>
#include <cstdio>
static double x;
static int calls;
void receive(void*,uint32_t,const DriverPose_t&p,uint32_t){x=p.vecPosition[0];calls++;}
struct Context:IVRDriverContext{
 void*slots[2]={nullptr,(void*)&receive};
 void**table=slots;
 void*GetGenericInterface(const char*s,EVRInitError*err)override{
  assert(!strcmp(s,"IVRServerDriverHost_006"));*err=VRInitError_None;return &table;
 }
 DriverHandle_t GetDriverHandle()override{return 1;}
 void pose(unsigned id,double v,unsigned sz=sizeof(DriverPose_t)){
  DriverPose_t p={};p.deviceIsConnected=p.poseIsValid=true;p.vecPosition[0]=v;
  ((Update)slots[1])(&table,id,p,sz);
 }
};
int main(){
 Context c;
 auto a=(IServerTrackedDeviceProvider*)HmdDriverFactory("IServerTrackedDeviceProvider_004",nullptr);
 assert(a&&a->Init(&c)==VRInitError_None);
 c.pose(0,1);assert(x==1&&!d->active);
 d->request=1;d->pulse=now;
 c.pose(0,2);c.pose(0,3);assert(x==2&&d->raw[0]==3&&d->out[0]==2);
 c.pose(1,9);assert(x==9);
 c.pose(0,8,1);assert(x==8);
 d->center++;c.pose(0,4);assert(x==4);
 now+=1600;c.pose(0,5);assert(x==5&&!d->active);
 a->Cleanup();assert(c.slots[1]==(void*)&receive&&calls==7&&!d->online);
 puts("OK provider, HMD, controller, size, timeout, cleanup (mock)");
}
