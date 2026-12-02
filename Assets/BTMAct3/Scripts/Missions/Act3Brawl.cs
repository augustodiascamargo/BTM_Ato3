using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Briga de fundo entre um trabalhador e um guarda, só para dar o clima de ataque à fábrica.
/// Não conta nas ondas, não ataca o jogador, não leva dano e não entra na mira travada.
/// Ao fim do combate o guarda cai e o trabalhador foge para a saída.
/// </summary>
public sealed class Act3Brawl : MonoBehaviour
{
    Animator worker;
    Animator guard;
    Transform workerRoot;
    Transform guardRoot;
    bool running = true;

    static readonly int AttackHash = Animator.StringToHash("Attack");
    static readonly int HitHash = Animator.StringToHash("Hit");
    static readonly int DieHash = Animator.StringToHash("Die");

    /// <summary>Cria a briga a partir de cópias "desligadas" de um trabalhador e de um guarda.</summary>
    public static Act3Brawl Spawn(GameObject workerTemplate, GameObject guardTemplate, Vector3 position, float yaw)
    {
        if (workerTemplate == null || guardTemplate == null)
            return null;
        Act3Brawl brawl = new GameObject("Briga_Fundo").AddComponent<Act3Brawl>();
        brawl.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Vector3 forward = brawl.transform.forward;

        brawl.workerRoot = Actor(workerTemplate, position - forward * 0.75f, forward, 1f);
        brawl.guardRoot = Actor(guardTemplate, position + forward * 0.75f, -forward, 1.05f);
        return brawl;
    }

    /// <summary>
    /// Cria o personagem pelo mesmo caminho dos guardas das ondas (Instantiate normal)
    /// e só depois tira a IA, a visão, a vida e os marcadores.
    /// </summary>
    static Transform Actor(GameObject template, Vector3 position, Vector3 facing, float heightRatio)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            position = hit.position;
        GameObject actor = Instantiate(template, position, Quaternion.LookRotation(facing));
        actor.name = template.name.Replace("(Clone)", "") + "_Briga";

        // Primeiro quem depende (FactoryGuardAI exige visão e vida), depois as dependências.
        foreach (MonoBehaviour behaviour in actor.GetComponents<MonoBehaviour>())
            if (behaviour is FactoryGuardAI || behaviour is EscortWorker || behaviour is EnemyAlert)
                DestroyImmediate(behaviour);
        foreach (MonoBehaviour behaviour in actor.GetComponents<MonoBehaviour>())
            if (behaviour is EnemyVision || behaviour is EnemyHealth)
                DestroyImmediate(behaviour);

        // Barra de vida e ícones que esses scripts criaram ao nascer.
        foreach (Transform child in actor.transform)
            if (child.GetComponentInChildren<Canvas>(true) != null || child.GetComponent<TMPro.TextMeshPro>() != null)
                Destroy(child.gameObject);

        Act3CharacterFit fit = actor.GetComponent<Act3CharacterFit>();
        if (fit == null)
            fit = actor.AddComponent<Act3CharacterFit>();
        fit.HeightRatio = heightRatio;

        int renderers = actor.GetComponentsInChildren<Renderer>(true).Length;
        Debug.Log("ACT3_BRAWL: " + actor.name + " criado em " + position + " com " + renderers + " malha(s).");
        return actor.transform;
    }

    IEnumerator Start()
    {
        yield return null; // o EnemyModelAnimator coloca os controllers no Awake
        worker = workerRoot.GetComponentInChildren<Animator>();
        guard = guardRoot.GetComponentInChildren<Animator>();
        // O trabalhador usa o controller do guarda, que tem soco e reação a dano.
        if (worker != null && guard != null)
            worker.runtimeAnimatorController = guard.runtimeAnimatorController;
        foreach (NavMeshAgent agent in new[] { workerRoot.GetComponent<NavMeshAgent>(), guardRoot.GetComponent<NavMeshAgent>() })
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            }

        yield return new WaitForSeconds(Random.Range(0f, 0.8f));
        while (running)
        {
            bool workerAttacks = Random.value < 0.55f;
            Animator attacker = workerAttacks ? worker : guard;
            Animator defender = workerAttacks ? guard : worker;
            Trigger(attacker, AttackHash);
            yield return new WaitForSeconds(0.45f);
            if (!running) break;
            Trigger(defender, HitHash);
            Transform hurt = workerAttacks ? guardRoot : workerRoot;
            Act3Juice.Sparks(hurt.position + Vector3.up * 0.9f * hurt.lossyScale.y, new Color(1f, 0.7f, 0.35f), 8);
            yield return new WaitForSeconds(Random.Range(0.9f, 1.8f));
        }
    }

    /// <summary>Fim da briga: o guarda cai e o trabalhador corre até a saída.</summary>
    public void Finish(Vector3 escape)
    {
        if (!running)
            return;
        running = false;
        StartCoroutine(FinishRoutine(escape));
    }

    IEnumerator FinishRoutine(Vector3 escape)
    {
        Trigger(worker, AttackHash);
        yield return new WaitForSeconds(0.45f);
        Trigger(guard, DieHash);
        Act3Juice.Sparks(guardRoot.position + Vector3.up, new Color(1f, 0.7f, 0.35f), 16);
        yield return new WaitForSeconds(0.8f);

        NavMeshAgent agent = workerRoot.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = 3.4f;
            agent.SetDestination(escape);
        }
        Destroy(workerRoot.gameObject, 9f);
        Destroy(guardRoot.gameObject, 6f);
        Destroy(gameObject, 10f);
    }

    static void Trigger(Animator animator, int hash)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return;
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.nameHash == hash && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(hash);
                return;
            }
    }
}
