using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace RebornMaterial;

/// <summary>
/// Additions carried by the pnsdh fork of RebornMaterial (Korean / CJK use), kept in M3Fork*.cs so merges from
/// upstream rarely touch them. Upstream files call into here only from lines marked <c>Fork:</c>; FORK.md at the
/// repository root lists every change and how to merge upstream.
/// </summary>
public static partial class M3Fork
{
	// Type scale: upstream's pixel sizes over the 16px default font they were tuned for, as ratios of Dalamud's
	// default font size (before the text size setting). Nothing goes below SmallestTextRatio: Hangul smaller than
	// upstream's 12-14px labels gets hard to read quickly.
	private const float UpstreamBodyPx = 16f;
	private const float SmallestTextRatio = 0.85f;

	private const int IconFontCapacity = 4;

	// The Korean Dalamud draws Axis in KrnAxis, Hangul included, from 14px up (after the atlas scale); builds from
	// before KrnAxis 36pt only up to 24px.
	private const float KrnAxisMinPx = 14f;
	private const float KrnAxisMaxPx = 24f;

	private static bool? _hasKrnAxis;
	private static readonly Lock _lock = new();
	private static readonly Dictionary<int, IFontHandle> _iconHandles = [];

	/// <summary>Pixel size, before the text size setting, of the type scale step upstream sets at <paramref name="upstreamPx"/>.</summary>
	internal static float TypeScalePx(float upstreamPx)
	{
		return M3.PluginInterface.UiBuilder.FontDefaultSizePx * MathF.Max(upstreamPx / UpstreamBodyPx, SmallestTextRatio);
	}

