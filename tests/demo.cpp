// Deterministic side-to-side movement and yaw for the README illustration.
#include "filter.h"
#include <cassert>
#include <cmath>
#include <cstdio>

int main() {
    const double pi=std::acos(-1.0);
    Lock lock;
    std::puts("t,x_cm,filtered_x_cm,yaw_deg,filtered_yaw_deg");
    for(int frame=0;frame<240;frame++) {
        const double t=frame/30.0;
        const double phase=t*pi/4;
        vr::DriverPose_t p={};
        const double x=0.07*std::sin(phase)+0.018*std::sin(3*phase);
        const double yaw=0.55*std::sin(2*phase);
        p.deviceIsConnected=p.poseIsValid=true;
        p.vecPosition[0]=x;
        p.qRotation={std::cos(yaw/2),0,std::sin(yaw/2),0};
        const bool ok=lock.apply(p,true,1,1);
        assert(ok && p.vecPosition[0]==0);
        const double outputYaw=2*std::atan2(p.qRotation.y,p.qRotation.w);
        assert(std::abs(outputYaw-yaw)<1e-10);
        std::printf("%.4f,%.4f,%.4f,%.4f,%.4f\n",t,x*100,p.vecPosition[0]*100,yaw*180/pi,outputYaw*180/pi);
    }
}
