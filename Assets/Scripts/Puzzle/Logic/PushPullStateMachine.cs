namespace Game.Puzzle.Logic
{
    public enum PushPullState { Idle, Snapping, Gripping, Releasing }

    public sealed class PushPullStateMachine
    {
        public PushPullState State { get; private set; }

        public bool BeginSnap()
        {
            if (State != PushPullState.Idle) return false;
            State = PushPullState.Snapping;
            return true;
        }

        public bool FinishSnap(bool succeeded)
        {
            if (State != PushPullState.Snapping) return false;
            State = succeeded ? PushPullState.Gripping : PushPullState.Idle;
            return true;
        }

        public bool BeginRelease()
        {
            if (State != PushPullState.Gripping && State != PushPullState.Snapping) return false;
            State = PushPullState.Releasing;
            return true;
        }

        public bool FinishRelease()
        {
            if (State != PushPullState.Releasing) return false;
            State = PushPullState.Idle;
            return true;
        }
    }
}
