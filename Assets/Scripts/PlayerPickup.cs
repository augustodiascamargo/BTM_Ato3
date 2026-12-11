using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerPickup : MonoBehaviour
{
    /// <summary>True enquanto há um objeto na mão (usado pela defesa do Ato 3).</summary>
    public bool IsHolding => heldBody != null;
    /// <summary>Mesmo que IsHolding (nome usado pelo Ato 2).</summary>
    public bool IsHoldingObject => heldBody != null;

    [Header("Referências")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform holdPosition;
    [SerializeField] private Transform playerRoot;

    [Header("Configuração de pegar")]
    [SerializeField] private float pickupDistance = 1.5f;
    [SerializeField] private float throwSpawnOffset = 1.2f;
    [SerializeField] private LayerMask pickupLayers = ~0;

    [Header("Arremesso")]
    [SerializeField] private float minThrowForce = 5f;
    [SerializeField] private float maxThrowForce = 20f;
    [SerializeField] private float chargeDuration = 1.2f;
    [SerializeField, Range(0f, 0.5f)] private float upwardArc = 0.14f;
    [SerializeField] private float throwSpin = 2.5f;

    [Header("Animação")]
    [SerializeField] private float pickupAnimationDuration = 0.34f;
    [Tooltip("Folga entre o topo da cabeça e o objeto, em fração da altura do personagem.")]
    [SerializeField] private float carryGapRatio = 0.01f;
    [Tooltip("Quanto o objeto fica à frente da cabeça, em fração da altura do personagem.")]
    [SerializeField] private float carryForwardRatio = 0.05f;
    [SerializeField] private float armPoseBlendSpeed = 7f;

    [Header("Terceira Pessoa")]
    [SerializeField] private bool rotatePlayerWhileHolding = true;
    [SerializeField] private float playerTurnSpeed = 720f;

    [Header("Tag do objeto")]
    [SerializeField] private string throwableTag = "Throwable";

    [Tooltip("Mostra o aviso \"[ E ] PEGAR OBJETO\" no centro da tela. O Ato 3 desliga e usa o próprio selo.")]
    public bool showCenterPrompt = true;
    /// <summary>Objeto que seria pego ao apertar E agora (null se não houver ou se já está segurando algo).</summary>
    public Rigidbody PickupTarget => heldBody == null ? targetBody : null;

    private Rigidbody heldBody;
    private Rigidbody targetBody;
    private float chargeTimer;
    private bool isCharging;
    private Collider[] heldColliders;
    private Collider[] playerColliders;

    private Vector3 pickupStartLocalPosition;
    private Quaternion pickupStartLocalRotation;
    private float pickupAnimationTimer;
    private float displayedCharge;
    private float armPoseWeight;
    private Animator playerAnimator;
    private Transform playerHead;
    private Transform playerNeck;
    private Transform playerFoot;
    private int handPoseHash;
    private bool hasHandPose;
    private CharacterController playerCapsule;

    private GameObject hudRoot;
    private CanvasGroup chargePanelGroup;
    private CanvasGroup pickupPromptGroup;
    private RectTransform chargePanelRect;
    private RectTransform chargeTrackRect;
    private RectTransform chargeTipGlowRect;
    private RectTransform chargeTipRect;
    private Image chargeFill;
    private Image chargeTipGlow;
    private Image chargeTip;
    private TMP_Text chargeTitle;
    private TMP_Text chargePercentText;
    private TMP_Text chargeStatusText;

    private void Awake()
    {
        RefreshAnimatorReferences();
        BuildHud();
    }

    public void RefreshAnimatorReferences()
    {
        Transform root = playerRoot != null ? playerRoot : transform;
        playerAnimator = root.GetComponent<Animator>();
        if (playerAnimator != null && !playerAnimator.isActiveAndEnabled)
            playerAnimator = null;

        if (playerAnimator == null)
        {
            foreach (Animator candidate in root.GetComponentsInChildren<Animator>(false))
            {
                if (candidate.isHuman)
                {
                    playerAnimator = candidate;
                    break;
                }
            }
        }

        if (playerAnimator != null && playerAnimator.isHuman)
        {
            playerHead = playerAnimator.GetBoneTransform(HumanBodyBones.Head);
            playerNeck = playerAnimator.GetBoneTransform(HumanBodyBones.Neck);
            playerFoot = playerAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
        }

        if (playerAnimator != null)
        {
            handPoseHash = Animator.StringToHash("HandPose");
            if (playerAnimator.runtimeAnimatorController != null)
                foreach (AnimatorControllerParameter parameter in playerAnimator.parameters)
                    if (parameter.nameHash == handPoseHash && parameter.type == AnimatorControllerParameterType.Int)
                        hasHandPose = true;
        }
        if (playerAnimator == null || !playerAnimator.isHuman)
        {
            playerHead = null;
            playerNeck = null;
            playerFoot = null;
        }
        playerCapsule = playerRoot != null ? playerRoot.GetComponent<CharacterController>() : GetComponent<CharacterController>();
    }

    private void Start()
    {
        if (playerRoot == null) playerRoot = transform;
        if (playerAnimator == null || playerHead == null)
            RefreshAnimatorReferences();
        if (playerCamera == null) playerCamera = Camera.main;
        if (holdPosition == null)
        {
            holdPosition = new GameObject("Apoio_Objeto_Arremessavel").transform;
            holdPosition.SetParent(playerRoot, false);
            holdPosition.localPosition = new Vector3(0, 1.8f, 0.65f);
        }
    }

    /// <summary>Altura do personagem (pé até a cabeça), para as medidas acompanharem a escala.</summary>
    private float BodyHeight()
    {
        if (playerHead != null && playerFoot != null)
            return Mathf.Max(0.3f, playerHead.position.y - playerFoot.position.y);
        return 1.6f;
    }

    /// <summary>Metade do tamanho do objeto na mão (mundo), para encaixar mãos e altura.</summary>
    private Vector3 HeldExtents()
    {
        if (heldBody == null)
            return Vector3.one * 0.15f;
        Renderer r = heldBody.GetComponentInChildren<Renderer>();
        if (r != null)
            return r.bounds.extents;
        Collider c = heldBody.GetComponentInChildren<Collider>();
        return c != null ? c.bounds.extents : Vector3.one * 0.15f;
    }

    private void OnDestroy()
    {
        if (hudRoot != null)
            Destroy(hudRoot);
    }

    private void Update()
    {
        armPoseWeight = Mathf.MoveTowards(
            armPoseWeight,
            heldBody != null ? 1f : 0f,
            armPoseBlendSpeed * Time.deltaTime);

        // Dedos agarrando o objeto (camada "Maos" do Ato 3). Quem cuida do punho é o Act3Combat.
        if (hasHandPose && heldBody != null)
            playerAnimator.SetInteger(handPoseHash, 2);

        if (IsModalOpen())
            return;

        if (heldBody == null)
            targetBody = FindPickupTarget();
        else
            targetBody = null;

        if (Input.GetKeyDown(KeyCode.E) && heldBody == null && targetBody != null && !MuseumExhibitUI.IsOpen)
            PickUp(targetBody);

        if (heldBody != null)
        {
            AnimateHeldObject();

            if (rotatePlayerWhileHolding)
                RotatePlayerTowardCamera();

            if (Input.GetMouseButtonDown(1))
                StartCharging();

            if (isCharging)
                chargeTimer = Mathf.Min(chargeTimer + Time.deltaTime, chargeDuration);

            if (Input.GetMouseButtonUp(1) && isCharging)
            {
                isCharging = false;

                if (chargeTimer < 0.1f)
                    DropHeldObject();
                else
                    PerformThrow();
            }
        }

        UpdateHud();
    }

    private void LateUpdate()
    {
        if (holdPosition == null || playerHead == null || playerRoot == null)
            return;

        // Usa a cabeça real do modelo como referência, inclusive durante o agachamento.
        // Tudo proporcional à altura do personagem: antes eram metros fixos e, na Elisa (escala 0,6),
        // o objeto flutuava meio corpo acima da cabeça.
        float h = BodyHeight();
        float headTop = playerNeck != null
            ? Mathf.Max(0.05f, (playerHead.position.y - playerNeck.position.y) * 1.6f)
            : h * 0.1f;
        float halfHeight = heldBody != null ? HeldExtents().y : 0f;
        holdPosition.position = playerHead.position
            + playerRoot.up * (headTop + carryGapRatio * h + halfHeight)
            + playerRoot.forward * (carryForwardRatio * h);

        // O objeto já está no lugar deste quadro: agora os braços vão até ele.
        PoseArmsOnHeldObject();
    }

    private Rigidbody FindPickupTarget()
    {
        if (holdPosition == null)
            return null;

        Vector3 searchPosition = playerRoot != null ? playerRoot.position : transform.position;
        Collider[] colliders = Physics.OverlapSphere(
            searchPosition,
            pickupDistance,
            pickupLayers,
            QueryTriggerInteraction.Ignore);

        Rigidbody closestBody = null;
        float closestDistance = float.MaxValue;

        foreach (Collider col in colliders)
        {
            if (IsPartOfPlayer(col))
                continue;

            Rigidbody body = col.attachedRigidbody;
            if (body == null || !body.CompareTag(throwableTag))
                continue;

            float distance = Vector3.Distance(searchPosition, col.ClosestPoint(searchPosition));
            if (distance <= pickupDistance && distance < closestDistance)
            {
                closestDistance = distance;
                closestBody = body;
            }
        }

        return closestBody;
    }

    private void PickUp(Rigidbody body)
    {
        if (body == null || holdPosition == null)
            return;

        heldBody = body;
        heldBody.linearVelocity = Vector3.zero;
        heldBody.angularVelocity = Vector3.zero;
        heldBody.isKinematic = true;
        heldBody.useGravity = false;

        heldBody.transform.SetParent(holdPosition, true);
        pickupStartLocalPosition = heldBody.transform.localPosition;
        pickupStartLocalRotation = heldBody.transform.localRotation;
        pickupAnimationTimer = 0f;

        heldColliders = heldBody.GetComponentsInChildren<Collider>();
        if (playerRoot != null)
        {
            playerColliders = playerRoot.GetComponentsInChildren<Collider>();
            foreach (Collider objectCollider in heldColliders)
            foreach (Collider playerCollider in playerColliders)
                if (objectCollider != null && playerCollider != null)
                    Physics.IgnoreCollision(objectCollider, playerCollider, true);
        }

        chargeTimer = 0f;
        displayedCharge = 0f;
        isCharging = false;
    }

    private void AnimateHeldObject()
    {
        if (pickupAnimationTimer < pickupAnimationDuration)
        {
            pickupAnimationTimer += Time.deltaTime;
            float t = Mathf.Clamp01(pickupAnimationTimer / pickupAnimationDuration);
            t = 1f - Mathf.Pow(1f - t, 3f);
            heldBody.transform.localPosition = Vector3.Lerp(pickupStartLocalPosition, Vector3.zero, t);
            heldBody.transform.localRotation = Quaternion.Slerp(pickupStartLocalRotation, Quaternion.identity, t);
        }
        else
        {
            heldBody.transform.localPosition = Vector3.zero;
            heldBody.transform.localRotation = Quaternion.identity;
        }
    }

    /// <summary>
    /// Braços erguidos sustentando o objeto pelas quinas de baixo, cotovelos abertos.
    /// (Pelas laterais não dava: os objetos são largos para o braço da Elisa e a mão não alcançava.)
    /// Aplicado direto nos ossos (ArmPose): o IK do Animator não funciona no rig do jogador e os braços
    /// ficavam caídos enquanto o objeto flutuava sobre a cabeça.
    /// </summary>
    private void PoseArmsOnHeldObject()
    {
        if (playerAnimator == null || !playerAnimator.isHuman || playerRoot == null || heldBody == null)
            return;
        float weight = Mathf.Clamp01(armPoseWeight);
        if (weight <= 0.001f)
            return;

        float h = BodyHeight();
        Vector3 extents = HeldExtents();
        Vector3 center = heldBody.transform.position;
        Vector3 right = playerRoot.right;
        Vector3 up = playerRoot.up;
        Vector3 forward = playerRoot.forward;
        // Quinas de baixo, um pouco para dentro da lateral; a mão sobe pela lateral a partir dali.
        float side = Mathf.Max(extents.x, extents.z) * 0.85f;
        Vector3 low = -up * (extents.y * 0.9f);

        ArmPose.Solve(playerAnimator, ArmPose.Side.Left, center - right * side + low,
            -right - up * 0.3f, -forward, weight);
        ArmPose.Solve(playerAnimator, ArmPose.Side.Right, center + right * side + low,
            right - up * 0.3f, -forward, weight);
    }

    private void StartCharging()
    {
        if (heldBody == null)
            return;

        isCharging = true;
        chargeTimer = 0f;
    }

    private void DropHeldObject()
    {
        if (heldBody == null)
            return;

        Vector3 flatDirection = GetFlatAimDirection();
        Rigidbody body = heldBody;
        body.transform.SetParent(null, true);
        body.isKinematic = false;
        body.useGravity = true;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = GetDropPosition(flatDirection);
        Physics.SyncTransforms();
        RestoreCollisions();
        ClearHeldObject();
    }

    private void PerformThrow()
    {
        if (heldBody == null)
            return;

        float chargePercent = Mathf.Clamp01(chargeTimer / Mathf.Max(chargeDuration, 0.01f));
        float easedCharge = Mathf.SmoothStep(0f, 1f, chargePercent);
        float throwForce = Mathf.Lerp(minThrowForce, maxThrowForce, easedCharge);
        Vector3 direction = GetThrowDirection();
        Vector3 flatDirection = GetFlatAimDirection();

        Rigidbody body = heldBody;
        body.transform.SetParent(null, true);
        body.isKinematic = false;
        body.useGravity = true;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        // Sai de onde o objeto está (acima da cabeça), só que à frente da cápsula do jogador,
        // para não nascer dentro dela e levar um tranco ao religar as colisões.
        body.position = body.position + flatDirection * ClearanceFromCapsule();

        // Sincroniza o novo ponto de saída antes de reativar colisões com o jogador.
        Physics.SyncTransforms();
        RestoreCollisions();
        body.AddForce(direction * throwForce, ForceMode.Impulse);
        body.AddTorque(Random.onUnitSphere * throwSpin * Mathf.Lerp(0.5f, 1f, chargePercent), ForceMode.Impulse);

        NoiseEmitter noiseEmitter = body.GetComponent<NoiseEmitter>();
        if (noiseEmitter != null)
            noiseEmitter.NotifyThrown();

        ClearHeldObject();
    }

    private Vector3 GetThrowDirection()
    {
        Vector3 direction = playerCamera != null
            ? playerCamera.transform.forward
            : playerRoot != null ? playerRoot.forward : transform.forward;

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.forward;

        direction.y = Mathf.Clamp(direction.y + upwardArc, -0.12f, 0.72f);
        return direction.normalized;
    }

    private Vector3 GetFlatAimDirection()
    {
        Vector3 direction = playerCamera != null
            ? playerCamera.transform.forward
            : playerRoot != null ? playerRoot.forward : transform.forward;
        direction.y = 0f;
        return direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
    }

    private Vector3 GetDropPosition(Vector3 flatDirection)
    {
        // Larga logo à frente da cápsula, na altura do peito. throwSpawnOffset vira o máximo (metros).
        Vector3 origin = playerRoot != null ? playerRoot.position : transform.position;
        float distance = Mathf.Min(throwSpawnOffset, ClearanceFromCapsule());
        Vector3 position = origin + flatDirection * distance;
        if (playerHead != null)
            position.y = Mathf.Lerp(playerFoot != null ? playerFoot.position.y : origin.y, playerHead.position.y, 0.6f);
        return position;
    }

    /// <summary>Distância do centro do jogador até fora da cápsula, somando o tamanho do objeto.</summary>
    private float ClearanceFromCapsule()
    {
        float radius = 0.3f;
        if (playerCapsule != null)
        {
            Vector3 scale = playerCapsule.transform.lossyScale;
            radius = playerCapsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)) + playerCapsule.skinWidth;
        }
        Vector3 extents = HeldExtents();
        return radius + Mathf.Max(extents.x, extents.z) + 0.05f;
    }

    private void ClearHeldObject()
    {
        heldBody = null;
        heldColliders = null;
        playerColliders = null;
        chargeTimer = 0f;
        isCharging = false;
        pickupAnimationTimer = 0f;
    }

    private void RestoreCollisions()
    {
        if (heldColliders == null || playerColliders == null)
            return;

        foreach (Collider objectCollider in heldColliders)
        foreach (Collider playerCollider in playerColliders)
            if (objectCollider != null && playerCollider != null)
                Physics.IgnoreCollision(objectCollider, playerCollider, false);
    }

    private void RotatePlayerTowardCamera()
    {
        if (playerRoot == null || playerCamera == null)
            return;

        Vector3 cameraForward = playerCamera.transform.forward;
        cameraForward.y = 0f;
        if (cameraForward.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(cameraForward.normalized);
        playerRoot.rotation = Quaternion.RotateTowards(
            playerRoot.rotation,
            targetRotation,
            playerTurnSpeed * Time.deltaTime);
    }

    private void BuildHud()
    {
        hudRoot = new GameObject("ArremessoHUD");
        Canvas canvas = hudRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = hudRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject prompt = CreateRect("DicaParaPegar", hudRoot.transform);
        RectTransform promptRect = prompt.GetComponent<RectTransform>();
        promptRect.anchorMin = promptRect.anchorMax = new Vector2(0.5f, 0.5f);
        promptRect.sizeDelta = new Vector2(400f, 46f);
        promptRect.anchoredPosition = new Vector2(0f, -66f);
        prompt.AddComponent<Image>().color = new Color(0.055f, 0.07f, 0.075f, 0.9f);
        pickupPromptGroup = prompt.AddComponent<CanvasGroup>();
        pickupPromptGroup.alpha = 0f;
        TMP_Text promptText = CreateText("Texto", prompt.transform, 19f, FontStyles.Bold);
        promptText.text = "[ E ]  PEGAR OBJETO";
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.color = new Color(0.91f, 0.76f, 0.5f, 1f);
        SetAnchors(promptText.rectTransform, new Vector2(0f, 0f), Vector2.one,
            new Vector2(16f, 0f), new Vector2(-16f, 0f));

        GameObject panel = CreateRect("MedidorDeCarga", hudRoot.transform);
        chargePanelRect = panel.GetComponent<RectTransform>();
        chargePanelRect.anchorMin = chargePanelRect.anchorMax = new Vector2(0.5f, 0f);
        chargePanelRect.pivot = new Vector2(0.5f, 0f);
        chargePanelRect.sizeDelta = new Vector2(680f, 152f);
        chargePanelRect.anchoredPosition = new Vector2(0f, 76f);
        panel.AddComponent<Image>().color = new Color(0.055f, 0.07f, 0.075f, 0.96f);
        chargePanelGroup = panel.AddComponent<CanvasGroup>();
        chargePanelGroup.alpha = 0f;

        GameObject accent = CreateRect("Destaque", panel.transform);
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(6f, 0f);
        accent.AddComponent<Image>().color = new Color(0.78f, 0.58f, 0.29f, 1f);

        chargeTitle = CreateText("TítuloCarga", panel.transform, 18f, FontStyles.Bold);
        chargeTitle.text = "SEGURE PARA CARREGAR";
        chargeTitle.color = new Color(0.91f, 0.76f, 0.5f, 1f);
        chargeTitle.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchors(chargeTitle.rectTransform, new Vector2(0.07f, 0.68f), new Vector2(0.78f, 0.98f),
            Vector2.zero, Vector2.zero);

        chargePercentText = CreateText("Porcentagem", panel.transform, 22f, FontStyles.Bold);
        chargePercentText.text = "0%";
        chargePercentText.alignment = TextAlignmentOptions.MidlineRight;
        chargePercentText.color = new Color(0.92f, 0.91f, 0.86f, 1f);
        SetAnchors(chargePercentText.rectTransform, new Vector2(0.8f, 0.68f), new Vector2(0.93f, 0.98f),
            Vector2.zero, Vector2.zero);

        GameObject track = CreateRect("Trilho", panel.transform);
        chargeTrackRect = track.GetComponent<RectTransform>();
        chargeTrackRect.anchorMin = new Vector2(0.07f, 0.34f);
        chargeTrackRect.anchorMax = new Vector2(0.93f, 0.60f);
        chargeTrackRect.offsetMin = chargeTrackRect.offsetMax = Vector2.zero;
        track.AddComponent<Image>().color = new Color(0.16f, 0.18f, 0.17f, 1f);

        GameObject fillObject = CreateRect("Preenchimento", track.transform);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        chargeFill = fillObject.AddComponent<Image>();
        chargeFill.type = Image.Type.Filled;
        chargeFill.fillMethod = Image.FillMethod.Horizontal;
        chargeFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        chargeFill.color = new Color(0.72f, 0.39f, 0.16f, 1f);
        chargeFill.fillAmount = 0f;

        for (int i = 1; i < 12; i++)
        {
            GameObject tick = CreateRect("Divisão", track.transform);
            RectTransform tickRect = tick.GetComponent<RectTransform>();
            float x = i / 12f;
            tickRect.anchorMin = tickRect.anchorMax = new Vector2(x, 0.5f);
            tickRect.sizeDelta = new Vector2(3f, 28f);
            tick.AddComponent<Image>().color = new Color(0.045f, 0.055f, 0.055f, 0.72f);
        }

        GameObject glowObject = CreateRect("BrilhoDaCarga", track.transform);
        chargeTipGlowRect = glowObject.GetComponent<RectTransform>();
        chargeTipGlowRect.anchorMin = chargeTipGlowRect.anchorMax = new Vector2(0f, 0.5f);
        chargeTipGlowRect.sizeDelta = new Vector2(24f, 42f);
        chargeTipGlow = glowObject.AddComponent<Image>();
        chargeTipGlow.color = new Color(1f, 0.76f, 0.34f, 0f);
        chargeTipGlow.raycastTarget = false;

        GameObject tipObject = CreateRect("PontaDaCarga", track.transform);
        chargeTipRect = tipObject.GetComponent<RectTransform>();
        chargeTipRect.anchorMin = chargeTipRect.anchorMax = new Vector2(0f, 0.5f);
        chargeTipRect.sizeDelta = new Vector2(4f, 34f);
        chargeTip = tipObject.AddComponent<Image>();
        chargeTip.color = new Color(1f, 0.91f, 0.66f, 0f);
        chargeTip.raycastTarget = false;

        chargeStatusText = CreateText("EstadoDaCarga", panel.transform, 15f, FontStyles.Normal);
        chargeStatusText.text = "Segure para aumentar a força · toque para largar";
        chargeStatusText.alignment = TextAlignmentOptions.MidlineLeft;
        chargeStatusText.color = new Color(0.77f, 0.79f, 0.75f, 1f);
        SetAnchors(chargeStatusText.rectTransform, new Vector2(0.07f, 0.04f), new Vector2(0.93f, 0.25f),
            Vector2.zero, Vector2.zero);
    }

    private void UpdateHud()
    {
        if (hudRoot == null)
            return;

        bool hasTarget = showCenterPrompt && heldBody == null && targetBody != null;
        // Jogo completo: em vez do aviso no centro da tela, o selo do Ato 3 em cima do objeto.
        if (hasTarget)
        {
            Vector3 top = targetBody.position;
            Renderer shape = targetBody.GetComponentInChildren<Renderer>();
            if (shape != null) top = new Vector3(shape.bounds.center.x, shape.bounds.max.y, shape.bounds.center.z);
            Act3InteractMarker.Request(top + Vector3.up * 0.35f, "Pegar");
            hasTarget = false;
        }
        bool isHolding = heldBody != null;
        pickupPromptGroup.alpha = Mathf.MoveTowards(
            pickupPromptGroup.alpha,
            hasTarget ? 1f : 0f,
            Time.unscaledDeltaTime * 5f);
        chargePanelGroup.alpha = Mathf.MoveTowards(
            chargePanelGroup.alpha,
            isHolding ? 1f : 0f,
            Time.unscaledDeltaTime * 5f);

        float targetCharge = isCharging ? Mathf.Clamp01(chargeTimer / Mathf.Max(chargeDuration, 0.01f)) : 0f;
        displayedCharge = Mathf.Lerp(displayedCharge, targetCharge,
            1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
        chargeFill.fillAmount = displayedCharge;
        chargePercentText.text = Mathf.RoundToInt(displayedCharge * 100f) + "%";
        Color fillColor = Color.Lerp(
            new Color(0.72f, 0.39f, 0.16f, 1f),
            new Color(1f, 0.83f, 0.39f, 1f),
            displayedCharge);
        chargeFill.color = fillColor;

        if (chargeTitle != null)
            chargeTitle.text = isCharging ? "CARREGANDO ARREMESSO" : "SEGURE BOTÃO DIREITO";

        if (!isCharging)
            chargeStatusText.text = "Segure para aumentar a força · toque para largar";
        else if (displayedCharge < 0.34f)
            chargeStatusText.text = "CARGA BAIXA · CONTINUE SEGURANDO";
        else if (displayedCharge < 0.7f)
            chargeStatusText.text = "CARGA MÉDIA · CONTINUE SEGURANDO";
        else if (displayedCharge < 0.99f)
            chargeStatusText.text = "CARGA ALTA · QUASE NO MÁXIMO";
        else
            chargeStatusText.text = "CARGA MÁXIMA · SOLTE PARA LANÇAR";

        float tipX = Mathf.Clamp(displayedCharge * chargeTrackRect.rect.width, 3f,
            Mathf.Max(3f, chargeTrackRect.rect.width - 3f));
        chargeTipRect.anchoredPosition = new Vector2(tipX, 0f);
        chargeTipGlowRect.anchoredPosition = new Vector2(tipX, 0f);
        float tipAlpha = isCharging ? 0.75f + Mathf.PingPong(Time.unscaledTime * 1.8f, 0.25f) : 0f;
        chargeTip.color = new Color(1f, 0.93f, 0.73f, isCharging ? 1f : 0f);
        chargeTipGlow.color = new Color(fillColor.r, fillColor.g, fillColor.b, tipAlpha * 0.32f);

        float pulse = isCharging
            ? 1f + Mathf.Sin(Time.unscaledTime * 5f) * (displayedCharge >= 0.99f ? 0.018f : 0.006f)
            : 1f;
        chargePanelRect.localScale = Vector3.one * pulse;
    }

    private bool IsPartOfPlayer(Collider col)
    {
        if (playerRoot == null)
            return col.transform.IsChildOf(transform);

        return col.transform == playerRoot || col.transform.IsChildOf(playerRoot);
    }

    private bool IsModalOpen()
    {
        return PlayerController.IsGameplayBlocked || (JournalUI.Instance != null && JournalUI.Instance.IsReading) || PickupToastUI.IsOpen || Act2Inventory.IsOpen;
    }

    private static GameObject CreateRect(string objectName, Transform parent)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child;
    }

    private static TMP_Text CreateText(string objectName, Transform parent, float fontSize, FontStyles style)
    {
        GameObject child = CreateRect(objectName, parent);
        TextMeshProUGUI text = child.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.raycastTarget = false;
        return text;
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 minOffset, Vector2 maxOffset)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = minOffset;
        rect.offsetMax = maxOffset;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 searchPosition = playerRoot != null ? playerRoot.position : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(searchPosition, pickupDistance);
    }
}
