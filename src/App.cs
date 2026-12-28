using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("purrsor")]
[assembly: System.Reflection.AssemblyProduct("purrsor")]
[assembly: System.Reflection.AssemblyDescription("A tiny cat for your Windows cursor")]
[assembly: System.Reflection.AssemblyCompany("smilingjack17")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace Purrsor {
    sealed class App : ApplicationContext {
        readonly Options opt=new Options();
        readonly Motion motion=new Motion();
        readonly Pointer pointer=new Pointer();
        readonly Overlay overlay;
        readonly Sound sound=new Sound();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly FrameClock timer;
        readonly Icon icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly NotifyIcon tray;
        readonly ToolStripItem toggle,settings,exit;
        readonly bool smoke;
        Settings panel;
        Kitten kitten;
        int size,count,renderRate;
        Coat coat;
        bool paused,hidden,resting;
        double lastPanel,wakeUntil;
        bool disposed;
        public int Frames {get{return count;}}
        public bool AudioFound {get{return sound.Available;}}
        double Now {get{return clock.Elapsed.TotalSeconds;}}
        public App(bool test,bool open,int testRate=-1) {
            smoke=test;
            overlay=new Overlay(!test);overlay.Mouse=Mouse;overlay.Toggle=Toggle;
            opt.Read();
            if(smoke && testRate>=0){opt.Fps=testRate;opt.Coat=Coat.White;opt.Size=2;}
            tray=new NotifyIcon{Icon=icon,Text="purrsor",ContextMenuStrip=menu};
            var title=menu.Items.Add("purrsor");title.Enabled=false;
            settings=menu.Items.Add(opt.Lang.Settings,null,(s,e)=>ShowPanel());
            toggle=menu.Items.Add(opt.Lang.Pause,null,(s,e)=>Toggle());
            if(overlay.Hotkey)((ToolStripMenuItem)toggle).ShortcutKeyDisplayString="Ctrl+Alt+M";
            menu.Items.Add(new ToolStripSeparator());
            exit=menu.Items.Add(opt.Lang.Exit,null,(s,e)=>ExitThread());
            tray.DoubleClick+=(s,e)=>ShowPanel();
            tray.Visible=!test;
            if(!overlay.Input(true))throw new InvalidOperationException(opt.Lang.MouseError);
            overlay.Tick=Tick;
            overlay.Wake=Wake;
            timer=new FrameClock(overlay.Handle);
            Apply();
            if(open && !test)ShowPanel();
            clock.Restart();
            motion.Reset(Cursor.Position,0);
            timer.Schedule(opt.Rate);
        }
        void ShowPanel() {
            if(panel==null || panel.IsDisposed)panel=new Settings(opt,icon,Apply,Toggle,()=>Meow(true),()=>paused,overlay.Hotkey);
            panel.Show();panel.Activate();
        }
        void Apply() {
            motion.Nap=opt.Seconds;
            settings.Text=opt.Lang.Settings;exit.Text=opt.Lang.Exit;
            toggle.Text=paused?opt.Lang.Resume:opt.Lang.Pause;
            tray.Text=paused?"purrsor · "+opt.Lang.Paused:"purrsor";
            if(smoke)return;
            try {
                if(!pointer.Apply(!paused && opt.Dot))throw new InvalidOperationException();
            } catch(Exception) {
                pointer.Restore();opt.Dot=false;
                tray.ShowBalloonTip(3500,"purrsor",opt.Lang.PointerError,ToolTipIcon.Info);
            }
            opt.Save();
        }
        void Toggle() {
            paused=!paused;
            if(paused)overlay.Hide();
            else motion.Reset(Cursor.Position,Now);
            overlay.Input(!paused);
            Apply();
            if(paused)sound.Stop();
            else timer.Schedule(opt.Rate);
            if(panel!=null&&!panel.IsDisposed)panel.Invalidate();
        }
        void Meow(bool demo) {
            double t=Now;
            motion.React(Act.Meow,t,1.12);
            if(demo && !paused)Wake();
            if(!smoke&&(opt.Audio||demo))sound.Play(t);
        }
        void Wake() {
            if(!resting||paused)return;
            resting=false;wakeUntil=Now+.2;
            timer.Schedule(opt.Rate);
        }
        void Mouse(int flags,int delta) {
            if(paused)return;
            double t=Now;
            if((flags&0xc00)!=0)motion.Scroll(t,delta,(flags&0x800)!=0);
            if((flags&63)==0)return;
            Point p=Cursor.Position;
            for(int i=0;i<3;i++) {
                if((flags&(1<<(i*2)))!=0)motion.Button(1<<i,true,t,p);
                if((flags&(2<<(i*2)))!=0)motion.Button(1<<i,false,t,p);
            }
        }
        void Prepare(int pixels) {
            if(size==pixels && renderRate==opt.Rate && opt.Coat==coat && kitten!=null)return;
            if(kitten!=null)kitten.Dispose();
            coat=opt.Coat;size=pixels;renderRate=opt.Rate;
            kitten=new Kitten(Math.Min(448,(int)Math.Ceiling(pixels*(opt.Rate>60?3.0:3.72))),coat);
        }
        public void Tick() {
            if(disposed)return;
            double t=Now;
            if(smoke && t>2){ExitThread();return;}
            if(paused)return;
            Point p;bool busy;
            bool visible=overlay.Read(out p,out busy);
            if(!visible && !smoke) {
                overlay.Hide();hidden=true;resting=true;timer.Schedule(15);return;
            }
            if(hidden) {motion.Reset(p,t);hidden=false;}
            if(sound.Changed(t))Meow(false);
            Pose pose=motion.Tick(p,t,overlay.Dpi,busy);
            if(panel!=null&&!panel.IsDisposed&&t-lastPanel>=.031) {
                panel.RefreshCat(pose);lastPanel=t;
            }
            int fps=opt.Rate;
            if(!smoke && pose.Bubble==0 && t>wakeUntil && pose.Age>.5) {
                if(pose.Action==Act.Sleep)fps=12;
                if(pose.Action==Act.Sit)fps=20;
                if(pose.Action==Act.Idle)fps=30;
            }
            resting=fps<opt.Rate;
            // Arm the next deadline before painting. No extra wait after expensive frames.
            timer.Schedule(fps);
            Prepare((int)Math.Round(opt.Pixels*overlay.Dpi));
            overlay.Draw(kitten.Render(pose),p,size,!smoke);
            count++;
        }
        protected override void Dispose(bool disposing) {
            if(disposing&&!disposed) {
                disposed=true;timer.Dispose();pointer.Dispose();tray.Visible=false;
                overlay.Dispose();tray.Dispose();menu.Dispose();
                if(panel!=null&&!panel.IsDisposed)panel.Dispose();
                if(kitten!=null)kitten.Dispose();icon.Dispose();sound.Dispose();
            }
            base.Dispose(disposing);
        }
    }
    static class Program {
        [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread] static void Main(string[] args) {
            if(args.Length==3&&args[0]=="--guard") {
                int pid;
                if(int.TryParse(args[1],out pid)&&args[2].StartsWith("Local\\purrsor",StringComparison.Ordinal))Pointer.Guard(pid,args[2]);
                return;
            }
            bool smoke=Array.IndexOf(args,"--smoke")>=0;
            try {SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){SetProcessDPIAware();}
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            bool own;
            using(var mutex=new Mutex(true,smoke?null:"Local\\PurrsorDesktop",out own)) {
                if(!own){var saved=new Options();saved.Read();MessageBox.Show(saved.Lang.Running,"purrsor");return;}
                try {
                    using(var app=new App(smoke,Array.IndexOf(args,"--quiet")<0)){
                        Application.Run(app);
                        if(smoke && app.Frames<5)Environment.ExitCode=2;
                    }
                } catch(Exception e) {
                    if(!smoke)MessageBox.Show(e.Message,"purrsor",MessageBoxButtons.OK,MessageBoxIcon.Error);
                    Environment.ExitCode=1;
                }
            }
        }
    }
}
