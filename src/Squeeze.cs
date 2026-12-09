// Squeeze: copy PDFs or folders (Ctrl+C) and click the desktop icon, or drop them on it.
// Confirm the size (5 MB prefilled) with Enter; each PDF gets its own "<name>_small.pdf" next to the original.
// Ships as a folder: this exe + Ghostscript (gswin64c.exe, gsdll64.dll). First double-click copies them to
// %LOCALAPPDATA%\Squeeze and puts the icon on the desktop. (Not embedded: Defender flags self-unpacking exes.)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion(App.Version + ".0.0")]
[assembly: System.Reflection.AssemblyFileVersion(App.Version + ".0.0")]
[assembly: System.Reflection.AssemblyProduct("Squeeze")]
[assembly: System.Reflection.AssemblyCompany("Ivan Bagaturiya")]
[assembly: System.Reflection.AssemblyCopyright("Ivan Bagaturiya")]

static class App
{
    public const string Version = "1.4";   // bump for every build that goes out
    const string Name = "Squeeze";
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Squeeze");
    static readonly string Exe = Path.Combine(Dir, "Squeeze.exe");
    static readonly string Gs = Path.Combine(Dir, "gswin64c.exe");

    // Image resolution per try, best first. Vector lines and text are never touched.
    static readonly int[] Dpi = { 200, 150, 110, 80, 60, 40 };

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();

        string self = Assembly.GetExecutingAssembly().Location;
        if (!string.Equals(self, Exe, StringComparison.OrdinalIgnoreCase)) { Install(self); return; }

