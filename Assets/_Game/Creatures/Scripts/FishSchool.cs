using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class FishSchool : MonoBehaviour
    {
        [SerializeField] private FishMovementSettings settings;
        [SerializeField] private GameObject fishPrefab;
        [SerializeField] private int count = 6;
        [SerializeField] private float spawnRadius = 1.5f;
        [SerializeField] private int seed = 1;
        [SerializeField] private CreatureZone zone;
        [SerializeField] private bool requireHealedZone = true;
        [SerializeField, Range(0f, 1f)] private float hideBelowHealth = 0.7f;
        [SerializeField] private float swimByRadius = 2.5f;
        [SerializeField] private float swimByCooldownSeconds = 6f;
        [SerializeField, Range(0f, 1f)] private float swimByVolume = 0.5f;

        Transform[] fish;
        Animator[] animators;
        Vector3[] positions;
        Vector3[] velocities;
        Vector3[] nextVelocities;
        float[] wanderSeeds;
        float clock;
        float nextSwimBy;
        bool isRevealed = true;
        ZoneHealth zoneHealth;
        Transform listener;
        AudioSource swimBySource;

        public int Count => fish == null ? 0 : fish.Length;

        public CreatureZone Zone => zone;

        public bool IsRevealed => isRevealed;

        public static bool ShouldShowFish(float zoneHealth, bool healedOnce, float hideBelow) =>
            zoneHealth >= 0.999f || healedOnce && zoneHealth >= hideBelow;

        public static int SwimByIndex(Vector3[] fishPositions, Vector3 listenerPosition, float radius)
        {
            if (fishPositions == null) return -1;
            var best = -1;
            var bestSqr = radius * radius;
            for (var i = 0; i < fishPositions.Length; i++)
            {
                var sqr = (fishPositions[i] - listenerPosition).sqrMagnitude;
                if (sqr > bestSqr) continue;
                best = i;
                bestSqr = sqr;
            }
            return best;
        }

        public Vector3 PositionOf(int index) => positions[index];

        public Vector3 VelocityOf(int index) => velocities[index];

        void Awake()
        {
            if (zone == null)
            {
                zone = GetComponentInParent<CreatureZone>();
            }
        }

        void OnEnable()
        {
            GameEvents.ZoneHealed += OnZoneHealed;
            GameEvents.ZoneHealthChanged += OnZoneHealthChanged;
        }

        void OnDisable()
        {
            GameEvents.ZoneHealed -= OnZoneHealed;
            GameEvents.ZoneHealthChanged -= OnZoneHealthChanged;
        }

        void Start()
        {
            if (fish == null)
            {
                Populate();
            }
            var player = FindAnyObjectByType<PlayerHealth>();
            if (player) listener = player.transform;
            if (requireHealedZone && zone != null)
            {
                foreach (var zh in FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
                {
                    if (zh.Zone == zone.Zone) { zoneHealth = zh; break; }
                }
                SetRevealed(zoneHealth != null && ShouldShowFish(zoneHealth.Value, zoneHealth.HealedOnce, hideBelowHealth));
            }
        }

        void Update()
        {
            if (!isRevealed) return;
            Step(Time.deltaTime);
            PlaySwimBy();
        }

        void PlaySwimBy()
        {
            if (!listener || Time.time < nextSwimBy || CutsceneState.IsActive) return;
            var index = SwimByIndex(positions, listener.position, swimByRadius);
            if (index < 0) return;
            nextSwimBy = Time.time + swimByCooldownSeconds;
            if (!swimBySource)
            {
                swimBySource = new GameObject("FishSwimBySound").AddComponent<AudioSource>();
                swimBySource.transform.SetParent(transform, false);
                swimBySource.playOnAwake = false;
                swimBySource.spatialBlend = 1f;
                swimBySource.maxDistance = swimByRadius * 4f;
            }
            swimBySource.transform.position = positions[index];
            swimBySource.PlayOneShot(CreatureSounds.FishSwimBy, GameAudioSettings.ScaleSfx(swimByVolume));
        }

        public void SetRevealed(bool visible)
        {
            isRevealed = visible;
            if (fish == null) return;
            for (var i = 0; i < fish.Length; i++)
                if (fish[i]) fish[i].gameObject.SetActive(visible);
        }

        void OnZoneHealed(ZoneId id)
        {
            if (zone != null && id == zone.Zone) SetRevealed(true);
        }

        void OnZoneHealthChanged(ZoneId id, float health)
        {
            if (!requireHealedZone || zone == null || id != zone.Zone) return;
            SetRevealed(ShouldShowFish(health, zoneHealth && zoneHealth.HealedOnce, hideBelowHealth));
        }

        public void Populate()
        {
            if (zone == null)
            {
                zone = GetComponentInParent<CreatureZone>();
            }
            if (zone == null || fishPrefab == null || settings == null || count <= 0)
            {
                Debug.LogWarning($"{name}: a fish school needs a CreatureZone parent, a fish prefab, movement settings and a count above 0.", this);
                enabled = false;
                return;
            }

            var random = new System.Random(seed);
            var bounds = zone.Bounds;
            var centre = bounds.PointAt(Next(random), Next(random), Next(random));
            var heading = Quaternion.Euler(0f, Next(random) * 360f, 0f) * Vector3.forward;
            float cruise = Mathf.Lerp(settings.MinSpeed, settings.MaxSpeed, 0.5f);

            fish = new Transform[count];
            animators = new Animator[count];
            positions = new Vector3[count];
            velocities = new Vector3[count];
            nextVelocities = new Vector3[count];
            wanderSeeds = new float[count];

            for (int i = 0; i < count; i++)
            {
                var offset = new Vector3(Next(random) * 2f - 1f, (Next(random) * 2f - 1f) * 0.4f, Next(random) * 2f - 1f) * spawnRadius;
                positions[i] = bounds.ClampInside(centre + offset);
                var direction = Quaternion.Euler(0f, (Next(random) - 0.5f) * 40f, 0f) * heading;
                velocities[i] = direction * cruise;
                wanderSeeds[i] = Next(random) * 100f;
                var instance = Instantiate(fishPrefab, positions[i], Quaternion.LookRotation(direction), transform);
                instance.name = $"{fishPrefab.name}_{i:00}";
                fish[i] = instance.transform;
                animators[i] = instance.GetComponent<Animator>();
                StartAtRandomPoint(animators[i], Next(random));
            }
        }

        public void Step(float deltaTime)
        {
            if (fish == null || zone == null || settings == null || deltaTime <= 0f)
            {
                return;
            }

            clock += deltaTime;
            var bounds = zone.Bounds;
            var weights = settings.Weights;

            for (int i = 0; i < fish.Length; i++)
            {
                var acceleration = SchoolSteering.Flock(i, positions, velocities, weights)
                    + SchoolSteering.Wander(wanderSeeds[i], clock, settings.WanderFrequency) * settings.WanderWeight
                    + bounds.SteerInside(positions[i]) * settings.BoundaryWeight;
                acceleration = Vector3.ClampMagnitude(acceleration, settings.MaxAcceleration);
                var velocity = SchoolSteering.ClampSpeed(velocities[i] + acceleration * deltaTime, settings.MinSpeed, settings.MaxSpeed, velocities[i]);
                nextVelocities[i] = SchoolSteering.LimitPitch(velocity, settings.MaxPitchDegrees);
            }

            float turn = 1f - Mathf.Exp(-settings.TurnSmoothing * deltaTime);
            for (int i = 0; i < fish.Length; i++)
            {
                velocities[i] = nextVelocities[i];
                positions[i] = bounds.ClampInside(positions[i] + velocities[i] * deltaTime);
                var body = fish[i];
                body.position = positions[i];
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(velocities[i]), turn);
                if (animators[i] != null)
                {
                    float speed01 = Mathf.InverseLerp(settings.MinSpeed, settings.MaxSpeed, velocities[i].magnitude);
                    animators[i].speed = Mathf.Lerp(settings.AnimationSpeedAtMinSpeed, settings.AnimationSpeedAtMaxSpeed, speed01);
                }
            }
        }

        static void StartAtRandomPoint(Animator animator, float normalizedTime)
        {
            if (animator == null || animator.runtimeAnimatorController == null || !Application.isPlaying)
            {
                return;
            }
            animator.Update(0f);
            animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, normalizedTime);
        }

        static float Next(System.Random random) => (float)random.NextDouble();
    }
}
