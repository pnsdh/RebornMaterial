using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace RebornMaterial;

public enum M3Script : byte
{
	Japanese,
	Korean,
	ChineseSimplified,
	ChineseTraditional,
}

public readonly record struct M3ExtraGlyphs(M3Script Script, string Text);

public static class M3Fonts
{
	private sealed record ExtraGlyphSource(int FontNo, ushort[] Ranges);

	private static volatile ExtraGlyphSource? _extraGlyphs;
	private static string _extraGlyphsKey = string.Empty;

	internal static bool HasExtraGlyphs => _extraGlyphs != null;
	private const char BlankGlyph = '\u3000';
	private const int GameFontCapacity = 12;
	private const int DefaultFontCapacity = 4;
	private const int MonoFontCapacity = 4;

	private sealed class CachedFont(IFontHandle handle)
	{
		public IFontHandle Handle { get; } = handle;
		public int LastUsedFrame { get; set; }
		public int ResolvedFrame { get; set; } = -1;
		public ImFontPtr Resolved { get; set; }
	}

	private static readonly Dictionary<int, CachedFont> _handles = [];
	private static readonly Dictionary<int, CachedFont> _defaultHandles = [];
	private static readonly Dictionary<int, CachedFont> _monoHandles = [];

	private const int MinFontPx = 1;
	private const int MaxFontPx = 256;

	private static int FontKey(float size)
	{
		return float.IsFinite(size) ? Math.Clamp((int)MathF.Round(size), MinFontPx, MaxFontPx) : MinFontPx;
	}

	public static ImFontPtr GetFont(float size)
	{
		var key = FontKey(size);

		return Resolve(_handles, GameFontCapacity, key, M3Fork.NewAxisFontHandle); // Fork: Axis, with Noto for Hangul it lacks
	}

