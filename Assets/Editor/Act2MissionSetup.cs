using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Act2MissionSetup
{
    [MenuItem("Beyond The Mirror/Ato 2/Adicionar primeiro ponto de investigação")]
    public static void AddFirstRevoltRoomInvestigationPoint()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de adicionar o ponto de investigação.");

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Primeira Parte")
            throw new System.Exception("Abra a cena Primeira Parte antes de adicionar o ponto de investigação.");

        const string pointName = "Investigacao_SalaDasRevoltas_ExpositorCentral";
        GameObject existing = GameObject.Find(pointName);
        if (existing != null)
        {
            Selection.activeGameObject = existing;
            Debug.Log("ACT2_INVESTIGATION_POINT_EXISTS: o ponto central já está na cena.");
            return;
        }

        Transform map = GameObject.Find("Museu_MapaFornecido")?.transform;
        Transform rotunda = map != null ? map.Find("pCylinder3") : null;
        Renderer roomRenderer = rotunda != null ? rotunda.GetComponent<Renderer>() : null;
        if (map == null || roomRenderer == null)
            throw new System.Exception("Não encontrei a rotunda do mapa para posicionar a investigação.");

        Bounds roomBounds = roomRenderer.bounds;
        Vector3 pointPosition = roomBounds.center;
        pointPosition.y = roomBounds.min.y + 1f;

        GameObject point = new GameObject(pointName);
        Undo.RegisterCreatedObjectUndo(point, "Adicionar ponto de investigação da Sala das Revoltas");
        point.transform.SetParent(map, true);
        point.transform.position = pointPosition;

        SphereCollider trigger = point.AddComponent<SphereCollider>();
        trigger.radius = 0.85f;
        trigger.isTrigger = true;

        Interactable interactable = point.AddComponent<Interactable>();
        interactable.journalTitle = "LISTA DE ETHAN";
        interactable.journalContent = "Você examina o expositor central e registra o que parece relevante para comparar com a lista de Ethan.";
        interactable.promptOverride = "INVESTIGAR EXPOSIÇÃO";

        Act2MissionInteractable missionInteraction = point.AddComponent<Act2MissionInteractable>();
        SerializedObject serializedInteraction = new SerializedObject(missionInteraction);
        serializedInteraction.FindProperty("stepId").stringValue = "investigar_sala_revoltas";
        serializedInteraction.FindProperty("interactionId").stringValue = "expositor_central";
        serializedInteraction.FindProperty("prompt").stringValue = "INVESTIGAR EXPOSIÇÃO";
        serializedInteraction.FindProperty("responseTitle").stringValue = "LISTA DE ETHAN";
        serializedInteraction.FindProperty("responseText").stringValue =
            "Você examina o expositor central e registra o que parece relevante para comparar com a lista de Ethan.";
        serializedInteraction.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(point);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.Exception("Não consegui salvar o ponto de investigação.");

        Selection.activeGameObject = point;
        Debug.Log("ACT2_INVESTIGATION_POINT_ADDED: expositor central da Sala das Revoltas em " + pointPosition.ToString("F2") + ". Interação E ligada à etapa investigar_sala_revoltas.");
    }
}
