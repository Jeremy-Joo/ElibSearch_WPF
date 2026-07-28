# ElibSearch

국내 무료 전자도서관 통합 검색기 (WPF / .NET 10)

검색어 하나로 여러 전자도서관의 전자책을 동시에 조회해 제목·저자·출판사·발행일·
대출 상태·표지·책소개를 한 표에 모은다. 대출·열람 자체는 각 도서관 회원 로그인이
필요하므로, 이 도구는 조회까지만 하고 `전자도서관에서 열기`로 브라우저에 넘긴다.

## 붙어 있는 도서관

| 도서관 | 방식 | 인증 |
|---|---|---|
| 서울도서관 (elib.seoul.go.kr) | 사이트 내부 JSON API | 불필요 |
| 부산광역시 (busanlib.bookcube.biz) | 북큐브 FxLibrary HTML 파싱 | 불필요 |
| 경기도서관 (ebook.library.kr) | 공식 오픈API | 인증키 필요 |

세 곳 모두 2026-07-28에 실제 응답을 확인했다.

### 서울도서관

```
GET https://elib.seoul.go.kr/api/contents/search
    ?contentType=EB&searchKeyword=한강&searchOption=4&sortOption=5
    &currentCount=1&pageCount=30&isTotal=N&showType=A&searchCombine=N
```

`searchOption` 4=전체 1=서명 2=저자 3=출판사. 응답에 ISBN·보유 부수·현재 대출 수가 들어 있다.

### 북큐브 FxLibrary

```
GET https://<호스트>/FxLibrary/product/list/
    ?searchType=search&searchoption=3&keyoption2=0&category=book&keyword=한강
```

`searchType=search`가 빠지면 검색어를 무시하고 신착 목록을 돌려준다. `keyoption2`가
검색 필드(0=전체 1=서명 2=저자 3=출판사)다. 목록형·그리드형이 같은 책을 두 번 그리므로
`goView('...')`의 상품번호로 중복을 제거한다.

북큐브는 전국 약 500개 도서관이 쓰는 플랫폼이라 **호스트만 바꾸면 그대로 붙는다.**
앱의 `북큐브 도서관 추가` 칸에 주소를 넣으면 소스로 추가된다 (예: `gnu.bookcube.biz`).
호스트 이름은 도서관마다 제각각이라 추측으로는 못 찾고, 해당 도서관 전자책 페이지에서
실제 주소를 확인해야 한다.

### 경기도서관

```
GET https://ebook.library.kr/api/open-search/ebook
    ?ServiceKey=<키>&searchKeyword=한강&searchType=title&pageNo=1&numOfRows=30
```

유일하게 공식 오픈API가 있다. 무료지만 사이트 로그인 후 `이용안내 → 오픈API`에서
인증키를 직접 발급받아야 한다. 키가 없으면 체크박스가 비활성 상태로 표시된다.
소장형·구독형·오디오북 서지정보를 주지만 대출 가능 여부는 주지 않는다.

## 확인했지만 붙이지 못한 곳

- 대구광역시(library.daegu.go.kr), 경기도교육청(lib.goe.go.kr) — 검색용 JSON API 없음
- 서울시교육청(e-lib.sen.go.kr) — 서울도서관과 같은 API가 응답하지만 어떤 키워드를 넣어도
  결과가 0건이다. 파라미터가 더 필요한 것으로 보임
- 정보나루 오픈API — 종이책 장서 전용이라 전자책에는 쓸 수 없다

## 대출 상태 표기

사이트가 상태 문구를 직접 주면(북큐브의 `대여` 등) 그대로 쓰고, 아니면 구독형은 `구독형`,
소장형은 `보유 부수 - 현재 대출 수`로 계산해 `가능 4/5` 또는 `대출중 (예약 n)`으로 표시한다.

## 도서관 추가하기

북큐브 계열이면 앱에서 주소만 넣으면 되고, 다른 솔루션이면 `ILibrarySource`를 구현한
클래스를 하나 만들어 `MainWindow.BuildSources()`에 추가하면 된다.
