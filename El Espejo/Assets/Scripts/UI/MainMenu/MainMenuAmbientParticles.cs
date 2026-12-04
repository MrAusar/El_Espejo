using System;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Main Menu Ambient Particles")]
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MainMenuAmbientParticles : MaskableGraphic
{
    private const int Sides = 8;
    private const float RefreshInterval = 1f / 24f;

    [SerializeField, Range(15, 25)]
    private int particleCount = 20;

    [SerializeField]
    private int seed = 1649;

    [SerializeField]
    private Color silver = new Color(0.82f, 0.87f, 0.94f);

    [SerializeField]
    private Color blue = new Color(0.45f, 0.62f, 0.80f);

    private static readonly Vector2[] Directions = CreateDirections();
    private Particle[] particles = Array.Empty<Particle>();
    private int cachedSeed;
    private double animationStart;
    private double nextRefresh;

    private struct Particle
    {
        public float X;
        public float Y;
        public float Radius;
        public float Speed;
        public float Phase;
        public float Opacity;
        public float Tint;
    }

    protected override void OnEnable()
    {
        raycastTarget = false;
        animationStart = Time.unscaledTimeAsDouble;
        nextRefresh = animationStart;
        base.OnEnable();
    }

    public override bool Raycast(Vector2 screenPoint, Camera eventCamera)
    {
        return false;
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        double now = Time.unscaledTimeAsDouble;
        if (now < nextRefresh)
            return;

        nextRefresh = now + RefreshInterval;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        Rect bounds = GetPixelAdjustedRect();
        if (bounds.width < 8f || bounds.height < 8f)
            return;

        EnsureParticles();
        float elapsed = Application.isPlaying ? (float)(Time.unscaledTimeAsDouble - animationStart) : 0f;
        float edgeFade = Mathf.Min(48f, bounds.height * 0.18f);

        foreach (Particle particle in particles)
        {
            float y = Mathf.Repeat(particle.Y * bounds.height + elapsed * particle.Speed, bounds.height);
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(y, bounds.height - y) / edgeFade);
            float pulse = 0.82f + 0.18f * Mathf.Sin(elapsed * 0.18f + particle.Phase);
            float x = Mathf.Lerp(bounds.xMin + 8f, bounds.xMax - 8f, particle.X);
            x += 4f * Mathf.Sin(elapsed * 0.14f + particle.Phase);
            Color tint = Color.Lerp(silver, blue, particle.Tint);
            tint.a = particle.Opacity * fade * pulse;
            AddDot(vertices, new Vector2(x, bounds.yMin + y), particle.Radius, tint);
        }
    }

    private void EnsureParticles()
    {
        int count = Mathf.Clamp(particleCount, 15, 25);
        if (particles.Length == count && cachedSeed == seed)
            return;

        cachedSeed = seed;
        particles = new Particle[count];
        var random = new System.Random(seed);
        for (int i = 0; i < count; i++)
        {
            particles[i] = new Particle
            {
                X = (float)random.NextDouble(),
                Y = (i + (float)random.NextDouble()) / count,
                Radius = Mathf.Lerp(1.15f, 2.5f, (float)random.NextDouble()),
                Speed = Mathf.Lerp(7f, 15.75f, (float)random.NextDouble()),
                Phase = (float)random.NextDouble() * 2f * Mathf.PI,
                Opacity = Mathf.Lerp(0.17f, 0.32f, (float)random.NextDouble()),
                Tint = (float)random.NextDouble()
            };
        }
    }

    private static Vector2[] CreateDirections()
    {
        var directions = new Vector2[Sides];
        for (int i = 0; i < directions.Length; i++)
        {
            float angle = i * (2f * Mathf.PI / Sides);
            directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
        return directions;
    }

    private static void AddDot(VertexHelper mesh, Vector2 center, float radius, Color tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);

        Color edge = tint;
        edge.a = 0f;
        foreach (Vector2 direction in Directions)
            mesh.AddVert(center + direction * radius, edge, Vector2.zero);

        for (int i = 0; i < Sides; i++)
            mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % Sides);
    }
}
