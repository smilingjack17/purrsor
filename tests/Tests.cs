using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace Purrsor {
    static class Tests {
        static void Check(bool condition,string name) { if(!condition) throw new Exception(name); }
        static void Expect(Pose p,Act a) {Check(p.Action==a,a+" got "+p.Action);}
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT rect);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L,T,R,B; }
        static bool Above(IntPtr a,IntPtr b) {
            for(int i=0;i<128 && b!=IntPtr.Zero;i++) {
                b=GetWindow(b,3);if(a==b)return true;
            }
            return false;
        }
        static void Topmost() {
            // Tiny transparent test windows exercise the real desktop z-order without activating.
            using(var a=new Overlay(false))
            using(var b=new Overlay(false))
            using(var dot=new Bitmap(8,8)){
                dot.SetPixel(4,4,Color.FromArgb(1,1,1,1));
                var foreground=GetForegroundWindow();
                Point p;bool busy;
                a.Read(out p,out busy);b.Read(out p,out busy);
                a.Draw(dot,p,8,true);b.Draw(dot,p,8,true);
                Check(Above(b.Handle,a.Handle),"competitor on top");
                RECT r;Check(GetWindowRect(a.Handle,out r),"bounds");
                a.KeepAbove(Rectangle.FromLTRB(r.L,r.T,r.R,r.B),true);
                Check(Above(a.Handle,b.Handle),"topmost recovery");
                Check(GetForegroundWindow()==foreground,"no activation");
                Console.WriteLine("Z order, focus OK");
            }
        }
        static void Locales() {
            string path="work/options-test.ini";
            File.WriteAllLines(path,new[]{"orange=1","size=2","nap=1","dot=1","audio=1"});
            var opt=new Options(path);opt.Read();
            Check(opt.Coat==Coat.Ginger && opt.Size==2 && opt.Rate==60,"v1 import");
            using(var f=new Settings(opt,SystemIcons.Application,()=>{},()=>{},()=>{},()=>false,true)) {
                foreach(var l in Language.All) {
                    opt.Lang=l;opt.Coat=Coat.White;opt.Fps=2;opt.Save();
                    var verify=new Options(path);verify.Read();
                    Check(verify.Lang==l && verify.Coat==Coat.White && verify.Rate==120,"preferences");
                    Check(l.Status.Length==Enum.GetValues(typeof(Act)).Length,"actions");
                    f.RefreshCat(new Pose(Act.Meow,1.2,.27,0,0,1,0));
                    using(var screen=new Bitmap(f.Width,f.Height)) {
                        f.DrawToBitmap(screen,new Rectangle(0,0,screen.Width,screen.Height));
                        screen.Save("work/panel-"+l.Code+".png");
                    }
                }
            }
            Console.WriteLine("Legacy import, six languages and coat/FPS persistence OK");
        }
        static void Rolls() {
            var m=new Motion();var p=Point.Empty;
            for(int sign=-1;sign<=1;sign+=2)foreach(int hz in new[]{30,60,120}) {
                m.Reset(p,0);m.Scroll(0,120*sign);
                double last=0;
                for(int i=1;i<=hz;i++) {
                    var pose=m.Tick(p,i/(double)hz,1,false);
                    Check(!pose.Horizontal && sign*pose.Roll>=last,"wheel direction");
                    last=sign*pose.Roll;
                }
                Check(Math.Abs(last-1)<.001,"one turn");
                m.Scroll(2,120*sign,true);
                Check(m.Tick(p,2.02,1,false).Horizontal,"side scroll");
            }
            m.Reset(p,0);m.Scroll(0,120);
            var mid=m.Tick(p,.04,1,false);m.Scroll(.041,-120);
            Check(m.Tick(p,.08,1,false).Roll<mid.Roll,"reverse");
            m.React(Act.Meow,1,1.12);m.Button(1,true,1.04,p);
            Check(m.Tick(p,1.1,1,false).Bubble>0,"meow over clicks");
            Check(m.Tick(p,2.2,1,false).Bubble==0,"meow ends");
            Console.WriteLine("Roll axes, reversal, timing and bubble lifetime OK");
        }
        static void Sheet() {
            using(var b=new Bitmap(1200,800))
            using(var g=Graphics.FromImage(b))
            using(var k=new Kitten(310,Coat.White)) {
                g.Clear(Color.White);
                using(var dark=new SolidBrush(Color.FromArgb(31,32,42)))g.FillRectangle(dark,0,600,1200,200);
                for(int i=0;i<24;i++) {
                    double a=(i%6)*Math.PI/3;
                    Act action=i<6?Act.Roll:i<12?Act.Run:i<18?Act.Walk:new[]{Act.Sit,Act.Sleep,Act.Wake,Act.Meow,Act.Left,Act.Both}[i-18];
                    var pose=new Pose(action,1.3,i==19?1:.15,a,i<12?1:Math.Cos(a),i<12?0:Math.Sin(a),i/6.0);
                    g.DrawImage(k.Render(pose),i%6*200-5,i/6*200,210,210);
                }
                b.Save("work/white.png");
            }
        }
        [STAThread] static void Main(string[] args) {
            if(args.Length==3&&args[0]=="--guard"){Pointer.Guard(int.Parse(args[1]),args[2]);return;}
            if(args.Length==1 && args[0]=="pointer") {
                string before=Pointer.Shape();Check(before.Length>2,"query");
                using(var dot=new Pointer()){
                    Check(dot.Apply(true),"set");
                    Check(before!=Pointer.Shape(),"different pointer");
                    dot.Restore();
                }
                Check(before==Pointer.Shape(),"restore");
                Console.WriteLine("Dot, guard and original cursor pixel data + hotspot OK.");
                return;
            }
            Program.SetProcessDpiAwarenessContext(new IntPtr(-4));
            System.Windows.Forms.Application.EnableVisualStyles();
            using(var audio=new Sound()) {
                audio.Changed(0);
                Console.WriteLine("Audio endpoint: "+audio.Available);
                audio.Observe(.5f,0);
                Check(!audio.Observe(.5f,0)&&audio.Observe(.54f,0)&&audio.Observe(.54f,1),"volume change");
            }
            using(var f=new Settings(new Options(),SystemIcons.Application,()=>{},()=>{},()=>{},()=>false,true)) {
                f.RefreshCat(new Pose(Act.Sit,1.2,0,0,0,1,0));
                using(var screen=new Bitmap(f.Width,f.Height)) {
                    f.DrawToBitmap(screen,new Rectangle(0,0,screen.Width,screen.Height));
                    screen.Save("work/panel.png");
                }
            }
            Topmost();Locales();Rolls();Sheet();
            using(var cat=new Kitten(228,Coat.White))
            using(var overlay=new Overlay(false)) {
                var clock=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<150;i++) {
                    var b=cat.Render(new Pose(Act.Run,i*.01,i*.01,i*.2,1,0,0));
                    overlay.Draw(b,Point.Empty,76,false);
                }
                Console.WriteLine("Render+update time per running frame: "+(clock.Elapsed.TotalMilliseconds/150).ToString("F2")+" ms");
            }
            using(var app=new App(true,false,2)) {
                System.Windows.Forms.Application.Run(app);
                Console.WriteLine("120 target, large white cat, hidden layer in two seconds: "+app.Frames);
                Check(app.Frames>4,"frames");
            }
            var m=new Motion();var p=new Point(200,100);m.Reset(p,0);
            Expect(m.Tick(p,0,1,false),Act.Idle);
            Expect(m.Tick(p,2,1,false),Act.Sit);
            Expect(m.Tick(p,13,1,false),Act.Sleep);
            p.X++;Expect(m.Tick(p,14,1,false),Act.Wake);
            for(int i=0;i<3;i++) {
                double t=15+i;
                m.Button(1<<i,true,t,p);
                Expect(m.Tick(p,t,1,false),new[]{Act.Left,Act.Right,Act.Both}[i]);
                p.X+=14;Expect(m.Tick(p,t+.02,1,false),Act.Drag);m.Button(1<<i,false,t+.04,p);
            }
            Expect(m.Tick(p,18,1,true),Act.Load);
            m.Scroll(19,-120); Expect(m.Tick(p,19,1,false),Act.Roll);
            m.Reset(p,20);
            for(int i=0;i<7;i++) {
                p.X+=i%2==0?65:-65;
                var q=m.Tick(p,20.1+i*.1,1,false);
                if(i==3)Expect(q,Act.Purr);
                if(i==6)Expect(q,Act.Fall);
            }
            m.React(Act.Meow,22,.8); Expect(m.Tick(p,22,1,false),Act.Meow);
            m.Reset(p,30);
            for(int i=0;i<10;i++){p.X+=22;m.Tick(p,30+i*.016,1,false);}
            p.X+=25;Expect(m.Tick(p,30.16,1,false),Act.Run);
            using(var b=new Bitmap(1000,650))
            using(var g=Graphics.FromImage(b))
            using(var k=new Kitten(320,Coat.Black))
            using(var o=new Kitten(320,Coat.Ginger)) {
                g.Clear(Color.FromArgb(226,226,237));
                using(var dark=new SolidBrush(Color.FromArgb(37,34,48)))g.FillRectangle(dark,0,450,1000,200);
                for(int j=0;j<20;j++){
                    Act a=(Act)(j%15);
                    var pose=new Pose(a,1.4,a==Act.Fall?.9:.15,1.5,j==2?-1:.7,j==2?0:.7,.19);
                    if(j==18)pose=new Pose(Act.Sit,1.4,.2,0,0,1,0);
                    if(j==19)pose=new Pose(Act.Walk,1.4,.2,1,.6,-.8,0);
                    int x=j%5*200,y=j/5*150;
                    g.DrawImage((j<15?k:o).Render(pose),x-8,y-32,216,216);
                }
                b.Save("work/grid.png",ImageFormat.Png);
            }
            Console.WriteLine("Motion checks passed.");

        }
    }
}
