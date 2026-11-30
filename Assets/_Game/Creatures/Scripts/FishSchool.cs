using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class FishSchool : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        static readonly Color[] ClownfishPalette =
        {
            new Color(1.00f, 0.94f, 0.88f, 1f),
            new Color(1.12f, 0.74f, 0.56f, 1f),
            new Color(1.10f, 0.88f, 0.48f, 1f),
            new Color(1.08f, 0.68f, 0.78f, 1f),
        };

        static readonly Color[] BlueTangPalette =
        {
            new Color(0.86f, 0.96f, 1.15f, 1f),
            new Color(0.66f, 1.08f, 1.12f, 1f),
            new Color(0.96f, 0.76f, 1.16f, 1f),
            new Color(0.74f, 1.04f, 0.96f, 1f),
        };

        static readonly Color[] ButterflyfishPalette =
        {
            new Color(1.10f, 1.02f, 0.68f, 1f),
            new Color(1.12f, 0.84f, 0.58f, 1f),
            new Color(1.08f, 0.82f, 1.04f, 1f),
            new Color(0.88f, 1.10f, 0.66f, 1f),
        };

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
        Renderer[][] fishRenderers;
        Vector3[] positions;
        Vector3[] arrivalTargets;
        Vector3[] velocities;
        Vector3[] nextVelocities;
        float[] wanderSeeds;
        MaterialPropertyBlock colorBlock;
        float clock;
        float nextSwimBy;
        bool isRevealed = true;
        bool isArriving;
        float arrivalDelay;
        float arrivalElapsed;
        float arrivalSpeedScale = 1.65f;
        float arrivalTriggerTime = -10f;
        ZoneHealth zoneHealth;
        Transform listener;
        AudioSource swimBySource;

        public int Count => fish == null ? 0 : fish.Length;

        public CreatureZone Zone => zone;

        public bool IsRevealed => isRevealed;

        public bool IsArriving => isArriving;

        public static bool ShouldShowFish(float zoneHealth, bool healedOnce, float hideBelow) =>
            zoneHealth >= 0.999f || healedOnce && zoneHealth >= hideBelow;

        public static Color ComputeFishTint(string prefabName, int schoolSeed, int fishIndex)
        {
            var lower = (prefabName ?? string.Empty).ToLowerInvariant();
            Color[] palette;
            if (lower.Contains("clown")) palette = ClownfishPalette;
            else if (lower.Contains("tang")) palette = BlueTangPalette;
            else palette = ButterflyfishPalette;

            var idx = Mathf.Abs(schoolSeed * 17 + fishIndex * 7) % palette.Length;
            return palette[idx];
        }

        public static Vector3 ComputeOffscreenEntryPosition(
            Vector3 camPos,
            Vector3 camForward,
            Vector3 camRight,
            Vector3 reefCenter,
            ZoneBounds bounds,
            int schoolIndex,
            float entryDistance = 28f)
        {
            var flatRight = new Vector3(camRight.x, 0f, camRight.z);
            if (flatRight.sqrMagnitude < 1e-4f) flatRight = Vector3.right;
            flatRight.Normalize();

            var flatForward = new Vector3(camForward.x, 0f, camForward.z);
            if (flatForward.sqrMagnitude < 1e-4f) flatForward = Vector3.forward;
            flatForward.Normalize();

            var dist = Mathf.Max(22f, entryDistance) + (schoolIndex % 3) * 4f;
            Vector3 dir;
            switch (schoolIndex % 3)
            {
                case 0:
                    dir = (-flatRight * 0.92f + flatForward * 0.28f).normalized;
                    break;
                case 1:
                    dir = (flatRight * 0.92f + flatForward * 0.28f).normalized;
                    break;
                default:
                    dir = (flatForward * 0.94f + ((schoolIndex % 2 == 0) ? -flatRight : flatRight) * 0.34f).normalized;
                    break;
            }

            var entry = reefCenter + dir * dist;
            // Guarantee outside camera view cone even if reefCenter is far ahead
            var toEntry = entry - camPos;
            var flatToEntry = new Vector3(toEntry.x, 0f, toEntry.z);
            if (flatToEntry.sqrMagnitude > 1e-4f && Vector3.Dot(flatToEntry.normalized, flatForward) > 0.52f && flatToEntry.magnitude < dist + 6f)
                entry = reefCenter + ((schoolIndex % 2 == 0) ? -flatRight : flatRight) * dist;

            var minFloor = Mathf.Min(reefCenter.y, -2.5f) - 2.0f;
            var maxCeiling = Mathf.Max(minFloor + 0.5f, Mathf.Min(bounds.CeilingY, -1.2f));
            entry.y = Mathf.Clamp(reefCenter.y + 0.8f + (schoolIndex % 3) * 0.55f, minFloor, maxCeiling);
            return entry;
        }

        public static Vector3 CutsceneEntryPosition(Vector3 camPos, Vector3 camForward, Vector3 camRight, int schoolIndex, Vector3 reefFocus)
        {
            var flatForward = new Vector3(camForward.x, 0f, camForward.z);
            if (flatForward.sqrMagnitude < 1e-4f) flatForward = Vector3.forward;
            flatForward.Normalize();
            var flatRight = new Vector3(camRight.x, 0f, camRight.z);
            if (flatRight.sqrMagnitude < 1e-4f) flatRight = Vector3.right;
            flatRight.Normalize();
            var side = schoolIndex % 2 == 0 ? -1f : 1f;
            var toFocus = new Vector3(reefFocus.x - camPos.x, 0f, reefFocus.z - camPos.z);
            var depth = Mathf.Max(0f, Vector3.Dot(toFocus, flatForward)) + 10f + schoolIndex % 3 * 2.5f;
            var entry = camPos + flatForward * depth + flatRight * side * (1.5f + schoolIndex % 3 * 1.6f);
            entry.y = reefFocus.y + 1.2f + schoolIndex % 3 * 0.7f;
            return entry;
        }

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
            if (!visible) isArriving = false;
            if (fish == null) return;
            for (var i = 0; i < fish.Length; i++)
                if (fish[i]) fish[i].gameObject.SetActive(visible);
        }

        public void BeginSwimInFromOutside(Camera viewCam, Vector3 reefFocus, int schoolIndex, int totalSchools, bool cutscene = false)
        {
            if (fish == null) Populate();
            if (fish == null || fish.Length == 0 || zone == null || settings == null)
            {
                SetRevealed(true);
                return;
            }

            if (!cutscene && isArriving && Time.time - arrivalTriggerTime > 0.45f)
                return;

            var cam = viewCam ? viewCam : ActiveCameraResolver.Current;
            var bounds = zone.Bounds;
            var camPos = cam ? cam.transform.position : reefFocus + new Vector3(0f, 2f, -14f);
            var camForward = cam ? cam.transform.forward : Vector3.forward;
            var camRight = cam ? cam.transform.right : Vector3.right;
            var entryOrigin = cutscene
                ? bounds.ClampInside(CutsceneEntryPosition(camPos, camForward, camRight, schoolIndex, reefFocus))
                : ComputeOffscreenEntryPosition(camPos, camForward, camRight, reefFocus, bounds, schoolIndex, 28f);
            var cutsceneGoal = reefFocus + Vector3.up * 1.5f;
            var enterCruise = Mathf.Lerp(settings.MinSpeed, settings.MaxSpeed, 0.85f);

            var random = new System.Random(seed + 97 + schoolIndex * 31);
            for (var i = 0; i < fish.Length; i++)
            {
                var target = cutscene
                    ? bounds.ClampInside(cutsceneGoal + new Vector3((Next(random) - 0.5f) * 5f, (Next(random) - 0.5f) * 1.6f, (Next(random) - 0.5f) * 5f))
                    : arrivalTargets != null && i < arrivalTargets.Length
                    ? arrivalTargets[i]
                    : bounds.ClampInside(reefFocus + new Vector3((Next(random) - 0.5f) * 8f, Next(random) * 2.5f - 1f, (Next(random) - 0.5f) * 8f));
                arrivalTargets[i] = target;

                var spread = new Vector3((Next(random) - 0.5f) * 3.6f, (Next(random) - 0.5f) * 1.6f, (Next(random) - 0.5f) * 3.6f);
                positions[i] = entryOrigin + spread;
                var dir = (target - positions[i]);
                if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
                dir.Normalize();
                velocities[i] = dir * enterCruise;
                if (fish[i])
                {
                    fish[i].position = positions[i];
                    fish[i].rotation = Quaternion.LookRotation(dir);
                }
            }

            isArriving = true;
            arrivalSpeedScale = cutscene ? 3f : 1.65f;
            arrivalDelay = (cutscene ? 0.1f : 0.75f) + (schoolIndex % Mathf.Max(1, totalSchools)) * (cutscene ? 0.35f : 0.75f);
            arrivalElapsed = 0f;
            arrivalTriggerTime = Time.time;
            SetRevealed(true);
        }

        void OnZoneHealed(ZoneId id)
        {
            if (zone == null || id != zone.Zone) return;
            if (!Application.isPlaying)
            {
                SetRevealed(true);
                return;
            }
            if (!isRevealed)
                BeginSwimInFromOutside(ActiveCameraResolver.Current, zone.Bounds.PointAt(0.5f, 0.5f, 0.5f), transform.GetSiblingIndex(), 3);
        }

        void OnZoneHealthChanged(ZoneId id, float health)
        {
            if (!requireHealedZone || zone == null || id != zone.Zone) return;
            var shouldShow = ShouldShowFish(health, zoneHealth && zoneHealth.HealedOnce, hideBelowHealth);
            if (!shouldShow)
            {
                SetRevealed(false);
                return;
            }
            if (!isRevealed)
            {
                if (Application.isPlaying)
                    BeginSwimInFromOutside(ActiveCameraResolver.Current, zone.Bounds.PointAt(0.5f, 0.5f, 0.5f), transform.GetSiblingIndex(), 3);
                else
                    SetRevealed(true);
            }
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
            fishRenderers = new Renderer[count][];
            positions = new Vector3[count];
            arrivalTargets = new Vector3[count];
            velocities = new Vector3[count];
            nextVelocities = new Vector3[count];
            wanderSeeds = new float[count];
            colorBlock ??= new MaterialPropertyBlock();

            for (int i = 0; i < count; i++)
            {
                var offset = new Vector3(Next(random) * 2f - 1f, (Next(random) * 2f - 1f) * 0.4f, Next(random) * 2f - 1f) * spawnRadius;
                positions[i] = bounds.ClampInside(centre + offset);
                arrivalTargets[i] = positions[i];
                var direction = Quaternion.Euler(0f, (Next(random) - 0.5f) * 40f, 0f) * heading;
                velocities[i] = direction * cruise;
                wanderSeeds[i] = Next(random) * 100f;
                var instance = Instantiate(fishPrefab, positions[i], Quaternion.LookRotation(direction), transform);
                instance.name = $"{fishPrefab.name}_{i:00}";
                fish[i] = instance.transform;
                animators[i] = instance.GetComponent<Animator>();
                fishRenderers[i] = instance.GetComponentsInChildren<Renderer>(true);
                ApplyFishTint(i);
                StartAtRandomPoint(animators[i], Next(random));
            }
        }

        void ApplyFishTint(int index)
        {
            if (fishRenderers == null || index < 0 || index >= fishRenderers.Length) return;
            var renderers = fishRenderers[index];
            if (renderers == null || renderers.Length == 0 || fishPrefab == null) return;
            var tint = ComputeFishTint(fishPrefab.name, seed, index);
            colorBlock ??= new MaterialPropertyBlock();
            colorBlock.SetColor(BaseColorId, tint);
            colorBlock.SetColor(ColorId, tint);
            for (var r = 0; r < renderers.Length; r++)
                if (renderers[r]) renderers[r].SetPropertyBlock(colorBlock);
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

            if (isArriving)
            {
                StepArrival(deltaTime, bounds, weights);
                return;
            }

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

        void StepArrival(float deltaTime, ZoneBounds bounds, FlockWeights weights)
        {
            if (arrivalDelay > 0f)
            {
                arrivalDelay -= deltaTime;
                return;
            }

            arrivalElapsed += deltaTime;
            var arriveMaxSpeed = settings.MaxSpeed * arrivalSpeedScale;
            var arriveTurn = 1f - Mathf.Exp(-settings.TurnSmoothing * 1.35f * deltaTime);
            var arrivedCount = 0;

            for (int i = 0; i < fish.Length; i++)
            {
                var target = arrivalTargets != null && i < arrivalTargets.Length ? arrivalTargets[i] : bounds.PointAt(0.5f, 0.5f, 0.5f);
                var toTarget = target - positions[i];
                var dist = toTarget.magnitude;
                if (dist < 2.5f && bounds.Contains(positions[i])) arrivedCount++;

                var desiredDir = dist > 0.1f ? toTarget / dist : velocities[i].normalized;
                var sep = SchoolSteering.Flock(i, positions, velocities, weights) * 0.45f;
                var wander = SchoolSteering.Wander(wanderSeeds[i], clock, settings.WanderFrequency) * (settings.WanderWeight * 0.35f);
                var desiredVel = desiredDir * arriveMaxSpeed + sep + wander;
                var vel = Vector3.Lerp(velocities[i], desiredVel, 1f - Mathf.Exp(-4.5f * deltaTime));
                vel = SchoolSteering.ClampSpeed(vel, settings.MinSpeed, arriveMaxSpeed, velocities[i]);
                velocities[i] = SchoolSteering.LimitPitch(vel, settings.MaxPitchDegrees);
                positions[i] += velocities[i] * deltaTime;

                var body = fish[i];
                if (body)
                {
                    body.position = positions[i];
                    if (velocities[i].sqrMagnitude > 1e-4f)
                        body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(velocities[i]), arriveTurn);
                }
                if (animators[i] != null)
                    animators[i].speed = settings.AnimationSpeedAtMaxSpeed * 1.2f;
            }

            if (arrivalElapsed >= 6.5f || arrivedCount >= Mathf.CeilToInt(fish.Length * 0.75f))
                isArriving = false;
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