	/// <summary>
	/// The Axis game font at <paramref name="px"/>. The Korean Dalamud picks the game's Korean Axis (KrnAxis, Hangul
	/// drawn to match) from 14px up (12, 14, 18 and 36pt), and the global Axis 9.6pt, which has no Hangul, below
	/// that. So on the Korean Dalamud, below 14px the font is built at 14px and scaled down with
	/// <see cref="ImFont.Scale"/> (<see cref="AxisBuildPx"/>). Without KrnAxis, Hangul comes from Dalamud's Noto;
	/// Dalamud copies game glyphs in after the atlas is built, over merged ones, so Noto only fills the glyphs the
	/// game font lacks.
	/// </summary>
	internal static IFontHandle NewAxisFontHandle(int px)
	{
		return M3.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(e =>
		{
			e.OnPreBuild(tk =>
			{
				var buildPx = AxisBuildPx(px, tk.Scale);
				var font = tk.AddGameGlyphs(new GameFontStyle(GameFontFamily.Axis, buildPx), null, default);
				if (!HasKrnAxis)
				{
					// KrnAxis has every Hangul syllable; elsewhere the game font has none.
					tk.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = buildPx, MergeFont = font });
				}

				M3Fonts.AttachExtraGlyphs(tk, font, buildPx);
				tk.Font = font;
			});
			e.OnPostBuild(tk => tk.Font.Scale = px / AxisBuildPx(px, tk.Scale));
		});
	}

	/// <summary>Whether the Korean Dalamud draws Axis in KrnAxis, Hangul included.</summary>
	private static bool HasKrnAxis => _hasKrnAxis ??= IsKrnAxis(16f);

	private static bool IsKrnAxis(float px)
	{
		return GameFontStyle.GetRecommendedFamilyAndSize(GameFontFamily.Axis, px * 3f / 4f).ToString().StartsWith("Krn", StringComparison.Ordinal);
	}

	/// <summary>
	/// The size to build Axis at for <paramref name="px"/>: the nearest size the Korean Dalamud draws in KrnAxis, or
	/// <paramref name="px"/> itself without KrnAxis (the global Dalamud has a sharp Axis at every size). Below 14px it
	/// is shrunk from KrnAxis 12pt, which stays sharp. A Korean Dalamud from before KrnAxis 36pt (15.0.3.9 of early
	/// November 2026) stops at 24px, so past that it is enlarged from KrnAxis 18pt, and softens.
	/// </summary>
	private static float AxisBuildPx(int px, float atlasScale)
	{
		if (!HasKrnAxis)
		{
			return px;
		}

		var effective = px * atlasScale;
		if (effective < KrnAxisMinPx)
		{
			return KrnAxisMinPx / atlasScale;
		}

		return effective > KrnAxisMaxPx && !IsKrnAxis(effective) ? KrnAxisMaxPx / atlasScale : px;
	}

	/// <summary>
	/// Width of a column of icons, at least <paramref name="minimum"/>: Font Awesome's fixed width (1.25 em) at the
	/// icon size. Glyphs differ in width, more visibly once they follow the text size, so text placed after each
	/// icon's own width starts at a different x on every row; centred in this slot, rows line up.
	/// </summary>
	internal static float IconSlotWidth(float minimum)
	{
		return MathF.Max(minimum, IconFont.FontSize * 1.25f);
	}

	/// <summary>Font Awesome at body text size, so icons scale with the text beside them.</summary>
	public static ImFontPtr IconFont
	{
		get
		{
			var key = Math.Max(1, (int)MathF.Round(M3.PluginInterface.UiBuilder.FontDefaultSizePx * M3.TextScale));
			lock (_lock)
			{
				if (!_iconHandles.TryGetValue(key, out var handle))
				{
					while (_iconHandles.Count >= IconFontCapacity)
					{
						foreach (var (oldest, stale) in _iconHandles)
						{
							stale.Dispose();
							_ = _iconHandles.Remove(oldest);
							break;
						}
					}

					handle = M3.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
						e => e.OnPreBuild(tk => tk.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = key })));
					_iconHandles[key] = handle;
				}

				// Until this size is built, the Dalamud icon font stands in.
				return Loaded(handle) ?? Dalamud.Interface.UiBuilder.IconFont;
			}
		}
	}

	/// <summary>
	/// Starts building every font of the type scale (and the icon font) at the current text size. Building the
	/// Hangul glyph set takes seconds, so calling this early (e.g. on the plugin's first draw) keeps windows from
	/// opening in a stand-in font and visibly resizing. Must be called from the draw loop.
	/// </summary>
	public static void PreloadFonts()
	{
		_ = M3.HeadlineSmall;
		_ = M3.TitleLarge;
		_ = M3.TitleMedium;
		_ = M3.TitleSmall;
		_ = M3.Body;
		_ = M3.LabelSmall;
		_ = IconFont;
	}

	/// <summary>
	/// Top of an icon beside a card title starting at <paramref name="titleTop"/>, centred on the title's line. The
	/// title font is larger than the icon line once the type scale grows, so a fixed offset leaves the icon high.
	/// </summary>
	internal static float TitleIconTop(FontAwesomeIcon icon, float titleTop)
	{
		float lineHeight;
		using (Dalamud.Interface.Utility.Raii.ImRaii.PushFont(M3.TitleMedium))
		{
			lineHeight = ImGui.GetTextLineHeight();
		}

		return titleTop + ((lineHeight - M3Draw.MeasureIcon(icon).Y) * 0.5f);
	}

	/// <summary>
	/// Marks the colour swatch at <paramref name="center"/> as the one that opens the colour picker. While it shows
	/// no colour of its own, it becomes a colour wheel (hues around the edge, white in the middle); once it shows
	/// <paramref name="own"/>, a thin ring of hues stays around that colour. The swatch's outline is drawn again on
	/// top, since the wheel's own edge isn't anti-aliased. The swatch has to be the last item.
	/// </summary>
	internal static void PickerSwatchMark(ImDrawListPtr drawList, Vector2 center, float radius, Vector4? own, bool enabled, float dim)
	{
		var hovered = enabled && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		const int segments = 48;
		var scale = M3.Scale;
		var inner = own is null ? 0f : radius - (3.5f * scale);
		var uv = ImGui.GetFontTexUvWhitePixel();
		var white = M3.U32(Vector4.One, dim);
		for (var i = 0; i < segments; i++)
		{
			var from = Hue(i / (float)segments);
			var to = Hue((i + 1) / (float)segments);
			var c0 = M3.U32(from, dim);
			var c1 = M3.U32(to, dim);
			var d0 = Direction(i / (float)segments);
			var d1 = Direction((i + 1) / (float)segments);
			if (own is null)
			{
				drawList.PrimReserve(3, 3);
				drawList.PrimVtx(center, uv, white);
				drawList.PrimVtx(center + (d0 * radius), uv, c0);
				drawList.PrimVtx(center + (d1 * radius), uv, c1);
			}
			else
			{
				drawList.PrimReserve(6, 6);
				drawList.PrimVtx(center + (d0 * inner), uv, c0);
				drawList.PrimVtx(center + (d0 * radius), uv, c0);
				drawList.PrimVtx(center + (d1 * radius), uv, c1);
				drawList.PrimVtx(center + (d0 * inner), uv, c0);
				drawList.PrimVtx(center + (d1 * radius), uv, c1);
				drawList.PrimVtx(center + (d1 * inner), uv, c1);
			}
		}

		if (own is { } shown)
		{
			drawList.AddCircle(center, inner, M3.U32(shown, shown.W * dim), 32, 1f * scale);
		}

		drawList.AddCircle(center, radius, M3.U32(M3.Scheme.Outline, (hovered ? 1f : 0.6f) * dim), 32, 1.5f * scale);

		// Red at the top, going clockwise.
		static Vector2 Direction(float turn) => new(MathF.Sin(turn * MathF.Tau), -MathF.Cos(turn * MathF.Tau));

		static Vector4 Hue(float turn)
		{
			float r = 0f, g = 0f, b = 0f;
			ImGui.ColorConvertHSVtoRGB(turn, 0.85f, 1f, ref r, ref g, ref b);
			return new Vector4(r, g, b, 1f);
		}
	}

	internal static void DisposeAll()
	{
		lock (_lock)
		{
			foreach (var handle in _iconHandles.Values)
			{
				handle.Dispose();
			}

			_iconHandles.Clear();
		}

		ResetStrings();
	}

	private static ImFontPtr? Loaded(IFontHandle handle)
	{
		if (!handle.Available)
		{
			return null;
		}

		try
		{
			using var locked = handle.Lock();
			var font = locked.ImFont;
			return font.IsLoaded() ? font : (ImFontPtr?)null; // a bare null becomes a null-pointer ImFontPtr
		}
		catch (Exception)
		{
			return null;
		}
	}

	/// <summary>
	/// How far to move <paramref name="icon"/> so its inked shape, not its advance box, sits in the middle of the box
	/// <see cref="M3Draw.MeasureIcon"/> gives, times <paramref name="scale"/>.
	/// </summary>
	internal static unsafe Vector2 InkOffset(FontAwesomeIcon icon, float scale = 1f)
	{
		var font = IconFont;
		var glyph = font.FindGlyph((ushort)icon);
		if (glyph == null || glyph->X1 <= glyph->X0 || glyph->Y1 <= glyph->Y0 || font.FontSize <= 0f)
		{
			return Vector2.Zero;
		}

		// Glyph bounds are in the font's own units, relative to the pen position; the box is one drawn line high.
		var size = M3Draw.MeasureIcon(icon) * scale;
		var ink = new Vector2(glyph->X0 + glyph->X1, glyph->Y0 + glyph->Y1) * (0.5f * size.Y / font.FontSize);
		return (size * 0.5f) - ink;
	}

	/// <summary><see cref="M3Draw.MeasureIcon"/>, as wide as the slot leading icons share (<see cref="IconSlotWidth"/>).</summary>
	internal static Vector2 MeasureSlot(FontAwesomeIcon icon, float minimum = 0f)
	{
		return M3Draw.MeasureIcon(icon) with { X = IconSlotWidth(minimum) };
	}

	/// <summary>Draws <paramref name="icon"/> centred in the slot <see cref="MeasureSlot"/> gives at <paramref name="position"/>.</summary>
	internal static void SlotIcon(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 position, Vector4 color, float minimum = 0f)
	{
		position.X += (IconSlotWidth(minimum) - M3Draw.MeasureIcon(icon).X) * 0.5f;
		M3Draw.Icon(drawList, icon, position, color);
	}

	/// <summary>Widens <paramref name="iconSize"/> to the slot of a navigation item and returns how far in the icon goes.</summary>
	internal static float SlotInset(in M3NavItem item, ref Vector2 iconSize, float minimum)
	{
		var slot = item.Texture != null ? MathF.Max(iconSize.X, minimum) : IconSlotWidth(minimum);
		var inset = (slot - iconSize.X) * 0.5f;
		iconSize.X = slot;
		return inset;
	}

	/// <summary>
	/// Whether a label at <paramref name="left"/> clears the one that ended at <paramref name="end"/> by
	/// <paramref name="gap"/>; moves <paramref name="end"/> along when it does.
	/// </summary>
	internal static bool FitsAfter(ref float end, float left, float width, float gap)
	{
		if (left < end + gap)
		{
			return false;
		}

		end = left + width;
		return true;
	}
}
