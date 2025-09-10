using System.Runtime.InteropServices;
using OnixRuntime.Api;
using OnixRuntime.Api.Inputs;
using OnixRuntime.Api.Maths;
using OnixRuntime.Api.Rendering;
using OnixRuntime.Plugin;

namespace IdleFrames {
    public class IdleFrames : OnixPluginBase {
        public static IdleFrames Instance { get; private set; } = null!;
        public static IdleFramesConfig Config { get; private set; } = null!;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, char[] lpString, int nMaxCount);

        private bool _isInMinecraft;
        private bool _isIdleFromTimeout;
        private readonly char[] _windowTitleBuffer = new char[256];
        private IntPtr _lastCheckedWindow = IntPtr.Zero;
        private bool _lastResult;
        private DateTime _lastWindowCheck = DateTime.MinValue;
        private DateTime _lastInputTime = DateTime.UtcNow;
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(100);
        private Angles _lastPlayerRotation;

        private int _frameCounter;
        private const int MinRenderLoopFps = 15;

        public static bool WantsChangeVolume;

        public IdleFrames(OnixPluginInitInfo initInfo) : base(initInfo) {
            Instance = this;
            DisablingShouldUnloadPlugin = false;
        }

        protected override void OnLoaded() {
            Config = new IdleFramesConfig(PluginDisplayModule, true);
            Onix.Events.Rendering.RenderScreenGame += RenderingOnRenderScreen;
            Onix.Events.Input.Input += InputOnInput;
            _isInMinecraft = IsMinecraftWindow();
            ApplyIdleSettings();
            _lastInputTime = DateTime.UtcNow;
        }

        private bool InputOnInput(InputKey key, bool isDown) {
            if (isDown) {
                _lastInputTime = DateTime.UtcNow;

                if (_isIdleFromTimeout) {
                    _isIdleFromTimeout = false;
                    ApplyIdleSettings();
                }
            }
            return false;
        }

        private void RenderingOnRenderScreen(RendererCommon2D gfx, float delta, string screenName, bool isHudHidden, bool isClientUi) {
            if (Onix.LocalPlayer == null) return;

            if (ShouldCancelFrame()) {
                return; 
            }

            if (Onix.LocalPlayer.Rotation != _lastPlayerRotation) {
                _lastPlayerRotation = Onix.LocalPlayer.Rotation;
                _lastInputTime = DateTime.UtcNow;

                if (_isIdleFromTimeout) {
                    _isIdleFromTimeout = false;
                    ApplyIdleSettings();
                }
            }
            bool currentlyInMinecraft = IsMinecraftWindow();

            if (currentlyInMinecraft != _isInMinecraft) {
                _isInMinecraft = currentlyInMinecraft;
                ApplyIdleSettings();
            }

            if (_isInMinecraft && !_isIdleFromTimeout) {
                TimeSpan timeSinceLastInput = DateTime.UtcNow - _lastInputTime;
                if (timeSinceLastInput.TotalMinutes >= Config.IdleTimeMinutes) {
                    _isIdleFromTimeout = true;
                    ApplyIdleSettings();
                }
            }
        }

        private bool ShouldCancelFrame() {
            bool shouldIdle = !_isInMinecraft || _isIdleFromTimeout;
            if (!shouldIdle) return false; 

            int targetFps = Config.IdleFpsLimit;
            switch (targetFps) {
                case <= 0:
                    return false;
                case >= MinRenderLoopFps: {
                    float targetFrameTime = 1.0f / targetFps; 
                    int sleepMs = (int)(targetFrameTime * 1000); 
                    Thread.Sleep(sleepMs);
                    return false;
                }
                default: {
                    const float baseFrameTime = 1.0f / MinRenderLoopFps; 
                    const int sleepMs = (int)(baseFrameTime * 1000);
                    Thread.Sleep(sleepMs);

                    _frameCounter++;
                    if (_frameCounter > MinRenderLoopFps) {
                        _frameCounter = 1;
                    }

                    int renderInterval = MinRenderLoopFps / targetFps;
                    bool shouldRender = (_frameCounter - 1) % renderInterval == 0;

                    return !shouldRender;
                }
            }
        }

        private bool IsMinecraftWindow() {
            DateTime now = DateTime.UtcNow;
            if (now - _lastWindowCheck < CheckInterval && _lastCheckedWindow != IntPtr.Zero) {
                return _lastResult;
            }

            _lastWindowCheck = now;
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == _lastCheckedWindow) {
                return _lastResult;
            }
            _lastCheckedWindow = hwnd;
            _lastResult = CheckWindowTitle(hwnd);
            return _lastResult;
        }

        private bool CheckWindowTitle(IntPtr hwnd) {
            if (hwnd == IntPtr.Zero) return false;
            try {
                int length = GetWindowText(hwnd, _windowTitleBuffer, _windowTitleBuffer.Length);
                if (length == 0) return false;
                ReadOnlySpan<char> title = _windowTitleBuffer.AsSpan(0, length);
                return title.Contains("Minecraft", StringComparison.OrdinalIgnoreCase) && title.Contains("Onix Client", StringComparison.OrdinalIgnoreCase);
            }
            catch {
                return false;
            }
        }

        private void ApplyIdleSettings() {
            bool shouldIdle = !_isInMinecraft || _isIdleFromTimeout;

            WantsChangeVolume = shouldIdle;
        }
        

        protected override void OnEnabled() {
            _lastInputTime = DateTime.UtcNow;
            _isIdleFromTimeout = false;
            ApplyIdleSettings();

            Task.Run(Hooks.InitialiseHook);
        }

        protected override void OnDisabled() {
            _isIdleFromTimeout = false;
            Hooks.DisposeHooks();
        }

        protected override void OnUnloaded() {
            Onix.Events.Rendering.RenderScreenGame -= RenderingOnRenderScreen;
            Onix.Events.Input.Input -= InputOnInput;
        }
    }
}