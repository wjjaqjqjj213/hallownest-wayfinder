# Third-party notices

Hallownest Wayfinder is distributed under GNU GPL version 3. See `LICENSE`.

## Vanilla transition facts

`Assets/vanilla_transitions.txt` is a reduced, mechanically transformed list
of factual vanilla scene/door connections derived from transition metadata in:

- RandomizerMod — https://github.com/homothetyhk/RandomizerMod
- Copyright its contributors.
- Source project license: GNU LGPL version 2.1.
- A copy is included at `THIRD_PARTY_LICENSES/RandomizerMod-LGPL-2.1.txt`.

The factual mapping between vanilla grub locations and scene identifiers used
by the `Larvas 46/46` route was checked against ItemChanger's public location
data:

- ItemChanger — https://github.com/homothetyhk/HollowKnight.ItemChanger
- Copyright its contributors.
- Source project license: GNU LGPL version 2.1.
- The LGPL 2.1 text is included at
  `THIRD_PARTY_LICENSES/RandomizerMod-LGPL-2.1.txt`.

Hallownest Wayfinder does not include or link the ItemChanger binary. Route
descriptions and tracking code were written independently.

The Hallownest Wayfinder graph loader and breadth-first search implementation were
written independently for this project. No RCPathfinder or RandoMapCore code is
included in the Hallownest Wayfinder binary.

## 112% completion route

The route order is adapted from Almech Alfarion's Steam guide, "112% Completion
Walkthrough with Maps":

https://steamcommunity.com/sharedfiles/filedetails/?id=3005043947

Hallownest Wayfinder uses original, concise Portuguese and English instructions
written for the in-game HUD and does not redistribute the guide's map images.

## Five-hour speedrun route

The route order is adapted from fireb0rn's Steam guide, "Hollow Knight - 5 Hour
Speedrun Achievement Guide by a Speedrunner":

https://steamcommunity.com/sharedfiles/filedetails/?id=1861523602

Hallownest Wayfinder uses original, concise Portuguese instructions written for
the in-game HUD and does not redistribute the guide's route-map images.

The following GPL projects were studied for interoperability and architectural
reference, but their binaries are not bundled:

- RCPathfinder — https://github.com/syyePhenomenol/RCPathfinder
- MapChanger — https://github.com/syyePhenomenol/MapChanger
- VanillaMapMod — https://github.com/syyePhenomenol/HollowKnight.VanillaMapMod
- RandoMapMod — https://github.com/syyePhenomenol/RandoMapMod

ConnectionMetadataInjector (MIT) was also inspected:
https://github.com/BadMagic100/ConnectionMetadataInjector

## CI runtime facades (.github/actions/setup-hk-refs/runtime-facades/)

These two assemblies are build-time reference facades used only by the
GitHub Actions CI workflow to replace mismatched copies inside the pinned
vanilla reference archive. They are NOT distributed with the mod, NOT
loaded by the game, and NOT part of any release artifact
(`Publish.zip` contains only `HallownestWayfinder.dll` and
`HallownestWayfinder.pdb`).

- `netstandard.dll` (SHA-256 `6ae62e082dc494a2433984177f60ca4db5fae69b1f360a8b33754172b310b8c5`)
  - netstandard 2.1.0.0 runtime facade, taken from the Hollow Knight 1.5.12620 managed runtime set.
  - Purpose: the pinned vanilla archive ships netstandard 2.0.0.0 while game
    assemblies unify to netstandard 2.1.0.0; the mismatch triggers MSB3277
    (fatal under `-warnaserror`) and CS1705.
  - Copyright .NET Foundation / Microsoft, MIT license.

- `Newtonsoft.Json.dll` (SHA-256 `a56146202232958f46bd6a28b5a7da166aea123ee0d646735a46e5c341dfbf1f`)
  - Newtonsoft.Json 13.0.0.0, taken from the Hollow Knight 1.5.12620 managed runtime set.
  - Purpose: the pinned vanilla archive ships 11.0.0.0 while the v78 runtime
    and the mod's compatibility contract expect 13.0.0.0.
  - Copyright James Newton-King, MIT license (https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md).
