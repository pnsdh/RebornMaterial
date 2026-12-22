using System.Diagnostics.CodeAnalysis;

namespace RebornMaterial;

// Fork: Korean for the library's own strings. Upstream translates through M3Localization.T, which ends here
// (Fallback), so whatever upstream wraps itself is Korean without an edit. Most strings it still shows as plain
// English; for those the shared widgets (buttons, tooltips, menus, setting rows, cards, text, banners, dialogs, ...)
// pass the text they are given through T. Only text built from pieces or carrying a value is wrapped where it is
// made, in the words upstream uses, so the same wrap arriving from upstream merges cleanly:
// string.Format(M3Localization.T("Open {0}"), name). tools/check-strings.py lists strings with no translation here.
public static partial class M3Fork
{
	private const int MaxIdLabels = 512;

	private static readonly Lock _stringsLock = new();
	private static readonly Dictionary<string, string> _idLabels = new(StringComparer.Ordinal);
	private static Dictionary<string, string>? _idLabelsFor;

	/// <summary>
	/// The plugin's own translation: it receives the English text and returns what to show. Returning the text
	/// unchanged leaves it to the built-in translations (<see cref="Language"/>), so this only needs the strings a
	/// plugin wants worded differently. A table loaded with <see cref="M3Localization.Load"/> comes before it.
	/// </summary>
	public static Func<string, string>? Localize
	{
		get;
		set
		{
			field = value;
			M3Localization.Refresh();
		}
	}

