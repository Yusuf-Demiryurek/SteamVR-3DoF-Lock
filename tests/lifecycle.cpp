#include "driver.cpp"
#include <cassert>
#include <cstddef>
#include <cstdio>
#include <cstring>

static_assert(sizeof(Data) == 88);
static_assert(offsetof(Data, request)==0 && offsetof(Data,pulse)==4 && offsetof(Data,center)==8);
static_assert(offsetof(Data, online)==12 && offsetof(Data,driverTick)==16 && offsetof(Data,poseTick)==20);
static_assert(offsetof(Data, seq)==24 && offsetof(Data,active)==28 && offsetof(Data,valid)==32);
static_assert(offsetof(Data, count)==36 && offsetof(Data,raw)==40 && offsetof(Data,out)==64);
static_assert(sizeof(TrackedDevicePose_t)==80 && offsetof(TrackedDevicePose_t,bPoseIsValid)==76);
static_assert(offsetof(TrackedDevicePose_t,bDeviceIsConnected)==77);
static DriverPose_t result;
static void capture(void*,uint32_t,const DriverPose_t& pose,uint32_t) { result=pose; }
struct TestHost : IVRDriverContext {
    void* slots[2]={nullptr,(void*)&capture};
    void** table=slots;
    bool available=false;
    void* GetGenericInterface(const char* name, EVRInitError* err) override {
        assert(!strcmp(name, "IVRServerDriverHost_006"));
        *err=available?VRInitError_None:VRInitError_Init_InterfaceNotFound;
        return available?&table:nullptr;
    }
    DriverHandle_t GetDriverHandle() override {return 1;}
    double send(double x,bool valid=true) {
        DriverPose_t p={};
        p.poseIsValid=valid; p.deviceIsConnected=true; p.vecPosition[0]=x;
        p.qRotation={.5,.5,.5,.5}; p.vecAngularVelocity[1]=.9;
        ((Update)slots[1])(&table,0,p,sizeof p);
        assert(result.vecAngularVelocity[1]==.9 && result.qRotation.x==.5);
        return result.vecPosition[0];
    }
};
int main(){
    TestHost host;
    int err=0;
    assert(!HmdDriverFactory("invalid",&err) && err==VRInitError_Init_InterfaceNotFound);
    assert(provider.Init(&host)==VRInitError_None);
    assert(d->online==-1 && !d->request && host.slots[1]==(void*)&capture);
    provider.Cleanup();host.available=true;
    assert(provider.Init(&host)==VRInitError_None && d->online==1);
    now=0xfffffff0u;d->pulse=now;d->request=1;
    assert(host.send(2)==2&&d->active);
    now+=1500;
    assert(host.send(7)==2 && d->active);
    now++;
    assert(host.send(8)==8 && !d->active);
    d->pulse=now;
    assert(host.send(10)==10&&d->active);
    assert(host.send(11,false)==11&&!d->valid&&!d->active);
    assert(host.send(12)==12&&d->active);
    provider.EnterStandby();
    assert(host.send(15)==15 && !d->request && !d->active);
    provider.RunFrame();
    assert((DWORD)d->driverTick==now && !(d->seq & 1));
    provider.Cleanup();
    assert(!d->online && host.slots[1]==(void*)&capture);
    puts("OK layout, absent interface, standby, recovery and 32-bit clock wrap");
}
