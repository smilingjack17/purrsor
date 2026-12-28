using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Purrsor {
    sealed class Overlay : NativeWindow, IDisposable {
        [StructLayout(LayoutKind.Sequential)] struct RawDevice { public ushort page,usage; public uint flags; public IntPtr window; }
        [StructLayout(LayoutKind.Sequential)] struct CursorInfo { public int size,flags; public IntPtr cursor; public Point point; }
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
        [DllImport("user32.dll")] internal static extern IntPtr LoadCursor(IntPtr h,int id);
        [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(ref RawDevice device,uint count,uint size);
        [DllImport("user32.dll")] static extern unsafe uint GetRawInputData(IntPtr handle,uint cmd,byte* data,ref uint length,uint header);
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint flags,int key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,ref Point pos,ref Size sz,IntPtr src,ref Point origin,uint key,ref uint blend,uint flags);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int relation);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Bounds rect);
        [StructLayout(LayoutKind.Sequential)] struct Bounds {public int left,top,right,bottom;}
        [StructLayout(LayoutKind.Sequential)] struct Dib {
            public int size,width,height;public ushort planes,bits;
            public int compression,bytes,dpiX,dpiY,used,important;
        }
        [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateDIBSection(IntPtr dc,ref Dib dib,uint usage,out IntPtr pixels,IntPtr section,uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p,int flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor,int type,out uint dx,out uint dy);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h,ref MonitorInfo info);
        [StructLayout(LayoutKind.Sequential)] struct MonitorInfo {public int size;public int left,top,right,bottom,l,t,r,b,flags;}
        readonly IntPtr dc=CreateCompatibleDC(IntPtr.Zero);
        readonly IntPtr wait=LoadCursor(IntPtr.Zero,32514),working=LoadCursor(IntPtr.Zero,32650);
        IntPtr monitor;
        MonitorInfo bounds;
        bool enabled,shown;
        int horizontal=1,vertical=1;
        public double Dpi=1;
        public bool Hotkey;
        public Action Toggle,Tick;
        public Action Wake;
        IntPtr surface,previous;
        Bitmap bitmap;
        Graphics canvas;
        long checkAt;
        public Action<int,int> Mouse;
        public Overlay(bool keys) {
            CreateHandle(new CreateParams{Caption="purrsor",Style=unchecked((int)0x80000000),ExStyle=0x080800A8});
            if(keys)Hotkey=RegisterHotKey(Handle,313,0x4003,0x4D);
        }
        public bool Input(bool value) {
            if(enabled==value)return true;
            RawDevice raw=new RawDevice{page=1,usage=2,flags=value?256u:1u,window=value?Handle:IntPtr.Zero};
            if(!RegisterRawInputDevices(ref raw,1,(uint)Marshal.SizeOf(typeof(RawDevice))))return false;
            enabled=value;return true;
        }
        protected override unsafe void WndProc(ref Message m) {
            if(m.Msg==FrameClock.Message){if(Tick!=null)Tick();return;}
            if(m.Msg==0x47 || m.Msg==0x1c)checkAt=0;
            if(m.Msg==0x0312 && Toggle!=null)Toggle();
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
            if(m.Msg==0x7e || m.Msg==0x2e0) monitor=IntPtr.Zero;
            if(m.Msg==0xff && enabled && Mouse!=null) {
                byte* data=stackalloc byte[64];uint count=64,header=24; // RAWINPUTHEADER on Win64
                uint received=GetRawInputData(m.LParam,0x10000003,data,ref count,header);
                if(received>=48 && received<=64 && *(uint*)data==0) {
                    if(Wake!=null)Wake();
                    int flags=*(ushort*)(data+28);
                    if(flags!=0)Mouse(flags,*(short*)(data+30));
                }
            }
            base.WndProc(ref m);
        }
        public bool Read(out Point p,out bool busy) {
            CursorInfo c=new CursorInfo{size=Marshal.SizeOf(typeof(CursorInfo))};
            bool valid=GetCursorInfo(ref c);
            busy=c.cursor==wait||c.cursor==working;p=c.point;
            if(!valid || c.flags!=1)return false;
            IntPtr h=MonitorFromPoint(p,2);
            if(h!=monitor) {
                bounds.size=Marshal.SizeOf(typeof(MonitorInfo));
                if(!GetMonitorInfo(h,ref bounds))return false;
                monitor=h;uint dx,dy; Dpi=GetDpiForMonitor(h,0,out dx,out dy)==0?dx/96.0:1;
                horizontal=vertical=1;
            }
            return true;
        }
        void FreeSurface() {
            if(canvas==null)return;
            canvas.Dispose();bitmap.Dispose();SelectObject(dc,previous);DeleteObject(surface);
            canvas=null;bitmap=null;
        }
        // Reuse the same top-down premultiplied DIB, including the native DC.
        void Resize(int side) {
            if(bitmap!=null && bitmap.Width==side)return;
            FreeSurface();
            var info=new Dib{size=40,width=side,height=-side,planes=1,bits=32};
            IntPtr pixels;
            surface=CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);
            if(surface==IntPtr.Zero)throw new Win32Exception();
            previous=SelectObject(dc,surface);
            bitmap=new Bitmap(side,side,side*4,PixelFormat.Format32bppPArgb,pixels);
            canvas=Graphics.FromImage(bitmap);
            canvas.InterpolationMode=InterpolationMode.HighQualityBilinear;
            canvas.PixelOffsetMode=PixelOffsetMode.HighQuality;
            canvas.CompositingMode=CompositingMode.SourceCopy;
        }
        // A second window in the topmost band can move above the pet after it was shown.
        // Reassert only when a visible window above us intersects the pet. No activation.
        internal void KeepAbove(Rectangle area,bool force=false) {
            long now=Stopwatch.GetTimestamp();
            if(!force && now<checkAt)return;
            checkAt=now+Stopwatch.Frequency/25;
            IntPtr other=Handle;
            for(int i=0;i<80;i++) {
                other=GetWindow(other,3); // GW_HWNDPREV
                if(other==IntPtr.Zero || other==Handle)break;
                Bounds rect;
                if(!IsWindowVisible(other)||!GetWindowRect(other,out rect))continue;
                if(rect.left>=area.Right || rect.right<=area.Left || rect.top>=area.Bottom || rect.bottom<=area.Top)continue;
                // NOACTIVATE | NOOWNERZORDER | NOSENDCHANGING | NOMOVE | NOSIZE
                SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x613);
                checkAt=now+Stopwatch.Frequency/25;
                break;
            }
        }
        public void Draw(Bitmap bmp,Point p,int size,bool reveal) {
            int side=(int)Math.Ceiling(size*1.86);
            Resize(side);
            canvas.DrawImage(bmp,0,0,side,side);
            canvas.Flush();
            // Use hysteresis so the kitten changes sides only once near a screen edge.
            if(bounds.right-p.X<size*1.23)horizontal=-1;
            else if(bounds.right-p.X>size*1.8)horizontal=1;
            if(bounds.bottom-p.Y<size*1.23)vertical=-1;
            else if(bounds.bottom-p.Y>size*1.8)vertical=1;
            int cx=p.X+horizontal*(int)(size*.61),cy=p.Y+vertical*(int)(size*.58);
            // Reserve space above both ears for the volume balloon, even at screen edges.
            cx=Math.Max(bounds.left+(int)(size*.75),Math.Min(bounds.right-(int)(size*.75),cx));
            cy=Math.Max(bounds.top+side/2,Math.Min(bounds.bottom-(int)(size*.65),cy));
            var pos=new Point(cx-side/2,cy-side/2);
            var zero=new Point(); var sz=bitmap.Size; uint blend=0x01ff0000;
            if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref sz,dc,ref zero,0,ref blend,2))throw new Win32Exception();
            if(!reveal)return;
            if(!shown) {
                shown=SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x253);
                checkAt=0;
            } else KeepAbove(new Rectangle(pos,sz));
        }
        public void Hide(){if(shown)ShowWindow(Handle,0);shown=false;}
        public void Dispose() {
            Hide(); Input(false);
            if(Hotkey)UnregisterHotKey(Handle,313);
            FreeSurface();DestroyHandle(); DeleteDC(dc);
        }
    }

    // Replace only OCR_NORMAL. All other standard and application-specific pointers keep their roles.
    sealed class Pointer : IDisposable {
        [StructLayout(LayoutKind.Sequential)] struct Info {
            public int icon,hotX,hotY;
            public IntPtr mask,color;
        }
        [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h,out Info info);
        [DllImport("user32.dll")] static extern IntPtr CreateIconIndirect(ref Info info);
        [DllImport("user32.dll")] static extern IntPtr CopyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern bool SetSystemCursor(IntPtr cursor,uint id);
        [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint action,uint p,IntPtr data,uint flags);
        IntPtr saved;
        EventWaitHandle armed;
        public bool Active {get{return saved!=IntPtr.Zero;}}
        public static void Guard(int pid,string name) {
            try {
                using(var parent=Process.GetProcessById(pid))
                using(var ready=EventWaitHandle.OpenExisting(name+"Ready"))
                using(var flag=EventWaitHandle.OpenExisting(name)) {
                    ready.Set();
                    parent.WaitForExit();
                    if(flag.WaitOne(0))SystemParametersInfo(0x57,0,IntPtr.Zero,0);
                }
            } catch(ArgumentException){} catch(WaitHandleCannotBeOpenedException){}
        }
        void StartGuard() {
            if(armed!=null)return;
            var name="Local\\purrsor"+Guid.NewGuid().ToString("N");
            using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,name+"Ready")) {
                var flag=new EventWaitHandle(false,EventResetMode.ManualReset,name);
                try {
                    var start=new ProcessStartInfo(Application.ExecutablePath,"--guard "+Process.GetCurrentProcess().Id+" "+name){UseShellExecute=false,CreateNoWindow=true};
                    using(var child=Process.Start(start)) {
                        if(!ready.WaitOne(3500)||child.HasExited)throw new InvalidOperationException("Could not start cursor recovery.");
                    }
                    armed=flag;
                } finally {if(armed==null)flag.Dispose();}
            }
        }
