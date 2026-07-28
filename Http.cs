using System.Net.Http;

namespace ElibSearch;

/// <summary>모든 소스가 공유하는 HttpClient. 브라우저처럼 보이지 않으면 막는 사이트가 있다.</summary>
public static class Http
{
    public static readonly HttpClient Client = Create();

    private static HttpClient Create()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        c.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0 Safari/537.36");
        return c;
    }

    public static string Enc(string s) => Uri.EscapeDataString(s);
}
