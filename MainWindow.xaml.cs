using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ElibSearch;

public partial class MainWindow : Window
{
    private const int PageSize = 30;

    private readonly AppState _state = AppState.Load();
    private readonly List<Ebook> _items = new();

    private List<ILibrarySource> _sources = new();
    private int _page;
    private int _total;
    private Ebook? _current;

    public MainWindow()
    {
        InitializeComponent();

        FieldCombo.ItemsSource = Fields.All;
        FieldCombo.SelectedIndex = 0;
        KeyBox.Text = _state.GyeonggiKey;
        BuildSources();
    }

    private void BuildSources()
    {
        _sources = new List<ILibrarySource> { new SeoulElib() };
        _sources.Add(new BookcubeElib("부산광역시", "busanlib.bookcube.biz"));
        _sources.AddRange(_state.BookcubeHosts.Select(h => new BookcubeElib(h.Split('.')[0], h)));
        _sources.Add(new GyeonggiElib(() => _state.GyeonggiKey));
        BuildLibraryChecks();
    }

    private void AddHost_Click(object sender, RoutedEventArgs e)
    {
        var host = HostBox.Text.Trim().Replace("https://", "").Replace("http://", "").TrimEnd('/');
        if (host.Length == 0 || _state.BookcubeHosts.Contains(host)) return;

        _state.BookcubeHosts.Add(host);
        // 방금 추가한 곳은 켜진 상태로 보여준다
        if (_state.EnabledLibraries.Count > 0) _state.EnabledLibraries.Add(host.Split('.')[0]);
        _state.Save();
        BuildSources();
        StatusText.Text = $"{host} 추가됨 — 검색해서 결과가 나오는지 확인하세요.";
    }

    private void RemoveHost_Click(object sender, RoutedEventArgs e)
    {
        var host = HostBox.Text.Trim();
        if (!_state.BookcubeHosts.Remove(host)) { StatusText.Text = "추가한 목록에 없는 주소입니다."; return; }

        _state.Save();
        BuildSources();
        StatusText.Text = $"{host} 제거됨";
    }

    // 처음 실행이면 인증키 없이 바로 되는 곳만 켜 둔다
    private void BuildLibraryChecks()
    {
        LibraryPanel.Children.Clear();
        foreach (var s in _sources)
        {
            var box = new CheckBox
            {
                Content = s.Name,
                Tag = s,
                IsEnabled = s.Blocker == null,
                ToolTip = s.Blocker,
                IsChecked = s.Blocker == null &&
                            (_state.EnabledLibraries.Count == 0 || _state.EnabledLibraries.Contains(s.Name)),
            };
            LibraryPanel.Children.Add(box);
        }
    }

    private IEnumerable<ILibrarySource> Selected() =>
        LibraryPanel.Children.OfType<CheckBox>()
            .Where(cb => cb.IsChecked == true)
            .Select(cb => (ILibrarySource)cb.Tag);

    private void SaveKey_Click(object sender, RoutedEventArgs e)
    {
        _state.GyeonggiKey = KeyBox.Text.Trim();
        _state.Save();
        BuildLibraryChecks();
        StatusText.Text = _state.GyeonggiKey.Length > 0 ? "인증키를 저장했습니다." : "인증키를 지웠습니다.";
    }

    private void Keyword_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Search_Click(sender, e);
    }

    private async void Search_Click(object sender, RoutedEventArgs e)
    {
        _items.Clear();
        _page = 0;
        _total = 0;
        await LoadPageAsync();
    }

    private async void More_Click(object sender, RoutedEventArgs e)
    {
        if (_items.Count == 0) { StatusText.Text = "먼저 검색하세요."; return; }
        await LoadPageAsync();
    }

    private async Task LoadPageAsync()
    {
        var keyword = KeywordBox.Text.Trim();
        if (keyword.Length == 0) return;

        var sources = Selected().ToList();
        if (sources.Count == 0) { StatusText.Text = "도서관을 하나 이상 선택하세요."; return; }

        var field = ((FieldOption)FieldCombo.SelectedItem).Field;
        _page++;
        StatusText.Text = "검색 중…";

        // 도서관마다 응답 속도가 달라 동시에 물어보고, 한 곳이 실패해도 나머지는 살린다
        var failed = new List<string>();
        var results = await Task.WhenAll(sources.Select(async s =>
        {
            try { return await s.SearchAsync(keyword, field, _page, PageSize); }
            catch (Exception ex)
            {
                lock (failed) failed.Add($"{s.Name}({Short(ex.Message)})");
                return (new List<Ebook>(), 0);
            }
        }));

        var added = 0;
        foreach (var (items, total) in results)
        {
            _items.AddRange(items);
            added += items.Count;
            if (total > 0) _total += total;
        }

        ResultGrid.ItemsSource = null;
        ResultGrid.ItemsSource = _items;

        if (added == 0 && _page > 1) _page--;      // 더 받을 게 없으면 페이지를 되돌린다

        var totalText = _total > 0 ? $" / 전체 {_total}권 이상" : "";
        StatusText.Text = $"{_items.Count}권{totalText}"
                          + (added == 0 ? " · 더 없음" : "")
                          + (failed.Count > 0 ? $" · 실패: {string.Join(", ", failed)}" : "");

        _state.EnabledLibraries = sources.Select(s => s.Name).ToList();
        _state.Save();
    }

    private static string Short(string msg) => msg.Length > 40 ? msg[..40] + "…" : msg;

    private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultGrid.SelectedItem is not Ebook b) return;
        _current = b;

        DTitle.Text = b.Title;
        DMeta.Text = string.Join("\n", new[]
        {
            b.Author,
            $"{b.Publisher} · {b.PublishDate}",
            string.Join(" · ", new[] { b.Library, b.TypeDesc, b.Category }.Where(s => s.Length > 0)),
            b.Isbn.Length > 0 ? $"ISBN {b.Isbn}" : "",
        }.Where(s => s.Trim().Length > 0));

        DLoan.Text = string.Join(" · ", new[]
        {
            b.Availability,
            b.LoanCnt > 0 ? $"누적 대출 {b.LoanCnt}회" : "",
        }.Where(s => s.Length > 0));

        DInfo.Text = string.IsNullOrWhiteSpace(b.Info) ? "(책소개 없음)" : b.Info;
        DCover.Source = LoadCover(b.CoverUrl);
    }

    // 표지가 없는 책도 있으므로 실패는 조용히 넘긴다
    private static BitmapImage? LoadCover(string url)
    {
        if (string.IsNullOrEmpty(url)) return null;
        try
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.UriSource = new Uri(url, UriKind.Absolute);
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            return img;
        }
        catch { return null; }
    }

    private void OpenBrowser_Click(object sender, RoutedEventArgs e)
    {
        if (_current is Ebook b && b.Url.Length > 0)
            Process.Start(new ProcessStartInfo(b.Url) { UseShellExecute = true });
    }
}
