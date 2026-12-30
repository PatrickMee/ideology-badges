# Ideology Badges

Ideology Badges is a focused RimWorld 1.6 and 1.7 mod that adds each pawn's current ideology symbol to the upper-right of their portrait in the vanilla colonist bar. It reads the ideology during every draw, so conversion changes appear without cache invalidation or a restart.

## Requirements

- RimWorld 1.6 or 1.7
- Ideology DLC
- Harmony

## Installation

Subscribe on [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3789641726) for the published release. To test a local build, copy About, LoadFolders.xml, Assemblies, 1.7 and LICENSE into Mods/IdeologyBadges. Select the local copy and load Harmony and Ideology before it.

## Build and test

For 1.7 use the .NET 10 SDK and the 1.7 edition of Harmony. From the repository root run

```sh
dotnet build Tests/IdeologyBadges.Tests17.csproj -c Release -t:Test
```

This builds the mod into `1.7/Assemblies` and runs the tests, including live Harmony registration against the installed game assembly. For a build alone use `dotnet build Source/IdeologyBadges17.csproj -c Release`. The default macOS Steam paths are in Build17.props. Override RimWorld17Dir (containing Assembly-CSharp.dll and UnityStubs.dll) and Harmony17Dir (containing 0Harmony.dll) in Source/IdeologyBadges/Local.props or with -p properties.

LoadFolders.xml selects only the root for 1.6 and only the 1.7 folder for 1.7. The existing 1.6 DLL stays in Assemblies. To rebuild it separately with Mono, set RimWorldManagedDir and HarmonyDir to the 1.6 Managed and Harmony 1.6/Assemblies folders in Local.props using Local.props.example. Run `xbuild Tests/IdeologyBadges.Tests/IdeologyBadges.Tests.csproj /t:Test /p:Configuration=Release`.

## Automated tests

- exact upper-right badge and backing rectangles at normal scale
- proportional badge layout at a larger colonist-bar scale
- safe rejection of zero, non-finite, and undersized UI inputs
- the exact `ColonistBarColonistDrawer.DrawColonist(Rect, Pawn, Map, bool, bool)` Harmony target
- the postfix, startup annotation, and unique Harmony ID contracts
- the installed game's `Pawn.Ideo`, `Ideo.Icon`, `Ideo.Color`, and `Ideo.DrawIcon(Rect)` API contracts

For a TDD-style loop, add or change a test in `Tests/IdeologyBadges.Tests/Program.cs`, run the target to observe the failure, implement the smallest production change, and rerun until green. No NuGet download or external test framework is required.

## Steam Workshop publishing

After the tests pass, run `./tools/stage-mod.sh` to copy the release files into RimWorld.app/Mods/IdeologyBadges. Set RIMWORLD_MODS_DIR for a different installation. Restart the game and test the local copy. Keep About/PublishedFileId.txt (3789641726) when updating the existing Workshop listing. Staging does not publish anything.

## Verified RimWorld API and implementation

The 1.6 and 1.7 builds share the same drawing code. RimWorld 1.7.5041 uses UnityStubs and .NET 10.

- `RimWorld.ColonistBar.ColonistBarOnGUI()` creates the scaled entry rectangle and delegates each pawn entry to `RimWorld.ColonistBarColonistDrawer.DrawColonist(Rect, Pawn, Map, bool, bool)`.
- `DrawColonist` renders the portrait, lower-left activity/role/faction icons, selection/death overlays, and the bottom pawn label. A postfix on this public per-pawn method provides both the pawn and entry rectangle without replacing vanilla rendering.
- `Pawn.Ideo` returns the pawn's current `Pawn_IdeoTracker.Ideo`. `Ideo.Icon` exposes the existing symbol texture, `Ideo.Color` exposes its display color, and `Ideo.DrawIcon(Rect)` applies that color while restoring `GUI.color`.
- The postfix skips null or invalid data, draws a small dark backing and a 14 px badge at 100% colonist-bar scale, and restores the incoming GUI color in a `finally` block. It performs no mod-side ideology cache.

The upper-right avoids vanilla's lower-left status icon row and bottom pawn label. Normal selection, clicking, dragging, drafting, and other colonist-bar behavior remain in vanilla code.

## Validation status

The 1.7 quick test initialized a new game with Harmony, Core, Ideology and Ideology Badges. Visual placement, conversions and interactions still need in-game confirmation.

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
