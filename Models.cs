namespace ElibSearch;

/// <summary>전자도서관 장서 한 권.</summary>
public class Ebook
{
    public string Library { get; set; } = "";       // 어느 전자도서관에서 나온 결과인지
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string PublishDate { get; set; } = "";
    public string TypeDesc { get; set; } = "";      // "전자책(구독형)" / "소장형" 등
    public string Category { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string Info { get; set; } = "";
    public string CoverUrl { get; set; } = "";
    public string Url { get; set; } = "";
    public string State { get; set; } = "";         // 사이트가 그대로 알려주는 대출 상태 문구
    public int LoanCnt { get; set; }                // 누적 대출 횟수
    public int Copies { get; set; }                 // 보유 부수 (모르면 0)
    public int CurrentLoan { get; set; }            // 현재 대출 중
    public int Reserve { get; set; }                // 현재 예약

    /// <summary>구독형은 부수 제한이 없다. 소장형만 남은 부수로 대출 가능 여부를 판단.</summary>
    public string Availability =>
        State.Length > 0 ? State
        : TypeDesc.Contains("구독형") ? "구독형"
        : Copies <= 0 ? ""
        : Copies - CurrentLoan > 0 ? $"가능 {Copies - CurrentLoan}/{Copies}"
        : $"대출중 (예약 {Reserve})";
}

/// <summary>도서관마다 파라미터 이름이 달라 공통 값으로 받아 각자 번역한다.</summary>
public enum SearchField { All, Title, Author, Publisher }

public record FieldOption(SearchField Field, string Name);

public static class Fields
{
    public static readonly FieldOption[] All =
    {
        new(SearchField.All, "전체"),
        new(SearchField.Title, "서명"),
        new(SearchField.Author, "저자"),
        new(SearchField.Publisher, "출판사"),
    };
}

/// <summary>전자도서관 한 곳.</summary>
public interface ILibrarySource
{
    string Name { get; }

    /// <summary>쓸 수 없는 이유(인증키 미입력 등). 쓸 수 있으면 null.</summary>
    string? Blocker { get; }

    /// <summary>검색 결과와 전체 건수. 전체 건수를 알려주지 않는 사이트는 -1.</summary>
    Task<(List<Ebook> Items, int Total)> SearchAsync(string keyword, SearchField field, int page, int pageSize);
}
