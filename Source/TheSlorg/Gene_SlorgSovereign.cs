using System.Linq;
using RimWorld;
using Verse;

namespace TheSlorg
{
    /// <summary>
    /// The queen genes (hive sovereign and liberated sovereign). A Slorg queen is always female: anyone who gains
    /// one of these genes, by xenogerm or any other way, becomes female.
    /// </summary>
    public class Gene_SlorgSovereign : Gene
    {
        public override void PostAdd()
        {
            base.PostAdd();
            SlorgUtility.MakeFemale(pawn);
            SlorgUtility.MaintainTiara(pawn);
        }
    }
}
