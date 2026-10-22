using RoR2;
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using VFiX.Cache.Serialization;

using Path = System.IO.Path;

namespace VFiX.Cache
{
    internal static class FileCacheManager
    {
        private static readonly string _cacheDirectory = Path.Combine(Application.persistentDataPath, VFiXPlugin.PluginGUID, "cache");
        private static readonly string _cacheVersionFilePath = Path.Combine(_cacheDirectory, "version");

        private static string _gameVersionString;

        public static GenericCache<EffectIndex[], ArraySerializer<EffectIndex, EffectIndexSerializer>> EffectRestarterIndices = new GenericCache<EffectIndex[], ArraySerializer<EffectIndex, EffectIndexSerializer>>(Path.Combine(_cacheDirectory, "effect-restarter-indices"), new ArraySerializer<EffectIndex, EffectIndexSerializer>(new EffectIndexSerializer()));

        public static string GetGameVersionString()
        {
            if (_gameVersionString == null)
            {
                string buildVersion;
                {
                    FieldInfo buildVersionField = typeof(AutomatedBuildVersion).GetField(nameof(AutomatedBuildVersion.buildVersionString), BindingFlags.Public | BindingFlags.Static);
                    if (buildVersionField != null && buildVersionField.GetValue(null) is string buildVersionString && !string.IsNullOrWhiteSpace(buildVersionString))
                    {
                        buildVersion = buildVersionString;
                    }
                    else
                    {
                        Log.Error($"Failed to find field AutomatedBuildVersion.buildVersionString, using compile constant build version: {AutomatedBuildVersion.buildVersionString}");
                        buildVersion = AutomatedBuildVersion.buildVersionString;
                    }
                }

                _gameVersionString = $"{Application.version}#{buildVersion}";
                Log.Debug($"Game version is {_gameVersionString}");
            }

            return _gameVersionString;
        }

        private static bool hasCacheForVersion(string version)
        {
            if (!File.Exists(_cacheVersionFilePath))
            {
                return false;
            }

            try
            {
                string cacheVersion = File.ReadAllText(_cacheVersionFilePath);
                return cacheVersion == version;
            }
            catch (Exception e)
            {
                Log.Error_NoCallerPrefix($"Failed to read cache version, all caches will be regenerated: {e}");
                return false;
            }
        }

        public static void Init()
        {
            Log.Debug($"Cache directory located at: {_cacheDirectory}");

            string currentVersion = GetGameVersionString();

            // Make sure cache dir exists
            Directory.CreateDirectory(_cacheDirectory);

            if (!hasCacheForVersion(currentVersion))
            {
                Log.Debug("Cache is out of date, clearing");

                ClearCache();

                // Write current version to cache
                File.WriteAllText(_cacheVersionFilePath, currentVersion);
            }
        }

        private static int ClearCache()
        {
            int filesRemoved = 0;
            foreach (string cacheFilePath in Directory.EnumerateFiles(_cacheDirectory))
            {
                try
                {
                    File.Delete(cacheFilePath);
                    filesRemoved++;
                }
                catch (Exception e)
                {
                    Log.Error_NoCallerPrefix($"Failed to delete cache file '{Path.GetFileName(cacheFilePath)}': {e}");
                }
            }

            return filesRemoved;
        }

        [ConCommand(commandName = "vfix_clear_cahe", helpText = "Deletes all cache files used by VFiX")]
        private static void CCClearCache(ConCommandArgs args)
        {
            int filesRemoved = ClearCache();
            args.Log($"Deleted {filesRemoved} cache file(s)");
        }
    }
}
