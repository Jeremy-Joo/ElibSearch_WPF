using System.Text.Json;

namespace ElibSearch;

/// <summary>
/// 서울도서관 전자도서관(elib.seoul.go.kr).
/// 사이트가 목록을 그릴 때 쓰는 JSON API를 그대로 호출한다 — 인증키·로그인 없이 응답한다.
/// </summary>
public class SeoulElib : ILibrarySource
{
    public string Name => "서울도서관";
    public string? Blocker => null;

    public async Task<(List<Ebook>, int)> SearchAsync(string keyword, SearchField field, int page, int pageSize)
    {
        var url = "https://elib.seoul.go.kr/api/contents/search?libCode=&contentType=EB" +
                  $"&searchKeyword={Http.Enc(keyword)}&searchOption={Code(field)}&sortOption=5" +
                  "&innerSearchYN=N&innerKeyword=" +
                  $"&currentCount={page}&pageCount={pageSize}" +
                  "&loanable=&isTotal=N&showType=A&searchCombine=N";

        using var doc = JsonDocument.Parse(await Http.Client.GetStringAsync(url));
        var root = doc.RootElement;

        var items = new List<Ebook>();
        if (root.TryGetProperty("ContentDataList", out var list))
            items.AddRange(list.EnumerateArray().Select(Parse));

        return (items, Int(root, "totalCount"));
    }

    private static string Code(SearchField f) => f switch
    {
        SearchField.Title => "1",
        SearchField.Author => "2",
        SearchField.Publisher => "3",
        _ => "4",
    };

    private Ebook Parse(JsonElement e) => new()
    {
        Library = Name,
        Title = Str(e, "title"),
        Author = Str(e, "author"),
        Publisher = Str(e, "publisher"),
        PublishDate = Str(e, "publishDate"),
        TypeDesc = Str(e, "contentsTypeDesc"),
        Isbn = Str(e, "isbn"),
        Info = Str(e, "contentsInfo"),
        CoverUrl = Str(e, "coverMSizeUrl"),
        LoanCnt = Int(e, "loanCnt"),
        Copies = Int(e, "b2bCopys"),
        CurrentLoan = Int(e, "currentLoanCount"),
        Reserve = Int(e, "currentResvCount"),
        Url = $"https://elib.seoul.go.kr/contents/detail.do?no={Str(e, "contentsKey")}",
    };

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    // totalCount는 문자열로, 나머지 수치는 숫자로 온다
    private static int Int(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return 0;
        return v.ValueKind switch
        {
            JsonValueKind.Number => v.GetInt32(),
            JsonValueKind.String => int.TryParse(v.GetString(), out var n) ? n : 0,
            _ => 0,
        };
    }
}
