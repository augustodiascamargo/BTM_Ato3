using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
public static class Act2FinalMapValidation
{
    [InitializeOnLoadMethod]
    static void Schedule(){EditorApplication.delayCall+=RunPending;}
    static void RunPending()
    {
        if(!File.Exists("Documentation/Act2/ValidateFinalMap.pending"))return;
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=RunPending;return;}
        File.Delete("Documentation/Act2/ValidateFinalMap.pending");
        try { Run(); }catch(System.Exception e){File.WriteAllText("Documentation/Act2/ValidateFinalMap.error",e.ToString());Debug.LogException(e);}
    }
    public static void Run()
    {
        var root=GameObject.Find("Museu_Ato2Novo1");
        root.transform.localScale=Vector3.one;root.transform.position=new Vector3(0,.52f,0);
        Physics.SyncTransforms();
        var surface=root.GetComponent<NavMeshSurface>();
        surface.RemoveData();surface.BuildNavMesh();
        string navPath="Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Materials/MuseuFinal/MuseuNavigation_FinalScale.asset";
        AssetDatabase.CreateAsset(surface.navMeshData,navPath);
        var player=Object.FindAnyObjectByType<PlayerController>();
        var cc=player.GetComponent<CharacterController>();
        if(!NavMesh.SamplePosition(new Vector3(-8,.1f,-8),out var hit,4,NavMesh.AllAreas))throw new System.Exception("Entrada sem piso navegável.");
        cc.enabled=false;
        float bottom=(cc.center.y-cc.height*.5f)*player.transform.lossyScale.y;
        player.transform.position=hit.position+Vector3.up*(.08f-bottom);player.transform.rotation=Quaternion.identity;cc.enabled=true;
        var camera=Object.FindAnyObjectByType<CameraController>();
        if(camera!=null)camera.transform.SetPositionAndRotation(player.transform.position+new Vector3(0,1.2f,-2.2f),Quaternion.Euler(12,0,0));
        Act2FinalMapMaterials.Run();
        EditorSceneManager.SaveScene(root.scene);AssetDatabase.SaveAssets();
        var renderers=root.GetComponentsInChildren<Renderer>();
        var mats=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().ToArray();
        File.WriteAllText("Documentation/Act2/FinalMapValidation.txt","Scale: 1; floor offset: 0.52\nRenderers: "+renderers.Length+"\nMaterials: "+mats.Length+"\nTextured materials: "+mats.Count(m=>m.HasProperty("_BaseMap")&&m.GetTexture("_BaseMap")!=null)+"\nSpawn: "+hit.position+"\nTriangles on navigation: "+NavMesh.CalculateTriangulation().indices.Length/3);
    }
}
