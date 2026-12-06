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

    public enum Monster { Any, Husk, Sbilf, Strega, LupoMannaro }

    public enum ProjectileKind { Lead, Blessed, HolyWater }
}
