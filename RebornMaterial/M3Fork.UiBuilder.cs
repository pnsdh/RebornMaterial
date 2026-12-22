// Fork: inside this library, UiBuilder.IconFont means the icon font that follows the text size, so upstream's icon
// code needs no edits and new upstream code picks it up too. A static member upstream starts using has to be added
// here (the build fails until it is). Dalamud's own class is still Dalamud.Interface.UiBuilder.
global using UiBuilder = RebornMaterial.M3ForkUiBuilder;

namespace RebornMaterial;

internal static class M3ForkUiBuilder
{
	public static ImFontPtr IconFont => M3Fork.IconFont;

	public static ImFontPtr MonoFont => Dalamud.Interface.UiBuilder.MonoFont;
}
