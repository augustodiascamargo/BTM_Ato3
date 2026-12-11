using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(100)]
public class A1MirrorView : MonoBehaviour
{
    private const int MirrorLayer = 2;
    private const int UiLayer = 5;
    private const int TextureHeight = 512;
    private const float ReflectionDistance = 7f;
    private readonly Plane[] viewPlanes = new Plane[6];
    private Camera reflectionCamera;
    private MeshRenderer reflectionFace;
    private RenderTexture texture;
    private Material surface;

    private void Start()
    {
        float width = transform.TransformVector(Vector3.right).magnitude;
        float height = transform.TransformVector(Vector3.up).magnitude;
        int textureWidth = Mathf.Max(1, Mathf.RoundToInt(TextureHeight * width / height));
        texture = new RenderTexture(textureWidth, TextureHeight, 24)
        {
            name = "Reflexo_Banheiro",
            wrapMode = TextureWrapMode.Clamp
        };
        texture.Create();
        surface = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        surface.SetTexture("_BaseMap", texture);
        surface.SetTextureScale("_BaseMap", new Vector2(-1, 1));
        surface.SetTextureOffset("_BaseMap", Vector2.right);

        var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
        face.name = "Superficie_Refletiva";
        face.layer = MirrorLayer;
        face.transform.SetParent(transform, false);
        face.transform.localPosition = Vector3.back * .56f;
        Destroy(face.GetComponent<Collider>());
        reflectionFace = face.GetComponent<MeshRenderer>();
        reflectionFace.sharedMaterial = surface;
        reflectionFace.shadowCastingMode = ShadowCastingMode.Off;

        reflectionCamera = new GameObject("Camera_Reflexo", typeof(Camera)).GetComponent<Camera>();
        reflectionCamera.transform.SetParent(transform.parent, false);
        reflectionCamera.enabled = false;
        reflectionCamera.useOcclusionCulling = false;
        reflectionCamera.targetTexture = texture;
        reflectionCamera.farClipPlane = 14f;
        reflectionCamera.clearFlags = CameraClearFlags.SolidColor;
        reflectionCamera.backgroundColor = new Color(.22f, .28f, .29f);
        reflectionCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
    }

    private void LateUpdate()
    {
        var view = Camera.main;
        if (view == null)
        {
            reflectionCamera.enabled = false;
            return;
        }

        Transform face = reflectionFace.transform;
        Vector3 normal = -face.forward;
        Vector3 observer = view.transform.position - face.position;
        float distanceToPlane = Vector3.Dot(observer, normal);
        GeometryUtility.CalculateFrustumPlanes(view, viewPlanes);
        reflectionCamera.enabled = distanceToPlane > .03f && observer.sqrMagnitude < ReflectionDistance * ReflectionDistance &&
            GeometryUtility.TestPlanesAABB(viewPlanes, reflectionFace.bounds);
        if (!reflectionCamera.enabled) return;

        // The camera sits at the mirrored viewpoint. The glass edges define its asymmetric frustum.
        Vector3 reflectedEye = view.transform.position - 2f * distanceToPlane * normal;
        reflectionCamera.transform.SetPositionAndRotation(reflectedEye, Quaternion.LookRotation(normal, face.up));
        Vector3 toCenter = face.position - reflectedEye;
        float x = Vector3.Dot(toCenter, reflectionCamera.transform.right);
        float y = Vector3.Dot(toCenter, face.up);
        float halfWidth = face.TransformVector(Vector3.right).magnitude * .5f;
        float halfHeight = face.TransformVector(Vector3.up).magnitude * .5f;
        float near = distanceToPlane + .015f;
        float scale = near / distanceToPlane;

        reflectionCamera.cullingMask = view.cullingMask & ~((1 << MirrorLayer) | (1 << UiLayer));
        reflectionCamera.depth = view.depth - 1f;
        reflectionCamera.nearClipPlane = near;
        reflectionCamera.projectionMatrix = Matrix4x4.Frustum((x - halfWidth) * scale, (x + halfWidth) * scale,
            (y - halfHeight) * scale, (y + halfHeight) * scale, near, reflectionCamera.farClipPlane);
    }

    private void OnDestroy()
    {
        if (reflectionCamera != null)
        {
            reflectionCamera.targetTexture = null;
            Destroy(reflectionCamera.gameObject);
        }
        if (texture != null)
        {
            texture.Release();
            Destroy(texture);
        }

        if (surface != null)
            Destroy(surface);
    }

    private void OnDisable()
    {
        if (reflectionCamera != null)
            reflectionCamera.enabled = false;
    }
}
