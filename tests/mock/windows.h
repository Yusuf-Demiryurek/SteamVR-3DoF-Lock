// Linux mock for unit testing provider dispatch only.
#include <cstdint>
#include <cstring>
#include <string>
#include <vector>
#define __declspec(x)
using LONG=int32_t;
using DWORD=uint32_t;
using HANDLE=void*;
using HMODULE=void*;
using LPCWSTR=const wchar_t*;
using SRWLOCK=int;
constexpr int SRWLOCK_INIT=0, PAGE_READWRITE=1,PAGE_READONLY=2,MEM_IMAGE=3,FILE_MAP_ALL_ACCESS=4,GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS=8,GET_MODULE_HANDLE_EX_FLAG_PIN=16;
constexpr HANDLE INVALID_HANDLE_VALUE=nullptr;
struct MEMORY_BASIC_INFORMATION{int Type,Protect;};
static DWORD now=3000;
inline DWORD GetTickCount(){return now;}
inline void AcquireSRWLockExclusive(int*){}
inline void ReleaseSRWLockExclusive(int*){}
inline LONG InterlockedIncrement(volatile LONG*p){return ++*p;}
inline LONG InterlockedExchange(volatile LONG*p,LONG n){LONG old=*p;*p=n;return old;}
inline void* InterlockedCompareExchangePointer(void**p,void*n,void*old){auto v=*p;if(v==old)*p=n;return v;}
inline int VirtualQuery(void*,MEMORY_BASIC_INFORMATION*i,size_t){*i={MEM_IMAGE,PAGE_READONLY};return 1;}
inline bool VirtualProtect(void*,size_t,DWORD,DWORD*old){*old=PAGE_READONLY;return true;}
inline bool GetModuleHandleExW(int,LPCWSTR,HMODULE*){return true;}
inline HANDLE CreateFileMappingW(HANDLE,void*,int,int,size_t,LPCWSTR){static uint64_t area[256]={};return area;}
inline void* MapViewOfFile(HANDLE h,int,int,int,int){return h;}
inline void CloseHandle(HANDLE){}
