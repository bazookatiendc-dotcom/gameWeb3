using UnityEngine;

/// <summary>Diệt N con cùng loài, con nào cũng được, kể cả con hồi sinh. Tiến độ đếm được lưu lại.</summary>
[CreateAssetMenu(menuName = "Quest/Objective/Kill Species")]
public class KillSpeciesObjective : QuestObjective
{
    [Tooltip("Trùng với species của BaseEnemy")] public string species;
    public int requiredAmount = 5;
    [Tooltip("Khu có loài này, để mũi tên chỉ đường biết dẫn đi đâu")] public string areaId;
    [HideInInspector] public int currentAmount = 0;
    public override bool CheckCompletion() => currentAmount >= requiredAmount;
    public override int Count { get => currentAmount; set => currentAmount = value; }
    public override int Required => requiredAmount;
}
