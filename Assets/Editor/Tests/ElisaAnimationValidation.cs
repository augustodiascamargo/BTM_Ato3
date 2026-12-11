#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ElisaAnimationValidation
{
    public const string Output = "Logs/ElisaReview";
    const string Key = "BTM.ElisaValidation";
    public static bool Failed;
    static ElisaAnimationValidation() => EditorApplication.playModeStateChanged += OnMode;

    [MenuItem("Beyond The Mirror/Elisa/Reimportar e validar personagem %#F10")]
    public static void ConfigureAndRun()
    {
        ElisaCharacterSetup.Configure();
        Run();
    }

    [MenuItem("Beyond The Mirror/Elisa/Testar animações na fábrica")]
    public static void Run()
    {
        SessionState.SetBool("BTM.ElisaReviewBackground", PlayerSettings.runInBackground);
        PlayerSettings.runInBackground = true;
        EditorApplication.isPaused = false;
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Elisa - actual factory scene, deterministic animation playback\n");
        EditorSceneManager.OpenScene("Assets/Scenes/A1_Fabrica_Turno.unity", OpenSceneMode.Single);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void OnMode(PlayModeStateChange mode)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (mode == PlayModeStateChange.EnteredPlayMode)
        {
            Application.runInBackground = true;
            Failed = false;
            new GameObject("ElisaReviewProbe").AddComponent<ElisaReviewProbe>();
        }

        if (mode == PlayModeStateChange.EnteredEditMode)
        {
            PlayerSettings.runInBackground = SessionState.GetBool("BTM.ElisaReviewBackground", false);
            SessionState.SetBool(Key, false);
            if (Application.isBatchMode)
                EditorApplication.Exit(Failed ? 1 : 0);
        }
    }

    public static void Check(bool pass, string detail)
    {
        Failed |= !pass;
        File.AppendAllText(Output + "/report.txt", (pass ? "PASS: " : "FAIL: ") + detail + "\n");
    }
}

public sealed class ElisaReviewProbe : MonoBehaviour
{
    float deadline;
    bool finished;
    Camera view;
    A1PlayerController player;
    Animator animator;
    SkinnedMeshRenderer skin;

    void Awake()
    {
        Application.runInBackground = true;
        DontDestroyOnLoad(gameObject);
        deadline = Time.realtimeSinceStartup + 90;
        Application.logMessageReceived += OnLog;
    }

