# Ideology Badges

Ideology Badges is a focused RimWorld 1.6 mod that adds each pawn's current ideology symbol to the upper-right of their portrait in the vanilla colonist bar. It reads the ideology during every draw, so conversion changes appear without cache invalidation or a restart.

## Requirements

- RimWorld 1.6
- Ideology DLC
- Harmony

## Installation

Copy the `IdeologyBadges` directory into RimWorld's `Mods` directory. In the mod manager, enable Harmony, Ideology, and Ideology Badges, with Harmony and Ideology loaded before this mod.

## Build

The project targets .NET Framework 4.7.2 and writes the release DLL directly to `Assemblies/`:

```sh
xbuild Source/IdeologyBadges/IdeologyBadges.csproj /p:Configuration=Release
```

On a default macOS Steam installation, the project auto-detects RimWorld's `Managed` directory and Harmony's Workshop installation. Elsewhere, either pass `RimWorldManagedDir` and `HarmonyDir` as MSBuild properties or copy `Source/IdeologyBadges/Local.props.example` to the ignored `Source/IdeologyBadges/Local.props` and set both paths there. `RimWorldManagedDir` must contain `Assembly-CSharp.dll`; `HarmonyDir` must contain `0Harmony.dll`. Game and framework DLLs are referenced in place and are not copied into this repository.

Mono's deprecated `xbuild` may report a generic toolset warning for the 4.7.2 target even when it correctly selects Mono's `4.7.2-api` references. The compiler output should still contain no source warnings or errors; current MSBuild installations do not emit that legacy `xbuild` warning.

## Automated tests

The repository includes a dependency-free executable test harness. The `Test` target builds both the production DLL and the tests, resolves the installed game assemblies without loading RimWorld's bundled runtime libraries, runs every test, and returns a nonzero exit code on failure:

```sh
xbuild Tests/IdeologyBadges.Tests/IdeologyBadges.Tests.csproj /t:Test /p:Configuration=Release
```

The automated tests cover:

- exact upper-right badge and backing rectangles at normal scale
- proportional badge layout at a larger colonist-bar scale
- safe rejection of zero, non-finite, and undersized UI inputs
- the exact `ColonistBarColonistDrawer.DrawColonist(Rect, Pawn, Map, bool, bool)` Harmony target
- the postfix, startup annotation, and unique Harmony ID contracts
- the installed RimWorld 1.6 `Pawn.Ideo`, `Ideo.Icon`, `Ideo.Color`, and `Ideo.DrawIcon(Rect)` API contracts

For a TDD-style loop, add or change a test in `Tests/IdeologyBadges.Tests/Program.cs`, run the target to observe the failure, implement the smallest production change, and rerun until green. No NuGet download or external test framework is required.

## Steam Workshop publishing

Do not upload the development repository itself: RimWorld passes the complete selected mod root to Steam, which would include `Source/`, `Tests/`, and `.git`. Instead, build and stage a clean local copy containing only `About/` and `Assemblies/`:

```sh
xbuild Tests/IdeologyBadges.Tests/IdeologyBadges.Tests.csproj /t:Test /p:Configuration=Release
./tools/stage-mod.sh
```

The staging script defaults to the macOS Steam installation. On another installation, set `RIMWORLD_MODS_DIR` to RimWorld's local `Mods` directory. It validates the required DLL and sub-1 MiB preview, refuses unexpected target content, and preserves `About/PublishedFileId.txt` after Steam creates it.

For the first upload, launch RimWorld through Steam, enable development mode, open **Mods**, select **Ideology Badges**, and choose **Advanced → Upload on Steam**. After the upload, run `./tools/stage-mod.sh` once more to copy the generated Workshop ID back into the source repository. Keep that file: subsequent uploads with the same ID update the existing Workshop item instead of creating another one.

## Verified RimWorld 1.6 API and implementation

Inspection used the installed `Assembly-CSharp.dll` version `1.6.9676.17924` and its IL metadata.

- `RimWorld.ColonistBar.ColonistBarOnGUI()` creates the scaled entry rectangle and delegates each pawn entry to `RimWorld.ColonistBarColonistDrawer.DrawColonist(Rect, Pawn, Map, bool, bool)`.
- `DrawColonist` renders the portrait, lower-left activity/role/faction icons, selection/death overlays, and the bottom pawn label. A postfix on this public per-pawn method provides both the pawn and entry rectangle without replacing vanilla rendering.
- `Pawn.Ideo` returns the pawn's current `Pawn_IdeoTracker.Ideo`. `Ideo.Icon` exposes the existing symbol texture, `Ideo.Color` exposes its display color, and `Ideo.DrawIcon(Rect)` applies that color while restoring `GUI.color`.
- The postfix skips null or invalid data, draws a small dark backing and a 14 px badge at 100% colonist-bar scale, and restores the incoming GUI color in a `finally` block. It performs no mod-side ideology cache.

The upper-right avoids vanilla's lower-left status icon row and bottom pawn label. Normal selection, clicking, dragging, drafting, and other colonist-bar behavior remain in vanilla code.

## Validation status

The release DLL and automated test executable were compiled against the installed RimWorld 1.6 and Harmony assemblies. All automated layout and API-contract tests pass. XML parsing and assembly-reference inspection also pass. RimWorld was not launched for interactive visual testing in this remote session, so the in-game checks below remain required; an external runner cannot prove Unity rendering order, visual appearance, or colonist-bar interaction behavior.

## Manual test checklist

1. Enable Harmony.
2. Enable Ideology.
3. Enable Ideology Badges.
4. Start or load a colony with multiple pawns.
5. Verify ideology badges appear on the vanilla colonist bar.
6. Verify pawns following different ideologies show the appropriate different symbols.
7. Convert a pawn to another ideology.
8. Confirm the badge changes without restarting RimWorld.
9. Draft and undraft pawns.
10. Select different pawns from the colonist bar.
11. Save and reload the game.
12. Check the RimWorld log for exceptions or Harmony patch errors.
13. Verify normal colonist-bar overlays and interactions still work.

Also check a player caravan and any unusual pawn type that vanilla places on the bar; entries without valid ideology/icon data should simply have no badge.

## Known limitations

- Version 0.1 targets only the vanilla colonist bar.
- UI replacement mods may bypass the patched vanilla method or conflict visually.
- There is no settings menu.
- Badge position and size are fixed (upper-right, 14 px at 100% colonist-bar scale).

## License

Ideology Badges is open-source software released under the [MIT License](LICENSE).
