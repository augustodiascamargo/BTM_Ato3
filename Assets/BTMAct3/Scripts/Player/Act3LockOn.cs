using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Mira travada no combate: Tab trava/destrava no guarda mais perto do centro da tela,
/// a roda do mouse troca de alvo. Com a mira travada, Elisa/Ethan fica de frente para o guarda
/// (os socos vão nele) e a câmera mantém os dois no quadro.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public sealed class Act3LockOn : MonoBehaviour
{
    [SerializeField] KeyCode key = KeyCode.Tab;
    [SerializeField] float range = 12f;
    [SerializeField] float breakRange = 16f;
    [SerializeField] float cameraPitch = 14f;
    [SerializeField] float turnSpeed = 14f;

    public FactoryGuardAI Target { get; private set; }

    CameraController cameraController;
    TextMeshPro marker;
    float cameraYaw;

    void Start()
    {
        cameraController = FindAnyObjectByType<CameraController>();
        BuildMarker();
    }

    void Update()
    {
        if (Act3Cards.IsPlaying)
            return;

        if (Input.GetKeyDown(key))
        {
            if (Target == null) Lock(FindBest(null));
            else Unlock();
        }
        else if (Target != null && Mathf.Abs(Input.mouseScrollDelta.y) > 0.1f)
        {
            FactoryGuardAI next = FindBest(Target);
            if (next != null) Lock(next);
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
