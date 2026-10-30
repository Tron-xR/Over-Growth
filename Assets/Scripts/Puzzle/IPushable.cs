using UnityEngine;

namespace Game.Puzzle
{
    public interface IPushable
    {
        Pushable Component { get; }
        Transform Transform { get; }
        PushableConfig Config { get; }
        BoxCollider Collider { get; }
        Rigidbody Body { get; }
        Pose WorldPose { get; }
        bool IsGripping { get; }
        void BeginGrip(PushPullGrabber owner);
        void MoveTo(Pose pose, float deltaTime);
        void SetPoseForRelease(Pose pose);
        void EndGrip(bool resetToStart);
    }
}
