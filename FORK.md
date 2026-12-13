# pnsdh 포크

[LTS-FFXIV/RebornMaterial](https://github.com/LTS-FFXIV/RebornMaterial)을 한국어 플러그인에서 쓰기 위한 포크입니다. 업스트림을 문제없이 받아오는 것을 우선으로 합니다.

- 포크 코드는 `RebornMaterial/M3Fork*.cs`에 둡니다.
- 원본 파일은 꼭 필요한 줄만 고치고, `M3Fork` 호출이나 `Fork:` 주석으로 표시합니다.
- 원본과 다른 곳은 `git diff upstream/main -- RebornMaterial`로 모두 볼 수 있습니다.

## 플러그인에서 쓰는 법

- `M3Fork.Language`: 라이브러리 문구의 언어입니다. `"ko"`나 `"en"`을 넣고, 비워 두면 Dalamud UI 언어를 따릅니다.
- `M3Fork.Localize`: 문구를 다르게 바꾸고 싶을 때 씁니다. 받은 문구를 그대로 돌려주면 내장 번역을 씁니다.
- `M3Fork.T`: 플러그인이 직접 보여 주는 라이브러리 상수(`M3Appearance.PageLabel` 등)는 이것으로 감쌉니다.
- `M3Fork.PreloadFonts()`: 첫 그리기 때 부르면 창이 임시 글꼴로 열리지 않습니다.
- `M3ShellWindow.AlwaysShowScrollbar`: 켜 두면 스크롤바가 생길 때 행이 옆으로 밀리지 않습니다.

## 원본과 다른 점

- **글꼴:** 제목과 라벨은 원본처럼 Axis를 씁니다. 한국 Dalamud에서는 모든 크기를 KrnAxis로 그립니다.
- **글자 크기:** 원본 px 크기를 기본 글꼴 크기에 대한 비율로 바꿨습니다. 본문보다 작은 글씨는 0.85배 밑으로 내려가지 않습니다.
- **아이콘:** 글자 크기를 따라가고, 모양 기준으로 가운데에 놓입니다. 내비게이션, 트리, 설정 행의 아이콘은 같은 폭의 칸에 들어가서 라벨 위치가 맞습니다.
- **번역:** 공통 위젯이 받은 문구를 `M3Fork.T`로 번역합니다. 그래서 원본의 영어 문구는 고칠 필요가 없습니다. 값이 들어가는 문장만 `string.Format(M3Fork.T("Open {0}"), name)`처럼 감쌉니다. 한국어 번역은 `M3Fork.Strings.cs`에 있습니다.
- **색 고르기:** 직접 고르는 견본을 색상환으로 그립니다.
- **버그 수정:** 차트 축 라벨 겹침, null 글꼴, 분할 경계 초기화 되돌아감을 고쳤습니다.

## 업스트림 병합

매일 자동으로 병합하고, 빌드되면 `main`에 push합니다. 다음 경우에는 실행이 실패해서 메일이 옵니다. 이유는 실행 요약에 나옵니다.

- 충돌이 났을 때
- 빌드가 안 될 때
- push가 거부됐을 때
- push는 됐지만 번역 없는 문구가 생겼을 때

직접 병합할 때:

1. `git fetch upstream && git merge upstream/main`
2. 충돌은 업스트림 코드를 받은 뒤 포크 줄(`M3Fork` 호출, `Fork:` 줄)을 다시 얹어서 풉니다.
3. `python tools/check-strings.py`를 실행합니다. 나온 문구는 셋 중 하나로 처리합니다.
   - 화면에 보이는 문구면 `M3Fork.Strings.cs`에 번역을 넣습니다.
   - 보이지 않는 문구면 `tools/check-strings-ignore.txt`에 넣습니다.
   - 값이 들어간 문구면 형식 문자열로 감쌉니다.
4. `dotnet build -c Release RebornMaterial/RebornMaterial.csproj`
5. `main`에 push합니다.

인게임에서 영어로 남는 문구는 공통 위젯을 거치지 않는 문구입니다. 그리는 곳에서 `M3Fork.T`로 감싸면 됩니다.
