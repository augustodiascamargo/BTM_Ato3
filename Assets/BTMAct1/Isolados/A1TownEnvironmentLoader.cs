using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.SceneManagement;

// Monta o pátio do protótipo. A campanha usa os cenários próprios do Ato 1.
public class A1TownEnvironmentLoader : MonoBehaviour
{
    private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private Transform environmentRoot;
    private Transform museumRoot;
    private bool cleanedOldDecorations;

    private void Start()
    {
        bool storyFactoryScene = SceneManager.GetActiveScene().name == "A1_Fabrica_Turno";
        if (storyFactoryScene)
        {
            gameObject.AddComponent<A1FactoryScene>();
            enabled = false;
            return;
        }

        A1SecurityCamera.ResetForNewRun();
        GameObject existingEnvironment = GameObject.Find("PatioIndustrial");
        if (existingEnvironment != null)
        {
            RemoveOldFloatingDecorations(existingEnvironment.transform);
            EnvironmentDetailPass.Industrial(existingEnvironment.transform, false);
            SceneVisualPolish.Apply(gameObject, true);
            return;
        }

        A1GameFlowManager.CreateForCurrentRun();
        A1KeyPickup.ResetForNewRun();
        environmentRoot = new GameObject("PatioIndustrial").transform;
        environmentRoot.localScale = Vector3.one * 1.5f;
        // Amplia o terreno para um pátio de 90 unidades e reposiciona o perímetro.
        Vector3 groundScale = transform.localScale;
        transform.localScale = new Vector3(9f, groundScale.y, 9f);
        CreateMaterials();
        museumRoot = CreateMirrorMuseum();
        CreateGroundDetails();
        CreateFactory();
        CreatePerimeter();
        CreateSecurityCameras();
        CreateYardProps();
        CreateAdditionalEnemy();
        MovePlayerToFactoryCorner();
        DressThrowable();
        DressJournal();
        EnvironmentDetailPass.Industrial(environmentRoot, false);
        SceneVisualPolish.Apply(gameObject, true);
        // A geometria já existe neste ponto; atualiza a navegação do inimigo para incluí-la.
        NavMeshSurface surface = FindObjectOfType<NavMeshSurface>();
        if (surface != null)
            surface.BuildNavMesh();
        if (storyFactoryScene)
            gameObject.AddComponent<A1FactoryTurnIntro>();
        A1GameFlowManager.RefreshCurrentObjectiveMarker();
    }

    private void Update()
    {
        if (cleanedOldDecorations)
            return;
        GameObject existingEnvironment = GameObject.Find("PatioIndustrial");
        if (existingEnvironment == null)
            return;
        RemoveOldFloatingDecorations(existingEnvironment.transform);
        cleanedOldDecorations = true;
    }

    private void CreateAdditionalEnemy()
    {
        A1EnemyAI[] enemies = FindObjectsOfType<A1EnemyAI>();
        if (enemies.Length == 0)
            return;
        A1EnemyAI original = enemies[0];
        if (GameObject.Find("Enemy — Patrulha extra") != null)
            return;
        GameObject extra = Instantiate(original.gameObject, new Vector3(15f, original.transform.position.y, -13f), Quaternion.Euler(0f, 180f, 0f));
        extra.name = "Enemy — Patrulha extra";
        if (original.GetComponent<A1EnemyAlert>() == null)
            original.gameObject.AddComponent<A1EnemyAlert>();
        if (extra.GetComponent<A1EnemyAlert>() == null)
            extra.AddComponent<A1EnemyAlert>();
        A1EnemyHealth extraHealth = extra.GetComponent<A1EnemyHealth>();
        if (extraHealth != null)
        {
            extraHealth.RemoveDuplicateHealthBars();
            extraHealth.SetMaxHealth(200f);
        }

        A1EnemyKeyCarrier carrier = original.GetComponent<A1EnemyKeyCarrier>();
        if (carrier == null)
            carrier = original.gameObject.AddComponent<A1EnemyKeyCarrier>();
        carrier.enabled = true;
    }

    private void CreateSecurityCameras()
    {
        Vector3 warehouseLocalCenter = new Vector3(-12f, 2.8f, 13f);
        Vector3 warehouseLocalSize = new Vector3(10.8f, 5.8f, 9.8f);
        Bounds warehouseNoView = new Bounds(environmentRoot.TransformPoint(warehouseLocalCenter), Vector3.Scale(warehouseLocalSize, environmentRoot.lossyScale));
        // Uma câmera em cada parede, mas em posições diferentes a cada montagem do mapa.
        for (int i = 0; i < 4; i++)
        {
            float alongWall = Random.Range(-22f, 22f);
            Vector3 position;
            switch (i)
            {
                // Instala abaixo do telhado do galpão: as paredes e o telhado bloqueiam
                // tanto o cone visível quanto os raios de detecção ao redor do prédio.
                case 0:
                    position = new Vector3(alongWall, 4.2f, -28.25f);
                    break;
                case 1:
                    position = new Vector3(alongWall, 4.2f, 28.25f);
                    break;
                case 2:
                    position = new Vector3(-28.25f, 4.2f, alongWall);
                    break;
                default:
                    position = new Vector3(28.25f, 4.2f, alongWall);
                    break;
            }

            Vector3 towardCenter = new Vector3(-position.x, 0.85f - position.y, -position.z).normalized;
            Quaternion cameraRotation = Quaternion.LookRotation(towardCenter, Vector3.up);
            GameObject cameraBody = CreatePrimitive("Câmera de segurança " + (i + 1), PrimitiveType.Cube, position, new Vector3(0.72f, 0.42f, 0.62f), "dark", false, environmentRoot);
            cameraBody.transform.localRotation = cameraRotation;
            GameObject bracket = CreatePrimitive(
                "Suporte de parede da câmera",
                PrimitiveType.Cube,
                position - towardCenter * 0.42f,
                new Vector3(0.2f, 0.2f, 0.76f),
                "steelAlt",
                false,
                environmentRoot);
            bracket.transform.localRotation = cameraRotation;
            GameObject lens = CreatePrimitive(
                "Lente da câmera",
                PrimitiveType.Sphere,
                new Vector3(0f, 0f, 0.34f),
                new Vector3(0.22f, 0.22f, 0.1f),
                "yellow",
                false,
                cameraBody.transform);
            A1SecurityCamera securityCamera = cameraBody.AddComponent<A1SecurityCamera>();
            securityCamera.Configure(18f, 44f, 3f);
            securityCamera.SetForbiddenViewBounds(warehouseNoView);
            securityCamera.SetIndicator(lens.GetComponent<Renderer>());
        }
    }

