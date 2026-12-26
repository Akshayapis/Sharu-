using UnityEngine;

namespace RoyalSheru.Core
{
    /// <summary>Shared keyboard/touch input state. Mobile controls write here; gameplay reads here.</summary>
    public static class InputBridge
    {
        public static Vector2 Move;
        public static Vector2 CameraDelta;
        public static float Throttle;
        public static float Steering;
        public static float Brake;
        public static float Handbrake;
        public static float Nitro;
        public static float Vertical;
        public static bool Run;
        public static bool JumpRequested;
        public static bool InteractRequested;
        public static bool AttackRequested;

        public static void ClearTouchActions()
        {
            Move = Vector2.zero;
            CameraDelta = Vector2.zero;
            Throttle = 0f;
            Steering = 0f;
            Brake = 0f;
            Handbrake = 0f;
            Nitro = 0f;
            Vertical = 0f;
            Run = false;
            JumpRequested = false;
            InteractRequested = false;
            AttackRequested = false;
        }
    }
}
