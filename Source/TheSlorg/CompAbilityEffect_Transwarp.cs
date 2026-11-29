using RimWorld;
using Verse;

namespace TheSlorg
{
    public class CompProperties_AbilityTranswarp : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityTranswarp()
        {
            compClass = typeof(CompAbilityEffect_Transwarp);
        }
    }

    /// <summary>
    /// The transwarp coil's jump: the caster vanishes and reappears at the chosen spot on the same map. It needs no
    /// line of sight, so it goes through walls, but not into fog or onto someone else.
    /// </summary>
    public class CompAbilityEffect_Transwarp : CompAbilityEffect
    {
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            Pawn pawn = parent.pawn;
            Map map = pawn.Map;
            IntVec3 cell = target.Cell;
            string reason = null;
            if (map == null || !cell.InBounds(map))
            {
                return false;
            }
            if (cell.Fogged(map))
            {
                reason = "Can't transwarp into unexplored space.";
            }
            else if (!cell.Standable(map))
            {
                reason = "Can't transwarp there: no room to stand.";
            }
            else if (cell.GetFirstPawn(map) is Pawn other && other != pawn)
            {
                reason = "Someone is already standing there.";
            }
            if (reason != null)
            {
                if (throwMessages)
                {
                    Messages.Message(reason, new LookTargets(cell, map), MessageTypeDefOf.RejectInput, historical: false);
                }
                return false;
            }
            return base.Valid(target, throwMessages);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn pawn = parent.pawn;
            Map map = pawn.Map;
            if (map == null || !Valid(target))
            {
                return;
            }
            FleckMaker.ThrowLightningGlow(pawn.DrawPos, map, 2f);
            FleckMaker.ThrowMicroSparks(pawn.DrawPos, map);
            pawn.jobs?.StopAll();
            pawn.Position = target.Cell;
            pawn.Notify_Teleported();
            FleckMaker.ThrowLightningGlow(pawn.DrawPos, map, 2f);
            FleckMaker.ThrowMicroSparks(pawn.DrawPos, map);
        }
    }
}
