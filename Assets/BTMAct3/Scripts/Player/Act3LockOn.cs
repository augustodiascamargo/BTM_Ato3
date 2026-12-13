using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Mira travada no combate: o botão do meio do mouse (como nos Atos 1 e 2) trava/destrava no guarda
/// mais perto do centro da tela. O Tab ficou para o objetivo, igual ao Ato 1 (veja Act3Hud).
/// Dá para ligar uma tecla extra no campo "key" (padrão: nenhuma).
/// Com a mira travada, mexer o mouse para um lado troca para o guarda mais perto daquele lado
/// (a roda do mouse também troca). Com a mira travada, Elisa/Ethan fica de frente para o guarda
/// (os socos vão nele) e a câmera mantém os dois no quadro.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public sealed class Act3LockOn : MonoBehaviour
{
    [Tooltip("Tecla extra para travar a mira (além do botão do meio). Não use Tab: é o atalho do objetivo.")]
    [SerializeField] KeyCode key = KeyCode.None;
    [SerializeField] float range = 18f;
    [SerializeField] float breakRange = 22f;
    [SerializeField] float cameraPitch = 14f;
    [SerializeField] float turnSpeed = 14f;
    [Header("Trocar de alvo com o mouse")]
    [Tooltip("Quanto o mouse precisa andar para o lado (soma do eixo Mouse X) para trocar de alvo.")]
    [SerializeField] float flickAmount = 5f;
    [Tooltip("Tempo mínimo entre duas trocas (s).")]
    [SerializeField] float switchCooldown = 0.35f;

    public FactoryGuardAI Target { get; private set; }

    CameraController cameraController;
    TextMeshPro marker;
    float cameraYaw;
    float flick, lastSwitch;

    void Start()
    {
        cameraController = FindAnyObjectByType<CameraController>();
        BuildMarker();
    }

    void Update()
    {
        if (Act3Cards.IsPlaying)
            return;

        // Botão do meio (igual ao Ato 1). A cena da metalurgia trazia "key = Q", que é a esquiva:
        // cada esquiva travava/destravava a mira e ela parecia não funcionar. Q e Tab são ignorados aqui.
        bool extraKey = key != KeyCode.None && key != KeyCode.Tab && key != KeyCode.Q;
        bool pressed = Input.GetMouseButtonDown(2) || (extraKey && Input.GetKeyDown(key));
        if (pressed)
        {
            if (Target == null)
            {
                FactoryGuardAI best = FindBest(null);
                if (best != null) Lock(best);
                else Act3Hud.Flash("Nenhum guarda por perto para travar a mira", 1.5f);
            }
            else Unlock();
        }
        else if (Target != null && Mathf.Abs(Input.mouseScrollDelta.y) > 0.1f)
        {
            FactoryGuardAI next = FindBest(Target);
            if (next != null) Lock(next);
        }
        else if (Target != null)
        {
            // Mouse para o lado: soma o movimento (que vai se perdendo aos poucos) e, passando do limite,
            // trava no guarda mais perto daquele lado.
            flick = Mathf.MoveTowards(flick, 0f, flickAmount * 2f * Time.unscaledDeltaTime) + Input.GetAxis("Mouse X");
            if (Mathf.Abs(flick) >= flickAmount && Time.unscaledTime - lastSwitch >= switchCooldown)
            {
                FactoryGuardAI next = FindSide(flick > 0f ? 1f : -1f);
                if (next != null)
                {
                    Lock(next);
                    lastSwitch = Time.unscaledTime;
                }
                flick = 0f;
            }
        }

        if (Target != null && (!Target.isActiveAndEnabled || Target.IsDead || FlatDistance(Target.transform) > breakRange))
        {
            FactoryGuardAI next = FindBest(null);
            if (next != null) Lock(next);
            else Unlock();
        }
    }

    void LateUpdate()
    {
        if (Target == null || Act3Cards.IsPlaying)
        {
            marker.text = "";
            return;
        }

        Vector3 toTarget = Target.transform.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude > 0.01f)
        {
            Quaternion face = Quaternion.LookRotation(toTarget);
            transform.rotation = Quaternion.Slerp(transform.rotation, face, turnSpeed * Time.deltaTime);
            cameraYaw = Mathf.LerpAngle(cameraYaw, face.eulerAngles.y, 6f * Time.deltaTime);
        }

        if (cameraController != null)
        {
            Quaternion rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
            Vector3 pivot = transform.position + Vector3.up * cameraController.heightOffset;
            cameraController.transform.SetPositionAndRotation(pivot - rotation * Vector3.forward * cameraController.distance, rotation);
        }

        SkinnedMeshRenderer body = Target.GetComponentInChildren<SkinnedMeshRenderer>();
        float top = body != null ? body.bounds.max.y : Target.transform.position.y + 2f;
        marker.transform.position = new Vector3(Target.transform.position.x, top + 0.75f, Target.transform.position.z);
        if (Camera.main != null)
            marker.transform.rotation = Camera.main.transform.rotation;
        marker.text = "<b>V</b>";
    }

    void Lock(FactoryGuardAI target)
    {
        if (target == null)
            return;
        if (Target == null && cameraController != null)
        {
            cameraYaw = cameraController.transform.eulerAngles.y;
            cameraController.enabled = false;
        }
        Target = target;
        flick = 0f;
        if (cameraController == null) cameraController = FindAnyObjectByType<CameraController>();
    }

    void Unlock()
    {
        Target = null;
        marker.text = "";
        if (cameraController != null && !cameraController.enabled)
        {
            cameraController.SyncOrbitToCurrentTransform();
            cameraController.enabled = true;
        }
    }

    void OnDisable()
    {
        if (Target != null) Unlock();
    }

    /// <summary>Guarda vivo mais perto do centro da tela; com "after", o próximo depois dele.</summary>
    FactoryGuardAI FindBest(FactoryGuardAI after)
    {
        Transform view = Camera.main != null ? Camera.main.transform : transform;
        var candidates = new List<(FactoryGuardAI guard, float angle)>();
        foreach (FactoryGuardAI guard in FactoryGuardAI.All)
        {
            if (guard == null || guard.IsDead || FlatDistance(guard.transform) > range)
                continue;
            Vector3 direction = guard.transform.position - view.position;
            direction.y = 0f;
            Vector3 forward = view.forward;
            forward.y = 0f;
            candidates.Add((guard, Vector3.SignedAngle(forward, direction, Vector3.up)));
        }
        if (candidates.Count == 0)
            return null;

        if (after == null)
        {
            candidates.Sort((a, b) => Mathf.Abs(a.angle).CompareTo(Mathf.Abs(b.angle)));
            return candidates[0].guard;
        }

        candidates.Sort((a, b) => a.angle.CompareTo(b.angle));
        int index = candidates.FindIndex(c => c.guard == after);
        int step = Input.mouseScrollDelta.y > 0f ? 1 : -1;
        return candidates[((index < 0 ? 0 : index + step) % candidates.Count + candidates.Count) % candidates.Count].guard;
    }

    /// <summary>Guarda vivo mais perto do alvo atual para o lado pedido (+1 direita, -1 esquerda), visto do jogador.</summary>
    FactoryGuardAI FindSide(float side)
    {
        Vector3 toTarget = Target.transform.position - transform.position;
        toTarget.y = 0f;
        FactoryGuardAI best = null;
        float bestScore = float.MaxValue;
        foreach (FactoryGuardAI guard in FactoryGuardAI.All)
        {
            if (guard == null || guard == Target || guard.IsDead || FlatDistance(guard.transform) > range)
                continue;
            Vector3 toGuard = guard.transform.position - transform.position;
            toGuard.y = 0f;
            float angle = Vector3.SignedAngle(toTarget, toGuard, Vector3.up);
            if (angle * side <= 2f)
                continue;
            // O mais perto em ângulo daquele lado; a distância desempata.
            float score = Mathf.Abs(angle) + FlatDistance(guard.transform) * 2f;
            if (score < bestScore) { bestScore = score; best = guard; }
        }
        return best;
    }

    float FlatDistance(Transform other)
    {
        Vector3 d = other.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    void BuildMarker()
    {
        GameObject go = new GameObject("Marcador_Mira");
        marker = go.AddComponent<TextMeshPro>();
        marker.font = TMP_Settings.defaultFontAsset;
        marker.fontSize = 5f;
        marker.alignment = TextAlignmentOptions.Center;
        marker.color = new Color(1f, 0.35f, 0.25f);
        marker.text = "";
    }
}
