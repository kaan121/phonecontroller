using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace PhoneBox.Agent;

/// <summary>The settings page in the agent's own window (WebView2), so it never opens in a browser. Windows only.</summary>
public sealed class SettingsWindow : Form
{
    private static SettingsWindow? _open;
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };

    private SettingsWindow(string url)
    {
        Text = "PhoneBox";
        ClientSize = new Size(1280, 860);
        StartPosition = FormStartPosition.CenterScreen;
        if (AppPaths.Resource("phonebox.ico") is { } s)
        {
            using (s) Icon = new Icon(s);
        }
        Controls.Add(_web);
        Load += async (_, _) => await StartAsync(url);
    }

    private async Task StartAsync(string url)
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppPaths.ConfigDir, "webview2"));
            await _web.EnsureCoreWebView2Async(env);
            _web.CoreWebView2.Navigate(url);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show("PhoneBox needs the Microsoft Edge WebView2 Runtime to show its settings.\n" +
                "Install it from https://developer.microsoft.com/microsoft-edge/webview2/ and open the settings again.",
                "PhoneBox", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }

    /// <summary>Opens the window on the calling UI thread, or brings the open one to the front.</summary>
    public static void Open(string url)
    {
        if (_open is { IsDisposed: false } w)
        {
            if (w.WindowState == FormWindowState.Minimized) w.WindowState = FormWindowState.Normal;
            w.Activate();
            return;
        }
        _open = new SettingsWindow(url);
        _open.FormClosed += (_, _) => _open = null;
        _open.Show();
    }

    /// <summary>For a second start of the agent: its own window and message loop, until the window is closed.</summary>
    public static void RunStandalone(string url)
    {
        var thread = new Thread(() =>
        {
            Application.EnableVisualStyles();
            Application.Run(new SettingsWindow(url));
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
    }
}
