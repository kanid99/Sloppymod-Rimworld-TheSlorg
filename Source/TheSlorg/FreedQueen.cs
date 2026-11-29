using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace TheSlorg
{
    /// <summary>
    /// A freed queen in the player's colony can make drones of her own: her injection turns a person into a drone
    /// bound to her at once. She can also set any of them free, which undoes it and returns them to who they were.
    /// </summary>
    public static class FreedQueen
    {
        public static bool IsPlayerQueen(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.Faction != null && pawn.Faction.IsPlayer && !pawn.IsPrisoner
                && pawn.genes != null && pawn.genes.HasActiveGene(SlorgDefOf.Slorg_LiberatedSovereign);
        }

        public static List<Pawn> DronesOf(Pawn queen)
        {
            return CaptiveQueen.BoundTo(queen).ToList();
        }

        public static bool CanInject(Pawn queen, Pawn target, bool throwMessages)
        {
            void Reject(string text)
            {
                if (throwMessages)
                {
                    Messages.Message(text, target, MessageTypeDefOf.RejectInput, historical: false);
                }
            }

            if (!IsPlayerQueen(queen) || target == null || target == queen || target.Dead || !target.RaceProps.Humanlike || target.genes == null)
            {
                return false;
            }
            if (SlorgUtility.IsSlorg(target) || CaptiveQueen.IsBound(target))
            {
                Reject($"{target.LabelShortCap} is already Slorg.");
                return false;
            }
            if (target.health.hediffSet.HasHediff(SlorgDefOf.Slorg_NanoprobeInfection))
            {
                Reject($"{target.LabelShortCap} already carries the collective's nanoprobes. Cure the infection first.");
                return false;
            }
            bool ours = target.Faction != null && target.Faction.IsPlayer;
            if (!target.Downed && !ours && !target.IsPrisonerOfColony && !target.IsSlaveOfColony)
            {
                Reject($"{target.LabelShortCap} must be downed, or one of your colonists, prisoners or slaves.");
                return false;
            }
            int max = QueenCollective.MaxDrones(queen);
            if (max == 0)
            {
                Reject($"{queen.LabelShortCap}'s mind is hers alone: she can't hold drones without the collective implant. Grow it with Grow implant.");
                return false;
            }
            if (DronesOf(queen).Count >= max)
            {
                Reject($"{queen.LabelShortCap}'s collective can't hold more than {max} drones. Expand it with Grow implant, or set one free.");
                return false;
            }
            return true;
        }

        /// <summary>Turns the target into a full drone bound to the queen, remembering who they were.</summary>
        public static void Inject(Pawn queen, Pawn target)
        {
            Faction prior = target.Faction;
            bool wasPrisoner = target.IsPrisonerOfColony;
            bool wasSlave = target.IsSlaveOfColony;

            Hediff bond = HediffMaker.MakeHediff(SlorgDefOf.Slorg_QueenBound, target);
            HediffComp_QueenBound comp = bond.TryGetComp<HediffComp_QueenBound>();
            comp.queen = queen;
            comp.freedQueenBond = true;
            comp.hasPriorState = true;
            comp.priorFaction = prior;
            comp.wasPrisoner = wasPrisoner;
            comp.wasSlave = wasSlave;
            comp.wasColonist = prior != null && prior.IsPlayer && !wasPrisoner && !wasSlave;
            comp.priorXenotype = target.genes.Xenotype;
            comp.priorXenotypeName = target.genes.xenotypeName;
            comp.priorIconDef = target.genes.iconDef;
            comp.priorXenogenes = target.genes.Xenogenes.Select(g => g.def).ToList();
            comp.priorEndogenes = target.genes.Endogenes.Select(g => g.def).ToList();
            comp.priorHair = target.story?.hairDef;
            comp.priorBeard = target.style?.beardDef;

            if (wasPrisoner || wasSlave)
            {
                target.guest.SetGuestStatus(null);
            }
            if (prior != null && !prior.IsPlayer && !prior.HostileTo(Faction.OfPlayer))
            {
                prior.TryAffectGoodwillWith(Faction.OfPlayer, -40);
            }
            if (target.Faction != Faction.OfPlayer)
            {
                target.SetFaction(Faction.OfPlayer);
            }

            // The bond goes on first, so the collective never sees an unbound drone in the colony and burns it out.
            target.health.AddHediff(bond);
            SlorgUtility.MakeFullDrone(target);

            if (target.Spawned)
            {
                FleckMaker.ThrowLightningGlow(target.DrawPos, target.Map, 1.5f);
            }
            Messages.Message($"{queen.LabelShortCap}'s nanoprobes have remade {target.LabelShortCap} as a drone bound to her. "
                + "She can set them free again at any time.", target, MessageTypeDefOf.NeutralEvent);
            GameComponent_SlorgCollective.RefreshNow();
        }

        /// <summary>
        /// Undoes the injection: implants, genes, looks and name come back as they were, and the pawn returns to
        /// their old place: colonist, prisoner, slave, or whatever faction they came from.
        /// </summary>
        public static void SetFree(Pawn drone)
        {
            Hediff bond = drone.health.hediffSet.GetFirstHediffOfDef(SlorgDefOf.Slorg_QueenBound);
            HediffComp_QueenBound comp = bond?.TryGetComp<HediffComp_QueenBound>();
            if (comp == null)
            {
                return;
            }
            Pawn queen = comp.queen;

            if (!comp.hasPriorState)
            {
                // A drone with no life before the hive has nothing to go back to. It stays, as a disconnected drone.
                drone.health.RemoveHediff(bond);
                SlorgUtility.MakeDisconnected(drone);
                Messages.Message($"{queen?.LabelShortCap ?? "The queen"} has released {drone.LabelShortCap}. Born to the hive, it has no other life to return to, "
                    + "and stays as a disconnected drone.", drone, MessageTypeDefOf.NeutralEvent);
                return;
            }

            // The queen calls her nanoprobes back: the implants dissolve without a wound.
            foreach (Hediff hediff in drone.health.hediffSet.hediffs.ToList())
            {
                if (SlorgImplants.IsSlorgImplant(hediff) || hediff.def == SlorgDefOf.Slorg_CollectiveLinkHediff)
                {
                    drone.health.RemoveHediff(hediff);
                }
            }
            SlorgImplants.UpdateSkillBonus(drone);

            Pawn_GeneTracker genes = drone.genes;
            foreach (Gene gene in genes.Xenogenes.ToList())
            {
                genes.RemoveGene(gene);
            }
            foreach (Gene gene in genes.Endogenes.ToList())
            {
                if (gene.def.defName.StartsWith("Slorg_"))
                {
                    genes.RemoveGene(gene);
                }
            }
            foreach (GeneDef def in comp.priorEndogenes)
            {
                if (!genes.Endogenes.Any(g => g.def == def))
                {
                    genes.AddGene(def, xenogene: false);
                }
            }
            foreach (GeneDef def in comp.priorXenogenes)
            {
                genes.AddGene(def, xenogene: true);
            }
            genes.SetXenotypeDirect(comp.priorXenotype ?? XenotypeDefOf.Baseliner);
            genes.xenotypeName = comp.priorXenotypeName;
            genes.iconDef = comp.priorIconDef;

            if (drone.story != null && comp.priorHair != null)
            {
                drone.story.hairDef = comp.priorHair;
            }
            if (drone.style != null && comp.priorBeard != null)
            {
                drone.style.beardDef = comp.priorBeard;
            }
            drone.Drawer?.renderer?.SetAllGraphicsDirty();
            SlorgDesignation.Restore(drone);
            drone.health.RemoveHediff(bond);
            if (drone.Drafted)
            {
                drone.drafter.Drafted = false;
            }

            string outcome = ReturnToPlace(drone, comp);
            if (drone.Spawned)
            {
                FleckMaker.ThrowLightningGlow(drone.DrawPos, drone.Map, 1.5f);
            }
            Messages.Message($"{queen?.LabelShortCap ?? "The queen"} has set {drone.LabelShortCap} free. {outcome}", drone, MessageTypeDefOf.PositiveEvent);
            GameComponent_SlorgCollective.RefreshNow();
        }

        private static string ReturnToPlace(Pawn pawn, HediffComp_QueenBound comp)
        {
            Faction player = Faction.OfPlayer;
            if (comp.wasColonist)
            {
                return "They're themselves again, and still one of the colony.";
            }

            Faction home = comp.priorFaction != null && !comp.priorFaction.defeated && !comp.priorFaction.IsPlayer ? comp.priorFaction : null;
            if (comp.wasPrisoner || comp.wasSlave)
            {
                if (pawn.Faction != home)
                {
                    pawn.SetFaction(home);
                }
                pawn.guest.SetGuestStatus(player, comp.wasSlave ? GuestStatus.Slave : GuestStatus.Prisoner);
                return comp.wasSlave ? "They're your slave again." : "They're your prisoner again.";
            }

            if (pawn.Faction != home)
            {
                pawn.SetFaction(home);
            }
            if (pawn.Spawned && !pawn.Downed)
            {
                pawn.GetLord()?.RemovePawn(pawn);
                LordMaker.MakeNewLord(home, new LordJob_ExitMapBest(), pawn.Map, new List<Pawn> { pawn });
            }
            if (home == null)
            {
                return "With no faction to return to, they'll wander off.";
            }
            return home.HostileTo(player)
                ? $"They're back with {home.Name}, and an enemy again. They're heading for the map edge."
                : $"They're returning to {home.Name}.";
        }

        public static Command_Action SetFreeCommand(Pawn queen)
        {
            List<Pawn> drones = DronesOf(queen);
            Command_Action command = new Command_Action
            {
                defaultLabel = "Set a drone free",
                defaultDesc = $"Release one of {queen.LabelShortCap}'s drones. Her nanoprobes withdraw and the person is restored as they were: "
                    + "their own genes, looks and name, and their old place: colonist, prisoner, slave, or the faction they came from. "
                    + "Clothes and gear they dropped stay where they fell.\n\n"
                    + $"Her drones: {drones.Count} / {QueenCollective.MaxDrones(queen)}",
                icon = ContentFinder<Texture2D>.Get("UI/Icons/Genes/Slorg_Severed"),
                action = () =>
                {
                    List<FloatMenuOption> options = DronesOf(queen)
                        .Select(d => new FloatMenuOption(d.LabelShortCap, () => SetFree(d)))
                        .ToList();
                    Find.WindowStack.Add(new FloatMenu(options));
                }
            };
            if (drones.Count == 0)
            {
                command.Disable($"{queen.LabelShortCap} has no drones.");
            }
            return command;
        }
    }

    public class CompProperties_AbilityQueenInject : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityQueenInject()
        {
            compClass = typeof(CompAbilityEffect_QueenInject);
        }
    }

    public class CompAbilityEffect_QueenInject : CompAbilityEffect
    {
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            return FreedQueen.CanInject(parent.pawn, target.Pawn, throwMessages) && base.Valid(target, throwMessages);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            if (FreedQueen.CanInject(parent.pawn, target.Pawn, throwMessages: true))
            {
                FreedQueen.Inject(parent.pawn, target.Pawn);
            }
        }
    }

    /// <summary>Adds "Set a drone free" to a freed queen of the colony.</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Pawn_GetGizmos_FreedQueen_Patch
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> gizmos, Pawn __instance)
        {
            foreach (Gizmo gizmo in gizmos)
            {
                yield return gizmo;
            }
            if (ImplantGrowth.CanGrowBionics(__instance))
            {
                yield return ImplantGrowth.DroneCommand(__instance);
            }
            if (FreedQueen.IsPlayerQueen(__instance) && __instance.IsColonistPlayerControlled)
            {
                yield return FreedQueen.SetFreeCommand(__instance);
                yield return ImplantGrowth.Command(__instance);
            }
        }
    }
}
