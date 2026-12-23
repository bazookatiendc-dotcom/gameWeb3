using Unity.Cinemachine;
using UnityEngine;

/// <summary>Cộng thêm độ lệch ngẫu nhiên vào CinemachineCamera, không đụng tới việc bám theo nhân vật.</summary>
public class CameraShake : CinemachineExtension
{
    private float strength;
    private float duration;
    private float remaining;
    private float punch;
    private float punchDuration;
    private float punchLeft;

    private float CurrentStrength => remaining > 0f ? strength * remaining / duration : 0f;

    public void Play(float newStrength, float newDuration)
    {
        if (newStrength < CurrentStrength) return; // cú rung nhẹ không cắt ngang cú rung mạnh
        strength = newStrength;
        duration = remaining = Mathf.Max(0.01f, newDuration);
    }

    public void Punch(float amount, float seconds)
    {
        punch = amount;
        punchDuration = punchLeft = Mathf.Max(0.01f, seconds);
    }

    private void Update()
    {
        if (punchLeft > 0f) punchLeft -= Time.unscaledDeltaTime;
        if (remaining > 0f) remaining -= Time.unscaledDeltaTime;
    }

    protected override void PostPipelineStageCallback(
        CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage == CinemachineCore.Stage.Finalize && punchLeft > 0f)
        {
            var lens = state.Lens;
            lens.OrthographicSize *= 1f - punch * punchLeft / punchDuration;
            state.Lens = lens;
        }
        if (stage == CinemachineCore.Stage.Finalize && remaining > 0f)
            state.PositionCorrection += (Vector3)(Random.insideUnitCircle * CurrentStrength);
    }
}
