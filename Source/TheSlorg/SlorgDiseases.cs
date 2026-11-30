using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TheSlorg
{
    /// <summary>
    /// Slorg nanoprobes make every Slorg effectively immune to disease: no disease can take hold of one, and any
    /// they already carry (from before they were assimilated, or from a save made before this) is cleared at the
    /// next collective refresh.
    ///
    /// "Disease" is worked out once, from what the game has loaded, so it covers vanilla, the DLCs and other mods:
    /// anything the body builds immunity to (flu, plague, malaria, infections...), anything a disease event can
    /// give (gut worms, mechanites...), anything marked as an infection or as making the pawn feel sick (food
    /// poisoning...), anything on the collective's diseaseCures or diseaseNames lists, and anything whose label
    /// contains one of its diseaseLabelMatches words. The Slorg's own conditions (Slorg_*) never count.
    /// </summary>
    public static class SlorgDiseases
    {
        private static HashSet<HediffDef> diseases;

        public static bool IsDisease(HediffDef def)
        {
            if (diseases == null)
            {
                Build();
            }
            return def != null && diseases.Contains(def);
        }

        private static void Build()
        {
            diseases = new HashSet<HediffDef>();
            SlorgCollectiveDef settings = SlorgDefOf.Slorg_Collective;
            foreach (HediffDef def in DefDatabase<HediffDef>.AllDefsListForReading)
            {
                if (def.defName.StartsWith("Slorg_"))
                {
                    continue;
                }
                if (def.CompProps<HediffCompProperties_Immunizable>() != null || def.isInfection || def.makesSickThought)
                {
                    diseases.Add(def);
                    continue;
                }
                string label = def.label?.ToLowerInvariant() ?? "";
                if (settings.diseaseLabelMatches != null && settings.diseaseLabelMatches.Any(w => label.Contains(w)))
                {
                    diseases.Add(def);
                }
            }
            foreach (IncidentDef incident in DefDatabase<IncidentDef>.AllDefsListForReading)
            {
                if (incident.diseaseIncident != null)
                {
                    diseases.Add(incident.diseaseIncident);
                }
            }
            if (settings.diseaseNames != null)
            {
                foreach (string name in settings.diseaseNames)
                {
                    HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(name);
                    if (def != null)
                    {
                        diseases.Add(def);
                    }
                }
            }
            if (settings.diseaseCures != null)
            {
                foreach (HediffDef def in settings.diseaseCures)
                {
                    diseases.Add(def);
                }
            }
            Log.Message($"[The Slorg] Slorg nanoprobes protect against {diseases.Count} diseases.");
        }

        /// <summary>Clears every disease the pawn has, if they are a Slorg. Returns how many were cleared.</summary>
        public static int CureAll(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null || pawn.Dead || !SlorgUtility.IsSlorg(pawn))
            {
                return 0;
            }
            List<Hediff> sick = pawn.health.hediffSet.hediffs.Where(h => IsDisease(h.def)).ToList();
            foreach (Hediff hediff in sick)
            {
                pawn.health.RemoveHediff(hediff);
            }
            if (sick.Count > 0 && pawn.Faction != null && pawn.Faction.IsPlayer)
            {
                string names = string.Join(", ", sick.Select(h => h.LabelBase).Distinct());
                Messages.Message($"{pawn.LabelShortCap}'s nanoprobes have wiped out their {names}.", pawn,
                    MessageTypeDefOf.PositiveEvent);
            }
            return sick.Count;
        }
    }

    /// <summary>No disease can take hold of a Slorg.</summary>
    [HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.AddHediff),
        new[] { typeof(Hediff), typeof(BodyPartRecord), typeof(DamageInfo?), typeof(DamageWorker.DamageResult) })]
    public static class Pawn_HealthTracker_AddHediff_SlorgImmunity
    {
        public static bool Prefix(Pawn_HealthTracker __instance, Hediff hediff, Pawn ___pawn)
        {
            if (hediff == null || ___pawn == null || !SlorgDiseases.IsDisease(hediff.def) || !SlorgUtility.IsSlorg(___pawn))
            {
                return true;
            }
            return false;
        }
    }
}