    void OnLog(string message, string stack, LogType type)
    {
        if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase"))
            return;
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Check(false, message + "\n" + stack);
    }

    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            Check(false, "Timeout");
            Finish();
        }
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4);
        foreach (var dialogue in FindObjectsByType<MuseumDialogueUI>())
            dialogue.enabled = false;
        foreach (var sequence in FindObjectsByType<A1Sequence>())
            sequence.enabled = false;
        Time.timeScale = 1;
        player = FindAnyObjectByType<A1PlayerController>();
        animator = player.GetComponent<Animator>();
        skin = player.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled && s.name.Contains("Elisa"));
        Check(player.CharacterRole == A1PlayerCharacterRole.Elisa, "Factory uses Elisa's physical body and character role");
        Check(animator.isHuman && animator.avatar.isValid, "Valid humanoid avatar on gameplay Animator");
        Check(animator.runtimeAnimatorController.name == "CombatFemale", "Female animation overrides assigned");
        Check(player.GetComponentsInChildren<SkinnedMeshRenderer>().Count(s => s.enabled) == 1, "Only Elisa is visible, prototype mesh hidden");
        Check(skin.sharedMaterials.All(m => m != null && m.shader.name == "Universal Render Pipeline/Lit"), "All materials use URP");
        Check(
            skin.sharedMaterials.Select(m => m.GetTexture("_BaseMap")).Where(t => t != null).Distinct().Count() == 6,
            "All six original long-skirt textures assigned");
        Check(skin.sharedMaterials.Length == 8 && !skin.sharedMaterials.Any(m => m.name.Contains("boots") || m.name.Contains("Shoes")),
            "Long-skirt source uses its eight materials without the previous shoes");
        var restVertices = skin.sharedMesh.vertices.Select(v => player.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();
        int clothMaterial = Array.FindIndex(skin.sharedMaterials, m => m.name == "Elisa_cloth");
        float hemHeight = skin.sharedMesh.GetTriangles(clothMaterial).Min(i => restVertices[i].y);
        Check(hemHeight >= 0 && hemHeight < .035f, "Long skirt reaches the floor in rest pose: " + hemHeight.ToString("F4") + " m");
        Check(skin.sharedMesh.blendShapeCount == 4, "All four garment corrective poses are imported, including the crouch fan");
        var prefabSkin = AssetDatabase.LoadAssetAtPath<GameObject>(ElisaCharacterSetup.PrefabPath)
            .GetComponentInChildren<SkinnedMeshRenderer>();
        Check(Enumerable.Range(0, prefabSkin.sharedMesh.blendShapeCount).All(i => Mathf.Abs(prefabSkin.GetBlendShapeWeight(i)) < .001f),
            "Saved prefab starts with neutral garment corrective weights");
        Check(skin.bones.All(b => b != null && b.IsChildOf(player.transform)), "All skin bones bind to the player hierarchy");
        Check(
            player.GetComponent<A1PlayerPickup>() != null && player.GetComponent<A1PlayerHealth>() != null,
            "Pickup and health components preserved");
        yield return new WaitForSeconds(.6f);
        CaptureGameplay();
        player.enabled = false;
        // Entering Play with a crouch key held must not contaminate the
        // standing reference and the subsequent locomotion checks.
        player.TrySetCrouching(false);
        animator.SetBool("IsJumping", false);
        animator.SetBool("InCombat", false);
        animator.SetFloat("CrouchSpeed", 0);
        animator.ResetTrigger("Attack");
        var orbit = Camera.main.GetComponent<A1CameraController>();
        if (orbit != null)
            orbit.enabled = false;
        view = new GameObject("ElisaReviewCamera").AddComponent<Camera>();
        view.transform.position = player.transform.position + new Vector3(2.6f, 1.7f, 3.5f);
        view.transform.LookAt(player.transform.position + Vector3.up * .92f);
        view.fieldOfView = 30;
        view.nearClipPlane = .05f;
        var light = new GameObject("ElisaReviewLight").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = .9f;
        light.transform.rotation = Quaternion.Euler(40, 195, 0);
        animator.SetFloat("Speed", 0);
        animator.Play("Base Layer.Movement", 0, 0);
        yield return new WaitForSeconds(.3f);
        Capture("01-idle");
        float standing = animator.GetBoneTransform(HumanBodyBones.Head).position.y;
        foreach (var entry in new[]
        {
            ("02-walk", .5f),
            ("03-run", 1f)
        }

        )
        {
            animator.SetFloat("Speed", entry.Item2);
            yield return new WaitForSeconds(.35f);
            var before = Vertices();
            yield return new WaitForSeconds(.2f);
            Check(Difference(before, Vertices()) > .005f, entry.Item1 + " deforms Elisa mesh across time");
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Movement"), entry.Item1 + " locomotion state");
            Capture(entry.Item1);
        }

        animator.SetFloat("Speed", 0);
        animator.SetBool("IsJumping", true);
        yield return new WaitForSeconds(.3f);
        Check(
            animator.GetCurrentAnimatorClipInfo(0).Any(c => c.clip.name.Contains("Jump") || c.clip.name.Contains("Fall")),
            "Jump/fall clip retargets to Elisa");
        Capture("04-jump");
        animator.SetBool("IsJumping", false);
        animator.Play("Base Layer.Movement", 0, 0);
        Check(player.TrySetCrouching(true), "Gameplay controller accepts crouch");
        for (float elapsed = 0; elapsed < .8f; elapsed += Time.deltaTime)
        {
            typeof(A1PlayerController).GetMethod("HandleCrouch", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
            yield return null;
        }

        yield return new WaitForSeconds(.3f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Crouch"), "Crouch state reached");
        yield return new WaitForEndOfFrame();
        float crouched = animator.GetBoneTransform(HumanBodyBones.Head).position.y;
        Check(crouched < standing - .2f, "Head lowers through skeleton: " + standing.ToString("F3") + " -> " + crouched.ToString("F3"));
        Check(Mathf.Abs(player.GetComponent<CharacterController>().height - player.crouchingHeight) < .05f, "Crouch collider follows body");
        CheckLegCoverage(true);
        CheckCrouchSkirt();
        Capture("05-crouch");
        var cameraPosition = view.transform.position;
        var cameraRotation = view.transform.rotation;
        foreach (var angle in new[] { 90, 180, 270 })
        {
            view.transform.position = player.transform.position + Quaternion.Euler(0, angle, 0) * (cameraPosition - player.transform.position);
            view.transform.LookAt(player.transform.position + Vector3.up * .65f);
            Capture("05-crouch-angle-" + angle);
        }
        view.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        animator.SetFloat("CrouchSpeed", 1);
        yield return new WaitForSeconds(.4f);
        yield return new WaitForEndOfFrame();
        CheckCrouchSkirt();
        Capture("06-crouch-walk");
        Check(player.TrySetCrouching(false), "Elisa stands up safely");
        animator.SetFloat("CrouchSpeed", 0);
        animator.Play("Base Layer.Movement", 0, 0);
        yield return new WaitForSeconds(.3f);
        typeof(A1PlayerController).GetMethod("TryAttack", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
        yield return new WaitForSeconds(.2f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.AttackLeft"), "Real player attack triggers retargeted animation");
        CheckLegCoverage(false);
        Capture("07-attack");
        var driver = CombatAnimationDriver.Ensure(player.gameObject);
        yield return ReviewCombo(driver);
        driver.PlayDamage();
        yield return new WaitForSeconds(.2f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Damage"), "Damage interrupts attack");
        Capture("08-damage");
        yield return new WaitForSeconds(.6f);
        yield return ReviewPickup();
        float duration = driver.PlayDeath();
        yield return new WaitForSeconds(duration + .2f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Death"), "Death holds final pose");
        Capture("09-death");
        Finish();
    }

    IEnumerator ReviewCombo(CombatAnimationDriver driver)
    {
        animator.Play("Base Layer.Movement", 0, 0);
        yield return new WaitForSeconds(.4f);
        var torso = new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest }
            .Select(animator.GetBoneTransform).ToArray();
        var neutral = torso.Select(t => t.localRotation).ToArray();
        var arms = new[] {
            new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand },
            new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand }
        }.Select(chain => chain.Select(animator.GetBoneTransform).ToArray()).ToArray();
        var bindSkin = AssetDatabase.LoadAssetAtPath<GameObject>(ElisaCharacterSetup.PrefabPath)
            .GetComponentInChildren<SkinnedMeshRenderer>();
        var wristRest = arms.Select(a => bindSkin.bones.First(b => b.name == a[2].name).localRotation).ToArray();
        var stance = player.GetComponentInChildren<ElisaCombatStance>();
        var garment = player.GetComponentInChildren<ElisaGarmentMotion>();
        const BindingFlags privateMethod = BindingFlags.Instance | BindingFlags.NonPublic;
        var mesh = skin.sharedMesh;
        var rest = mesh.vertices.Select(skin.transform.TransformPoint).ToArray();
        int apronSlot = Array.FindIndex(skin.sharedMaterials, m => m.name == "Elisa_apron");
        int clothSlot = Array.FindIndex(skin.sharedMaterials, m => m.name == "Elisa_cloth");
        var cloth = mesh.GetTriangles(clothSlot).Distinct().Where(i =>
        {
            float height = player.transform.InverseTransformPoint(rest[i]).y;
            return height > 1f && height < 1.09f;
        }).ToArray();
        var seam = new System.Collections.Generic.List<(int apron, int cloth, float restDistance)>();
        foreach (int i in mesh.GetTriangles(apronSlot).Distinct())
        {
            float height = player.transform.InverseTransformPoint(rest[i]).y;
            if (height < 1.02f || height > 1.065f || cloth.Length == 0) continue;
            int nearest = cloth.OrderBy(j => (rest[i] - rest[j]).sqrMagnitude).First();
            float gap = Vector3.Distance(rest[i], rest[nearest]);
            if (gap < .025f) seam.Add((i, nearest, gap));
        }
        Check(seam.Count > 10, "Waist seam has adjacent apron/bodice vertices to validate: " + seam.Count);
        for (int attack = 0; attack < 3; attack++)
        {
            driver.PlayComboAttack(attack);
            float maxOpening = 0;
            var angles = new float[torso.Length];
            float maxArmError = 0, maxWristAngle = 0, maxHeadError = 0;
            for (int sample = 0; sample < 5; sample++)
            {
                yield return new WaitForSeconds(.1f);
                yield return new WaitForEndOfFrame();
                // Compare the rendered pose with the Animator's original arm
                // directions at the same time, without the torso correction.
                var actual = arms.SelectMany(a => new[] { a[1].position - a[0].position, a[2].position - a[1].position }).ToArray();
                Quaternion headDirection = animator.GetBoneTransform(HumanBodyBones.Head).rotation;
                for (int i = 0; i < arms.Length; i++)
                    maxWristAngle = Mathf.Max(maxWristAngle, Quaternion.Angle(wristRest[i], arms[i][2].localRotation));
                animator.Update(0);
                maxHeadError = Mathf.Max(maxHeadError, Quaternion.Angle(headDirection, animator.GetBoneTransform(HumanBodyBones.Head).rotation));
                var reference = arms.SelectMany(a => new[] { a[1].position - a[0].position, a[2].position - a[1].position }).ToArray();
                for (int i = 0; i < actual.Length; i++)
                    maxArmError = Mathf.Max(maxArmError, Vector3.Angle(actual[i], reference[i]));
                // Restore the final pose before baking and capturing it.
                typeof(ElisaCombatStance).GetMethod("LateUpdate", privateMethod).Invoke(stance, null);
                typeof(ElisaGarmentMotion).GetMethod("LateUpdate", privateMethod).Invoke(garment, null);
                // Compensate the imported FBX scale before TransformPoint;
                // otherwise its factor of 100 is applied twice to the bake.
                var posed = Vertices(true).Select(skin.transform.TransformPoint).ToArray();
                for (int i = 0; i < torso.Length; i++)
                    angles[i] = Mathf.Max(angles[i], Quaternion.Angle(neutral[i], torso[i].localRotation));
                foreach (var pair in seam)
                    maxOpening = Mathf.Max(maxOpening, Vector3.Distance(posed[pair.apron], posed[pair.cloth]) - pair.restDistance);
                Capture("combo-" + (attack + 1) + "-" + sample);
            }
            Check(maxOpening < .025f, "Combo " + (attack + 1) + " waist opening stays below 2.5 cm: " + maxOpening.ToString("F4") + " m");
            Check(angles[0] < 33 && angles[1] < 28 && angles[2] < 28,
                "Combo " + (attack + 1) + " avoids excessive hip/spine/chest rotation");
            Check(maxArmError < 1f, "Combo " + (attack + 1) + " preserves both animated arm directions: " + maxArmError.ToString("F2") + " degrees error");
            Check(maxWristAngle < 21f, "Combo " + (attack + 1) + " keeps wrists supported: " + maxWristAngle.ToString("F2") + " degrees from bind pose");
            Check(maxHeadError < 1f, "Combo " + (attack + 1) + " preserves animated head direction: " + maxHeadError.ToString("F2") + " degrees error");
            File.AppendAllText(ElisaAnimationValidation.Output + "/report.txt",
                "INFO: Combo " + (attack + 1) + " hip/spine/chest angles from idle: " + string.Join(", ", angles.Select(a => a.ToString("F1"))) + "\n");
        }
    }

    IEnumerator ReviewPickup()
    {
        var pickup = player.GetComponent<A1PlayerPickup>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(A1PlayerPickup).GetField("rotatePlayerWhileHolding", flags).SetValue(pickup, false);
        animator.Play("Base Layer.Movement", 0, 0);
        animator.SetFloat("Speed", 0);
        yield return new WaitForSeconds(.3f);
        var bobbin = Instantiate(GameObject.Find("Rolo_Posto_Elisa"));
        bobbin.name = "Bobina_Teste_Arremesso";
        bobbin.tag = "Throwable";
        bobbin.GetComponent<A1PropMotion>().enabled = false;
        bobbin.transform.rotation = Quaternion.identity;
        bobbin.AddComponent<SphereCollider>().radius = .115f;
        var body = bobbin.AddComponent<Rigidbody>();
        body.mass = .8f;
        body.position = player.transform.position + player.transform.forward * 2 + Vector3.up * .4f;
        body.linearVelocity = Vector3.zero;
        typeof(A1PlayerPickup).GetMethod("PickUp", flags).Invoke(pickup, new object[] { body });
        yield return new WaitForSeconds(.12f);
        Capture("10-pickup-transition");
        yield return new WaitForSeconds(.6f);
        Check(pickup.IsHolding && body.isKinematic, "Test bobbin is held by the real pickup component");
        Capture("11-carry");
        foreach (var bones in new[] {
            new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand },
            new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand } })
        {
            var shoulder = animator.GetBoneTransform(bones[0]).position;
            var elbow = animator.GetBoneTransform(bones[1]).position;
            var hand = animator.GetBoneTransform(bones[2]).position;
            float reach = Vector3.Distance(shoulder, elbow) + Vector3.Distance(elbow, hand);
            Check(Vector3.Distance(shoulder, hand) < reach * .98f, bones[2] + " keeps a bent elbow while carrying");
            Check(Vector3.Distance(hand, body.GetComponent<Collider>().ClosestPoint(hand)) < .12f,
                bones[2] + " reaches the item surface");
        }
        animator.SetFloat("Speed", .5f);
        yield return new WaitForSeconds(.4f);
        Capture("12-carry-walk");
        animator.SetFloat("Speed", 0);
        player.TrySetCrouching(true);
        yield return new WaitForSeconds(.8f);
        yield return new WaitForEndOfFrame();
        CheckCrouchSkirt();
        foreach (var bone in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
        {
            Vector3 hand = animator.GetBoneTransform(bone).position;
            Check(Vector3.Distance(hand, body.GetComponent<Collider>().ClosestPoint(hand)) < .12f,
                bone + " maintains contact with the item in the adjusted crouch");
        }
        Capture("13-carry-crouch");
        player.TrySetCrouching(false);
        yield return new WaitForSeconds(.5f);
        typeof(A1PlayerPickup).GetMethod("DropHeldObject", flags).Invoke(pickup, null);
        yield return new WaitForSeconds(.05f);
        Capture("14-drop-transition");
        yield return new WaitForSeconds(.4f);
        Check(!pickup.IsHolding && !pickup.HasCarryPose && !body.isKinematic && body.useGravity,
            "Dropping releases physics and blends out the arm pose");
        Capture("15-after-drop");
        typeof(A1PlayerPickup).GetMethod("PickUp", flags).Invoke(pickup, new object[] { body });
        yield return new WaitForSeconds(.5f);
        typeof(A1PlayerPickup).GetMethod("StartCharging", flags).Invoke(pickup, null);
        yield return new WaitForSeconds(.6f);
        Capture("16-charge-throw");
        typeof(A1PlayerPickup).GetMethod("PerformThrow", flags).Invoke(pickup, null);
        yield return new WaitForFixedUpdate();
        Check(!pickup.IsHolding && !body.isKinematic && body.linearVelocity.magnitude > 1,
            "Charged throw releases the bobbin with velocity");
        yield return new WaitForSeconds(.4f);
        Check(!pickup.HasCarryPose, "Throw clears the carry pose");
        Destroy(bobbin);
    }

    Vector3[] Vertices(bool compensateScale = false)
    {
        var mesh = new Mesh();
        skin.BakeMesh(mesh, compensateScale);
        var vertices = mesh.vertices;
        Destroy(mesh);
        return vertices;
    }

    void CheckCrouchSkirt()
    {
        var posed = Vertices(true).Select(v => player.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();
        float hem = posed.Min(v => v.y);
        Check(hem > -.025f && hem < .04f, "Crouch hem stays near the ground instead of floating: " + hem.ToString("F4") + " m");
        float crown = posed.Max(v => v.y);
        Check(crown < player.crouchingHeight + .08f, "Adjusted crouch stays within head clearance: " + crown.ToString("F3") + " m");
        var rest = skin.sharedMesh.vertices.Select(v => player.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();
        int clothSlot = Array.FindIndex(skin.sharedMaterials, m => m.name == "Elisa_cloth");
        var lowerSkirt = skin.sharedMesh.GetTriangles(clothSlot).Distinct().Where(i => rest[i].y < .6f).ToArray();
        float restWidth = lowerSkirt.Max(i => rest[i].x) - lowerSkirt.Min(i => rest[i].x);
        float posedWidth = lowerSkirt.Max(i => posed[i].x) - lowerSkirt.Min(i => posed[i].x);
        Check(posedWidth > restWidth * 1.6f && posedWidth < 2f,
            "Crouch spreads the skirt onto the floor: " + restWidth.ToString("F3") + " -> " + posedWidth.ToString("F3") + " m wide");
    }

    float LegOpacity()
    {
        int slot = Array.FindIndex(skin.sharedMaterials, m => m.name == "Elisa_coveredLegs");
        if (slot < 0)
            return -1;
        var properties = new MaterialPropertyBlock();
        skin.GetPropertyBlock(properties, slot);
        return properties.GetColor("_BaseColor").a;
    }

    void CheckLegCoverage(bool crouched)
    {
        float opacity = LegOpacity();
        if (opacity >= 0)
        {
            Check(crouched ? opacity < .01f : opacity > .99f,
                crouched ? "Covered leg surfaces are hidden during crouch" : "Covered leg surfaces restored after crouch");
            return;
        }

        // The approved mesh removes the covered legs at source. Verify that no
        // skin triangles remain in that region instead of testing an empty slot.
        var mesh = skin.sharedMesh;
        var vertices = mesh.vertices;
        var meshToPlayer = player.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        int slot = Array.FindIndex(skin.sharedMaterials, m => m.name == "Elisa_skin");
        bool coveredFaces = false;
        if (slot >= 0)
        {
            var indices = mesh.GetTriangles(slot);
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = meshToPlayer.MultiplyPoint3x4(vertices[indices[i]]);
                var b = meshToPlayer.MultiplyPoint3x4(vertices[indices[i + 1]]);
                var c = meshToPlayer.MultiplyPoint3x4(vertices[indices[i + 2]]);
                bool Covered(Vector3 v) => v.y > .16f && v.y < 1.18f && Mathf.Abs(v.x) < .3f;
                if (Covered(a) && Covered(b) && Covered(c) && Mathf.Max(a.y, b.y, c.y) > .4f)
                    coveredFaces = true;
            }
        }
        Check(slot >= 0 && !coveredFaces, "Approved mesh has no covered leg faces (" + (crouched ? "crouch" : "combat") + ")");
    }

    static float Difference(Vector3[] a, Vector3[] b)
    {
        float max = 0;
        for (int i = 0; i < a.Length; i++)
            max = Mathf.Max(max, Vector3.Distance(a[i], b[i]));
        return max;
    }

    void CaptureGameplay()
    {
        var original = view;
        view = Camera.main;
        Capture("00-in-game");
        view = original;
    }

    void Capture(string name)
    {
        var verts = Vertices();
        if (name == "05-crouch" || name == "06-crouch-walk")
        {
            var posed = Vertices(true).Select(v => player.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();
            using (var writer = new StreamWriter(ElisaAnimationValidation.Output + "/" + name + ".obj"))
            {
                foreach (var v in posed)
                    writer.WriteLine(FormattableString.Invariant($"v {v.x} {v.y} {v.z}"));
                for (int sub = 0; sub < skin.sharedMesh.subMeshCount; sub++)
                {
                    writer.WriteLine("g " + skin.sharedMaterials[sub].name);
                    var triangles = skin.sharedMesh.GetTriangles(sub);
                    for (int i = 0; i < triangles.Length; i += 3)
                        writer.WriteLine($"f {triangles[i] + 1} {triangles[i + 1] + 1} {triangles[i + 2] + 1}");
                }
            }
            File.AppendAllText(ElisaAnimationValidation.Output + "/report.txt", "INFO: " + name + " corrective weights " +
                string.Join(", ", Enumerable.Range(0, skin.sharedMesh.blendShapeCount).Select(i => skin.sharedMesh.GetBlendShapeName(i) + "=" + skin.GetBlendShapeWeight(i))) + "\n");
        }
        if (name == "01-idle" || name == "02-walk" || name == "03-run")
        {
            int pooling = Enumerable.Range(0, skin.sharedMesh.blendShapeCount)
                .First(i => skin.sharedMesh.GetBlendShapeName(i).Contains("CrouchPool"));
            Check(skin.GetBlendShapeWeight(pooling) < .001f, name + " keeps the crouch fan closed");
        }
        if (name == "01-idle" || name == "02-walk" || name == "03-run" || name.StartsWith("combo-"))
        {
            float lowest = Vertices(true).Min(v => player.transform.InverseTransformPoint(skin.transform.TransformPoint(v)).y);
            Check(lowest > -.08f, name + " long skirt stays near/above ground: " + lowest.ToString("F4") + " m");
        }
        Check(
            verts.All(v => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z) && v.magnitude < 10),
            name + " finite skin deformation");
        var target = new RenderTexture(1200, 900, 24);
        var old = view.targetTexture;
        var active = RenderTexture.active;
        view.targetTexture = target;
        view.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1200, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1200, 900), 0, 0);
        image.Apply();
        File.WriteAllBytes(ElisaAnimationValidation.Output + "/" + name + ".png", image.EncodeToPNG());
        view.targetTexture = old;
        RenderTexture.active = active;
        Destroy(image);
        target.Release();
        Destroy(target);
    }

    void Finish()
    {
        if (finished)
            return;
        finished = true;
        Time.timeScale = 1;
        File.AppendAllText(ElisaAnimationValidation.Output + "/report.txt", ElisaAnimationValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }

    static void Check(bool pass, string detail) => ElisaAnimationValidation.Check(pass, detail);

    void OnDestroy() => Application.logMessageReceived -= OnLog;
}
#endif
