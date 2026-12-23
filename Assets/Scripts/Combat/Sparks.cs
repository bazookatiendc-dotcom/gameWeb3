using UnityEngine;

/// <summary>Tia lửa vuông kiểu pixel. Cả game dùng chung một ParticleSystem nên rất nhẹ.</summary>
public static class Sparks
{
    private static ParticleSystem system;

    private static ParticleSystem System()
    {
        if (system != null) return system;

        var go = new GameObject("Sparks");
        Object.DontDestroyOnLoad(go);
        system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 500;
        main.loop = false;
        main.playOnAwake = false;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var drag = system.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.limit = 0.5f;
        drag.dampen = 0.12f;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

        var view = go.GetComponent<ParticleSystemRenderer>();
        view.sharedMaterial = CombatFx.Instance.glow;
        view.sortingOrder = 22;
        return system;
    }

    /// <param name="direction">Hướng bắn chính, để (0,0) thì tóe đều quanh điểm trúng.</param>
    public static void Burst(Vector2 at, Vector2 direction, Color color, int count, float speed = 7f, float size = 0.12f)
    {
        if (CombatFx.Instance == null) return;
        var ps = System();
        for (int i = 0; i < count; i++)
        {
            Vector2 way = direction == Vector2.zero ? Random.insideUnitCircle.normalized
                : (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-38f, 38f)) * direction.normalized);
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = at + Random.insideUnitCircle * 0.15f,
                velocity = way * speed * Random.Range(0.3f, 1.15f),
                startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.55f)),
                startSize = size * Random.Range(0.5f, 1.3f),
                startLifetime = Random.Range(0.2f, 0.5f)
            }, 1);
        }
        if (!ps.isPlaying) ps.Play();
    }

    /// <summary>Tàn lửa bay lên chậm, dùng cho quái nổi giận và chiêu tụ lực.</summary>
    public static void Embers(Vector2 around, float radius, Color color, int count)
    {
        if (CombatFx.Instance == null) return;
        var ps = System();
        for (int i = 0; i < count; i++)
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = around + Random.insideUnitCircle * radius,
                velocity = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1f, 2.6f)),
                startColor = color,
                startSize = Random.Range(0.06f, 0.14f),
                startLifetime = Random.Range(0.4f, 0.9f)
            }, 1);
        if (!ps.isPlaying) ps.Play();
    }
}
