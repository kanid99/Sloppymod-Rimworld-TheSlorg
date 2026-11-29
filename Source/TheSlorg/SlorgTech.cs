using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TheSlorg
{
    /// <summary>
    /// Slorg tech in someone who isn't Slorg: implants or bionics. The tech whispers (a mood penalty), and now and
    /// then its nanoprobes wake as an inert infection that slowly turns the carrier into a drone, unless the tech
    /// comes out or a Purge nanoprobes surgery flushes them.
    /// </summary>
    public static class InertNanoprobes
    {
        public static bool IsSlorgTech(Hediff hediff)
        {
            return SlorgImplants.IsSlorgImplant(hediff) || hediff.def.GetModExtension<SlorgBionicExtension>() != null;
        }

        public static bool HasSlorgTech(Pawn pawn)
        {
            return pawn?.health?.hediffSet != null && pawn.health.hediffSet.hediffs.Any(IsSlorgTech);
        }

        /// <summary>Not Slorg themselves, but one of ours (colonist, prisoner or slave).</summary>
        public static bool IsVulnerable(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.RaceProps.Humanlike && !SlorgUtility.IsSlorg(pawn)
                && ((pawn.Faction != null && pawn.Faction.IsPlayer) || pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony);
        }

        public static Hediff InfectionOf(Pawn pawn)
        {
            return pawn?.health?.hediffSet?.GetFirstHediffOfDef(SlorgDefOf.Slorg_InertNanoprobes);
        }

        /// <summary>Runs each collective refresh.</summary>
        public static void Tick(Pawn pawn, int intervalTicks)
        {
            if (!IsVulnerable(pawn))
            {
                return;
            }
            SlorgCollectiveDef tuning = SlorgDefOf.Slorg_Collective;
            bool tech = HasSlorgTech(pawn);
            Hediff infection = InfectionOf(pawn);
            float days = (float)intervalTicks / GenDate.TicksPerDay;

            if (infection == null)
            {
                if (tech && !pawn.health.hediffSet.HasHediff(SlorgDefOf.Slorg_NanoprobeInfection)
                    && Rand.MTBEventOccurs(tuning.inertContractMtbDays, GenDate.TicksPerDay, intervalTicks))
                {
                    infection = pawn.health.AddHediff(SlorgDefOf.Slorg_InertNanoprobes);
                    infection.Severity = 0.01f;
                    Find.LetterStack.ReceiveLetter("Nanoprobes stirring",
                        $"The nanoprobes in {pawn.LabelShortCap}'s Slorg tech have woken. They're spreading slowly, and if nothing is done {pawn.LabelShortCap} will become a drone.\n\n"
                        + "Remove the Slorg implants and bionics and the nanoprobes die back. A Purge nanoprobes surgery flushes them at once.",
                        LetterDefOf.NegativeEvent, pawn);
                }
                return;
            }

            if (tech)
            {
                infection.Severity += tuning.inertGrowthPerDay * days;
            }
            else
            {
                infection.Severity -= tuning.inertDecayPerDay * days;
            }

            if (infection.Severity <= 0.005f)
            {
                pawn.health.RemoveHediff(infection);
                Messages.Message($"Without Slorg tech to feed them, the nanoprobes in {pawn.LabelShortCap} have died off.", pawn, MessageTypeDefOf.PositiveEvent);
            }
            else if (infection.Severity >= 1f)
            {
                Succumb(pawn, infection);
            }
        }

        private static void Succumb(Pawn pawn, Hediff inert)
        {
            pawn.health.RemoveHediff(inert);
            Faction faction = SlorgUtility.ResolveSlorgFaction(null, pawn.Tile);
            Find.LetterStack.ReceiveLetter("Lost to the collective",
                $"The nanoprobes have finished with {pawn.LabelShortCap}. The call was too loud to ignore.",
                LetterDefOf.ThreatBig, pawn);
            if (faction == null)
            {
                SlorgUtility.MakeDisconnected(pawn);
                return;
            }
            Hediff infection = HediffMaker.MakeHediff(SlorgDefOf.Slorg_NanoprobeInfection, pawn);
            HediffComp_NanoprobeInfection comp = infection.TryGetComp<HediffComp_NanoprobeInfection>();
            comp.sourceFaction = faction;
            pawn.health.AddHediff(infection);
            comp.OnInfected(null);
            comp.Complete();
        }
    }

    /// <summary>Slorg tech in a non-Slorg whispers. Louder once its nanoprobes wake.</summary>
    public class ThoughtWorker_HearsTheCall : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (SlorgUtility.IsSlorg(p) || !InertNanoprobes.HasSlorgTech(p))
            {
                return ThoughtState.Inactive;
            }
            Hediff infection = InertNanoprobes.InfectionOf(p);
            if (infection == null)
            {
                return ThoughtState.ActiveAtStage(0);
            }
            return ThoughtState.ActiveAtStage(infection.Severity < 0.5f ? 1 : 2);
        }
    }

    /// <summary>Cuts a Slorg bionic out of a patient (usually a captured drone) as salvage for refurbishing.</summary>
    public class Recipe_SalvageSlorgBionic : Recipe_Surgery
    {
        public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
        {
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            {
                if (hediff.Part != null && hediff.def.GetModExtension<SlorgBionicExtension>() != null)
                {
                    yield return hediff.Part;
                }
            }
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            if (billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
            {
                return;
            }
            Hediff bionic = pawn.health.hediffSet.hediffs.FirstOrDefault(h => h.Part == part && h.def.GetModExtension<SlorgBionicExtension>() != null);
            if (bionic == null)
            {
                return;
            }
            pawn.health.RemoveHediff(bionic);
            Hediff_MissingPart missing = (Hediff_MissingPart)HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart, pawn, part);
            missing.lastInjury = HediffDefOf.SurgicalCut;
            missing.IsFresh = true;
            pawn.health.AddHediff(missing, part);

            Map map = billDoer?.MapHeld ?? pawn.MapHeld;
            if (map != null)
            {
                GenPlace.TryPlaceThing(ThingMaker.MakeThing(SlorgDefOf.Slorg_SalvagedBionic), billDoer?.PositionHeld ?? pawn.PositionHeld, map, ThingPlaceMode.Near);
            }
            if (billDoer != null)
            {
                TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
            }
        }
    }

    /// <summary>Marks a recipe only Slorg can work (the Slorg fabricator's bionics).</summary>
    public class SlorgOnlyRecipe : DefModExtension
    {
    }

    [HarmonyPatch(typeof(RecipeDef), nameof(RecipeDef.PawnSatisfiesSkillRequirements))]
    public static class RecipeDef_PawnSatisfiesSkillRequirements_Patch
    {
        public static void Postfix(RecipeDef __instance, Pawn pawn, ref bool __result)
        {
            if (__result && __instance.HasModExtension<SlorgOnlyRecipe>() && !SlorgUtility.IsSlorg(pawn))
            {
                __result = false;
            }
        }
    }
}
