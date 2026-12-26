using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>Which layers touch. Set in code so the game never depends on somebody's project settings.</summary>
    static class LayerRules
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            const int IgnoreRaycast = 2;
            for (int i = 0; i < 32; i++) { UnityEngine.Physics.IgnoreLayerCollision(Layers.Body, i, i != Layers.Loose); UnityEngine.Physics.IgnoreLayerCollision(IgnoreRaycast, i, true); }
        }
    }
}
