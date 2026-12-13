// Image Viewer 실행기: exe가 있는 폴더를 localhost로 열고 앱 창을 띄움. 트레이 아이콘 → 종료.
// 빌드: src\build.bat
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading;
using System.Windows.Forms;

class Program
{
    const int PORT = 8765; // 바꾸면 설치된 웹앱/저장된 캐시와 주소가 달라짐
    static readonly string Url = "http://localhost:" + PORT + "/index.html";
    static readonly Dictionary<string, string> Types = new Dictionary<string, string> {
        { ".html", "text/html; charset=utf-8" }, { ".js", "application/javascript; charset=utf-8" },
        { ".json", "application/json" }, { ".png", "image/png" }, { ".ico", "image/x-icon" }
    };

    [STAThread]
    static void Main()
    {
        string root = AppDomain.CurrentDomain.BaseDirectory; // 끝에 \ 포함
        if (!File.Exists(Path.Combine(root, "index.html")))
        {
            MessageBox.Show("index.html이 exe와 같은 폴더에 있어야 합니다.", "Image Viewer");
            return;
        }
        var http = new HttpListener();
        http.Prefixes.Add("http://localhost:" + PORT + "/");
        try { http.Start(); }
        catch (HttpListenerException) { Open(); return; } // 이미 실행 중이면 창만 띄움

        new Thread(() => Serve(http, root)) { IsBackground = true }.Start();
        Open();

        var tray = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath), Text = "Image Viewer (실행 중)", Visible = true };
        var menu = new ContextMenuStrip();
        menu.Items.Add("열기", null, (s, e) => Open());
        menu.Items.Add("종료", null, (s, e) => { tray.Visible = false; Application.Exit(); });
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (s, e) => Open();
        Application.Run();
        http.Stop();
    }

    static void Open()
    {
        foreach (var exe in new[] { "msedge", "chrome" })
        {
            try { Process.Start(new ProcessStartInfo(exe, "--app=" + Url) { UseShellExecute = true }); return; }
            catch { }
        }
        Process.Start(Url); // 기본 브라우저
    }

    static void Serve(HttpListener http, string root)
    {
        while (true)
        {
            HttpListenerContext c;
            try { c = http.GetContext(); } catch { return; }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string rel = Uri.UnescapeDataString(c.Request.Url.AbsolutePath).TrimStart('/');
                    if (rel == "") rel = "index.html";
                    string path = Path.GetFullPath(Path.Combine(root, rel));
                    // 폴더 밖 파일 접근 차단
                    if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
                    {
                        c.Response.StatusCode = 404;
                        return;
                    }
                    string type;
                    c.Response.ContentType = Types.TryGetValue(Path.GetExtension(path).ToLowerInvariant(), out type) ? type : "application/octet-stream";
                    c.Response.AddHeader("Cache-Control", "no-cache");
                    byte[] b = File.ReadAllBytes(path);
                    c.Response.ContentLength64 = b.Length;
                    c.Response.OutputStream.Write(b, 0, b.Length);
                }
                catch { c.Response.StatusCode = 500; }
                finally { try { c.Response.Close(); } catch { } }
            });
        }
    }
}
