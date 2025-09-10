using System;
using MinSharp;
using OnixRuntime.Api;
using OnixRuntime.Api.Utils;

namespace IdleFrames {
    public static class Hooks {
        private delegate IntPtr SetVolumeDelegate(IntPtr fmod, float volume, int a3, char a4);
        private static Hook<SetVolumeDelegate>? _setVolumeHook;
        
        public static void InitialiseHook() {
            _setVolumeHook = CreateHook<SetVolumeDelegate>(
                "48 83 EC ?? 33 C0 45 84 C9",
                SetVolumeDetour,
                "fmod.dll",
                "fmod_X64.dll"
            );
        }
        
        private static IntPtr SetVolumeDetour(IntPtr fmod, float volume, int a3, char a4) {
            if (IdleFrames.WantsChangeVolume)
                volume *= IdleFrames.Config.IdleMainVolume / 100f;
            return _setVolumeHook!.Original(fmod, volume, a3, a4);
        }
        
        public static void DisposeHooks() {
            _setVolumeHook?.Dispose();
        }
        
        public static Hook<T>? CreateHook<T>(string signaturePattern, T callback, string? moduleName = null, string? fallbackModuleName = null) where T : Delegate {
            IntPtr signature = IntPtr.Zero;
            try {
                signature = moduleName != null ? MemoryHelpers.ScanSignature(signaturePattern, moduleName) : MemoryHelpers.ScanSignature(signaturePattern);
            } catch (Exception) {
                // ignored
            }
            if (signature == IntPtr.Zero && fallbackModuleName != null) {
                try {
                    signature = MemoryHelpers.ScanSignature(signaturePattern, fallbackModuleName);
                } catch (Exception) {
                    // ignored
                }
            }
            if (signature == IntPtr.Zero) {
                new Logger("IdleFrames").Error($"Failed to find signature for hook: {typeof(T).Name}");
                return null;
            }
            Hook<T> hook = new(signature, callback);
            hook.Enable();
            return hook;
        }
    }
}