using UnityEngine;

namespace ReefRescue.Reef
{
    public class BirdFlock : MonoBehaviour
    {
        [SerializeField] private Material birdMaterial;
        [SerializeField] private int count = 9;
        [SerializeField] private float radius = 38f;
        [SerializeField] private float altitudeSpread = 5f;
        [SerializeField] private float lapSeconds = 46f;
        [SerializeField] private float wingSpan = 2.4f;
        [SerializeField] private float flapsPerSecond = 2.6f;
        [SerializeField] private float glideShare = 0.45f;
        [SerializeField] private int seed = 3;

        Transform[] birds;
        Transform[] leftWings;
        Transform[] rightWings;
        float[] offsets;
        float[] lanes;
        float[] heights;

        void Start() => Build();

        public void Build()
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            var random = new System.Random(seed);
            var wing = WingMesh(wingSpan * 0.5f);
            var body = BodyMesh(wingSpan * 0.22f);
            birds = new Transform[count];
            leftWings = new Transform[count];
            rightWings = new Transform[count];
            offsets = new float[count];
            lanes = new float[count];
            heights = new float[count];
            for (var i = 0; i < count; i++)
            {
                var bird = new GameObject("Bird" + i).transform;
                bird.SetParent(transform, false);
                Part("Body", bird, body, Vector3.zero, Vector3.one);
                leftWings[i] = Part("WingL", bird, wing, new Vector3(-0.04f, 0f, 0f), new Vector3(-1f, 1f, 1f));
                rightWings[i] = Part("WingR", bird, wing, new Vector3(0.04f, 0f, 0f), Vector3.one);
                var scale = 0.8f + (float)random.NextDouble() * 0.45f;
                bird.localScale = Vector3.one * scale;
                birds[i] = bird;
                offsets[i] = (float)random.NextDouble() * 0.22f + i * 0.035f;
                lanes[i] = ((float)random.NextDouble() - 0.5f) * 7f;
                heights[i] = ((float)random.NextDouble() - 0.5f) * altitudeSpread;
            }
        }

        Transform Part(string name, Transform parent, Mesh mesh, Vector3 position, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = birdMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static Mesh WingMesh(float half)
        {
            var mesh = new Mesh { name = "BirdWing" };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0.16f), new Vector3(0f, 0f, -0.12f),
                new Vector3(half * 0.55f, 0.04f, 0.1f), new Vector3(half, 0.02f, -0.08f),
            };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 };
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh BodyMesh(float length)
        {
            var mesh = new Mesh { name = "BirdBody" };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, length), new Vector3(-0.05f, 0f, 0f), new Vector3(0.05f, 0f, 0f),
                new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0f, -length * 0.9f),
            };
            mesh.triangles = new[] { 0, 3, 1, 0, 2, 3, 4, 1, 3, 4, 3, 2, 0, 1, 2, 4, 2, 1 };
            mesh.RecalculateNormals();
            return mesh;
        }

        void Update()
        {
            if (birds == null) return;
            var t = Time.time;
            for (var i = 0; i < birds.Length; i++)
            {
                var angle = (t / lapSeconds + offsets[i]) * Mathf.PI * 2f;
                var r = radius + lanes[i] + Mathf.Sin(angle * 2f + i) * 3f;
                var local = new Vector3(Mathf.Cos(angle) * r, heights[i] + Mathf.Sin(angle * 3f + i * 0.7f) * 1.2f, Mathf.Sin(angle) * r);
                var tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                birds[i].localPosition = local;
                birds[i].localRotation = Quaternion.LookRotation(tangent, Vector3.up) * Quaternion.Euler(0f, 0f, 14f);
                var flap = FlapAngle(t + i * 0.37f, flapsPerSecond, glideShare);
                leftWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
                rightWings[i].localRotation = Quaternion.Euler(0f, 0f, flap);
            }
        }

        public static float FlapAngle(float time, float flapsPerSecond, float glideShare)
        {
            var cycle = Mathf.Repeat(time * flapsPerSecond / 4f, 1f);
            if (cycle < glideShare) return 8f;
            return Mathf.Sin((cycle - glideShare) / (1f - glideShare) * Mathf.PI * 8f) * 32f;
        }
    }
}
