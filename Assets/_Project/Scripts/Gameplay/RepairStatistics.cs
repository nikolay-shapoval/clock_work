namespace LastMinute
{
    public sealed class RepairStatistics
    {
        public float Seconds { get; private set; }
        public int Mistakes { get; private set; }
        public int PartsExamined { get; private set; }

        public void CountTime(float dt) => Seconds += dt;
        public void Mistake() => Mistakes++;
        public void Examine() => PartsExamined++;
        public string Duration => $"{(int)Seconds / 60:00}:{(int)Seconds % 60:00}";
    }
}
