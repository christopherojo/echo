namespace Echo.World
{
    /// <summary>How many things there are to find in the stage that is played: what the pause menu asks for. Golden hares are gone.</summary>
    public static class GoldenHareTracker
    {
        public static int TotalInStage => LostParcels.Current != null ? LostParcels.Current.Total : 0;
    }
}
