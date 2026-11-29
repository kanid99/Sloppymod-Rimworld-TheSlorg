using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheSlorg
{
    public enum QueenPower
    {
        /// <summary>Lasting: her collective counts extra minds for its link boosts (handled in the collective refresh).</summary>
        Focus,
        /// <summary>Her drones near her are commanded: faster and sharper for a while.</summary>
        Command,
        /// <summary>Her drones on the map are healed.</summary>
        Swarm,
        /// <summary>Enemies around her take neural shock.</summary>
        Shriek,
        /// <summary>Her drones on the map are pulled to her side.</summary>
        Transwarp
    }

    public class HediffCompProperties_QueenPower : HediffCompProperties
    {
        public QueenPower power;
        public float radius = 20f;
        public float amount;
        public HediffDef hediff;

        public HediffCompProperties_QueenPower()
        {
            compClass = typeof(HediffComp_QueenPower);
        }
    }

    /// <summary>
    /// The freed queen's powers (the Slorg Queen psycast path in Vanilla Psycasts Expanded). Each psycast puts one of
    /// these hediffs on her; the effect fires when it's added. Kept in this assembly so The Slorg never depends on VPE.
    /// </summary>
    public class HediffComp_QueenPower : HediffComp
    {
        public HediffCompProperties_QueenPower Props => (HediffCompProperties_QueenPower)props;

        public override void CompPostPostAdd(DamageInfo? dinfo)
        {
            base.CompPostPostAdd(dinfo);
            Pawn queen = Pawn;
            if (!queen.Spawned)
            {
                return;
            }
            Map map = queen.Map;
            switch (Props.power)
            {
                case QueenPower.Command:
                    foreach (Pawn drone in FreedQueen.DronesOf(queen).Where(d => d.Spawned && d.Map == map && d.Position.InHorDistOf(queen.Position, Props.radius)))
                    {
                        Hediff buff = drone.health.hediffSet.GetFirstHediffOfDef(Props.hediff);
                        if (buff != null)
                        {
                            drone.health.RemoveHediff(buff);
                        }
                        drone.health.AddHediff(Props.hediff);
                        FleckMaker.ThrowLightningGlow(drone.DrawPos, map, 0.8f);
                    }
                    break;

                case QueenPower.Swarm:
                    foreach (Pawn drone in FreedQueen.DronesOf(queen).Where(d => d.Spawned && d.Map == map))
                    {
                        foreach (Hediff_Injury injury in drone.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(i => !i.IsPermanent()).ToList())
                        {
                            injury.Heal(Props.amount);
                        }
                        FleckMaker.ThrowMetaIcon(drone.Position, map, FleckDefOf.HealingCross);
                    }
                    break;

                case QueenPower.Shriek:
                    foreach (Pawn victim in map.mapPawns.AllPawnsSpawned
                        .Where(p => p != queen && !p.Dead && p.HostileTo(queen) && p.Position.InHorDistOf(queen.Position, Props.radius))
                        .ToList())
                    {
                        victim.TakeDamage(new DamageInfo(SlorgDefOf.Slorg_NeuralShock, Props.amount, 0f, -1f, queen));
                    }
                    FleckMaker.Static(queen.Position, map, FleckDefOf.PsycastAreaEffect, Props.radius);
                    break;

                case QueenPower.Transwarp:
                    foreach (Pawn drone in FreedQueen.DronesOf(queen).Where(d => d.Spawned && d.Map == map && !d.Position.InHorDistOf(queen.Position, 3f)).ToList())
                    {
                        if (!CellFinder.TryFindRandomCellNear(queen.Position, map, 4, c => c.Standable(map) && c.GetFirstPawn(map) == null, out IntVec3 spot))
                        {
                            continue;
                        }
                        FleckMaker.ThrowLightningGlow(drone.DrawPos, map, 1.5f);
                        drone.jobs?.StopAll();
                        drone.Position = spot;
                        drone.Notify_Teleported();
                        FleckMaker.ThrowLightningGlow(drone.DrawPos, map, 1.5f);
                    }
                    break;
            }
        }
    }

    public static class QueenPowers
    {
        /// <summary>Extra minds Collective focus adds to her collective's link boosts while it lasts.</summary>
        public static int FocusBonus(Pawn queen)
        {
            HediffDef focus = DefDatabase<HediffDef>.GetNamedSilentFail("Slorg_PowerFocus");
            Hediff hediff = focus == null ? null : queen.health.hediffSet.GetFirstHediffOfDef(focus);
            return hediff == null ? 0 : Mathf.RoundToInt(hediff.TryGetComp<HediffComp_QueenPower>()?.Props.amount ?? 0f);
        }
    }
}
