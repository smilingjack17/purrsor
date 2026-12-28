using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace Purrsor {
    // The head and seated silhouette come directly from the original cat artwork.
    // Local coordinates are centred on the cat. Floor y = 40, shoulders y = 5.
    sealed class Kitten : IDisposable {
        readonly Bitmap art, layer;
        readonly Graphics g;
        readonly SolidBrush fur, shade, pad, light, ink, iris;
        readonly bool ginger,white;
        readonly Font bubbleFont=new Font("Segoe UI",18,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly StringFormat centered=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
        readonly int n;
        readonly int[] left,right;
        readonly byte[] alpha;
        readonly float scale;
        const double Pi=Math.PI;
        static float F(double d) {return (float)d;}
        static double S(double x) {return Math.Sin(x);}
        static double C(double x) {return Math.Cos(x);}
        static double Clamp(double x) {return Math.Min(1,Math.Max(0,x));}
        static double Smooth(double x) { x=Clamp(x);return x*x*(3-2*x); }
        static SolidBrush Brush(int hex) {return new SolidBrush(Color.FromArgb(hex|unchecked((int)0xff000000)));}
        public Kitten(int size,Coat coat) {
            ginger=coat==Coat.Ginger;
            white=coat==Coat.White;
            n=size; scale=n/168f;
            left=new int[n];right=new int[n];alpha=new byte[n*n];
            layer=new Bitmap(n,n,PixelFormat.Format32bppPArgb);
            g=Graphics.FromImage(layer);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            fur=Brush(white?0xfffcf6:ginger?0xf29846:0x101013);
            shade=Brush(white?0xc4cad6:ginger?0xcd632c:0x09090c);
            pad=Brush(0xff899f);light=Brush(0xffc535);ink=Brush(0x191925);
            iris=Brush(white?0x75d7fa:ginger?0xfff3cf:0xe1fc69);
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("cat"))
            using(var src=new Bitmap(stream)) {
                art=new Bitmap(608,647,PixelFormat.Format32bppPArgb);
                using(Graphics h=Graphics.FromImage(art)) {
                    h.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    h.DrawImage(src,new Rectangle(0,0,608,647));
                    if(ginger||white) {
                        using(var mask=new ImageAttributes()) {
                            var m=white?new ColorMatrix(new float[][] {
                                new float[]{-.02f,-.1f,-.045f,0,0},new float[]{-.04f,-.05f,-.05f,0,0},new float[]{0,0,.02f,0,0},
                                new float[]{0,0,0,1,0},new float[]{1,.996f,.97f,0,1}}):new ColorMatrix(new float[][] {
                                new float[]{.1f,.05f,.03f,0,0},new float[]{0,.25f,0,0,0},new float[]{0,0,.35f,0,0},
                                new float[]{0,0,0,1,0},new float[]{.94f,.58f,.25f,0,1}});
                            mask.SetColorMatrix(m);
                            h.DrawImage(src,new Rectangle(0,0,608,647),0,0,1216,1294,GraphicsUnit.Pixel,mask);
                        }
                    }
                }
            }
        }
        public void Dispose() {
            art.Dispose();g.Dispose();layer.Dispose();bubbleFont.Dispose();centered.Dispose();
            foreach(var b in new[]{fur,shade,pad,light,ink,iris})b.Dispose();
        }
        void Oval(Brush b,double x,double y,double rx,double ry) {
            if(rx>.01 && ry>.01)g.FillEllipse(b,F(x-rx),F(y-ry),F(2*rx),F(2*ry));
        }
        void Line(Brush b,double w,double x,double y,double u,double v) {
            using(Pen p=new Pen(b,F(w))) {
                p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,F(x),F(y),F(u),F(v));
            }
        }
        void Bend(Brush b,double w,double x,double y,double u,double v,double j,double k,double a,double z) {
            using(Pen p=new Pen(b,F(w))) {
                p.StartCap=p.EndCap=LineCap.Round;g.DrawBezier(p,F(x),F(y),F(u),F(v),F(j),F(k),F(a),F(z));
            }
        }
        void Face(double x,double y,double rot,double look,double openness,double blink,double mouth,double size) {
            var save=g.Save(); g.TranslateTransform(F(x),F(y));g.RotateTransform(F(rot));
            g.ScaleTransform(F(size*(1-.09*Math.Abs(look))),F(size));
            // Cut at the neck and continue the cheek contour under the whiskers.
            g.DrawImage(art,new RectangleF(-30,-27,60,49),new RectangleF(173,93,246,201),GraphicsUnit.Pixel);
            Oval(fur,0,14,21.6,11);
            Oval(fur,0,4,26,16);
            if((white||ginger)&&openness>.4) {
                for(int ear=-1;ear<=1;ear+=2) {
                    using(var blush=new SolidBrush(white?Color.FromArgb(250,176,187):Color.FromArgb(236,116,86)))
                        g.FillPolygon(blush,new[]{new PointF(ear*21,-10),new PointF(ear*19,-21),new PointF(ear*13,-13)});
                }
            }
            if(ginger) {
                for(int k=-1;k<=1;k++)Line(shade,3,k*5,-14+Math.Abs(k),k*4,-9+Math.Abs(k)*2);
            }
            if(openness>.04) {
                for(int i=-1;i<=1;i+=2) {
                    double side=Clamp(1-Math.Max(0,look*i-.42)*1.55);
                    double ex=(i*11.65+look*9.6),ey=2.5;
                    double width=8.1*side*openness;
                    if(width<1.2)continue;
                    if(blink<.85) {
                        Oval(ink,ex,ey,width+1,(1-blink)*7.9+1);
                        Oval(iris,ex,ey,width,(1-blink)*7.25);
                        Oval(Brushes.Black,ex+look*width*.38,ey,width*.30,(1-blink)*5.05);
                        Oval(Brushes.White,ex+look*width*.38-width*.32,ey-2,1.1,1.1);
                    } else {
                        double arch=mouth>.1?-4:3;
                        Bend(ginger||white?ink:Brushes.White,2.2,ex-width*.7,ey,ex-width*.35,ey+arch,ex+width*.35,ey+arch,ex+width*.7,ey);
                    }
                    if(side>.35) for(int k=0;k<3;k++)Line(ginger||white?ink:Brushes.LightGray,1.2,
                        look*7+i*14,13+k*2,look*7+i*(20-k*.65),12+k*4);
                }
                if(white)Oval(pad,look*7,10,2.15,1.35);
                if(mouth>.02) {
                    Oval(ink,look*6,15,6,6.8*mouth);
                    Oval(pad,look*6,16,4.7,5.2*mouth);
                    Oval(Brushes.White,look*6-2,13,1.2,1.5*mouth);
                }
            }
            g.Restore(save);
        }
        void Tail(double x,double y,double side,double t,double lift,double curl) {
            double end=x+side*(37-12*lift+7*S(t*3.15)), high=y+2-lift*(53+6*C(t*3.2));
            Bend(fur,7,x,y,x+side*28,y+7,x+side*(33+curl+5*S(t*3.15-.85)),high+13,end,high);
            Oval(fur,end,high,3.8,4);
            if(ginger)Oval(shade,end,high,3.6,3.8);
        }
        void Paw(double root,double y,double x,double tip,bool back,bool show) {
            Brush b=back?shade:fur;
            Bend(b,11,root,y,root,y+8,x,tip-6,x,tip);
            Oval(b,x,tip,6.65,5.85);
            if(show) {
                Oval(pad,x,tip+1,3.1,2.15);
                for(int j=-1;j<=1;j++)Oval(pad,x+j*2.6,tip-2.1+Math.Abs(j)*.85,1,1.15);
            }
        }
        // Stance moves the foot backwards relative to the body. During swing the
        // paw lifts, the carpus folds and then the toes extend before contact.
        void Leg(double root,double y,int pair,int side,double phase,double dx,double dy,double step,double run,double air,bool drag,bool far) {
            double gait=phase/(2*Pi);
            gait-=Math.Floor(gait);
            double stance=.61-.22*run;
            double swing=Clamp((gait-stance)/(1-stance)),lift=S(Math.PI*swing);
            double sweep=gait<stance?1-2*gait/stance:2*Smooth(swing)-1;
            double reach=(10+7*run)*step;
            double foot=root+dx*(reach*sweep+pair*run*4)+side*(1-Math.Abs(dx))*sweep*step*2;
            double tip=35+pair*dy*4+(far?-3:0)+dy*sweep*step*4-lift*reach*.76-air*.63;
            if(drag && pair>0){foot+=dx*(15-sweep*7);tip=36-lift*2;}
            double bend=(pair<0?1:-1)*dx;
            double kneeX=root+(foot-root)*.45+bend*(3+lift*5);
            double kneeY=y+(tip-y)*.5;
            Brush color=far?shade:fur;
            Bend(color,11.6,root,y,root,y+5,kneeX,kneeY-3,kneeX,kneeY);
            Bend(color,9.3,kneeX,kneeY,kneeX-bend*4,kneeY+4,foot-dx*3,tip-3,foot,tip);
            Oval(color,foot+dx*1.4,tip,6.3+Math.Abs(dx),5.1+.8*lift);
            if(white&&!far)Bend(shade,1.6,foot-3,tip+3,foot,tip+5,foot+3,tip+5,foot+4,tip+2);
        }
        void Walk(Pose p) {
            double t=p.Time,a=p.Phase,run=p.Lift;
            bool drag=p.Action==Act.Drag,idle=p.Action==Act.Idle;
            double step=idle?1-Smooth(p.Age/.16):1;
            double dx=p.X,dy=p.Y,side=Math.Abs(dx),away=Smooth((-dy-.15)/.62);
            // Two contact beats per walking cycle, a gathered and an extended phase at a gallop.
            double air=run*step*8*Smooth((C(a-.45)+.15)/1.15);
            double bob=step*(1.6-1.5*C(2*a))*(1-run)+air;
            double hip=-dx*(16+run*(4+4*C(a))),chest=-hip;
            double hy=10-dy*5-bob+2*S(a-.8)*step,cy=8+dy*4-bob+2*S(a+1.5)*step;
            double breathe=S(t*3.2)*(1.2-step*.7);
            double tilt=dx*(5+run*6+3*S(a-.25)*step)+1.6*S(t*2.4);
            double headY=cy-23+(drag?12:0)+breathe-4*away;
            double headX=chest+dx*(7+run*3)+S(a)*step*(1-side)*1.6;
            double blink=Smooth((S(1.73*t)-.98)/.02);
            double tailSide=dx>.14?-1:1;
            if(away>.7)Face(headX,headY,tilt,dx,0,0,0,.94);
            if(away<=.7)Tail(hip,hy+3,tailSide,t+.12*S(a-.6),.94-run*.38+step*.07*S(a-.7),-5*run);
            for(int pass=0;pass<2;pass++) {
                if(pass==1) {
                    Line(fur,34,hip,hy,chest,cy);
                    Oval(fur,hip,hy,19+run*C(a),19+1.6*S(t*3));
                    Oval(fur,chest,cy,17,18+breathe);
                    if(ginger)for(int i=-1;i<2;i++)Line(shade,3,hip+i*5,hy-16,hip+i*4,hy-10);
                    if(white)Bend(shade,1.65,hip-8,hy+13,hip,hy+20,chest,cy+18,chest+5,cy+14);
                }
                for(int pair=-1;pair<=1;pair+=2) {
                    // Use the near pair last for the front/back views as well.
                    int legSide=pass==0?-1:1;
                    if(Math.Abs(dy)>.7)legSide=pair;
                    int limb=Math.Abs(dy)>.7?(dy>0?1:-1)*(pass==0?-1:1):pair;
                    double baseX=(limb<0?hip:chest)+legSide*(10-side*5);
                    double walk=(legSide<0?Pi:0)+(limb<0?Pi*.79:0);
                    double gallop=(legSide<0?.73:0)+(limb<0?Pi:0);
                    double phase=a+walk+(gallop-walk)*run;
                    Leg(baseX,limb<0?hy:cy,limb,legSide,phase,dx,dy,step,run,air,drag,pass==0);
                }
            }
            if(away>.7)Tail(hip,hy+6,tailSide,t,.86,.8);
            else Face(headX,headY,tilt,dx,1-away,blink,0,1);
        }
        void Seated(Pose p) {
            double t=p.Time,u=p.Age;
            bool wake=p.Action==Act.Wake,meow=p.Action==Act.Meow,load=p.Action==Act.Load;
            bool paw=p.Action==Act.Left||p.Action==Act.Right||p.Action==Act.Both;
            bool both=p.Action==Act.Both;
            double raise=paw?Smooth(u/.095)*(1-.72*Smooth((u-.18)/.15)):0;
            double launch=both?S(Clamp((u-.035)/.30)*Pi):0;
            double rock=p.Action==Act.Left?-1:p.Action==Act.Right?1:0;
            double sing=meow?Smooth(u*12)*(1-Smooth((u-.42)*3.8)):0;
            double bob=S(t*3)*1.2-4*sing+3*S(Clamp(u/.32)*2*Pi)*(paw?1:0);
            double stretch=wake?S(Clamp(u/.55)*Pi):0;
            var body=g.Save();g.TranslateTransform(F(rock*raise*3),F(-launch*10));
            Tail(16,32,1,t,.08+.07*S(t*3)+raise*.48+stretch*.48,4);
            if(!paw&&!wake) {
                g.DrawImage(art,new RectangleF(-24,-16,48,58),new RectangleF(156,293,276,333),GraphicsUnit.Pixel);
                if(white) {
                    for(int i=-1;i<=1;i+=2)Bend(shade,1.45,12*i,16,10*i,22,14*i,32,11*i,38);
                    Line(shade,1.6,0,20,0,39);
                }
            } else {
                Oval(fur,0,13,21,20);Oval(fur,0,3,16,18);
                for(int foot=-1;foot<=1;foot+=2) {
                    Oval(shade,foot*10,34,8,6);Oval(fur,foot*10,32,7.5,7);
                }
                for(int i=-1;i<=1;i+=2) {
                    bool up=both||i==rock;
                    if(up) {
                        double x=i*(12+28*raise),y=32-(both?54:46)*raise;
                        Paw(i*13,8,x,y,false,true);
                        if(u>.075&&u<.2) {
                            double spread=Smooth((u-.075)/.125)*9;
                            for(int j=-1;j<=1;j++)Line(light,2,x+i*(10+spread),y+j*5,x+i*(15+spread),y+j*9);
                        }
                    } else Paw(i*8,12,i*(8+17*stretch),35,false,false);
                }
            }
            double blink=wake?1-Smooth((u-.09)/.34):meow?Smooth(sing*1.3):Smooth((S(t*1.6)-.978)/.022);
            double open=meow?sing:stretch;
            Face(rock*raise*2,-16+bob+stretch*17,meow?-9:load?10*S(t*4):S(t*1.9)*3+rock*raise*9,
                 load?.45*S(t*4):rock*raise*.32,1,blink,open,1);
            g.Restore(body);
            if(load)for(int j=0;j<4;j++)Oval(light,16*C(t*6+j*.85),-51+5*S(t*6+j*.85),1+j*.52,1+j*.52);
        }
        // Project a tucked cat turning around its shoulder axis. The head passes
        // behind the spine on the far half. Feet and tail have their own depth.
        void Tumble(Pose p) {
            double a=p.Roll*2*Pi;
            double c=C(a),s=S(a);
            double turn=Math.Abs(s),hop=5*(1-c*c);
            var m=g.Save();
            g.TranslateTransform(0,F(4-hop));
            if(p.Horizontal){g.RotateTransform(F(a*180/Pi));c=1;s=0;turn=0;}
            double headY=-15*c-20*s,headDepth=c-.39*s;
            double hipY=9*c+8*s;
            double tailY=hipY+21*C(a-.44),tipY=hipY+18*C(a-1.15);
            bool back=headDepth<0;
            if(!back)Bend(shade,8,9,hipY,31,hipY,38,tailY,26,tipY);
            if(back)Face(0,headY,0,0,0,0,0,.8);
            Oval(shade,0,7,29,27);
            Oval(fur,0,4,28.5,27+2*turn);
            if(ginger)for(int j=-1;j<=1;j++)Line(shade,3.5,j*6,hipY-13,j*5,hipY-5);
            if(!back) {
                var head=g.Save();
                g.TranslateTransform(0,F(headY));
                g.ScaleTransform(1,F(.72+.28*Math.Abs(c)));
                Face(0,0,0,0,Smooth((headDepth+.08)*2),turn>.53?1:0,0,.91+.065*c);
                g.Restore(head);
            }
            for(int i=-1;i<=1;i+=2) {
                double footY=24*c-9*s+3,depth=.6*c+.96*s;
                if(depth>-.45) {
                    double radius=5+1.9*depth;
                    Oval(shade,i*15,footY,radius+1,radius+1);
                    Oval(fur,i*15,footY,radius,radius);
                    Oval(pad,i*15,footY+1,radius*.5,radius*.43);
                }
                if(s>.12 && !back) {
                    Oval(shade,i*11,25*c+16*s,7.3,7);
                    Oval(fur,i*11,25*c+16*s,6.5,6);
                    Oval(pad,i*11,25*c+16*s,3,2.7);
                }
            }
            if(back) {
                double end=-14+6*S(a);
                Bend(shade,10,15,hipY,28,hipY+18,16,tailY+13,end,tipY+6);
                Bend(fur,6.8,15,hipY,28,hipY+18,16,tailY+13,end,tipY+6);
            }
            g.Restore(m);
        }
        void Sleep(Pose p) {
            double t=p.Time,lie=Smooth(p.Age/.45),breath=S(t*2.55);
            var m=g.Save();
            g.TranslateTransform(0,F(19*lie));
            Oval(fur,7*lie,0,21+12*lie,31-12*lie+breath*1.2);
            Bend(shade,9,25+7*lie,-4,50,13,10,16,-17+S(t*1.9)*3,12);
            Oval(fur,-4,16,10,5);
            Face(-15*lie,-15+12*lie+breath,-13*lie,0,1,lie,0,1-.16*lie);
            g.Restore(m);
            if(lie<1)return;
            for(int i=0;i<2;i++) {
                double v=(t*.63+i*.5)%1,x=9+v*23,y=-7-v*27,size=4+v*2;
                for(int pass=0;pass<2;pass++) {
                    Brush b=pass==0?Brushes.White:ink;
                    double w=pass==0?5:2.6;
                    Line(b,w,x-size,y-size,x+size,y-size);Line(b,w,x+size,y-size,x-size,y+size);
                    Line(b,w,x-size,y+size,x+size,y+size);
                }
            }
        }
        void Bubble(double age) {
            // Render independently from sound playback, including while dragging.
            double pop=(.72+.28*Smooth(age/.075)+.055*S(age*22)*Math.Exp(-age*5))*(1-Smooth((age-.95)/.17));
            if(pop<.05)return;
            var m=g.Save();
            g.TranslateTransform(0,-63);
            g.ScaleTransform(F(pop),F(pop));
            g.RotateTransform(-4);
            Oval(Brushes.White,0,0,44,17);
            Oval(ink,0,0,42.8,16);
            Oval(Brushes.White,0,0,40.2,13.7);
            g.FillPolygon(ink,new[]{new PointF(-17,13),new PointF(-5,22),new PointF(-6,13)});
            g.FillPolygon(Brushes.White,new[]{new PointF(-15,11),new PointF(-7,18),new PointF(-8,10)});
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawString("MEOW!",bubbleFont,ink,new RectangleF(-40,-16,80,30),centered);
            g.Restore(m);
        }
        void Special(Pose p) {
            double u=p.Age;
            bool fall=p.Action==Act.Fall;
            double spin=Smooth(u/(fall?.53:1.10));
            double angle=spin*2*Pi;
            if(!fall || u<.55) {
                var m=g.Save();
                double hop=fall?13*S(Math.PI*spin):0;
                g.TranslateTransform(F((fall?5:1.35)*S(49*u)),F(-hop));
                g.RotateTransform(F((fall?14:4)*S(2*angle)));
                var step=new Pose(Act.Walk,p.Time,u,angle*2.5,S(angle),C(angle),0);
                step.Lift=fall?.65:0;
                Walk(step);g.Restore(m);
                if(fall)return;
                for(int i=-1;i<=1;i+=2) {
                    double x=i*39,y=-28+5*S(u*6+i);
                    double pulse=Smooth(u*6)*(1-Smooth((u-.85)/.28));
                    Line(pad,6.5*pulse+.1,x-4*pulse,y,x,y+5*pulse);
                    Line(pad,6.5*pulse+.1,x+4*pulse,y,x,y+5*pulse);
                    if(pulse>.5)for(int j=0;j<2;j++) {
                        double xx=(43+5*j+S(52*u))*i;
                        Bend(white?ink:shade,1.8,xx,0,xx+4*i,6,xx+4*i,11,xx,17);
                    }
                }
                return;
            }
            double down=Smooth((u-.55)/.23)*(1-Smooth((u-1.31)/.32));
            double thump=8*S(Clamp((u-.72)/.25)*Pi);
            double hx=-26*down,hy=-16+34*down+thump;
            Tail(15,29,1,p.Time,.15+.28*S(u*13)*down,2);
            Oval(fur,7*down,11+10*down,18+15*down,24-7*down);
            for(int i=-1;i<=1;i+=2) {
                double reach=11+i*8;
                Paw(i*9,14,9*i+(reach-9*i)*down,35-down*(35-i*8+6*S(u*16+i)),false,down>.6);
                Oval(shade,i*10+13*down,35,7,5);
            }
            Face(hx,hy,-74*down,0,1,down,0,1);
            if(down>.1)for(int j=0;j<3;j++) {
                double orbit=p.Time*7+j*2*Pi/3,x=hx+22*C(orbit),y=hy-37+5*S(orbit);
                Line(light,2.8,x-3,y,x+3,y);Line(light,2.8,x,y-4,x,y+4);
            }
        }
        // White fur uses a charcoal rim, black and ginger use a light rim.
        unsafe void Outline() {
            var bits=layer.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadWrite,PixelFormat.Format32bppPArgb);
            try {
                uint* px=(uint*)bits.Scan0;
                int r=Math.Max(1,(int)Math.Round(scale*(white?2.65:2.15))),d=Math.Max(1,(int)Math.Round(r*.707));
                // Restrict the neighbourhood pass to nonempty spans plus the rim.
                for(int y=0;y<n;y++) {
                    int lo=n,hi=-1;
                    for(int x=0,i=y*n;x<n;x++,i++) {
                        byte a=(byte)(px[i]>>24);
                        alpha[i]=a;
                        if(a!=0) { if(lo==n)lo=x;hi=x; }
                    }
                    left[y]=lo;right[y]=hi;
                }
                int v=n*r,w=n*d;
                for(int y=r;y<n-r;y++) {
                    int lo=left[y],hi=right[y];
                    for(int j=y-r;j<=y+r;j++){lo=Math.Min(lo,left[j]);hi=Math.Max(hi,right[j]);}
                    int end=y*n+Math.Min(n-r-1,hi+r);
                    for(int i=y*n+Math.Max(r,lo-r);i<=end;i++) {
                    if(alpha[i]==255)continue;
                    int a=Math.Max((int)alpha[i-r],alpha[i+r]);
                    a=Math.Max(a,alpha[i-v]);a=Math.Max(a,alpha[i+v]);
                    a=Math.Max(a,alpha[i-w-d]);a=Math.Max(a,alpha[i-w+d]);
                    a=Math.Max(a,alpha[i+w-d]);a=Math.Max(a,alpha[i+w+d]);
                    if(a==0)continue;
                    uint add=(uint)((255-alpha[i])*a/(white?262:294));
                    if(white)px[i]+=(add<<24)|((add*47/255)<<16)|((add*52/255)<<8)|(add*72/255);
                    else px[i]+=add*0x01010101u;
                    }
                }
            } finally {layer.UnlockBits(bits);}
        }
        public Bitmap Render(Pose p) {
            g.ResetTransform();g.Clear(Color.Transparent);
            g.TranslateTransform(n/2f,n/2f);g.ScaleTransform(scale,scale);
            switch(p.Action) {
                case Act.Roll:Tumble(p);break;
                case Act.Sleep:Sleep(p);break;
                case Act.Purr:case Act.Fall:Special(p);break;
                case Act.Idle:case Act.Walk:case Act.Run:case Act.Drag:Walk(p);break;
                default:Seated(p);break;
            }
            Outline();
            var state=g.Save();
            g.CompositingMode=CompositingMode.SourceOver;
            // Add contact shading only under the feet.
            using(var b=new SolidBrush(Color.FromArgb(22,33,22,44))) {
                for(int i=0;i<3;i++)Oval(b,0,42,34-i*6,5-i);
            }
            g.Restore(state);
            if(p.Bubble>0)Bubble(p.Bubble);
            return layer;
        }
    }
}
