using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OverlayLock;

public class Form1 : Form
{
    private readonly System.Windows.Forms.Timer _timer;
    private readonly string _jadwalFile;
    private Label _statusLabel = null!;
    private Panel _buttonPanel = null!;

    private const int ModAlt = 0x1;
    private const int ModWin = 0x8;
    private const int WmHotKey = 0x0312;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public Form1()
    {
        _jadwalFile = Path.Combine(Application.StartupPath, "jadwal.txt");

        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.Black;

        _statusLabel = new Label
        {
            Text = "KOMPUTER TIDAK DAPAT DIGUNAKAN",
            ForeColor = Color.White,
            Font = new Font("Arial", 24, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false
        };

        var btnShutdown = new Button
        {
            Text = "Shutdown",
            Font = new Font("Arial", 14, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(180, 0, 0),
            FlatStyle = FlatStyle.Flat,
            Size = new Size(160, 50),
            Margin = new Padding(10)
        };
        btnShutdown.FlatAppearance.BorderSize = 0;
        btnShutdown.Click += BtnShutdown_Click;

        var btnRestart = new Button
        {
            Text = "Restart",
            Font = new Font("Arial", 14, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(0, 100, 180),
            FlatStyle = FlatStyle.Flat,
            Size = new Size(160, 50),
            Margin = new Padding(10)
        };
        btnRestart.FlatAppearance.BorderSize = 0;
        btnRestart.Click += BtnRestart_Click;

        _buttonPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 80,
            BackColor = Color.Black,
            Padding = new Padding(0, 10, 0, 10)
        };

        var flowLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = false,
        };
        flowLayout.Controls.Add(btnShutdown);
        flowLayout.Controls.Add(btnRestart);

        // Center the flowLayout content
        flowLayout.Padding = new Padding(
            (Screen.PrimaryScreen?.WorkingArea.Width ?? 1920) / 2 - 180, 0, 0, 0);

        _buttonPanel.Controls.Add(flowLayout);

        Controls.Add(_statusLabel);
        Controls.Add(_buttonPanel);

        _timer = new System.Windows.Forms.Timer
        {
            Interval = 1000
        };
        _timer.Tick += TimerTick;
        _timer.Start();

        UpdateOverlay();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        RegisterHotKey(Handle, 1, ModAlt, (uint)Keys.F4);
        RegisterHotKey(Handle, 2, ModAlt, (uint)Keys.Tab);
        RegisterHotKey(Handle, 3, ModWin, (uint)Keys.LWin);
        RegisterHotKey(Handle, 4, ModWin, (uint)Keys.RWin);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotKey)
        {
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        e.Cancel = true;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Alt | Keys.F4))
        {
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Tick -= TimerTick;
            _timer.Dispose();
        }

        UnregisterHotKey(Handle, 1);
        UnregisterHotKey(Handle, 2);
        UnregisterHotKey(Handle, 3);
        UnregisterHotKey(Handle, 4);

