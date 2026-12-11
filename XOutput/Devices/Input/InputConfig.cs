namespace XOutput.Devices.Input
{
    public enum ForceFeedbackMode
    {
        DualConstant = 0,
        SingleAxisConstant = 1,
        PeriodicSine = 2,
        PeriodicSquare = 3,
        CombinedConstant = 4,
    }

    public class InputConfig
    {
        /// <summary>
        /// Enables the force feedback for the controller.
        /// </summary>
        public bool ForceFeedback { get; set; }

        /// <summary>
        /// Force feedback effect mode for driver compatibility.
        /// </summary>
        public ForceFeedbackMode ForceFeedbackMode { get; set; } = ForceFeedbackMode.DualConstant;

        /// <summary>
        /// Swaps big (left) and small (right) vibration motors.
        /// </summary>
        public bool SwapMotors { get; set; }

        /// <summary>
        /// Vibration strength multiplier in percent (100 = normal, up to 200 = boosted curve for low-torque motors).
        /// </summary>
        public int ForceFeedbackStrength { get; set; } = 100;

        public InputConfig()
        {
            ForceFeedback = false;
            ForceFeedbackMode = ForceFeedbackMode.DualConstant;
            SwapMotors = false;
            ForceFeedbackStrength = 100;
        }

        public InputConfig(int forceFeedbackCount)
        {
            ForceFeedback = forceFeedbackCount > 0;
            ForceFeedbackMode = ForceFeedbackMode.DualConstant;
            SwapMotors = false;
            ForceFeedbackStrength = 100;
        }
    }
}
