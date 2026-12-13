using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Visual único dos botões do jogo (menu inicial, pausa, derrota, telas de fim): placa de madeira com moldura de
/// cobre e pedras verdes (arte do time, HUD/Caixa_Pequena em 9-slice), texto marfim na fonte de título e, ao passar
/// o mouse ou selecionar pelo teclado, texto dourado, placa mais clara e um leve aumento.
/// Antes o menu tinha só texto solto e a pausa, retângulos dourados lisos.
/// </summary>
public static class BTMButtonSkin
{
    static Sprite plate;

    public static Sprite Plate => plate != null ? plate : plate = Resources.Load<Sprite>("HUD/Caixa_Pequena");

    /// <summary>Veste o botão. <paramref name="background"/> é a imagem do próprio botão (vira a placa).</summary>
    public static void Apply(Button button, Image background, TMP_Text label, float height)
    {
        Sprite sprite = Plate;
        if (sprite != null)
        {
            background.sprite = sprite;
            background.type = Image.Type.Sliced;
            background.fillCenter = true;
            // A borda da arte tem ~140 px: encolhe para ~35% da altura do botão.
            float border = Mathf.Max(1f, sprite.border.x);
            background.pixelsPerUnitMultiplier = border / Mathf.Max(8f, height * 0.36f);
            background.color = Color.white;
        }
        else
            background.color = GamePalette.Alpha(GamePalette.Ink, .95f);
        background.raycastTarget = true;

        if (label != null)
        {
            if (A1ProjectFonts.Title != null) label.font = A1ProjectFonts.Title;
            label.color = GamePalette.Ivory;
            label.fontStyle = FontStyles.Normal;
            label.characterSpacing = 1.5f;
        }

        button.transition = Selectable.Transition.ColorTint;
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = new Color(1f, .9f, .72f);
        colors.pressedColor = new Color(.78f, .66f, .5f);
        colors.disabledColor = new Color(.55f, .55f, .55f, .8f);
        colors.colorMultiplier = 1.15f;
        colors.fadeDuration = .1f;
        button.colors = colors;

        Hover hover = button.GetComponent<Hover>();
        if (hover == null) hover = button.gameObject.AddComponent<Hover>();
        hover.label = label;
    }

    /// <summary>Texto dourado e leve aumento da placa quando o botão está em foco.</summary>
    public sealed class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public TMP_Text label;
        bool hovered, selected;
        Vector3 baseScale = Vector3.one;
        Button button;

        void Awake()
        {
            button = GetComponent<Button>();
            baseScale = transform.localScale;
        }

        void Update()
        {
            bool on = (hovered || selected) && (button == null || button.IsInteractable());
            float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * (on ? 1.035f : 1f), blend);
            if (label != null)
                label.color = Color.Lerp(label.color, on ? GamePalette.Gold : GamePalette.Ivory, blend);
        }

        public void OnPointerEnter(PointerEventData e) => hovered = true;
        public void OnPointerExit(PointerEventData e) => hovered = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;

        void OnDisable()
        {
            hovered = selected = false;
            transform.localScale = baseScale;
            if (label != null) label.color = GamePalette.Ivory;
        }
    }
}
