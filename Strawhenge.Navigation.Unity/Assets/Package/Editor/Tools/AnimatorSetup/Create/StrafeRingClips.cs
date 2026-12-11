using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // A clip for each direction of one of the Strafing blend tree's rings (walk or run).
    [Serializable]
    class StrafeRingClips
    {
        [SerializeField] AnimationClip _forward;
        [SerializeField] AnimationClip _forwardRight;
        [SerializeField] AnimationClip _right;
        [SerializeField] AnimationClip _backRight;
        [SerializeField] AnimationClip _back;
        [SerializeField] AnimationClip _backLeft;
        [SerializeField] AnimationClip _left;
        [SerializeField] AnimationClip _forwardLeft;

        public static string FieldName(StrafeDirection direction) => direction switch
        {
            StrafeDirection.Forward => nameof(_forward),
            StrafeDirection.ForwardRight => nameof(_forwardRight),
            StrafeDirection.Right => nameof(_right),
            StrafeDirection.BackRight => nameof(_backRight),
            StrafeDirection.Back => nameof(_back),
            StrafeDirection.BackLeft => nameof(_backLeft),
            StrafeDirection.Left => nameof(_left),
            _ => nameof(_forwardLeft)
        };

        public AnimationClip Get(StrafeDirection direction) => direction switch
        {
            StrafeDirection.Forward => _forward,
            StrafeDirection.ForwardRight => _forwardRight,
            StrafeDirection.Right => _right,
            StrafeDirection.BackRight => _backRight,
            StrafeDirection.Back => _back,
            StrafeDirection.BackLeft => _backLeft,
            StrafeDirection.Left => _left,
            _ => _forwardLeft
        };

        public void Set(StrafeDirection direction, AnimationClip clip)
        {
            switch (direction)
            {
                case StrafeDirection.Forward:
                    _forward = clip;
                    break;
                case StrafeDirection.ForwardRight:
                    _forwardRight = clip;
                    break;
                case StrafeDirection.Right:
                    _right = clip;
                    break;
                case StrafeDirection.BackRight:
                    _backRight = clip;
                    break;
                case StrafeDirection.Back:
                    _back = clip;
                    break;
                case StrafeDirection.BackLeft:
                    _backLeft = clip;
                    break;
                case StrafeDirection.Left:
                    _left = clip;
                    break;
                case StrafeDirection.ForwardLeft:
                default:
                    _forwardLeft = clip;
                    break;
            }
        }
    }
}
