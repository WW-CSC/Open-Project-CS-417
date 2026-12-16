using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Venatio
{
    /// <summary>
    /// Black-powder smoke, as period accounts describe it: a dense, off-white cloud (the potassium salts in
    /// the residue make it pale, not dark) thrown a metre or two ahead of the muzzle, where it stalls,
    /// swells to a metre or more across and hangs for several seconds before drifting up. Burning grains
    /// leave the muzzle as short-lived orange sparks, and the flash pan throws its own small puff.
    /// A blessed round also scatters gold flecks that glint and drift inside the cloud.
    /// The barrel keeps smoking afterwards, thicker the faster Loaded Rounds are spent.
    /// Everything is set up at Play: the smoke and spark textures are generated in code (no imported art).
    /// </summary>
    public class SmokeTracker : MonoBehaviour
    {
        [Tooltip("The barrel smoke (keeps smoking after shots).")]
        public ParticleSystem smoke;
        public float baseRate = 0f;
        public float perShot = 8f;
        [Tooltip("Shots older than this many seconds stop counting.")]
        public float window = 5f;

        [Header("Discharge cloud (one thick burst per shot)")]
        public bool dischargeCloud = true;
        public int cloudParticles = 34;
        [Tooltip("Metres per second the smoke leaves the muzzle at, before it stalls (11 throws the cloud about 1.5 to 2 m).")]
        public float cloudSpeed = 11f;
        [Tooltip("Seconds a cloud puff lives. Black-powder smoke hangs for a long time in still air.")]
        public Vector2 cloudLifetime = new Vector2(5f, 10f);
        public Vector2 cloudStartSize = new Vector2(0.12f, 0.25f);
        [Tooltip("How many times bigger a cloud puff is at the end of its life (8 gives puffs of about 1 to 2 m).")]
        public float cloudGrowth = 8f;
        [Tooltip("Optional: the flash pan. A small puff rises from it on every shot.")]
        public Transform pan;
        public int panParticles = 8;

        [Header("Sparks")]
        [Tooltip("Burning powder grains thrown out of the muzzle on every shot.")]
        public int emberCount = 14;
        public Color emberColor = new Color(1f, 0.55f, 0.15f, 1f);
        [Tooltip("Gold flecks scattered through the cloud when the round came from a blessed charger.")]
        public int goldFlecks = 45;
        public Color goldColor = new Color(1f, 0.83f, 0.32f, 1f);

        [Header("Look")]
        [Tooltip("Restyle the barrel smoke at Play and give both systems the generated billowing texture.")]
        public bool realisticLook = true;
        [Tooltip("Black-powder smoke is pale: off-white to light grey.")]
        public Color smokeLight = new Color(0.94f, 0.93f, 0.90f, 0.85f);
        public Color smokeDark = new Color(0.76f, 0.76f, 0.74f, 0.70f);
        [Tooltip("A particle never fills more of the view than this (keeps the frame rate up when you walk into the cloud).")]
        [Range(0.1f, 1f)] public float maxScreenSize = 0.6f;

        readonly List<float> shots = new List<float>();
        ParticleSystem cloud, embers, gold;
        Material material, sparkMaterial;

        static Texture2D sharedTexture, sparkTexture;

        public int RecentShots => shots.Count;

        void Awake()
        {
            if (smoke == null) return;
            material = BuildMaterial();
            if (realisticLook) StyleWisp();
            if (dischargeCloud) cloud = BuildCloud();
            sparkMaterial = BuildSparkMaterial();
            if (emberCount > 0) embers = BuildSparks("Muzzle Embers", false);
            if (goldFlecks > 0) gold = BuildSparks("Blessed Gold Flecks", true);
        }

        void OnDestroy()
        {
            if (material != null && realisticLook) Destroy(material);
            if (sparkMaterial != null) Destroy(sparkMaterial);
        }

        public void RegisterShot() { RegisterShot(false); }

        /// <summary>Call once per shot. blessed = the round came from a blessed charger.</summary>
        public void RegisterShot(bool blessed)
        {
            shots.Add(Time.time);
            EmitSparks(blessed);
            if (cloud == null) return;

            cloud.Emit(cloudParticles);

            if (pan != null && panParticles > 0)
            {
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                for (int i = 0; i < panParticles; i++)
                {
                    ep.position = pan.position + Random.insideUnitSphere * 0.01f;
                    ep.velocity = Vector3.up * Random.Range(0.3f, 0.7f) + Random.insideUnitSphere * 0.15f;
                    ep.startSize = Random.Range(0.04f, 0.08f);
                    ep.startLifetime = Random.Range(1.5f, 3f);
                    cloud.Emit(ep, 1);
                }
            }
        }

        void Update()
        {
            if (smoke == null) return;
            shots.RemoveAll(s => Time.time - s > window);
            var em = smoke.emission;
            em.rateOverTime = baseRate + perShot * shots.Count;
            if (!smoke.isPlaying) smoke.Play();
        }

        // ---------------- setup ----------------

        Material BuildMaterial()
        {
            var r = smoke.GetComponent<ParticleSystemRenderer>();
            Material baseMat = r != null ? r.sharedMaterial : null;
            if (!realisticLook) return baseMat;

            Material m;
            if (baseMat != null) m = new Material(baseMat);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh == null) return null;
                m = new Material(sh);
            }
            m.name = "Black Powder Smoke (generated)";
            m.mainTexture = SmokeTexture();
            MakeTransparent(m);
            return m;
        }

        static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        void StyleWisp()
        {
            var main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Color wl = smokeLight, wd = smokeDark;
            wl.a *= 0.6f; wd.a *= 0.6f;
            main.startColor = new ParticleSystem.MinMaxGradient(wl, wd);
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(main.maxParticles, 400);

            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.006f;   // was 1 m, which scattered the smoke around the gun instead of out of the bore

            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(5f, new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(1f, 1f)));

            var col = smoke.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(FadeGradient());

            var noise = smoke.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.8f;
            noise.scrollSpeed = 0.3f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            var rot = smoke.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            UseSheet(smoke);
            StyleRenderer(smoke.GetComponent<ParticleSystemRenderer>());
        }

        ParticleSystem BuildCloud()
        {
            var go = new GameObject("Discharge Cloud");
            go.layer = smoke.gameObject.layer;
            go.transform.SetParent(smoke.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 1f;
            main.loop = true;              // stays alive; particles come only from Emit()
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(cloudLifetime.x, cloudLifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(cloudSpeed * 0.35f, cloudSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(cloudStartSize.x, cloudStartSize.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(smokeLight, smokeDark);
            main.gravityModifier = -0.03f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = 500;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.01f;

            // The jet leaves fast and stalls within a few tenths of a second, as real muzzle smoke does.
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = new ParticleSystem.MinMaxCurve(cloudSpeed, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.12f, 0.1f), new Keyframe(1f, 0.04f)));
            lim.dampen = 0.25f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            float g = Mathf.Max(1f, cloudGrowth);
            size.size = new ParticleSystem.MinMaxCurve(g, new AnimationCurve(
                new Keyframe(0f, 1f / g), new Keyframe(0.15f, 0.45f), new Keyframe(1f, 1f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(FadeGradient());

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.2f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

            UseSheet(ps);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            StyleRenderer(r);

            ps.Play();
            return ps;
        }

        void StyleRenderer(ParticleSystemRenderer r)
        {
            if (r == null) return;
            if (material != null) r.sharedMaterial = material;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.maxParticleSize = maxScreenSize;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void UseSheet(ParticleSystem ps)
        {
            if (!realisticLook) return;
            var ts = ps.textureSheetAnimation;
            ts.enabled = true;
            ts.mode = ParticleSystemAnimationMode.Grid;
            ts.numTilesX = 2;
            ts.numTilesY = 2;
            ts.animation = ParticleSystemAnimationType.WholeSheet;
            ts.cycleCount = 1;
            ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);   // each puff keeps one random tile
        }

        // ---------------- sparks ----------------

        void EmitSparks(bool blessed)
        {
            if (smoke == null) return;
            Transform m = smoke.transform;
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };

            if (embers != null)
            {
                for (int i = 0; i < emberCount; i++)
                {
                    Vector3 dir = (m.forward + Random.insideUnitSphere * 0.18f).normalized;
                    ep.position = m.position;
                    ep.velocity = dir * Random.Range(4f, 10f);
                    ep.startSize = Random.Range(0.006f, 0.014f);
                    ep.startLifetime = Random.Range(0.15f, 0.5f);
                    ep.startColor = Color.Lerp(emberColor, Color.white, Random.Range(0f, 0.35f));
                    embers.Emit(ep, 1);
                }
            }

            if (blessed && gold != null)
            {
                for (int i = 0; i < goldFlecks; i++)
                {
                    Vector3 dir = (m.forward + Random.insideUnitSphere * 0.45f).normalized;
                    ep.position = m.position + Random.insideUnitSphere * 0.03f;
                    ep.velocity = dir * Random.Range(1f, 9f);
                    ep.startSize = Random.Range(0.008f, 0.02f);
                    ep.startLifetime = Random.Range(2f, 4.5f);
                    ep.startColor = Color.Lerp(goldColor, Color.white, Random.Range(0f, 0.3f));
                    gold.Emit(ep, 1);
                }
            }
        }

        Material BuildSparkMaterial()
        {
            var r = smoke.GetComponent<ParticleSystemRenderer>();
            Material baseMat = r != null ? r.sharedMaterial : null;
            Material m;
            if (baseMat != null) m = new Material(baseMat);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh == null) return null;
                m = new Material(sh);
            }
            m.name = "Powder Sparks (generated)";
            m.mainTexture = SparkTexture();
            // Additive, so sparks and gold flecks glow over the smoke.
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.One);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent + 10;
            return m;
        }

        ParticleSystem BuildSparks(string name, bool isGold)
        {
            var go = new GameObject(name);
            go.layer = smoke.gameObject.layer;
            go.transform.SetParent(smoke.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.gravityModifier = isGold ? -0.02f : 0.35f;   // embers fall, gold drifts with the smoke
            main.maxParticles = isGold ? 400 : 200;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = new ParticleSystem.MinMaxCurve(isGold ? 0.25f : 1.5f);
            lim.dampen = isGold ? 0.12f : 0.06f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                isGold
                    ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.05f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(gr);

            if (isGold)
            {
                // Glints: noise in space makes each fleck swell and shrink on its own beat, and keeps it drifting.
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.25f;
                noise.frequency = 2.5f;
                noise.scrollSpeed = 1.5f;
                noise.damping = true;
                noise.sizeAmount = new ParticleSystem.MinMaxCurve(1f);
                noise.quality = ParticleSystemNoiseQuality.Medium;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            if (sparkMaterial != null) r.sharedMaterial = sparkMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 0.05f;

            ps.Play();
            return ps;
        }

        /// <summary>A small soft dot with a bright core, for sparks and gold flecks.</summary>
        static Texture2D SparkTexture()
        {
            if (sparkTexture != null) return sparkTexture;
            const int n = 32;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01(Mathf.Exp(-r * r * 6f) + 0.6f * Mathf.Exp(-r * r * 40f));
                if (r > 0.98f) a = 0f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * a));
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Generated Spark", wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply(true, true);
            sparkTexture = t;
            return t;
        }

        static Gradient FadeGradient()
        {
            var gr = new Gradient();
            gr.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.93f, 0.82f), 0f),   // lit by the flash for an instant
                    new GradientColorKey(Color.white, 0.12f),
                    new GradientColorKey(new Color(0.82f, 0.82f, 0.82f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.06f),
                    new GradientAlphaKey(0.55f, 0.5f),
                    new GradientAlphaKey(0f, 1f),
                });
            return gr;
        }

        /// <summary>
        /// A 2 x 2 sheet of soft, lumpy smoke puffs, made from layered Perlin noise under a round falloff.
        /// Built once and shared by every pistol.
        /// </summary>
        static Texture2D SmokeTexture()
        {
            if (sharedTexture != null) return sharedTexture;
            const int tile = 128, size = tile * 2;
            var px = new Color32[size * size];
            for (int ty = 0; ty < 2; ty++)
            for (int tx = 0; tx < 2; tx++)
            {
                float ox = 17.3f * (tx + 1) + 51.7f * ty, oy = 31.1f * (ty + 1) + 7.9f * tx;
                for (int y = 0; y < tile; y++)
                for (int x = 0; x < tile; x++)
                {
                    float u = (x + 0.5f) / tile * 2f - 1f, v = (y + 0.5f) / tile * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);

                    // fBm: four octaves of Perlin noise.
                    float n = 0f, amp = 0.5f, freq = 2.2f;
                    for (int o = 0; o < 4; o++)
                    {
                        n += amp * Mathf.PerlinNoise(ox + u * freq, oy + v * freq);
                        amp *= 0.5f; freq *= 2.1f;
                    }
                    n /= 0.9375f;

                    // Lumpy edge: the noise pushes the outline in and out, then it fades to nothing before the tile border.
                    float edge = 0.62f + 0.38f * n;
                    float fall = Mathf.Clamp01(1f - r / edge);
                    fall = fall * fall * (3f - 2f * fall);
                    float a = Mathf.Clamp01(fall * (0.45f + 0.9f * n));
                    if (r > 0.97f) a = 0f;

                    // Brighter on top, a little shadow underneath, so the puffs read as round.
                    float shade = Mathf.Clamp01(0.72f + 0.28f * n + 0.10f * v);
                    byte c = (byte)(255f * shade);
                    px[(ty * tile + y) * size + tx * tile + x] = new Color32(c, c, c, (byte)(255f * a));
                }
            }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Generated Smoke Sheet",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 0,
            };
            t.SetPixels32(px);
            t.Apply(true, true);
            sharedTexture = t;
            return t;
        }
    }
}
