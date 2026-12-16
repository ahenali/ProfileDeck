using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ProfileDeck")]
[assembly: AssemblyVersion("1.1.0.0")]

class Profile
{
    public string Dir, Name, Email;
    public Image Picture;
    public bool Selected;
}

class MainForm : Form
{
    const ulong MinFreeMB = 1024;
#if LAUNCHER
    static readonly bool IsLauncher = true;
#else
    static readonly bool IsLauncher = false;
#endif

    readonly List<Profile> profiles = new List<Profile>();
    readonly ListBox list = new ListBox();
    readonly Label status = new Label();
    readonly NumericUpDown delay = new NumericUpDown();
    readonly Button launch = new Button(), all = new Button(), none = new Button(), refresh = new Button();
    readonly Timer timer = new Timer();
    readonly Queue<Profile> queue = new Queue<Profile>();
    readonly float scale;
    readonly Font nameFont = new Font("Segoe UI", 10.5f), smallFont = new Font("Segoe UI", 8.5f);
    string chrome;
    int total;

    static readonly string SettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ProfileDeck", "settings.txt");

    int S(int v) { return (int)(v * scale); }

    MainForm()
    {
        using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;
        Text = IsLauncher ? "ProfileDeck" : "ProfileDeck Setup";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;
        ForeColor = Color.Black;
        ClientSize = new Size(S(400), S(540));
        MinimumSize = new Size(S(380), S(420));
        StartPosition = FormStartPosition.CenterScreen;

        var title = new Label { Text = "Chrome profiles", Font = new Font("Segoe UI Semibold", 17f), AutoSize = true, Location = new Point(S(20), S(16)) };

        var bar = new FlowLayoutPanel { Location = new Point(S(20), S(60)), Size = new Size(S(360), S(30)), WrapContents = false };
        Link(all, "Select all", delegate { SelectAll(true); });
        Link(none, "Clear", delegate { SelectAll(false); });
        Link(refresh, "Refresh", delegate { LoadProfiles(); });
        bar.Controls.AddRange(new Control[] { all, none, refresh });

        list.Location = new Point(S(20), S(98));
        list.Size = new Size(S(360), S(316));
        list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        list.BorderStyle = BorderStyle.None;
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = S(52);
        list.IntegralHeight = false;
        list.DrawItem += DrawProfile;
        list.MouseClick += delegate(object o, MouseEventArgs e) { Toggle(list.IndexFromPoint(e.Location)); };
        list.KeyDown += delegate(object o, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { Toggle(list.SelectedIndex); e.Handled = true; }
        };

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = S(118) };
        var wait = new Label { Text = "Seconds between windows", AutoSize = true, Location = new Point(S(20), S(10)) };
        delay.Minimum = 1;
        delay.Maximum = 30;
        delay.Value = 3;
        delay.BorderStyle = BorderStyle.FixedSingle;
        delay.Location = new Point(S(320), S(8));
        delay.Width = S(60);
        delay.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        launch.FlatStyle = FlatStyle.Flat;
        launch.BackColor = Color.Black;
        launch.ForeColor = Color.White;
        launch.Location = new Point(S(20), S(42));
        launch.Size = new Size(S(360), S(42));
        launch.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        launch.Click += delegate { if (!IsLauncher) SaveChoice(); else if (timer.Enabled) Finish("Stopped."); else Close(); };

        status.Location = new Point(S(20), S(90));
        status.Size = new Size(S(360), S(22));
        status.ForeColor = Color.DimGray;
        status.Anchor = launch.Anchor;

        // Anchored controls need the panel at its final width first.
        bottom.Width = ClientSize.Width;
        bottom.Controls.AddRange(new Control[] { wait, delay, launch, status });
        Controls.AddRange(new Control[] { title, bar, list, bottom });
        AcceptButton = launch;

        timer.Tick += delegate { OpenNext(); };

        chrome = FindChrome();
        LoadProfiles();

