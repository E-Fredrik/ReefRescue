namespace ReefRescue.Creatures
{
    public class PuffTrigger
    {
        float lastNearAt = float.NegativeInfinity;

        public bool ShouldPuff(bool playerNear, float now, float stayPuffedSeconds)
        {
            if (playerNear)
            {
                lastNearAt = now;
            }
            return now - lastNearAt <= stayPuffedSeconds;
        }
    }
}