	/// <summary>
	/// Language of the built-in translations: <c>"ko"</c> for Korean, <c>"en"</c> (or any other) for the English
	/// originals. Left null, it follows the language given to <see cref="M3Localization.Load"/>, or Dalamud's UI
	/// language without one. Set it from a plugin that has its own language setting.
	/// </summary>
	public static string? Language
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				M3Localization.Refresh();
			}
		}
	}

	/// <summary><see cref="M3Localization.T(string)"/> for text that may be null.</summary>
	[return: NotNullIfNotNull(nameof(text))]
	public static string? T(string? text)
	{
		return string.IsNullOrEmpty(text) ? text : M3Localization.T(text);
	}

	/// <summary>
	/// <paramref name="text"/> as <see cref="Localize"/> or the built-in table has it; <see cref="M3Localization.T(string)"/>
	/// ends here. In "label##id" text only the label is translated, so the ImGui id stays the same in every language.
	/// Text without a translation comes back unchanged, so passing text through more than once is harmless.
	/// </summary>
	internal static string Fallback(string text)
	{
		if (Localize is { } localize)
		{
			var own = localize(text);
			if (!string.Equals(own, text, StringComparison.Ordinal))
			{
				return own;
			}
		}

		var table = BuiltInStrings();
		if (table == null)
		{
			return text;
		}

		if (table.TryGetValue(text, out var translated))
		{
			return translated;
		}

		var cut = text.IndexOf("##", StringComparison.Ordinal);
		if (cut <= 0)
		{
			return text;
		}

		lock (_stringsLock)
		{
			if (!ReferenceEquals(_idLabelsFor, table))
			{
				_idLabels.Clear();
				_idLabelsFor = table;
			}

			if (_idLabels.TryGetValue(text, out translated))
			{
				return translated;
			}

			if (!table.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(text.AsSpan(0, cut), out var label))
			{
				return text;
			}

			if (_idLabels.Count >= MaxIdLabels)
			{
				_idLabels.Clear();
			}

			translated = string.Concat(label, text.AsSpan(cut));
			_idLabels[text] = translated;
			return translated;
		}
	}

	private static Dictionary<string, string>? BuiltInStrings()
	{
		var language = Language ?? M3Localization.LoadedCode ?? (M3.IsInitialized ? M3.PluginInterface.UiLanguage : null);
		return language != null && language.StartsWith("ko", StringComparison.OrdinalIgnoreCase) ? Korean : null;
	}

	private static void ResetStrings()
	{
		Localize = null;
		Language = null;
		lock (_stringsLock)
		{
			_idLabels.Clear();
			_idLabelsFor = null;
		}
	}

	// Keys are upstream's English text exactly; keep them in step with it (tools/check-strings.py).
	private static readonly Dictionary<string, string> Korean = new(StringComparer.Ordinal)
	{
		// Search, pickers and fields
		["Search"] = "검색",
		["Clear search"] = "검색어 지우기",
		["Close search"] = "검색 닫기",
		["Search results"] = "검색 결과",
		["Nothing to pick"] = "고를 항목이 없습니다",
		["No matches"] = "일치하는 항목이 없습니다",
		["None"] = "없음",
		["Clear"] = "지우기",
		["Hide"] = "숨기기",
		["Show"] = "보기",
		["Press a key"] = "키를 누르세요",
		["to"] = "~",
		["Remove {0}"] = "{0} 빼기",
		["{0} selected"] = "{0}개 선택됨",

		// Language choice (M3Localization.LanguageLabels)
		["Same as Dalamud"] = "Dalamud와 같게",

		// Buttons, copy and reset
		["Hold to confirm"] = "길게 눌러 확인",
		["Copy"] = "복사",
		["Copied"] = "복사됨",
		["Copy to clipboard"] = "클립보드에 복사",
		["Reset"] = "되돌리기",
		["Reset to default"] = "기본값으로 되돌리기",

		// Colours
		["Pick any color"] = "원하는 색 직접 고르기",
		["Your own color. Click to change it."] = "직접 고른 색입니다. 눌러서 바꿉니다.",
		["Ocean"] = "바다",
		["Teal"] = "청록",
		["Forest"] = "숲",
		["Amber"] = "호박색",
		["Violet"] = "보라",
		["Crimson"] = "진홍",
		["Graphite"] = "흑연",
		["{0} (default)"] = "{0} (기본)",

		// Window bar and window options
		["Close"] = "닫기",
		["Minimize"] = "최소화",
		["Restore"] = "펼치기",
		["Window options"] = "창 설정",
		["Pin window"] = "창 고정",
		["Unpin window"] = "창 고정 풀기",
		["Clickthrough"] = "클릭 통과",
		["Enable clickthrough"] = "클릭 통과 켜기",
		["Disable clickthrough"] = "클릭 통과 끄기",
		["Always on top"] = "항상 위에",
		["Opacity"] = "불투명도",
		["Reset opacity"] = "불투명도 되돌리기",
		["Background blur"] = "배경 흐림",
		["Reset blur"] = "배경 흐림 되돌리기",
		["Reset size & position"] = "크기와 위치 되돌리기",
		["Something went wrong while drawing this window: {0}"] = "이 창을 그리다 문제가 생겼습니다: {0}",
		["Something went wrong while drawing this page: {0}"] = "이 페이지를 그리다 문제가 생겼습니다: {0}",

		// Tables
		["Columns"] = "열",
		["Choose columns"] = "표시할 열 고르기",
		["Show all columns"] = "모든 열 보이기",

		// Settings search
		["No settings found"] = "찾는 설정이 없습니다",
		["Nothing matches \"{0}\". Try a shorter or different word."] = "'{0}'에 맞는 설정이 없습니다. 더 짧거나 다른 말로 찾아 보세요.",
		["Showing the first {0} of {1} groups. Refine the search to see the rest."] = "{1}곳 중 처음 {0}곳만 보여 줍니다. 나머지는 검색어를 좁혀 찾아 보세요.",
		["Open {0}"] = "{0} 페이지로",

		// Required plugins
		["Plugin missing"] = "플러그인 없음",
		["No plugins"] = "필요한 플러그인 없음",
		["{0} plugins"] = "플러그인 {0}개",
		["Needs one of these plugins, and one is ready:"] = "이 중 플러그인 하나가 필요하며, 하나가 준비되어 있습니다:",
		["Needs one of these plugins installed and enabled:"] = "이 중 플러그인 하나를 설치하고 켜야 합니다:",
		["Everything this needs is installed and enabled:"] = "필요한 플러그인이 모두 설치되어 켜져 있습니다:",
		["Needs these plugins installed and enabled:"] = "이 플러그인들을 설치하고 켜야 합니다:",
		["not installed or disabled"] = "설치되지 않았거나 꺼져 있음",
		["outdated"] = "버전이 낮음",
		["ready"] = "준비됨",

		// Appearance page (M3Appearance)
		["Appearance"] = "화면",
		["Settings"] = "설정",
		["Accent color, sizes, spacing, animations and layout"] = "강조 색, 크기, 간격, 애니메이션, 배치",
		["Theme"] = "테마",
		["Applies to every {0} window."] = "{0}의 모든 창에 적용됩니다.",
		["Accent color"] = "강조 색",
		["The whole color scheme is built from this one color. Pick a preset, or the last swatch for your own color."]
			= "전체 색 구성이 이 색 하나에서 만들어집니다. 준비된 색을 고르거나, 마지막 견본에서 직접 고르세요.",
		["Text size"] = "글자 크기",
		["Scales the text, on top of Dalamud's own font size."] = "Dalamud의 글꼴 크기에 더해 글자 크기를 조절합니다.",
		["Text contrast"] = "글자 대비",
		["Brightens text and descriptions against the background. 0% is the standard look."]
			= "글자와 설명을 배경보다 더 또렷하게 합니다. 0%가 기본 모습입니다.",
		["Control size"] = "컨트롤 크기",
		["Scales buttons, switches, fields and the other controls."] = "버튼, 스위치, 입력란 같은 컨트롤의 크기를 조절합니다.",
		["Spacing"] = "간격",
		["Scales the space around and between things, without resizing them."] = "요소의 크기는 그대로 두고 둘레와 사이의 간격을 조절합니다.",
		["Animation length"] = "애니메이션 길이",
		["Dalamud's Reduced Motion setting is active, so animations are currently off."]
			= "Dalamud의 움직임 줄이기 설정이 켜져 있어 지금은 애니메이션이 꺼져 있습니다.",
		["How long animations take, such as folding a window or opening a card. 0% turns them off."]
			= "창을 접거나 카드를 펼치는 애니메이션의 길이입니다. 0%면 꺼집니다.",
		["Compact layout"] = "촘촘한 배치",
		["Tighter padding and shorter rows, so more fits on screen."] = "여백과 행 높이를 줄여 화면에 더 많이 담습니다.",
		["Inline descriptions"] = "설명 바로 보기",
		["Show each setting's description under its name. Turn it off to show descriptions on hover instead."]
			= "각 설정의 설명을 이름 아래에 보여 줍니다. 끄면 마우스를 올렸을 때 보여 줍니다.",
		["Icons-only sidebar"] = "아이콘만 있는 사이드바",
		["Turn the sidebar into a narrow strip of icons. Hover an icon to see its name."]
			= "사이드바를 좁은 아이콘 줄로 바꿉니다. 아이콘에 마우스를 올리면 이름이 보입니다.",
		["Reset sizes"] = "크기 되돌리기",
		["Window"] = "창",
		["Also available from the window options menu in the top-right bar."] = "오른쪽 위 막대의 창 설정 메뉴에서도 바꿀 수 있습니다.",
		["Locks the window in place and keeps Escape from closing it."] = "창을 제자리에 고정하고 Esc로 닫히지 않게 합니다.",
		["Locks the window in place."] = "창을 제자리에 고정합니다.",
		["Lets clicks pass through the window. Use the top-right toggle to turn it back off."]
			= "클릭이 창을 통과합니다. 다시 끄려면 오른쪽 위 토글을 쓰세요.",
		["Lets clicks pass through the window. Turn this off here to use the window again."]
			= "클릭이 창을 통과합니다. 창을 다시 쓰려면 여기서 끄세요.",
		["Blurs the game world behind the window."] = "창 뒤의 게임 화면을 흐리게 합니다.",
		["Window opacity"] = "창 불투명도",
		["Fades the window and its controls. Text stays solid so it remains readable."]
			= "창과 컨트롤을 투명하게 합니다. 글자는 그대로 두어 읽을 수 있습니다.",
		["Reset window"] = "창 되돌리기",
	};
}
