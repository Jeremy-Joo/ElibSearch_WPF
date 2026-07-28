using System.Text.Json;

namespace ElibSearch;

/// <summary>
/// 경기도서관 전자책(ebook.library.kr). 유일하게 공식 오픈API가 있는 곳이다.
/// 무료지만 사이트 로그인 후 인증키를 직접 발급받아야 한다 (이용안내 → 오픈API).
/// </summary>
public class GyeonggiElib : ILibrarySource
{
    private const string Api = "https://ebook.library.kr/api/open-search/ebook";

    private readonly Func<string> _serviceKey;

    public GyeonggiElib(Func<string> serviceKey) => _serviceKey = serviceKey;

    public string Name => "경기도서관";

    public string? Blocker =>
        _serviceKey().Length == 0 ? "인증키 필요 (ebook.library.kr 로그인 → 이용안내 → 오픈API)" : null;

    public async Task<(List<Ebook>, int)> SearchAsync(string keyword, SearchField field, int page, int pageSize)
    {
        var url = $"{Api}?ServiceKey={Http.Enc(_serviceKey())}" +
                  $"&searchKeyword={Http.Enc(keyword)}" +
                  $"&searchType={Code(field)}&pageNo={page}&numOfRows={pageSize}";

        using var doc = JsonDocument.Parse(await Http.Client.GetStringAsync(url));
        var root = doc.RootElement;

        if (Str(root, "resultCode") != "0")
            throw new InvalidOperationException(Str(root, "resultMsg"));

        var items = new List<Ebook>();
        if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            items.AddRange(data.EnumerateArray().Select(Parse));

        return (items, root.TryGetProperty("totalCount", out var t) && t.ValueKind == JsonValueKind.Number
            ? t.GetInt32() : -1);
    }

    // 전체 검색은 searchType을 비워 보낸다
    private static string Code(SearchField f) => f switch
    {
        SearchField.Title => "title",
        SearchField.Author => "author",
        SearchField.Publisher => "publisher",
        _ => "",
    };

    private Ebook Parse(JsonElement e) => new()
    {
        Library = Name,
        Title = Str(e, "TITLE"),
        Author = Str(e, "AUTHOR"),
        Publisher = Str(e, "PUBLISHER"),
        PublishDate = Str(e, "PUBLISH_DATE").Split(' ')[0],
        Category = string.Join(" > ",
            new[] { Str(e, "L_CATEGORY_NAME"), Str(e, "M_CATEGORY_NAME") }.Where(s => s.Length > 0)),
        Isbn = Str(e, "ISBN"),
        TypeDesc = Str(e, "OWNER_NAME"),
        CoverUrl = Str(e, "COVER_URL"),
        Url = "https://ebook.library.kr/",     // API가 상세 페이지 주소를 주지 않는다
    };

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
