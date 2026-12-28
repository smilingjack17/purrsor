using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Purrsor {
    // One outstanding frame at a time. The waiting thread never paints, reads input,
    // or spins. A slow frame skips missed deadlines instead of queuing more paints.
    sealed class FrameClock : IDisposable {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr CreateWaitableTimerEx(IntPtr attributes,string name,uint flags,uint access);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool SetWaitableTimer(SafeWaitHandle timer,ref long due,int period,IntPtr callback,IntPtr arg,bool resume);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
        public const int Message=0x8000+111;
        readonly IntPtr handle;
        readonly EventWaitHandle wake=new AutoResetEvent(false);
        readonly ManualResetEvent stop=new ManualResetEvent(false);
        readonly Thread worker;
        readonly bool precise;
        readonly Stopwatch clock=Stopwatch.StartNew();
        double deadline;
        int rate;
        public FrameClock(IntPtr target) {
            handle=target;
            var native=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);
            if(native!=IntPtr.Zero) {
                wake.SafeWaitHandle=new SafeWaitHandle(native,true);
                precise=true;
            }
            worker=new Thread(Wait){IsBackground=true,Name="purrsor frame clock"};
            worker.Start();
        }
        void Wait() {
            var handles=new WaitHandle[]{stop,wake};
            while(WaitHandle.WaitAny(handles)==1) {
                if(!PostMessage(handle,Message,IntPtr.Zero,IntPtr.Zero))break;
            }
        }
        public void Schedule(int fps) {
            double now=clock.Elapsed.TotalSeconds,step=1.0/fps;
            if(rate!=fps || deadline<=now-2*step)deadline=now;
            rate=fps;deadline+=step;
            // Retain the absolute phase across short stalls.
            while(deadline<=now)deadline+=step;
            long due=-(long)Math.Max(1000,(deadline-now)*10000000);
            if(precise && SetWaitableTimer(wake.SafeWaitHandle,ref due,0,IntPtr.Zero,IntPtr.Zero,false))return;
            // Compatibility path on Windows builds without high-resolution timers.
            if(fallback==null)fallback=new Timer(_=>wake.Set(),null,-1,-1);
            fallback.Change(Math.Max(1,(int)Math.Round(-due/10000.0)),-1);
        }
        Timer fallback;
        public void Dispose() {
            stop.Set();worker.Join();
            if(fallback!=null)using(var done=new ManualResetEvent(false)){fallback.Dispose(done);done.WaitOne();}
            wake.Dispose();stop.Dispose();
        }
    }
}
