# ElibSearch — 국내 무료 전자도서관 통합 검색기 (WPF)

여러 무료 전자도서관을 한 번에 검색하는 WPF 앱. **초기 버전**(2026-07-28 최초 커밋).

## 빌드 / 실행

```
dotnet build ElibSearch.csproj    # net10.0-windows
```

## 구조

| 파일 | 역할 |
|---|---|
| `SeoulElib.cs` | 서울 전자도서관 |
| `GyeonggiElib.cs` | 경기 전자도서관 |
| `BookcubeElib.cs` | 북큐브 |
| `Http.cs` | 공용 HTTP 헬퍼 |
| `Models.cs` | 검색 결과 모델 |
| `AppState.cs` | 설정 영속화 |
| `MainWindow.xaml(.cs)` | 통합 검색 UI |

## 주의

- 도서관별 클라이언트가 각각 별도 파일로 나뉘어 있다. **공통 인터페이스가 아직 없다** —
  도서관을 더 추가할 거면 `BookWatch_WPF`의 `IBookSource`처럼 인터페이스를 먼저 뽑는 편이 낫다.
- 각 사이트 응답 파싱에 의존하므로 사이트 개편 시 조용히 깨진다.
