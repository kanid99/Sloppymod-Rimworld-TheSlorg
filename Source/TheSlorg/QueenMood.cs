using HarmonyLib;
using RimWorld;
using Verse;

namespace TheSlorg
{
    /// <summary>A queen linked to the hive: the collective's will fills her head and nothing troubles her.</summary>
    public class ThoughtWorker_HiveQueen : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            return QueenMood.IsHiveQueen(p) ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
        }
    }

    /// <summary>A queen cut from the hive, alone in her own head for the first time.</summary>
    public class ThoughtWorker_FreedQueen : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            return p.genes != null && p.genes.HasActiveGene(SlorgDefOf.Slorg_LiberatedSovereign)
                ? ThoughtState.ActiveAtStage(0)
                : ThoughtState.Inactive;
        }
    }

    public static class QueenMood
    {
        public static bool IsHiveQueen(Pawn pawn)
        {
            return SlorgUtility.IsQueen(pawn) && SlorgUtility.IsLinkedDrone(pawn);
        }

        /// <summary>
        /// A mind held in a collective: a hive-linked queen or drone, or a drone bound to a queen (a freed queen's
        /// drones, or a captive queen's). The collective carries them; nothing troubles their mood.
        /// </summary>
        public static bool IsCollectiveMind(Pawn pawn)
        {
            return IsHiveQueen(pawn) || SlorgUtility.IsLinkedDrone(pawn) || CaptiveQueen.IsBound(pawn);
        }

        /// <summary>A mood thought that can only ever make a pawn feel worse.</summary>
        public static bool IsNegativeMood(ThoughtDef def)
        {
            if (def?.stages == null)
            {
                return false;
            }
            bool anyNegative = false;
            foreach (ThoughtStage stage in def.stages)
            {
                if (stage == null)
                {
                    continue;
                }
                if (stage.baseMoodEffect > 0f)
                {
                    return false;
                }
                if (stage.baseMoodEffect < 0f)
                {
                    anyNegative = true;
                }
            }
            return anyNegative;
        }
    }

    /// <summary>A mind held in a collective (hive queen, hive drone, or a drone bound to a queen) never gets negative mood thoughts.</summary>
    [HarmonyPatch(typeof(ThoughtUtility), nameof(ThoughtUtility.CanGetThought))]
    public static class ThoughtUtility_CanGetThought_Patch
    {
        public static void Postfix(Pawn pawn, ThoughtDef def, ref bool __result)
        {
            if (__result && QueenMood.IsNegativeMood(def) && QueenMood.IsCollectiveMind(pawn))
            {
                __result = false;
            }
        }
    }
}
