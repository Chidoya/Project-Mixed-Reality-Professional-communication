namespace ProCommVR.Hospital.BedsideActions
{
    /// <summary>
    /// bedside-actions "give_water": the cup on the cart in the room, a <see cref="HandOverItem"/> (since
    /// patient-interrupts the glasses and the tablet use the same behaviour). Kept as its own type so scenes and tests
    /// that look for the cup keep working.
    /// </summary>
    public class WaterCup : HandOverItem
    {
    }
}
