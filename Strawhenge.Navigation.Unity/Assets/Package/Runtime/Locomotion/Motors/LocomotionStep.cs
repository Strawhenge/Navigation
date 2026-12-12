using UnityEngine;

namespace Strawhenge.Navigation.Unity.Locomotion.Motors
{
    // What LocomotionController wants the motor to do for one step.
    public readonly struct LocomotionStep
    {
        LocomotionStep(
            bool shouldMove,
            Vector3 velocity,
            Quaternion rotation,
            bool jumpStarted,
            bool isHeld = false,
            bool heldWithGravity = false)
        {
            ShouldMove = shouldMove;
            Velocity = velocity;
            Rotation = rotation;
            JumpStarted = jumpStarted;
            IsHeld = isHeld;
            HeldWithGravity = heldWithGravity;
        }

        // False while inactive or while a pivot plays: the motor leaves the character where it is, keeps
        // Rotation (the controller keeps the last move's velocity). EndStep isn't needed.
        public bool ShouldMove { get; }

        public Vector3 Velocity { get; }

        public Quaternion Rotation { get; }

        // True on the one step a jump begins (Velocity then rises). Motors that snap to the ground leave it.
        public bool JumpStarted { get; }

        // Locomotion is held (LocomotionController.Hold): something else moves and turns the character, and the
        // motor leaves its horizontal position and Rotation to that. With HeldWithGravity, Velocity is the drop
        // gravity asks for (no horizontal part), and whatever else moves the character leaves its height to the
        // motor; without, Velocity is zero and the motor moves the character not at all.
        public bool IsHeld { get; }

        public bool HeldWithGravity { get; }

        public static LocomotionStep Moving(Vector3 velocity, Quaternion rotation, bool jumpStarted = false) =>
            new(shouldMove: true, velocity, rotation, jumpStarted);

        public static LocomotionStep Held(float verticalSpeed, Quaternion rotation, bool withGravity) =>
            new(
                shouldMove: true,
                withGravity ? new Vector3(0f, verticalSpeed, 0f) : Vector3.zero,
                rotation,
                jumpStarted: false,
                isHeld: true,
                heldWithGravity: withGravity);

        public static LocomotionStep Stationary(Quaternion rotation) =>
            new(shouldMove: false, Vector3.zero, rotation, jumpStarted: false);
    }
}
