using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TheSlorg
{
    /// <summary>
    /// Tuning for the collective. Lives in XML so balance can be changed without recompiling.
    /// </summary>
    public class SlorgCollectiveDef : Def
    {
        /// <summary>How often (in ticks) the collective re-evaluates its drones.</summary>
        public int refreshIntervalTicks = 500;

        /// <summary>A living queen on the same map counts as this many extra drones for the collective link stages.</summary>
        public int queenPresenceBonusDrones = 10;

        /// <summary>Raids of at least this many points may bring the queen along.</summary>
        public float queenRaidMinPoints = 5000f;

        /// <summary>Chance a qualifying raid brings the queen.</summary>
        public float queenRaidChance = 0.5f;

        /// <summary>Name given to the settlement that holds the queen core.</summary>
        public string unicomplexName = "Unicomplex";

        /// <summary>Chance that a "purged" infection actually goes dormant, leaving a hidden sleeper agent.</summary>
        public float dormantChanceOnPurge = 0.4f;

        /// <summary>Chance a prisoner or slave who succumbs becomes a hidden sleeper instead of breaking out as a hostile thrall.</summary>
        public float captiveSleeperChance = 0.5f;

        /// <summary>How long a new sleeper waits before it starts injecting others.</summary>
        public int sleeperIncubationTicks = 60000;

        /// <summary>Days between a sleeper's injections.</summary>
        public FloatRange sleeperInjectIntervalDays = new FloatRange(0.5f, 1.5f);

        /// <summary>Chance an injection is noticed when another colonist is awake nearby, and when nobody is.</summary>
        public float witnessChanceObserved = 0.6f;
        public float witnessChanceUnobserved = 0.1f;

        /// <summary>Sleepers rise up once there are at least this many and they make up this share of the colony.</summary>
        public int uprisingMinSleepers = 3;
        public float uprisingColonistFraction = 0.34f;

        /// <summary>Chance the collective sends a raid to back up an uprising, and when it arrives.</summary>
        public float uprisingRaidChance = 0.5f;
        public int uprisingRaidDelayTicks = 2500;
        public float uprisingRaidPointsFactor = 0.7f;

        /// <summary>Colonists carrying Slorg implants: mean days between the collective's call (a mental break to rejoin it).</summary>
        public float collectiveCallMtbDays = 60f;

        /// <summary>A captive queen can call a drone this often, up to this many at once.</summary>
        public float captiveQueenSummonCooldownDays = 3f;
        public int captiveQueenMaxDrones = 6;

        /// <summary>Severity every open wound on a queen heals per hour. A bad gunshot (~15-30) closes in 1-2 hours.</summary>
        public float queenWoundHealPerHour = 15f;

        /// <summary>Non-Slorg carrying Slorg implants or bionics: mean days until their nanoprobes wake as an inert
        /// infection, how fast it grows per day while the tech is still in them (1 = drone), and how fast it dies back without it.</summary>
        public float inertContractMtbDays = 30f;
        public float inertGrowthPerDay = 0.1f;
        public float inertDecayPerDay = 0.25f;

        /// <summary>Hours a queen's nanoprobes take to grow one implant.</summary>
        public float implantGrowthHours = 6f;

        /// <summary>"The collective" implant: drones a freed queen can hold at each level (index = level; level 0 = no implant).</summary>
        public List<int> collectiveLevelDrones = new List<int> { 0, 3, 6, 10, 15, 20 };

        /// <summary>She can hold this many drones with no risk of losing herself, whatever her level.</summary>
        public int collectiveSafeDrones = 3;

        /// <summary>Mean days until she succumbs, per level, with a full collective (0 = no risk). Fewer drones past the
        /// safe number scale the risk down.</summary>
        public List<float> collectiveSuccumbMtbDays = new List<float> { 0f, 0f, 40f, 20f, 10f, 5f };

        /// <summary>Hours to grow the implant, per level being grown (level 1 = this, level 3 = three times this).</summary>
        public float collectiveGrowthHoursPerLevel = 12f;

        /// <summary>Each collective level also grants a psylink level (Royalty). Vanilla Psycasts Expanded spends these on its paths.</summary>
        public bool collectiveGrantsPsylink = true;

        /// <summary>The queen counts as this many extra minds for the link boosts of drones on her map.</summary>
        public int queenLinkQueenPresenceBonus = 2;

        /// <summary>Captive queen suppression (0-1): starting level, how much a warden session adds (plus per Social level),
        /// when wardens start working on it, the minimum to summon, and the level below which her drones seed sleepers.</summary>
        public float queenSuppressionStart = 0.5f;
        public float queenSuppressionPerSession = 0.15f;
        public float queenSuppressionPerSocialLevel = 0.015f;
        public float queenSuppressionWorkBelow = 0.8f;
        public float queenSuppressionToSummon = 0.5f;
        public float queenSuppressionDangerLevel = 0.3f;

        /// <summary>Mean days between hidden infections by her drones, just under the danger level and at zero suppression.</summary>
        public float queenSeedingMtbDaysAtDanger = 3f;
        public float queenSeedingMtbDaysAtZero = 0.5f;

        /// <summary>Containment platform: how fast suppression drains without power, and the mean days to a breakout
        /// at zero and at full suppression once the power has been out for an hour.</summary>
        public float containmentUnpoweredDrainPerDay = 1f;
        public float containmentBreakoutMtbDaysAtZero = 0.1f;
        public float containmentBreakoutMtbDaysAtFull = 1f;

        /// <summary>Adaptive physiology: hits of one damage type per adaptation level, how much each level resists,
        /// and how long without being hit by it before the adaptation fades.</summary>
        public int adaptationHitsPerLevel = 12;
        public List<float> adaptationResistance = new List<float> { 0.3f, 0.55f, 0.75f };
        public float adaptationFadeDays = 1f;

        /// <summary>Unlinked carriers of the nanoprobes gene (freed queens, disconnected and bound drones) clear one
        /// chronic condition this often on average, in days. Linked drones are cleared at once.</summary>
        public float nanoprobeSlowCureMtbDays = 3f;

        /// <summary>The same carriers replace one lost body part with a Slorg prosthetic this often on average, in days.
        /// Linked drones replace lost parts at once.</summary>
        public float nanoprobeLimbMtbDays = 2f;

        /// <summary>Conditions nanoprobes cure in linked drones, on top of anything marked chronic.</summary>
        public List<HediffDef> nanoprobeCures = new List<HediffDef>();

        /// <summary>
        /// Diseases every Slorg is immune to and cured of, on top of the ones found automatically (anything the
        /// body builds immunity to, anything a disease event gives). See SlorgDiseases.
        /// </summary>
        public List<HediffDef> diseaseCures = new List<HediffDef>();

        /// <summary>Also a disease to a Slorg: any condition whose label contains one of these (lower case).</summary>
        public List<string> diseaseLabelMatches = new List<string>();

        /// <summary>
        /// Also a disease to a Slorg, by defName. Unlike diseaseCures, names that don't exist (a DLC or mod that isn't
        /// loaded) are simply skipped, so this list can name DLC diseases safely.
        /// </summary>
        public List<string> diseaseNames = new List<string>();

        /// <summary>Traits a drone can share with the whole collective. A trait only spreads while a drone that naturally has it is linked.</summary>
        public List<ShareableTrait> shareableTraits = new List<ShareableTrait>();

        public bool IsShareable(Trait trait)
        {
            foreach (ShareableTrait entry in shareableTraits)
            {
                if (entry.def == trait.def && entry.degree == trait.Degree)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public class ShareableTrait
    {
        public TraitDef def;
        public int degree;
    }
}
