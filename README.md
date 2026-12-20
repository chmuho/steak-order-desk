# 스테이크 주문 관리

[포트폴리오에서 기능별로 보기](https://chmuho.github.io/#desk)

메뉴 등록부터 주문 수정, 기간별 매출 확인까지 연결한 Windows 데스크톱 앱입니다. 대학에서 만든 C# WinForms 과제를 바탕으로 화면과 저장 방식을 다시 구현했습니다. 기존 SQL Server LocalDB의 PC별 경로 의존성을 없애고 Windows에 포함된 SQLite를 사용합니다. 기존 매장 DB 이관 및 실제 결제는 지원하지 않습니다.

## 실행

64비트 Windows 10/11의 .NET Framework 4.x 컴파일러와 WinSQLite3를 사용합니다. 저장소 루트의 PowerShell에서 실행합니다.

```powershell
.\build.ps1
.\SteakDesk.exe --demo
```

예시 모드에서는 메모리에 메뉴 5개, 주문 12건을 만들며 종료하면 사라집니다. 일반 실행은 `--demo`를 빼면 됩니다. 일반 데이터는 사용자별 `%LOCALAPPDATA%\SteakOrderDesk\desk.db`에 저장합니다.

## 메뉴 관리

메뉴 이름의 중복을 막고 SQL에 입력값을 매개변수로 전달합니다.

![메뉴 등록과 편집](docs/menu.png)

## 주문 내역

한 건에 한 종류의 메뉴를 담습니다. 주문할 때의 이름과 단가를 보관하므로 이후 메뉴를 수정하거나 삭제해도 이전 주문 금액은 유지됩니다.

![굽기와 수량 선택](docs/orders.png)

## 매출 분석

조회 기간의 양 끝 날짜를 포함해 주문 건수와 판매 수량을 따로 집계합니다. 고정된 예시 날짜로 실행한 주문 12건의 합계는 660,000원입니다.

![주문별 평균과 메뉴별 매출](docs/sales.png)

## 검증

` .\build.ps1 -Test `를 실행하면 임시 DB에서 따옴표 입력, 중복 등록, 가격 변경, 기간 집계, 재실행 후 주문 보존 등 8개 검사를 수행합니다. 이어서 예시 데이터로 세 화면을 렌더링해 docs의 PNG를 갱신합니다.

[저장과 집계](Store.cs) · [화면 처리](Main.cs) · [테스트](Program.cs)
