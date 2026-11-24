namespace ReefRescue.Creatures
{
    public readonly struct FlockWeights
    {
        public readonly float NeighbourRadius;
        public readonly float SeparationRadius;
        public readonly float Separation;
        public readonly float Alignment;
        public readonly float Cohesion;

        public FlockWeights(float neighbourRadius, float separationRadius, float separation, float alignment, float cohesion)
        {
            NeighbourRadius = neighbourRadius;
            SeparationRadius = separationRadius;
            Separation = separation;
            Alignment = alignment;
            Cohesion = cohesion;
        }
    }
}
