#include "openvr_driver.h"
struct Lock {
 bool fixed=false;
 unsigned epoch=0;
 double pos[3]={};
 bool apply(vr::DriverPose_t &p,bool request,unsigned age,unsigned center) {
  if(!request || age>1500 || !p.deviceIsConnected || !p.poseIsValid){
   fixed=false; return false;
  }
  for(int i=0;i<3;i++){
   if(!fixed || epoch!=center) pos[i]=p.vecPosition[i];
   p.vecPosition[i]=pos[i];
   p.vecVelocity[i]=p.vecAcceleration[i]=0;
  }
  epoch=center; fixed=true; return true;
 }
};
