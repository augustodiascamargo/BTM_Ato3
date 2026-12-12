using System;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Trabalhador que segue o jogador até a saída na etapa de escolta.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public sealed class EscortWorker : MonoBehaviour
{
    [SerializeField] float joinRadius = 3f;
    [SerializeField] float followDistance = 1.6f;
    [SerializeField] float followSpeed = 3.2f;

    public static event Action<EscortWorker> Rescued;
    public bool IsFollowing { get; private set; }
    public bool IsSafe { get; private set; }

    NavMeshAgent agent;
    Transform player;
    TextMeshPro marker;
    Vector3 exitPoint;
    Vector3 exitBeyond;
    float exitRadius;
    bool active;
    Vector3 slotOffset;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = followSpeed;
        if (GetComponent<Act3CharacterFit>() == null)
            gameObject.AddComponent<Act3CharacterFit>();
        slotOffset = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-0.6f, 0.6f));
        BuildMarker();
    }

    void Start()
    {
        // As trabalhadoras ficavam com a saia atravessando os barris perto de onde nascem.
        BTMNpcClearance.PushOutOfProps(transform);
    }

    public void Activate(Vector3 exit, Vector3 beyond, float radius)
    {
        active = true;
        exitPoint = exit;
        exitBeyond = beyond;
        exitRadius = radius;
        marker.text = "!";
    }

    void Update()
    {
        if (!active || IsSafe || !agent.isOnNavMesh)
            return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        if (!IsFollowing)
        {
            if ((player.position - transform.position).sqrMagnitude <= joinRadius * joinRadius)
            {
                IsFollowing = true;
                marker.text = "";
                Act3Hud.Flash("Um trabalhador está te seguindo", 2f);
            }
            return;
        }

        Vector3 behind = player.position - player.forward * followDistance + player.rotation * slotOffset;
        if ((behind - agent.destination).sqrMagnitude > 0.25f)
            agent.SetDestination(behind);

        Vector3 toExit = transform.position - exitPoint;
        toExit.y = 0f;
        if (toExit.magnitude <= exitRadius)
        {
            IsSafe = true;
            IsFollowing = false;
            agent.SetDestination(exitBeyond);
            Rescued?.Invoke(this);
            Destroy(gameObject, 2.5f); // some pela porta dos fundos
        }
    }

    void LateUpdate()
    {
        if (marker != null && Camera.main != null)
            marker.transform.rotation = Camera.main.transform.rotation;
    }

    void BuildMarker()
    {
        GameObject go = new GameObject("Marcador");
        go.transform.SetParent(transform, false);
        float top = 2f;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            top = Mathf.Max(top, r.bounds.max.y - transform.position.y);
        go.transform.position = transform.position + Vector3.up * (top + 0.4f);
        go.transform.localScale = Vector3.one / Mathf.Max(0.01f, transform.lossyScale.y);
        marker = go.AddComponent<TextMeshPro>();
        marker.font = TMP_Settings.defaultFontAsset;
        marker.fontSize = 6f;
        marker.fontStyle = FontStyles.Bold;
        marker.alignment = TextAlignmentOptions.Center;
        marker.color = new Color(0.55f, 0.8f, 1f);
        marker.text = "";
    }
}
