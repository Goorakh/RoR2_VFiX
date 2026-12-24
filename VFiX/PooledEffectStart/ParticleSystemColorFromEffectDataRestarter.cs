using RoR2;
using UnityEngine;

namespace VFiX.PooledEffectStart
{
    public sealed class ParticleSystemColorFromEffectDataRestarter : MonoBehaviour, IEffectRestarter
    {
        ParticleSystemColorFromEffectData _particleSystemColorFromEffectData;

        void Awake()
        {
            _particleSystemColorFromEffectData = GetComponent<ParticleSystemColorFromEffectData>();
        }

        void IEffectRestarter.Restart()
        {
            if (_particleSystemColorFromEffectData)
            {
                foreach (ParticleSystem particleSystem in _particleSystemColorFromEffectData.particleSystems)
                {
                    particleSystem.Stop();
                    particleSystem.Clear();
                }

                // Don't call Start here, it subscribes to OnEffectComponentReset every time it runs.
                // That subscription already re-applies the color and restarts the particles when the effect is reset.
            }
        }
    }
}
