using UnityEngine;
using UnityEngine.InputSystem;

namespace OrbitSurvivor
{
    // The orbiting marker and incoming meteors use one fixed-step simulation.
    public sealed class OrbitSurvivorGame : MonoBehaviour
    {
        private const int MeteorCapacity = 32;
        private const float SpawnRadius = 5.45f;
        private const float PlayerRadius = 0.25f;
        private const float MeteorRadius = 0.27f;
        private const float SwitchDuration = 0.16f;

        private static readonly float[] OrbitRadii = { 2.1f, 3.1f, 4.15f };

        [SerializeField] private Camera playCamera;
        [SerializeField] private SpriteRenderer spaceBackground;
        [SerializeField] private SpriteRenderer centralPlanet;
        [SerializeField] private SpriteRenderer[] orbitRings;
        [SerializeField] private SpriteRenderer playerMarker;
        [SerializeField] private Sprite meteorSprite;
        [SerializeField] private Material spriteMaterial;

        private readonly Meteor[] meteors = new Meteor[MeteorCapacity];
        private int lane;
        private int patternIndex;
        private float angle;
        private float radius;
        private float switchFrom;
        private float switchTime;
        private float elapsed;
        private float spawnTimer;
        private float delayedTimer;
        private float delayedAngle;
        private float delayedSpeed;
        private bool delayedPending;
        private bool switchRequested;
        private bool dead;
        private Vector2 previousPlayerPosition;
        private int lastScreenWidth;
        private int lastScreenHeight;
        private Rect lastSafeArea;

        private sealed class Meteor
        {
            public SpriteRenderer Renderer;
            public float Angle;
            public float Radius;
            public float Speed;
            public bool Active;
        }

        public void Configure(Camera camera, SpriteRenderer background, SpriteRenderer planet,
            SpriteRenderer[] rings, SpriteRenderer marker, Sprite meteor, Material material)
        {
            playCamera = camera;
            spaceBackground = background;
            centralPlanet = planet;
            orbitRings = rings;
            playerMarker = marker;
            meteorSprite = meteor;
            spriteMaterial = material;
        }

        private void Awake()
        {
            if (playCamera == null || spaceBackground == null || centralPlanet == null ||
                orbitRings == null || orbitRings.Length != OrbitRadii.Length ||
                playerMarker == null || meteorSprite == null)
            {
                Debug.LogError("Orbit Survivor scene references are incomplete.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < OrbitRadii.Length; i++)
            {
                ScaleToDiameter(orbitRings[i], OrbitRadii[i] * 2f);
                orbitRings[i].sortingOrder = 0;
            }
            ScaleToDiameter(centralPlanet, 1.85f);
            ScaleToDiameter(playerMarker, PlayerRadius * 2f);
            centralPlanet.sortingOrder = 2;
            playerMarker.sortingOrder = 5;

            for (int i = 0; i < meteors.Length; i++)
            {
                GameObject meteorObject = new GameObject("Meteor " + (i + 1), typeof(SpriteRenderer));
                meteorObject.transform.SetParent(transform, false);
                SpriteRenderer renderer = meteorObject.GetComponent<SpriteRenderer>();
                renderer.sprite = meteorSprite;
                renderer.sharedMaterial = spriteMaterial;
                renderer.color = new Color(1f, 0.56f, 0.44f, 1f);
                renderer.sortingOrder = 6;
                ScaleToDiameter(renderer, MeteorRadius * 2f);
                meteors[i] = new Meteor { Renderer = renderer };
                meteorObject.SetActive(false);
            }

            RefreshViewport();
            Restart();
        }

        private static void ScaleToDiameter(SpriteRenderer renderer, float diameter)
        {
            if (renderer != null && renderer.sprite != null)
            {
                float width = renderer.sprite.bounds.size.x;
                if (width > 0f)
                    renderer.transform.localScale = Vector3.one * (diameter / width);
            }
        }

        private void Update()
        {
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight ||
                Screen.safeArea != lastSafeArea)
                RefreshViewport();

            bool pressed = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
                (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame ||
                                              Keyboard.current.enterKey.wasPressedThisFrame));
            if (!pressed) return;

            if (dead)
                Restart();
            else
                switchRequested = true;
        }

        private void FixedUpdate()
        {
            if (dead) return;

            float dt = Time.fixedDeltaTime;
            elapsed += dt;
            previousPlayerPosition = playerMarker.transform.position;

            if (switchRequested)
            {
                switchRequested = false;
                switchFrom = radius;
                lane = (lane + 1) % OrbitRadii.Length;
                switchTime = SwitchDuration;
            }

            angle += Mathf.Deg2Rad * OrbitSpeedDegrees() * dt;
            if (angle > Mathf.PI * 2f) angle -= Mathf.PI * 2f;
            if (switchTime > 0f)
            {
                switchTime = Mathf.Max(0f, switchTime - dt);
                float progress = 1f - switchTime / SwitchDuration;
                radius = Mathf.Lerp(switchFrom, OrbitRadii[lane], Mathf.SmoothStep(0f, 1f, progress));
            }
            else
                radius = OrbitRadii[lane];

            Vector2 playerPosition = Direction(angle) * radius;
            playerMarker.transform.position = playerPosition;

            if (delayedPending)
            {
                delayedTimer -= dt;
                if (delayedTimer <= 0f)
                {
                    SpawnMeteor(delayedAngle, delayedSpeed);
                    delayedPending = false;
                }
            }

            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                SpawnPattern();
                spawnTimer = Mathf.Lerp(1.55f, 0.63f, Mathf.Clamp01(elapsed / 90f));
            }

