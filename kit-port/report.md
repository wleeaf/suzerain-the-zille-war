# Zille War import report

Source: /home/taceddinsancak/Desktop/Projects/suzerain/zille-war at 906a225617 (version 1.5.0). Game index 4.0.0.1.218|db 88|runtime 0.1.0|index 6, dialogue index 4.0.0.1.218|db 88|runtime 0.1.0|index 6, war index 4.0-offline.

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
  "conversations": 3,
  "lines": 105,
  "options": 70,
  "actionOptions": 10,
  "items": {
   "unittype": 8,
   "warmap": 1,
   "convedit": 2,
   "report": 9,
   "warop": 1,
   "facts": 1,
   "relation": 1,
   "news": 34,
   "decision": 16
  },
  "variables": 57,
  "dataFiles": 17,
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
- **conversation “After Konstantium” (36 nodes; 3 shared sections, 0 action options)**: ZilleWar/Early/RoadToWar (DeclarationSpeech.cs:200) → conversation ZilleWar_RoadToWar (automatic)
- **conversation “Address from the Balcony” (145 nodes; 0 shared sections, 10 action options)**: ZilleWar/Early/BalconyDeclaration (DeclarationSpeech.cs:295) → conversation ZilleWar_BalconyDeclaration (automatic)
- **conversation “Home from Konstantium” (19 nodes; 0 shared sections, 0 action options)**: ZilleWar/Early/HomeFromKonstantium (AnHomecoming.cs:79) → conversation ZilleWar_HomeFromKonstantium (automatic)
- **7 changes on the AN conversation (the King’s reply)**: AnDiagnostics.Register (AnDiagnostics.cs:48), Vanilla.AppendScript by 3.1 entry id → game conversation edit ZilleWar_Edit_ANReply (automatic)
- **the declaration of war at the AN (120 nodes; 3 shared sections, 5 action options)**: AnDeclaration.Register (AnDeclaration.cs:78), a ConversationInjection gated on 3 lines → game conversation edit ZilleWar_Edit_ANDeclaration: an option added to the menus after 3 lines (automatic)
- **after-action dispatch, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase1_Won (Phase I against Zille, the direct assault (no War Council orders), tiles 30, 33, 1 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase1_Lost (Phase I against Zille, the direct assault (no War Council orders), no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **Operation: Northern Crown - Phase I: 4 garrison layouts by the strength meter (Strong, Default, Strained, Starved), 108 tile setups, 3 supply lines, 8 cities**: ZilleOperation.BuildNext / BuildWarOperation (ZilleOperation.cs:56-330), Plan, Garrison, run in the interpreter → war operation ZilleWar_Op_NorthernCrown (automatic)
- **the war's state: 5 facts (at war, over, Zille held, two wars, the AN protocol cleared)**: WarFlags.Sync (WarFlags.cs:55-86), run every step → facts ZilleWar_Facts_War (automatic)
- **Wehlen at war while the war lasts**: WarState.Apply and the Relations_Wehlen patch (WarState.cs:28-110) → foreign relation ZilleWar_Relation_WehlenAtWar (automatic)
- **16 city events (4 with a second text for a return), 34 news articles and 7 reports they publish**: CityEvents.All (CityEvents.cs:106-401), run in the interpreter with each option’s consequences recorded → decisions ZW_Decision_War_*, news ZilleWar_News_City_*, reports ZilleWar_Report_City_* (automatic)
- **16 war map events (a capture and a loss on each city tile of Phase I)**: ZilleOperation.CityChangeEvents (ZilleOperation.cs:360-386) → events of ZilleWar_Op_NorthernCrown (automatic)
- **57 memory items (of 952 the 3.1 mod registered)**: Variables.Register, types from use → memory items (automatic)

## Mapped by hand

- **when “After Konstantium” is offered** (DeclarationSpeech.cs:176): DeclarationSpeech.OnStep (DeclarationSpeech.cs:126-160): Turn 4, after the AN, before the winery, when war was not declared at the AN. The 3.1 mod added the scene from C# each step; the port places it after Turn04_FPnT_ANSouthMerkopa, shown when !ZilleWar.War_Declared
- **when “Address from the Balcony” is offered** (DeclarationSpeech.cs:176): DeclarationSpeech.OnStep (DeclarationSpeech.cs:156-163): offered once the King chose war after Konstantium. The 3.1 mod added the scene from C# each step; the port places it after ZilleWar_RoadToWar, shown when ZilleWar.T4_RoadToWar == "war"; on its end EnableToken("Rizia_Event_Zille");
- **when “Home from Konstantium” is offered** (AnHomecoming.cs:45): AnHomecoming.OnStep (AnHomecoming.cs:45-75): Turn 4, the evening of a declaration at the AN, before the winery; never after the balcony speech. Placed in the step after the AN (with the road to war, which a declaration at the AN skips). The 3.1 mod added the scene from C# each step; the port places it with ZilleWar_RoadToWar, shown when ZilleWar.War_Declared == true && ZilleWar.War_DeclaredHow != "speech" && ZilleWar.War_Active == true
- **when Operation: Northern Crown - Phase I is offered** (WarCouncil.cs:540-560, ZilleOperation.cs:79): the 3.1 mod built the phase when its turn came (phase = turn - 3) and the War Council had met; the port places it after the balcony speech, shown when ZilleWar.War_Declared
- **the occupied Rizian towns (Mave Nortus, Dapalle, Balle, Jales)** (WarFlags.cs:66-72): 3.1 read them off the war map every step; a fact can’t see who holds a tile, so the town’s loss and liberation events set and clear its flag
- **the garrison weakened by an event choice** (CityEvents.Weaken (CityEvents.cs:63-69)): a C# if; it is an “if … then” change: if ZilleWar.War_Zille_Strength > 3 then ZilleWar.War_Zille_Strength -= 1
- **each city story told once per playthrough** (CityEvents.News and Dispatch (CityEvents.cs:80-97)): WorldSystems.Once; a kit news article or report is published once whatever asks for it again

## Not converted

- **the dispatch as it changes with the phase played** (AfterAction.cs): the 3.1 dispatch is written at the phase’s end from the map, the losses, the War Council’s orders and earlier phases (about 150 sentence templates); a kit report holds one text, so two outcomes are kept (gap F10)
- **the War Council’s orders on the board (approach, navy, bombardment)** (WarCouncil.cs, ZilleOperation.cs:200-245): the slice has no War Council yet; the board is the one for no orders (a direct assault), as 3.1 built it before the first council
- **Phases II and III and the strength meter’s levers** (ZilleCampaign.cs, SupplyWar.cs): later slices; Phase I reads the meter only to pick its garrison
- **the liberated and defeated flags** (ZilleCampaign.cs:498-503): set when the last phase is booked (Phase III, a later slice); the facts read them
- **the type of ZilleWar.War_Zille_Operation_Won**: never compared, set or read with a type in 3.1; kept as yes/no

## Problems

None.

## Compile check

0 errors, 9 warnings.

- Every way out of a question menu is “only once” or has a rule. When none of them shows, the player is stuck in the menu.
- Event 2 happens when the enemy takes tile 1, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 4 happens when the enemy takes tile 2, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 6 happens when the enemy takes tile 3, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 8 happens when the enemy takes tile 4, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 9 happens when the player takes tile 46, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 11 happens when the player takes tile 47, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 13 happens when the player takes tile 48, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 15 happens when the player takes tile 49, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
