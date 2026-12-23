using System;
using System.IO.MemoryMappedFiles;
using System.Threading;

namespace SteamVrLock {
    // The existing x64 driver uses exactly this 88-byte shared-memory layout.
    static class Wire {
        public const int Request=0, Pulse=4, Center=8, Online=12, DriverTick=16,
            PoseTick=20, Seq=24, Active=28, Valid=32, Count=36, Raw=40, Out=64, Size=88;
        public static uint Age(int now, int then) { return unchecked((uint)(now-then)); }
    }
    sealed class Sample {
        public int Online, DriverTick, PoseTick, Active, Valid, Count;
        public readonly double[] Raw=new double[3], Out=new double[3];
        public bool Ready(int t) {
            return Online==1 && Wire.Age(t,DriverTick)<2000 &&
                Count!=0 && Valid!=0 && Wire.Age(t,PoseTick)<700 &&
                Finite(Raw) && Finite(Out);
        }
        static bool Finite(double[] xyz) {
            foreach(double x in xyz) if(double.IsNaN(x)||double.IsInfinity(x))return false;
            return true;
        }
    }
    sealed class Link : IDisposable {
        MemoryMappedFile map;
        MemoryMappedViewAccessor view;
        public Link() : this(@"Local\DS3SteamFilter_v1") {}
        internal Link(string channel) {
            map=MemoryMappedFile.CreateOrOpen(channel,Wire.Size,MemoryMappedFileAccess.ReadWrite);
            view=map.CreateViewAccessor(0,Wire.Size,MemoryMappedFileAccess.ReadWrite);
            Release();
        }
        public int Read(int p) { return view.ReadInt32(p); }
        public void Write(int p,int value) { view.Write(p,value); }
        public void Pulse() { Write(Wire.Pulse,Environment.TickCount); }
        public bool Requested { get { return Read(Wire.Request)!=0; } }
        public void Release() { Write(Wire.Request,0); }
        public void Recenter() { Write(Wire.Center,unchecked(Read(Wire.Center)+1)); }
        public void Enable() { Recenter(); Pulse(); Write(Wire.Request,1); }
        public Sample Snapshot() {
            // Seqlock: never display a mixed set of XYZ values.
            for(int i=0;i<5;i++){
                int seq=Read(Wire.Seq);
                if((seq&1)!=0)continue;
                Thread.MemoryBarrier();
                Sample s=new Sample { Online=Read(Wire.Online),DriverTick=Read(Wire.DriverTick),
                    PoseTick=Read(Wire.PoseTick),Active=Read(Wire.Active),Valid=Read(Wire.Valid),Count=Read(Wire.Count) };
                for(int j=0;j<3;j++){s.Raw[j]=view.ReadDouble(Wire.Raw+8*j);s.Out[j]=view.ReadDouble(Wire.Out+8*j);}
                Thread.MemoryBarrier();
                if(seq==Read(Wire.Seq))return s;
            }
            return null;
        }
        public void Dispose() {
            try { Release(); } finally { view.Dispose();map.Dispose(); }
        }
    }
}
