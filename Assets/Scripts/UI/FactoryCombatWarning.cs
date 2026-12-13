using UnityEngine;

/// <summary>Aviso antes do combate na fábrica do Ato 1: o cartão de comandos comum (BTMCombatControls).</summary>
internal static class FactoryCombatWarning
{
    internal static (CanvasGroup, RectTransform) Create(Transform parent)
    {
        var (group, timer) = BTMCombatControls.Create(parent, "Prepare-se para o combate", BTMCombatControls.Act1);
        group.gameObject.name = "Aviso_Combate_Fabrica"; // o validador do Ato 1 procura por este nome
        return (group, timer);
    }
}
