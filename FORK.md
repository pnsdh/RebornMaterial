# The pnsdh fork of RebornMaterial

This is a fork of [LTS-FFXIV/RebornMaterial](https://github.com/LTS-FFXIV/RebornMaterial) for plugins used with Korean (and other CJK) text. It stays as close to upstream as it can, so that upstream merges in cleanly:

- The fork's own code is in `RebornMaterial/M3Fork*.cs`, which upstream never touches.
- Upstream files change only where they have to. Those lines call into `M3Fork` or carry a `Fork:` comment. `git diff upstream/main -- RebornMaterial` shows every one of them.

## Using it from a plugin

- **Language.** The library's own text (tooltips, menus, buttons, the appearance page and so on) comes in English and Korean. `M3Fork.Language` picks the language: `"ko"` or `"en"`. Left null, it follows Dalamud's UI language. A plugin with its own language setting should set it from that setting.
- **Rewording library text.** `M3Fork.Localize` is asked before the built-in table. Return the text unchanged to keep the built-in wording.
- **Library constants a plugin shows itself.** Pass constants such as `M3Appearance.PageLabel` through `M3Fork.T`, for example when building navigation pages.
- **Fonts.** Call `M3Fork.PreloadFonts()` early, for example on the first draw. It builds the type scale before windows open, so they don't open in a stand-in font.
- **Scrollbar.** Override `M3ShellWindow.AlwaysShowScrollbar` to keep the page scrollbar shown. Rows then don't shift sideways when a page grows long enough to scroll.

## What the fork changes

- **Fonts.** Titles, headlines and labels keep upstream's Axis game font.
  - On the Korean Dalamud they're drawn in the game's Korean Axis (KrnAxis, Hangul included) at every size. Dalamud maps it from 14px up (only up to 24px before its November 2026 builds), so smaller sizes are shrunk from 14px.
  - Without KrnAxis, Hangul is filled in from Dalamud's Noto.
- **Type scale.**
  - Each step is upstream's pixel size over its 16px default, taken as a ratio of Dalamud's default font size. Headings so never end up smaller than body text when the default font is large.
  - Steps below body text never go under 0.85 of it, since small Hangul gets hard to read.
  - The only change in `M3.cs` is `SizedFont`.
- **Icons.**
  - Icons use a Font Awesome font that follows the text size (`M3Fork.IconFont`).
  - They're centred on the glyph's inked shape, not its advance box.
  - Leading icons in navigation drawers, trees and setting rows sit in a fixed-width slot, so the labels after them line up.
  - A card title's icon is centred on the title line.
- **Strings.** Translation happens inside the shared widgets, not where upstream writes its text. Buttons, tooltips, menus, setting rows, cards, text, the top app bar, banners, empty states, dialogs, snackbars and search fields pass the text they're given through `M3Fork.T`. Each such entry point has one added line marked `Fork: translatable`.
  - Upstream's plain English literals therefore need no change.
  - Text built from pieces or carrying a value is wrapped where it is made, as a format string: `string.Format(M3Fork.T("Open {0}"), name)`.
  - The Korean table is in `M3Fork.Strings.cs`.
- **Colour picker.** The colour choices' custom swatch is drawn as a colour wheel, or ringed with hues once a colour of your own is picked. It then reads as the picker rather than another preset.
- **Upstream fixes kept here.**
  - Chart axis labels no longer run into each other at the plot's edge.
  - A bare `null` among `ImFontPtr` values no longer becomes a null-pointer font. That font pushed the atlas default and ignored the text size.
  - A splitter no longer snaps back to where it was right after a double-click resets it.

## Merging upstream

`.github/workflows/sync-upstream.yaml` merges upstream every day. A clean merge that builds is pushed to `main`. Anything else fails the run, which GitHub emails about. The run's summary says why it failed.

The run fails in these cases:

- the merge conflicts
- the merged library doesn't build
- the push is refused
- the merge was pushed, but upstream added strings the Korean table doesn't cover

To merge by hand:

1. Start the merge: `git fetch upstream && git merge upstream/main`.
2. Resolve conflicts by taking upstream's version of the lines, then putting the fork's change back on top. The fork's change is the `M3Fork` call or the `Fork:` line. Don't keep the fork's older copy of upstream code.
3. If upstream wrapped a plain literal in something new, check that it still reaches a translated entry point. Text built with `$"..."` around a value needs the format-string wrap.
4. Run `python tools/check-strings.py` and handle each string it reports:
   - Text that is shown: add its Korean to `M3Fork.Strings.cs`.
   - Text that is never shown (an id, a format, a log line): add it to `tools/check-strings-ignore.txt`.
   - Interpolated text: wrap it as a format string.
5. Build: `dotnet build -c Release RebornMaterial/RebornMaterial.csproj`.
6. Push `main`.

The script only checks that the table has a translation. Text that still shows in English in game skips the shared widgets. Wrap it in `M3Fork.T` where it is drawn.
