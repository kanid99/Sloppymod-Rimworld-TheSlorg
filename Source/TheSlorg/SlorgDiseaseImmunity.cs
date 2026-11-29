using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TheSlorg
{
    /// <summary>
    /// Anyone with Slorg genes is immune to disease: new diseases never take hold, and any they already have are
    /// cured at the next collective refresh. A disease is anything a disease incident gives, anything marked as an
    /// infection or as making the pawn feel sick, and the extra names listed in Slorg_Collective.xml. The Slorg's
    /// own nanoprobe conditions are never counted.
    /// </summary>
    public static class SlorgDiseaseImmunity
    {
        private static HashSet<HediffDef> diseases;

        public static bool IsDisease(HediffDef def)
        {
            if (def == null || def.defName.StartsWith("Slorg_"))
            {
                return false;
            }
            if (diseases == null)
            {
                diseases = new HashSet<HediffDef>();
                foreach (IncidentDef incident in DefDatabase<IncidentDef>.AllDefsListForReading)
                {
                    if (incident.diseaseIncident != null)
                    {
                        diseases.Add(incident.diseaseIncident);
                    }
                }
                foreach (string name in SlorgDefOf.Slorg_Collective.extraDiseases)
                {
                    HediffDef extra = DefDatabase<HediffDef>.GetNamedSilentFail(name);
                    if (extra != null)
                    {
                        diseases.Add(extra);
                    }
                }
            }
            return def.makesSickThought || def.isInfection || diseases.Contains(def);
        }

        public static void Cure(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null || pawn.Dead || !SlorgUtility.IsSlorg(pawn))
            {
                return;
            }
            List<Hediff> sick = pawn.health.hediffSet.hediffs.Where(h => IsDisease(h.def)).ToList();
            foreach (Hediff hediff in sick)
            {
                pawn.health.RemoveHediff(hediff);
            }
            if (sick.Count > 0 && pawn.Faction != null && pawn.Faction.IsPlayer)
            {
                Messages.Message($"{pawn.LabelShortCap}'s nanoprobes have destroyed their {string.Join(", ", sick.Select(h => h.LabelBase))}.",
                    pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            }
        }
    }

    /// <summary>Diseases never take hold in a Slorg.</summary>
    [HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.AddHediff), new[] { typeof(Hediff), typeof(BodyPartRecord), typeof(DamageInfo?), typeof(DamageWorker.DamageResult) })]
    public static class Pawn_HealthTracker_AddHediff_DiseaseImmunity_Patch
    {
        public static bool Prefix(Hediff hediff, Pawn ___pawn)
        {
            return hediff == null || !SlorgDiseaseImmunity.IsDisease(hediff.def) || !SlorgUtility.IsSlorg(___pawn);
        }
    }
}
