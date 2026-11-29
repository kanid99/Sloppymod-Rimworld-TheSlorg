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
            if (grown != null)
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
            SlorgImplantSetExtension set = SlorgDefOf.Slorg_QueenKind.GetModExtension<SlorgImplantSetExtension>();
            if (set == null)
            {
                return new List<ImplantEntry>();
            }
            return set.implants
                .Where(e => e.hediff != null && e.hediff != SlorgDefOf.Slorg_ControlImplant)
                .Where(e => !pawn.health.hediffSet.HasHediff(e.hediff))
                .Where(e => e.part == null || pawn.health.hediffSet.GetNotMissingParts().Any(p => p.def == e.part))
                .ToList();
        }

        public static void Start(Pawn pawn, ImplantEntry entry)
        {
            Hediff hediff = HediffMaker.MakeHediff(SlorgDefOf.Slorg_ImplantGrowth, pawn);
            HediffComp_ImplantGrowth comp = hediff.TryGetComp<HediffComp_ImplantGrowth>();
            comp.implant = entry.hediff;
            comp.part = entry.part;
            comp.ticksTotal = comp.ticksLeft = Mathf.RoundToInt(SlorgDefOf.Slorg_Collective.implantGrowthHours * GenDate.TicksPerHour);
            pawn.health.AddHediff(hediff);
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
                    Find.WindowStack.Add(new FloatMenu(options));
                }
            };
            if (growing != null)
            {
                command.Disable($"She is already growing {growing.implant?.label} ({growing.Progress.ToStringPercent()}).");
            }
            else if (missing.Count == 0)
            {
                command.Disable("She already has every implant a queen can grow.");
            }
            return command;
        }
    }
}
