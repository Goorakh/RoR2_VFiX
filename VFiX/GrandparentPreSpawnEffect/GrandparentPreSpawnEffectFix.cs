using RoR2;
using RoR2.ContentManagement;
using RoR2BepInExPack.GameAssetPathsBetter;
using UnityEngine;

namespace VFiX.GrandparentPreSpawnEffect
{
    internal static class GrandparentPreSpawnEffectFix
    {
        public static void Init()
        {
            AssetAsyncReferenceManager<GameObject>.LoadAsset(RoR2_Base_Grandparent.GrandparentPreSpawnEffect_prefab).CallOnSuccess(grandparentPreSpawnEffect =>
            {
                if (grandparentPreSpawnEffect.TryGetComponent(out VFXAttributes vfxAttributes))
                {
                    vfxAttributes.DoNotPool = true;
                }
            });

            EffectCatalog.availability.CallWhenAvailable(static () =>
            {
                EffectIndex effectIndex = EffectCatalog.FindEffectIndex("GrandparentPreSpawnEffect");
                if (effectIndex != EffectIndex.Invalid)
                {
                    EffectDef effectDef = EffectCatalog.GetEffectDef(effectIndex);
                    effectDef.shouldPool = false;
                }
                else
                {
                    Log.Warning("Failed to find EffectIndex for GrandparentPreSpawnEffect");
                }
            });
        }
    }
}
