using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using FireworksTray.Services;

record Settings(string Key, string Account, int Warning, bool Percent = false, decimal Total = 250m);

class Tray : ApplicationContext
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\awkto-fireworks-tray", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        Application.Run(new Tray());
    }

    static readonly string FilePath = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "fireworks-tray", "settings.dat");
    Settings config = new("", "", 25);
    readonly NotifyIcon icon = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 300000 };
    readonly Form popup = new() {
        Text = "Fireworks AI", ShowInTaskbar = false, TopMost = true,
        FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
        BackColor = Color.FromArgb(31,32,39), ForeColor = Color.White };
    readonly Label remaining, credit, monthly, status;
    int generation, lastLevel;
    bool busy;
    int Scale(int n) => n * popup.DeviceDpi / 96;

    Label Row(string text, int y, int size = 10)
    {
        var label = new Label { Text = text, Font = new Font("Segoe UI", size),
            AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
        label.SetBounds(Scale(18),Scale(y),Scale(308),Scale(size > 15 ? 48 : 26));
        popup.Controls.Add(label);
        return label;
    }

    internal Tray(bool previewPercent = false)
    {
        try {
            config = JsonSerializer.Deserialize<Settings>(ProtectedData.Unprotect(
                File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser)) ?? config;
        } catch (Exception e) when (e is IOException or CryptographicException or JsonException) { }
        if (config.Total <= 0) config = config with { Total = 250m };
        if (previewPercent) config = new("", "", 25, true);
        popup.ClientSize = new Size(Scale(344), Scale(244));
        Row("FIREWORKS AI    /    AVAILABLE", 10, 9).ForeColor = Color.Lavender;
        remaining = Row("—", 36, 24);
        credit = Row("", 90);
        monthly = Row("", 118);
        status = Row("", 151, 9);
        status.ForeColor = Color.Silver;
        void ActionButton(string text, int x, Action action) {
            var button = new Button { Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            button.FlatAppearance.BorderColor = Color.DimGray;
            button.SetBounds(Scale(x),Scale(192),Scale(72),Scale(32));
            button.Click += (_,_) => action();
            popup.Controls.Add(button);
        }
        ActionButton("Refresh",18,Refresh);
        ActionButton("Billing",96,()=>Process.Start(new ProcessStartInfo("https://fireworks.ai/billing"){UseShellExecute=true}));
        ActionButton("Settings",174,Configure);
        ActionButton("Quit",252,ExitThread);
        popup.Deactivate += (_,_) => popup.Hide();
        icon.MouseClick += (_,_) => {
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            popup.Location = new Point(Math.Clamp(Cursor.Position.X-popup.Width/2,area.Left,Math.Max(area.Left,area.Right-popup.Width)),
                Math.Clamp(Cursor.Position.Y-popup.Height,area.Top,Math.Max(area.Top,area.Bottom-popup.Height)));
            popup.Show();
            popup.Activate();
        };
        Draw(Color.Gray);
        icon.Visible = true;
        timer.Tick += (_,_) => Refresh();
        timer.Start();
        // Start polling after the Windows message loop is ready.
        _ = popup.Handle;
        popup.BeginInvoke(new Action(Refresh));
    }

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);
    void Draw(Color color, string? percentage = null)
    {
        using var bitmap = new Bitmap(64,64);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (percentage is null)
        {
            g.TranslateTransform(32,32);
            using var pen = new Pen(color,8) { StartCap=System.Drawing.Drawing2D.LineCap.Round, EndCap=System.Drawing.Drawing2D.LineCap.Round };
            for (int i=0;i<8;i++) { g.DrawLine(pen,0,12,0,26); g.RotateTransform(45); }
        }
        else
        {
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddString(percentage, SystemFonts.MessageBoxFont!.FontFamily, (int)FontStyle.Bold,
                48, Point.Empty, StringFormat.GenericTypographic);
            var bounds = path.GetBounds();
            using var transform = new System.Drawing.Drawing2D.Matrix(bounds,
                new PointF[] { new(1, 9), new(63, 9), new(1, 55) });
            path.Transform(transform);
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
        }
        var handle = bitmap.GetHicon();
        var old = icon.Icon;
        icon.Icon = (Icon)Icon.FromHandle(handle).Clone();
        DestroyIcon(handle);
        old?.Dispose();
        remaining.ForeColor = color;
    }

    void Unavailable(string reason)
    {
        remaining.Text = "—";
        credit.Text = monthly.Text = "";
        status.Text = reason;
        icon.Text = "Fireworks AI • " + reason;
        Draw(Color.Gray);
    }

    async void Refresh()
    {
        if (busy) return;
        if (config.Key == "") { Unavailable("Add an API key in Settings"); return; }
        int current = generation;
        busy = true;
        status.Text = "Refreshing…";
        try {
            var b = await Billing.Read(config.Key, config.Account);
            if (generation != current) return;
            Display(b);
        } catch (Exception e) when (generation == current) {
            Unavailable(e switch {
                HttpRequestException h when h.StatusCode != null => $"HTTP {(int)h.StatusCode} • Check key and account",
                InvalidOperationException i when i.Message.Contains("account ID") => i.Message,
                _ => "Billing unavailable • Retry with Refresh"
            });
        } catch (Exception) when (generation != current) { }
        finally { if (generation == current) busy = false; }
    }

    internal void Display(Billing b)
    {
        var level = b.Level(config.Warning);
        remaining.Text = Billing.Money(b.Remaining);
        credit.Text = "Credit     " + Billing.Money(b.Balance);
        monthly.Text = $"Month   {Billing.Money(b.Spent)} / {b.CapText}";
        status.Text = $"{b.Account}   •   Updated {DateTime.Now:t}";
        var visible = config.Percent ? b.UsedPercentage(config.Total) : remaining.Text;
        icon.Text = config.Percent ? $"Fireworks • {visible} used" : $"Fireworks • {remaining.Text} left\n{credit.Text}\n{monthly.Text}";
        Draw(level == 2 ? Color.Salmon : level == 1 ? Color.Orange : Color.FromArgb(74,222,128),
            config.Percent ? visible : null);
        if (level > lastLevel)
            icon.ShowBalloonTip(8000,"Fireworks AI",visible + (config.Percent ? " used" : " remaining"),ToolTipIcon.Warning);
        lastLevel = level;
    }

    internal void CheckPercentage(string expected)
    {
        if (icon.Text.Contains('$') || !icon.Text.Contains(expected))
            throw new Exception("Unexpected tray tooltip");
        using var bitmap = icon.Icon!.ToBitmap();
        bitmap.Save("percentage.png", System.Drawing.Imaging.ImageFormat.Png);
    }

    internal void Capture(string path)
    {
        popup.Show();
        using var image = new Bitmap(popup.Width,popup.Height);
        popup.DrawToBitmap(image, popup.ClientRectangle);
        image.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    void Configure()
    {
        popup.Hide();
        using var form = new Form { Text="Fireworks AI settings", ClientSize=new Size(390,370),
            StartPosition=FormStartPosition.CenterScreen, FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false, AutoScaleMode=AutoScaleMode.Dpi, AutoScaleDimensions=new SizeF(96,96) };
        var key = new TextBox { Text=config.Key, UseSystemPasswordChar=true };
        var account = new TextBox { Text=config.Account };
        var warning = new NumericUpDown { Maximum=1000000, Value=config.Warning };
        var percent = new CheckBox { Text="Show % used in tray and alerts", Checked=config.Percent };
        var total = new NumericUpDown { Maximum=10000000, Minimum=0.01m, DecimalPlaces=2,
            Value=config.Total, Enabled=percent.Checked };
        percent.CheckedChanged += (_,_) => total.Enabled = percent.Checked;
        var startup = new CheckBox { Text="Start at login", Checked=StartupManager.IsEnabled() };
        var save = new Button { Text="Save", DialogResult=DialogResult.OK };
        void Field(Control c, int y, string label) {
            form.Controls.Add(new Label { Text=label, Left=16, Top=y, Width=360 });
            c.SetBounds(16,y+23,354,26);
            form.Controls.Add(c);
        }
        Field(key,12,"API key (clear to disconnect)");
        Field(account,70,"Account ID (optional for one account)");
        Field(warning,128,"Warn at or below (USD)");
        percent.SetBounds(16,187,354,25);
        Field(total,220,"Starting balance (USD)");
        startup.SetBounds(16,282,200,25);
        save.SetBounds(270,320,100,32);
        form.Controls.AddRange(new Control[]{percent, startup, save});
        form.AcceptButton=save;
        if (form.ShowDialog()!=DialogResult.OK) return;
        var next = new Settings(key.Text.Trim(),account.Text.Trim(),(int)warning.Value,percent.Checked,total.Value);
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllBytes(FilePath, ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(next),
                null, DataProtectionScope.CurrentUser));
            StartupManager.SetEnabled(startup.Checked);
        } catch (Exception) { MessageBox.Show("Could not save settings. Check file and startup permissions."); return; }
        config=next;
        generation++;
        lastLevel=0;
        busy=false;
        Unavailable("Refreshing…");
        Refresh();
    }

    protected override void ExitThreadCore()
    {
        generation++;
        timer.Dispose();
        icon.Visible=false;
        icon.Icon?.Dispose();
        icon.Dispose();
        popup.Dispose();
        base.ExitThreadCore();
    }
}
