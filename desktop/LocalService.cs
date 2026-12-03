using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace Gdm.Native;

// The private stdin pipe belongs to this window. Closing it releases the Python worker.
internal sealed class LocalService : IDisposable
{
    readonly HttpClient client = new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(25) };
    Process? worker;
    public async Task Connect(CancellationToken token)
    {
        var folder = AppContext.BaseDirectory;
        var bundled = Path.Combine(folder, "Get-Design-Markdown.exe");
        var start = new ProcessStartInfo { WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 };
        if (File.Exists(bundled))
        {
            start.FileName = bundled;
            start.ArgumentList.Add("--native-worker");
        }
        else
        {
            // Developer publish: dist/native-preview next to the checked-out source tree.
            var root = Directory.GetParent(folder.TrimEnd(Path.DirectorySeparatorChar))?.Parent?.FullName;
            var python = Path.Combine(root ?? folder, ".venv", "Scripts", "python.exe");
            if (root == null || !File.Exists(Path.Combine(root, "desktop", "Native.csproj")) || !File.Exists(python))
                throw new InvalidOperationException("Thiếu bộ phân tích. Hãy giải nén đầy đủ gói Windows rồi mở lại.");
            start.WorkingDirectory = root; start.FileName = python;
            foreach (var arg in new[] { "-I", "-X", "utf8", "-m", "get_design_markdown.ui.native_worker" }) start.ArgumentList.Add(arg);
        }
        worker = Process.Start(start) ?? throw new InvalidOperationException("Không khởi động được bộ phân tích.");
        worker.BeginErrorReadLine();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(25));
        var hello = await worker.StandardOutput.ReadLineAsync(deadline.Token);
        if (!Uri.TryCreate(hello, UriKind.Absolute, out var addr) || addr.Scheme != "http" || addr.Host != "127.0.0.1" || !addr.Fragment.StartsWith("#token=", StringComparison.Ordinal))
            throw new InvalidOperationException("Không kết nối được bộ phân tích Python. Kiểm tra môi trường .venv của dự án.");
        // Continue draining progress without retaining the entire session's output.
        _ = worker.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
        client.BaseAddress = new Uri(addr.GetLeftPart(UriPartial.Authority));
        client.DefaultRequestHeaders.Add("X-GDM-Token", addr.Fragment[7..]);
        await Request("health", token);
    }

    public async Task<JsonNode> Request(string api, CancellationToken token, object? post = null)
    {
        using var message = new HttpRequestMessage(post == null ? HttpMethod.Get : HttpMethod.Post, "/api/" + api);
        if (post != null) message.Content = new StringContent(JsonSerializer.Serialize(post), Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(message, token);
        var result = JsonNode.Parse(await response.Content.ReadAsStringAsync(token));
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException((result?["error"]?["message"]?.ToString() ?? "Không đọc được kết quả.") + " " + result?["error"]?["hint"]);
        return result ?? throw new InvalidDataException("Không nhận được dữ liệu từ bộ phân tích.");
    }

    Uri FileUri(string? path)
    {
        if (path == null || !path.StartsWith("/files/", StringComparison.Ordinal) || client.BaseAddress == null)
            throw new InvalidDataException("Đường dẫn tệp không hợp lệ.");
        var url = new Uri(client.BaseAddress, path);
        if (!client.BaseAddress.IsBaseOf(url) || !url.AbsolutePath.StartsWith("/files/", StringComparison.Ordinal))
            throw new InvalidDataException("Tệp không thuộc phiên làm việc này.");
        return url;
    }

    public Uri PreviewUri(string site, string path)
    {
        if (path != $"/files/{Uri.EscapeDataString(site)}/preview.html" || site.IndexOfAny(['/', '\\']) >= 0 || site is "." or "..")
            throw new InvalidDataException("Bản xem trước không thuộc tài liệu đang chọn.");
        return FileUri(path);
    }

    public void OpenFile(string? path) => Process.Start(new ProcessStartInfo(FileUri(path).AbsoluteUri) { UseShellExecute = true });

    public void Dispose()
    {
        client.Dispose();
        if (worker is null) return;
        worker.StandardInput.Close();
        worker.Dispose();
    }
}
