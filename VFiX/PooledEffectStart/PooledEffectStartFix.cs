using BepInEx.Bootstrap;
using HG;
using HG.Coroutines;
using RoR2;
using RoR2.ContentManagement;
using RoR2.DispatachableEffects;
using RoR2.Orbs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using VFiX.Cache;

namespace VFiX.PooledEffectStart
{
    internal static class PooledEffectStartFix
    {
        private static bool GetEffectIndicesToCheck(int cacheKey, List<EffectIndex> dest)
        {
            if (FileCacheManager.EffectRestarterIndices.TryRead(cacheKey, out EffectIndex[] cachedEffectIndices))
            {
                ListUtils.AddRange(dest, cachedEffectIndices);
                return true;
            }
            else
            {
                for (EffectIndex effectIndex = 0; (int)effectIndex < EffectCatalog.effectCount; effectIndex++)
                {
                    EffectDef effectDef = EffectCatalog.GetEffectDef(effectIndex);
                    if (effectDef == null)
                    {
                        continue;
                    }

                    AssetOrDirectReference<GameObject> effectPrefabAssetOrDirectRef = effectDef._prefabAssetOrDirectReference;
                    bool hasEffectPrefab =
                        effectPrefabAssetOrDirectRef != null &&
                        (effectPrefabAssetOrDirectRef.directRef || (effectPrefabAssetOrDirectRef.address != null && effectPrefabAssetOrDirectRef.address.RuntimeKeyIsValid()));
                    if (!hasEffectPrefab)
                    {
                        continue;
                    }

                    if (!effectDef.shouldPool)
                    {
                        Log.Debug($"Skipping unpooled effect {effectDef.prefabName}");
                        continue;
                    }

                    dest.Add(effectIndex);
                }

                return false;
            }
        }

        [SystemInitializer(typeof(EffectCatalog))]
        private static void Init()
        {
            int effectsCacheKey;
            {
                HashCode hash = new HashCode();

                for (EffectIndex effectIndex = 0; (int)effectIndex < EffectCatalog.effectCount; effectIndex++)
                {
                    hash.Add(EffectCatalog.GetEffectDef(effectIndex).prefabName);
                }

                // Loaded mods may change the effect prefabs, include them in the key
                foreach (string pluginGuid in Chainloader.PluginInfos.Keys)
                {
                    hash.Add(pluginGuid);
                }

                effectsCacheKey = hash.ToHashCode();
            }

            List<EffectIndex> effectIndicesToCheck = new List<EffectIndex>(EffectCatalog.effectCount);

            bool isCached = GetEffectIndicesToCheck(effectsCacheKey, effectIndicesToCheck);

            List<EffectDef> modifiedEffectDefs = new List<EffectDef>(effectIndicesToCheck.Count);

            ParallelCoroutine effectPrefabsLoadCoroutine = new ParallelCoroutine();
            foreach (EffectIndex effectIndex in effectIndicesToCheck)
            {
                EffectDef effectDef = EffectCatalog.GetEffectDef(effectIndex);

                AssetOrDirectReference<GameObject> effectPrefabReference = effectDef._prefabAssetOrDirectReference;
                if (effectPrefabReference.directRef)
                {
                    handleEffectPrefab(effectPrefabReference.directRef);
                }
                else if (effectPrefabReference.address != null && effectPrefabReference.address.RuntimeKeyIsValid())
                {
                    effectPrefabsLoadCoroutine.Add(handleEffectPrefabAsync(effectPrefabReference.address));

                    IEnumerator handleEffectPrefabAsync(AssetReferenceT<GameObject> effectPrefabReference)
                    {
                        AsyncOperationHandle<GameObject> effectPrefabLoad = AssetAsyncReferenceManager<GameObject>.LoadAsset(effectPrefabReference, AsyncReferenceHandleUnloadType.AtWill);
                        yield return effectPrefabLoad;

                        bool modifiedPrefab = false;
                        if (effectPrefabLoad.IsValid() && effectPrefabLoad.Status == AsyncOperationStatus.Succeeded)
                        {
                            modifiedPrefab = handleEffectPrefab(effectPrefabLoad.Result);
                        }

                        if (!modifiedPrefab)
                        {
                            AssetAsyncReferenceManager<GameObject>.UnloadAsset(effectPrefabReference);
                        }
                    }
                }

                bool handleEffectPrefab(GameObject effectPrefab)
                {
                    logUnhandledStartComponents(effectPrefab);

                    int tryAddRestarters<TComponent, TRestarter>()
                        where TComponent : Component
                        where TRestarter : Component, IEffectRestarter
                    {
                        int addedRestarterComponents = 0;
                        foreach (TComponent component in effectPrefab.GetComponentsInChildren<TComponent>(true))
                        {
                            TRestarter restarter = component.gameObject.EnsureComponent<TRestarter>();
                            addedRestarterComponents++;
                        }

                        return addedRestarterComponents;
                    }

                    int addedRestarterComponents = 0;
                    addedRestarterComponents += tryAddRestarters<LightScaleFromParent, LightScaleFromParentRestarter>();
                    addedRestarterComponents += tryAddRestarters<ImpactEffect, ImpactEffectRestarter>();
                    addedRestarterComponents += tryAddRestarters<ParticleSystemColorFromEffectData, ParticleSystemColorFromEffectDataRestarter>();
                    addedRestarterComponents += tryAddRestarters<CoinBehavior, CoinBehaviorRestarter>();
                    addedRestarterComponents += tryAddRestarters<VelocityRandomOnStart, VelocityRandomOnStartRestarter>();
                    addedRestarterComponents += tryAddRestarters<ParticleSystemRandomColor, ParticleSystemRandomColorRestarter>();
                    addedRestarterComponents += tryAddRestarters<ApplyTorqueOnStart, ApplyTorqueOnStartRestarter>();
                    addedRestarterComponents += tryAddRestarters<ApplyForceOnStart, ApplyForceOnStartRestarter>();
                    addedRestarterComponents += tryAddRestarters<ExplodeRigidbodiesOnStart, ExplodeRigidbodiesOnStartRestarter>();
                    addedRestarterComponents += tryAddRestarters<SetRandomRotation, SetRandomRotationRestarter>();
                    addedRestarterComponents += tryAddRestarters<EffectPassArgsToLocalToken, EffectPassArgsToLocalTokenRestarter>();
                    addedRestarterComponents += tryAddRestarters<ItemTakenOrbEffect, ItemTakenOrbEffectRestarter>();
                    addedRestarterComponents += tryAddRestarters<PickupTakenOrbEffect, PickupTakenOrbEffectRestarter>();
                    addedRestarterComponents += tryAddRestarters<TemporaryVisualEffect, TemporaryVisualEffectRestarter>();

                    if (addedRestarterComponents > 0)
                    {
                        effectPrefab.EnsureComponent<EffectRestarterController>();
                        Log.Debug($"Added {addedRestarterComponents} effect restarter controller(s) to {effectPrefab.name}");

                        modifiedEffectDefs.Add(effectDef);
                    }

                    return addedRestarterComponents > 0;
                }
            }

            IEnumerator runEffectPrefabsLoad(ParallelCoroutine effectPrefabsLoadCoroutine)
            {
                while (effectPrefabsLoadCoroutine.MoveNext())
                {
                    yield return effectPrefabsLoadCoroutine.Current;
                }

                Log.Debug($"Added restarter components to {modifiedEffectDefs.Count} effect prefab(s). cache={isCached}");

                if (!isCached)
                {
                    int modifiedEffectCount = modifiedEffectDefs.Count;

                    EffectIndex[] modifiedEffectIndices = new EffectIndex[modifiedEffectCount];
                    for (int i = 0; i < modifiedEffectCount; i++)
                    {
                        modifiedEffectIndices[i] = modifiedEffectDefs[i].index;
                    }

                    FileCacheManager.EffectRestarterIndices.Write(modifiedEffectIndices, effectsCacheKey);
                }
            }

            RoR2Application.instance.StartCoroutine(runEffectPrefabsLoad(effectPrefabsLoadCoroutine));
        }

