using Unity.Cinemachine;
using UnityEngine;

public class RespawnManager : MonoBehaviour
{
    [Header("Respawn")]
    public Transform[] respawnPoints;
    public Transform player;

    public void Respawn() =>
        LoadingScreen.Transition("Bạn đã gục ngã...", MovePlayerToNearestRespawn, () => PlayerHealth.instance.Revive());

    private void MovePlayerToNearestRespawn()
    {
        Transform nearest = null;
        float minDist = float.PositiveInfinity;

        foreach (Transform point in respawnPoints)
        {
            if (!Story.IsOpen(Story.AreaAt(point.position))) continue; // không hồi sinh vào khu còn bị kết giới chặn
            float dist = Vector3.Distance(player.position, point.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = point;
            }
        }

        if (nearest == null) return;
        Vector3 moved = nearest.position - player.position;
        player.position = nearest.position;
        CinemachineCore.OnTargetObjectWarped(player, moved); // camera nhảy theo luôn, không lướt qua cả map
    }
}
