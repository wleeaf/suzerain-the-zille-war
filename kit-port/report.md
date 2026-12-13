# Zille War import report

Source: /home/taceddinsancak/Desktop/Projects/suzerain/zille-war at 829b13bb51 (version 1.5.0). Game index 4.0.0.1.218|db 88|runtime 0.1.0|index 6, dialogue index 4.0.0.1.218|db 88|runtime 0.1.0|index 6, war index 4.0-offline.

## Coverage

```
{
 "source": {
  "files": 114,
  "conversations": 187,
  "nodes": 7540,
  "variables": 958,
  "vanillaOps": 1462,
  "skipped": 37
 },
 "slice": {
  "conversations": 2,
  "lines": 165,
  "options": 99,
  "actionOptions": 14,
  "items": {
   "unittype": 8,
   "warmap": 1,
   "convedit": 1,
   "report": 2,
   "warop": 1
  },
  "variables": 29,
  "dataFiles": 15,
  "kitFiles": 3
 },
 "skippedBySource": [
  [
   "a game event handler",
   13
  ],
  [
   "Trace.GetMethod",
   4
  ],
  [
   "WarNavalBlockadeManager.GetMethods",
   4
  ],
  [
   "WarSupplyLineManager.GetMethods",
   3
  ],
  [
   "WarTileManager.GetMethods",
   3
  ],
  [
   "WarTokenManager.GetMethods",
   2
  ],
  [
   "WarObjectiveManager.GetMethods",
   2
  ],
  [
   "Path.Combine",
   2
  ],
  [
   "WarSupplyLine.GetMethods",
   1
  ],
  [
   "WarTile.GetMethods",
   1
  ],
  [
   "flag, which needed the game",
   1
  ],
  [
   "the property Core.DevKeys, set at run time",
   1
  ]
 ]
}
```

## References to the game (3.1 to 4.0)

```
{
 "total": {
  "refs": 2432,
  "resolve": 2432,
  "pct": 100
 },
 "entries": {
  "refs": 1957,
  "resolve": 1957,
  "pct": 100,
  "by": {
   "articy": 1951,
   "pin": 5,
   "articy-changed": 1
  }
 },
 "articyIds": {
  "refs": 5,
  "resolve": 5,
  "pct": 100
 },
 "conversations": {
  "refs": 104,
  "resolve": 104,
  "pct": 100
 },
 "variables": {
  "refs": 226,
  "resolve": 226,
  "pct": 100,
  "unknownOn31": 0
 },
 "speakers": {
  "refs": 35,
  "resolve": 35,
  "pct": 100
 },
 "entities": {
  "refs": 105,
  "resolve": 105,
  "pct": 100,
  "by": {
   "instruction": 8,
   "report": 36,
   "fragment": 14,
   "news": 47
  }
 },
 "luaFunctions": {
  "refs": 12,
  "resolve": 12,
  "pct": 100
 },
 "sourceVariables": {
  "refs": 354,
  "resolve": 349,
  "pct": 98.6
 },
 "sourceRecords": {
  "refs": 531,
  "resolve": 470,
  "pct": 88.5
 }
}
```

## Converted

- **city Zille**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_Zille (automatic)
- **city Nanta**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_Nanta (automatic)
- **city Isor**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_Isor (automatic)
- **city Auremina**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_Auremina (automatic)
- **city Mave Nortus**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_MaveNortus (automatic)
- **city Dapalle**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_Dapalle (automatic)
- **city Balle**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_Balle (automatic)
- **city Jales**: ZilleData towns, UnitTypes.City (ZilleOperation.cs:290-300) → unit type ZilleWar_City_Jales (automatic)
- **war map (134 tiles)**: assets/UserData/ZilleWar/map (sheet panels, tile masks, zille_tiles.json) → war map ZilleWar_Map_Zille (automatic)
- **conversation “After Konstantium” (36 nodes; 4 lines written once per branch, 0 action options)**: ZilleWar/Early/RoadToWar (DeclarationSpeech.cs:200) → conversation ZilleWar_RoadToWar (automatic)
- **conversation “Address from the Balcony” (145 nodes; 35 lines written once per branch, 14 action options)**: ZilleWar/Early/BalconyDeclaration (DeclarationSpeech.cs:295) → conversation ZilleWar_BalconyDeclaration (automatic)
- **7 changes on the AN conversation (the King’s reply)**: AnDiagnostics.Register (AnDiagnostics.cs:48), Vanilla.AppendScript by 3.1 entry id → game conversation edit ZilleWar_Edit_ANReply (automatic)
- **after-action dispatch, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase1_Won (Phase I against Zille, the direct assault (no War Council orders), tiles 30, 33, 1 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase1_Lost (Phase I against Zille, the direct assault (no War Council orders), no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **Operation: Northern Crown - Phase I: 4 garrison layouts by the strength meter (Strong, Default, Strained, Starved), 108 tile setups, 3 supply lines, 8 cities**: ZilleOperation.BuildNext / BuildWarOperation (ZilleOperation.cs:56-330), Plan, Garrison, run in the interpreter → war operation ZilleWar_Op_NorthernCrown (automatic)
- **29 memory items (of 952 the 3.1 mod registered)**: Variables.Register, types from use → memory items (automatic)

## Mapped by hand

- **when “After Konstantium” is offered** (DeclarationSpeech.cs:176): DeclarationSpeech.OnStep (DeclarationSpeech.cs:126-160): Turn 4, after the AN, before the winery, when war was not declared at the AN. The 3.1 mod added the scene from C# each step; the port places it after Turn04_FPnT_ANSouthMerkopa, shown when !ZilleWar.War_Declared
- **when “Address from the Balcony” is offered** (DeclarationSpeech.cs:176): DeclarationSpeech.OnStep (DeclarationSpeech.cs:156-163): offered once the King chose war after Konstantium. The 3.1 mod added the scene from C# each step; the port places it after ZilleWar_RoadToWar, shown when ZilleWar.T4_RoadToWar == "war"; on its end EnableToken("Rizia_Event_Zille");
- **when Operation: Northern Crown - Phase I is offered** (WarCouncil.cs:540-560, ZilleOperation.cs:79): the 3.1 mod built the phase when its turn came (phase = turn - 3) and the War Council had met; the port places it after the balcony speech, shown when ZilleWar.War_Declared

## Not converted

- **the dispatch as it changes with the phase played** (AfterAction.cs): the 3.1 dispatch is written at the phase’s end from the map, the losses, the War Council’s orders and earlier phases (about 150 sentence templates); a kit report holds one text, so two outcomes are kept (gap F10)
- **the War Council’s orders on the board (approach, navy, bombardment)** (WarCouncil.cs, ZilleOperation.cs:200-245): the slice has no War Council yet; the board is the one for no orders (a direct assault), as 3.1 built it before the first council
- **city capture and loss events** (CityEvents.cs, ZilleOperation.cs:361-387): a later slice (F11)
- **Phases II and III and the strength meter’s levers** (ZilleCampaign.cs, SupplyWar.cs): later slices; Phase I reads the meter only to pick its garrison
- **the type of ZilleWar.War_Zille_Operation_Won**: never compared, set or read with a type in 3.1; kept as yes/no

## Problems

None.

## Compile check

0 errors, 1 warnings.

- Every way out of a question menu is “only once” or has a rule. When none of them shows, the player is stuck in the menu.
