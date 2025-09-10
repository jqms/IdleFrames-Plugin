using OnixRuntime.Api;
using OnixRuntime.Api.OnixClient;

namespace IdleFrames {
    public partial class IdleFramesConfig : OnixModuleSettingRedirector {
        [Value(15)]
        [MinMax(15, 240)]
        [Name("Idle FPS Limit", "The maximum FPS when idle.")]
        public partial int IdleFpsLimit { get; set; }

        [Value(10)]
        [MinMax(1, 60)]
        [Name("Idle Time (Minutes)", "Time in minutes before applying idle settings when focused but inactive.")]
        public partial int IdleTimeMinutes { get; set; }

        [Air(5f)]

        [Category("Volume Settings")]
        [Value(10)]
        [MinMax(0, 100)]
        [Name("Idle Volume", "Audio volume when idle (0-100). Recommended to set your game main volume to 100.")]
        public partial int IdleMainVolume { get; set; }
    }
}