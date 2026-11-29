using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace TheSlorg
{
    /// <summary>Marks a HediffDef as a Slorg bionic and lists the body parts it can replace.</summary>
    public class SlorgBionicExtension : DefModExtension
    {
        public List<BodyPartDef> parts = new List<BodyPartDef>();

        /// <summary>The item version, made at the fabricator or refurbished from salvage and installed by surgery.</summary>
        public ThingDef item;
    }

    /// <summary>
    /// Slorg bionics: better-than-natural replacement parts. A queen's nanoprobes can grow them in place of her own
    /// parts (Grow implant). Slorg implants already on the replaced part or below it are kept.
    /// </summary>
    public static class SlorgBionics
    {
        private static List<HediffDef> all;

        public static List<HediffDef> All => all ??= DefDatabase<HediffDef>.AllDefsListForReading
            .Where(d => d.GetModExtension<SlorgBionicExtension>() != null)
            .ToList();

        /// <summary>Every (bionic, part) pair the pawn could have grown: real parts that don't already carry that bionic.</summary>
        public static IEnumerable<(HediffDef def, BodyPartRecord part)> Options(Pawn pawn)
        {
            HediffSet set = pawn.health.hediffSet;
            foreach (HediffDef def in All)
            {
                foreach (BodyPartDef partDef in def.GetModExtension<SlorgBionicExtension>().parts)
                {
                    foreach (BodyPartRecord record in pawn.RaceProps.body.GetPartsWithDef(partDef))
                    {
                        if (set.AncestorHasDirectlyAddedParts(record) || set.hediffs.Any(h => h.def == def && h.Part == record))
                        {
                            continue;
                        }
                        yield return (def, record);
                    }
                }
            }
        }

        public static void Replace(Pawn pawn, HediffDef def, BodyPartRecord part)
        {
            if (part == null || pawn.health.hediffSet.AncestorHasDirectlyAddedParts(part))
            {
                return;
            }
            // Remember the Slorg implants on this part and below it, so a new arm keeps its weapons.
            List<(HediffDef def, BodyPartRecord part)> implants = pawn.health.hediffSet.hediffs
                .Where(h => SlorgImplants.IsSlorgImplant(h) && h.Part != null && IsSelfOrDescendant(h.Part, part))
                .Select(h => (h.def, h.Part))
                .ToList();

            pawn.health.RestorePart(part);
            pawn.health.AddHediff(def, part);

            foreach ((HediffDef implantDef, BodyPartRecord implantPart) in implants)
            {
                if (!pawn.health.hediffSet.hediffs.Any(h => h.def == implantDef && h.Part == implantPart))
                {
                    pawn.health.AddHediff(implantDef, implantPart);
                }
            }
            SlorgImplants.UpdateSkillBonus(pawn);
        }

        private static bool IsSelfOrDescendant(BodyPartRecord record, BodyPartRecord ancestor)
        {
            for (BodyPartRecord r = record; r != null; r = r.parent)
            {
                if (r == ancestor)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
