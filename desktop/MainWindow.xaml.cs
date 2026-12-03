using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Gdm.Native;

public partial class MainWindow : Window
{
    readonly LocalService service = new();
    readonly CancellationTokenSource lifetime = new();
    CancellationToken Token => lifetime.Token;
    string? job, site;
    JsonArray history = new();
    JsonNode? result;
    HtmlPreview? preview;
    MarkdownReader? document;
    string markdown = "";
    bool busy, syncingList, compactLibrary;
    int navigation;
    public sealed record LibraryDoc(string Site, string Name) { public override string ToString() => Site; }
    static Visibility Visible(bool on) => on ? Visibility.Visible : Visibility.Collapsed;

    public MainWindow() { InitializeComponent(); Pages.ItemsSource = Enumerable.Range(0, 11); Pages.SelectedIndex = Lang.SelectedIndex = 0; }
    async Task Guard(Func<Task> action)
    {
        try { await action(); }
        catch (Exception) when (Token.IsCancellationRequested) { }
        catch (Exception e) { Error(e is InvalidOperationException ? e.Message : "Không hoàn tất được thao tác. Hãy kiểm tra kết nối với bộ phân tích hoặc mở lại ứng dụng."); }
    }
    void Error(string text)
    {
        if (Reader.IsVisible) ReaderMessage.Text = text;
        else { HomeMessage.Text = text; HomeMessage.Visibility = Visible(text.Length > 0); }
    }
    async void LoadedWindow(object sender, RoutedEventArgs e)
    {
        Address.Focus(); OptionsButton.IsEnabled = RootFolder.IsEnabled = false;
        await Guard(async () => {
            await service.Connect(Token);
            var data = (await service.Request("settings", Token))["settings"]!;
            Pages.SelectedIndex = data["pages"]!.GetValue<int>(); Lang.SelectedIndex = (string?)data["lang"] == "vi" ? 1 : 0;
            Dark.IsChecked = (bool?)data["dark"];
            Analyze.IsEnabled = OptionsButton.IsEnabled = RootFolder.IsEnabled = true;
            await RefreshHistory();
        });
    }
    async Task RefreshHistory() { history = (await service.Request("history", Token))["entries"]!.AsArray(); DrawHistory(); }
    void DrawHistory()
    {
        string query = Search.Text.Trim();
        var matches = history.Where(h => (bool?)h?["has_design"] == true)
            .Select(h => new LibraryDoc((string)h!["site"]!, (string?)h["name"] ?? ""))
            .Where(d => d.Site.Contains(query, StringComparison.OrdinalIgnoreCase) || d.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();
        syncingList = true;
        try {
            Documents.ItemsSource = matches;
            Documents.SelectedItem = matches.FirstOrDefault(d => d.Site == site);
        } finally { syncingList = false; }
        EmptyLibrary.Text = query.Length == 0 ? "Các tài liệu đã tạo sẽ xuất hiện ở đây." : "Không có tài liệu phù hợp.";
        EmptyLibrary.Visibility = Visible(matches.Count == 0);
    }
    void FilterChanged(object sender, TextChangedEventArgs e) {
        if (SearchHint == null || Documents == null) return;
        SearchHint.Visibility = Visible(Search.Text.Length == 0); DrawHistory();
    }
    async void DocumentSelected(object sender, SelectionChangedEventArgs e) {
        if (syncingList || busy || Documents.SelectedItem is not LibraryDoc doc) return;
        await Guard(() => OpenDocument(doc.Site));
    }
    void LibraryClick(object sender, RoutedEventArgs e) {
        compactLibrary = true; ArrangeWorkspace();
        if (ActualWidth < 820) Documents.SelectedIndex = -1;
        Search.Focus(); Search.SelectAll();
    }
    void LayoutChanged(object sender, SizeChangedEventArgs e) { if (LibraryPane != null && WorkArea != null) ArrangeWorkspace(); }
    void ArrangeWorkspace() {
        bool compact = ActualWidth < 820, listing = compact && compactLibrary;
        LibraryColumn.Width = new GridLength(compact ? 0 : ActualWidth < 1000 ? 204 : 244);
        Grid.SetColumn(LibraryPane, listing ? 2 : 1); LibraryPane.Visibility = Visible(!compact || listing);
        WorkArea.Visibility = Visible(!listing);
        NewRail.SetResourceReference(BackgroundProperty, Home.Visibility == Visibility.Visible && !listing ? "ActiveSurface" : "Desk");
        LibraryRail.SetResourceReference(BackgroundProperty, Reader.Visibility == Visibility.Visible || listing ? "ActiveSurface" : "Desk");
    }
    void ThemeClick(object sender, RoutedEventArgs e) {
        var app = (App)Application.Current; var menu = Menu(ThemeButton);
        foreach (var (name, mode) in new (string, bool?)[] { ("Theo Windows", null), ("Sáng", false), ("Tối", true) }) {
            var item = Item(name, () => app.SelectTheme(mode)); item.IsCheckable = true; item.IsChecked = app.DarkOverride == mode; menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }
    void AddressChanged(object sender, TextChangedEventArgs e) { if (Placeholder != null) Placeholder.Visibility = Visible(Address.Text.Length == 0); }
    void AddressKey(object sender, KeyEventArgs e) { if (e.Key == Key.Enter && Analyze.IsEnabled) { e.Handled = true; AnalyzeClick(sender, e); } }
    void OptionsClick(object sender, RoutedEventArgs e) => Options.Visibility = Visible(!Options.IsVisible);
    void LogClick(object sender, RoutedEventArgs e) { Log.Visibility = Visible(!Log.IsVisible); LogButton.Content = Log.IsVisible ? "Ẩn chi tiết" : "Xem chi tiết"; }
    async void RootClick(object sender, RoutedEventArgs e) => await Guard(async () => { await service.Request("open-folder", Token, new { }); });
    void SetBusy(bool running)
    {
        Deliverables.Visibility = Visible(!running);
        busy = running; Analyze.IsEnabled = Address.IsEnabled = OptionsButton.IsEnabled = Options.IsEnabled = LibraryRail.IsEnabled = Documents.IsEnabled = !running; Running.Visibility = Visible(running);
    }
    async void AnalyzeClick(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        string url = Address.Text.Trim(); if (url.Length == 0) { Error("Nhập địa chỉ trang web, ví dụ stripe.com."); Address.Focus(); return; }
        Error(""); SetBusy(true); Phase.Text = "Đang mở trang…"; Meter.IsIndeterminate = true; Cancel.IsEnabled = false;
        Log.Clear(); Log.Visibility = Visibility.Collapsed; LogButton.Content = "Xem chi tiết";
        try { await Guard(async () => {
            var response = await service.Request("jobs", Token, new { url, pages = Pages.SelectedIndex, dark = Dark.IsChecked == true, lang = Lang.SelectedIndex == 1 ? "vi" : "en" });
            job = (string)response["job"]!["id"]!; Cancel.IsEnabled = true; int since = 0;
            while (!Token.IsCancellationRequested) {
                var state = (await service.Request($"jobs/{Uri.EscapeDataString(job)}?since={since}", Token))["job"]!;
                int step = (int?)state["step"] ?? 0; Meter.IsIndeterminate = step == 0; Meter.Value = step;
                foreach (var entry in state["events"]!.AsArray()) {
                    since = (int)entry!["seq"]!; string msg = (string?)entry["message"] ?? "";
                    if (msg.Length > 0) { Phase.Text = msg; Log.AppendText(msg + Environment.NewLine); }
                }
                Log.ScrollToEnd(); string status = (string)state["status"]!;
                if (status == "succeeded") { await RefreshHistory(); await OpenDocument((string)state["site"]!); return; }
                if (status == "cancelled") { Error("Đã hủy phân tích. Bạn có thể nhập địa chỉ khác."); return; }
                if (status == "failed") { Error($"{state["error"]?["message"]} {state["error"]?["hint"]}"); return; }
                await Task.Delay(450, Token);
            }
        }); } finally { job = null; SetBusy(false); }
    }
    async void CancelClick(object sender, RoutedEventArgs e) { if (job == null) return; Cancel.IsEnabled = false; await Guard(async () => { await service.Request($"jobs/{Uri.EscapeDataString(job)}/cancel", Token, new { }); Phase.Text = "Đang hủy…"; }); }
    async Task OpenDocument(string id)
    {
        int request = ++navigation;
        var data = await service.Request("results/" + Uri.EscapeDataString(id), Token);
        if (request != navigation) return;
        var text = (string?)data["design"]?["markdown"] ?? throw new InvalidOperationException("Lượt phân tích này chưa có DESIGN.md.");
        ClosePreview(); TextTab.IsChecked = true;
        site = id; result = data; markdown = text; document = new MarkdownReader(text); DocumentView.Document = document.Document;
        DocTitle.Text = id; Title = $"{id} — DESIGN.md"; ReaderMessage.Text = data["warnings"] is JsonArray w && w.Count > 0 ? $"Có {w.Count} ghi chú trong Tệp và công cụ." : "";
        Home.Visibility = Visibility.Collapsed; Reader.Visibility = Visibility.Visible; compactLibrary = false; ArrangeWorkspace(); DrawHistory(); DocumentView.Focus();
    }
    void ClosePreview()
    {
        var old = preview; preview = null;
        PreviewHost.Children.Clear(); old?.Dispose();
    }
    async void ReaderTabChanged(object sender, RoutedEventArgs e)
    {
        if (PreviewPane == null) return;
        bool show = PreviewTab.IsChecked == true;
        DocumentView.Visibility = Contents.Visibility = Visible(!show);
        PreviewPane.Visibility = Visible(show);
        if (!show || preview != null || site == null) return;
        string? path = (string?)result?["preview_url"];
        PreviewStatus.Text = path == null ? "Lượt phân tích này chưa có preview.html." : "Đang mở bản xem trước…";
        OpenOutside.Visibility = Visibility.Collapsed;
        if (path == null) return;
        int request = navigation;
        HtmlPreview? active = null;
        void Fail(string message) {
            if (request != navigation || preview != active || lifetime.IsCancellationRequested) return;
            ClosePreview(); PreviewStatus.Text = message; OpenOutside.Visibility = Visibility.Visible;
        }
        try {
            active = preview = new HtmlPreview(service.PreviewUri(site, path));
            active.Ready += () => { if (preview == active) PreviewStatus.Text = ""; };
            active.Failed += message => Dispatcher.BeginInvoke(() => Fail(message));
            PreviewHost.Children.Add(active.View);
            await active.Load();
        } catch (Exception) {
            Fail("Không mở được trình xem HTML. Hãy kiểm tra Microsoft Edge WebView2 Runtime hoặc mở trong trình duyệt.");
        }
    }
    async void OpenOutsideClick(object sender, RoutedEventArgs e) => await Guard(() => { service.OpenFile((string?)result?["preview_url"]); return Task.CompletedTask; });
    void BackClick(object sender, RoutedEventArgs e) { navigation++; ClosePreview(); TextTab.IsChecked = true; site = null; compactLibrary = false; Reader.Visibility = Visibility.Collapsed; Home.Visibility = Visibility.Visible; Title = "Get Design Markdown"; ArrangeWorkspace(); DrawHistory(); Address.Focus(); Address.SelectAll(); }
    void CopyClick(object sender, RoutedEventArgs e) { try { Clipboard.SetText(markdown); ReaderMessage.Text = "Đã sao chép DESIGN.md."; } catch (System.Runtime.InteropServices.ExternalException) { ReaderMessage.Text = "Clipboard đang bận. Hãy thử lại."; } }
    static ContextMenu Menu(Button b) => new() { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
    static MenuItem Item(string name, Action action) { var i = new MenuItem { Header = name.Replace("_", "__") }; i.Click += (_,_) => action(); return i; }
    void ContentsClick(object sender, RoutedEventArgs e) { if (document == null) return; var menu = Menu(Contents); foreach (var (name,p) in document.Sections) menu.Items.Add(Item(name, () => p.BringIntoView())); menu.IsOpen = true; }
    void ShowText(string title, string body)
    {
        var box = new TextBox { Text = body, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(18), FontSize = 14 };
        new Window { Owner = this, Title = title, Width = 570, Height = 440, MinWidth = 320, MinHeight = 240, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = box }.ShowDialog();
    }
    void ToolsClick(object sender, RoutedEventArgs e)
    {
        if (result == null || site == null) return;
        var menu = Menu(Tools); string id = site;
        void File(ItemCollection items, string title, string? path) { if (path != null) items.Add(Item(title, async () => await Guard(() => { service.OpenFile(path); return Task.CompletedTask; }))); }
        File(menu.Items, "Mở bản xem trước trong trình duyệt", (string?)result["preview_url"]);
        var shots = new MenuItem { Header = "Ảnh chụp" }; foreach (var s in result["screenshots"]!.AsArray()) File(shots.Items, (string?)s?["path"] ?? "Ảnh", (string?)s?["url"]); if (shots.Items.Count > 0) menu.Items.Add(shots);
        menu.Items.Add(Item("Mở thư mục tệp kết quả", async () => await Guard(async () => { await service.Request("open-folder", Token, new { site = id }); })));
        menu.Items.Add(Item("Dùng với AI", () => ShowText("Dùng với AI", "Sao chép DESIGN.md hoặc đính kèm tệp này cho trợ lý AI, rồi mô tả giao diện bạn muốn dựng. Chỉ tham khảo phong cách; không sao chép logo hay tài sản của trang nguồn.")));
        menu.Items.Add(Item("Xem Markdown gốc", () => ShowText("DESIGN.md", markdown)));
        if (result["warnings"] is JsonArray warnings && warnings.Count > 0) menu.Items.Add(Item("Ghi chú phân tích", () => ShowText("Ghi chú phân tích", string.Join("\n\n", warnings.Select(w => "• " + w)))));
        menu.IsOpen = true;
    }
    void Keys(object sender, KeyEventArgs e)
    {
        if (!busy && e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; LibraryClick(sender,e); }
        else if (Reader.IsVisible && e.KeyboardDevice.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.C) { e.Handled = true; CopyClick(sender,e); }
        else if (Reader.IsVisible && Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.Left) { e.Handled = true; BackClick(sender,e); }
        else if (!busy && e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; BackClick(sender,e); }
    }
    void ClosedWindow(object? sender, EventArgs e) { lifetime.Cancel(); ClosePreview(); service.Dispose(); }
}