#if TEST
        internal static string Shape() {
            Info i;
            if(!GetIconInfo(Overlay.LoadCursor(IntPtr.Zero,32512),out i))return "";
            try {
                using(var b=Bitmap.FromHbitmap(i.color!=IntPtr.Zero?i.color:i.mask))
                using(var ms=new System.IO.MemoryStream()) {
                    b.Save(ms,ImageFormat.Png);
                    return i.hotX+","+i.hotY+":"+Convert.ToBase64String(ms.ToArray());
                }
            } finally {Overlay.DeleteObject(i.mask);Overlay.DeleteObject(i.color);}
        }
#endif
        internal static IntPtr Dot() {
            Size size=SystemInformation.CursorSize;
            int m=Math.Max(5,(int)Math.Round(size.Width*.18));
            using(var b=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(b)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.White,1,1,2*m,2*m);
                g.FillEllipse(Brushes.Black,2,2,2*m-2,2*m-2);
                using(var lime=new SolidBrush(Color.FromArgb(218,252,85)))g.FillEllipse(lime,4,4,2*m-6,2*m-6);
                IntPtr icon=b.GetHicon();
                try {
                    Info i;
                    if(!GetIconInfo(icon,out i))return IntPtr.Zero;
                    try {i.icon=0;i.hotX=i.hotY=m+1;return CreateIconIndirect(ref i);}
                    finally {Overlay.DeleteObject(i.mask);Overlay.DeleteObject(i.color);}
                } finally {DestroyIcon(icon);}
            }
        }
        public bool Apply(bool useDot) {
            if(useDot==Active)return true;
            if(!useDot){Restore();return true;}
            StartGuard();
            IntPtr original=CopyIcon(Overlay.LoadCursor(IntPtr.Zero,32512));
            if(original==IntPtr.Zero)return false;
            IntPtr dot=Dot();
            if(dot==IntPtr.Zero){DestroyIcon(original);return false;}
            saved=original;armed.Set();
            if(SetSystemCursor(dot,32512))return true;
            DestroyIcon(saved);saved=IntPtr.Zero;armed.Reset();return false;
        }
        public void Restore() {
            if(!Active)return;
            if(SetSystemCursor(saved,32512)||SystemParametersInfo(0x57,0,IntPtr.Zero,0))armed.Reset();
            saved=IntPtr.Zero;
        }
        public void Dispose() {Restore();if(armed!=null)armed.Dispose();}
    }
}