        if (IsLauncher)
        {
            title.Text = "Opening profiles";
            bar.Visible = list.Visible = wait.Visible = delay.Visible = false;
            MinimumSize = Size.Empty;
            ClientSize = new Size(S(400), S(150));
            bottom.Height = S(80);
            launch.Top = S(4);
            status.Top = S(52);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Shown += delegate
            {
                if (chrome == null) { launch.Text = "Close"; launch.Enabled = true; }
                else if (!profiles.Any(p => p.Selected)) { OpenSetup(); Close(); }
                else Start();
            };
        }
    }

    void OpenSetup()
    {
        var setup = Path.Combine(Application.StartupPath, "ProfileDeckSetup.exe");
        if (File.Exists(setup)) Process.Start(setup);
        else MessageBox.Show("Put ProfileDeckSetup.exe in the same folder, then run it to choose profiles.", "ProfileDeck");
    }

    void SaveChoice()
    {
        if (!Save()) { status.Text = "Couldn't save your choice."; return; }
        var app = Path.Combine(Application.StartupPath, "ProfileDeck.exe");
        if (!File.Exists(app)) { status.Text = "Saved. Put ProfileDeck.exe in this folder to use it."; return; }
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(type);
            object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                new object[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ProfileDeck.lnk") });
            link.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { app });
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            status.Text = "Saved. Use the ProfileDeck icon on your desktop.";
        }
        catch (Exception) { status.Text = "Saved. Run ProfileDeck.exe to open them."; }
    }

    void Link(Button b, string text, EventHandler click)
    {
        b.Text = text;
        b.AutoSize = true;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.Black;
        b.Margin = new Padding(0, 0, S(8), 0);
        b.Click += click;
    }

    static string FindChrome()
    {
        const string key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe";
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
            using (var k = root.OpenSubKey(key))
            {
                var p = k == null ? null : k.GetValue("") as string;
                if (p != null && File.Exists(p)) return p;
            }
        foreach (var f in new[] { "ProgramFiles", "ProgramFiles(x86)", "LOCALAPPDATA" })
        {
            var p = Path.Combine(Environment.GetEnvironmentVariable(f) ?? "", @"Google\Chrome\Application\chrome.exe");
            if (File.Exists(p)) return p;
        }
        return null;
    }

    void LoadProfiles()
    {
        var saved = new HashSet<string>(profiles.Where(p => p.Selected).Select(p => p.Dir));
        try
        {
            if (profiles.Count == 0 && File.Exists(SettingsFile))
            {
                var lines = File.ReadAllLines(SettingsFile);
                decimal d;
                if (lines.Length > 0 && decimal.TryParse(lines[0], out d))
                    delay.Value = Math.Max(delay.Minimum, Math.Min(delay.Maximum, d));
                saved.UnionWith(lines.Skip(1));
            }
        }
        catch (Exception) { }

        profiles.Clear();
        list.Items.Clear();
        string error = null;
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Google\Chrome\User Data\Local State");
            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var state = (IDictionary<string, object>)json.DeserializeObject(File.ReadAllText(path));
            var cache = (IDictionary<string, object>)((IDictionary<string, object>)state["profile"])["info_cache"];
            foreach (var pair in cache)
            {
                var info = (IDictionary<string, object>)pair.Value;
                object name, email;
                info.TryGetValue("name", out name);
                info.TryGetValue("user_name", out email);
                profiles.Add(new Profile
                {
                    Dir = pair.Key,
                    Name = name as string ?? pair.Key,
                    Email = string.IsNullOrEmpty(email as string) ? "Not signed in" : (string)email,
                    Selected = saved.Contains(pair.Key),
                    Picture = LoadPicture(Path.Combine(Path.GetDirectoryName(path), pair.Key, "Google Profile Picture.png"))
                });
            }
        }
        catch (Exception) { error = "Couldn't read profiles. Open Chrome once, then Refresh."; }

        profiles.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        foreach (var p in profiles) list.Items.Add(p);
        UpdateCount();
        if (chrome == null) status.Text = "Google Chrome was not found on this PC.";
        else if (error != null) status.Text = error;
    }

    bool Save()
    {
        if (profiles.Count == 0) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
            File.WriteAllLines(SettingsFile,
                new[] { delay.Value.ToString() }.Concat(profiles.Where(p => p.Selected).Select(p => p.Dir)).ToArray());
            return true;
        }
        catch (Exception) { return false; }
    }

    static Image LoadPicture(string file)
    {
        try { using (var i = Image.FromFile(file)) return new Bitmap(i); }
        catch (Exception) { return null; }
    }

    void DrawAvatar(Graphics g, Profile p, Rectangle r)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var circle = new System.Drawing.Drawing2D.GraphicsPath())
        {
            circle.AddEllipse(r);
            if (p.Picture == null)
            {
                g.FillPath(Brushes.Black, circle);
                TextRenderer.DrawText(g, p.Name.Length > 0 ? p.Name.Substring(0, 1).ToUpper() : "?", nameFont, r, Color.White, Color.Black,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }
            var gray = new ColorMatrix(new[] {
                new[] { .3f, .3f, .3f, 0, 0 }, new[] { .59f, .59f, .59f, 0, 0 }, new[] { .11f, .11f, .11f, 0, 0 },
                new[] { 0f, 0, 0, 1, 0 }, new[] { 0f, 0, 0, 0, 1 } });
            var state = g.Save();
            g.SetClip(circle);
            using (var a = new ImageAttributes())
            {
                a.SetColorMatrix(gray);
                g.DrawImage(p.Picture, r, 0, 0, p.Picture.Width, p.Picture.Height, GraphicsUnit.Pixel, a);
            }
            g.Restore(state);
        }
    }

    void DrawProfile(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var p = (Profile)list.Items[e.Index];
        var g = e.Graphics;
        bool focus = (e.State & DrawItemState.Selected) != 0;
        using (var bg = new SolidBrush(focus ? Color.FromArgb(240, 240, 240) : Color.White))
            g.FillRectangle(bg, e.Bounds);

        var box = new Rectangle(e.Bounds.X + S(10), e.Bounds.Y + S(16), S(15), S(15));
        if (p.Selected) g.FillRectangle(Brushes.Black, box);
        using (var pen = new Pen(Color.Black, S(1))) g.DrawRectangle(pen, box);
        if (p.Selected)
            using (var pen = new Pen(Color.White, 2 * scale))
                g.DrawLines(pen, new[] {
                    new Point(box.X + S(3), box.Y + S(8)),
                    new Point(box.X + S(6), box.Y + S(11)),
                    new Point(box.X + S(12), box.Y + S(4)) });

        DrawAvatar(g, p, new Rectangle(box.Right + S(12), e.Bounds.Y + S(8), S(32), S(32)));
        int x = box.Right + S(56), w = e.Bounds.Right - x;
        var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, p.Name, nameFont, new Rectangle(x, e.Bounds.Y + S(5), w, S(22)), Color.Black, flags);
        TextRenderer.DrawText(g, p.Email, smallFont, new Rectangle(x, e.Bounds.Y + S(26), w, S(18)), Color.DimGray, flags);
    }

    void Toggle(int i)
    {
        if (i < 0 || timer.Enabled) return;
        profiles[i].Selected = !profiles[i].Selected;
        list.Invalidate();
        UpdateCount();
    }

    void SelectAll(bool value)
    {
        foreach (var p in profiles) p.Selected = value;
        list.Invalidate();
        UpdateCount();
    }

    void UpdateCount()
    {
        int n = profiles.Count(p => p.Selected);
        launch.Text = IsLauncher ? "Close" : n == 1 ? "Save 1 profile" : "Save " + n + " profiles";
        launch.Enabled = IsLauncher || n > 0;
        status.Text = n + " of " + profiles.Count + " selected";
    }

    void Start()
    {
        queue.Clear();
        foreach (var p in profiles.Where(p => p.Selected)) queue.Enqueue(p);
        total = queue.Count;
        if (total == 0) return;
        Busy(true);
        timer.Interval = (int)delay.Value * 1000;
        timer.Start();
        OpenNext();
    }

    void OpenNext()
    {
        if (queue.Count == 0) { Done(); return; }
        if (FreeMB() < MinFreeMB)
        {
            Finish("Low memory. Opened " + (total - queue.Count) + " of " + total + ".");
            return;
        }
        var p = queue.Dequeue();
        try
        {
            Process.Start(chrome, "--profile-directory=\"" + p.Dir + "\" --new-window");
            status.Text = "Opening " + (total - queue.Count) + " of " + total + ": " + p.Name;
        }
        catch (Exception ex) { Finish("Couldn't start Chrome: " + ex.Message); return; }
        if (queue.Count == 0) Done();
    }

    void Done()
    {
        Finish("Opened " + total + " of " + total + ".");
        Close();
    }

    void Busy(bool busy)
    {
        all.Enabled = none.Enabled = refresh.Enabled = delay.Enabled = !busy;
        if (busy) { launch.Text = "Stop"; launch.Enabled = true; }
    }

    void Finish(string message)
    {
        timer.Stop();
        queue.Clear();
        Busy(false);
        UpdateCount();
        status.Text = message;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus
    {
        public uint Length, Load;
        public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended;
    }

    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    static ulong FreeMB()
    {
        var m = new MemoryStatus();
        m.Length = (uint)Marshal.SizeOf(typeof(MemoryStatus));
        return GlobalMemoryStatusEx(ref m) ? m.AvailPhys / 1048576 : ulong.MaxValue;
    }

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
