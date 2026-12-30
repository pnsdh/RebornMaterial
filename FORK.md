# pnsdh 포크

[FFXIV-CombatReborn/RebornMaterial](https://github.com/FFXIV-CombatReborn/RebornMaterial)을 한국어 플러그인에서 쓰기 위한 포크입니다. 업스트림을 문제없이 받아오는 것을 우선으로 합니다.

- 포크 코드는 `RebornMaterial/M3Fork*.cs`에 둡니다.
- 원본 파일은 꼭 필요한 줄만 고칩니다. 고친 줄에는 `M3Fork` 호출, `Fork:` 주석, `M3Localization.T` 감싸기 중 하나가 있습니다.
- 원본과 다른 곳은 `git diff upstream/main -- RebornMaterial`로 모두 볼 수 있습니다.

## 플러그인에서 쓰는 법

- `M3Fork.Language`: 라이브러리 문구의 언어입니다. `"ko"`나 `"en"`을 넣습니다. 비워 두면 업스트림 `M3Localization.Load`로 정한 언어를, 그것도 없으면 Dalamud UI 언어를 따릅니다.
- `M3Fork.Localize`: 문구를 다르게 바꾸고 싶을 때 씁니다. 받은 문구를 그대로 돌려주면 내장 번역을 씁니다.
- `M3Fork.T`: 업스트림 `M3Localization.T`와 같고, null도 받습니다.
- `M3Fork.PreloadFonts()`: 첫 그리기 때 부르면 창이 임시 글꼴로 열리지 않습니다.
- `M3ShellWindow.AlwaysShowScrollbar`: 켜 두면 스크롤바가 생길 때 행이 옆으로 밀리지 않습니다.

## 원본과 다른 점

- **글꼴:** 제목과 라벨은 원본처럼 Axis를 씁니다. 한국 Dalamud에서는 모든 크기를 KrnAxis로 그립니다.
- **글자 크기:** 원본 px 크기를 기본 글꼴 크기에 대한 비율로 바꿨습니다. 본문보다 작은 글씨는 0.85배 밑으로 내려가지 않습니다.
- **아이콘:** 글자 크기를 따라가고, 모양 기준으로 가운데에 놓입니다. 라이브러리 안의 `UiBuilder`는 포크 글꼴을 주는 별칭입니다(`M3Fork.UiBuilder.cs`). 내비게이션, 트리, 설정 행의 아이콘은 같은 폭의 칸에 들어가서 라벨 위치가 맞습니다.
- **번역:** 업스트림의 `M3Localization.T`가 번역을 못 찾으면 포크의 한국어 표(`M3Fork.Strings.cs`)를 봅니다. 업스트림이 아직 감싸지 않은 문구는 공통 위젯이 받아서 번역합니다. 값이 들어가는 문장만 업스트림과 같은 표현으로 감쌉니다: `string.Format(M3Localization.T("Open {0}"), name)`
- **색 고르기:** 직접 고르는 견본을 색상환으로 그립니다.
- **버그 수정:** 차트 축 라벨 겹침, null 글꼴을 고쳤습니다. 업스트림이 고치면 포크 수정은 뺍니다.

## 원본 파일을 고칠 때

- 계산식을 고쳐 쓰지 말고, `M3Fork` 함수를 부르는 줄을 추가하거나 함수 이름만 바꿉니다.
- 추가하는 줄은 업스트림이 자주 바꾸는 줄과 한 줄 이상 떼어 놓습니다.
- 업스트림이 언젠가 할 만한 수정은 업스트림과 같은 표현으로 씁니다. 같은 수정이 들어오면 충돌 없이 합쳐집니다.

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

인게임에서 영어로 남는 문구는 공통 위젯을 거치지 않는 문구입니다. 그리는 곳에서 `M3Localization.T`로 감싸면 됩니다.
