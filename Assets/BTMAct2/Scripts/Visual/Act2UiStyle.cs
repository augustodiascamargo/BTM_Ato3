using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Jogo completo: deixa a interface do Ato 2 com a cara do Ato 3, sem mexer na lógica do time.
/// - Textos na fonte padrão (LiberationSans) passam para a fonte de texto do Ato 3 (Act3Fonts.Body).
/// - Painéis cinza-escuros de objetivo/aviso viram a caixa de madeira da arte do time (HUD/Caixa_Grande),
///   com margem interna para o texto não encostar na moldura. Telas cheias (pausa, fracasso) ficam escuras.
/// Os scripts do Ato 2 criam a interface aos poucos, então a busca se repete enquanto a cena está aberta.
/// </summary>
public sealed class Act2UiStyle : MonoBehaviour
{
    static readonly string[] Scenes = { "Primeira Parte", "Segunda Parte" };
    static readonly Vector2 Padding = new Vector2(40f, 26f);

    readonly HashSet<Object> done = new HashSet<Object>();
    Sprite box;
    TMP_FontAsset body;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (System.Array.IndexOf(Scenes, scene.name) < 0) return;
        var go = new GameObject("Estilo_Interface_Ato3");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<Act2UiStyle>();
    }

    IEnumerator Start()
    {
        box = Resources.Load<Sprite>("HUD/Caixa_Grande");
        body = Act3Fonts.Body;
        while (true)
        {
            Apply();
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    void Apply()
    {
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            if (!done.Add(text)) continue;
            if (body != null && text.font != null && text.font.name.StartsWith("LiberationSans"))
                text.font = body;
        }
        if (box == null) return;
        foreach (Image image in FindObjectsByType<Image>(FindObjectsInactive.Include))
        {
            if (!done.Add(image) || !IsDarkPanel(image)) continue;
            image.sprite = box;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4.5f;
            image.color = Color.white;
            foreach (TMP_Text text in image.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.transform.parent != image.transform) continue;
                RectTransform r = text.rectTransform;
                if (r.anchorMin != Vector2.zero || r.anchorMax != Vector2.one) continue;
                r.offsetMin = Vector2.Max(r.offsetMin, Padding);
                r.offsetMax = Vector2.Min(r.offsetMax, -Padding);
                if (!text.enableAutoSizing)
                {
                    text.fontSizeMax = text.fontSize;
                    text.fontSizeMin = text.fontSize * 0.6f;
                    text.enableAutoSizing = true;
                }
            }
        }
    }

    /// <summary>Painel de HUD sem arte (cinza-escuro, opaco), do tamanho de uma caixa de aviso — não tela cheia.</summary>
    static bool IsDarkPanel(Image image)
    {
        if (image.sprite != null && image.sprite.name != "UISprite" && image.sprite.name != "Background") return false;
        Color c = image.color;
        if (c.a < 0.6f || c.r > 0.16f || c.g > 0.16f || c.b > 0.16f) return false;
        RectTransform r = image.rectTransform;
        if (r.anchorMin != r.anchorMax) return false; // esticado (tela cheia ou faixa)
        Vector2 size = r.sizeDelta;
        return size.x >= 150f && size.x <= 1000f && size.y >= 40f && size.y <= 420f &&
               image.GetComponentInChildren<TMP_Text>(true) != null;
    }
}
