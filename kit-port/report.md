# Zille War import report

Source: /home/taceddinsancak/Desktop/Projects/suzerain/zille-war at 7cfc6ff1f5 (version 1.5.0). Game index 4.0.0.1.218|db 88|runtime 0.1.0|index 6, dialogue index 4.0.0.1.218|db 88|runtime 0.1.0|index 6, war index 4.0-offline.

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
  "conversations": 4,
  "lines": 1666,
  "options": 229,
  "actionOptions": 11,
  "items": {
   "unittype": 8,
   "warmap": 1,
   "convedit": 2,
   "report": 15,
   "warop": 1,
   "facts": 2,
   "relation": 1,
   "news": 34,
   "decision": 16
  },
  "variables": 219,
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
- **after-action dispatch, phase 1, Harbor, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase1_Won (phase 1 against Zille, tiles 30, 33, 1, 1 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 1, Harbor, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase1_Lost (phase 1 against Zille, no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 2, Harbor, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase2_Won (version for ZilleWar.Council_Phase2Objective == "Harbor") (phase 2 against Zille and 1 phase(s) missed, tiles 30, 33, 1, 1 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 2, Wall, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase2_Won (phase 2 against Auremina after Harbor won, tiles 11, 13, 4, 4 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 2, Harbor, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase2_Lost (version for ZilleWar.Council_Phase2Objective == "Harbor") (phase 2 against Zille and 1 phase(s) missed, no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 2, Wall, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase2_Lost (phase 2 against Auremina after Harbor won, no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 3, Harbor, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase3_Won (version for ZilleWar.Council_Phase3Objective == "Harbor") (phase 3 against Zille and 2 phase(s) missed, tiles 30, 33, 1, 1 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 3, Wall, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase3_Won (version for ZilleWar.Council_Phase3Objective == "Wall") (phase 3 against Auremina after Harbor won and 1 phase(s) missed, tiles 11, 13, 4, 4 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 3, Ports, won**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase3_Won (phase 3 against Isor and Nanta after Harbor, Wall won, tiles 18, 7, 37, 3, 3, 2 taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 3, Harbor, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase3_Lost (version for ZilleWar.Council_Phase3Objective == "Harbor") (phase 3 against Zille and 2 phase(s) missed, no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 3, Wall, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase3_Lost (version for ZilleWar.Council_Phase3Objective == "Wall") (phase 3 against Auremina after Harbor won and 1 phase(s) missed, no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **after-action dispatch, phase 3, Ports, lost**: AfterAction.FullReport (AfterAction.cs:198-259), run on a set outcome → report ZilleWar_Report_Phase3_Lost (phase 3 against Isor and Nanta after Harbor, Wall won, no ground taken, 4 Rizian and 9 Wehzek units lost) (automatic)
- **the operation’s verdict, won and lost**: ZilleReports.Register (ZilleReports.cs:15-30) → reports ZilleWar_Report_Operation_Won, ZilleWar_Report_Operation_Lost (automatic)
- **Operation: Northern Crown - Phase I: 4 garrison layouts by the strength meter (Strong, Default, Strained, Starved), 108 tile setups, 3 supply lines, 8 cities**: ZilleOperation.BuildNext / BuildWarOperation (ZilleOperation.cs:56-330), Plan, Garrison, run in the interpreter → war operation ZilleWar_Op_NorthernCrown (automatic)
- **Phases II and III, on the board the phase before left**: ZilleOperation.BuildNext with a snapshot to resume (ZilleOperation.cs:79-90), PhaseResume (PhaseResume.cs) → phases 2 and 3 of ZilleWar_Op_NorthernCrown (automatic)
- **the war's state: 7 facts (liberated, defeated, at war, over, Zille held, two wars, the AN protocol cleared)**: WarFlags.Sync (WarFlags.cs:55-86), run every step → facts ZilleWar_Facts_War (automatic)
- **Wehlen at war while the war lasts**: WarState.Apply and the Relations_Wehlen patch (WarState.cs:28-110) → foreign relation ZilleWar_Relation_WehlenAtWar (automatic)
- **16 city events (4 with a second text for a return), 34 news articles and 7 reports they publish**: CityEvents.All (CityEvents.cs:106-401), run in the interpreter with each option’s consequences recorded → decisions ZW_Decision_War_*, news ZilleWar_News_City_*, reports ZilleWar_Report_City_* (automatic)
- **16 war map events (a capture and a loss on each city tile of Phase I)**: ZilleOperation.CityChangeEvents (ZilleOperation.cs:360-386) → events of ZilleWar_Op_NorthernCrown (automatic)
- **the War Council (2230 nodes; 59 shared sections, 1 action options), coming up 3 times**: ZilleWar/Council/War (WarCouncil.cs:697) → conversation ZilleWar_Council with times ZilleWar_Council_2, ZilleWar_Council_3 (automatic)
- **what the council talks about: 64 facts (7 lists of names, 12 first-that-holds, 7 copies, 38 yes/no)**: WarCouncil.Prepare (WarCouncil.cs:382-478), run at each council → facts ZilleWar_Facts_Council (hand-mapped)
- **Wehzek landings before Phases II and III**: PhaseResume.Reinforce (PhaseResume.cs:155-215), SupplyWar.StraitReinforcements (SupplyWarRoom.cs:30-40) → two “units land” events of ZilleWar_Op_NorthernCrown (phase 2 and 3, war turn 1), units by the strait orders and the garrison's tier, near the first port Wehlen holds (Nanta, Isor, Zille) (hand-mapped)
- **219 memory items (of 952 the 3.1 mod registered)**: Variables.Register, types from use → memory items (automatic)

## Mapped by hand

- **when “After Konstantium” is offered** (DeclarationSpeech.cs:176): DeclarationSpeech.OnStep (DeclarationSpeech.cs:126-160): Turn 4, after the AN, before the winery, when war was not declared at the AN. The 3.1 mod added the scene from C# each step; the port places it after Turn04_FPnT_ANSouthMerkopa, shown when !ZilleWar.War_Declared
- **when “Address from the Balcony” is offered** (DeclarationSpeech.cs:176): DeclarationSpeech.OnStep (DeclarationSpeech.cs:156-163): offered once the King chose war after Konstantium. The 3.1 mod added the scene from C# each step; the port places it after ZilleWar_RoadToWar, shown when ZilleWar.T4_RoadToWar == "war"; on its end EnableToken("Rizia_Event_Zille");
- **when “Home from Konstantium” is offered** (AnHomecoming.cs:45): AnHomecoming.OnStep (AnHomecoming.cs:45-75): Turn 4, the evening of a declaration at the AN, before the winery; never after the balcony speech. Placed in the step after the AN (with the road to war, which a declaration at the AN skips). The 3.1 mod added the scene from C# each step; the port places it with ZilleWar_RoadToWar, shown when ZilleWar.War_Declared == true && ZilleWar.War_DeclaredHow != "speech" && ZilleWar.War_Active == true
- **the verdict’s text** (ZilleReports.SetDescription, ZilleCampaign.cs:514-519): 3.1 replaced the verdict’s text with the last phase’s dispatch; the port keeps the verdict’s own text, and the last phase’s dispatch comes as its own report
- **when each phase is offered** (WarCouncil.cs:519-570, ZilleOperation.cs:79): the 3.1 mod built the phase when its turn came (phase = turn - 3) once the War Council had given the order; the port places phase N in the step after the N-th council and shows it when ZilleWar.Council_OrderTurn == RiziaDLCSetup.CurrentTurn
- **the operation’s result** (ZilleCampaign.cs:466-503): won when all four cities are taken (ZilleWar.Unit_City_Zille_Captured == true && ZilleWar.Unit_City_Auremina_Captured == true && ZilleWar.Unit_City_Isor_Captured == true && ZilleWar.Unit_City_Nanta_Captured == true); it ends early when they are, or when the army is gone
- **the report at the end of each phase** (ZilleCampaign.cs:514-519): a change when the phase ends: the won report if the aim the council chose was taken ((ZilleWar.Council_LastObjective == "Harbor" && ZilleWar.Unit_City_Zille_Captured == true) || (ZilleWar.Council_LastObjective == "Wall" && ZilleWar.Unit_City_Auremina_Captured == true) || (ZilleWar.Council_LastObjective == "Ports" && ZilleWar.Unit_City_Isor_Captured == true && ZilleWar.Unit_City_Nanta_Captured == true)), else the lost one
- **the occupied Rizian towns (Mave Nortus, Dapalle, Balle, Jales)** (WarFlags.cs:66-72): 3.1 read them off the war map every step; a fact can’t see who holds a tile, so the town’s loss and liberation events set and clear its flag
- **the liberated and defeated flags** (ZilleCampaign.cs:498-503): 3.1 set them when the last phase was booked; here they are facts of the operation’s own result (ZilleWar.War_Op_NorthernCrown_Over, ZilleWar.War_Op_NorthernCrown_Won)
- **the garrison weakened by an event choice** (CityEvents.Weaken (CityEvents.cs:63-69)): a C# if; it is an “if … then” change: if ZilleWar.War_Zille_Strength > 3 then ZilleWar.War_Zille_Strength -= 1
- **each city story told once per playthrough** (CityEvents.News and Dispatch (CityEvents.cs:80-97)): WorldSystems.Once; a kit news article or report is published once whatever asks for it again
- **the old wall broken, Fort Moridia ours** (WarCouncil.Prepare (WarCouncil.cs:451-456)): 3.1 read them off the map; here a change when each of the 9 wall tiles (Zille ground touching Rizian ground) or Fort Moridia's tile (52) changes hands keeps a yes/no, and a fact joins the wall's
- **when the council comes up** (WarCouncil.OfferCouncil (WarCouncil.cs:310-337)): 3.1 offered it each war turn from C#; the port places it after the balcony speech (turn 4), with the Wehlen negotiations (turn 5) and with the workers' strike (turn 6), shown when ZilleWar.War_Active == true && !(ZilleWar.Unit_City_Zille_Captured == true && ZilleWar.Unit_City_Auremina_Captured == true && ZilleWar.Unit_City_Isor_Captured == true && ZilleWar.Unit_City_Nanta_Captured == true)
- **the last phase as the council reads it** (WarCouncil.Prepare, LastPhaseFacts (WarCouncil.cs:382-512)): 3.1 read the phase's record (cities won and lost, the aim, the map it started from); the port keeps the aim, the cities, the land tiles held and the losses when the council gives the order (its ending changes) and compares at the next council. The ground counts net tiles, so a phase that won and lost as many reads as "none"
- **the standing naval orders lapsing** (WarCouncil.LapseStandingOrders (WarCouncil.cs:366-380)): changes when the council begins
- **6 comparisons with nil** (WarCouncil.cs:621 (ChoosePlan) and others): 3.1 asked whether a value was never set; a memory item of the kit starts at its starting value, so they compare with that

## Not converted

- **the dispatch as it changes with the phase played** (AfterAction.cs): the 3.1 dispatch is written at the phase’s end from the map, the losses, the War Council’s orders and earlier phases (about 150 sentence templates); a kit report holds texts chosen by rule, so each phase keeps the dispatch for its aim taken or missed, with 4 Rizian and 9 Wehzek units lost (gap F10)
- **the War Council’s orders on the board (approach, navy, bombardment)** (WarCouncil.cs, ZilleOperation.cs:200-245): every phase opens on the one board (Phases II and III resume it as it was left); the forts, barrages, breaches, drop zones and landing waters 3.1 rebuilt per phase from the orders are not on it. The orders do decide the Wehzek landings
- **holding the line at the first council** (WarCouncil.cs:1304): the phases are fixed in order; when the King holds at the first council, Phase I is skipped and the next council offers Phase II on a board with no phase to resume from (not tested)
- **phases fought by the General Staff (F9)** (AutoResolve.cs): the council’s option to give the Staff full authority is kept, but its phases are still fought on the map: the kit has no auto-resolve (gap 2)
- **the liberation’s surrender of the last garrisons** (ZilleCampaign.cs:473-497): the Rizian towns still occupied stay occupied after a liberation
- **ZilleWar/Council/War: the council’s music and its “continue” pauses (66 lines)**: a sequence (PlaySceneMusic(Security); WaitForMessage(Continue);) the kit has no field for; the council plays without its music cue
- **ZilleWar/Council/War: a line or link**: reads ZilleWar.War_Zille_Strength with the default 8
- **the type of ZilleWar.Council_LastStaff**: never compared, set or read with a type in 3.1; kept as yes/no
- **the type of ZilleWar.Decree_BrenasReserves**: never compared, set or read with a type in 3.1; kept as yes/no
- **the type of ZilleWar.Decree_DeserterSafeConduct**: never compared, set or read with a type in 3.1; kept as yes/no
- **the type of ZilleWar.Decree_MerchantFleet**: never compared, set or read with a type in 3.1; kept as yes/no
- **the type of ZilleWar.Decree_WarFooting**: never compared, set or read with a type in 3.1; kept as yes/no
- **the type of ZilleWar.Decree_ZilleanLegion**: never compared, set or read with a type in 3.1; kept as yes/no
- **the type of ZilleWar.Morella_Aircraft**: never compared, set or read with a type in 3.1; kept as yes/no
- **the type of ZilleWar.War_Zille_Operation_Won**: never compared, set or read with a type in 3.1; kept as yes/no

## Problems

None.

## Compile check

0 errors, 20 warnings.

- Every way out of a question menu is “only once” or has a rule. When none of them shows, the player is stuck in the menu.
- Every way out of a question menu is “only once” or has a rule. When none of them shows, the player is stuck in the menu.
- Event 2 happens when the enemy takes tile 1, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 4 happens when the enemy takes tile 2, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 6 happens when the enemy takes tile 3, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 8 happens when the enemy takes tile 4, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 9 happens when the player takes tile 46, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 11 happens when the player takes tile 47, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 13 happens when the player takes tile 48, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 15 happens when the player takes tile 49, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 18 happens when the enemy takes tile 9, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 20 happens when the enemy takes tile 12, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 22 happens when the enemy takes tile 22, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 24 happens when the enemy takes tile 26, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 26 happens when the enemy takes tile 30, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 28 happens when the enemy takes tile 34, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 30 happens when the enemy takes tile 39, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 32 happens when the enemy takes tile 40, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 34 happens when the enemy takes tile 45, but the enemy already holds it when the operation starts, so it only happens after the tile is lost and taken back.
- Event 35 happens when the player takes tile 52, but the player already holds it when the operation starts, so it only happens after the tile is lost and taken back.
