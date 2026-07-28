using System.IO;
using System.Text.Json;

namespace ElibSearch;

/// <summary>
/// 경기도서관 인증키와 마지막으로 켜 둔 도서관 목록을 저장한다.
/// 저장 위치: %AppData%\ElibSearch\state.json
/// </summary>
public class AppState
{
    public string GyeonggiKey { get; set; } = "";
    public List<string> EnabledLibraries { get; set; } = new();

    /// <summary>사용자가 추가한 북큐브 전자도서관 호스트 (예: gnu.bookcube.biz).</summary>
    public List<string> BookcubeHosts { get; set; } = new();

    private static string Dir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ElibSearch");
    private static string FilePath => Path.Combine(Dir, "state.json");

    public static AppState Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppState>(File.ReadAllText(FilePath)) ?? new AppState();
        }
        catch { /* 손상 시 초기화 */ }
        return new AppState();
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}
