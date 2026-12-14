using UnityEngine;

internal static class FactoryCombatWarning
{
    internal static (CanvasGroup, RectTransform) Create(Transform parent)
    {
        var (group, timer) = BTMCombatControls.Create(parent, "Prepare-se para o combate", BTMCombatControls.Act1);
        group.gameObject.name = "Aviso_Combate_Fabrica";
        return (group, timer);
    }
}
