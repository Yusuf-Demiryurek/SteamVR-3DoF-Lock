using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// Read-only OpenVR test, intentionally in a separate process from the control panel.
public static class SteamVrPoseProbe {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    static extern IntPtr LoadLibraryExW(string file,IntPtr reserved,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true,SetLastError=true)]
    static extern IntPtr GetProcAddress(IntPtr mod,string name);
    [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr mod);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate uint Init(ref int error,int appType,IntPtr startupInfo);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void Shutdown();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl,CharSet=CharSet.Ansi)]
    delegate IntPtr GetInterface([MarshalAs(UnmanagedType.LPStr)]string version,ref int error);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void GetPose(int origin,float prediction,IntPtr poses,uint count);
    static T Api<T>(IntPtr mod,string name) where T:class {
        IntPtr p=GetProcAddress(mod,name);
        if(p==IntPtr.Zero)throw new EntryPointNotFoundException(name);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(p,typeof(T));
    }
    static bool Running(){
        var procs=Process.GetProcessesByName("vrserver");bool ok=procs.Length>0;
        foreach(var p in procs)p.Dispose();return ok;
    }
    static float F(IntPtr p,int offset){return BitConverter.ToSingle(BitConverter.GetBytes(Marshal.ReadInt32(p,offset)),0);}
    static double Angle(float[] a,float[] b) {
        double trace=0;
        for(int i=0;i<12;i++)if(i%4!=3)trace+=a[i]*b[i];
        return Math.Acos(Math.Min(1,Math.Max(-1,(trace-1)/2)))*180/Math.PI;
    }
    static double Distance(float[] a,float[] b){
        double x=a[3]-b[3],y=a[7]-b[7],z=a[11]-b[11];return Math.Sqrt(x*x+y*y+z*z);
    }
    static int Main(string[] args) {
        int status = 0;
        try {
            if (args.Length != 1 || !Path.IsPathRooted(args[0]) ||
                !String.Equals(Path.GetFileName(args[0]), "openvr_api.dll", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Start this check from the SteamVR 3DoF Lock panel.");
            Run(args[0]);
        } catch (Exception ex) { Console.WriteLine(ex.Message); status = 1; }
        if (!Console.IsInputRedirected) { Console.WriteLine("Press Enter to close."); Console.ReadLine(); }
        return status;
    }
    public static void Run(string dll){
        if(!Environment.Is64BitProcess)throw new InvalidOperationException("This tool requires a 64-bit process.");
        if(!Running())throw new InvalidOperationException("Start SteamVR before checking the pose.");
        if(!File.Exists(dll))throw new FileNotFoundException(dll);
        IntPtr mod=LoadLibraryExW(Path.GetFullPath(dll),IntPtr.Zero,8); // LOAD_WITH_ALTERED_SEARCH_PATH
        if(mod==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        bool initialized=false;Shutdown shutdown=null;IntPtr buf=IntPtr.Zero;
        try{
            var init=Api<Init>(mod,"VR_InitInternal2");
            shutdown=Api<Shutdown>(mod,"VR_ShutdownInternal");
            var get=Api<GetInterface>(mod,"VR_GetGenericInterface");
            int error=0;init(ref error,3,IntPtr.Zero); // VRApplication_Background: no runtime startup requested
            if(error!=0)throw new InvalidOperationException("VR_InitInternal2 returned "+error);
            initialized=true;
            // Deliberately never guess an ABI. Valve OpenVR IVRSystem_026 defines
            // GetDeviceToAbsoluteTrackingPose as function-table slot 12 (zero-based).
            error=0;IntPtr table=get("FnTable:IVRSystem_026",ref error);
            if(error!=0||table==IntPtr.Zero)
                throw new NotSupportedException("IVRSystem_026 is unavailable ("+error+"). The position lock works independently of this check.");
            IntPtr fn=Marshal.ReadIntPtr(table,12*IntPtr.Size);
            if(fn==IntPtr.Zero)throw new InvalidOperationException("OpenVR pose function unavailable.");
            GetPose pose=(GetPose)Marshal.GetDelegateForFunctionPointer(fn,typeof(GetPose));
            // TrackedDevicePose_t Windows: matrix 48 bytes, two vectors of 12 bytes,
            // enum at 72, bools at 76 and 77, padded to 80.
            buf=Marshal.AllocHGlobal(80);
            Console.WriteLine("Reading OpenVR poses in standing space with zero prediction.");
            Console.WriteLine("Stay seated with the rig stopped. On GO, lean about 5 cm, then gently turn your head.");
            for(int i=3;i>0;i--){Console.WriteLine(i+"...");Thread.Sleep(1000);}
            Console.WriteLine("GO! Sampling for 8 seconds...");
            float[] baseline=null;double maxP=0,maxA=0;int samples=0,invalid=0;
            Stopwatch t=Stopwatch.StartNew();
            while(t.ElapsedMilliseconds<8000) {
                if(!Running())throw new InvalidOperationException("SteamVR closed during the check.");
                for(int i=0;i<80;i++)Marshal.WriteByte(buf,i,0);
                pose(1,0f,buf,1);
                if(Marshal.ReadByte(buf,76)!=0&&Marshal.ReadByte(buf,77)!=0){
                    float[] matrix=new float[12];bool finite=true;
                    for(int i=0;i<12;i++){matrix[i]=F(buf,4*i);finite&=!(Single.IsNaN(matrix[i])||Single.IsInfinity(matrix[i]));}
                    if(finite) {
                        if(baseline==null)baseline=(float[])matrix.Clone();
                        maxP=Math.Max(maxP,Distance(baseline,matrix));
                        maxA=Math.Max(maxA,Angle(baseline,matrix));
                        samples++;
                    }else invalid++;
                }else invalid++;
                Thread.Sleep(100);
            }
            Console.WriteLine("\n--- OpenVR results ---");
            Console.WriteLine("Valid samples {0} / invalid {1}",samples,invalid);
            Console.WriteLine("Peak translation {0:F2} cm",maxP*100);
            Console.WriteLine("Peak rotation {0:F1} degrees",maxA);
            if(samples<20||invalid>5)Console.WriteLine("Unstable or insufficient tracking. Result inconclusive.");
            else if(maxP<=.002&&maxA>=5)Console.WriteLine("Position stayed within 2 mm while rotation changed by at least 5 degrees.");
            else if(maxP>.002)Console.WriteLine("OpenVR position changed by more than 2 mm. Check the lock and runtime.");
            else Console.WriteLine("Too little rotation to evaluate. Try again with a gentle turn.");
            Console.WriteLine("This measures the OpenVR client pose. Check the final view in your headset.");
        }finally{
            if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);
            if(initialized&&shutdown!=null)shutdown();
            FreeLibrary(mod);
        }
    }
}
