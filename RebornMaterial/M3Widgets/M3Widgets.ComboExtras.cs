using Dalamud.Interface.Textures.TextureWraps;

namespace RebornMaterial;

public static partial class M3Widgets
{
	public static M3Menu.Scope BeginCombo(string id, string preview, float width, bool enabled = true, string? tooltip = null, bool placeholder = false, IDalamudTextureWrap? icon = null, float? popupWidth = null)
	{
		var scale = M3.Scale;
		var popupId = $"{id}##m3_combo_menu";
		var open = ImGui.IsPopupOpen(popupId);
		if (DrawDropdownField(id, preview, width, open, placeholder, icon, enabled, tooltip))
		{
			ImGui.OpenPopup(popupId);
		}

		var menuWidth = Math.Clamp(popupWidth ?? width, 160f * scale, 560f * scale);
		ImGui.SetNextWindowSizeConstraints(new Vector2(menuWidth, 0f), new Vector2(menuWidth, 460f * scale));
		return M3Menu.Begin(popupId);
	}

	public static bool ComboItem(string id, string label, bool selected, bool closeOnPress = true, FontAwesomeIcon icon = FontAwesomeIcon.None, bool enabled = true, string? tooltip = null, IDalamudTextureWrap? texture = null)
	{
		var pressed = MenuItemCore(id, label, selected, icon, enabled, null, tooltip, texture, true);
		if (pressed && closeOnPress)
		{
			ImGui.CloseCurrentPopup();
		}

		return pressed;
	}

	public static bool MultiCombo(string id, IReadOnlyList<string> items, ISet<int> selected, float width, string emptyText = "None", bool enabled = true, string? tooltip = null)
	{
		var preview = MultiPreview(items, selected, emptyText, width);
		using var menu = BeginCombo(id, preview, width, enabled, tooltip, selected.Count == 0);
		if (!menu.IsOpen)
		{
			return false;
		}

		var changed = false;
		for (var i = 0; i < items.Count; i++)
		{
			var on = selected.Contains(i);
			ImGui.PushID(i);
			if (ComboItem("##item", items[i], on, false))
			{
				if (on)
				{
					selected.Remove(i);
				}
				else
				{
					selected.Add(i);
				}

				changed = true;
			}

			ImGui.PopID();
		}

		return changed;
	}

	public static bool ComboFlags<T>(string id, ref T value, float width, Func<T, string>? itemLabel = null, string emptyText = "None", bool enabled = true, string? tooltip = null)
		where T : struct, Enum
	{
		var values = EnumValues<T>.All;
		var bits = Convert.ToUInt64(value, System.Globalization.CultureInfo.InvariantCulture);
		var names = new List<string>();
		for (var i = 0; i < values.Length; i++)
		{
			var flag = Convert.ToUInt64(values[i], System.Globalization.CultureInfo.InvariantCulture);
			if (IsSingleFlag(flag) && (bits & flag) == flag)
			{
				names.Add(itemLabel?.Invoke(values[i]) ?? EnumValues<T>.Labels[i]);
			}
		}

		var preview = JoinPreview(names, emptyText, width);
		using var menu = BeginCombo(id, preview, width, enabled, tooltip, names.Count == 0);
		if (!menu.IsOpen)
		{
			return false;
		}

		var changed = false;
		for (var i = 0; i < values.Length; i++)
		{
			var flag = Convert.ToUInt64(values[i], System.Globalization.CultureInfo.InvariantCulture);
			if (!IsSingleFlag(flag))
			{
				continue;
			}

			var on = (bits & flag) == flag;
			ImGui.PushID(i);
			if (ComboItem("##flag", itemLabel?.Invoke(values[i]) ?? EnumValues<T>.Labels[i], on, false))
			{
				bits = on ? bits & ~flag : bits | flag;
				changed = true;
			}

			ImGui.PopID();
		}

		if (changed)
		{
			value = (T)Enum.ToObject(typeof(T), bits);
		}

		return changed;
	}

	private static bool IsSingleFlag(ulong flag)
	{
		return flag != 0 && (flag & (flag - 1)) == 0;
	}

	private static string MultiPreview(IReadOnlyList<string> items, ISet<int> selected, string emptyText, float width)
	{
		var names = new List<string>(selected.Count);
		for (var i = 0; i < items.Count; i++)
		{
			if (selected.Contains(i))
			{
				names.Add(items[i]);
			}
		}

		return JoinPreview(names, emptyText, width);
	}

	private static string JoinPreview(List<string> names, string emptyText, float width)
	{
		if (names.Count == 0)
		{
			return M3Fork.T(emptyText);
		}

		var joined = string.Join(", ", names);
		var room = width - (ComboTextInset * 2f) - ComboChevronWidth;
		return names.Count > 1 && ImGui.CalcTextSize(joined).X > room ? string.Format(M3Fork.T("{0} selected"), names.Count) : joined;
	}
}
