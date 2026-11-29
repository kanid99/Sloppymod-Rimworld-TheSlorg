using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheSlorg
{
    public class HediffCompProperties_ImplantGrowth : HediffCompProperties
    {
        public HediffCompProperties_ImplantGrowth()
        {
            compClass = typeof(HediffComp_ImplantGrowth);
        }
    }

    /// <summary>A queen's nanoprobes building a Slorg implant inside her. When the time is up, it's installed.</summary>
    public class HediffComp_ImplantGrowth : HediffComp
    {
        public HediffDef implant;
        public BodyPartDef part;
        public int ticksLeft;
        public int ticksTotal;

        public float Progress => ticksTotal <= 0 ? 1f : 1f - (float)ticksLeft / ticksTotal;

        public override string CompLabelInBracketsExtra => implant == null ? null : $"{implant.label}, {Progress.ToStringPercent()}";

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            base.CompPostTickInterval(ref severityAdjustment, delta);
            ticksLeft -= delta;
            if (ticksLeft > 0)
            {
                return;
            }
            Pawn pawn = Pawn;
            HediffDef grown = implant;
            BodyPartDef where = part;
            pawn.health.RemoveHediff(parent);
            if (grown == SlorgDefOf.Slorg_CollectiveImplant)
            {
                QueenCollective.GrowLevel(pawn);
            }
            else if (grown != null)
            {
                SlorgImplants.Install(pawn, grown, where);
                Messages.Message($"{pawn.LabelShortCap}'s nanoprobes have finished growing {grown.labelNoun ?? grown.label}.", pawn, MessageTypeDefOf.PositiveEvent);
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Defs.Look(ref implant, "implant");
            Scribe_Defs.Look(ref part, "part");
            Scribe_Values.Look(ref ticksLeft, "ticksLeft");
            Scribe_Values.Look(ref ticksTotal, "ticksTotal");
        }
    }

    /// <summary>
    /// A queen can grow the Slorg implants she lacks: a queen made from a xenogerm has the genes but none of the
    /// tech, so her nanoprobes build it, one implant at a time.
    /// </summary>
    public static class ImplantGrowth
    {
        public static HediffComp_ImplantGrowth Growing(Pawn pawn)
        {
            return pawn.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_ImplantGrowth)?.TryGetComp<HediffComp_ImplantGrowth>();
        }

        /// <summary>The queen's implant set, minus the control implant (the hive grows that one, not her) and what she already has.</summary>
        public static List<ImplantEntry> Missing(Pawn pawn)
        {
            return MissingFromSet(pawn).Where(e => e.hediff != SlorgDefOf.Slorg_CollectiveImplant).ToList();
        }

        private static List<ImplantEntry> MissingFromSet(Pawn pawn)
        {
            SlorgImplantSetExtension set = SlorgDefOf.Slorg_QueenKind.GetModExtension<SlorgImplantSetExtension>();
            if (set == null)
            {
                return new List<ImplantEntry>();
            }
            // Queen-only implants that raid queens don't come with.
            List<ImplantEntry> options = set.implants.ToList();
            options.Add(new ImplantEntry { hediff = SlorgDefOf.Slorg_TranswarpCoil, part = BodyPartDefOf.Torso });
            return options
                .Where(e => e.hediff != null && e.hediff != SlorgDefOf.Slorg_ControlImplant)
                .Where(e => !pawn.health.hediffSet.HasHediff(e.hediff))
                .Where(e => e.part == null || pawn.health.hediffSet.GetNotMissingParts().Any(p => p.def == e.part))
                .ToList();
        }

        public static void Start(Pawn pawn, ImplantEntry entry)
        {
            Start(pawn, entry, SlorgDefOf.Slorg_Collective.implantGrowthHours);
        }

        public static void Start(Pawn pawn, ImplantEntry entry, float hours)
        {
            Hediff hediff = HediffMaker.MakeHediff(SlorgDefOf.Slorg_ImplantGrowth, pawn);
            HediffComp_ImplantGrowth comp = hediff.TryGetComp<HediffComp_ImplantGrowth>();
            comp.implant = entry.hediff;
            comp.part = entry.part;
            comp.ticksTotal = comp.ticksLeft = Mathf.RoundToInt(hours * GenDate.TicksPerHour);
            pawn.health.AddHediff(hediff);
        }

        /// <summary>Growing "the collective" (level 1), or expanding it a level. Null once it's at its highest level.</summary>
        private static FloatMenuOption CollectiveOption(Pawn queen)
        {
            int level = QueenCollective.Level(queen);
            if (level >= QueenCollective.MaxLevel)
            {
                return null;
            }
            SlorgCollectiveDef tuning = SlorgDefOf.Slorg_Collective;
            int next = level + 1;
            float hours = tuning.collectiveGrowthHoursPerLevel * next;
            int drones = tuning.collectiveLevelDrones[next];
            float mtb = next < tuning.collectiveSuccumbMtbDays.Count ? tuning.collectiveSuccumbMtbDays[next] : 0f;
            string risk = mtb <= 0f
                ? "no risk"
                : $"risk of losing herself when full: about {(1f - Mathf.Exp(-1f / mtb)).ToStringPercent("0.#")} a day";
            string psylink = tuning.collectiveGrantsPsylink && ModsConfig.RoyaltyActive ? ", +1 psylink level" : "";
            string label = level == 0
                ? $"The collective, level 1 ({drones} drones, {risk}{psylink}; {hours:0} h)"
                : $"Expand the collective to level {next} ({drones} drones, {risk}{psylink}; {hours:0} h)";
            ImplantEntry entry = new ImplantEntry { hediff = SlorgDefOf.Slorg_CollectiveImplant, part = SlorgDefOf.Brain };
            return new FloatMenuOption(label, () => Start(queen, entry, hours));
        }

        public static Command_Action Command(Pawn queen)
        {
            HediffComp_ImplantGrowth growing = Growing(queen);
            List<ImplantEntry> missing = Missing(queen);
            Command_Action command = new Command_Action
            {
                defaultLabel = "Grow implant",
                defaultDesc = $"Have {queen.LabelShortCap}'s nanoprobes grow one of the Slorg implants she lacks: weapons, armor, shield or senses. "
                    + $"It takes about {SlorgDefOf.Slorg_Collective.implantGrowthHours:0} hours, one implant at a time, and she can carry on as normal meanwhile.",
                icon = ContentFinder<Texture2D>.Get("UI/Icons/Genes/Slorg_Nanoprobes"),
                action = () =>
                {
                    List<FloatMenuOption> options = Missing(queen)
                        .Select(e => new FloatMenuOption(e.hediff.LabelCap, () => Start(queen, e)))
                        .ToList();
                    FloatMenuOption collective = CollectiveOption(queen);
                    if (collective != null)
                    {
                        options.Add(collective);
                    }
                    Find.WindowStack.Add(new FloatMenu(options));
                }
            };
            if (growing != null)
            {
                command.Disable($"She is already growing {growing.implant?.label} ({growing.Progress.ToStringPercent()}).");
            }
            else if (missing.Count == 0 && CollectiveOption(queen) == null)
            {
                command.Disable("She already has every implant a queen can grow.");
            }
            return command;
        }
    }
}