        base.Dispose(disposing);
    }

    private void TimerTick(object? sender, EventArgs e)
    {
        UpdateOverlay();
    }

    private void UpdateOverlay()
    {
        string[]? lines = null;
        if (File.Exists(_jadwalFile))
        {
            try { lines = File.ReadAllLines(_jadwalFile); }
            catch { }
        }

        if (BolehAkses(lines))
        {
            Hide();
        }
        else
        {
            Show();
            TopMost = true;
            WindowState = FormWindowState.Maximized;
            
            // Update label dengan jadwal + countdown
            var nextSchedule = FindNextAccessSchedule(lines);
            if (nextSchedule.HasValue)
            {
                var countdown = GetCountdownText(nextSchedule.Value);
                var dateStr = nextSchedule.Value.ToString("dd MMMM yyyy");
                _statusLabel.Text = $"KOMPUTER TIDAK DAPAT DIGUNAKAN{Environment.NewLine}{Environment.NewLine}Jadwal komputer terbuka pada tanggal:{Environment.NewLine}{dateStr}{Environment.NewLine}{Environment.NewLine}Sisa waktu:{Environment.NewLine}{countdown}";
            }
            else
            {
                _statusLabel.Text = $"KOMPUTER TIDAK DAPAT DIGUNAKAN{Environment.NewLine}{Environment.NewLine}Tidak ada jadwal akses yang terjadwal";
            }
        }
    }

    private bool BolehAkses(string[]? lines)
    {
        if (lines == null)
        {
            return false;
        }

        var now = DateTime.Now;
        var hari = HariIndonesia(now.DayOfWeek);
        var currentTime = ParseHHMM(now.ToString("HHmm"));

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3)
            {
                continue;
            }

            var target = parts[0];
            var start = parts[1];
            var end = parts[2];

            if (!IsTimeTokenValid(start, out var startTime) || !IsTimeTokenValid(end, out var endTime))
            {
                continue;
            }

            if (target == now.ToString("yyyyMMdd") || target.Equals(hari, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTime >= startTime && currentTime <= endTime)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int ParseHHMM(string hhmm)
    {
        if (int.TryParse(hhmm, out var value))
        {
            return value;
        }

        return -1;
    }

    private static bool IsTimeTokenValid(string token, out int hhmm)
    {
        hhmm = -1;
        if (token.Length != 4 || !int.TryParse(token, out var parsed))
        {
            return false;
        }

        var hour = parsed / 100;
        var minute = parsed % 100;
        if (hour < 0 || hour > 23 || minute < 0 || minute > 59)
        {
            return false;
        }

        hhmm = parsed;
        return true;
    }

    private static string HariIndonesia(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => "Senin",
            DayOfWeek.Tuesday => "Selasa",
            DayOfWeek.Wednesday => "Rabu",
            DayOfWeek.Thursday => "Kamis",
            DayOfWeek.Friday => "Jumat",
            DayOfWeek.Saturday => "Sabtu",
            _ => "Minggu"
        };
    }

    private DateTime? FindNextAccessSchedule(string[]? lines)
    {
        if (lines == null)
        {
            return null;
        }

        var now = DateTime.Now;
        DateTime? nextAccessTime = null;

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3)
            {
                continue;
            }

            var target = parts[0];
            var start = parts[1];
            var end = parts[2];

            if (!IsTimeTokenValid(start, out var startTime))
            {
                continue;
            }

            // Check if target is a date (YYYYMMDD format)
            if (target.Length == 8 && int.TryParse(target, out var dateNum))
            {
                if (DateTime.TryParseExact(target, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var targetDate))
                {
                    if (targetDate >= now.Date)
                    {
                        var accessTime = targetDate.AddHours(startTime / 100).AddMinutes(startTime % 100);
                        if (accessTime >= now && (nextAccessTime == null || accessTime < nextAccessTime))
                        {
                            nextAccessTime = accessTime;
                        }
                    }
                }
            }
            else
            {
                // Check if target is a day name - check next 2 weeks
                for (int dayOffset = 0; dayOffset < 14; dayOffset++)
                {
                    var checkDate = now.Date.AddDays(dayOffset);
                    var checkDay = HariIndonesia(checkDate.DayOfWeek);

                    if (checkDay.Equals(target, StringComparison.OrdinalIgnoreCase))
                    {
                        var accessTime = checkDate.AddHours(startTime / 100).AddMinutes(startTime % 100);
                        if (accessTime >= now && (nextAccessTime == null || accessTime < nextAccessTime))
                        {
                            nextAccessTime = accessTime;
                        }
                    }
                }
            }
        }

        return nextAccessTime;
    }

    private static string GetCountdownText(DateTime nextAccessTime)
    {
        var now = DateTime.Now;
        var timeSpan = nextAccessTime - now;

        if (timeSpan.TotalSeconds <= 0)
        {
            return "0 hari 0 jam 0 menit 0 detik";
        }

        var days = (int)timeSpan.TotalDays;
        var hours = timeSpan.Hours;
        var minutes = timeSpan.Minutes;
        var seconds = timeSpan.Seconds;

        return $"{days} hari {hours} jam {minutes} menit {seconds} detik";
    }

    private void BtnShutdown_Click(object? sender, EventArgs e)
    {
        var result = MessageBox.Show(
            "Yakin ingin mematikan komputer?",
            "Konfirmasi Shutdown",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (result == DialogResult.Yes)
        {
            Process.Start("shutdown", "/s /t 0");
        }
    }

    private void BtnRestart_Click(object? sender, EventArgs e)
    {
        var result = MessageBox.Show(
            "Yakin ingin me-restart komputer?",
            "Konfirmasi Restart",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (result == DialogResult.Yes)        
        {
            Process.Start("shutdown", "/r /t 0");
        }
    }
}
