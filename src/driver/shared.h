#define CHANNEL L"Local\\DS3SteamFilter_v1"
typedef struct {
 volatile LONG request, pulse, center;
 volatile LONG online, driverTick, poseTick, seq, active, valid, count;
 volatile double raw[3], out[3];
} Data;
