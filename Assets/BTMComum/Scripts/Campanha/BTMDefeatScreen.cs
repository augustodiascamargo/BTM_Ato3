using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tela de derrota dos três atos, na moldura do inventário do Ato 1 (antes cada ato tinha um cartão
/// escuro diferente e o Ato 2 dizia "Reinicie a cena", sem botão). O objeto se chama "TelaGameOver"
/// porque os validadores procuram esse nome.
/// </summary>
public static class BTMDefeatScreen
{
    public const string ObjectName = "TelaGameOver";

    /// <summary>
    /// Mostra a derrota e para o jogo. <paramref name="retry"/> nulo recarrega a cena atual.
    /// Com <paramref name="automaticRetry"/> não há botões: a própria fase recomeça sozinha (furtividade do Ato 1).
    /// </summary>
    public static Canvas Show(string title, string reason, Action retry = null, bool automaticRetry = false, string retryLabel = "Tentar novamente",
        string extraLabel = null, Action extra = null)
    {
        var existing = GameObject.Find(ObjectName);
        if (existing != null) return existing.GetComponent<Canvas>();

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var canvas = BTMPaperUI.CreateCanvas(ObjectName, 1000);
        BTMPaperUI.Backdrop(canvas.transform, .86f);
        var sheet = BTMPaperUI.Sheet(canvas.transform, "CartaoGameOver");
        var heading = BTMPaperUI.Title(sheet, title);
        heading.color = GamePalette.Warning;
        heading.name = "TituloGameOver";
        BTMPaperUI.Rule(sheet, 155f, .62f);
        var message = BTMPaperUI.Text("MensagemGameOver", sheet, reason, 30f, GamePalette.Ivory, 190f, 190f);
        message.alignment = TMPro.TextAlignmentOptions.Top;
        message.enableAutoSizing = true;
        message.fontSizeMin = 20f;
        message.fontSizeMax = 30f;

        if (automaticRetry)
        {
            var wait = BTMPaperUI.Text("DicaGameOver", sheet, "Recomeçando a fase…", 22f, GamePalette.Muted, 470f, 40f);
            wait.alignment = TMPro.TextAlignmentOptions.Center;
        }
        else
        {
            Action again = retry ?? ReloadScene;
            var first = BTMPaperUI.Button(sheet, retryLabel, 440f, () => { Time.timeScale = 1f; again(); });
            float y = 520f;
            if (extra != null && !string.IsNullOrEmpty(extraLabel))
            {
                BTMPaperUI.Button(sheet, extraLabel, y, () => { Time.timeScale = 1f; extra(); });
                y += 80f;
            }
            BTMPaperUI.Button(sheet, "Menu inicial", y, () => { Time.timeScale = 1f; SceneManager.LoadScene("MenuInicial"); });
            BTMPaperUI.Select(first);
            var hint = BTMPaperUI.Text("DicaGameOver", sheet, "R  ·  TENTAR NOVAMENTE", 19f, GamePalette.Muted, 688f, 44f);
            hint.alignment = TMPro.TextAlignmentOptions.Center;
            canvas.gameObject.AddComponent<RetryKey>().retry = again;
        }
        BTMPaperUI.Rule(sheet, 655f, .45f);

        // Só a derrota fica na tela (HUD, objetivo e avisos somem).
        foreach (Canvas other in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (other != canvas && other.isRootCanvas) other.enabled = false;
        return canvas;
    }

    static void ReloadScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    /// <summary>R também tenta de novo, como as dicas antigas de cada ato.</summary>
    sealed class RetryKey : MonoBehaviour
    {
        public Action retry;
        bool used;

        void Update()
        {
            if (used || !Input.GetKeyDown(KeyCode.R)) return;
            used = true;
            Time.timeScale = 1f;
            retry?.Invoke();
        }
    }
}
