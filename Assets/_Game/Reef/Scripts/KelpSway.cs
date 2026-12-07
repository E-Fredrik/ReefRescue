using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Reef
{
    public class KelpSway : MonoBehaviour
    {
        [SerializeField] private float totalBendDegrees = 4f;
        [SerializeField] private float cyclesPerSecond = 0.12f;
        [SerializeField] private float wavePerBone = 0.35f;

        Transform[] bones;
        Quaternion[] rest;
        Vector3[] bendA;
        Vector3[] bendB;
        float phase;
        float bendDegrees;
        float speed;

        void Awake()
        {
            var found = new List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Seg")) found.Add(t);
            found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            bones = found.ToArray();
            rest = new Quaternion[bones.Length];
            bendDegrees = totalBendDegrees / Mathf.Max(1, bones.Length);
            bendA = new Vector3[bones.Length];
            bendB = new Vector3[bones.Length];
            for (var i = 0; i < bones.Length; i++)
            {
                rest[i] = bones[i].localRotation;
                var along = bones[i].InverseTransformDirection(transform.up);
                bendA[i] = Vector3.Cross(along, Mathf.Abs(along.x) < 0.9f ? Vector3.right : Vector3.forward).normalized;
                bendB[i] = Vector3.Cross(along, bendA[i]).normalized;
            }
            phase = (transform.position.x * 0.37f + transform.position.z * 0.23f) % (Mathf.PI * 2f);
            speed = cyclesPerSecond * Random.Range(0.85f, 1.15f) * Mathf.PI * 2f;
        }

        void Update()
        {
            var t = Time.time * speed + phase;
            for (var i = 0; i < bones.Length; i++)
            {
                var wave = t - i * wavePerBone;
                bones[i].localRotation = rest[i]
                    * Quaternion.AngleAxis(BendAt(wave, bendDegrees), bendA[i])
                    * Quaternion.AngleAxis(BendAt(wave * 0.73f + 1.3f, bendDegrees * 0.6f), bendB[i]);
            }
        }

        public static float BendAt(float wave, float degrees) => Mathf.Sin(wave) * degrees;
    }
}