        [Conditional("DEBUG")]
        private static void logUnhandledStartComponents(GameObject effectPrefab)
        {
            MonoBehaviour[] components = effectPrefab.GetComponentsInChildren<MonoBehaviour>();
            foreach (MonoBehaviour component in components)
            {
                Type type = component.GetType();

                if (type == typeof(EffectComponent) ||
                    type == typeof(DestroyOnTimer) ||
                    type == typeof(DestroyOnParticleEnd) ||
                    type == typeof(AnimateShaderAlpha) ||
                    type == typeof(LightScaleFromParent) ||
                    type == typeof(RTPCController) ||
                    type == typeof(TeamFilter) ||
                    type == typeof(ScaleParticleSystemDuration) ||
                    type == typeof(RotateObject) ||
                    type == typeof(AlignToNormal) ||
                    type == typeof(OmniEffect) ||
                    type == typeof(ImpactEffect) ||
                    type == typeof(ParticleSystemColorFromEffectData) ||
                    type == typeof(LaserPointer) ||
                    type == typeof(CoinBehavior) ||
                    type == typeof(VelocityRandomOnStart) ||
                    type == typeof(ParticleSystemRandomColor) ||
                    type == typeof(RigidbodyStickOnImpact) ||
                    type == typeof(ApplyTorqueOnStart) ||
                    type == typeof(ApplyForceOnStart) ||
                    type == typeof(ExplodeRigidbodiesOnStart) ||
                    type == typeof(MaintainRotation) ||
                    type == typeof(RotateItem) ||
                    type == typeof(SetRandomRotation) ||
                    type == typeof(Tracer) ||
                    type == typeof(BeamPointsFromTransforms) ||
                    type == typeof(LineBetweenTransforms) ||
                    type == typeof(MultiPointBezierCurveLine) ||
                    type == typeof(AddOverlayToReferencedObject) ||
                    type == typeof(TemporaryOverlay) ||
                    type == typeof(RendererColorFromEffectData) ||
                    type == typeof(EffectRetimer) ||
                    type == typeof(EffectPassArgsToLocalToken) ||
                    type == typeof(RotateIfMoving) ||
                    type == typeof(PickRandomObjectOnAwake) ||
                    type == typeof(PlatformToggle) ||
                    type == typeof(NetworkParent) ||
                    type == typeof(RunPresenceRendererToggle) ||
                    type == typeof(TemporaryVisualEffect) ||
                    type == typeof(ItemTakenOrbEffect) ||
                    type == typeof(PickupTakenOrbEffect) ||
                    type == typeof(ScaleParticleDurationFromEffectData))
                {
                    continue;
                }

                const BindingFlags METHOD_FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                bool hasInit = type.GetMethod("Awake", METHOD_FLAGS) != null || type.GetMethod("Start", METHOD_FLAGS) != null;
                bool hasEnable = type.GetMethod("OnEnable", METHOD_FLAGS) != null;

                if (hasInit && !hasEnable)
                {
                    string log = $"Init-only component {type.FullName} on {effectPrefab.name}";

                    if (component.transform != effectPrefab.transform)
                    {
                        log += $", at {Util.BuildPrefabTransformPath(effectPrefab.transform, component.transform, false, true)}";
                    }

                    Log.Info(log);
                }
            }
        }
    }
}
