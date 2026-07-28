using System.Net;
using System.Text.RegularExpressions;

namespace ElibSearch;

/// <summary>
/// 북큐브 FxLibrary 기반 전자도서관. 여러 도서관이 같은 화면을 쓰므로 호스트만 바꾸면 그대로 붙는다.
/// JSON API가 없어 검색 결과 HTML을 파싱한다.
/// </summary>
public class BookcubeElib : ILibrarySource
{
    private readonly string _host;

    public BookcubeElib(string name, string host)
    {
        Name = name;
        _host = host;
    }

    public string Name { get; }
    public string? Blocker => null;

    /// <summary>이 사이트는 전체 건수를 알려주지 않아 Total은 -1로 돌려준다.</summary>
    public async Task<(List<Ebook>, int)> SearchAsync(string keyword, SearchField field, int page, int pageSize)
    {
        // searchoption 3 = 통합검색, 1 = 필드 지정. keyoption2로 어떤 필드인지 고른다.
        var opt = field == SearchField.All ? "3" : "1";
        var url = $"https://{_host}/FxLibrary/product/list/?searchType=search&category=book" +
                  $"&searchoption={opt}&keyoption2={Code(field)}&sort=" +
                  $"&itemCount={pageSize}&page={page}&keyword={Http.Enc(keyword)}";

        var html = await Http.Client.GetStringAsync(url);

        // 목록형·그리드형이 같은 책을 두 번 그리므로 상품번호로 중복을 걷어낸다
        var seen = new HashSet<string>();
        var items = new List<Ebook>();
        foreach (var block in html.Split("<li class=\"item\"").Skip(1))
        {
            var id = Match(block, @"goView\('(\d+)'");
            if (id.Length == 0 || !seen.Add(id)) continue;
            items.Add(Parse(block, id));
        }
        return (items, -1);
    }

    private static string Code(SearchField f) => f switch
    {
        SearchField.Title => "1",
        SearchField.Author => "2",
        SearchField.Publisher => "3",
        _ => "0",
    };

    private Ebook Parse(string b, string id) => new()
    {
        Library = Name,
        Title = Decode(Match(b, @"<div class=""subject""><a[^>]*>([^<]*)")),
        // 저자·출판사 링크는 keyoption2 값으로 구분된다 (2=저자, 3=출판사)
        Author = Decode(Match(b, @"keyoption2=2[^""]*""[^>]*>([^<]*)")),
        Publisher = Decode(Match(b, @"keyoption2=3[^""]*""[^>]*>([^<]*)")),
        PublishDate = Match(b, @"<li>(\d{4}-\d{2}-\d{2})</li>"),
        Category = Decode(Match(b, @"<div class=""category"">[^<]*<span>\[([^\]]*)\]")),
        CoverUrl = Match(b, @"<img src=""([^""]+)"""),
        State = Decode(Match(b, @"<span class=""state_[^""]*"">([^<]*)")),
        CurrentLoan = Num(b, @"<strong>대출\s*(\d+)</strong>"),
        LoanCnt = Num(b, @"누적대출\s*(\d+)"),
        Info = Collapse(Decode(StripTags(Match(b, @"<div class=""i3"">(.*?)</div>", RegexOptions.Singleline)))),
        Url = $"https://{_host}/FxLibrary/product/view/?id={id}&category=book",
    };

    private static string Match(string s, string pattern, RegexOptions opt = RegexOptions.None)
    {
        var m = Regex.Match(s, pattern, opt);
        return m.Success ? m.Groups[1].Value.Trim() : "";
    }

    private static int Num(string s, string pattern) =>
        int.TryParse(Match(s, pattern), out var n) ? n : 0;

    private static string StripTags(string s) => Regex.Replace(s, "<[^>]+>", " ");
    private static string Collapse(string s) => Regex.Replace(s, @"\s+", " ").Trim();
    private static string Decode(string s) => WebUtility.HtmlDecode(s);
}
