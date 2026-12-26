using UnityEngine;

namespace VelocityX.Vehicle
{
    /// <summary>Cost curve and stat bonus for one of the four upgrade categories.</summary>
    [CreateAssetMenu(fileName = "UpgradeConfig", menuName = "VelocityX/Upgrade Config")]
    public sealed class UpgradeConfig : ScriptableObject
    {
        public UpgradeType Type;
        public string DisplayName = "Engine";
        public int MaxLevel = 4;
        public int[] Costs = { 4500, 9500, 18000, 32000 };
        public float BonusPerLevel = 0.09f;
        public string Description = "Increases peak torque and redline";
    }
}
