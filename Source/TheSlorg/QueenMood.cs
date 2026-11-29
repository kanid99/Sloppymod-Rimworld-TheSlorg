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

    /// <summary>A hive-linked queen never gets negative mood thoughts.</summary>
    [HarmonyPatch(typeof(ThoughtUtility), nameof(ThoughtUtility.CanGetThought))]
    public static class ThoughtUtility_CanGetThought_Patch
    {
        public static void Postfix(Pawn pawn, ThoughtDef def, ref bool __result)
        {
            if (__result && QueenMood.IsNegativeMood(def) && QueenMood.IsHiveQueen(pawn))
            {
                __result = false;
            }
        }
    }
}
