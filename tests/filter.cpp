#include <cassert>
#include <cmath>
#include <cstring>
#include <cstdio>
#include "filter.h"
int main(){
 Lock l;
 vr::DriverPose_t p={};
 p.poseIsValid=p.deviceIsConnected=true;
 for(int n=0;n<10000;n++){
  p.qRotation={cos(n*.01),0,sin(n*.01),0};
  for(int j=0;j<3;j++){
   p.vecPosition[j]=j+n*.001;
   p.vecVelocity[j]=1;
   p.vecAcceleration[j]=2;
   p.vecAngularVelocity[j]=3;
   p.vecAngularAcceleration[j]=4;
  }
  vr::DriverPose_t expected;
  std::memcpy(&expected,&p,sizeof(p));
  for(int j=0;j<3;j++){
   expected.vecPosition[j]=j+(n>=5000?5:0);
   expected.vecVelocity[j]=expected.vecAcceleration[j]=0;
  }
  assert(l.apply(p,true,12,n>=5000));
  assert(!memcmp(&expected,&p,sizeof(p)));
 }
 for(int n=0;n<4;n++){
  p.poseIsValid=n!=0;p.deviceIsConnected=n!=1;
  p.vecPosition[0]=42;
  vr::DriverPose_t before;
  std::memcpy(&before,&p,sizeof(p));
  assert(!l.apply(p,n!=2,n==3?1501:1,1));
  assert(!memcmp(&before,&p,sizeof(p)));
  p.poseIsValid=p.deviceIsConnected=true;
  assert(l.apply(p,true,0,1)&&p.vecPosition[0]==42);
  p.vecPosition[0]=45;
  assert(l.apply(p,true,0,1)&&p.vecPosition[0]==42);
 }
 puts("OK 10000 poses, recenter, invalid pose, disconnection, unlock, timeout");
}
