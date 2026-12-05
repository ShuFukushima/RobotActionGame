using UnityEngine;

namespace RobotActionGame
{
    [CreateAssetMenu(fileName = "MechaData", menuName = "Scriptable Objects/MechaData")]
    public class MechaData : ScriptableObject
    {
        [Header("基本データ")]
        [Tooltip("質量（t）")]
        [SerializeField] private float _mass = 20f;
        [Tooltip("歩行推力（kN）")]
        [SerializeField] private float _walkForce = 200f;
        [Tooltip("歩行時の水平抵抗（kN/(m/s)）")]
        [SerializeField] private float _walkDrag = 40f;
        [Tooltip("歩行時の旋回速度（deg/s）")]
        [SerializeField] private float _walkRotateSpeed = 180f;
        // プロパティ
        public float Mass => _mass;
        public float WalkForce => _walkForce;
        public float WalkDrag => _walkDrag;
        public float WalkRotateSpeed => _walkRotateSpeed;
    }
}
