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
        /// <summary>The exact part, for bionics (which replace one specific arm, eye, ...).</summary>
        public BodyPartRecord partRecord;
        public int ticksLeft;
        public int ticksTotal;

        public float Progress => ticksTotal <= 0 ? 1f : 1f - (float)ticksLeft / ticksTotal;

        public override string CompLabelInBracketsExtra => implant == null
            ? null
            : $"{implant.label}{(partRecord != null ? " (" + partRecord.Label + ")" : "")}, {Progress.ToStringPercent()}";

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
            BodyPartRecord record = partRecord;
            pawn.health.RemoveHediff(parent);
            if (grown != null && record != null && grown.GetModExtension<SlorgBionicExtension>() != null)
            {
                SlorgBionics.Replace(pawn, grown, record);
                Messages.Message($"{pawn.LabelShortCap}'s nanoprobes have replaced their {record.Label} with {grown.labelNoun ?? grown.label}.", pawn, MessageTypeDefOf.PositiveEvent);
            }
            else if (grown == SlorgDefOf.Slorg_CollectiveImplant)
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
            Scribe_BodyParts.Look(ref partRecord, "partRecord");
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
            HediffSet set = pawn.health.hediffSet;
            return (set.GetFirstHediffOfDef(SlorgDefOf.Slorg_ImplantGrowth) ?? set.GetFirstHediffOfDef(SlorgDefOf.Slorg_ImplantGrowthDrone))
                ?.TryGetComp<HediffComp_ImplantGrowth>();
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

        public static void Start(Pawn pawn, ImplantEntry entry, float hours, BodyPartRecord record = null)
        {
            // A queen grows tech without slowing down; anyone else is weakened while it grows.
            HediffDef growthDef = SlorgUtility.HasQueenGene(pawn) ? SlorgDefOf.Slorg_ImplantGrowth : SlorgDefOf.Slorg_ImplantGrowthDrone;
            Hediff hediff = HediffMaker.MakeHediff(growthDef, pawn);
            HediffComp_ImplantGrowth comp = hediff.TryGetComp<HediffComp_ImplantGrowth>();
            comp.implant = entry.hediff;
            comp.part = entry.part;
            comp.partRecord = record;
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

        /// <summary>Drones (and disconnected drones) can grow Slorg bionics too, but are weakened while one grows.</summary>
        public static bool CanGrowBionics(Pawn pawn)
        {
            return pawn.IsColonistPlayerControlled && !SlorgUtility.HasQueenGene(pawn)
                && pawn.genes != null && pawn.genes.HasActiveGene(SlorgDefOf.Slorg_Nanoprobes);
        }

        public static Command_Action DroneCommand(Pawn pawn)
        {
            HediffComp_ImplantGrowth growing = Growing(pawn);
            Command_Action command = new Command_Action
            {
                defaultLabel = "Grow bionic",
                defaultDesc = $"Have {pawn.LabelShortCap}'s nanoprobes replace one of their body parts with a Slorg bionic. "
                    + $"It takes about {SlorgDefOf.Slorg_Collective.implantGrowthHours:0} hours, one at a time. While it grows, the work drains them: "
                    + "they're slower and less sharp until it's done.",
                icon = ContentFinder<Texture2D>.Get("UI/Icons/Genes/Slorg_Nanoprobes"),
                action = () =>
                {
                    List<FloatMenuOption> options = SlorgBionics.Options(pawn)
                        .Select(o => new FloatMenuOption($"{o.def.LabelCap} ({o.part.Label})",
                            () => Start(pawn, new ImplantEntry { hediff = o.def }, SlorgDefOf.Slorg_Collective.implantGrowthHours, o.part)))
                        .ToList();
                    Find.WindowStack.Add(new FloatMenu(options));
                }
            };
            if (growing != null)
            {
                command.Disable($"Already growing {growing.implant?.label} ({growing.Progress.ToStringPercent()}).");
            }
            else if (!SlorgBionics.Options(pawn).Any())
            {
                command.Disable("Every part that can be replaced already has a Slorg bionic.");
            }
            return command;
        }

        public static Command_Action Command(Pawn queen)
        {
            HediffComp_ImplantGrowth growing = Growing(queen);
            List<ImplantEntry> missing = Missing(queen);
            Command_Action command = new Command_Action
            {
                defaultLabel = "Grow implant",
                defaultDesc = $"Have {queen.LabelShortCap}'s nanoprobes grow one of the Slorg implants she lacks (weapons, armor, shield, senses), or replace one of her body parts with a Slorg bionic. "
                    + $"It takes about {SlorgDefOf.Slorg_Collective.implantGrowthHours:0} hours, one implant at a time, and she can carry on as normal meanwhile.",
                icon = ContentFinder<Texture2D>.Get("UI/Icons/Genes/Slorg_Nanoprobes"),
                action = () =>
                {
                    List<FloatMenuOption> options = Missing(queen)
                        .Select(e => new FloatMenuOption(e.hediff.LabelCap, () => Start(queen, e)))
                        .ToList();
                    foreach ((HediffDef def, BodyPartRecord part) in SlorgBionics.Options(queen))
                    {
                        ImplantEntry entry = new ImplantEntry { hediff = def };
                        options.Add(new FloatMenuOption($"{def.LabelCap} ({part.Label})",
                            () => Start(queen, entry, SlorgDefOf.Slorg_Collective.implantGrowthHours, part)));
                    }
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
            else if (missing.Count == 0 && CollectiveOption(queen) == null && !SlorgBionics.Options(queen).Any())
            {
                command.Disable("She already has every implant a queen can grow.");
            }
            return command;
        }
    }
}