        // Files/folders dropped on the icon, else those copied in Explorer (Ctrl+C). Folders: every PDF inside.
        var items = new List<string>(args);
        if (items.Count == 0) foreach (var a in Clipboard.GetFileDropList()) items.Add(a);
        var pdfs = new List<string>();
        foreach (var a in items)
            foreach (var p in Directory.Exists(a) ? Directory.GetFiles(a, "*.pdf", SearchOption.AllDirectories) : new[] { a })
                if (p.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) && !p.EndsWith("_small.pdf", StringComparison.OrdinalIgnoreCase))
                    pdfs.Add(p);
        if (pdfs.Count == 0) { MessageBox.Show("Copy a PDF or a folder first (Ctrl+C), then click here.", Name); return; }

        int mb = AskMb(pdfs);
        if (mb > 0) Run(pdfs.ToArray(), mb * 1024L * 1024);
    }

    static void Install(string self)
    {
        // The three files sit side by side in the unzipped folder; copy them to a fixed place.
        string from = Path.GetDirectoryName(self);
        if (!File.Exists(Path.Combine(from, "gswin64c.exe")))
        { MessageBox.Show("Please unzip first (right-click → Extract All).", Name); return; }
        Directory.CreateDirectory(Dir);
        File.Copy(self, Exe, true);
        foreach (var f in new[] { "gswin64c.exe", "gsdll64.dll" })
            File.Copy(Path.Combine(from, f), Path.Combine(Dir, f), true);

        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        Shortcut(desktop);

        // Up to v1.3 the app was called "PDF verkleinern": remove its icon and folder.
        try { File.Delete(Path.Combine(desktop, "PDF verkleinern.lnk")); } catch { }
        try { Directory.Delete(Path.Combine(Path.GetDirectoryName(Dir), "PdfVerkleinern"), true); } catch { }

        MessageBox.Show("Done.\n\nDrag PDFs or folders onto the \"" + Name + "\" icon on your desktop.", Name);
    }

    static void Shortcut(string folder)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic lnk = shell.CreateShortcut(Path.Combine(folder, Name + ".lnk"));
        lnk.TargetPath = Exe;
        lnk.Save();
    }

    static Form Window(int w, int h)
    {
        var f = new Form { Text = Name, Font = new Font("Segoe UI", 13f), BackColor = Color.White,
                           FormBorderStyle = FormBorderStyle.FixedSingle, MaximizeBox = false, MinimizeBox = false,
                           StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(w, h + 26),
                           AutoScaleMode = AutoScaleMode.Dpi, TopMost = true };
        f.Controls.Add(new Label { Text = "v" + Version + " · Ivan Bagaturiya", Font = new Font("Segoe UI", 7.5f),
                                   ForeColor = Color.Silver, TextAlign = ContentAlignment.MiddleRight,
                                   Location = new Point(0, h + 4), Size = new Size(w - 10, 20), Anchor = AnchorStyles.Bottom,
                                   Tag = "footer" });
        return f;
    }

    // Primary buttons (Tag "accent") take the window colour, others stay white.
    static Button Btn(Form f, string text, int x, int y, int w, bool primary)
    {
        var b = new RoundButton { Text = text, Location = new Point(x, y), Size = new Size(w, 50), Cursor = Cursors.Hand,
                                  BackColor = Color.White, ForeColor = Color.Black, Tag = primary ? "accent" : null,
                                  Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        f.Controls.Add(b);
        return b;
    }

    // Colour by how much is left to shrink: hue 120 = green (nothing to do), 60 = yellow (half), towards 0 = red.
    public static Color Tint(double ratio)
    {
        double h = 120 / Math.Max(1, ratio) / 60, s = 0.75, v = 0.85;   // HSV -> RGB
        int i = (int)h; double fr = h - i, p = v * (1 - s), q = v * (1 - s * fr), t = v * (1 - s * (1 - fr));
        double[] rgb = i == 0 ? new[] { v, t, p } : i == 1 ? new[] { q, v, p } : new[] { p, v, t };
        return Color.FromArgb((int)(rgb[0] * 255), (int)(rgb[1] * 255), (int)(rgb[2] * 255));
    }

    static Color Mix(Color a, Color b, double t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    // Light tint for the window, full colour for the main button and the bar, footer barely visible.
    static void Paint(Form f, Color c)
    {
        f.BackColor = Mix(c, Color.White, 0.88);
        foreach (Control x in f.Controls)
        {
            if ((x.Tag as string) == "accent")   // dark text on bright yellow/green, white on red/orange
            { x.BackColor = c; x.ForeColor = c.R * 0.3 + c.G * 0.59 + c.B * 0.11 > 165 ? Color.FromArgb(50, 50, 50) : Color.White; }
            if ((x.Tag as string) == "footer") x.ForeColor = Mix(f.BackColor, Color.Black, 0.18);
            if ((x.Tag as string) == "track") { x.BackColor = Mix(c, Color.White, 0.65); x.Controls[0].BackColor = c; }
            x.Invalidate();
        }
    }

    // Returns the chosen size in MB, or 0 if the window was closed.
    static int AskMb(List<string> pdfs)
    {
        int last = 5, chosen = 0;
        string memo = Path.Combine(Dir, "mb.txt");   // last size he used
        try { last = int.Parse(File.ReadAllText(memo)); } catch { }

        long total = 0;
        foreach (var p in pdfs) total += new FileInfo(p).Length;
        var f = Window(380, 250);

        // File name, and below it the current size in grey.
        f.Controls.Add(new Label { Text = Path.GetFileName(pdfs[0]) + (pdfs.Count > 1 ? "  + " + (pdfs.Count - 1) + " more" : ""),
                                   Font = new Font("Segoe UI Semibold", 13f), Location = new Point(30, 24),
                                   Size = new Size(320, 30), AutoEllipsis = true });
        f.Controls.Add(new Label { Text = "now " + Math.Round(total / 1048576.0, 1) + " MB", ForeColor = Color.Gray,
                                   Font = new Font("Segoe UI", 11f), Location = new Point(30, 54), AutoSize = true });

        // Big number field on a light-grey strip:  [ 5 ] MB
        var strip = new Panel { Location = new Point(30, 96), Size = new Size(320, 64), BackColor = Color.White };
        var num = new TextBox { Text = last.ToString(), Font = new Font("Segoe UI", 26f), BorderStyle = BorderStyle.None,
                                BackColor = strip.BackColor, TextAlign = HorizontalAlignment.Right, MaxLength = 5,
                                Location = new Point(20, 8), Width = 150 };
        num.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
        strip.Controls.Add(num);
        strip.Controls.Add(new Label { Text = "MB", Font = new Font("Segoe UI", 18f), ForeColor = Color.Gray,
                                       Location = new Point(178, 17), AutoSize = true });
        f.Controls.Add(strip);

        var ok = Btn(f, "Squeeze", 30, 176, 320, true);
        ok.Click += (s, e) => { int v; if (int.TryParse(num.Text, out v) && v > 0) { chosen = v; f.Close(); } };
        EventHandler recolor = (s, e) =>
        {
            int v; if (!int.TryParse(num.Text, out v) || v < 1) return;
            Paint(f, Tint(total / (pdfs.Count * v * 1048576.0)));   // average file size vs. target
        };
        num.TextChanged += recolor;
        recolor(null, null);
        f.AcceptButton = ok;
        f.Shown += (s, e) => { num.Focus(); num.SelectAll(); };
        f.ShowDialog();
        if (chosen > 0) try { File.WriteAllText(memo, chosen.ToString()); } catch { }
        return chosen;
    }

    static void Run(string[] pdfs, long target)
    {
        // Same look as the size box: name, grey line, big %, thin orange bar, full-width button.
        var f = Window(380, 250);
        var title = new Label { Font = new Font("Segoe UI Semibold", 13f), Location = new Point(30, 24),
                                Size = new Size(320, 30), AutoEllipsis = true };
        var info = new Label { Font = new Font("Segoe UI", 11f), ForeColor = Color.Gray, Location = new Point(30, 54),
                               AutoSize = true, MaximumSize = new Size(320, 0) };
        var pct = new Label { Text = "0 %", Font = new Font("Segoe UI", 26f), Location = new Point(26, 88), AutoSize = true };
        var track = new Panel { Location = new Point(30, 150), Size = new Size(320, 8), Tag = "track" };
        var fill = new Panel { Size = new Size(0, 8) };
        track.Controls.Add(fill);
        f.Controls.AddRange(new Control[] { title, info, pct, track });
        var done = Btn(f, "Cancel", 30, 176, 320, false);
        double shown = 0;
        // Starts at the size box's colour (red = heavy) and turns green as the work gets done.
        long all = 0;
        foreach (var p in pdfs) all += new FileInfo(p).Length;
        double startRatio = Math.Max(1, all / (double)(pdfs.Length * target));
        Paint(f, Tint(startRatio));
        // Estimate: 1st try of a file = 0-70 %, 2nd = 70-91 %, ... (a retry never makes the bar jump back).
        Action<int, int, int, int> progress = (file, attempt, page, pages) =>
        {
            double lo = 1 - Math.Pow(0.3, attempt), hi = 1 - Math.Pow(0.3, attempt + 1);
            double p = (file + lo + (hi - lo) * page / Math.Max(1, pages)) / pdfs.Length;
            if (p < shown) return;
            shown = p;
            pct.Text = (int)(p * 100) + " %";
            fill.Width = (int)(320 * p);
            Paint(f, Tint(Math.Pow(startRatio, 1 - p)));   // ratio slides from start to 1 (green)
            info.Text = (pdfs.Length > 1 ? "File " + (file + 1) + " / " + pdfs.Length + "   ·   " : "") + "Page " + page + " / " + pages;
        };
        Process gs = null;
        bool stop = false;
        done.Click += (s, e) => f.Close();
        f.FormClosing += (s, e) => { stop = true; try { gs.Kill(); } catch { } };
        Action<Action> ui = a => { try { f.BeginInvoke(a); } catch { } };

        f.Shown += (s, e) => new Thread(() =>
        {
            string last = null, report = "";
            for (int n = 0; n < pdfs.Length; n++)
            {
                string src = pdfs[n];
                if (stop) return;
                string name = Path.GetFileName(src);
                try {
                ui(() => title.Text = name);
                long orig = new FileInfo(src).Length;
                if (orig <= target) { report += name + ": already small enough\n"; continue; }

                string dst = Path.Combine(Path.GetDirectoryName(src), Path.GetFileNameWithoutExtension(src) + "_small.pdf");
                string tmp = dst + ".tmp";
                long size = 0;
                for (int i = 0, attempt = 0; i < Dpi.Length && !stop; i++, attempt++)
                {
                    int dpi = Dpi[i];
                    gs = Process.Start(new ProcessStartInfo(Gs,
                        "-dSAFER -dBATCH -dNOPAUSE -sDEVICE=pdfwrite -dDetectDuplicateImages=true -dPassThroughJPEGImages=false " +
                        "-dDownsampleColorImages=true -dDownsampleGrayImages=true -dDownsampleMonoImages=true " +
                        "-dColorImageDownsampleThreshold=1 -dGrayImageDownsampleThreshold=1 -dMonoImageDownsampleThreshold=1 " +
                        "-dColorImageResolution=" + dpi + " -dGrayImageResolution=" + dpi + " -dMonoImageResolution=" + dpi * 3 +
                        " -sOutputFile=\"" + tmp + "\" \"" + src + "\"")
                        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true });
                    try { gs.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }   // keep the PC usable
                    int total = 0, file = n, att = attempt;
                    string line;
                    while ((line = gs.StandardOutput.ReadLine()) != null)
                    {
                        var m = Regex.Match(line, @"through (\d+)");
                        if (m.Success) total = int.Parse(m.Groups[1].Value);
                        m = Regex.Match(line, @"^Page (\d+)");
                        if (m.Success) { int page = int.Parse(m.Groups[1].Value), pages = total; ui(() => progress(file, att, page, pages)); }
                    }
                    gs.WaitForExit();
                    if (stop || gs.ExitCode != 0 || !File.Exists(tmp)) { size = 0; break; }
                    size = new FileInfo(tmp).Length;
                    if (size <= target) break;
                    if (size > target * 4) i++;   // far off: skip a step to save time
                }

                if (stop) { try { File.Delete(tmp); } catch { } return; }
                if (size == 0 || size >= orig) { try { File.Delete(tmp); } catch { } report += name + ": could not be made smaller\n"; continue; }
                File.Copy(tmp, dst, true);
                File.Delete(tmp);
                last = dst;
                if (pdfs.Length == 1) Process.Start(dst);   // single file: open it right away
                if (size > target) report += name + ": this is as small as it gets (" + Math.Round(size / 1048576.0, 1) + " MB)\n";
                } catch (Exception ex) { report += name + ": " + ex.Message + "\n"; }
            }
            if (last != null) Process.Start("explorer.exe", "/select,\"" + last + "\"");   // show where it was saved
            ui(() =>
            {
                if (report == "") { f.Close(); return; }   // all good: no extra window
                title.Text = "Note";
                info.Text = report.TrimEnd();
                pct.Visible = track.Visible = false;
                f.ClientSize = new Size(f.ClientSize.Width, Math.Max(f.ClientSize.Height, info.Bottom + 100));
                done.Text = "OK";
            });
        }) { IsBackground = true }.Start();

        Application.Run(f);
    }
}

// Flat button with smooth rounded corners.
class RoundButton : Button
{
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int d = 16, w = Width - 1, h = Height - 1;
        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
        using (var brush = new SolidBrush(BackColor))
        {
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(w - d, 0, d, d, 270, 90);
            path.AddArc(w - d, h - d, d, d, 0, 90);
            path.AddArc(0, h - d, d, d, 90, 90);
            path.CloseFigure();
            g.FillPath(brush, path);
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor,
                              TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
