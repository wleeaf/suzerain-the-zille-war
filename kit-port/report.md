# Zille War import report

Source: /home/taceddinsancak/Desktop/Projects/suzerain/zille-war at d01962a9b1 (version 1.5.0). Game index 4.0.0.1.220|db 91|runtime 0.6.1|index 10, dialogue index 4.0.0.1.220|db 91|runtime 0.6.1|index 11, war index 4.0-offline.

## Coverage

```
{
 "source": {
  "files": 114,
  "conversations": 187,
  "nodes": 7542,
  "variables": 1042,
  "vanillaOps": 1507,
  "skipped": 37
 },
 "slice": {
  "conversations": 17,
  "lines": 2721,
  "options": 497,
  "actionOptions": 20,
  "items": {
   "unittype": 8,
   "warmap": 1,
   "convedit": 106,
   "report": 247,
   "warop": 1,
   "facts": 18,
   "relation": 5,
   "news": 442,
   "decision": 16,
   "routine": 163,
   "decree": 50,
   "lasting": 160,
   "resource": 69,
   "situation": 36,
   "routineedit": 1,
   "decreeedit": 80,
   "textedit": 350,
   "codex": 5,
   "decisionedit": 2,
   "choicepanel": 3,
   "mappaint": 5,
   "mapstatus": 4,
   "rowsedit": 2,
   "credits": 1,
   "menulook": 1,
   "scenegate": 14,
   "instgate": 18,
   "saveimport": 1
  },
  "variables": 1084,
  "dataFiles": 31,
  "kitFiles": 8
 },
 "vanilla": {
  "conversations": 103,
  "items": 103,
  "source": {
   "hooks": 2125,
   "lineHooks": 1793,
   "optionHooks": 332,
   "requires": 995,
   "appends": 20,
   "nodes": 3414
  },
  "edits": {
   "branch": {
    "written": 609,
    "applied": 609
   },
   "option": {
    "written": 289,
    "applied": 289
   },
   "text": {
    "written": 129,
    "applied": 129
   },
   "hide": {
    "written": 439,
    "applied": 439
   },
   "changes": {
    "written": 20,
    "applied": 20
   }
  },
  "notApplied": [],
  "unresolved": [],
  "missed": []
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
  "refs": 2449,
  "resolve": 2449,
  "pct": 100
 },
 "entries": {
  "refs": 1972,
  "resolve": 1972,
  "pct": 100,
  "by": {
   "articy": 1966,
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
  "refs": 105,
  "resolve": 105,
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
  "refs": 106,
  "resolve": 106,
  "pct": 100,
  "by": {
   "instruction": 8,
   "report": 37,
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
- **the operation’s verdict, won and lost**: ZilleReports.Register (ZilleReports.cs:15-30) → reports ZilleWar_Report_Operation_Won, ZilleWar_Report_Operation_Lost (automatic)
- **Operation: Northern Crown - Phase I: 4 garrison layouts by the strength meter (Strong, Default, Strained, Starved), 108 tile setups, 3 supply lines, 8 cities**: ZilleOperation.BuildNext / BuildWarOperation (ZilleOperation.cs:56-330), Plan, Garrison, run in the interpreter → war operation ZilleWar_Op_NorthernCrown (automatic)
- **Phases II and III, on the board the phase before left**: ZilleOperation.BuildNext with a snapshot to resume (ZilleOperation.cs:79-90), PhaseResume (PhaseResume.cs) → phases 2 and 3 of ZilleWar_Op_NorthernCrown (automatic)
- **the war's state: 7 facts (liberated, defeated, at war, over, Zille held, two wars, the AN protocol cleared)**: WarFlags.Sync (WarFlags.cs:55-86), run every step → facts ZilleWar_Facts_War (automatic)
- **Wehlen at war while the war lasts**: WarState.Apply and the Relations_Wehlen patch (WarState.cs:28-110) → foreign relation ZilleWar_Relation_WehlenAtWar (automatic)
- **16 city events (4 with a second text for a return), 34 news articles and 7 reports they publish**: CityEvents.All (CityEvents.cs:106-401), run in the interpreter with each option’s consequences recorded → decisions ZW_Decision_War_*, news ZilleWar_News_City_*, reports ZilleWar_Report_City_* (automatic)
- **16 war map events (a capture and a loss on each city tile of Phase I)**: ZilleOperation.CityChangeEvents (ZilleOperation.cs:360-386) → events of ZilleWar_Op_NorthernCrown (automatic)
- **phases fought by the General Staff under the King’s full authority: settled without the war map while ZilleWar.Plan_Delegated == true; 10 kinds of units counted with 3.1’s weights, the plan’s fit and the standing as 17 facts, the garrison the map would set as the enemy’s strength, 9 outcomes (3.1’s seven results, two of them split by the two-city aim)**: AutoResolve.Assess, Move, ApplyLosses (AutoResolve.cs:122-489) → ZilleWar_Op_NorthernCrown (settled without the war map), facts ZilleWar_Facts_Staff (hand-mapped)
- **the phase-by-phase public opinion: +1 for a phase that took its aim or won a city, -1 for one that lost a city, once per phase**: VictoryParade.OnPhaseResult (VictoryParade.cs:83), ZilleCampaign.cs:516 → routine ZilleWar_Routine_PhaseOpinion (hand-mapped)
- **the council’s music (66 cues)**: ZilleWar/Council/War: the 3.1 sequence PlaySceneMusic(Security); WaitForMessage(Continue); → a “Play music” change (S_Security, as the game’s own scenes play it) before the line; the wait for Continue is what every 4.0 line does (automatic)
- **the War Council (2230 nodes; 59 shared sections, 1 action options), coming up 3 times**: ZilleWar/Council/War (WarCouncil.cs:697) → conversation ZilleWar_Council with times ZilleWar_Council_2, ZilleWar_Council_3 (automatic)
- **what the council talks about: 65 facts (7 lists of names, 12 first-that-holds, 7 copies, 39 yes/no)**: WarCouncil.Prepare (WarCouncil.cs:382-478), run at each council → facts ZilleWar_Facts_Council (hand-mapped)
- **Wehzek landings before Phases II and III**: PhaseResume.Reinforce (PhaseResume.cs:155-215), SupplyWar.StraitReinforcements (SupplyWarRoom.cs:30-40) → two “units land” events of ZilleWar_Op_NorthernCrown (phase 2 and 3, war turn 1), units by the strait orders and the garrison's tier, near the first port Wehlen holds (Nanta, Isor, Zille) (hand-mapped)
- **what the calls read about the last phase: 7 facts (phases fought, its aim, held, its kind, the city won and lost, more than its aim)**: SupplyWar.PrepareCallState (SupplyWar.cs:622-655), Front.Kind (WorldSystems.cs:214) → facts ZilleWar_Facts_Calls (hand-mapped)
- **10 routines: the embargo at the declaration, Beatrice’s patience (seeded, the priority, the warning, two wars), the gas grudge, the strait’s cost each turn, the Wraclawitz file, Valgsland’s ports, the ceasefire thanks**: SupplyWar.OnWarDeclared, PrepareBeatrice, Grudges, NewTurn (SupplyWar.cs:350-550) → ZilleWar_Routine_EmbargoAtDeclaration, ZilleWar_Routine_RumburgPatience, ZilleWar_Routine_RumburgPriority, ZilleWar_Routine_RumburgWarned, ZilleWar_Routine_RumburgTwoWars, ZilleWar_Routine_GasGrudge, ZilleWar_Routine_StraitBites, ZilleWar_Routine_Dossier, ZilleWar_Routine_ValgslandPortsReopen, ZilleWar_Routine_RumburgCeasefire (hand-mapped)
- **which calls come up each war turn: Beatrice unless Rumburg said no, Alvarez when he has something to say, and at most two of the consulate, Smolak, Hegel and Saltana, most urgent first**: SupplyWar.Offer and its Ready rules (SupplyWar.cs:554-822) → routine ZilleWar_Routine_Calls (once every turn, as the turn begins), read by the calls’ rules (hand-mapped)
- **the call “The Consulate Files” (45 nodes; 2 shared sections, 0 action options, 2 music cues), coming up with each council**: ZilleWar/Calls/Consulate (SupplyWar.cs:824) → conversation ZilleWar_Call_Consulate with times ZilleWar_Call_Consulate_2, ZilleWar_Call_Consulate_3 (automatic)
- **the call “A Call from Thornbourgh” (199 nodes; 10 shared sections, 0 action options, 0 music cues), coming up with each council**: ZilleWar/Calls/Beatrice (SupplyWar.cs:824) → conversation ZilleWar_Call_Beatrice with times ZilleWar_Call_Beatrice_2, ZilleWar_Call_Beatrice_3 (automatic)
- **the call “Call With Prime Minister Alvarez” (369 nodes; 26 shared sections, 3 action options, 0 music cues), coming up with each council**: ZilleWar/Calls/Alvarez (SupplyWar.cs:824) → conversation ZilleWar_Call_Alvarez with times ZilleWar_Call_Alvarez_2, ZilleWar_Call_Alvarez_3 (automatic)
- **the call “Call With Prime Minister Saltana” (28 nodes; 2 shared sections, 0 action options, 0 music cues), coming up with each council**: ZilleWar/Calls/Saltana (SupplyWar.cs:824) → conversation ZilleWar_Call_Saltana with times ZilleWar_Call_Saltana_2, ZilleWar_Call_Saltana_3 (automatic)
- **the call “A Cable from Valgsland” / “Call from Chancellor Hegel” (66 nodes; 5 shared sections, 0 action options, 1 music cues), coming up with each council**: ZilleWar/Calls/Hegel (SupplyWar.cs:824) → conversation ZilleWar_Call_Hegel_Cable with times ZilleWar_Call_Hegel_Cable_2, ZilleWar_Call_Hegel_Cable_3, ZilleWar_Call_Hegel_Call, ZilleWar_Call_Hegel_Call_2, ZilleWar_Call_Hegel_Call_3 (automatic)
- **the call “A Call from Wraclawitz” (78 nodes; 4 shared sections, 0 action options, 0 music cues), coming up with each council**: ZilleWar/Calls/Smolak (SupplyWar.cs:824) → conversation ZilleWar_Call_Smolak with times ZilleWar_Call_Smolak_2, ZilleWar_Call_Smolak_3 (automatic)
- **Alvarez’s call after the war that drops the strait surcharge (18 nodes; 0 shared sections, 0 action options)**: ZilleWar/Calls/AlvarezRent (SupplyAlvarez.cs:776), SupplyWar.LateAlvarez (SupplyWar.cs:742-788) → conversation ZilleWar_Call_AlvarezRent with times ZilleWar_Call_AlvarezRent_2, ZilleWar_Call_AlvarezRent_3, ZilleWar_Call_AlvarezRent_4, ZilleWar_Call_AlvarezRent_5, ZilleWar_Call_AlvarezRent_6 (automatic)
- **Valgsland at war in all but name: its standing drops by four at the declaration and stays at Unfriendly or below until the CSP base or a peace treaty (a Malenyevist King is spared)**: SupplyWar.ForeignGrudges (SupplyGrudges.cs:85-111) → foreign relation ZilleWar_Relation_Valgsland (automatic)
- **Lespia’s grievance: broken faith at the Meftiem or every offer refused; it costs two standing once, cancels Lespia’s vote against sanctions and, once Alvarez has said it, thins the strait patrols every turn**: SupplyWar.ForeignGrudges (SupplyGrudges.cs:113-133) → facts ZilleWar_Facts_LespiaGrievance, foreign relation ZilleWar_Relation_Lespia (automatic)
- **the General Staff’s dispatch as it changes with the phase played: Phases I–III, 90, 122, 109 sentence choices in 27, 28, 27 parts, read from 13119 runs of the 3.1 sentence methods; 34 facts for the values they show**: AfterAction.FullReport and its sentence methods (AfterAction.cs:198-1061) → reports ZilleWar_Report_Phase1_Won, ZilleWar_Report_Phase2_Won, ZilleWar_Report_Phase3_Won (and the lost ones) made of parts, written once when the phase ends; facts ZilleWar_Facts_Dispatch; the operation’s phase war facts (ZilleWar.War_Op_NorthernCrown_PhaseTilesTaken, ZilleWar.War_Op_NorthernCrown_PhaseTilesLost, ZilleWar.War_Op_NorthernCrown_PhaseOurLosses, ZilleWar.War_Op_NorthernCrown_PhaseEnemyLosses) (automatic)
- **50 royal decrees (wartime, after the war, every game, action points): title, text, cost, rules, blocks, the councillors’ reactions; what signing does beyond the script (28 with news or the garrison) as changes; 11 extra 3.1 gates folded into their rules**: WarDecrees.Decrees (WarDecrees.cs:107), RegisterPostWar (WarDecreesPostWar.cs:68), RegisterRoyal (RoyalDecrees.cs), RegisterActionPointDecrees (ActionPointDecrees.cs:34) → decrees ZilleWar_Decree_BrenasReserves, ZilleWar_Decree_StandDownReserves, ZilleWar_Decree_WarCensorship, ZilleWar_Decree_LiftCensorship, ZilleWar_Decree_MerchantFleet, ZilleWar_Decree_FuelRationing, ZilleWar_Decree_DeserterSafeConduct, ZilleWar_Decree_ProtectWehzeks, ZilleWar_Decree_InternWehzeks, ZilleWar_Decree_ReleaseInternees, ZilleWar_Decree_VeteransPensions, ZilleWar_Decree_WarLoan, ZilleWar_Decree_SeizeAssets, ZilleWar_Decree_WarFooting, ZilleWar_Decree_ZilleanLegion, ZilleWar_Decree_PriceControls, ZilleWar_Decree_CivilAdmin, ZilleWar_Decree_RebuildHarbor, ZilleWar_Decree_LoyaltyOath, ZilleWar_Decree_WehzekSchools, ZilleWar_Decree_ReleasePrisoners, ZilleWar_Decree_RansomSoldiers, ZilleWar_Decree_CourtMartial, ZilleWar_Decree_Inquiry, ZilleWar_Decree_SuspendReparations, ZilleWar_Decree_RepayRumburg, ZilleWar_Decree_SettleLespia, ZilleWar_Decree_SouthernTrade, ZilleWar_Decree_ForwardGasContracts, ZilleWar_Decree_GraceArmsCredit, ZilleWar_Decree_ValgsArmsPackage, ZilleWar_Decree_ArmsExportControls, ZilleWar_Decree_ImportDuties, ZilleWar_Decree_RepealImportDuties, ZilleWar_Decree_EnergyOrdinance, ZilleWar_Decree_LiftEnergyOrdinance, ZilleWar_Decree_GoldBonds, ZilleWar_Decree_LaborDeregulation, ZilleWar_Decree_TaxInspectorate, ZilleWar_Decree_OldAgePensions, ZilleWar_Decree_MermiShelters, ZilleWar_Decree_MontaklarResorts, ZilleWar_Decree_ZilleSocieties, ZilleWar_Decree_BanAssemblies, ZilleWar_Decree_SuOminaCrackdown, ZilleWar_Decree_RepealReligiousTax, ZilleWar_Decree_InterfaithCouncil, ZilleWar_Decree_GeneralStaffCourse, ZilleWar_Decree_FieldSignalsNetwork, ZilleWar_Decree_MilitaryRailwayTimetables; 57 news articles (automatic)
- **the treaty leverage the decrees give while in force (5)**: Decree.Leverage, summed in WarDecrees.Compute (WarDecrees.cs:924) → lasting changes of ZilleWar.Decree_TreatyLeverage: ZilleWar_Lasting_Leverage_ProtectWehzeks, ZilleWar_Lasting_Leverage_InternWehzeks, ZilleWar_Lasting_Leverage_SeizeAssets, ZilleWar_Lasting_Leverage_LoyaltyOath, ZilleWar_Lasting_Leverage_WehzekSchools (automatic)
- **the decrees’ per-turn lines under the resources (28) and their Overview policy cards (27), each kept up to date by a fact**: WarDecrees.Lines, Cards and Compute (WarDecrees.cs:386-450, 924-984), WarDecreesPostWar.cs:117-159, RoyalDecrees.cs → facts ZilleWar_Facts_Decrees; resource lines ZilleWar_Line_Dec_ReservePay, ZilleWar_Line_Dec_Requisition, ZilleWar_Line_Dec_Internment, ZilleWar_Line_Dec_InternedMiners, ZilleWar_Line_Dec_Pensions, ZilleWar_Line_Dec_Rationing, ZilleWar_Line_Dec_Censorship, ZilleWar_Line_Dec_VeteransLoyalty, ZilleWar_Line_Dec_WarLoan, ZilleWar_Line_Dec_WarFooting, ZilleWar_Line_Dec_PriceControls, ZilleWar_Line_Dec_PrisonerCamps, ZilleWar_Line_Dec_WehzekSchools, ZilleWar_Line_Dec_LesPowerSettlement, ZilleWar_Line_Dec_SouthernTrade, ZilleWar_Line_Dec_ForwardGas, ZilleWar_Line_Dec_GraceArmsCredit, ZilleWar_Line_Dec_ImportDuties, ZilleWar_Line_Dec_EnergyOrdinance, ZilleWar_Line_Dec_GoldBonds, ZilleWar_Line_Dec_OldAgePensions, ZilleWar_Line_Dec_TaxInspectorate, ZilleWar_Line_Dec_MontaklarResorts, ZilleWar_Line_Dec_MermiShelters, ZilleWar_Line_Dec_InterfaithCouncil, ZilleWar_Line_Dec_LandOwnersTax, ZilleWar_Line_Dec_LevyUpkeep, ZilleWar_Line_Dec_ReligiousExemptions; policies ZilleWar_Military_BrenasReserves, ZilleWar_Law_WartimeCensorship, ZilleWar_Military_RequisitionedShipping, ZilleWar_Economy_FuelRationing, ZilleWar_Military_DeserterSafeConduct, ZilleWar_Order_WehzekProtection, ZilleWar_Order_WehzekInternment, ZilleWar_Welfare_VeteransPensions, ZilleWar_Economy_WarFooting, ZilleWar_Economy_PriceControls, ZilleWar_Order_ZilleCivilAdministration, ZilleWar_Economy_ZilleHarborWorks, ZilleWar_Law_ZilleLoyaltyOath, ZilleWar_Welfare_WehzekSchools, ZilleWar_Economy_SouthernTrade, ZilleWar_Economy_ReparationsSuspended, ZilleWar_Economy_ImportDuties, ZilleWar_Military_ArmsExportControls, ZilleWar_Economy_EnergyOrdinance, ZilleWar_Welfare_OldAgePensions, ZilleWar_Economy_LaborDeregulation, ZilleWar_Economy_TaxInspectorate, ZilleWar_Law_BanAssemblies, ZilleWar_Law_InterfaithCouncil, ZilleWar_Military_GeneralStaffCourse, ZilleWar_Military_FieldSignalsNetwork, ZilleWar_Military_RailwayTimetables (automatic)
- **the rows the decrees add to the game’s recounts (perception, power projection, living standards, the Houses): 92**: WarDecrees.Rows (WarDecrees.cs:456), filled by the decrees, RoyalDecreesHouses.cs, VanillaDecreesAll.cs → lasting changes ZilleWar_Lasting_DecreeRow_1 … _92 (automatic)
- **the decrees’ step functions as routines: the Iza works each turn, the once-only consequences after the war, the resorts and the harbor completed, the war projects completed, the turn the war ended (12)**: WarDecrees.Tick, Aftermath, ResortsCompletion, HarborCompletion, ApCompletion (WarDecrees.cs:986-1200, RoyalDecrees.cs:96, WarDecreesPostWar.cs:349, ActionPointDecrees.cs:49), WorldSystems.OnStep (WorldSystems.cs:52) → ZilleWar_Routine_Tick_FootingTick, ZilleWar_Routine_Decree_WarCensorship_Cushion, ZilleWar_Routine_Decree_FuelRationing_Ended, ZilleWar_Routine_Decree_PriceControls_Ended, ZilleWar_Routine_Decree_DeserterSafeConduct_After, ZilleWar_Routine_Decree_ZilleanLegion_After, ZilleWar_Routine_ResortsOpen, ZilleWar_Routine_HarborReopens, ZilleWar_Routine_ActionPoints_GeneralStaffCourse, ZilleWar_Routine_ActionPoints_FieldSignalsNetwork, ZilleWar_Routine_ActionPoints_MilitaryRailwayTimetables, ZilleWar_Routine_WarEndTurn (automatic)
- **the war’s per-turn lines under the resources (32, with Valgsland’s port closures), their values each step (32 facts, with the Overview switches and the vanilla situations the war owns), the countdown of lines that last some turns, its Overview cards (9) and its recount rows (64)**: WorldModifiers.Lines, Compute, CountDown, Situations, Policies, FixedRows, FieldArmyRows (WorldModifiers.cs:84-450), SupplyModifiers.cs → facts ZilleWar_Facts_World; resource lines ZilleWar_Line_Mod_WarExpenditures, ZilleWar_Line_Mod_Occupation, ZilleWar_Line_Mod_Reconstruction, ZilleWar_Line_Mod_ZilleGold, ZilleWar_Line_Mod_ZillePort, ZilleWar_Line_Mod_Refugees, ZilleWar_Line_Mod_Shipping, ZilleWar_Line_Mod_WarBonds, ZilleWar_Line_Mod_RumburgCredit, ZilleWar_Line_Mod_RumburgRepayment, ZilleWar_Line_Mod_LespiaEscort, ZilleWar_Line_Mod_LespiaGasBudget, ZilleWar_Line_Mod_CaleqabizRent, ZilleWar_Line_Mod_BFFContracts, ZilleWar_Line_Mod_WehlenReparations, ZilleWar_Line_Mod_TreatyReparations, ZilleWar_Line_Mod_TreatyTrade, ZilleWar_Line_Mod_TreatyStrait, ZilleWar_Line_Budget_Modifier_LespiaSanctions, ZilleWar_Line_Mod_WarFuel, ZilleWar_Line_Mod_LespiaGas, ZilleWar_Line_Mod_RumburgGas, ZilleWar_Line_Mod_ZilleEnergy, ZilleWar_Line_Mod_TreatyOil, ZilleWar_Line_Mod_Fervor, ZilleWar_Line_Mod_Victory, ZilleWar_Line_Mod_Weariness, ZilleWar_Line_Mod_TwoFronts, ZilleWar_Line_Mod_Humiliation, ZilleWar_Line_Mod_CaleqabizLeaseAuthority, ZilleWar_Line_Mod_RumburgTutelage, ZilleWar_Line_Mod_ValgslandPorts; situations ZilleWar_Diplomacy_Wehlen_War, ZilleWar_Military_TwoFronts, ZilleWar_Military_ZilleOccupation, ZilleWar_Order_ZilleRefugees, ZilleWar_Economy_ZilleReconstruction, ZilleWar_Military_ZilleDefeat, ZilleWar_Military_ZilleDividedArmistice, ZilleWar_Military_ZilleArmistice, ZilleWar_Diplomacy_ZLLA_Repudiated; routine ZilleWar_Routine_LinesCountDown; lasting changes ZilleWar_Lasting_WarRow_1 … _64 (automatic)
- **the Valgslandian and CSP embargo: its line in the war (plain and eased), announced, eased by Hegel, tightened again and lifted after the talks**: WorldEmbargo.cs → resource lines ZilleWar_Line_Embargo, ZilleWar_Line_EmbargoEased and ZilleWar_HideLine_Budget_Modifier_EastTradeReduced; routines ZilleWar_Routine_Embargo_1, ZilleWar_Routine_Embargo_2, ZilleWar_Routine_Embargo_3 (hand-mapped)
- **the game’s lines the war turns off: the Wehlen lines once the war is declared, the Mave Nortus oilfield while Wehlen holds the town, the CSP trade line while the embargo replaces it (7)**: WorldModifiers.PatchWehlenLines (WorldModifiers.cs:784), VanillaDecrees.PatchMaveOilLine (VanillaDecrees.cs:184), WorldEmbargo.OnStep → ZilleWar_HideLine_Budget_Modifier_WehlenTrade, ZilleWar_HideLine_Energy_Modifier_WehlenGasExport, ZilleWar_HideLine_Energy_Modifier_WehlenOilImport, ZilleWar_HideLine_Equipment_Modifier_WehlenArmsExports, ZilleWar_HideLine_Budget_Modifier_WehlenPipeline, ZilleWar_HideLine_Energy_Modifier_MaveNortusOilfield, ZilleWar_HideLine_Budget_Modifier_EastTradeReduced (automatic)
- **the game’s own decrees edited (78): in every game (costs and texts that match their scripts, energy at the world price, arms sales, approvals in grades, swapped reactions), and in a war game (arms sales closed, works in occupied towns blocked, the war tax, the Wehzek market, the gold stake)**: VanillaDecreesAll.Register (VanillaDecreesAll.cs:46-460), VanillaDecrees.Register (VanillaDecrees.cs:210-330), ApplyFields (VanillaDecrees.cs:422) → game decree edits ZilleWar_DecreeEdit_Economy_Resources_BuyMediumEnergyAmountOne, ZilleWar_DecreeEdit_Economy_Resources_BuyMediumEnergyAmountTwo, ZilleWar_DecreeEdit_Economy_Resources_BuyMediumEnergyAmountThree, ZilleWar_DecreeEdit_Economy_Resources_BuyMediumEnergyAmountFour, ZilleWar_DecreeEdit_Economy_Resources_BuyLargeEnergyAmountOne, ZilleWar_DecreeEdit_Economy_Resources_BuyLargeEnergyAmountTwo, ZilleWar_DecreeEdit_Economy_Resources_BuyLargeEnergyAmountThree, ZilleWar_DecreeEdit_Economy_Resources_SellMediumEnergyAmountOne, ZilleWar_DecreeEdit_Economy_Resources_SellMediumEnergyAmountTwo, ZilleWar_DecreeEdit_Economy_Resources_SellMediumEnergyAmountThree, ZilleWar_DecreeEdit_Economy_Resources_SellMediumEnergyAmountFour, ZilleWar_DecreeEdit_Economy_Resources_SellLargeEnergyAmountOne, ZilleWar_DecreeEdit_Economy_Resources_SellLargeEnergyAmountTwo, ZilleWar_DecreeEdit_Economy_Resources_SellLargeEnergyAmountThree, ZilleWar_DecreeEdit_Order_Military_SellBomberPlanesOne, ZilleWar_DecreeEdit_Order_Military_SellBomberPlanesTwo, ZilleWar_DecreeEdit_Order_Military_SellBomberPlanesThree, ZilleWar_DecreeEdit_Order_Military_SellFighterPlanesOne, ZilleWar_DecreeEdit_Order_Military_SellFighterPlanesTwo, ZilleWar_DecreeEdit_Order_Military_SellFighterPlanesThree, ZilleWar_DecreeEdit_Order_Military_SellMilitaryEquipmentOne, ZilleWar_DecreeEdit_Order_Military_SellMilitaryEquipmentTwo, ZilleWar_DecreeEdit_Order_Military_SellMilitaryEquipmentThree, ZilleWar_DecreeEdit_Order_Military_SellMilitaryEquipmentFour, ZilleWar_DecreeEdit_Order_Military_SellShipsOne, ZilleWar_DecreeEdit_Order_Military_SellShipsTwo, ZilleWar_DecreeEdit_Order_Military_SellSubmarinesOne, ZilleWar_DecreeEdit_Order_Military_SellSubmarinesTwo, ZilleWar_DecreeEdit_Order_Military_SellSupportVehiclesOne, ZilleWar_DecreeEdit_Order_Military_SellSupportVehiclesTwo, ZilleWar_DecreeEdit_Order_Military_SellSupportVehiclesThree, ZilleWar_DecreeEdit_Order_Military_SellTanksOne, ZilleWar_DecreeEdit_Order_Military_SellTanksTwo, ZilleWar_DecreeEdit_Order_Military_SellTanksThree, ZilleWar_DecreeEdit_Order_Military_BuyBomberPlanesOne, ZilleWar_DecreeEdit_Order_Military_BuyBomberPlanesTwo, ZilleWar_DecreeEdit_Order_Military_BuyBomberPlanesThree, ZilleWar_DecreeEdit_Order_Military_BuyFighterPlanesOne, ZilleWar_DecreeEdit_Order_Military_BuyFighterPlanesTwo, ZilleWar_DecreeEdit_Order_Military_BuyFighterPlanesThree, ZilleWar_DecreeEdit_Economy_Interventionism_AllowWelfarePrivatization, ZilleWar_DecreeEdit_Economy_Interventionism_RemoveBusinessTaxCredits, ZilleWar_DecreeEdit_Economy_Interventionism_InvestInFootballInfrastructure, ZilleWar_DecreeEdit_Economy_Taxes_RemoveBaseIncomeTax, ZilleWar_DecreeEdit_Economy_Taxes_RemoveIncreasedIncomeTax, ZilleWar_DecreeEdit_Economy_Taxes_RemoveWarProfitsTax, ZilleWar_DecreeEdit_Economy_Taxes_LandOwnersTax, ZilleWar_DecreeEdit_Welfare_HealthEducation_IncreaseWelfareFunding, ZilleWar_DecreeEdit_Welfare_FreePublicTransportation, ZilleWar_DecreeEdit_Welfare_FreePublicTransportationExpensive, ZilleWar_DecreeEdit_Welfare_FuelSubsidiesCheaper, ZilleWar_DecreeEdit_Welfare_UniversalBasicIncome, ZilleWar_DecreeEdit_Welfare_Citizenship_WorkersRightsAllIndustries, ZilleWar_DecreeEdit_Economy_ConstructValenqirHeavyIndustrialPark, ZilleWar_DecreeEdit_Economy_Resources_BuildQalusGoldMine, ZilleWar_DecreeEdit_Order_Military_StrengthenPalesBorderFortifications, ZilleWar_DecreeEdit_Welfare_HealthEducation_EstablishRomusTorasHospital, ZilleWar_DecreeEdit_Welfare_HealthEducation_FoundRomusTorasUniversity, ZilleWar_DecreeEdit_Order_ConscriptionLevy_IncreaseProvincialLevies, ZilleWar_DecreeEdit_Order_ConscriptionLevy_RemoveProvincialLevies, ZilleWar_DecreeEdit_Order_SecurityIntel_RemoveProvincialPolice, ZilleWar_DecreeEdit_Order_SecurityIntel_AntiNarcoticsOperations, ZilleWar_DecreeEdit_Order_SecurityIntel_LegalizeIllegalSubstances, ZilleWar_DecreeEdit_Religion_TaxCutsForReligiousOrgs, ZilleWar_DecreeEdit_Religion_RemoveTaxCutsForReligiousOrgs, ZilleWar_DecreeEdit_Economy_Taxes_WarProfitsTax, ZilleWar_DecreeEdit_Economy_Resources_BuildMaveNortusOilfield, ZilleWar_DecreeEdit_Order_SecurityIntel_BuildMaveNortusIntelligenceHub, ZilleWar_DecreeEdit_Order_Military_BuildBomberPlaneFactory, ZilleWar_DecreeEdit_Order_Military_BuildFighterPlaneFactory, ZilleWar_DecreeEdit_Religion_JalesGolcondistSanctuary, ZilleWar_DecreeEdit_Religion_JalesWruhecistSanctuary, ZilleWar_DecreeEdit_Economy_InvestInPharmaceuticals, ZilleWar_DecreeEdit_Economy_InvestInTimberIndustry, ZilleWar_DecreeEdit_Welfare_RightsFreedoms_LaborHandsLegalized, ZilleWar_DecreeEdit_Economy_Resources_LowerRRGStake, ZilleWar_DecreeEdit_Economy_Interventionism_GasHeatingSubsidiesForCitizens, ZilleWar_DecreeEdit_Economy_Interventionism_EnergySubsidiesForIndustries (automatic)
- **texts of game decrees changed only in a war game (5): Order_ConscriptionLevy_IncreaseProvincialLevies (a paragraph), Economy_Taxes_WarProfitsTax (a paragraph), Economy_InvestInPharmaceuticals (cost), Economy_InvestInPharmaceuticals (a paragraph), Economy_InvestInTimberIndustry (a paragraph)**: VanillaDecrees.Register (VanillaDecrees.cs:210-330), ApplyFields (VanillaDecrees.cs:422) → versions of the game decree edits’ wording, shown while the war is declared; a peace game shows the game’s own text (automatic)
- **cost lines that follow the world energy price or a memory item (18)**: VanillaDecreesAll.CostFn (VanillaDecreesAll.cs:139, 160, 290, 451) → versions of the game decree edits’ cost line, one per price (or value) case, the line at the average price as the text itself (automatic)
- **the game’s decree news slips that say the wrong thing, corrected (2)**: VanillaDecreesAll.FixDecreeNews (VanillaDecreesAll.cs:79) → game text edits ZilleWar_SlipFix_RD_RH_Buy_BomberPlanesOne, ZilleWar_SlipFix_RD_V_BuildMaveNortusOilField (hand-mapped)
- **what happens when a game decree is signed or completed (6): the intelligence hub and the war tax in the war, the land tax, levies and religious tax cuts’ new lines, the provincial police journal**: VanillaDecrees.Watch (VanillaDecrees.cs:690), VanillaDecreesAll.Watch (VanillaDecreesAll.cs:590) → ZilleWar_Routine_Watch_VDec_IntelHub, ZilleWar_Routine_Watch_VDec_WarTax, ZilleWar_Routine_Watch_VDec_All_LandTax, ZilleWar_Routine_Watch_VDec_All_Levies, ZilleWar_Routine_Watch_VDec_All_Police, ZilleWar_Routine_Watch_VDec_All_TaxCuts (automatic)
- **options of the game hidden while a decree of the mod is in force (2)**: Vanilla.Require (VanillaDecreesAll.cs:370) → game conversation edits ZilleWar_Edit_Turn04_A_HouseOfDelegates (automatic)
- **the papers and the embassies on the supply war: 30 stories, each once, the step after the call (0 not converted)**: SupplyNews.cs → routines ZilleWar_Routine_SupNews_*, news ZilleWar_News_Sup*, reports ZilleWar_Report_Sup* (automatic)
- **the war’s calendar in the papers and the reports: 7 of its 7 parts (17 routines), each story once**: WorldVoices.cs → routines ZilleWar_Routine_Voices_*, news ZilleWar_News_W_*, reports ZilleWar_Report_W_* (automatic)
- **the papers on the King’s policies (the refugee boats, the occupation of a liberated Zille), each story once, and the two-turn windows of their perception rows**: ReactionsPress.OnStep (ReactionsPress.cs) → routines ZilleWar_Routine_PolicyPress* (automatic)
- **the news and reports of the supply war’s levers: 12 of 12 (lever and pull), each once when its count reaches it**: NewsWire.LeverNews (NewsWire.cs:2192), SupplyWar.ReportNewLevers (SupplyWar.cs:848) → routines ZilleWar_Routine_LeverNews_* (automatic)
- **the papers on the declaration of war**: NewsWire.PublishDeclaration (NewsWire.cs:333), WarFlow.OnStep → ZilleWar_Routine_News_Declaration (automatic)
- **the papers and the embassies on the end of the war: 4 of its 4 endings**: NewsWire.PublishWarEnd, EndStatements (NewsWire.cs:2341-2571), WarFlow.OnStep → routines ZilleWar_Routine_News_WarEnd_* (automatic)
- **the papers’ and the embassies’ coverage of each phase: 42 of its 42 pieces (the Herald, the Mark Farus column, Geopolitico, the Voice, the home front, the Staff, the border, the taken cities and the foreign reports, for Phases I–III), read from the War Council’s and the dispatch’s facts on the phase just fought**: NewsWire.PublishOperationResult, OperationReports (NewsWire.cs:940-2190), from ZilleCampaign.OnPhaseEnded → routines ZilleWar_Routine_News_Operation1-3, news ZilleWar_News_Operation*, reports ZilleWar_Report_Operation* (automatic)
- **the game’s articles and reports a war with Wehlen contradicts, hidden while it does: 47 articles, 37 reports**: Vanilla.HideNews and HideReport (Vanilla.cs:143-185), called from WorldPress, EarlyT4-T7, LateState and others → game text edits ZilleWar_Hide_* (hide while a rule holds) (automatic)
- **the codex in a war game: 5 of its 5 new entries (unlocked at the declaration) and 22 of the 22 game entries amended while the war is declared, each a text made of parts kept up to date**: WorldCodex.NewText and Edit (WorldCodex.cs) → codex entries ZilleWar_Codex_*, game text edits ZilleWar_CodexEdit_* (automatic)
- **the game’s articles and reports a war rewrites in place (the AN announcement, the Aureus ruling and others): 8 text edits, each while its rule holds**: WorldPress.OnStep, Rewrite (WorldPress.cs) → game text edits ZilleWar_Press_* (automatic)
- **the game’s articles and reports a war rewrites, kept as they read the day they ran: 97 of 97 (the Pales incident stories among them), 115 text edits written the day the game shows them**: SweepEarlyKit.News, Report, AppendNews, AppendReport, ApplyPress (SweepEarlyKit.cs:157-219), called from SweepEarly*, SweepMiddle and PalesIncidentPress → game text edits ZilleWar_Ran_* (from the day the game shows them); facts ZilleWar_Facts_PressState (automatic)
- **the war’s record the game’s conversations ask about: the phases fought, each phase’s aim, the places it won and lost, the cities ever taken**: ZilleCampaign.RecordPhase (ZilleCampaign.cs:162), Front.EverTaken, EarlyT7Diplomacy.OnStep → facts ZilleWar_Facts_WarRecord, read from what the operation keeps of each phase (hand-mapped)
- **how the guarantee to Hegel was broken (the barrage on Isor, the internment, the oath)**: ReactionsForeign.Breach, BookBarrage (ReactionsForeign.cs:308) → facts ZilleWar_Facts_Guarantee, routines ZilleWar_Routine_BarrageIsor_* (hand-mapped)
- **the war’s stories and reports of turns 4 to 10 and what they keep: 26 of 26 step functions**: EarlyT4-T7, Sweep*, FinishGold, FinishManus, LateT9, LateT10, ReactionsForeign (each OnStep and what it calls) → routines ZilleWar_Routine_<class>_<function>*, news and reports of the same keys as 3.1 (automatic)
- **the game’s own texts reworded while and after a war: 77 decisions, situations and policies (83 texts), 4 decrees**: SweepEarlyKit.Decision, SweepMiddle.Text, SLK.Situation, Policy, Append, Decision, Decree → game text edits ZilleWar_Text_* (shown while a rule holds), versions of the game decree edits (automatic)
- **the resistance funding of turns 5 and 7 and the charities of turn 6 in a war: their words, their options’ words, and what the resistance does with the money**: EarlyBookkeeping.cs, SweepEarlyReligion.cs → game text edits, routines ZilleWar_Routine_FundingAnswered_* (translated)
- **two options of the game’s decisions: the royal yacht as a hospital ship, the surplus medicine for the Zille front**: SweepEarlyT5Family.OnDecisionShow, OnDecisionFinished; SweepMiddle.WidenMedicineOption → game decision edits ZilleWar_DecisionEdit_* (hand-mapped)
- **the public’s verdict when the war ends: +6 for a liberation, +2 with Zille city held, -1 after a ceasefire the King sought, -3 for a lost war**: VictoryParade.OnWarEnded (VictoryParade.cs:62) → routine ZilleWar_Routine_WarEndOpinion (hand-mapped)
- **the war’s outcome in the game’s own Zille state, once per outcome: a liberation is the game’s return of Zille (ZilleReturn_Success, Zille governed by Brenas or the Crown, the Reclaimed Territories line, the AN protocol, the lease and the referendum cleared, and MapChange_Zille: Zille annexed on the national and world maps, Zille city and Nanta shown as Rizian cities); a divided or a lost Zille keeps it Wehzek; the Turn 7 debate’s answer on who governs a liberated Zille**: LateState.OnStep, ApplyOutcome (LateState.cs:155) → routines ZilleWar_Routine_Outcome_Liberated, ZilleWar_Routine_Outcome_Administration, ZilleWar_Routine_Outcome_Divided, ZilleWar_Routine_Outcome_Lost (hand-mapped)
- **Wehlen after the war: hostile, its standing held at -6 or lower, until a treaty settles Zille, then unfriendly**: LateState.KeepWehlenHostile, PatchRelationsInstruction (LateState.cs:218) → foreign relations ZilleWar_Relation_WehlenAfterWar, ZilleWar_Relation_WehlenAfterTreaty (hand-mapped)
- **the game’s Wehlen flags a war makes false (12: the peaceful king, the wedding invitation, the Intermerkopum, the trade deals, the pipeline, the referendum’s answers) and the Intermerkopum without Wehlen**: LateState.OnStep (LateState.cs:99) → routine ZilleWar_Routine_WarKeepsWehlenFlagsOff (hand-mapped)
- **the Royal Herald on Zille given to the Crown at the Turn 9 speech, after a liberation**: LateState.PublishImperii (LateState.cs:140) → routine ZilleWar_Routine_ImperiiNews (automatic)
- **the game’s texts a war’s outcome makes read wrong (the reunion article and the Nanta festival after a liberation, Operation Sanctuary’s camps while Mave Nortus is occupied): 8 text edits, each while its rule holds**: LateState.OverrideTexts, Swaps (LateState.cs:377) → game text edits ZilleWar_Late_* (automatic)
- **the treaty’s three panels of terms (19 pages, 75 terms) with the leverage bar**: ZilleTreaty.Panels, Install (ZilleTreaty.cs:318) → choice panels ZilleWar_Panel_TreatyKreleck, ZilleWar_Panel_TreatyMaveNortus, ZilleWar_Panel_TreatyWraclawitz (automatic)
- **the treaty talks with Smolak (408 nodes, with ReactionsForeign’s; 27 shared sections, 5 action options, 0 music cues): the hub before the draft, the panel, the verdict, the trims and threats, the signing read aloud**: ZilleWar/Late/Treaty (ZilleTreaty.RegisterTalk ZilleTreaty.cs:714, ReactionsForeign.cs) → conversation ZilleWar_Treaty_Lib with 17 more times (automatic)
- **what the signed treaty does to the map: Auremina to Rizia, Mave Nortus freed, Rizia’s troops out of the Zille cities after a recognition; and the threat made at the table, for the perception rows**: ZilleTreaty.OnStep, ApplyMap (ZilleTreaty.cs:613) → routines ZilleWar_Routine_TreatyMap, ZilleWar_Routine_TreatyThreatGas, ZilleWar_Routine_TreatyThreatArmed (hand-mapped)
- **the papers on the signed treaty: 5 of its 5 kinds**: ZilleTreaty.Publish (ZilleTreaty.cs:1269) → routines ZilleWar_Routine_TreatyNews_* (automatic)
- **the victory parade in Zille, or the homecoming in Zille city (48 nodes; 5 shared sections, 0 action options, 0 music cues)**: ZilleWar/Late/VictoryParade (VictoryParade.RegisterTalk VictoryParade.cs:131) → conversation ZilleWar_Victory_Parade with 17 more times (automatic)
- **the part of Zille Rizia holds, painted in the colours of the Zille layer the game shows (Brenas or the Crown’s), with the orange Wehzek band along the front (45 districts: 4 follow their city, the rest the land tiles the operation leaves Rizia), and the Kreleck isles once the Treaty of Kreleck returns them**: StrategicMap.ApplyLayer, Compose, ApplyIsles (StrategicMap.cs:65); art/build/strategic/zille_tile_index.png, zille_isles_index.png, world_isles_index.png → map paints ZilleWar_Paint_DividedBrenas, ZilleWar_Paint_IslesBrenas, ZilleWar_Paint_DividedCrown, ZilleWar_Paint_IslesCrown, ZilleWar_Paint_IslesWorld; pictures zille_districts, kreleck_isles, kreleck_isles_world (the mod’s own index pictures; the layer’s colours are read in the game; the world map’s isles drawn moved 64 px west, off its small Zille layer, as 3.1 moved its clone) (hand-mapped)
- **the map’s badges: Front Line and Divided Territory on Zille city, Under Occupation on 2 Rizian towns while Wehlen holds them**: StrategicMap.OnStep, EnsureBadges (StrategicMap.cs:548) → map place statuses ZilleWar_Status_FrontLine, ZilleWar_Status_Divided, ZilleWar_Status_Occupied_MaveNortus, ZilleWar_Status_Occupied_Jales (hand-mapped)
- **Zille city’s own token while Rizia holds the city (military, then civil administration)**: StrategicMap.cs:548 → routines ZilleWar_Routine_ZilleTokenMilitary, ZilleWar_Routine_ZilleTokenCivil, ZilleWar_Routine_ZilleTokenOff (hand-mapped)
- **the Zille War on the summary page (liberated, divided along the armistice line or a new border, lost) and “the Restorer” among the ruler’s titles**: LateState.UpdateSummary, UpdateTitle (LateState.cs:471) → summary or title rows ZilleWar_Rows_Summary, ZilleWar_Rows_Title; facts ZilleWar_Facts_SummaryWords (hand-mapped)
- **the credits line: the mod’s title and its makers at the head of Rizia’s credits**: CreditsLine (CreditsLine.cs) → credits lines ZilleWar_Credits (hand-mapped)
- **the main menu badge: “THE ZILLE WAR” between two gold rules and “Wleeaf Edition” beneath, under the SUZERAIN logo**: MainMenuBadge (MainMenuBadge.cs) → main menu look ZilleWar_MainMenuLook (hand-mapped)
- **“The Council After Konstantium” (95 nodes)**: EarlyT5.cs:773 → conversation ZilleWar_EarlyCouncil (automatic (placement by hand))
- **“An Evening in Monqiz” (87 nodes)**: LateT9.cs:108 → conversation ZilleWar_Late_SmolakT9 (automatic (placement by hand))
- **“An Audience with General Carlos” (17 nodes)**: ReactionsHome.cs:142 → conversation ZilleWar_Late_CarlosAudience (automatic (placement by hand))
- **“News from Zille” (27 nodes)**: FinishManus.cs:546 → conversation ZilleWar_Late_ManusVina (automatic (placement by hand))
- **the war's lines in 103 game conversations (of 103 3.1 patched): 609 places where lines are added (of 609), 289 options (of 289), 129 texts replaced (of 129), 439 lines shown only while a rule holds (of 439), 20 changes (of 20)**: 3414 nodes hung off the game's lines (1793 line hooks, 332 option hooks), 995 Vanilla.Require, 20 Vanilla.AppendScript (EarlyT4-T7, LateT8-T10, Sweep*, Audit*, Finish*, Reactions*) → game conversation edits ZilleWar_V_*, each applying only while ZilleWar.War_Declared == true (automatic)
- **3.1's gates on the game's scenes (14 scenes, from 15 gates) and instructions (18, from 18 gates)**: AuditT6.cs, EarlyBookkeeping.cs, EarlyT4.cs, EarlyT5.cs, EarlyT7.cs, FinishManus.cs, LateState.cs, WorldEmbargo.cs, WorldPress.cs → game scene gates and game instruction gates: ZilleWar_Turn5DecisionZilleResistanceFundingOnlyWhileARuleHolds, ZilleWar_Turn7DecisionSecondZilleResistanceFundingOnlyWhileARuleHolds, ZilleWar_Turn4DecisionSordlandOffersInvestmentNotInAWarGame, ZilleWar_Turn4FPnTSordlandBondPurchaseNotInAWarGame, ZilleWar_Turn5FPnTWehlenNegotiationsNotInAWarGame, ZilleWar_Turn7DecisionWarBothWehlenDrugsNotInAWarGame, ZilleWar_Turn8FPnTZilleNegotiationsNotInAWarGame, ZilleWar_Turn9FPnTZilleReferendumNotInAWarGame, ZilleWar_Turn9FPnTZilleReferendumInterferenceNotInAWarGame, ZilleWar_Turn9FPnTCallWithSmolakNotInAWarGame, ZilleWar_Turn8DecisionMediateDerdiaWehlenNotInAWarGame, ZilleWar_Turn10DecisionPalesReconstructionAnnexNoReformWehlenNotInAWarGame, ZilleWar_Turn5DecisionEastTradeReducedPenaltyNotInAWarGame, ZilleWar_Turn6DecisionRoyalYachtRestorationExtraCostsOnlyWhileARuleHolds, ZilleWar_NarrativeSupportZillePart1ReportsTurn04ZilleLargeGatheringBanNotInAWarG, ZilleWar_NarrativeSupportZillePart1ReportsTurn05ZilleWehzekCitizensPriviligedNot, ZilleWar_NarrativeSupportZillePart1NewsTurn05GWatchtowerConcernedZilleNotInAWarG, ZilleWar_NarrativeSupportZillePart1ReportsTurn06ZilleWehlenEncouragesMigrationNo, ZilleWar_NarrativeSupportZillePart1ReportsTurn06ZilleATAFlyerCampaignNotInAWarGa, ZilleWar_NarrativeSupportZillePart1ReportsTurn06ZilleSORailwayAttackFailNotInAWa, ZilleWar_NarrativeSupportZillePart1ReportsTurn07ATAAssembliesFormNotInAWarGame, ZilleWar_NarrativeSupportZillePart2ReportsTurn07ZilleATAActivityWaningNotInAWarG, ZilleWar_NarrativeSupportZillePart1ReportsTurn06ZilleSORailwayAttackOnlyWhileARu, ZilleWar_NarrativeSupportZillePart2ReportsTurn07ZilleSOHarborExplosionOnlyWhileA, ZilleWar_NarrativeSupportZillePart2ReportsTurn07ZilleDerdianMercenariesOnlyWhile, ZilleWar_NarrativeSupportZillePart2ReportsTurn07MaveNortusIntelligenceInsertionO, ZilleWar_LateTraitsTurn08Step08TraitPacifistKingNotInAWarGame, ZilleWar_LateTraitsTurn09Step015TraitPacifistKingNotInAWarGame, ZilleWar_LateTraitsTurn10Step018TraitPacifistKingNotInAWarGame, ZilleWar_NarrativeSupportZillePart3ReportsTurn10ZilleWehzekExodusNotInAWarGame, ZilleWar_WarIsManusDeadEveryRowOnlyWhileARuleHolds, ZilleWar_WarManusMIATurn10Step7EveryRowOnlyWhileARuleHolds (automatic)
- **1084 memory items (of 1036 the 3.1 mod registered)**: Variables.Register, types from use → memory items (automatic)
- **saves of 3.1 (its values in SuzerainModdingKit’s moddingkit/<save>.json)**: SuzerainModdingKit (Variables), ZilleCampaign (State_*, War_Zille_Operation<k>_*), WorldSystems.Once (World_Done), WarFlags (<town>_Occupied), ZilleOperation.FragmentName, UnitTypes (City_<town>) → older saves “Saves of the Zille War 3.1”: the values of the same name copied, 214 rows (the phases played and kept, each phase’s aim, objective, result and cities, the cities held, 59 stories printed, 139 guards of stories 3.1 had printed), 11 names of the war board (automatic)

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
- **each phase’s result for the game’s own conversations** (ZilleCampaign.OnPhaseResult (ZilleCampaign.cs:458, 515)): set by the phase’s ending changes: won when the aim the council chose was taken, partial when a city of the aim was won in the phase but not all
- **the old wall broken, Fort Moridia ours** (WarCouncil.Prepare (WarCouncil.cs:451-456)): 3.1 read them off the map; here a change when each of the 9 wall tiles (Zille ground touching Rizian ground) or Fort Moridia's tile (52) changes hands keeps a yes/no, and a fact joins the wall's
- **the General Staff’s phase, as the kit settles it** (AutoResolve.cs:122-489): the strengths and results are 3.1’s; the garrison’s size is not rounded and not kept at its tanks plus two, Wehlen’s warships are not kept at zero or more, the share of Zille it holds counts every land tile of the board the player doesn’t hold (99 land tiles, 45 of them Zille’s), and the game has no paratroopers or marines on its war table (3.1 counted them; they are always none). Units on ground that is lost are lost with it; 3.1 sent the deployed units back to the reserve first. Scenes of city events are not opened in a settled phase
- **when a phase’s opinion is booked** (ZilleCampaign.cs:516): 3.1 booked it in the C# that ended the phase; the port books it at the first step after the phase, once the War Council’s facts on the last phase (cities won and lost since the order) are current
- **when the council comes up** (WarCouncil.OfferCouncil (WarCouncil.cs:310-337)): 3.1 offered it each war turn from C#; the port places it after the balcony speech (turn 4), with the Wehlen negotiations (turn 5) and with the workers' strike (turn 6), shown when ZilleWar.War_Active == true && !(ZilleWar.Unit_City_Zille_Captured == true && ZilleWar.Unit_City_Auremina_Captured == true && ZilleWar.Unit_City_Isor_Captured == true && ZilleWar.Unit_City_Nanta_Captured == true)
- **the last phase as the council reads it** (WarCouncil.Prepare, LastPhaseFacts (WarCouncil.cs:382-512)): 3.1 read the phase's record (cities won and lost, the aim, the map it started from); the port keeps the aim, the cities, the land tiles held and the losses when the council gives the order (its ending changes) and compares at the next council. The ground counts net tiles, so a phase that won and lost as many reads as "none"
- **the standing naval orders lapsing** (WarCouncil.LapseStandingOrders (WarCouncil.cs:366-380)): changes when the council begins
- **when the calls come up, and in what order** (SupplyWar.Offer (SupplyWar.cs:554-612), Scheduler.Tiers (Scheduler.cs:21-28)): 3.1 added each call as a scene from C# and held it back by tier; the port places every call with each of the three councils (turn 4 after the balcony, turn 5 with the Wehlen negotiations, turn 6 with the workers' strike), shown when the turn's routine offered it, with scene orders for the tiers: the consulate first, then Beatrice, Alvarez and Saltana after the step's own scenes, then Hegel, then Smolak (whose ceasefire can end the war), then the council
- **when Alvarez’s post-war call comes up** (SupplyWar.LateAlvarez (SupplyWar.cs:762-788)): 3.1 added the call from C# on any step after the war while the lift was due; the port places it with the first scene of each turn 5-10 (Wehlen negotiations, the workers’ strike, the militia, the Vendonesam results, the mediation, the relationship announcement), once
- **what the dispatch reads** (AfterAction.Compute, Classify (AfterAction.cs:33-114)): 3.1 diffed the map at the phase’s start and end; the port reads the council’s facts on the last phase (cities won and lost against the map the council ordered the phase on), the operation’s phase war facts, and keeps each phase’s losses when it ends (ZilleWar.Dispatch_Dead1 = ZilleWar.War_Op_NorthernCrown_PhaseOurLosses; ZilleWar.Dispatch_Dead2 = ZilleWar.War_Op_NorthernCrown_PhaseOurLosses; ZilleWar.Dispatch_Dead3 = ZilleWar.War_Op_NorthernCrown_PhaseOurLosses;); the event notes are marked told when the next phase is ordered
- **the decree panel’s notification when a mod decree first becomes available** (WarDecrees.cs:1058): the game (4.0) lights it itself when a decree turns available during play (ChangeNotifications.EvaluateDecrees, read in its code), so the port sets nothing; not yet seen in a run (no war decree turned available in the runs)
- **the embargo line** (WorldEmbargo.cs:56): 3.1 widened the game’s line Rizia_Budget_Modifier_EastTradeReduced and changed its words; here the game’s line is hidden while the war’s rule holds and two lines of the mod show RiziaDLC.Budget_Modifier_EastTradeReduced with the embargo’s words. (3.1 also re-worded the game’s line for a King shielded by the game’s own exceptions; that case keeps the game’s words.)
- **reasons a game decree is blocked added by the mod (8)** (VanillaDecrees.ErrorFirst, VanillaDecreesAll.ErrorFirst): 3.1 put them first in the decree’s list, so their message showed before the game’s; the kit adds them after the game’s, so when a game reason also holds its message shows
- **the watchers’ first step** (VanillaDecrees.Watch, VanillaDecreesAll.Watch (VarInit)): 3.1 only recorded the flags on the first step it saw (a save from before the mod); the routines run the effect for a flag already on when the mod is first loaded
- **a story printed once** (WorldSystems.Once (WorldSystems.cs:153)): 3.1 kept one list of the stories printed; the port keeps a yes/no per story (ZilleWar.World_Done_*), set by the block that prints it. A story named with the turn in it (“HomeFront_T5”) is named per case of the rule it is printed under
- **the phase the papers read** (NewsWire.ReadPhase (NewsWire.cs:836)): 3.1 read the phase from the map it was fought on (AfterAction); the port reads the War Council’s facts on the last phase (its aim, the places gained and lost in it), the dispatch’s (liberated, the men lost, how many phases ran at this aim) and the phase before’s kept copies, once its kept items are kept
- **the day a game article keeps** (SweepEarlyKit.ApplyPress (SweepEarlyKit.cs:180)): 3.1 kept the war’s state the first step the item was enabled in a declared war, so an item shown before the declaration was rewritten when the war began; the port writes it the day the game first shows it, and an item shown before the declaration keeps the game’s text
- **how many places a phase won or lost (War_Zille_Operation<k>_Gains, _Losses)** (ZilleCampaign.cs:134): every rule asks only whether there were any, so the port keeps 1 or 0
- **what becomes of Manus Sazon at the front** (FinishManus.cs:406): 3.1 worked it out in C# from the operation after he left; the port asks each phase in turn (killed with his house’s unit, wounded in a costly phase, decorated in one that gained and lost nothing, else holding the line)
- **sentences 3.1 put before a decision’s closing cost tag: Turn05_Decision_EsqirisFieldShutsDown_Penalty, Turn06_Decision_SuperpowerTradeWar_Penalty, Turn06_Decision_PublicTransportationWorse_Penalty, Turn06_Decision_WestTradeReduced_Penalty, Turn07_Decision_ProvincialTaxSubsidyTwo** (SweepEarlyKit.cs:103): the kit adds to the end of the game’s text, so the sentence follows the tag
- **a story’s text as 3.1 printed it** (NewsWire.Publish (NewsWire.cs:228)): an article or report whose paragraphs change with the war is a text made of parts written once, when it is published; a value 3.1 printed in a sentence (a name, a number) is shown from its memory item when the game shows the text, so it stays current
- **who governs a liberated Zille after the Turn 7 debate** (LateState.cs:155): 3.1 changed the ownership flags and left the map as the liberation drew it; the port runs MapChange_Zille again, so the map shows the colours of the administration the King chose
- **Wehlen’s standing after a treaty** (LateState.cs:218): 3.1 set it to -3 whenever it left -4 to -1; a foreign relation keeps it between a floor and a ceiling, so it stays at the nearer end
- **when the treaty talks come up** (ZilleTreaty.Schedule (ZilleTreaty.cs:495)): 3.1 added the scene from C# the turn after the war ended, from step 9, until the talks were held; the port places it with a scene of step 9 of each turn from 5 to 10 (Turn05_FPnT_MorellaNegotiationsFeedback, Turn06_P_LucitaAzaroUpdate, Turn07_FPnT_RumburgMeeting, Turn08_A_RustyPhoneCall, Turn9_FPnT_ZilleReferendum, Turn10_War_Pales_Loss), shown when ZilleWar.War_Declared == true && ZilleWar.War_Over == true && ZilleWar.Treaty_Kind == "" && ZilleWar.World_EndTurn > 0 && RiziaDLCSetup.CurrentTurn > ZilleWar.World_EndTurn, titled per outcome (Kreleck, Mave Nortus, Wraclawitz)
- **the subtitle of the Mave Nortus talks while Mave Nortus is occupied** (ZilleTreaty.cs:495): 3.1 chose “Schoolhouse north of Mave Nortus” when the town was Rizian; the port keeps “Schoolhouse on the armistice line”
- **the cities Rizia’s troops leave after a recognition** (ZilleTreaty.cs:613): 3.1 kept their names in one text (ZilleWar.Treaty_Withdrawn); the port keeps a yes/no per city (ZilleWar.Treaty_Withdrawn_Zille, ZilleWar.Treaty_Withdrawn_Auremina, ZilleWar.Treaty_Withdrawn_Isor, ZilleWar.Treaty_Withdrawn_Nanta), which the papers on the treaty read
- **when the parade or the homecoming comes up** (VictoryParade.OnStep (VictoryParade.cs:91)): 3.1 added it from C# at any step of the turns after the war, once the talks were held, up to turn 9; the port places it in step 10 of turns 5 to 9 (the step after the talks) and in the first step of turns 6 to 9, shown when ZilleWar.War_Declared == true && ZilleWar.War_Over == true && ZilleWar.Victory_ParadeOffered == false && ZilleWar.Treaty_Kind != "" && ZilleWar.World_EndTurn > 0 && RiziaDLCSetup.CurrentTurn > ZilleWar.World_EndTurn && RiziaDLCSetup.CurrentTurn <= 9 and the outcome fits
- **Front Line and Divided Territory** (StrategicMap.cs:548): 3.1 put them on the Zille event place; the game (4.0) shows no statuses on an event place, so they are on Zille city’s place and seen while Rizia holds the city
- **Divided Territory: “Rizia holds part of Zille”** (StrategicMap.cs:53): 3.1 counted the Zille tiles Rizia held; the badge reads the four Zille city flags, so ground held without a city does not show it
- **Under Occupation** (StrategicMap.cs:548): 3.1 put the game’s own status on the towns; a map place status of the kit is a record of the mod, with its own text in the game’s icon and colour
- **the summary’s eight fact rows (casualties, the operation, the ceasefire, the treaty, prisoners, the embargo, the square, the strait)** (LateState.cs:471): a summary segment shows only its first row that holds, and in an ended war one of 3.1’s three war rows before them always holds, so 3.1 never showed them; the port leaves them out
- **when the four scenes 3.1 added from C# come up** (EarlyT5.OnStep, LateT9.OnStep, ReactionsHome.OfferCarlos, FinishManus.OfferVina): 3.1 added them in the step their rule first held; the port places each with a scene of the game in those steps, and its rule decides
- **Smolak’s call of turn 8 (ZilleWar/Late/SmolakT8)** (LateT8.cs:102): it needs a war still fought on turn 8, which no 3.1 game reached: left out
- **75 comparisons with nil** (WarCouncil.cs:621 (ChoosePlan) and others): 3.1 asked whether a value was never set; a memory item of the kit starts at its starting value, so they compare with that
- **11 memory items the 3.1 mod used without registering them: ZilleWar.Late_Asked, ZilleWar.Late_V_Hegel, ZilleWar.Late_V_Alvarez, ZilleWar.Late_V_Walker, ZilleWar.Late_V_Beatrice, ZilleWar.Late_V_Azmal, ZilleWar.Late_V_Saltana, ZilleWar.Late_V_Reinhart, ZilleWar.Late_V_Rayne, ZilleWar.Late_V_VanHoorten, ZilleWar.Late_ANVote** (LateT8.cs (the AN session’s vote) and others): 3.1’s Lua treated them as nil until set (and its saves didn’t keep them); here they start at 0, no or nothing, which is what its rules assumed
- **the pictures of the mod’s own codex entries (The Zille War, Strait of Kreleck, Bludish Freedom Front, Auremina, Isor)** (CodexEntries (3.1 used the game’s codex pictures)): the game’s pictures are not shipped; each entry shows a square piece of the mod’s own war map, toned like the codex’s paper (tools/zille-import/codex.py)

## Not converted

- **the War Council’s orders on the board (approach, navy, bombardment)** (WarCouncil.cs, ZilleOperation.cs:200-245): every phase opens on the one board (Phases II and III resume it as it was left); the forts, barrages, breaches, drop zones and landing waters 3.1 rebuilt per phase from the orders are not on it. The orders do decide the Wehzek landings
- **holding the line at the first council** (WarCouncil.cs:1304): the phases are fixed in order; when the King holds at the first council, Phase I is skipped and the next council offers Phase II on a board with no phase to resume from (not tested)
- **the liberation’s surrender of the last garrisons** (ZilleCampaign.cs:473-497): the Rizian towns still occupied stay occupied after a liberation
- **ZilleWar/Council/War: a line or link**: reads ZilleWar.War_Zille_Strength with the default 8
- **the war room call (ZilleWar/Calls/WarRoom)** (SupplyWarRoom.cs): 3.1 kept it only for old saves; the naval orders are part of the War Council, ported in slice 3
- **the lever news and reports, the supply lines of the resource panel (Rumburg’s credit, the Lespian gas, Valgsland’s ports), the ceasefire terms kept for the papers** (SupplyWar.ReportNewLevers, SupplyModifiers, GasContract, CeasefireTerms, SupplyNews): news and the resource panel come with slices 5 and 6; the levers themselves are counted by the calls and read by the council and the landings
- **the texts of the armistice and defeat cards and the refugees card that name the towns each side holds** (WorldModifiers.cs:465, WorldModifiers.cs:508): a situation’s text can’t change with the map in the kit; the cards keep their written text
- **the Nurity state religion article switched on by the Zpana dam’s item** (VanillaDecreesAll.FixDecreeNews (VanillaDecreesAll.cs:90)): a fix of which memory item shows a game article; a game text edit changes texts, not that item
- **the pictures of the war’s new codex entries (the game’s own “Codex Entries/c_zille” and others)** (WorldCodex.cs:17): a codex entry of the kit shows a picture of the mod’s; the game’s pictures are not copied
- **the words of the game’s token status Rizia_City_IntelHub in a war (5)** (SweepLateSystems.cs:43): the kit does not edit the game’s token statuses
- **ZilleWar/Late/SmolakT9: a line or link**: compares with nil
- **a rule in a game conversation** (FinishManus.cs:265): compares with nil
- **a rule in a game conversation** (FinishManus.cs:265): compares with nil
- **a rule in a game conversation** (FinishManus.cs:196): compares with nil
- **a rule in a game conversation** (FinishManus.cs:199): compares with nil
- **a rule in a game conversation** (AuditT6.cs:446): compares with nil
- **a rule in a game conversation** (SweepEarlyT6Home.cs:123): compares with nil
- **a rule in a game conversation** (AuditT6.cs:446): compares with nil
- **a rule in a game conversation** (SweepEarlyT6Home.cs:123): compares with nil
- **a rule in a game conversation** (AuditT6.cs:446): compares with nil
- **a rule in a game conversation** (SweepEarlyT6Home.cs:123): compares with nil
- **a rule in a game conversation** (AuditT6.cs:446): compares with nil
- **a rule in a game conversation** (SweepEarlyT6Home.cs:123): compares with nil
- **changes in a game conversation** (FinishManus.cs:168): reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 7/FPnT_RumburgMeeting**: reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 7/FPnT_RumburgMeeting**: reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 7/FPnT_RumburgMeeting**: reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 7/FPnT_RumburgMeeting**: reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 7/FPnT_RumburgMeeting**: reads ZilleWar.War_Zille_Strength with the default 8
- **a rule in a game conversation** (EarlyT7Diplomacy.cs:326): compares with nil
- **a rule in a game conversation** (FinishGold.cs:115): compares with nil
- **a rule in a game conversation** (FinishGold.cs:115): compares with nil
- **a rule in a game conversation** (FinishGold.cs:115): compares with nil
- **a line of the war in Rizia/Turn 8/FPnT_AlvarezVisit**: compares with nil
- **a line of the war in Rizia/Turn 8/FPnT_AlvarezVisit**: compares with nil
- **a line of the war in Rizia/Turn 8/SnO_SecurityBriefAndZille**: reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 8/SnO_SecurityBriefAndZille**: compares with nil
- **a line of the war in Rizia/Turn 8/SnO_SecurityBriefAndZille**: reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 8/SnO_SecurityBriefAndZille**: compares with nil
- **a line of the war in Rizia/Turn 9/FPnT_GRACERumburgMeeting**: reads ZilleWar.War_Zille_Strength with the default 8
- **a line of the war in Rizia/Turn 9/FPnT_GRACERumburgMeeting**: reads ZilleWar.War_Zille_Strength with the default 8
- **a rule in a game conversation** (ReactionsForeign.cs:388): compares with nil
- **the type of ZilleWar.War_Zille_Operation_Won**: never compared, set or read with a type in 3.1; kept as yes/no
- **12 stories 3.1 wrote but never printed: “Smolak Dismisses His Generals”, “Smolak Visits the Front”, “Thornbourgh Takes Credit”, “Thornbourgh Counts Its Money”, “Hegel Offers to Mediate”, “Hegel Waits”, “Arcasia Asks About Civilians”, “Contanan Cargo Waits in Port”, “Contanan Advisers in Zille”, “Lespia Counts Its Losses”, “The Lespian Patrols Report”, “Perla Raises Its Price”** (NewsWire.OperationReports (NewsWire.cs:1754) and others): the code that prints them never runs (Phase III is always the operation’s last, and the war-end coverage speaks instead); the port leaves them out

## Problems

- DecreeRow: RiziaDLC.Iza_AntiMonarchism (row of Iza_AntiMonarchism) isn’t recounted by the game in this index; the lasting change applies and reverses it instead

## Compile check

0 errors, 8 warnings.

- A “change memory” step: SetRichPresence(): Steam’s “now playing” line. Leave it out of a mod.
- A “change memory” step: SetRichPresence(): Steam’s “now playing” line. Leave it out of a mod.
- A “change memory” step: SetRichPresence(): Steam’s “now playing” line. Leave it out of a mod.
- A “change memory” step: SetRichPresence(): Steam’s “now playing” line. Leave it out of a mod.
- The game doesn’t check this routine by itself: it runs only when one of the game’s changes calls it. Your new rows run then too.
- The rule uses “SharedSupport.News_G_WehlenCondemnsLespia”, which belongs to Sordland. In a Rizia campaign it keeps its starting value.
- The changes uses “SharedSupport.News_G_WehlenDeploysForces”, which belongs to Sordland. In a Rizia campaign it keeps its starting value.
- It runs after every scene and step while its rule holds, and its changes add to a value (+= or -=): it adds again each time. Set the value (=), or make the changes end the rule.
