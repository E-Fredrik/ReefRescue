namespace ReefRescue.TrashBeach
{
    public readonly struct SortOutcome
    {
        public SortOutcome(TrashType item, bool correct, int pay, int bonus)
        {
            Item = item;
            Correct = correct;
            Pay = pay;
            Bonus = bonus;
        }

        public TrashType Item { get; }
        public bool Correct { get; }
        public int Pay { get; }
        public int Bonus { get; }
    }
}
