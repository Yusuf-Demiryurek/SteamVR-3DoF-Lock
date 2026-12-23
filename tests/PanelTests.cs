// Use an isolated mapping. Never touch an active SteamVR session.
using System;
using System.IO.MemoryMappedFiles;
using SteamVrLock;

static class PanelTests {
    static void Check(bool success, string name) {
        if (!success) throw new Exception("Test failed: "+name);
    }
    static void Main() {
        string channel=@"Local\SteamVR3DoF_Test_"+Guid.NewGuid().ToString("N");
        using(var backing=MemoryMappedFile.CreateNew(channel,88))
        using(var view=backing.CreateViewAccessor()) {
            using(var link=new Link(channel)) {
                Check(!link.Requested,"default");
                Check(Wire.Age(300,-200)==500u,"clock wrap");
                view.Write(12,1); view.Write(16,-10); view.Write(20,-10);
                view.Write(32,1); view.Write(36,2);
                for (int j=0;j<3;j++) {
                    view.Write(40+8*j,0.5+j);
                    view.Write(64+8*j,1.5+j);
                }
                Sample s=link.Snapshot();
                Check(s.Ready(689) && !s.Ready(690),"pose freshness boundary");
                Check(s.Raw[0]==.5 && s.Out[2]==3.5,"XYZ values");
                view.Write(24,1); Check(link.Snapshot()==null,"in-flight update");
                view.Write(24,2); view.Write(40,double.NaN);
                Check(!link.Snapshot().Ready(0),"non-finite sample");
                link.Enable();
                Check(view.ReadInt32(0)==1 && view.ReadInt32(8)==1,"lock");
                link.Recenter(); Check(view.ReadInt32(8)==2,"new anchor");
                link.Release(); Check(!link.Requested,"release");
                link.Enable();
            }
            Check(view.ReadInt32(0)==0,"releases on close");
        }
        Console.WriteLine("OK isolated shared memory, sample freshness, lock and release");
    }
}
