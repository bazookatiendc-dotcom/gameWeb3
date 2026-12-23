using UnityEngine;

/// <summary>Mục tiêu dạy dùng đồ: mặc vũ khí, hoặc cường hóa một món bất kỳ tới cấp yêu cầu.</summary>
[CreateAssetMenu(menuName = "Quest/Objective/Gear")]
public class GearObjective : QuestObjective
{
    public enum Goal { WearWeapon, UpgradeTo }

    public Goal goal;
    public int amount = 1;

    public override bool CheckCompletion()
    {
        var gear = PlayerGear.Instance;
        if (gear == null) return false;
        return goal == Goal.WearWeapon ? gear.Worn(GearKind.Weapon) != null : gear.Data.gear.Exists(g => g.level >= amount);
    }
}