	public static ImFontPtr GetDefaultFont(float scale)
	{
		var key = FontKey(M3.PluginInterface.UiBuilder.FontDefaultSizePx * scale);

		return Resolve(_defaultHandles, DefaultFontCapacity, key, static px => M3.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
			e => e.OnPreBuild(tk => AttachExtraGlyphs(tk, tk.AddDalamudDefaultFont(px), px))));
	}

	public static void SetExtraGlyphs(IEnumerable<M3ExtraGlyphs> sets)
	{
		var glyphs = new SortedDictionary<int, SortedSet<char>>();
		foreach (var set in sets)
		{
			if (string.IsNullOrEmpty(set.Text))
			{
				continue;
			}

			var fontNo = FontNumber(set.Script);
			if (!glyphs.TryGetValue(fontNo, out var chars))
			{
				chars = [];
				glyphs[fontNo] = chars;
			}

			foreach (var c in set.Text)
			{
				if (c > '\u007F' && !char.IsSurrogate(c))
				{
					_ = chars.Add(c);
				}
			}
		}

		SortedSet<char> merged = [];
		var mainFontNo = 0;
		var mainCount = 0;
		foreach (var (fontNo, chars) in glyphs)
		{
			if (chars.Count > mainCount)
			{
				mainFontNo = fontNo;
				mainCount = chars.Count;
			}

			merged.UnionWith(chars);
		}

		var key = string.Empty;
		if (merged.Count > 0)
		{
			_ = merged.Add(BlankGlyph);
			key = $"{mainFontNo}:{string.Concat(merged)}";
		}

		if (key == _extraGlyphsKey)
		{
			return;
		}

		_extraGlyphsKey = key;
		_extraGlyphs = merged.Count > 0 ? new ExtraGlyphSource(mainFontNo, ToRanges(merged)) : null;

		if (M3.IsInitialized)
		{
			DisposeAll();
		}
	}

	private static int FontNumber(M3Script script) => script switch
	{
		M3Script.Korean => 1,
		M3Script.ChineseSimplified => 2,
		M3Script.ChineseTraditional => 3,
		_ => 0,
	};

	private static ushort[] ToRanges(SortedSet<char> chars)
	{
		List<ushort> ranges = [];
		var start = -1;
		var end = -1;
		foreach (var c in chars)
		{
			if (start >= 0 && c == end + 1)
			{
				end = c;
				continue;
			}

			if (start >= 0)
			{
				ranges.Add((ushort)start);
				ranges.Add((ushort)end);
			}

			start = end = c;
		}

		if (start >= 0)
		{
			ranges.Add((ushort)start);
			ranges.Add((ushort)end);
		}

		ranges.Add(0);
		return [.. ranges];
	}

	internal static void AttachExtraGlyphs(IFontAtlasBuildToolkitPreBuild tk, ImFontPtr font, float px) // Fork: internal, for M3Fork.NewAxisFontHandle
	{
		if (_extraGlyphs is not { } extra)
		{
			return;
		}

		_ = tk.AddDalamudAssetFont(Dalamud.DalamudAsset.NotoSansCjkRegular, new SafeFontConfig
		{
			SizePx = px,
			FontNo = extra.FontNo,
			GlyphRanges = extra.Ranges,
			MergeFont = font,
		});
	}

	public static ImFontPtr GetMonoFont(float scale)
	{
		if (!M3.IsInitialized || MathF.Abs(scale - 1f) < 0.005f)
		{
			return UiBuilder.MonoFont;
		}

		var key = FontKey(M3.PluginInterface.UiBuilder.FontDefaultSizePx * scale);

		return Resolve(_monoHandles, MonoFontCapacity, key, static px => M3.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
			e => e.OnPreBuild(tk =>
			{
				var cfg = new SafeFontConfig { SizePx = px };
				tk.AddDalamudAssetFont(Dalamud.DalamudAsset.InconsolataRegular, cfg);
			})));
	}

	private static ImFontPtr Resolve(Dictionary<int, CachedFont> cache, int capacity, int key, Func<int, IFontHandle> create)
	{
		var frame = ImGui.GetFrameCount();
		if (!cache.TryGetValue(key, out var cached))
		{
			Evict(cache, capacity - 1, frame);
			cached = new CachedFont(create(key));
			cache[key] = cached;
		}

		cached.LastUsedFrame = frame;
		if (cached.ResolvedFrame == frame)
		{
			return cached.Resolved;
		}

		var font = Loaded(cached.Handle) ?? Nearest(cache, key, frame);
		if (font is not { } found)
		{
			return ImGui.GetFont();
		}

		cached.Resolved = found;
		cached.ResolvedFrame = frame;
		return found;
	}

	private static ImFontPtr? Nearest(Dictionary<int, CachedFont> cache, int key, int frame)
	{
		CachedFont? nearest = null;
		var nearestKey = -1;
		ImFontPtr? fallback = null;
		foreach (var (other, candidate) in cache)
		{
			if (other == key || (fallback != null && Math.Abs(other - key) >= Math.Abs(nearestKey - key)))
			{
				continue;
			}

			if (Loaded(candidate.Handle) is { } ready)
			{
				nearest = candidate;
				nearestKey = other;
				fallback = ready;
			}
		}

		nearest?.LastUsedFrame = frame;

		return fallback;
	}

	private static ImFontPtr? Loaded(IFontHandle handle)
	{
		if (!handle.Available)
		{
			return null;
		}

		try
		{
			using var pushed = handle.Push();
			var font = ImGui.GetFont();
			return font.IsLoaded() ? font : (ImFontPtr?)null; // Fork: not a null-pointer ImFontPtr (see M3Text.FontOf)
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static void Evict(Dictionary<int, CachedFont> cache, int keep, int frame)
	{
		while (cache.Count > keep)
		{
			var oldestKey = -1;
			var oldestFrame = frame;
			foreach (var (key, cached) in cache)
			{
				if (cached.LastUsedFrame < oldestFrame)
				{
					oldestKey = key;
					oldestFrame = cached.LastUsedFrame;
				}
			}

			if (oldestKey < 0)
			{
				return;
			}

			cache[oldestKey].Handle.Dispose();
			_ = cache.Remove(oldestKey);
		}
	}

	internal static void InvalidateDefaultFonts()
	{
		foreach (var cached in _defaultHandles.Values)
		{
			cached.Handle.Dispose();
		}

		_defaultHandles.Clear();

		foreach (var cached in _monoHandles.Values)
		{
			cached.Handle.Dispose();
		}

		_monoHandles.Clear();
	}

	internal static void ResetExtraGlyphs()
	{
		_extraGlyphs = null;
		_extraGlyphsKey = string.Empty;
	}

	public static void DisposeAll()
	{
		foreach (var cached in _handles.Values)
		{
			cached.Handle.Dispose();
		}

		_handles.Clear();

		InvalidateDefaultFonts();
	}
}
