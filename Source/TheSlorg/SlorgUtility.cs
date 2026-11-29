using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace TheSlorg
{
    public static class SlorgUtility
    {
        public static bool IsSlorgFaction(Faction faction)
        {
            return faction != null && faction.def == SlorgDefOf.Slorg_CollectiveFaction;
        }

        /// <summary>Carries the collective link gene (drones and queens, linked or not).</summary>
        public static bool HasLinkGene(Pawn pawn)
        {
            return pawn?.genes != null && pawn.genes.HasActiveGene(SlorgDefOf.Slorg_CollectiveLink);
        }

        public static bool IsQueen(Pawn pawn)
        {
            return pawn?.genes != null && pawn.genes.HasActiveGene(SlorgDefOf.Slorg_HiveSovereign);
        }

        /// <summary>Any Slorg pawn at all, including disconnected drones.</summary>
        public static bool IsSlorg(Pawn pawn)
        {
            if (pawn?.genes == null)
            {
                return false;
            }
            foreach (Gene gene in pawn.genes.GenesListForReading)
            {
                if (gene.def.defName.StartsWith("Slorg_"))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A living pawn with the link gene, in a non-player faction.</summary>
        public static bool IsDrone(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.Faction != null
                && !pawn.Faction.IsPlayer
                && HasLinkGene(pawn);
        }

        /// <summary>A drone currently able to hear the collective: not captured, enslaved or severed.</summary>
        public static bool IsLinkedDrone(Pawn pawn)
        {
            return IsDrone(pawn)
                && !pawn.IsPrisoner
                && !pawn.IsSlave
                && !pawn.health.hediffSet.HasHediff(SlorgDefOf.Slorg_Severance);
        }

        public static bool IsSpace(PlanetTile tile)
        {
            return tile.Valid && tile.LayerDef != null && tile.LayerDef.isSpace;
        }

        /// <summary>
        /// Turns any Slorg into a disconnected drone. Full drones keep their implants; thralls, who never had any,
        /// lose their Slorg genes and keep only the severed-link marker.
        /// </summary>
        public static void MakeDisconnected(Pawn pawn)
        {
            if (pawn?.genes == null || pawn.genes.Xenotype == SlorgDefOf.Slorg_DisconnectedDrone || pawn.genes.Xenotype == SlorgDefOf.Slorg_FreedQueen)
            {
                return;
            }
            if (IsQueen(pawn))
            {
                MakeFreedQueen(pawn);
                return;
            }
            if (pawn.genes.Xenotype == SlorgDefOf.Slorg_Thrall)
            {
                foreach (Gene gene in pawn.genes.Xenogenes.ToList())
                {
                    if (gene.def.defName.StartsWith("Slorg_"))
                    {
                        pawn.genes.RemoveGene(gene);
                    }
                }
                pawn.genes.AddGene(SlorgDefOf.Slorg_Severed, xenogene: true);
                pawn.genes.SetXenotypeDirect(SlorgDefOf.Slorg_DisconnectedDrone);
            }
            else
            {
                pawn.genes.SetXenotype(SlorgDefOf.Slorg_DisconnectedDrone);
            }
            GrowHairBack(pawn);
            SlorgDesignation.Restore(pawn);
            if (pawn.guest != null)
            {
                // Without the collective's voice in their head, a freed drone is open to persuasion.
                pawn.guest.resistance = UnityEngine.Mathf.Min(pawn.guest.resistance, 8f);
                pawn.guest.will = UnityEngine.Mathf.Min(pawn.guest.will, 2f);
            }
            Hediff link = pawn.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_CollectiveLinkHediff);
            if (link != null)
            {
                pawn.health.RemoveHediff(link);
            }
        }

        /// <summary>
        /// A queen cut from the hive keeps her gifts: her implants can't call her back, and they work as a mechlink,
        /// making her a natural commander of machines.
        /// </summary>
        public static void MakeFreedQueen(Pawn pawn)
        {
            pawn.genes.SetXenotype(SlorgDefOf.Slorg_FreedQueen);
            BodyPartRecord brain = pawn.health.hediffSet.GetBrain();
            if (brain != null && !pawn.health.hediffSet.HasHediff(HediffDefOf.MechlinkImplant))
            {
                pawn.health.AddHediff(HediffDefOf.MechlinkImplant, brain);
            }
            Hediff link = pawn.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_CollectiveLinkHediff);
            if (link != null)
            {
                pawn.health.RemoveHediff(link);
            }
            GrowHairBack(pawn);
            if (pawn.guest != null)
            {
                pawn.guest.resistance = UnityEngine.Mathf.Min(pawn.guest.resistance, 8f);
                pawn.guest.will = UnityEngine.Mathf.Min(pawn.guest.will, 2f);
            }
            Find.LetterStack.ReceiveLetter("A queen set free",
                $"{pawn.LabelShortCap} has been cut from the hive. For the first time she is alone in her own head.\n\n"
                + "She keeps her implants with no risk of the collective calling her back, and they now work as a mechlink: "
                + "she is a natural commander of machines, with extra mech bandwidth and control groups. She also keeps a queen's resilience.\n\n"
                + "She's open to recruitment.",
                LetterDefOf.PositiveEvent, pawn);
        }

        /// <summary>
        /// Half-assimilated: the collective's genes without the cybernetics. Keeps the pawn's own body and looks.
        /// </summary>
        public static void MakeThrall(Pawn pawn)
        {
            if (pawn?.genes == null)
            {
                return;
            }
            pawn.genes.SetXenotype(SlorgDefOf.Slorg_Thrall);
            MakeHairless(pawn);
            SlorgDesignation.Designate(pawn, rememberName: true);
        }

        /// <summary>
        /// A Slorg queen is always female. Switches a male pawn over: gender, a female body and head, and no beard.
        /// </summary>
        public static void MakeFemale(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.gender != Gender.Male)
            {
                return;
            }
            pawn.gender = Gender.Female;
            if (pawn.story != null)
            {
                if (pawn.story.bodyType == BodyTypeDefOf.Male)
                {
                    pawn.story.bodyType = BodyTypeDefOf.Female;
                }
                if (pawn.story.headType != null && pawn.story.headType.gender == Gender.Male)
                {
                    HeadTypeDef head = DefDatabase<HeadTypeDef>.AllDefs
                        .Where(h => h.randomChosen && h.gender == Gender.Female)
                        .RandomElementWithFallback();
                    if (head != null)
                    {
                        pawn.story.headType = head;
                    }
                }
            }
            if (pawn.style != null)
            {
                pawn.style.beardDef = BeardDefOf.NoBeard;
            }
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
            if (pawn.Spawned && pawn.Faction != null && pawn.Faction.IsPlayer)
            {
                Messages.Message($"The queen's genes have remade {pawn.LabelShortCap}: a Slorg queen is always female.", pawn, MessageTypeDefOf.NeutralEvent);
            }
        }

        /// <summary>
        /// A queen's nanoprobes close her wounds within an hour or two: every open (non-permanent) injury heals by
        /// queenWoundHealPerHour. Called each collective refresh, which runs every <paramref name="intervalTicks"/>.
        /// </summary>
        public static void QueenFastHeal(Pawn pawn, int intervalTicks)
        {
            if (pawn?.health?.hediffSet == null || pawn.Dead || !HasQueenGene(pawn))
            {
                return;
            }
            // A queen's nanoprobes are as strong as the hive's: chronic conditions and lost parts are fixed at once.
            bool hadChronic = pawn.health.hediffSet.hediffs.Any(IsNanoprobeCurable);
            bool hadLost = FirstLostPart(pawn) != null;
            if (hadChronic || hadLost)
            {
                NanoprobeHeal(pawn);
                if (pawn.Faction != null && pawn.Faction.IsPlayer)
                {
                    Messages.Message($"{pawn.LabelShortCap}'s nanoprobes have repaired her body.", pawn, MessageTypeDefOf.PositiveEvent);
                }
            }

            float amount = SlorgDefOf.Slorg_Collective.queenWoundHealPerHour * intervalTicks / GenDate.TicksPerHour;
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs.ToList())
            {
                if (hediff is Hediff_Injury injury && !injury.IsPermanent())
                {
                    injury.Heal(amount);
                }
            }
        }

        public static bool HasQueenGene(Pawn pawn)
        {
            return IsQueen(pawn) || (pawn?.genes != null && pawn.genes.HasActiveGene(SlorgDefOf.Slorg_LiberatedSovereign));
        }

        /// <summary>
        /// Every queen wears her tiara, locked on, in place of any helmet. Anyone else wearing one (or carrying it)
        /// loses it: it crumbles away from anyone who isn't a queen.
        /// </summary>
        public static void MaintainTiara(Pawn pawn)
        {
            if (pawn?.apparel == null || pawn.Dead)
            {
                return;
            }
            Apparel worn = pawn.apparel.WornApparel.FirstOrDefault(a => a.def == SlorgDefOf.Slorg_QueenTiara);
            if (!HasQueenGene(pawn))
            {
                worn?.Destroy();
                Thing carried = pawn.inventory?.innerContainer.FirstOrDefault(t => t.def == SlorgDefOf.Slorg_QueenTiara);
                carried?.Destroy();
                return;
            }
            if (worn == null)
            {
                Apparel tiara = (Apparel)ThingMaker.MakeThing(SlorgDefOf.Slorg_QueenTiara);
                pawn.apparel.Wear(tiara, dropReplacedApparel: true, locked: true);
            }
            else if (!pawn.apparel.IsLocked(worn))
            {
                pawn.apparel.Lock(worn);
            }
        }

        /// <summary>Slorg are completely hairless.</summary>
        public static void MakeHairless(Pawn pawn)
        {
            bool changed = false;
            if (pawn.story != null && pawn.story.hairDef != HairDefOf.Bald)
            {
                pawn.story.hairDef = HairDefOf.Bald;
                changed = true;
            }
            if (pawn.style != null && pawn.style.beardDef != BeardDefOf.NoBeard)
            {
                pawn.style.beardDef = BeardDefOf.NoBeard;
                changed = true;
            }
            if (changed)
            {
                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
            }
        }

        /// <summary>A freed drone is an individual again: the hive's enforced baldness ends and hair grows back.</summary>
        public static void GrowHairBack(Pawn pawn)
        {
            if (pawn.story == null)
            {
                return;
            }
            if (pawn.story.hairDef == HairDefOf.Bald)
            {
                pawn.story.hairDef = PawnStyleItemChooser.RandomHairFor(pawn);
            }
            if (pawn.style != null && pawn.style.beardDef == BeardDefOf.NoBeard)
            {
                pawn.style.beardDef = PawnStyleItemChooser.RandomBeardFor(pawn);
            }
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        /// <summary>Fully assimilated: drone genes, the standard drone implants, and nanoprobes that mend the body.</summary>
        public static void MakeFullDrone(Pawn pawn)
        {
            if (pawn?.genes == null)
            {
                return;
            }
            pawn.genes.SetXenotype(SlorgDefOf.Slorg_Drone);
            DropAllGear(pawn);
            SlorgImplantSetExtension set = SlorgDefOf.Slorg_DroneKind.GetModExtension<SlorgImplantSetExtension>();
            if (set != null)
            {
                foreach (ImplantEntry entry in set.implants)
                {
                    if (entry.chance >= 1f)
                    {
                        SlorgImplants.Install(pawn, entry.hediff, entry.part);
                    }
                }
            }
            Hediff dormant = pawn.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_DormantNanoprobes);
            if (dormant != null)
            {
                pawn.health.RemoveHediff(dormant);
            }
            MakeHairless(pawn);
            SlorgDesignation.Designate(pawn, rememberName: true);
            NanoprobeHeal(pawn);
        }

        /// <summary>A new drone sheds everything it carried: clothes, weapons and inventory.</summary>
        public static void DropAllGear(Pawn pawn)
        {
            if (pawn.Spawned)
            {
                IntVec3 pos = pawn.Position;
                pawn.apparel?.DropAll(pos, forbid: false, dropLocked: true);
                pawn.equipment?.DropAllEquipment(pos, forbid: false);
                pawn.inventory?.DropAllNearPawn(pos);
            }
            else
            {
                pawn.apparel?.DestroyAll();
                pawn.equipment?.DestroyAllEquipment();
                pawn.inventory?.DestroyAll();
            }
        }

        /// <summary>Linked nanoprobes clear out chronic conditions: dementia, cataracts, bad backs, blocked arteries and the like.</summary>
        public static void NanoprobeHeal(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null || pawn.Dead)
            {
                return;
            }
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs.ToList())
            {
                if (IsNanoprobeCurable(hediff))
                {
                    pawn.health.RemoveHediff(hediff);
                }
            }
            // Capped, in case a part ever refuses to come back.
            for (int i = 0; i < 20 && ReplaceLostPart(pawn); i++)
            {
            }
        }

        public static bool IsNanoprobeCurable(Hediff hediff)
        {
            return hediff.def.chronic || SlorgDefOf.Slorg_Collective.nanoprobeCures.Contains(hediff.def);
        }

        /// <summary>
        /// The first genuinely lost part: not one that only counts as missing because a bionic or prosthetic above it
        /// replaced it.
        /// </summary>
        public static Hediff_MissingPart FirstLostPart(Pawn pawn)
        {
            HediffSet set = pawn.health.hediffSet;
            return set.GetMissingPartsCommonAncestors().FirstOrDefault(m => m.Part != null && !set.AncestorHasDirectlyAddedParts(m.Part));
        }

        /// <summary>Replaces one lost body part (the whole lost limb, not each finger) with a Slorg prosthetic.</summary>
        public static bool ReplaceLostPart(Pawn pawn)
        {
            Hediff_MissingPart missing = FirstLostPart(pawn);
            if (missing?.Part == null)
            {
                return false;
            }
            BodyPartRecord part = missing.Part;
            pawn.health.RestorePart(part);
            pawn.health.AddHediff(SlorgDefOf.Slorg_Prosthetic, part);
            return true;
        }

        /// <summary>
        /// Without the hive behind them, a carrier's nanoprobes work slowly: now and then they clear one chronic
        /// condition. Called each collective refresh, which runs every <paramref name="intervalTicks"/>.
        /// </summary>
        public static void NanoprobeSlowHeal(Pawn pawn, int intervalTicks)
        {
            if (pawn?.genes == null || pawn.Dead || !pawn.genes.HasActiveGene(SlorgDefOf.Slorg_Nanoprobes))
            {
                return;
            }
            Hediff_MissingPart lost = FirstLostPart(pawn);
            if (lost?.Part != null && Rand.MTBEventOccurs(SlorgDefOf.Slorg_Collective.nanoprobeLimbMtbDays, GenDate.TicksPerDay, intervalTicks))
            {
                string partLabel = lost.Part.Label;
                ReplaceLostPart(pawn);
                if (pawn.Faction != null && pawn.Faction.IsPlayer)
                {
                    Messages.Message($"{pawn.LabelShortCap}'s nanoprobes have built a Slorg prosthetic to replace their lost {partLabel}.", pawn, MessageTypeDefOf.PositiveEvent);
                }
            }

            Hediff target = pawn.health.hediffSet.hediffs.FirstOrDefault(IsNanoprobeCurable);
            if (target == null || !Rand.MTBEventOccurs(SlorgDefOf.Slorg_Collective.nanoprobeSlowCureMtbDays, GenDate.TicksPerDay, intervalTicks))
            {
                return;
            }
            string label = target.LabelBaseCap;
            pawn.health.RemoveHediff(target);
            if (pawn.Faction != null && pawn.Faction.IsPlayer)
            {
                Messages.Message($"{pawn.LabelShortCap}'s nanoprobes have cleared their {label.ToLower()}.", pawn, MessageTypeDefOf.PositiveEvent);
            }
        }

        /// <summary>The Slorg faction to hand a new thrall to, or null if the collective is gone from this world.</summary>
        public static Faction ResolveSlorgFaction(Faction preferred, PlanetTile tile)
        {
            GameComponent_SlorgCollective collective = GameComponent_SlorgCollective.Instance;
            bool Usable(Faction f) => f != null && !f.defeated && IsSlorgFaction(f)
                && !(collective != null && collective.SurfaceControlLost(f) && !IsSpace(tile));
            if (Usable(preferred))
            {
                return preferred;
            }
            Faction any = Find.FactionManager.FirstFactionOfDef(SlorgDefOf.Slorg_CollectiveFaction);
            return Usable(any) ? any : null;
        }

        /// <summary>New thralls on a colony map turn on it instead of leaving.</summary>
        public static void TurnOnColony(List<Pawn> pawns, Faction faction, Map map)
        {
            foreach (Pawn pawn in pawns)
            {
                if (pawn.Faction != faction)
                {
                    pawn.SetFaction(faction);
                }
                pawn.GetLord()?.RemovePawn(pawn);
            }
            LordMaker.MakeNewLord(faction,
                new LordJob_AssaultColony(faction, canKidnap: false, canTimeoutOrFlee: false, sappers: false,
                    useAvoidGridSmart: false, canSteal: false, breachers: false, canPickUpOpportunisticWeapons: true),
                map, pawns);
        }

        public static void AddSeverance(Pawn pawn)
        {
            if (!pawn.Dead && !pawn.health.hediffSet.HasHediff(SlorgDefOf.Slorg_Severance))
            {
                pawn.health.AddHediff(SlorgDefOf.Slorg_Severance);
            }
        }
    }
}
