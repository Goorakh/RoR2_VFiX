using RoR2.Orbs;
using UnityEngine;

namespace VFiX.PooledEffectStart
{
    internal sealed class ItemTakenOrbEffectRestarter : MonoBehaviour, IEffectRestarter
    {
        private ItemTakenOrbEffect orbEffect;

        private Color startColor;
        private Color endColor;

        private void Awake()
        {
            orbEffect = GetComponent<ItemTakenOrbEffect>();

            if (orbEffect.trailToColor)
            {
                startColor = orbEffect.trailToColor.startColor;
                endColor = orbEffect.trailToColor.endColor;
            }
        }

        public void Restart()
        {
            if (orbEffect.trailToColor)
            {
                orbEffect.trailToColor.startColor = startColor;
                orbEffect.trailToColor.endColor = endColor;
            }
        }
    }
}
