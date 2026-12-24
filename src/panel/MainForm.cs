using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace SteamVrLock {
    internal sealed class MainForm : Form {
        public const string AppTitle = "SteamVR 3DoF Lock";
        static readonly Color Bg=Color.FromArgb(15,21,30), Surface=Color.FromArgb(26,35,48),
            Ink=Color.FromArgb(237,242,250), Muted=Color.FromArgb(176,193,213),
            Teal=Color.FromArgb(92,235,195), Orange=Color.FromArgb(255,195,104),
            ButtonFill=Color.FromArgb(47,64,83);
        readonly string root = AppDomain.CurrentDomain.BaseDirectory;
        readonly string driver;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Timer timer = new Timer { Interval=100 };
        readonly Label[,] values = new Label[2,3];
        Label headline, details, hint, registration, keys;
        Button enable, release, recenter, install, remove;
        string tool;
        Link link;
        Sample sample;
        long lastCheck=-3000, testStart;
        bool busy, testing, steamRunning, faulted;
        int n, lastCount;
        double[] baseRaw, baseOut;
        double peakRaw, peakOut;

        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hwnd,int id);

        public MainForm(bool preview) {
            driver=Path.Combine(root,"ds3lock");
            if (!preview && (!File.Exists(Path.Combine(driver,@"bin\win64\driver_ds3lock.dll")) ||
                    !File.Exists(Path.Combine(driver,"driver.vrdrivermanifest"))))
                throw new FileNotFoundException("Extract the entire Windows ZIP, including the ds3lock folder.");
            Text=AppTitle+"  1.1.0";
            Font=new Font("Segoe UI",10f);
            BackColor=Bg;
            ForeColor=Ink;
            AutoScaleMode=AutoScaleMode.None;
            AutoScroll=true;
            MaximizeBox=false;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(680,584);
            BuildLayout();
            if (preview) return;
            if(Screen.PrimaryScreen.WorkingArea.Height < Height)
                Height=Math.Max(350,Screen.PrimaryScreen.WorkingArea.Height-20);
            link=new Link();
            timer.Tick+=delegate { RefreshLink(); };
            Shown+=delegate {
                bool f9=RegisterHotKey(Handle,1,0x4003,0x78);
                bool f10=RegisterHotKey(Handle,2,0x4003,0x79);
                bool f11=RegisterHotKey(Handle,3,0x4003,0x7A);
                if (!f9 || !f10 || !f11)
                    keys.Text="Unavailable shortcuts  "+(!f9?"F9  ":"")+(!f10?"F10  ":"")+(!f11?"F11":"")+
                        "  ·  Use the buttons instead.";
                RefreshLink();
                if (!faulted) timer.Start();
            };
            FormClosing+=delegate { timer.Stop(); if(link!=null)link.Release(); };
            FormClosed+=delegate {
                for (int i=1;i<=3;i++) UnregisterHotKey(Handle,i);
                if (link!=null) {link.Dispose(); link=null;}
                timer.Dispose();
            };
        }

        Label AddText(string text,int x,int y,int w,int h,float size,Color ink,bool bold=false,
                      bool card=false,bool right=false,string face="Segoe UI") {
            var label=new Label { Text=text, Location=new Point(x,y), Size=new Size(w,h),
                BackColor=card?Surface:Bg, ForeColor=ink, UseMnemonic=false,
                TextAlign=right?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft,
                Font=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel) };
            Controls.Add(label); label.BringToFront(); return label;
        }
        protected override void OnPaintBackground(PaintEventArgs e) {
            base.OnPaintBackground(e);
            var g=e.Graphics;
            g.TranslateTransform(AutoScrollPosition.X,AutoScrollPosition.Y);
            using (var fill=new SolidBrush(Surface)) {
                g.FillRectangle(fill,24,76,632,148);
                g.FillRectangle(fill,24,270,632,125);
            }
            using (var line=new Pen(ButtonFill)) {
                g.DrawLine(line,40,310,640,310);
                g.DrawLine(line,24,454,656,454);
            }
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var pen=new Pen(Teal,2)) {
                g.DrawEllipse(pen,29,25,26,26);
                g.DrawLine(pen,42,19,42,30);
                g.DrawLine(pen,42,46,42,57);
                g.DrawLine(pen,23,38,34,38);
                g.DrawLine(pen,50,38,61,38);
            }
            using(var dot=new SolidBrush(Teal)) g.FillEllipse(dot,39,35,6,6);
        }

        sealed class PanelButton : Button {
            bool hover;
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover=true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover=false; Invalidate(); }
            protected override void OnPaint(PaintEventArgs e) {
                Color fill=!Enabled?Color.FromArgb(34,45,61):
                    hover?ControlPaint.Light(BackColor,.18f):BackColor;
                e.Graphics.Clear(fill);
                TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,
                    Enabled?ForeColor:Color.FromArgb(143,161,182),
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-4,-4),ForeColor,fill);
            }
        }
        Button AddButton(string title,int x,int y,int width,Action run,bool primary=false) {
            var b=new PanelButton { Text=title, Location=new Point(x,y), Size=new Size(width,40),
                BackColor=primary?Teal:ButtonFill, ForeColor=primary?Bg:Ink, FlatStyle=FlatStyle.Flat,
                UseVisualStyleBackColor=false, Cursor=Cursors.Hand,
                Font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel) };
            b.FlatAppearance.BorderSize=0;
            b.Click+=delegate { RunUserAction(run); };
            Controls.Add(b); b.BringToFront(); return b;
        }

        readonly ContextMenuStrip diagnostics=new ContextMenuStrip { ShowImageMargin=false };
        ToolStripMenuItem test, probe;
        ToolStripMenuItem AddDiagnostic(string title,string explanation,Action run) {
            var item=new ToolStripMenuItem(title) {
                ToolTipText=explanation, AccessibleDescription=explanation,
                Padding=new Padding(8,6,8,6) };
            item.Click+=delegate { RunUserAction(run); };
            diagnostics.Items.Add(item);
            return item;
        }
        protected override void Dispose(bool disposing) {
            if(disposing && diagnostics!=null) diagnostics.Dispose();
            base.Dispose(disposing);
        }
        void BuildLayout() {
            AddText(AppTitle,73,17,313,42,24,Ink,true);
            AddText("v1.1.0",391,21,117,34,14,Muted,false,false,true);
            var advanced=new PanelButton { Text="\u2699  Advanced", AccessibleName="Advanced diagnostics",
                BackColor=Surface,ForeColor=Ink,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
                Location=new Point(526,19),Size=new Size(130,38),
                Font=new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel) };
            advanced.FlatAppearance.BorderSize=0;
            Controls.Add(advanced);
            diagnostics.ShowItemToolTips=true;
            test=AddDiagnostic("Check lock  ·  8 s","Compare headset input and driver output while 3DoF is active.",StartTest);
            probe=AddDiagnostic("Read OpenVR pose","Read position and rotation from SteamVR in a separate window.",StartProbe);
            diagnostics.Items.Add(new ToolStripSeparator());
            AddDiagnostic("Copy diagnostics","Copy status and XYZ readings to the clipboard. Nothing is sent.",CopyDiagnostics);
            advanced.Click+=delegate {
                diagnostics.Show(advanced,new Point(advanced.Width,advanced.Height+4),ToolStripDropDownDirection.BelowLeft);
            };
            headline=AddText("Waiting for SteamVR",40,85,599,38,26,Orange,true,true);
            details=AddText("Checking the driver connection…",40,124,599,26,14,Muted,false,true);
            enable=AddButton("Enable 3DoF",40,166,192,EnableLock,true);
            recenter=AddButton("Recenter XYZ",244,166,192,Recenter);
            release=AddButton("Restore 6DoF",448,166,192,delegate { Unlock("Full tracking requested."); });
            keys=AddText("Ctrl + Alt   /   F9   Toggle                  F10   Recenter                  F11   Restore 6DoF",33,225,620,43,14,Muted);
            AddText("POSITION   /   cm",40,273,158,36,13,Muted,true,true);
            AddText("Headset input",40,315,159,34,15,Ink,false,true);
            AddText("Driver output",40,352,159,34,15,Teal,true,true);
            for (int j=0;j<3;j++){
                int x=202+147*j;
                AddText(new[]{"X","Y","Z"}[j],x,273,132,36,14,Muted,true,true,true);
                for (int i=0;i<2;i++)
                    values[i,j]=AddText("—",x,315+37*i,132,34,19,i==0?Ink:Teal,true,true,true,"Consolas");
            }
            hint=AddText("Stay seated. Test with the rig stopped. Close the panel to release the lock.",24,399,632,51,14,Muted);
            registration=AddText("Checking driver registration…",24,458,632,36,14,Ink);
            install=AddButton("Install driver",24,499,310,delegate { RegisterDriver(true); });
            remove=AddButton("Remove driver",346,499,310,delegate { RegisterDriver(false); });
            AddText("Experimental OpenVR driver   /   Built with AI vibe coding",24,546,632,30,13,Muted);
            enable.Enabled=recenter.Enabled=release.Enabled=test.Enabled=probe.Enabled=false;
            install.Enabled=remove.Enabled=false;
        }

        internal void SaveExample(string output) {
            sample=new Sample { Count=18942, Online=1, Valid=1, Active=1 };
            sample.Raw[0]=.083; sample.Raw[1]=1.264; sample.Raw[2]=-.122;
            sample.Out[0]=.021; sample.Out[1]=1.219; sample.Out[2]=-.067;
            DrawCoordinates(true);
            headline.Text="3DoF active"; headline.ForeColor=Teal;
            details.Text="Example readings   ·   Position locked   ·   Rotation live";
            registration.Text="Driver registered   ·   SteamVR running";
            recenter.Enabled=release.Enabled=test.Enabled=probe.Enabled=true;
            Show(); PerformLayout(); Update();
            if (diagnostics.Items.Count!=4 || Controls.OfType<Button>().Count()!=6)
                throw new InvalidOperationException("Unexpected panel controls.");
            using (var image=new Bitmap(Width,Height)) {
                DrawToBitmap(image,new Rectangle(Point.Empty,Size));
                CheckExampleText(image,headline);
                CheckExampleText(image,values[1,0]);
                image.Save(output,ImageFormat.Png);
            }
        }

        void CheckExampleText(Bitmap image,Label label) {
            // Both labels contain bright teal text in the offline example.
            Point topLeft=label.PointToScreen(Point.Empty);
            topLeft.Offset(-Left,-Top);
            Rectangle bounds=Rectangle.Intersect(new Rectangle(topLeft,label.ClientSize),
                new Rectangle(Point.Empty,image.Size));
            for (int y=bounds.Top;y<bounds.Bottom;y++)
                for (int x=bounds.Left;x<bounds.Right;x++) {
                    Color pixel=image.GetPixel(x,y);
                    if (pixel.G>150 && pixel.G-pixel.R>45) return;
                }
            throw new InvalidOperationException("Missing preview text: "+label.Text);
        }

        void RunUserAction(Action run) {
            if (busy || link==null) return;
            try { run(); }
            catch(Exception ex) {
                Hint("Action failed. See the error message.",Orange);
                MessageBox.Show(this,ex.Message,AppTitle,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
        protected override void WndProc(ref Message m) {
            if (m.Msg==0x0312 && link!=null && !busy) {
                switch (m.WParam.ToInt32()) {
                    case 1: RunUserAction(delegate { if(link.Requested) Unlock("Full tracking requested."); else EnableLock(); }); break;
                    case 2: RunUserAction(Recenter); break;
                    case 3: RunUserAction(delegate { Unlock("Full tracking requested by shortcut."); }); break;
                }
            }
            base.WndProc(ref m);
        }
        void Hint(string text,Color color) { hint.Text=text; hint.ForeColor=color; }
        bool Ready() { return !faulted && sample!=null && sample.Ready(Environment.TickCount); }
        void EnableLock() {
            if(!Ready() || link.Requested) return;
            link.Enable();
            Hint("Keep the panel open. Your next valid headset position becomes the anchor.",Muted);
        }
        void Unlock(string reason) { link.Release(); testing=false; Hint(reason,Muted); }
        void Recenter() {
            if(!Ready() || !link.Requested) return;
            testing=false;
            link.Recenter();
            Hint("Capturing a new XYZ position. Use your game to reset the viewing direction.",Muted);
        }
        void DrawCoordinates(bool valid) {
            for(int j=0;j<3;j++) {
                values[0,j].Text=valid?(sample.Raw[j]*100).ToString("F2",CultureInfo.InvariantCulture):"—";
                values[1,j].Text=valid?(sample.Out[j]*100).ToString("F2",CultureInfo.InvariantCulture):"—";
            }
        }
        void RefreshLink() {
            if(busy || faulted) return;
            try {
                var latest=link.Snapshot();
                if(latest!=null)sample=latest;
                // Always read the current tick after reading the pose timestamp.
                int now=Environment.TickCount;
                bool ready=sample!=null && sample.Ready(now);
                if (!ready || Wire.Age(now,link.Read(Wire.Pulse))>1500) {
                    if(link.Requested) Unlock("Tracking was interrupted. Check your seat position before enabling 3DoF again.");
                }
                link.Pulse();
                bool desired=link.Requested, active=ready && sample.Active!=0;
                enable.Enabled=ready && !desired && !active;
                release.Enabled=desired || active;
                recenter.Enabled=ready && desired && active;
                test.Enabled=recenter.Enabled && !testing;
                bool online=sample!=null && sample.Online!=0 && Wire.Age(now,sample.DriverTick)<2000;
                headline.ForeColor=Orange;
                if(!online) {
                    headline.Text="Waiting for SteamVR";
                    details.Text="Install the driver with SteamVR closed, then launch SteamVR and check its add-ons.";
                } else if(sample.Online<0) {
                    headline.Text="Driver interface unavailable";
                    details.Text="The pose hook failed. Check SteamVR compatibility and conflicting add-ons.";
                } else if(!ready) {
                    headline.Text="Waiting for headset tracking";
                    details.Text="Put on your headset and check that SteamVR sees it.";
                } else {
                    headline.Text=active?(desired?"3DoF active":"Restoring 6DoF…"):(desired?"Locking position…":"6DoF free tracking");
                    headline.ForeColor=active && desired?Teal:Ink;
                    details.Text=String.Format(CultureInfo.InvariantCulture,
                        "{0:N0} poses   ·   Last update {1} ms ago   ·   Rotation live",unchecked((uint)sample.Count),Wire.Age(now,sample.PoseTick));
                }
                DrawCoordinates(ready);
                UpdateTest();
                PollPaths();
            } catch(Exception ex) {
                try { link.Release(); } catch {}
                timer.Stop(); faulted=true;
                headline.Text="Driver communication interrupted"; headline.ForeColor=Orange;
                details.Text="Close and reopen the panel. The driver heartbeat will expire.";
                Hint(ex.Message,Orange);
                enable.Enabled=recenter.Enabled=test.Enabled=false;
            }
        }
        static double Distance(double[] a,double[] b) {
            double x=a[0]-b[0], y=a[1]-b[1], z=a[2]-b[2];
            return Math.Sqrt(x*x+y*y+z*z);
        }
        void StartTest() {
            if(!Ready() || !link.Requested || sample.Active==0) return;
            baseRaw=(double[])sample.Raw.Clone();
            baseOut=(double[])sample.Out.Clone();
            peakRaw=peakOut=0;
            n=0; lastCount=sample.Count;
            testStart=clock.ElapsedMilliseconds; testing=true;
            Hint("Keep the rig still and lean about 5 cm.",Orange);
        }
        void UpdateTest() {
            if(!testing) return;
            if(!Ready() || !link.Requested || sample.Active==0) {
                testing=false; Hint("Check interrupted. Verify tracking and the lock.",Orange); return;
            }
            if(sample.Count!=lastCount) {
                peakRaw=Math.Max(peakRaw,Distance(baseRaw,sample.Raw));
                peakOut=Math.Max(peakOut,Distance(baseOut,sample.Out));
                lastCount=sample.Count; n++;
            }
            long left=8000-(clock.ElapsedMilliseconds-testStart);
            string stats=String.Format(CultureInfo.InvariantCulture,
                "Peak change   ·   Input {0:F2} cm   /   Output {1:F2} cm",peakRaw*100,peakOut*100);
            if(left>0) {
                Hint("Lean about 5 cm with the rig stopped. "+(int)Math.Ceiling(left/1000.0)+" s left.\r\n"+stats,Orange);
                return;
            }
            testing=false;
            bool enough=n>10 && peakRaw>=.02;
            string message=!enough?"Too little motion or too few samples. Try again.":
                peakOut<=.002?"Driver output stayed within 2 mm. Check the in-game view.":"Driver output moved by more than 2 mm. Check tracking.";
            Hint(message+"\r\n"+stats,enough && peakOut<=.002?Teal:Orange);
        }
        void PollPaths() {
            if(clock.ElapsedMilliseconds-lastCheck<2000)return;
            lastCheck=clock.ElapsedMilliseconds;
            steamRunning=Steam.Running();
            var registered=Steam.Registered();
            bool here=false;
            foreach(string path in registered) if(Steam.SamePath(path,driver))here=true;
            registration.Text=registered.Length>1?"Multiple ds3lock entries. Remove duplicates.":
                here?"Driver registered here":registered.Length==1?"Another ds3lock folder is registered":"Driver registration not detected";
            registration.Text+=steamRunning?"   ·   Exit SteamVR to change drivers":"   ·   SteamVR closed";
            install.Enabled=!steamRunning && !here && registered.Length==0;
            remove.Enabled=!steamRunning && registered.Length!=0;
            probe.Enabled=steamRunning;
        }
        string GetTool() {
            if(tool==null || !File.Exists(tool))tool=Steam.FindTool();
            if(tool!=null)return tool;
            using(var dialog=new OpenFileDialog {
                Title=@"Locate SteamVR\bin\win64\vrpathreg.exe",
                Filter="SteamVR (vrpathreg.exe)|vrpathreg.exe",CheckFileExists=true,RestoreDirectory=true }) {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return null;
                if(!String.Equals(Path.GetFileName(dialog.FileName),"vrpathreg.exe",StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Please select vrpathreg.exe.");
                tool=dialog.FileName;
                return tool;
            }
        }
        void RegisterDriver(bool add) {
            if (Steam.Running()) throw new InvalidOperationException("Exit SteamVR before changing drivers.");
            Unlock("Tracking is released during setup.");
            busy=true;
            try {
                string exe=GetTool();
                if(exe==null)return;
                string[] paths=Steam.Registered();
                if(add) {
                    if(paths.Length!=0) throw new InvalidOperationException("Remove the previous ds3lock registration first.");
                    if(MessageBox.Show(this,"Register this experimental driver with SteamVR?\r\n\r\n"+driver+
                        "\r\n\r\nIt loads inside vrserver. Updates or conflicting tools may cause crashes. Keep the rig off during initial tests.",
                        AppTitle,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    Steam.RunRegistration(exe,"adddriver",driver);
                    bool found=false;
                    foreach(string path in Steam.Registered()) if(Steam.SamePath(path,driver))found=true;
                    Hint(found?"Driver registered. Start SteamVR and check that ds3lock is enabled.":
                        "Command completed. Registration could not be verified. Check vrpathreg show.",found?Teal:Orange);
                } else {
                    if(paths.Length==0) { Hint("No ds3lock registration detected.",Muted); return; }
                    if(MessageBox.Show(this,"Remove the following ds3lock registrations?\r\n\r\n"+String.Join("\r\n",paths)+
                        "\r\n\r\nFiles will stay on disk.",AppTitle,MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    foreach(string path in paths)Steam.RunRegistration(exe,"removedriver",path);
                    Hint(Steam.Registered().Length==0?"Driver removal completed. No registration detected.":
                        "A registration remains. Check vrpathreg show before deleting files.",Muted);
                }
            } finally { busy=false; lastCheck=-3000; RefreshLink(); }
        }
        void CopyDiagnostics() {
            var text=new StringBuilder();
            text.AppendLine(AppTitle+" 1.1.0 / Windows x64");
            text.AppendLine(registration.Text); text.AppendLine(headline.Text);
            text.AppendLine(details.Text);
            text.AppendLine("Requested "+link.Requested+" / active bit "+(sample!=null && sample.Active!=0));
            text.AppendLine("Input (cm)   "+values[0,0].Text+"  "+values[0,1].Text+"  "+values[0,2].Text);
            text.AppendLine("Output (cm)  "+values[1,0].Text+"  "+values[1,1].Text+"  "+values[1,2].Text);
            if(!faulted)text.AppendLine(hint.Text);
            Clipboard.SetText(text.ToString());
            Hint("Diagnostics copied locally. Review the coordinates before sharing.",Muted);
        }
        void StartProbe() {
            if(!Steam.Running())throw new InvalidOperationException("Start SteamVR first.");
            string exe=GetTool(); if(exe==null)return;
            string dll=Path.Combine(Path.GetDirectoryName(exe),"openvr_api.dll");
            if(!File.Exists(dll)) throw new FileNotFoundException("openvr_api.dll is missing from SteamVR's win64 folder. The panel check still works.");
            string check=Path.Combine(root,"PoseCheck.exe");
            if(!File.Exists(check))throw new FileNotFoundException("PoseCheck.exe is missing from the application folder.");
            if(MessageBox.Show(this,"Read SteamVR's client pose for 8 seconds?\r\n\r\nStay seated with the rig off. After the countdown, lean gently and turn your head.",
                AppTitle,MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
            using(Process child=Process.Start(new ProcessStartInfo(check,"\""+dll+"\"") {
                WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=true })) { }
        }
    }
}
