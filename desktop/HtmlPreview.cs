using System.IO;
using System.Net;
using System.Text;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Gdm.Native;

// One instance per open document. No session token, host bridge or file: navigation.
internal sealed class HtmlPreview(Uri page) : IDisposable
{
    public WebView2 View { get; } = new() { AllowExternalDrop = false };
    public event Action? Ready;
    public event Action<string>? Failed;
    bool disposed;

    public async Task Load()
    {
        var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "get-design-markdown", "native-preview");
        View.CreationProperties = new CoreWebView2CreationProperties { UserDataFolder = profile };
        await View.EnsureCoreWebView2Async();
        if (disposed) return;
        var core = View.CoreWebView2;
        var settings = core.Settings;
        settings.AreHostObjectsAllowed = settings.IsWebMessageEnabled = settings.AreDevToolsEnabled = false;
        settings.AreDefaultContextMenusEnabled = settings.AreDefaultScriptDialogsEnabled = false;
        settings.IsGeneralAutofillEnabled = settings.IsPasswordAutosaveEnabled = false;
        settings.IsStatusBarEnabled = false;

        // Serve a tiny trusted parent at the same loopback origin. The HTML file itself is
        // fetched normally by the iframe, retaining the worker's CSP and response headers.
        var shell = new Uri(page, "/native-preview-frame");
        var html = "<!doctype html><html lang='vi'><meta charset='utf-8'><title>Xem trước thiết kế</title>" +
            "<style>html,body,iframe{width:100%;height:100%;border:0;margin:0;display:block}</style>" +
            $"<iframe title='Bản xem trước thiết kế' sandbox='allow-scripts' referrerpolicy='no-referrer' src='{WebUtility.HtmlEncode(page.AbsoluteUri)}'></iframe></html>";
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
        core.WebResourceRequested += (_, e) => {
            if (e.Request.Method == "GET" && e.Request.Uri == shell.AbsoluteUri && e.ResourceContext == CoreWebView2WebResourceContext.Document) {
                e.Response = core.Environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(html)), 200, "OK",
                    "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'none'; frame-src 'self'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'");
                return;
            }
            if (e.Request.Method == "GET" && Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri) &&
                ((uri == page && e.ResourceContext == CoreWebView2WebResourceContext.Document) ||
                 (uri.Scheme == "https" && uri.IsDefaultPort && ((uri.Host == "fonts.googleapis.com" && e.ResourceContext == CoreWebView2WebResourceContext.Stylesheet) ||
                  (uri.Host == "fonts.gstatic.com" && e.ResourceContext == CoreWebView2WebResourceContext.Font))))) return;
            e.Response = core.Environment.CreateWebResourceResponse(null, 403, "Forbidden", "Cache-Control: no-store");
        };
        core.NavigationStarting += (_, e) => e.Cancel = e.Uri != shell.AbsoluteUri;
        core.FrameNavigationStarting += (_, e) => e.Cancel = !Uri.TryCreate(e.Uri, UriKind.Absolute, out var frame) || frame != page;
        core.FrameCreated += (_, e) => e.Frame.NavigationCompleted += (_, done) => {
            if (disposed || done.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
            if (!done.IsSuccess || done.HttpStatusCode >= 400)
                Failed?.Invoke("Không đọc được preview.html. Hãy mở lại tài liệu hoặc phân tích lại trang.");
            else Ready?.Invoke();
        };
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.DownloadStarting += (_, e) => e.Cancel = true;
        core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
        core.LaunchingExternalUriScheme += (_, e) => e.Cancel = true;
        core.ProcessFailed += (_, _) => { if (!disposed) Failed?.Invoke("Trình xem HTML đã dừng. Hãy chuyển sang Tài liệu rồi mở lại Xem trước."); };
        core.Navigate(shell.AbsoluteUri);
    }

    public void Dispose() { disposed = true; View.Dispose(); }
}