    private void MovePlayerToFactoryCorner()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
            return;
        Vector3 cornerPosition = new Vector3(21f, player.transform.position.y, -22f);
        player.transform.position = cornerPosition;
        Vector3 towardFactory = new Vector3(-12f, cornerPosition.y, 13f) - cornerPosition;
        towardFactory.y = 0f;
        if (towardFactory.sqrMagnitude > 0.001f)
            player.transform.rotation = Quaternion.LookRotation(towardFactory.normalized);
    }

    private void CreateMaterials()
    {
        materials["asphalt"] = MakeMaterial("Asfalto azul ardósia", new Color(0.11f, 0.14f, 0.22f));
        materials["concrete"] = MakeMaterial("Concreto cinza azulado", new Color(0.37f, 0.4f, 0.46f));
        materials["dark"] = MakeMaterial("Metal grafite azulado", new Color(0.09f, 0.11f, 0.17f));
        materials["rust"] = MakeMaterial("Metal oxidado", new Color(0.44f, 0.17f, 0.14f));
        materials["brick"] = MakeMaterial("Tijolo escuro", new Color(0.19f, 0.16f, 0.21f));
        materials["cream"] = MakeMaterial("Letreiro marfim", new Color(0.83f, 0.75f, 0.57f));
        materials["teal"] = MakeMaterial("Tinta verde industrial", new Color(0.25f, 0.32f, 0.38f));
        materials["yellow"] = MakeMaterial("Faixa de segurança", new Color(0.91f, 0.61f, 0.14f));
        materials["wood"] = MakeMaterial("Madeira", new Color(0.34f, 0.24f, 0.16f));
        materials["paper"] = MakeMaterial("Papel", new Color(0.82f, 0.76f, 0.61f));
        materials["steel"] = MakeMetalMaterial("Chapa de aço", new Color(0.2f, 0.23f, 0.31f));
        materials["steelAlt"] = MakeMetalMaterial("Chapa de aço clara", new Color(0.37f, 0.4f, 0.46f));
        materials["steelRib"] = MakeMetalMaterial("Nervura de aço", new Color(0.11f, 0.14f, 0.2f));
        materials["mirror"] = MakeMetalMaterial("Prata polida do espelho", new Color(0.55f, 0.68f, 0.72f));
        materials["mirror"].SetFloat("_Metallic", 0.96f);
        materials["mirror"].SetFloat("_Smoothness", 0.94f);
        materials["mirrorFrame"] = MakeMetalMaterial("Latão envelhecido da moldura", new Color(0.87f, 0.72f, 0.38f));
        materials["mirrorFrame"].SetFloat("_Metallic", 0.78f);
        materials["mirrorFrame"].SetFloat("_Smoothness", 0.72f);
        materials["mirrorSheen"] = MakeMetalMaterial("Reflexo claro do espelho", new Color(0.68f, 0.79f, 0.83f));
        materials["mirrorSheen"].SetFloat("_Metallic", 0.82f);
        materials["mirrorSheen"].SetFloat("_Smoothness", 0.96f);
        materials["mirrorTint"] = MakeMetalMaterial("Reflexo azulado do espelho", new Color(0.49f, 0.63f, 0.69f));
        materials["mirrorTint"].SetFloat("_Metallic", 0.88f);
        materials["mirrorTint"].SetFloat("_Smoothness", 0.96f);
        materials["museumWall"] = MakeMaterial("Paredes creme do museu", new Color(0.88f, 0.85f, 0.74f));
        materials["museumFloor"] = MakeMetalMaterial("Madeira púrpura encerada do museu", new Color(0.24f, 0.11f, 0.27f));
        materials["museumFloor"].SetFloat("_Metallic", 0.12f);
        materials["museumFloor"].SetFloat("_Smoothness", 0.58f);
        materials["museumCeiling"] = MakeMaterial("Teto marfim do museu", new Color(0.95f, 0.93f, 0.81f));
        materials["museumTrim"] = MakeMetalMaterial("Molduras douradas do museu", new Color(0.84f, 0.75f, 0.53f));
        materials["museumArt"] = MakeMaterial("Telas ameixa da galeria", new Color(0.43f, 0.28f, 0.44f));
        materials["museumRope"] = MakeMaterial("Veludo vinho", new Color(0.44f, 0.17f, 0.14f));
    }

    private Material MakeMaterial(string materialName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material material = new Material(shader)
        {
            name = materialName,
            color = color
        };
        return material;
    }

    private Material MakeMetalMaterial(string materialName, Color color)
    {
        Material material = MakeMaterial(materialName, color);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0.62f);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.42f);
        return material;
    }

    private Material MakeEmissiveMaterial(string materialName, Color color)
    {
        Material material = MakeMaterial(materialName, color);
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.65f);
        }

        return material;
    }

    private void CreateGroundDetails()
    {
        // Piso contínuo até a borda do terreno: evita a faixa cinza ao redor do cenário.
        CreatePrimitive(
            "Pavimento do pátio",
            PrimitiveType.Cube,
            new Vector3(0f, 0.018f, 0f),
            new Vector3(60f, 0.02f, 60f),
            "asphalt",
            false,
            environmentRoot);
        for (int i = -3; i <= 3; i++)
        {
            CreatePrimitive(
                "Marca de pista",
                PrimitiveType.Cube,
                new Vector3(0f, 0.036f, i * 5f),
                new Vector3(0.12f, 0.008f, 2.3f),
                "yellow",
                false,
                environmentRoot);
        }

        // Lajes e remendos quebram a repetição visual do plano sem gerar obstáculos.
        Vector3[] patches =
        {
            new Vector3(-8f, 0.018f, -6f),
            new Vector3(8f, 0.018f, -8f),
            new Vector3(-9f, 0.018f, 4f),
            new Vector3(9f, 0.018f, 2f),
            new Vector3(-7f, 0.018f, 13f),
            new Vector3(8f, 0.018f, 13f),
            new Vector3(-22f, 0.018f, -18f),
            new Vector3(22f, 0.018f, -18f),
            new Vector3(-22f, 0.018f, 18f),
            new Vector3(22f, 0.018f, 18f)
        };
        for (int i = 0; i < patches.Length; i++)
            CreatePrimitive(
                "Remendo de concreto",
                PrimitiveType.Cube,
                new Vector3(patches[i].x, 0.036f, patches[i].z),
                new Vector3(3.4f, 0.008f, 2.4f),
                i % 2 == 0 ? "concrete" : "asphalt",
                false,
                environmentRoot);
    }

    private Transform CreateMirrorMuseum()
    {
        Transform room = new GameObject("Museu do Espelho").transform;
        CreatePrimitive(
            "Piso de madeira do museu",
            PrimitiveType.Cube,
            new Vector3(0f, 0.02f, 11f),
            new Vector3(32f, 0.16f, 30f),
            "museumFloor",
            true,
            room);
        CreatePrimitive(
            "Parede do fundo do museu — trecho esquerdo",
            PrimitiveType.Cube,
            new Vector3(-4f, 4f, 26.25f),
            new Vector3(24f, 8f, 0.5f),
            "museumWall",
            true,
            room);
        CreatePrimitive(
            "Parede do fundo do museu — trecho direito",
            PrimitiveType.Cube,
            new Vector3(13.5f, 4f, 26.25f),
            new Vector3(5f, 8f, 0.5f),
            "museumWall",
            true,
            room);
        CreatePrimitive("Parede frontal do museu", PrimitiveType.Cube, new Vector3(0f, 4f, -4.25f), new Vector3(32f, 8f, 0.5f), "museumWall", true, room);
        CreatePrimitive(
            "Parede esquerda do museu",
            PrimitiveType.Cube,
            new Vector3(-15.75f, 4f, 11f),
            new Vector3(0.5f, 8f, 31f),
            "museumWall",
            true,
            room);
        CreatePrimitive(
            "Parede direita do museu",
            PrimitiveType.Cube,
            new Vector3(15.75f, 4f, 11f),
            new Vector3(0.5f, 8f, 31f),
            "museumWall",
            true,
            room);
        CreatePrimitive("Teto alto do museu", PrimitiveType.Cube, new Vector3(0f, 8.2f, 11f), new Vector3(32f, 0.4f, 31f), "museumCeiling", false, room);
        CreatePrimitive(
            "Rodapé dourado do fundo — trecho esquerdo",
            PrimitiveType.Cube,
            new Vector3(-3.75f, 0.32f, 25.72f),
            new Vector3(23.5f, 0.18f, 0.12f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Rodapé dourado do fundo — trecho direito",
            PrimitiveType.Cube,
            new Vector3(13.25f, 0.32f, 25.72f),
            new Vector3(4.5f, 0.18f, 0.12f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Rodapé dourado da entrada da galeria",
            PrimitiveType.Cube,
            new Vector3(0f, 0.32f, -3.72f),
            new Vector3(31f, 0.18f, 0.12f),
            "museumTrim",
            false,
            room);
        // Moldura arquitetônica e painéis laterais dão contexto de galeria.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int exhibit = 0; exhibit < 4; exhibit++)
            {
                float exhibitZ = 0.5f + exhibit * 7.2f;
                CreatePrimitive(
                    "Moldura dourada da galeria",
                    PrimitiveType.Cube,
                    new Vector3(side * 15.42f, 4.15f, exhibitZ),
                    new Vector3(0.12f, 2.45f, 2.35f),
                    "museumTrim",
                    false,
                    room);
                CreatePrimitive(
                    "Obra abstrata da galeria",
                    PrimitiveType.Cube,
                    new Vector3(side * 15.32f, 4.15f, exhibitZ),
                    new Vector3(0.08f, 2.1f, 2f),
                    exhibit == 1 ? "mirrorTint" : "museumArt",
                    false,
                    room);
                CreatePrimitive(
                    "Filete superior da exposição",
                    PrimitiveType.Cube,
                    new Vector3(side * 15.38f, 5.48f, exhibitZ),
                    new Vector3(0.13f, 0.08f, 2.48f),
                    "museumTrim",
                    false,
                    room);
            }

            CreatePrimitive(
                "Faixa de bronze da parede",
                PrimitiveType.Cube,
                new Vector3(side * 15.42f, 0.35f, 11f),
                new Vector3(0.12f, 0.12f, 30f),
                "museumTrim",
                false,
                room);
        }

        CreatePrimitive(
            "Tapete de veludo da galeria",
            PrimitiveType.Cube,
            new Vector3(0f, 0.125f, 14.8f),
            new Vector3(5.4f, 0.045f, 17.5f),
            "museumRope",
            false,
            room);
        for (int edge = -1; edge <= 1; edge += 2)
        {
            CreatePrimitive(
                "Friso de latão no piso",
                PrimitiveType.Cube,
                new Vector3(edge * 2.75f, 0.112f, 14.8f),
                new Vector3(0.045f, 0.018f, 17.5f),
                "museumTrim",
                false,
                room);
        }

        CreatePrimitive(
            "Placa da sala dos reflexos",
            PrimitiveType.Cube,
            new Vector3(0f, 6.35f, 25.94f),
            new Vector3(8.4f, 1f, .12f),
            "museumArt",
            false,
            room);
        GameObject titleObject = new GameObject("Título da sala de exposição");
        titleObject.transform.SetParent(room, false);
        titleObject.transform.localPosition = new Vector3(0f, 6.35f, 25.87f);
        titleObject.transform.localRotation = Quaternion.identity;
        TextMeshPro title = titleObject.AddComponent<TextMeshPro>();
        title.font = A1ProjectFonts.Title;
        title.text = "SALA DOS REFLEXOS";
        title.fontSize = 1.2f;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(0.88f, 0.72f, 0.46f);
        title.enableWordWrapping = false;
        WorldSignText.Fit(title, new Vector2(8f, 0.7f));
        CreatePrimitive(
            "Painel dourado atrás do espelho",
            PrimitiveType.Cube,
            new Vector3(0f, 3.25f, 25.94f),
            new Vector3(5.8f, 4.7f, 0.08f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Rebaixo do painel do espelho",
            PrimitiveType.Cube,
            new Vector3(0f, 3.25f, 25.88f),
            new Vector3(5.4f, 4.3f, 0.08f),
            "museumWall",
            false,
            room);
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive(
                "Coluna decorativa do espelho",
                PrimitiveType.Cube,
                new Vector3(side * 4.3f, 3.8f, 25.82f),
                new Vector3(0.18f, 6.2f, 0.16f),
                "museumTrim",
                false,
                room);
            CreatePrimitive(
                "Arandela da sala dos reflexos",
                PrimitiveType.Sphere,
                new Vector3(side * 3.6f, 4.2f, 25.55f),
                new Vector3(0.32f, 0.48f, 0.2f),
                "museumTrim",
                false,
                room);
            GameObject sconce = new GameObject("Luz da parede do espelho");
            sconce.transform.SetParent(room, false);
            sconce.transform.localPosition = new Vector3(side * 3.6f, 4.2f, 25.45f);
            Light wallLight = sconce.AddComponent<Light>();
            wallLight.type = LightType.Point;
            wallLight.color = new Color(1f, 0.78f, 0.48f);
            wallLight.intensity = 2.2f;
            wallLight.range = 7f;
            wallLight.shadows = LightShadows.None;
        }

        // Cordões de veludo afastam o visitante da peça central.
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive(
                "Pedestal de proteção",
                PrimitiveType.Cylinder,
                new Vector3(side * 2.6f, 0.55f, 14.8f),
                new Vector3(0.22f, 0.55f, 0.22f),
                "museumTrim",
                false,
                room);
            CreatePrimitive("Topo do pedestal", PrimitiveType.Sphere, new Vector3(side * 2.6f, 1.12f, 14.8f), Vector3.one * 0.32f, "museumTrim", false, room);
        }

        CreatePrimitive(
            "Cordão de veludo da exposição",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.92f, 14.8f),
            new Vector3(0.06f, 1.3f, 0.06f),
            "museumRope",
            false,
            room).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        CreatePrimitive(
            "Pedestal da peça central",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.52f, 14.8f),
            new Vector3(0.56f, 0.52f, 0.56f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Fragmento refletivo em exposição",
            PrimitiveType.Sphere,
            new Vector3(0f, 1.25f, 14.8f),
            new Vector3(0.3f, 0.48f, 0.18f),
            "mirrorTint",
            false,
            room);
        Vector3[] lightPositions =
        {
            new Vector3(-7f, 6.8f, 1f),
            new Vector3(7f, 6.8f, 1f),
            new Vector3(-7f, 6.8f, 9f),
            new Vector3(7f, 6.8f, 9f),
            new Vector3(-7f, 6.8f, 17f),
            new Vector3(7f, 6.8f, 17f),
            new Vector3(-4f, 6.8f, 23f),
            new Vector3(4f, 6.8f, 23f)
        };
        foreach (Vector3 position in lightPositions)
        {
            GameObject lamp = new GameObject("Luz quente da galeria");
            lamp.transform.SetParent(room, false);
            lamp.transform.localPosition = position;
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.87f, 0.65f);
            light.intensity = 4.2f;
            light.range = 14f;
            light.shadows = LightShadows.None;
            CreatePrimitive(
                "Cúpula luminosa da galeria",
                PrimitiveType.Sphere,
                position + Vector3.down * 0.23f,
                new Vector3(0.55f, 0.22f, 0.55f),
                "museumTrim",
                false,
                room);
        }

        CreateMuseumSecurityStaff(room);
        CreateMuseumRearGallery(room);
        CreateMuseumRearDoor(room);
        CreateMuseumCatalog(room);
        room.gameObject.SetActive(false);
        return room;
    }

    private void CreateMuseumRearGallery(Transform room)
    {
        CreatePrimitive(
            "Piso da galeria dos fundos",
            PrimitiveType.Cube,
            new Vector3(0f, 0.02f, 41f),
            new Vector3(32f, 0.16f, 30f),
            "museumFloor",
            true,
            room);
        CreatePrimitive(
            "Parede do fundo da galeria posterior",
            PrimitiveType.Cube,
            new Vector3(0f, 4f, 56.25f),
            new Vector3(32f, 8f, 0.5f),
            "museumWall",
            true,
            room);
        CreatePrimitive(
            "Parede esquerda da galeria posterior",
            PrimitiveType.Cube,
            new Vector3(-15.75f, 4f, 41f),
            new Vector3(0.5f, 8f, 30f),
            "museumWall",
            true,
            room);
        CreatePrimitive(
            "Parede direita da galeria posterior",
            PrimitiveType.Cube,
            new Vector3(15.75f, 4f, 41f),
            new Vector3(0.5f, 8f, 30f),
            "museumWall",
            true,
            room);
        CreatePrimitive(
            "Teto da galeria posterior",
            PrimitiveType.Cube,
            new Vector3(0f, 8.2f, 41f),
            new Vector3(32f, 0.4f, 31f),
            "museumCeiling",
            false,
            room);
        for (int exhibit = 0; exhibit < 4; exhibit++)
        {
            float exhibitZ = 30.5f + exhibit * 7.2f;
            CreatePrimitive(
                "Moldura da galeria posterior",
                PrimitiveType.Cube,
                new Vector3(-15.42f, 4.15f, exhibitZ),
                new Vector3(0.12f, 2.45f, 2.35f),
                "museumTrim",
                false,
                room);
            CreatePrimitive(
                "Obra da galeria posterior",
                PrimitiveType.Cube,
                new Vector3(-15.32f, 4.15f, exhibitZ),
                new Vector3(0.08f, 2.1f, 2f),
                exhibit % 2 == 0 ? "museumArt" : "mirrorTint",
                false,
                room);
            CreatePrimitive(
                "Luz da galeria posterior",
                PrimitiveType.Sphere,
                new Vector3(-12.5f, 6.7f, exhibitZ),
                new Vector3(0.45f, 0.2f, 0.45f),
                "museumTrim",
                false,
                room);
        }

        CreatePrimitive(
            "Tapete da galeria posterior",
            PrimitiveType.Cube,
            new Vector3(0f, 0.125f, 41f),
            new Vector3(7f, 0.045f, 17.5f),
            "museumRope",
            false,
            room);
        for (int lightIndex = 0; lightIndex < 3; lightIndex++)
        {
            GameObject lightObject = new GameObject("Lustre da galeria posterior");
            lightObject.transform.SetParent(room, false);
            lightObject.transform.localPosition = new Vector3(0f, 6.8f, 33f + lightIndex * 8f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.87f, 0.68f);
            light.intensity = 4f;
            light.range = 13f;
            light.shadows = LightShadows.None;
        }
    }

    private void CreateMuseumRearDoor(Transform room)
    {
        const float doorCenterX = 9.5f;
        CreatePrimitive(
            "Batente esquerdo da porta do museu",
            PrimitiveType.Cube,
            new Vector3(7.9f, 1.7f, 25.98f),
            new Vector3(0.24f, 3.4f, 0.32f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Batente direito da porta do museu",
            PrimitiveType.Cube,
            new Vector3(11.1f, 1.7f, 25.98f),
            new Vector3(0.24f, 3.4f, 0.32f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Verga dourada da porta do museu",
            PrimitiveType.Cube,
            new Vector3(doorCenterX, 3.35f, 25.98f),
            new Vector3(3.4f, 0.3f, 0.32f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Placa da galeria posterior",
            PrimitiveType.Cube,
            new Vector3(doorCenterX, 3.95f, 25.86f),
            new Vector3(2.8f, 0.52f, 0.1f),
            "museumTrim",
            false,
            room);
        CreatePrimitive(
            "Fundo da placa da galeria",
            PrimitiveType.Cube,
            new Vector3(doorCenterX, 3.95f, 25.79f),
            new Vector3(2.58f, 0.34f, 0.05f),
            "museumArt",
            false,
            room);
        GameObject sign = new GameObject("Nome da galeria posterior");
        sign.transform.SetParent(room, false);
        sign.transform.localPosition = new Vector3(doorCenterX, 3.95f, 25.74f);
        sign.transform.localRotation = Quaternion.identity;
        TextMeshPro signText = sign.AddComponent<TextMeshPro>();
        signText.font = A1ProjectFonts.Title;
        signText.text = "GALERIA DO MUSEU";
        signText.fontSize = 0.28f;
        signText.alignment = TextAlignmentOptions.Center;
        signText.color = new Color(0.92f, 0.79f, 0.55f);
        signText.enableWordWrapping = false;
        WorldSignText.Fit(signText, new Vector2(2.4f, 0.26f));
        GameObject hinge = new GameObject("Porta para a galeria dos fundos");
        hinge.transform.SetParent(room, false);
        hinge.transform.localPosition = new Vector3(8.05f, 0.1f, 25.98f);
        hinge.AddComponent<A1Interactable>();
        hinge.AddComponent<MuseumDoor>();
        CreatePrimitive(
            "Folha da porta do museu",
            PrimitiveType.Cube,
            new Vector3(1.45f, 1.5f, 0f),
            new Vector3(2.9f, 3f, 0.14f),
            "museumArt",
            true,
            hinge.transform);
        CreatePrimitive(
            "Friso dourado da porta",
            PrimitiveType.Cube,
            new Vector3(1.45f, 1.5f, -0.08f),
            new Vector3(0.12f, 2.8f, 0.025f),
            "museumTrim",
            false,
            hinge.transform);
        CreatePrimitive(
            "Maçaneta da porta do museu",
            PrimitiveType.Sphere,
            new Vector3(2.62f, 1.45f, -0.11f),
            Vector3.one * 0.13f,
            "museumTrim",
            false,
            hinge.transform);
    }

    private void CreateMuseumSecurityStaff(Transform room)
    {
        GameObject first = CreateMuseumSecurityGuard(
            room,
            "Segurança do museu — entrada",
            new Vector3(-10.5f, 1.1f, 2.6f),
            35f,
            "Ethan, a equipe está procurando você. A sala dos reflexos foi fechada depois que perceberam o desaparecimento de uma peça.");
        GameObject second = CreateMuseumSecurityGuard(
            room,
            "Segurança do museu — galeria",
            new Vector3(10.5f, 1.1f, 16.4f),
            210f,
            "Ethan, deixei o registro da ocorrência perto do catálogo. Se encontrar algo fora do lugar, me avise antes de encerrar o turno.");
        Transform playerVisual = FindPlayerVisual();
        DressMuseumGuard(first, playerVisual, new Color(1f, 0.22f, 0.58f));
        DressMuseumGuard(second, playerVisual, new Color(1f, 0.42f, 0.12f));
        AddMuseumPatrol(
            first,
            new Vector3[] { new Vector3(-10.5f, 1.1f, 2.6f), new Vector3(-10.5f, 1.1f, 9f), new Vector3(-7.5f, 1.1f, 12f), new Vector3(-7.5f, 1.1f, 4f) });
        AddMuseumPatrol(
            second,
            new Vector3[] { new Vector3(10.5f, 1.1f, 16.4f), new Vector3(10.5f, 1.1f, 10f), new Vector3(7.5f, 1.1f, 6f), new Vector3(7.5f, 1.1f, 14f) });
    }

    private GameObject CreateMuseumSecurityGuard(Transform room, string objectName, Vector3 position, float facing, string dialogue)
    {
        GameObject guard = CreatePrimitive(objectName, PrimitiveType.Capsule, position, Vector3.one, "dark", true, room);
        guard.transform.localRotation = Quaternion.Euler(0f, facing, 0f);
        A1Interactable interaction = guard.AddComponent<A1Interactable>();
        interaction.isNPCDialogue = true;
        interaction.npcName = "Segurança do museu";
        interaction.npcDialogue = dialogue;
        return guard;
    }

    private static Transform FindPlayerVisual()
    {
        A1PlayerController player = FindObjectOfType<A1PlayerController>();
        if (player == null)
            return null;
        foreach (Transform child in player.transform)
        {
            if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                return child;
        }

        return null;
    }

    private void DressMuseumGuard(GameObject guard, Transform playerVisual, Color tint)
    {
        MeshRenderer placeholder = guard.GetComponent<MeshRenderer>();
        if (playerVisual == null)
        {
            CreatePrimitive(
                "Boné do segurança",
                PrimitiveType.Cube,
                new Vector3(0f, 1.78f, 0f),
                new Vector3(0.48f, 0.12f, 0.48f),
                "dark",
                false,
                guard.transform);
            return;
        }

        if (placeholder != null)
            placeholder.enabled = false;
        GameObject visual = Instantiate(playerVisual.gameObject, guard.transform);
        visual.name = "Modelo do segurança";
        visual.transform.localPosition = playerVisual.localPosition;
        visual.transform.localRotation = playerVisual.localRotation;
        visual.transform.localScale = playerVisual.localScale;
        A1PlayerController playerController = playerVisual.GetComponentInParent<A1PlayerController>();
        if (playerController != null)
        {
            Renderer[] sourceRenderers = playerController.GetComponentsInChildren<Renderer>(true);
            float sourceBottom = float.PositiveInfinity;
            foreach (Renderer sourceRenderer in sourceRenderers)
                if (sourceRenderer.enabled)
                    sourceBottom = Mathf.Min(sourceBottom, sourceRenderer.bounds.min.y);
            if (!float.IsInfinity(sourceBottom))
            {
                float bottomRelativeToPlayer = sourceBottom - playerController.transform.position.y;
                Vector3 visualPosition = visual.transform.localPosition;
                visualPosition.y += 0.1f - guard.transform.position.y - bottomRelativeToPlayer;
                visual.transform.localPosition = visualPosition;
            }
        }

        Animator sourceAnimator = playerController != null ? playerController.GetComponent<Animator>() : null;
        if (sourceAnimator != null)
        {
            Animator guardAnimator = guard.AddComponent<Animator>();
            guardAnimator.avatar = sourceAnimator.avatar;
            guardAnimator.runtimeAnimatorController = sourceAnimator.runtimeAnimatorController;
            guardAnimator.applyRootMotion = false;
            guardAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        foreach (Collider visualCollider in visual.GetComponentsInChildren<Collider>(true))
            visualCollider.enabled = false;
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", tint);
            properties.SetColor("_Color", tint);
            renderer.SetPropertyBlock(properties);
        }

        CreatePrimitive(
            "Distintivo do museu",
            PrimitiveType.Cube,
            new Vector3(0f, 1.2f, 0.22f),
            new Vector3(0.13f, 0.18f, 0.04f),
            "museumTrim",
            false,
            guard.transform);
    }

    private static void AddMuseumPatrol(GameObject guard, Vector3[] route)
    {
        MuseumGuardPatrol patrol = guard.AddComponent<MuseumGuardPatrol>();
        patrol.SetRoute(route);
    }

    private void CreateFactory()
    {
        // Galpão fechado por paredes, com portão bloqueado até encontrar a chave.
        Vector3 center = new Vector3(-12f, 0f, 13f);
        CreatePrimitive(
            "Piso do galpão",
            PrimitiveType.Cube,
            center + new Vector3(0f, 0.12f, 0f),
            new Vector3(9.7f, 0.18f, 8.7f),
            "concrete",
            true,
            environmentRoot);
        CreatePrimitive(
            "Parede esquerda do galpão",
            PrimitiveType.Cube,
            center + new Vector3(-4.9f, 2.5f, 0f),
            new Vector3(0.2f, 5f, 9f),
            "brick",
            true,
            environmentRoot);
        CreatePrimitive(
            "Parede direita do galpão",
            PrimitiveType.Cube,
            center + new Vector3(4.9f, 2.5f, 0f),
            new Vector3(0.2f, 5f, 9f),
            "brick",
            true,
            environmentRoot);
        CreatePrimitive(
            "Parede dos fundos do galpão",
            PrimitiveType.Cube,
            center + new Vector3(0f, 2.5f, 4.4f),
            new Vector3(10f, 5f, 0.2f),
            "brick",
            true,
            environmentRoot);
        CreatePrimitive(
            "Fachada esquerda",
            PrimitiveType.Cube,
            center + new Vector3(-3.45f, 2.5f, -4.4f),
            new Vector3(3.1f, 5f, 0.2f),
            "dark",
            true,
            environmentRoot);
        CreatePrimitive(
            "Fachada direita",
            PrimitiveType.Cube,
            center + new Vector3(3.45f, 2.5f, -4.4f),
            new Vector3(3.1f, 5f, 0.2f),
            "dark",
            true,
            environmentRoot);
        CreatePrimitive(
            "Batente esquerdo",
            PrimitiveType.Cube,
            center + new Vector3(-2.05f, 1.55f, -4.4f),
            new Vector3(0.35f, 3.1f, 0.38f),
            "rust",
            true,
            environmentRoot);
        CreatePrimitive(
            "Batente direito",
            PrimitiveType.Cube,
            center + new Vector3(2.05f, 1.55f, -4.4f),
            new Vector3(0.35f, 3.1f, 0.38f),
            "rust",
            true,
            environmentRoot);
        CreatePrimitive(
            "Viga do portão",
            PrimitiveType.Cube,
            center + new Vector3(0f, 3.15f, -4.4f),
            new Vector3(4.4f, 0.35f, 0.38f),
            "rust",
            true,
            environmentRoot);
        A1WarehouseDoor[] doorLeaves = new A1WarehouseDoor[2];
        for (int side = 0; side < 2; side++)
        {
            float direction = side == 0 ? 1f : -1f;
            GameObject hinge = new GameObject(side == 0 ? "Dobradiça esquerda do portão" : "Dobradiça direita do portão");
            hinge.transform.SetParent(environmentRoot, false);
            hinge.transform.localPosition = center + new Vector3(direction * 1.875f, 0f, -4.4f);
            CreatePrimitive(
                side == 0 ? "Folha esquerda da porta" : "Folha direita da porta",
                PrimitiveType.Cube,
                new Vector3(-direction * 0.925f, 1.5f, 0f),
                new Vector3(1.85f, 2.9f, 0.22f),
                "steel",
                true,
                hinge.transform);
            A1WarehouseDoor door = hinge.AddComponent<A1WarehouseDoor>();
            door.ConfigureLeaf(direction);
            hinge.AddComponent<A1Interactable>();
            doorLeaves[side] = door;
        }

        doorLeaves[0].SetPartner(doorLeaves[1]);
        CreatePrimitive(
            "Telhado do galpão",
            PrimitiveType.Cube,
            center + new Vector3(0f, 5.18f, 0f),
            new Vector3(10.8f, 0.35f, 9.8f),
            "dark",
            true,
            environmentRoot);
        // Placa com tipografia de mundo para dar identidade ao local.
        CreatePrimitive(
            "Placa da fábrica",
            PrimitiveType.Cube,
            center + new Vector3(0f, 4.05f, -4.56f),
            new Vector3(5.2f, 0.9f, 0.12f),
            "dark",
            false,
            environmentRoot);
        GameObject sign = new GameObject("Letreiro — Fábrica Aurora");
        sign.transform.SetParent(environmentRoot, false);
        sign.transform.localPosition = center + new Vector3(0f, 4.05f, -4.64f);
        TextMeshPro text = sign.AddComponent<TextMeshPro>();
        text.font = A1ProjectFonts.Display;
        text.text = "FÁBRICA AURORA  ·  SETOR 04";
        text.fontSize = 2.8f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.91f, 0.72f, 0.38f);
        text.enableWordWrapping = false;
        WorldSignText.Fit(text, new Vector2(4.8f, 0.65f));
        text.transform.localRotation = Quaternion.identity;
        Vector3 mirrorCenter = center + new Vector3(-2.9f, 1.65f, 4.12f);
        Transform mirrorRoot = new GameObject("Espelho antigo da fábrica").transform;
        mirrorRoot.SetParent(environmentRoot, false);
        mirrorRoot.localPosition = mirrorCenter;
        CreatePrimitive(
            "Base escura da moldura do espelho",
            PrimitiveType.Cube,
            new Vector3(0f, 0f, 0.13f),
            new Vector3(1.9f, 2.42f, 0.2f),
            "mirrorFrame",
            false,
            mirrorRoot);
        CreatePrimitive(
            "Ornamento superior do espelho",
            PrimitiveType.Sphere,
            new Vector3(0f, 1.65f, -0.04f),
            Vector3.one * 0.18f,
            "mirrorFrame",
            false,
            mirrorRoot);
        CreatePrimitive(
            "Superfície prateada do espelho",
            PrimitiveType.Cube,
            new Vector3(0f, 0f, -0.07f),
            new Vector3(1.58f, 2.04f, 0.055f),
            "mirror",
            false,
            mirrorRoot);
        CreateMirrorFacet(
            "Reflexo amplo no vidro",
            mirrorRoot,
            new Vector3(0f, 0f, -0.105f),
            new[] { new Vector2(-0.66f, 0.98f), new Vector2(-0.24f, 0.96f), new Vector2(-0.02f, -0.18f), new Vector2(-0.4f, -0.36f) },
            "mirrorSheen");
        CreateMirrorFacet(
            "Reflexo azulado no vidro",
            mirrorRoot,
            new Vector3(0f, 0f, -0.106f),
            new[] { new Vector2(0.3f, 0.52f), new Vector2(0.66f, 0.68f), new Vector2(0.76f, -0.42f), new Vector2(0.48f, -0.62f) },
            "mirrorTint");
        for (int xSide = -1; xSide <= 1; xSide += 2)
            for (int ySide = -1; ySide <= 1; ySide += 2)
            {
                GameObject engraving = CreatePrimitive(
                    "Gravação facetada do espelho",
                    PrimitiveType.Cube,
                    new Vector3(xSide * 0.57f, ySide * 0.78f, -0.102f),
                    new Vector3(0.09f, 0.09f, 0.012f),
                    "mirrorFrame",
                    false,
                    mirrorRoot);
                engraving.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

        CreatePrimitive(
            "Plaqueta inferior do espelho",
            PrimitiveType.Cube,
            new Vector3(0f, -1.34f, -0.02f),
            new Vector3(0.78f, 0.22f, 0.1f),
            "mirrorFrame",
            false,
            mirrorRoot);
        GameObject mirrorLabel = new GameObject("Inscrição do espelho");
        mirrorLabel.transform.SetParent(mirrorRoot, false);
        mirrorLabel.transform.localPosition = new Vector3(0f, -1.34f, -0.08f);
        mirrorLabel.transform.localRotation = Quaternion.identity;
        TextMeshPro inscription = mirrorLabel.AddComponent<TextMeshPro>();
        inscription.font = A1ProjectFonts.Handwriting;
        inscription.text = "AURORA";
        inscription.fontSize = 2.1f;
        inscription.fontStyle = FontStyles.Bold;
        inscription.alignment = TextAlignmentOptions.Center;
        inscription.color = new Color(0.96f, 0.79f, 0.48f);
        inscription.enableWordWrapping = false;
        WorldSignText.Fit(inscription, new Vector2(0.66f, 0.16f));
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive(
                "Pino decorativo do espelho",
                PrimitiveType.Sphere,
                new Vector3(side * 0.82f, 0.96f, -0.07f),
                Vector3.one * 0.11f,
                "mirrorFrame",
                false,
                mirrorRoot);
            CreatePrimitive(
                "Pino decorativo do espelho",
                PrimitiveType.Sphere,
                new Vector3(side * 0.82f, -0.96f, -0.07f),
                Vector3.one * 0.11f,
                "mirrorFrame",
                false,
                mirrorRoot);
        }

        GameObject portal = new GameObject("Interação do espelho");
        portal.transform.SetParent(environmentRoot, false);
        portal.transform.localPosition = mirrorCenter + new Vector3(0f, 0f, -1.55f);
        BoxCollider portalZone = portal.AddComponent<BoxCollider>();
        portalZone.isTrigger = true;
        portalZone.size = new Vector3(1.9f, 2.6f, 1.6f);
        A1Interactable mirrorInteraction = portal.AddComponent<A1Interactable>();
        GameObject playerObject = GameObject.Find("Player");
        mirrorInteraction.ConfigureMirrorTransition(playerObject != null ? playerObject.transform : null, Camera.main, environmentRoot, mirrorRoot, museumRoot);
    }

    private void CreateMuseumCatalog(Transform room)
    {
        Vector3 plaquePosition = new Vector3(3.4f, 1.55f, 25.82f);
        CreatePrimitive("Moldura do catálogo final", PrimitiveType.Cube, plaquePosition, new Vector3(1.08f, 1.3f, 0.14f), "museumTrim", false, room);
        CreatePrimitive(
            "Placa do catálogo final",
            PrimitiveType.Cube,
            plaquePosition + new Vector3(0f, 0f, -0.085f),
            new Vector3(0.88f, 1.1f, 0.045f),
            "museumWall",
            false,
            room);
        GameObject caption = new GameObject("Legenda do catálogo final");
        caption.transform.SetParent(room, false);
        caption.transform.localPosition = plaquePosition + new Vector3(0f, 0f, -0.12f);
        caption.transform.localRotation = Quaternion.identity;
        TextMeshPro captionText = caption.AddComponent<TextMeshPro>();
        captionText.font = A1ProjectFonts.Handwriting;
        captionText.text = "O OUTRO LADO\nCATÁLOGO  ·  1894";
        captionText.fontSize = 0.33f;
        captionText.alignment = TextAlignmentOptions.Center;
        captionText.color = new Color(0.22f, 0.16f, 0.09f);
        captionText.enableWordWrapping = false;
        WorldSignText.Fit(captionText, new Vector2(0.78f, 0.72f));
        GameObject interaction = new GameObject("Interação do catálogo do museu");
        interaction.transform.SetParent(room, false);
        interaction.transform.localPosition = new Vector3(3.4f, 1.5f, 24.9f);
        BoxCollider trigger = interaction.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1.8f, 2f, 2f);
        A1Interactable epilogue = interaction.AddComponent<A1Interactable>();
        epilogue.journalTitle = "CATÁLOGO DA SALA DOS REFLEXOS";
        epilogue.journalContent = "Registro de aquisição — 1894\n\n" + "A peça foi encontrada entre os escombros da Fábrica Aurora. Não há reflexo " + "reconhecível no vidro: quem olha vê um lugar diferente, sempre iluminado, " + "e uma figura dourada onde deveria estar seu próprio rosto.\n\n" + "Última anotação do arquivista: a fábrica não foi construída ao redor do espelho. " + "Foi o espelho que escolheu a fábrica.";
        epilogue.isMuseumEpilogue = true;
        epilogue.promptOverride = "LER CATÁLOGO";
    }

    private void CreatePerimeter()
    {
        const float wallCenterHeight = 4f;
        const float wallHeight = 8f;
        const float wallLength = 58f;
        const float wallOffset = 29f;
        // Paredes contínuas de chapa fazem o cenário parecer um galpão fechado.
        CreatePrimitive(
            "Parede metálica norte",
            PrimitiveType.Cube,
            new Vector3(0f, wallCenterHeight, wallOffset),
            new Vector3(wallLength, wallHeight, 0.5f),
            "steel",
            true,
            environmentRoot);
        CreatePrimitive(
            "Parede metálica sul",
            PrimitiveType.Cube,
            new Vector3(0f, wallCenterHeight, -wallOffset),
            new Vector3(wallLength, wallHeight, 0.5f),
            "steel",
            true,
            environmentRoot);
        CreatePrimitive(
            "Parede metálica oeste",
            PrimitiveType.Cube,
            new Vector3(-wallOffset, wallCenterHeight, 0f),
            new Vector3(0.5f, wallHeight, wallLength),
            "steel",
            true,
            environmentRoot);
        CreatePrimitive(
            "Parede metálica leste",
            PrimitiveType.Cube,
            new Vector3(wallOffset, wallCenterHeight, 0f),
            new Vector3(0.5f, wallHeight, wallLength),
            "steel",
            true,
            environmentRoot);
        // Nervuras verticais e pilares dão relevo às chapas e reforçam a estrutura.
        for (int coordinate = -28; coordinate <= 28; coordinate += 2)
        {
            string panelMaterial = coordinate % 4 == 0 ? "steelAlt" : "steelRib";
            CreatePrimitive(
                "Nervura da parede norte",
                PrimitiveType.Cube,
                new Vector3(coordinate, wallCenterHeight, wallOffset - 0.3f),
                new Vector3(0.08f, 7.7f, 0.08f),
                "steelRib",
                false,
                environmentRoot);
            CreatePrimitive(
                "Nervura da parede sul",
                PrimitiveType.Cube,
                new Vector3(coordinate, wallCenterHeight, -wallOffset + 0.3f),
                new Vector3(0.08f, 7.7f, 0.08f),
                panelMaterial,
                false,
                environmentRoot);
            CreatePrimitive(
                "Nervura da parede oeste",
                PrimitiveType.Cube,
                new Vector3(-wallOffset + 0.3f, wallCenterHeight, coordinate),
                new Vector3(0.08f, 7.7f, 0.08f),
                panelMaterial,
                false,
                environmentRoot);
            CreatePrimitive(
                "Nervura da parede leste",
                PrimitiveType.Cube,
                new Vector3(wallOffset - 0.3f, wallCenterHeight, coordinate),
                new Vector3(0.08f, 7.7f, 0.08f),
                "steelRib",
                false,
                environmentRoot);
        }

        for (int coordinate = -28; coordinate <= 28; coordinate += 6)
        {
            CreatePrimitive(
                "Pilar estrutural",
                PrimitiveType.Cube,
                new Vector3(coordinate, wallCenterHeight, wallOffset - 0.42f),
                new Vector3(0.26f, wallHeight, 0.35f),
                "dark",
                true,
                environmentRoot);
            CreatePrimitive(
                "Pilar estrutural",
                PrimitiveType.Cube,
                new Vector3(coordinate, wallCenterHeight, -wallOffset + 0.42f),
                new Vector3(0.26f, wallHeight, 0.35f),
                "dark",
                true,
                environmentRoot);
            CreatePrimitive(
                "Pilar estrutural",
                PrimitiveType.Cube,
                new Vector3(-wallOffset + 0.42f, wallCenterHeight, coordinate),
                new Vector3(0.35f, wallHeight, 0.26f),
                "dark",
                true,
                environmentRoot);
            CreatePrimitive(
                "Pilar estrutural",
                PrimitiveType.Cube,
                new Vector3(wallOffset - 0.42f, wallCenterHeight, coordinate),
                new Vector3(0.35f, wallHeight, 0.26f),
                "dark",
                true,
                environmentRoot);
        }

        // Travessas superiores e rodapé amarelo de segurança em todo o perímetro.
        CreatePrimitive(
            "Viga superior norte",
            PrimitiveType.Cube,
            new Vector3(0f, 8.05f, wallOffset - 0.1f),
            new Vector3(59f, 0.3f, 0.7f),
            "dark",
            true,
            environmentRoot);
        CreatePrimitive(
            "Viga superior sul",
            PrimitiveType.Cube,
            new Vector3(0f, 8.05f, -wallOffset + 0.1f),
            new Vector3(59f, 0.3f, 0.7f),
            "dark",
            true,
            environmentRoot);
        CreatePrimitive(
            "Viga superior oeste",
            PrimitiveType.Cube,
            new Vector3(-wallOffset + 0.1f, 8.05f, 0f),
            new Vector3(0.7f, 0.3f, 59f),
            "dark",
            true,
            environmentRoot);
        CreatePrimitive(
            "Viga superior leste",
            PrimitiveType.Cube,
            new Vector3(wallOffset - 0.1f, 8.05f, 0f),
            new Vector3(0.7f, 0.3f, 59f),
            "dark",
            true,
            environmentRoot);
        CreatePrimitive(
            "Faixa de segurança norte",
            PrimitiveType.Cube,
            new Vector3(0f, 0.28f, wallOffset - 0.3f),
            new Vector3(57f, 0.18f, 0.035f),
            "yellow",
            false,
            environmentRoot);
        CreatePrimitive(
            "Faixa de segurança sul",
            PrimitiveType.Cube,
            new Vector3(0f, 0.28f, -wallOffset + 0.3f),
            new Vector3(57f, 0.18f, 0.035f),
            "yellow",
            false,
            environmentRoot);
        CreatePrimitive(
            "Faixa de segurança oeste",
            PrimitiveType.Cube,
            new Vector3(-wallOffset + 0.3f, 0.28f, 0f),
            new Vector3(0.035f, 0.18f, 57f),
            "yellow",
            false,
            environmentRoot);
        CreatePrimitive(
            "Faixa de segurança leste",
            PrimitiveType.Cube,
            new Vector3(wallOffset - 0.3f, 0.28f, 0f),
            new Vector3(0.035f, 0.18f, 57f),
            "yellow",
            false,
            environmentRoot);
    }

    private static void RemoveOldFloatingDecorations(Transform root)
    {
        string[] obsoleteNames =
        {
            "Reflexo diagonal do espelho",
            "Reflexo suave do espelho",
            "Moldura dourada superior",
            "Moldura dourada inferior",
            "Moldura dourada esquerda",
            "Moldura dourada direita",
            "Arco esquerdo do espelho",
            "Arco direito do espelho",
            "Tubo de aço no chão"
        };
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Ripa do caixote" && child.localPosition.sqrMagnitude > 2.25f)
            {
                Destroy(child.gameObject);
                continue;
            }

            for (int i = 0; i < obsoleteNames.Length; i++)
            {
                if (child.name == obsoleteNames[i])
                {
                    Destroy(child.gameObject);
                    break;
                }
            }
        }
    }

    private void CreateYardProps()
    {
        // Caixotes e tambores ficam nas laterais; o centro permanece livre para combate.
        Vector3[] cratePositions =
        {
            new Vector3(-8f, 0.55f, -8f),
            new Vector3(-9.1f, 0.55f, -8.2f),
            new Vector3(8.5f, 0.55f, -7f),
            new Vector3(9.5f, 0.55f, -7f),
            new Vector3(8f, 0.55f, 12f),
            new Vector3(10f, 0.55f, 12.5f),
            new Vector3(-7f, 0.55f, 8f),
            new Vector3(-22f, 0.55f, -18f),
            new Vector3(-23.2f, 0.55f, -18.2f),
            new Vector3(22f, 0.55f, 17f),
            new Vector3(23.1f, 0.55f, 17.2f),
            new Vector3(-21f, 0.55f, 19f)
        };
        for (int i = 0; i < cratePositions.Length; i++)
            CreateCrate(cratePositions[i], i % 3 == 0);
        Vector3[] barrelPositions =
        {
            new Vector3(-6.5f, 0f, 11f),
            new Vector3(-7.6f, 0f, 10.5f),
            new Vector3(11f, 0f, -3.5f),
            new Vector3(12f, 0f, -4f),
            new Vector3(-12.5f, 0f, 2.5f),
            new Vector3(21f, 0f, 8f),
            new Vector3(-23f, 0f, -6f),
            new Vector3(-20f, 0f, 20f)
        };
        foreach (Vector3 position in barrelPositions)
            CreateBarrel(position);
        Vector3[] lampPositions =
        {
            new Vector3(-5.2f, 0f, -12f),
            new Vector3(5.2f, 0f, -12f),
            new Vector3(-5.2f, 0f, 8f),
            new Vector3(5.2f, 0f, 8f),
            new Vector3(14f, 0f, 14f),
            new Vector3(-22f, 0f, 0f),
            new Vector3(22f, 0f, 2f),
            new Vector3(0f, 0f, 23f)
        };
        foreach (Vector3 position in lampPositions)
            CreateLamp(position);
        // Sinalização amarela nos cantos do pátio.
        CreatePrimitive(
            "Pintura de segurança",
            PrimitiveType.Cube,
            new Vector3(-5f, 0.035f, 15.5f),
            new Vector3(2.4f, 0.02f, 0.18f),
            "yellow",
            false,
            environmentRoot);
        CreatePrimitive(
            "Pintura de segurança",
            PrimitiveType.Cube,
            new Vector3(5f, 0.035f, 15.5f),
            new Vector3(2.4f, 0.02f, 0.18f),
            "yellow",
            false,
            environmentRoot);
    }

    private void CreateCrate(Vector3 position, bool stacked)
    {
        GameObject crate = CreatePrimitive("Caixote de carga", PrimitiveType.Cube, position, new Vector3(1.1f, 1.1f, 1.1f), "wood", true, environmentRoot);
        crate.transform.rotation = Quaternion.Euler(0f, Random.Range(-8f, 8f), 0f);
        for (int i = -1; i <= 1; i++)
            CreatePrimitive(
                "Ripa do caixote",
                PrimitiveType.Cube,
                new Vector3(i * 0.3f, 0f, -0.56f),
                new Vector3(0.12f, 0.92f, 0.035f),
                i == 0 ? "yellow" : "cream",
                false,
                crate.transform);
        if (stacked)
            CreatePrimitive(
                "Caixote empilhado",
                PrimitiveType.Cube,
                position + new Vector3(0f, 1.05f, 0f),
                new Vector3(0.9f, 0.9f, 0.9f),
                "wood",
                true,
                environmentRoot);
    }

    private void CreateBarrel(Vector3 position)
    {
        GameObject barrel = CreatePrimitive(
            "Tambor de óleo",
            PrimitiveType.Cylinder,
            position + Vector3.up * 0.6f,
            new Vector3(0.7f, 0.6f, 0.7f),
            "rust",
            true,
            environmentRoot);
        for (int y = 0; y < 2; y++)
            CreatePrimitive(
                "Aro do tambor",
                PrimitiveType.Cylinder,
                position + Vector3.up * (0.35f + y * 0.5f),
                new Vector3(0.73f, 0.035f, 0.73f),
                "dark",
                false,
                barrel.transform);
    }

    private GameObject CreateMirrorFacet(string objectName, Transform parent, Vector3 position, Vector2[] corners, string materialKey)
    {
        GameObject facet = new GameObject(objectName);
        facet.transform.SetParent(parent, false);
        facet.transform.localPosition = position;
        Mesh mesh = new Mesh
        {
            name = objectName + " Mesh"
        };
        Vector3[] vertices = new Vector3[corners.Length];
        Vector2[] uv = new Vector2[corners.Length];
        for (int i = 0; i < corners.Length; i++)
        {
            vertices[i] = new Vector3(corners[i].x, corners[i].y, 0f);
            uv[i] = new Vector2((corners[i].x + 1f) * 0.5f, (corners[i].y + 1f) * 0.5f);
        }

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = new[]
        {
            0,
            1,
            2,
            0,
            2,
            3
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        MeshFilter filter = facet.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = facet.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = materials[materialKey];
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return facet;
    }

    private void CreateLamp(Vector3 position)
    {
        CreatePrimitive(
            "Base do poste",
            PrimitiveType.Cylinder,
            position + Vector3.up * 0.18f,
            new Vector3(0.48f, 0.18f, 0.48f),
            "dark",
            false,
            environmentRoot);
        CreatePrimitive(
            "Poste de iluminação",
            PrimitiveType.Cylinder,
            position + Vector3.up * 2.2f,
            new Vector3(0.11f, 2.1f, 0.11f),
            "dark",
            false,
            environmentRoot);
        GameObject lamp = CreatePrimitive(
            "Luminária",
            PrimitiveType.Cube,
            position + new Vector3(0f, 4.25f, 0f),
            new Vector3(0.68f, 0.18f, 0.38f),
            "yellow",
            false,
            environmentRoot);
        Light light = lamp.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.68f, 0.34f);
        light.intensity = 1.1f;
        light.range = 6f;
        light.shadows = LightShadows.None;
    }

    private void DressThrowable()
    {
        GameObject item = GameObject.FindGameObjectWithTag("Throwable");
        if (item == null)
            return;
        // Coloca o objeto no pátio, ao alcance inicial, e usa o cubo original como colisor.
        item.transform.position = new Vector3(2.2f, 0.25f, 1.8f);
        item.transform.rotation = Quaternion.Euler(0f, 24f, 0f);
        item.transform.localScale = Vector3.one;
        Renderer originalRenderer = item.GetComponent<Renderer>();
        if (originalRenderer != null)
            originalRenderer.enabled = false;
        BoxCollider box = item.GetComponent<BoxCollider>();
        if (box == null)
            box = item.AddComponent<BoxCollider>();
        Collider[] itemColliders = item.GetComponents<Collider>();
        foreach (Collider itemCollider in itemColliders)
            if (itemCollider != box)
                itemCollider.enabled = false;
        if (box != null)
        {
            box.enabled = true;
            box.size = new Vector3(0.82f, 0.5f, 0.62f);
            box.center = new Vector3(0f, 0.04f, 0f);
        }

        Rigidbody body = item.GetComponent<Rigidbody>();
        if (body == null)
            body = item.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Transform model = item.transform.Find("ModeloCaixaFerramentas");
        if (model != null)
            return;
        model = new GameObject("ModeloCaixaFerramentas").transform;
        model.SetParent(item.transform, false);
        CreatePrimitive("Corpo da caixa", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.82f, 0.48f, 0.62f), "rust", false, model);
        CreatePrimitive("Tampa", PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(0.86f, 0.08f, 0.66f), "dark", false, model);
        CreatePrimitive("Faixa frontal", PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.318f), new Vector3(0.72f, 0.12f, 0.025f), "yellow", false, model);
        CreatePrimitive("Fecho", PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.34f), new Vector3(0.15f, 0.14f, 0.05f), "cream", false, model);
        CreatePrimitive("Alça", PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), new Vector3(0.42f, 0.07f, 0.12f), "dark", false, model);
    }

    private void DressJournal()
    {
        GameObject journal = GameObject.Find("InteractionsTest");
        if (journal == null)
            return;
        // O registro fica no primeiro caixote do caminho, perto do ponto inicial.
        CreatePrimitive(
            "Caixote do posto de controle",
            PrimitiveType.Cube,
            new Vector3(16f, 0.55f, -16.67f),
            new Vector3(1.1f, 1.1f, 1.1f),
            "wood",
            true,
            environmentRoot);
        journal.transform.position = new Vector3(24f, 1.69f, -25f);
        journal.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
        journal.transform.localScale = Vector3.one;
        A1Interactable journalContent = journal.GetComponent<A1Interactable>();
        if (journalContent != null)
        {
            journalContent.journalTitle = "REGISTRO DO TURNO NOTURNO";
            journalContent.journalContent = "12 de outubro — Fábrica Aurora\n\n" + "As câmeras foram religadas depois do acidente. Se virem alguém, os guardas " + "vão direto para o pátio. Deixei um bilhete sobre uma das caixas de carga, " + "perto das docas.\n\n" + "O vigia que carrega a chave não abandona a ronda. Derrubá-lo é a única forma " + "de abrir o galpão. O espelho antigo está lá dentro. Não parece refletir a fábrica.";
        }

        Renderer originalRenderer = journal.GetComponent<Renderer>();
        if (originalRenderer != null)
            originalRenderer.enabled = false;
        BoxCollider interactionCollider = journal.GetComponent<BoxCollider>();
        if (interactionCollider != null)
        {
            interactionCollider.size = new Vector3(0.66f, 0.14f, 0.48f);
            interactionCollider.center = Vector3.zero;
        }

        Transform model = journal.transform.Find("ModeloJornal");
        if (model != null)
            return;
        model = new GameObject("ModeloJornal").transform;
        model.SetParent(journal.transform, false);
        CreatePrimitive("Miolo de páginas", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.64f, 0.11f, 0.46f), "paper", false, model);
        CreatePrimitive("Capa do registro", PrimitiveType.Cube, new Vector3(0f, 0.065f, 0f), new Vector3(0.68f, 0.035f, 0.5f), "teal", false, model);
        CreatePrimitive(
            "Faixa lateral da capa",
            PrimitiveType.Cube,
            new Vector3(-0.29f, 0.086f, 0f),
            new Vector3(0.055f, 0.012f, 0.5f),
            "rust",
            false,
            model);
        GameObject title = new GameObject("Título da capa");
        title.transform.SetParent(model, false);
        title.transform.localPosition = new Vector3(0.015f, 0.087f, 0f);
        title.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        TextMeshPro text = title.AddComponent<TextMeshPro>();
        text.font = A1ProjectFonts.Display;
        text.text = "REGISTRO";
        text.fontSize = 2.4f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.88f, 0.76f, 0.54f);
        text.enableWordWrapping = false;
        WorldSignText.Fit(text, new Vector2(0.48f, 0.24f));
    }

    private GameObject CreatePrimitive(string objectName, PrimitiveType type, Vector3 position, Vector3 scale, string materialKey, bool solid, Transform parent)
    {
        GameObject instance = GameObject.CreatePrimitive(type);
        instance.name = objectName;
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = position;
        instance.transform.localScale = scale;
        Renderer renderer = instance.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = materials[materialKey];
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        Collider collider = instance.GetComponent<Collider>();
        if (collider != null && !solid)
            collider.enabled = false;
        return instance;
    }
}
