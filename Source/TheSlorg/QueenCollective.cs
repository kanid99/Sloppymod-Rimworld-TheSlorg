using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace TheSlorg
{
    /// <summary>
    /// "The collective": a queen-only brain implant that lets a freed queen hold a mind of her own made of drones.
    /// Each level holds more drones. Past the first few, every extra drone and every extra level makes it more
    /// likely that she loses herself in them and becomes the queen of a new hive.
    /// </summary>
    public class Hediff_CollectiveImplant : Hediff_Implant
    {
        public int level = 1;

        public override string LabelInBrackets => "level " + level;

        public override string TipStringExtra
        {
            get
            {
                string text = base.TipStringExtra;
                string extra = $"Drones: {FreedQueen.DronesOf(pawn).Count} / {QueenCollective.MaxDrones(pawn)}\n"
                    + $"Risk of losing herself: {QueenCollective.RiskDescription(pawn)}";
                return text.NullOrEmpty() ? extra : text + "\n" + extra;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref level, "level", 1);
        }
    }

    /// <summary>Carried by every member of a freed queen's collective. Severity is how many minds share the link on this map.</summary>
    public class Hediff_QueenLink : HediffWithComps
    {
        public override bool ShouldRemove => false;

        public override string LabelInBrackets => Mathf.RoundToInt(Severity) + " minds";
    }

    public static class QueenCollective
    {
        public static Hediff_CollectiveImplant ImplantOf(Pawn queen)
        {
            return queen?.health?.hediffSet?.GetFirstHediffOfDef(SlorgDefOf.Slorg_CollectiveImplant) as Hediff_CollectiveImplant;
        }

        /// <summary>0 without the implant: her mind is her own, and she holds no drones.</summary>
        public static int Level(Pawn queen)
        {
            return ImplantOf(queen)?.level ?? 0;
        }

        public static int MaxLevel => SlorgDefOf.Slorg_Collective.collectiveLevelDrones.Count - 1;

        public static int MaxDrones(Pawn queen)
        {
            List<int> table = SlorgDefOf.Slorg_Collective.collectiveLevelDrones;
            return table.Count == 0 ? 0 : table[Mathf.Clamp(Level(queen), 0, table.Count - 1)];
        }

        /// <summary>Mean days until she succumbs, or infinity when there's no risk.</summary>
        public static float SuccumbMtbDays(Pawn queen)
        {
            SlorgCollectiveDef tuning = SlorgDefOf.Slorg_Collective;
            int level = Level(queen);
            int drones = FreedQueen.DronesOf(queen).Count;
            int safe = tuning.collectiveSafeDrones;
            if (drones <= safe || level >= tuning.collectiveSuccumbMtbDays.Count)
            {
                return float.PositiveInfinity;
            }
            float baseMtb = tuning.collectiveSuccumbMtbDays[level];
            if (baseMtb <= 0f)
            {
                return float.PositiveInfinity;
            }
            // The listed figure is for a full collective; fewer drones past the safe number mean less risk.
            int room = Mathf.Max(1, MaxDrones(queen) - safe);
            float fullness = Mathf.Clamp01((float)(drones - safe) / room);
            return baseMtb / Mathf.Max(0.1f, fullness);
        }

        public static string RiskDescription(Pawn queen)
        {
            float mtb = SuccumbMtbDays(queen);
            if (float.IsInfinity(mtb))
            {
                return $"none (safe up to {SlorgDefOf.Slorg_Collective.collectiveSafeDrones} drones)";
            }
            float perDay = 1f - Mathf.Exp(-1f / mtb);
            return $"about {perDay.ToStringPercent("0.#")} a day";
        }

        /// <summary>Installs "the collective" at level 1, or raises it a level. Each level also brings a psylink level.</summary>
        public static void GrowLevel(Pawn queen)
        {
            Hediff_CollectiveImplant implant = ImplantOf(queen);
            if (implant == null)
            {
                SlorgImplants.Install(queen, SlorgDefOf.Slorg_CollectiveImplant, SlorgDefOf.Brain);
                implant = ImplantOf(queen);
                if (implant == null)
                {
                    return;
                }
            }
            else
            {
                implant.level = Mathf.Min(implant.level + 1, MaxLevel);
            }
            if (SlorgDefOf.Slorg_Collective.collectiveGrantsPsylink && ModsConfig.RoyaltyActive)
            {
                queen.ChangePsylinkLevel(1, sendLetter: false);
            }
            Find.LetterStack.ReceiveLetter($"The collective: level {implant.level}",
                $"{queen.LabelShortCap}'s collective has grown to level {implant.level}. She can now hold {MaxDrones(queen)} drones"
                + (SlorgDefOf.Slorg_Collective.collectiveGrantsPsylink && ModsConfig.RoyaltyActive ? ", and her psylink has grown a level" : "")
                + ".\n\n"
                + $"Up to {SlorgDefOf.Slorg_Collective.collectiveSafeDrones} drones are safe. Past that, the more drones she holds, the more likely she is to lose herself "
                + $"in them and become the queen of a new hive. Risk now: {RiskDescription(queen)}.",
                LetterDefOf.PositiveEvent, queen);
        }

        public static void CheckSuccumb(Pawn queen, int intervalTicks)
        {
            float mtb = SuccumbMtbDays(queen);
            if (!float.IsInfinity(mtb) && Rand.MTBEventOccurs(mtb, GenDate.TicksPerDay, intervalTicks))
            {
                Succumb(queen);
            }
        }

        /// <summary>
        /// She's lost in her drones. She becomes the queen of a new hive, a faction of its own, and she and every
        /// drone she holds turn on the colony.
        /// </summary>
        public static void Succumb(Pawn queen)
        {
            List<Pawn> drones = FreedQueen.DronesOf(queen);
            Faction hive = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(SlorgDefOf.Slorg_CollectiveFaction));
            Find.FactionManager.Add(hive);
            GameComponent_SlorgCollective.Instance?.RegisterRogueHive(hive);

            List<Pawn> all = new List<Pawn> { queen };
            all.AddRange(drones);
            foreach (Pawn drone in drones)
            {
                Hediff bond = drone.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_QueenBound);
                if (bond != null)
                {
                    drone.health.RemoveHediff(bond);
                }
            }
            foreach (Pawn pawn in all)
            {
                if (pawn.Drafted)
                {
                    pawn.drafter.Drafted = false;
                }
            }

            // Her own mind is gone: she's a hive queen again.
            queen.genes.SetXenotype(SlorgDefOf.Slorg_Queen);
            hive.leader = queen;

            Dictionary<Map, List<Pawn>> byMap = new Dictionary<Map, List<Pawn>>();
            foreach (Pawn pawn in all)
            {
                if (pawn.Spawned)
                {
                    if (!byMap.TryGetValue(pawn.Map, out List<Pawn> list))
                    {
                        byMap[pawn.Map] = list = new List<Pawn>();
                    }
                    list.Add(pawn);
                }
                else
                {
                    pawn.SetFaction(hive);
                }
            }
            foreach (KeyValuePair<Map, List<Pawn>> entry in byMap)
            {
                SlorgUtility.TurnOnColony(entry.Value, hive, entry.Key);
            }

            Find.LetterStack.ReceiveLetter("A new hive is born",
                $"{queen.LabelShortCap} has lost herself in her drones. The voices of {drones.Count} minds drowned out her own, "
                + $"and she has become the queen of a new hive: {hive.Name}.\n\n"
                + "She and every drone she held have turned on the colony. Kill or capture her and the new hive dies with her.",
                LetterDefOf.ThreatBig, new LookTargets(all));
            GameComponent_SlorgCollective.RefreshNow();
        }

        /// <summary>Severity of the queen-link hediff for a member: minds on its map, with the queen counting extra.</summary>
        public static float LinkStrength(Pawn member, Pawn queen, List<Pawn> members)
        {
            Map map = member.MapHeld;
            float count = members.Count(m => m.MapHeld == map);
            if (queen.MapHeld == map)
            {
                count += SlorgDefOf.Slorg_Collective.queenLinkQueenPresenceBonus;
            }
            count += QueenPowers.FocusBonus(queen);
            return count;
        }
    }
}
