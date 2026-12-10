namespace Venatio
{
    /// <summary>
    /// Anything a ball, blade or splash can hurt. Wyatt's monsters implement this:
    /// add ", Venatio.IHittable" after "MonoBehaviour" in the monster class.
    /// </summary>
    public interface IHittable
    {
        void TakeHit(float amount, bool blessed);
    }

    // Add new kinds at the END only: Unity stores enums as numbers.
    public enum Monster { Any, Husk, Sbilf, Strega, LupoMannaro, Demon }

    public enum ProjectileKind { Lead, Blessed, HolyWater }
}
