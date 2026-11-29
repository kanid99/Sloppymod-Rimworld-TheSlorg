using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace TheSlorg
{
    public class HediffCompProperties_QueenBound : HediffCompProperties
    {
        public HediffCompProperties_QueenBound()
        {
            compClass = typeof(HediffComp_QueenBound);
        }
    }

    /// <summary>
    /// A drone bound to a queen who serves the colony: summoned by a captive queen, or injected by a freed one.
    /// A freed queen's drones also remember who they were, so she can set them free again.
    /// </summary>
    public class HediffComp_QueenBound : HediffComp
    {
        public Pawn queen;

        /// <summary>Bound by a freed queen's injection rather than a captive queen's summons.</summary>
        public bool freedQueenBond;

        // Who the drone was before the injection. Only set for freed-queen drones.
        public bool hasPriorState;
        public Faction priorFaction;
        public bool wasColonist;
        public bool wasPrisoner;
        public bool wasSlave;
        public XenotypeDef priorXenotype;
        public string priorXenotypeName;
        public XenotypeIconDef priorIconDef;
        public List<GeneDef> priorXenogenes = new List<GeneDef>();
        public List<GeneDef> priorEndogenes = new List<GeneDef>();
        public HairDef priorHair;
        public BeardDef priorBeard;

        public override string CompLabelInBracketsExtra => queen != null ? queen.LabelShortCap : null;

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_References.Look(ref queen, "queen");
            Scribe_Values.Look(ref freedQueenBond, "freedQueenBond");
            Scribe_Values.Look(ref hasPriorState, "hasPriorState");
            Scribe_References.Look(ref priorFaction, "priorFaction");
            Scribe_Values.Look(ref wasColonist, "wasColonist");
            Scribe_Values.Look(ref wasPrisoner, "wasPrisoner");
            Scribe_Values.Look(ref wasSlave, "wasSlave");
            Scribe_Defs.Look(ref priorXenotype, "priorXenotype");
            Scribe_Values.Look(ref priorXenotypeName, "priorXenotypeName");
            Scribe_Defs.Look(ref priorIconDef, "priorIconDef");
            Scribe_Collections.Look(ref priorXenogenes, "priorXenogenes", LookMode.Def);
            Scribe_Collections.Look(ref priorEndogenes, "priorEndogenes", LookMode.Def);
            Scribe_Defs.Look(ref priorHair, "priorHair");
            Scribe_Defs.Look(ref priorBeard, "priorBeard");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                priorXenogenes ??= new List<GeneDef>();
                priorEndogenes ??= new List<GeneDef>();
                priorXenogenes.RemoveAll(g => g == null);
                priorEndogenes.RemoveAll(g => g == null);
            }
        }
    }

    /// <summary>
    /// A captured queen, held as a prisoner, can call drones to serve the colony. If she gets free, dies or is severed
    /// while the queen core stands, they turn on it.
    /// </summary>
    public static class CaptiveQueen
    {
        public static bool IsCaptiveQueen(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.IsPrisonerOfColony && SlorgUtility.IsQueen(pawn);
        }

        public static bool IsBound(Pawn pawn)
        {
            return pawn?.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(SlorgDefOf.Slorg_QueenBound);
        }

        public static IEnumerable<Pawn> BoundTo(Pawn queen)
        {
            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawns)
                {
                    if (QueenOf(pawn) == queen)
                    {
                        yield return pawn;
                    }
                }
            }
        }

        public static Pawn QueenOf(Pawn pawn)
        {
            return pawn?.health?.hediffSet?.GetFirstHediffOfDef(SlorgDefOf.Slorg_QueenBound)?.TryGetComp<HediffComp_QueenBound>()?.queen;
        }

        /// <summary>The "Summon drone" button, shown on the queen herself or on the platform holding her.</summary>
        public static Command_Action SummonCommand(Pawn queen)
        {
            Command_Action summon = new Command_Action
            {
                defaultLabel = "Summon drone",
                defaultDesc = $"Have {queen.LabelShortCap} call a drone to the colony. It will serve you as long as she stays captive. "
                    + "If she escapes, dies or is severed (while the queen core stands), every drone she called turns hostile.\n\n"
                    + $"Drones bound to her: {BoundTo(queen).Count()} / {SlorgDefOf.Slorg_Collective.captiveQueenMaxDrones}\n"
                    + $"Suppression: {QueenSuppression.Level(queen).ToStringPercent()} (needs {SlorgDefOf.Slorg_Collective.queenSuppressionToSummon.ToStringPercent()}). "
                    + $"Below {SlorgDefOf.Slorg_Collective.queenSuppressionDangerLevel.ToStringPercent()}, her drones start quietly infecting your colonists.",
                icon = ContentFinder<Texture2D>.Get("UI/Icons/Xenotypes/Slorg"),
                action = () => Summon(queen)
            };
            AcceptanceReport can = CanSummon(queen);
            if (!can.Accepted)
            {
                summon.Disable(can.Reason);
            }
            return summon;
        }

        public static AcceptanceReport CanSummon(Pawn queen)
        {
            SlorgCollectiveDef tuning = SlorgDefOf.Slorg_Collective;
            bool contained = Building_QueenContainment.IsContained(queen);
            if (!IsCaptiveQueen(queen) || queen.MapHeld == null || !(queen.Spawned || contained))
            {
                return false;
            }
            if (contained && !Building_QueenContainment.HolderOf(queen).Powered)
            {
                return "The containment platform has no power.";
            }
            if (queen.Downed && !contained)
            {
                return $"{queen.LabelShortCap} is too weak to call her drones.";
            }
            if (!ControlImplant.Has(queen))
            {
                return $"{queen.LabelShortCap} has no control implant. She can't call drones without it.";
            }
            if (QueenSuppression.Level(queen) < tuning.queenSuppressionToSummon)
            {
                return $"{queen.LabelShortCap} isn't suppressed enough to obey. Have your wardens suppress her.";
            }
            int bound = BoundTo(queen).Count();
            if (bound >= tuning.captiveQueenMaxDrones)
            {
                return $"{queen.LabelShortCap} already controls {bound} drones.";
            }
            int ready = GameComponent_SlorgCollective.Instance?.QueenSummonReadyTick(queen) ?? 0;
            if (Find.TickManager.TicksGame < ready)
            {
                return $"She can call another drone in {(ready - Find.TickManager.TicksGame).ToStringTicksToPeriod()}.";
            }
            if (!TryFindArrivalCell(queen.MapHeld, out _))
            {
                return "No drone could reach the colony.";
            }
            return true;
        }

        private static bool TryFindArrivalCell(Map map, out IntVec3 cell)
        {
            return CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && map.reachability.CanReachColony(c), map, CellFinder.EdgeRoadChance_Neutral, out cell);
        }

        public static void Summon(Pawn queen)
        {
            Map map = queen.MapHeld;
            if (!TryFindArrivalCell(map, out IntVec3 cell))
            {
                return;
            }
            Pawn drone = PawnGenerator.GeneratePawn(new PawnGenerationRequest(SlorgDefOf.Slorg_DroneKind, Faction.OfPlayer, PawnGenerationContext.NonPlayer,
                tile: map.Tile, forceGenerateNewPawn: true));
            Hediff bond = HediffMaker.MakeHediff(SlorgDefOf.Slorg_QueenBound, drone);
            bond.TryGetComp<HediffComp_QueenBound>().queen = queen;
            drone.health.AddHediff(bond);
            GenSpawn.Spawn(drone, cell, map);

            GameComponent_SlorgCollective.Instance?.SetQueenSummonReady(queen,
                Find.TickManager.TicksGame + (int)(SlorgDefOf.Slorg_Collective.captiveQueenSummonCooldownDays * GenDate.TicksPerDay));
            Find.LetterStack.ReceiveLetter("A drone answers",
                $"{queen.LabelShortCap} has called a drone to the colony. It will work for you as long as she stays captive.\n\n"
                + "If she escapes, dies or is severed from the hive, every drone bound to her will turn on the colony.",
                LetterDefOf.PositiveEvent, drone);
        }

        /// <summary>Checks every bound drone against its queen. Runs with each collective refresh.</summary>
        public static void CheckBonds()
        {
            Dictionary<Pawn, List<Pawn>> byQueen = new Dictionary<Pawn, List<Pawn>>();
            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawns)
                {
                    Hediff bond = pawn.health?.hediffSet?.GetFirstHediffOfDef(SlorgDefOf.Slorg_QueenBound);
                    if (bond == null || pawn.Dead)
                    {
                        continue;
                    }
                    Pawn queen = bond.TryGetComp<HediffComp_QueenBound>()?.queen;
                    if (queen == null)
                    {
                        Release(pawn);
                        continue;
                    }
                    if (!byQueen.TryGetValue(queen, out List<Pawn> list))
                    {
                        byQueen[queen] = list = new List<Pawn>();
                    }
                    list.Add(pawn);
                }
            }

            foreach (KeyValuePair<Pawn, List<Pawn>> entry in byQueen)
            {
                Pawn queen = entry.Key;
                if ((IsCaptiveQueen(queen) && ControlImplant.Has(queen)) || FreedQueen.IsPlayerQueen(queen))
                {
                    continue;
                }

                // A freed queen's drones answer only to her. When she's gone, they're simply free.
                if (entry.Value.Any(d => d.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_QueenBound)?.TryGetComp<HediffComp_QueenBound>()?.freedQueenBond == true))
                {
                    foreach (Pawn drone in entry.Value)
                    {
                        Release(drone);
                    }
                    Messages.Message($"With {queen.LabelShortCap} gone, the drones she made are cut loose. They're disconnected drones now.",
                        new LookTargets(entry.Value), MessageTypeDefOf.NeutralEvent);
                    continue;
                }
                bool escaped = !queen.Dead && !queen.Destroyed && SlorgUtility.IsQueen(queen)
                    && queen.Faction != null && !queen.Faction.IsPlayer && !queen.IsPrisonerOfColony;
                if (escaped)
                {
                    TurnHostile(queen, entry.Value, queen.Faction,
                        $"{queen.LabelShortCap} has escaped. Every drone she called has answered her again: {entry.Value.Count} drone(s) have turned on the colony.");
                    continue;
                }

                // Dead, severed, recruited or stripped of her control implant: her hold is gone. While the queen core stands, the collective raises a new
                // queen and takes her drones back. Only a world without Slorg control lets them go free.
                Map anyMap = entry.Value.FirstOrDefault(p => p.Spawned)?.Map;
                Faction collective = SlorgUtility.ResolveSlorgFaction(queen.Faction, anyMap?.Tile ?? PlanetTile.Invalid);
                if (collective != null)
                {
                    TurnHostile(queen, entry.Value, collective,
                        $"{queen.LabelShortCap}'s hold on her drones is gone, and the collective has already raised a new queen. "
                        + $"The {entry.Value.Count} drone(s) she called have rejoined the hive and turned on the colony.");
                }
                else
                {
                    foreach (Pawn drone in entry.Value)
                    {
                        Release(drone);
                    }
                    Messages.Message($"{queen.LabelShortCap}'s hold is broken, and with the queen core gone there is no hive to answer. Her drones are free.",
                        MessageTypeDefOf.PositiveEvent);
                }
            }
        }

        /// <summary>Queen gone, recruited or severed: the drone is simply free.</summary>
        private static void Release(Pawn drone)
        {
            Hediff bond = drone.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_QueenBound);
            if (bond != null)
            {
                drone.health.RemoveHediff(bond);
            }
            SlorgUtility.MakeDisconnected(drone);
        }

        private static void TurnHostile(Pawn queen, List<Pawn> drones, Faction faction, string letter)
        {
            Dictionary<Map, List<Pawn>> byMap = new Dictionary<Map, List<Pawn>>();
            foreach (Pawn drone in drones)
            {
                Hediff bond = drone.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_QueenBound);
                if (bond != null)
                {
                    drone.health.RemoveHediff(bond);
                }
                if (drone.Drafted)
                {
                    drone.drafter.Drafted = false;
                }
                if (drone.Spawned)
                {
                    if (!byMap.TryGetValue(drone.Map, out List<Pawn> list))
                    {
                        byMap[drone.Map] = list = new List<Pawn>();
                    }
                    list.Add(drone);
                }
                else
                {
                    drone.SetFaction(faction);
                }
            }
            foreach (KeyValuePair<Map, List<Pawn>> entry in byMap)
            {
                SlorgUtility.TurnOnColony(entry.Value, faction, entry.Key);
            }
            Find.LetterStack.ReceiveLetter("Bound drones turn hostile", letter, LetterDefOf.ThreatBig, new LookTargets(drones));
            GameComponent_SlorgCollective.RefreshNow();
        }
    }

    /// <summary>Adds "Summon drone" to a captive queen.</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Pawn_GetGizmos_CaptiveQueen_Patch
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> gizmos, Pawn __instance)
        {
            foreach (Gizmo gizmo in gizmos)
            {
                yield return gizmo;
            }
            if (ControlImplant.CanUse(__instance))
            {
                Pawn holder = __instance;
                Command_Action trace = new Command_Action
                {
                    defaultLabel = "Trace hive signal",
                    defaultDesc = "Use the control implant to follow the collective's signal back to its source: the Slorg Unicomplex and its queen core. "
                        + "Destroy the core and the Slorg lose this world.",
                    icon = ContentFinder<Texture2D>.Get("UI/Icons/Genes/Slorg_CollectiveLink"),
                    action = () => ControlImplant.TraceHiveSignal(holder)
                };
                AcceptanceReport canTrace = ControlImplant.CanTrace();
                if (!canTrace.Accepted)
                {
                    trace.Disable(canTrace.Reason);
                }
                yield return trace;
            }
            if (!CaptiveQueen.IsCaptiveQueen(__instance))
            {
                yield break;
            }
            yield return CaptiveQueen.SummonCommand(__instance);
        }
    }
}