            for (int i = 0; i < meteors.Length; i++)
            {
                Meteor meteor = meteors[i];
                if (!meteor.Active) continue;

                Vector2 direction = Direction(meteor.Angle);
                Vector2 before = direction * meteor.Radius;
                meteor.Radius -= meteor.Speed * dt;
                Vector2 after = direction * meteor.Radius;
                meteor.Renderer.transform.position = after;

                // Relative swept motion catches collisions during a lane change or a long physics step.
                Vector2 relativeStart = previousPlayerPosition - before;
                Vector2 relativeStep = (playerPosition - previousPlayerPosition) - (after - before);
                float fraction = relativeStep.sqrMagnitude > 0f
                    ? Mathf.Clamp01(-Vector2.Dot(relativeStart, relativeStep) / relativeStep.sqrMagnitude)
                    : 0f;
                if ((relativeStart + relativeStep * fraction).sqrMagnitude <
                    (PlayerRadius + MeteorRadius) * (PlayerRadius + MeteorRadius))
                {
                    Die();
                    return;
                }

                if (meteor.Radius < 0.5f)
                {
                    meteor.Active = false;
                    meteor.Renderer.gameObject.SetActive(false);
                }
            }
        }

        private float OrbitSpeedDegrees() => Mathf.Lerp(95f, 145f, Mathf.Clamp01(elapsed / 100f));

        private static Vector2 Direction(float radians) => new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

        private void SpawnPattern()
        {
            float speed = Mathf.Lerp(2.6f, 4.3f, Mathf.Clamp01(elapsed / 100f));
            float arrivalTime = (SpawnRadius - OrbitRadii[lane]) / speed;
            float predictedAngle = angle + Mathf.Deg2Rad * OrbitSpeedDegrees() * arrivalTime;
            float baseAngle = predictedAngle + Random.Range(-0.18f, 0.18f);
            int pattern = elapsed < 15f ? 0 : elapsed < 38f ? patternIndex % 2 : patternIndex % 3;
            patternIndex++;

            if (pattern == 1)
            {
                SpawnMeteor(baseAngle - 0.38f, speed);
                SpawnMeteor(baseAngle + 0.38f, speed);
            }
            else
            {
                SpawnMeteor(baseAngle, speed);
                if (pattern == 2)
                {
                    delayedPending = true;
                    delayedTimer = 0.3f;
                    delayedAngle = baseAngle + 0.44f;
                    delayedSpeed = speed;
                }
            }
        }

        private void SpawnMeteor(float meteorAngle, float speed)
        {
            for (int i = 0; i < meteors.Length; i++)
            {
                Meteor meteor = meteors[i];
                if (meteor.Active) continue;
                meteor.Angle = meteorAngle;
                meteor.Radius = SpawnRadius;
                meteor.Speed = speed;
                meteor.Active = true;
                meteor.Renderer.transform.position = Direction(meteorAngle) * SpawnRadius;
                meteor.Renderer.gameObject.SetActive(true);
                return;
            }
        }

        private void Die()
        {
            dead = true;
            switchRequested = false;
            playerMarker.color = new Color(1f, 0.42f, 0.4f, 1f);
        }

        public void Restart()
        {
            dead = false;
            lane = 1;
            angle = -Mathf.PI * 0.5f;
            radius = OrbitRadii[lane];
            switchFrom = radius;
            switchTime = 0f;
            elapsed = 0f;
            spawnTimer = 1.25f;
            delayedPending = false;
            switchRequested = false;
            patternIndex = 0;
            playerMarker.color = Color.white;
            playerMarker.transform.position = Direction(angle) * radius;
            previousPlayerPosition = playerMarker.transform.position;
            for (int i = 0; i < meteors.Length; i++)
            {
                meteors[i].Active = false;
                meteors[i].Renderer.gameObject.SetActive(false);
            }
        }

        private void RefreshViewport()
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastSafeArea = Screen.safeArea;
            float width = Mathf.Max(1f, Screen.width);
            float height = Mathf.Max(1f, Screen.height);
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, width, height);
            float fittedWidth = Mathf.Min(safe.width, safe.height * 9f / 16f);
            float fittedHeight = fittedWidth * 16f / 9f;
            playCamera.rect = new Rect((safe.center.x - fittedWidth * 0.5f) / width,
                (safe.center.y - fittedHeight * 0.5f) / height, fittedWidth / width, fittedHeight / height);
            playCamera.aspect = 9f / 16f;
            float backgroundScale = Mathf.Max(playCamera.orthographicSize * 2f / spaceBackground.sprite.bounds.size.y,
                playCamera.orthographicSize * 9f / 8f / spaceBackground.sprite.bounds.size.x);
            spaceBackground.transform.localScale = Vector3.one * backgroundScale * 1.01f;
        }

        private void OnGUI()
        {
            if (!dead && elapsed > 4f) return;
            Rect viewport = playCamera.pixelRect;
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Mathf.RoundToInt(viewport.width * 0.05f), 16, 38),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            string message = dead ? "HIT!\nTAP OR SPACE TO RESTART" : "TAP OR SPACE TO SWITCH ORBIT";
            float y = Screen.height - viewport.yMax + viewport.height * (dead ? 0.43f : 0.85f);
            GUI.Label(new Rect(viewport.x, y, viewport.width, viewport.height * 0.15f), message, style);
        }
    }
}
