using RoR2;
using UnityEngine;

namespace VFiX.PooledEffectStart
{
    public sealed class TemporaryVisualEffectRestarter : MonoBehaviour, IEffectRestarter
    {
        private TemporaryVisualEffect _temporaryVisualEffect;

        private void Awake()
        {
            _temporaryVisualEffect = GetComponent<TemporaryVisualEffect>();
        }

        public void Restart()
        {
            _temporaryVisualEffect.RebuildVisualComponents();
        }
    }
}
