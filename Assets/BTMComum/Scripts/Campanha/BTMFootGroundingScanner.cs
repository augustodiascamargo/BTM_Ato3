using UnityEngine;

public sealed class BTMFootGroundingScanner : MonoBehaviour
{
    static BTMFootGroundingScanner instance;
    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("Pes_no_Chao");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BTMFootGroundingScanner>();
    }

    void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 1.5f;
        foreach (CharacterController controller in FindObjectsByType<CharacterController>())
        {
            if (controller.GetComponent<PlayerController>() == null && controller.GetComponent<A1PlayerController>() == null) continue;
            foreach (Animator animator in controller.GetComponentsInChildren<Animator>())
            {
                if (!animator.isHuman || animator.avatar == null) continue;
                Transform target = animator.transform;
                if (target == controller.transform)
                {
                    target = animator.GetBoneTransform(HumanBodyBones.Hips);
                    while (target != null && target.parent != null && target.parent != animator.transform)
                        target = target.parent;
                    if (target == null || target.parent != animator.transform ||
                        target == animator.GetBoneTransform(HumanBodyBones.Hips))
                        continue;
                }
                if (target.GetComponent<BTMFootGrounding>() != null) continue;
                target.gameObject.AddComponent<BTMFootGrounding>().Init(animator, controller);
            }
        }
    }
}
