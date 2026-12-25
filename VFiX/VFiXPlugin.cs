using BepInEx;
using System.Diagnostics;
using VFiX.Cache;
using VFiX.GrandparentPreSpawnEffect;
using VFiX.PooledEffectCleanup;

namespace VFiX
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(R2API.R2API.PluginGUID)]
    public sealed class VFiXPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = PluginAuthor + "." + PluginName;
        public const string PluginAuthor = "Gorakh";
        public const string PluginName = "VFiX";
        public const string PluginVersion = "1.1.4";

        private static VFiXPlugin _instance;
        internal static VFiXPlugin Instance => _instance;

        private void Awake()
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            SingletonHelper.Assign(ref _instance, this);

            Log.Init(Logger);

            FileCacheManager.Init();

            GrandparentPreSpawnEffectFix.Init();
            PooledEffectCleanupSoundFix.Init();

            stopwatch.Stop();
            Log.Message_NoCallerPrefix($"Initialized in {stopwatch.Elapsed.TotalMilliseconds:F0}ms");
        }

        private void OnDestroy()
        {
            SingletonHelper.Unassign(ref _instance, this);
        }
    }
}
