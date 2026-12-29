namespace Game.Puzzle.Logic
{
    public static class InteractionSelectionLogic
    {
        public static bool IsBetterCandidate(float distance, int priority, int instanceId,
            float bestDistance, int bestPriority, int bestInstanceId) =>
            distance < bestDistance || (distance == bestDistance &&
                (priority < bestPriority || (priority == bestPriority && instanceId < bestInstanceId)));
    }
}
