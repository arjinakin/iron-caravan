namespace IronCaravan.Simulation
{
    /// <summary>Trenin üzerinde gittiği hat: mesafeyi noktaya çevirir.</summary>
    public interface ITrack
    {
        void Sample(float distance, out float x, out float z);
        /// <summary>Kapalı hatta mesafeyi başa sarar, açık hatta aynen döndürür.</summary>
        float Wrap(float distance);
    }
}
