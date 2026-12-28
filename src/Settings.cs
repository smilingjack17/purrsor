using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Purrsor {
    sealed class Settings : Form {
        readonly Options opt;
        readonly Action apply,pause,meow;
        readonly Func<bool> paused;
        readonly float zoom;
        readonly Kitten[] cats={new Kitten(276,Coat.Black),new Kitten(276,Coat.Ginger),new Kitten(276,Coat.White)};
        readonly ContextMenuStrip languages=new ContextMenuStrip();
        readonly bool keys;
        Pose pose;
        int hover=-1,focus=-1;
        readonly Font normal=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel),
            bold=new Font("Segoe UI Semibold",14,FontStyle.Regular,GraphicsUnit.Pixel),
            title=new Font("Segoe UI",25,FontStyle.Bold,GraphicsUnit.Pixel),
            small=new Font("Segoe UI Semibold",12,FontStyle.Regular,GraphicsUnit.Pixel);
        static readonly Color ink=Color.FromArgb(29,30,34),muted=Color.FromArgb(89,91,98),
            grey=Color.FromArgb(235,236,232),lime=Color.FromArgb(221,249,123);
        public Settings(Options o,Icon icon,Action update,Action toggle,Action play,Func<bool> stopped,bool hotkey) {
            opt=o;apply=update;pause=toggle;meow=play;paused=stopped;keys=hotkey;
            using(var g=CreateGraphics())zoom=Math.Min(g.DpiX/96f,(Screen.FromPoint(Cursor.Position).WorkingArea.Height-54)/652f);
            foreach(var item in Language.All) {
                var lang=item;
                var entry=new ToolStripMenuItem(lang.Name);
                entry.Click+=(s,e)=>{opt.Lang=lang;apply();Invalidate();};
                languages.Items.Add(entry);
            }
            DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
            Text="purrsor";Icon=icon;BackColor=Color.FromArgb(251,251,248);
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size((int)(460*zoom),(int)(652*zoom));
            KeyPreview=true;

        }
        protected override void Dispose(bool disposing) {
            if(disposing){foreach(var cat in cats)cat.Dispose();languages.Dispose();normal.Dispose();bold.Dispose();title.Dispose();small.Dispose();}
            base.Dispose(disposing);
        }
        public void RefreshCat(Pose p) {
            pose=p;
            Invalidate(new Rectangle(0,0,Width,(int)(190*zoom)));
        }
        static void Box(Graphics g,Color c,int x,int y,int w,int h,int r) {
            using(var p=new GraphicsPath())
            using(var b=new SolidBrush(c)) {
                int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
                p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);
                p.CloseFigure();g.FillPath(b,p);
            }
        }
        static void Label(Graphics g,string s,Font f,Color c,int x,int y,int w,int h,bool center=false) {
            using(var b=new SolidBrush(c))using(var fmt=new StringFormat()) {
                fmt.Alignment=center?StringAlignment.Center:StringAlignment.Near;
                fmt.LineAlignment=StringAlignment.Center;fmt.FormatFlags=StringFormatFlags.NoWrap;
                g.DrawString(s,f,b,new RectangleF(x,y,w,h),fmt);
            }
        }
        const int Lang=12, Dot=13, Audio=14, Pause=15, Demo=16;
        static Rectangle Hit(int i) {
            if(i==Demo)return new Rectangle(33,119,165,38);
            if(i==Pause)return new Rectangle(22,574,416,46);
            if(i==Dot||i==Audio)return new Rectangle(22,i==Dot?457:512,416,46);
            if(i==Lang)return new Rectangle(157,196,281,38);
            return new Rectangle(159+(i%3)*92,245+(i/3)*50,92,38);
        }
        void Row(Graphics g,int row,string name,int selected,params string[] values) {
            int y=Hit(row*3).Y;
            Label(g,name,bold,ink,22,y,135,38);
            Box(g,grey,157,y,281,38,12);
            for(int j=0;j<3;j++){
                int i=3*row+j,x=Hit(i).X;
                if(j==selected||hover==i)Box(g,j==selected?ink:Color.White,x,y+3,92,32,10);
                Label(g,values[j],bold,j==selected?Color.White:muted,x,y+2,92,32,true);
            }
        }
        void Switch(Graphics g,bool on,string name,string note,int index) {
            int y=Hit(index).Y;
            Label(g,name,bold,ink,22,y,355,23);
            Label(g,note,normal,muted,22,y+21,357,22);
            Box(g,on?ink:Color.FromArgb(183,185,182),390,y+8,48,27,13);
            Box(g,on?lime:Color.White,394+(on?21:0),y+12,19,19,9);
            if(hover==index)g.DrawLine(Pens.Silver,22,y+46,438,y+46);
        }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Language l=opt.Lang;
            Box(g,lime,16,14,428,166,19);
            using(var dots=new SolidBrush(Color.FromArgb(48,58,78,21)))
                for(int y=30;y<172;y+=14)for(int x=217;x<438;x+=14)g.FillEllipse(dots,x,y,2,2);
            Label(g,"purrsor",title,ink,33,30,180,38);
            Label(g,paused()?l.Paused:l.Status[(int)pose.Action],bold,ink,35,71,180,23);
            Box(g,hover==Demo?Color.White:Color.FromArgb(243,255,204),33,119,165,38,18);
            Label(g,l.Test,bold,ink,33,118,165,38,true);
            var show=paused()?new Pose(Act.Sleep,1,1,0,0,0,0):pose;
            g.DrawImage(cats[(int)opt.Coat].Render(show),220,8,212,212);
            Label(g,l.LanguageTitle,bold,ink,22,196,135,38);
            Box(g,hover==Lang?Color.FromArgb(226,228,221):grey,157,196,281,38,12);
            Label(g,l.Name,bold,ink,171,195,230,38);
            using(var pen=new Pen(ink,1.8f))g.DrawLines(pen,new[]{new Point(410,212),new Point(415,217),new Point(420,212)});
            Row(g,0,l.CoatTitle,(int)opt.Coat,l.Coats);
            Row(g,1,l.SizeTitle,opt.Size,l.Sizes);
            Row(g,2,l.NapTitle,opt.Nap,"5 "+l.Unit,"12 "+l.Unit,"30 "+l.Unit);
            Row(g,3,l.FpsTitle,opt.Fps,"30 FPS","60 FPS","120 FPS");
            Switch(g,opt.Dot,l.Dot,l.DotInfo,Dot);
            Switch(g,opt.Audio,l.Sound,l.SoundInfo,Audio);
            Box(g,hover==Pause?Color.FromArgb(62,65,69):ink,22,574,416,46,14);
            Label(g,paused()?l.Resume:l.Pause,bold,Color.White,22,573,416,46,true);
            if(keys)Label(g,"Ctrl + Alt + M",small,Color.FromArgb(187,190,187),326,574,100,46,true);
            Label(g,l.Footer,small,muted,10,622,440,27,true);
            if(focus>=0) {
                var r=Hit(focus);r.Inflate(1,1);
                using(var pen=new Pen(Color.FromArgb(74,98,196),1.5f))g.DrawRectangle(pen,r);
            }
        }
        int Target(MouseEventArgs e) {
            for(int i=0;i<=Demo;i++)if(Hit(i).Contains((int)(e.X/zoom),(int)(e.Y/zoom)))return i;
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            int i=Target(e);
            if(i!=hover){hover=i;Cursor=i>=0?Cursors.Hand:Cursors.Default;Invalidate();}
        }
        protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
        protected override void OnMouseClick(MouseEventArgs e) {
            if(e.Button==MouseButtons.Left){focus=-1;Choose(Target(e));}
        }
        static readonly int[] order={Demo,Lang,0,1,2,3,4,5,6,7,8,9,10,11,Dot,Audio,Pause};
        protected override bool ProcessCmdKey(ref Message m,Keys k) {
            if(k==Keys.Escape){Close();return true;}
            if(k==Keys.Tab || k==(Keys.Tab|Keys.Shift) || k==Keys.Right || k==Keys.Left || k==Keys.Up || k==Keys.Down) {
                int move=k==Keys.Left||k==Keys.Up||(k&Keys.Shift)!=0?-1:1;
                int pos=focus<0?(move>0?-1:0):Array.IndexOf(order,focus);
                focus=order[(pos+move+order.Length)%order.Length];Invalidate();return true;
            }
            if(focus>=0 && (k==Keys.Space||k==Keys.Enter)){Choose(focus);return true;}
            return base.ProcessCmdKey(ref m,k);
        }
        void Choose(int i) {
            if(i<0)return;
            if(i==Pause)pause();
            else if(i==Demo)meow();
            else if(i==Lang) {
                for(int k=0;k<Language.All.Length;k++)((ToolStripMenuItem)languages.Items[k]).Checked=opt.Lang==Language.All[k];
                languages.Show(this,new Point((int)(157*zoom),(int)(234*zoom)));
            } else {
                if(i==Dot)opt.Dot=!opt.Dot;
                else if(i==Audio)opt.Audio=!opt.Audio;
                else if(i<3)opt.Coat=(Coat)i;
                else if(i<6)opt.Size=i-3;
                else if(i<9)opt.Nap=i-6;
                else opt.Fps=i-9;
                apply();
            }
            Invalidate();
        }
    }
}
