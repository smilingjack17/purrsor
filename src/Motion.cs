using System;
using System.Drawing;

namespace Purrsor {
    enum Act { Idle, Walk, Run, Left, Right, Both, Drag, Roll, Purr, Fall, Sit, Load, Sleep, Wake, Meow }

    struct Pose {
        public Act Action;
        public bool Horizontal;
        public double Bubble, Lift;
        public double Time, Age, Phase, X, Y, Roll;
        public Pose(Act action, double time, double age, double phase, double x, double y, double roll) {
            Horizontal=false; Bubble=action==Act.Meow?age+0.001:0;
            Lift=action==Act.Run?1:0;
            Action=action; Time=time; Age=age; Phase=phase; X=x; Y=y; Roll=roll;
        }
    }

    // Time in seconds. All motion distances are relative to 96 dpi.
    sealed class Motion {
        Point last, down;
        double activity, moved=-1, frame, stride, speed, x, y=1, start, until, wheel, rolled;
        double rollAt,rollSpeed,rollTarget,meowAt=-10,meowLast=-10,run;
        bool horizontal;
        double peakX, peakY, turnTime=-2, shakeAfter, began;
        int turns, buttons;
        bool dragging, sleeping, busy;
        Act transient, previous;
        public double Nap=12;
        public void Reset(Point p, double t) {
            last=down=p; activity=frame=t; moved=t-1; turnTime=t-2; until=shakeAfter=t;
            rollAt=t; meowAt=meowLast=t-10; stride=rollTarget=rollSpeed=run=0; horizontal=false;
            wheel=rolled=speed=peakX=peakY=x=0; y=1; buttons=turns=0;
            dragging=sleeping=busy=false; previous=Act.Idle; began=t;
        }
        public void React(Act a, double t, double duration) {
            start=t;
            if(a==Act.Meow) {
                // Hold the balloon open during repeated media-key events.
                if(t-meowLast>.42)meowAt=t;
                meowLast=t;
                start=meowAt+Math.Floor((t-meowAt)/.65)*.65;
            }
            transient=a; until=t+duration; activity=t; sleeping=false;
        }
        public void Button(int bit, bool pressed, double t, Point p) {
            activity=t;
            if(pressed) {
                if(buttons==0) down=p;
                buttons|=bit;
                React(buttons==1?Act.Left:buttons==2?Act.Right:Act.Both,t,.34);
            } else {
                buttons &= ~bit;
                if(buttons==0) dragging=false;
            }
        }
        // Keep one continuous phase during wheel bursts. Precision touchpads can send
        // fractions of a detent. Reversals turn back immediately instead of queuing.
        public void Scroll(double t,int delta,bool sideways=false) {
            if(delta==0)return;
            bool restart=t>=until || transient!=Act.Roll || horizontal!=sideways;
            if(restart) {
                rolled=wheel=rollSpeed=rollTarget=0; start=rollAt=t; horizontal=sideways;
            }
            int sign=Math.Sign(delta);
            if(sign*rollSpeed<0 || sign*(rollTarget-rolled)<0) {
                wheel=rolled; rollSpeed=0;
            }
            if(sign*(wheel-rolled)<0)wheel=rolled;
            wheel+=delta/120.0;
            double ahead=sign*(wheel-rolled);
            if(ahead>1.5)wheel=rolled+1.5*sign;
            rollTarget=sign>0?Math.Ceiling(wheel-1e-5):Math.Floor(wheel+1e-5);
            if(sign*(rollTarget-rolled)<.12)rollTarget+=sign;
            until=t+.92; transient=Act.Roll; activity=t; sleeping=false;
        }
        void AdvanceRoll(double t) {
            double dt=Math.Max(0,Math.Min(.05,t-rollAt));rollAt=t;
            double remaining=rollTarget-rolled;
            double top=Math.Min(4.3,2.25+Math.Abs(remaining)*1.25);
            double desired=Math.Sign(remaining)*Math.Min(top,Math.Sqrt(30*Math.Abs(remaining)));
            rollSpeed+=Math.Max(-22*dt,Math.Min(22*dt,desired-rollSpeed));
            if(Math.Abs(remaining)<=Math.Abs(dt*rollSpeed)+.0001) {
                rolled=rollTarget; rollSpeed=0; until=Math.Min(until,t+.115);
            } else rolled+=dt*rollSpeed;
        }
        void Shake(double dx, double dy, double t) {
            if(buttons!=0 || t<shakeAfter) return;
            if(t-turnTime>.30) { turns=0; peakX=peakY=0; turnTime=t; }
            double length=Math.Sqrt(peakX*peakX+peakY*peakY);
            double step=Math.Sqrt(dx*dx+dy*dy);
            if(length>24 && step>1 && dx*peakX+dy*peakY<-.60*length*step) {
                turns++; peakX=peakY=0; turnTime=t;
                if(turns==3) React(Act.Purr,t,1.15);
                if(turns>=6) { React(Act.Fall,t,1.64); turns=0; shakeAfter=t+2; }
            }
            peakX+=dx; peakY+=dy;
        }
        public Pose Tick(Point p,double t,double dpi,bool loading) {
            double dt=Math.Max(.001,Math.Min(.08,t-frame)); frame=t;
            double dx=(p.X-last.X)/dpi,dy=(p.Y-last.Y)/dpi,d=Math.Sqrt(dx*dx+dy*dy);
            last=p;
            if(d>0) {
                if(sleeping) React(Act.Wake,t,.55);
                activity=moved=t;
                if(buttons!=0 && (Math.Abs(p.X-down.X)+Math.Abs(p.Y-down.Y))>4*dpi) dragging=true;
                Shake(dx,dy,t);
                double alpha=1-Math.Exp(-dt*19-d*.042);
                x+=(dx/d-x)*alpha; y+=(dy/d-y)*alpha;
            }
            speed+=(Math.Min(1400,d/dt)-speed)*(1-Math.Exp(-dt*14));
            bool moving=t-moved<.115;
            run+=((moving?Math.Max(0,Math.Min(1,(speed-390)/430)):0)-run)*(1-Math.Exp(-dt*16));
            if(moving)stride+=dt*(6+15*(1-Math.Exp(-speed/380)));
            else { x*=Math.Exp(-dt*8); y+=(1-y)*(1-Math.Exp(-dt*8)); }
            if(loading || busy) activity=t;
            busy=loading;
            if(transient==Act.Roll && t<until)AdvanceRoll(t);
            Act a;
            if(dragging) a=Act.Drag;
            else if(t<until) a=transient;
            else if(buttons!=0) a=buttons==1?Act.Left:buttons==2?Act.Right:Act.Both;
            else if(loading) a=Act.Load;
            else if(moving) a=speed>(previous==Act.Run?420:640)?Act.Run:Act.Walk;
            else if(t-activity>=Nap) a=Act.Sleep;
            else if(t-activity>=Math.Min(1.8,Nap*.45)) a=Act.Sit;
            else a=Act.Idle;
            sleeping=a==Act.Sleep;
            if(previous!=a) { previous=a; began=t; }
            double age=a==transient && t<until?t-start:t-began;
            var pose=new Pose(a,t,age,stride,x,y,rolled);
            pose.Horizontal=horizontal;pose.Lift=run;
            pose.Bubble=t-meowLast<1.12?Math.Min(t-meowAt,Math.Max(.8,t-meowLast))+.001:0;
            return pose;
        }
    }
}
