namespace Game.Puzzle.Logic
{
    public enum ObjectInteractionState { Idle, Carrying, Gripping }

    public sealed class ObjectInteractionStateMachine
    {
        public ObjectInteractionState State { get; private set; }

        public bool TryStart(ObjectInteractionState next)
        {
            if (State != ObjectInteractionState.Idle || next == ObjectInteractionState.Idle) return false;
            State = next;
            return true;
        }

        public bool Release(ObjectInteractionState expected)
        {
            if (State != expected) return false;
            State = ObjectInteractionState.Idle;
            return true;
        }
    }
}
