using UnityEngine;

namespace RobotActionGame
{
    [CreateAssetMenu(fileName = "MechaData", menuName = "Scriptable Objects/MechaData")]
    public class MechaData : ScriptableObject
    {
        [Header("基本データ")]
        [SerializeField] private float _mass = 10000f;
        [SerializeField] private float _walkPower = 100f;
        [Tooltip("歩行時の水平抵抗")]
        [SerializeField] private float _walkDragForce = 0.9f;
        [Tooltip("歩行時の旋回速度")]
        [SerializeField] private float _walkRotateSpeed = 180f;
    }
}
