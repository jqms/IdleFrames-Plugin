// ...existing code...
    private System.Threading.Timer _windowDetectionTimer;
    private readonly TimeSpan _windowDetectionInterval = TimeSpan.FromSeconds(2);
    private bool _windowDetected = false;
    // ...existing code...
        protected override void OnEnabled() {
            _lastInputTime = DateTime.UtcNow;
            _isIdleFromTimeout = false;
            ApplyIdleSettings();

            // Start periodic window detection
            _windowDetected = false;
            _windowDetectionTimer = new System.Threading.Timer(_ =>
            {
                try
                {
                    if (!_windowDetected)
                    {
                        if (TryDetectGameWindow())
                        {
                            _windowDetected = true;
                            _windowDetectionTimer?.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
                        }
                    }
                }
                catch { /* swallow exceptions to avoid timer crash */ }
            }, null, TimeSpan.Zero, _windowDetectionInterval);

            Task.Run(Hooks.InitialiseHook);
        }

        protected override void OnDisabled() {
            if (_originalFps != -1) {
                SetMaxFps(_originalFps);
                _originalFps = -1;
            }
            _isIdleFromTimeout = false;
            _gfxMaxFramerate = null;

            // Stop window detection timer
            _windowDetectionTimer?.Dispose();
            _windowDetectionTimer = null;
            _windowDetected = false;

            Hooks.DisposeHook();
        }

        protected override void OnUnloaded() {
            Onix.Events.Rendering.RenderScreenGame -= RenderingOnRenderScreen;
            Onix.Events.Input.Input -= InputOnInput;
            _gfxMaxFramerate = null;
            // Stop window detection timer
            _windowDetectionTimer?.Dispose();
            _windowDetectionTimer = null;
            _windowDetected = false;
        }

        // Add this helper method for window detection
        private bool TryDetectGameWindow()
        {
            // Use your existing logic to check for the game window
            // For example, check if the foreground window title matches the game
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return false;
            int length = GetWindowText(hwnd, _windowTitleBuffer, _windowTitleBuffer.Length);
            if (length == 0) return false;
            ReadOnlySpan<char> title = _windowTitleBuffer.AsSpan(0, length);
            // Replace this with your actual game window title check
            if (title.ToString().Contains("Minecraft"))
            {
                // Store hwnd or perform any setup needed
                _lastCheckedWindow = hwnd;
                return true;
            }
            return false;
        }
    // ...existing code...
