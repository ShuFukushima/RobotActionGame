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
        [Header("地面との当たり判定")]
        [Tooltip("SphereCast の足裏から下への余裕（m）")]
        [SerializeField] private float _groundCheckDistance = 0.2f;
        [Tooltip("SphereCast の半径（m）")]
        [SerializeField] private float _groundCheckRadius = 1f;
        [Tooltip("地面レイヤー")]
        [SerializeField] private LayerMask _groundLayer;
        [Tooltip("最大登坂角度（deg）")]
        [SerializeField] private float _maxClimbAngle = 35f;
        // プロパティ
        /// <summary>質量（t）</summary>
        public float Mass => _mass;
        /// <summary>歩行推力（kN）</summary>
        public float WalkForce => _walkForce;
        /// <summary>歩行時の水平抵抗（kN/(m/s)）</summary>
        public float WalkDrag => _walkDrag;
        /// <summary>歩行時の旋回速度（deg/s）</summary>
        public float WalkRotateSpeed => _walkRotateSpeed;
        /// <summary>地面レイヤー（接地判定用）</summary>
        public LayerMask GroundLayer => _groundLayer;
        /// <summary>最大登坂角度（deg）</summary>
        public float MaxClimbAngle => _maxClimbAngle;
        /// <summary>SphereCast の足裏から下への余裕</summary>
        public float GroundCheckDistance => _groundCheckDistance;
        /// <summary>SphereCast の半径（m）</summary>
        public float GroundCheckRadius => _groundCheckRadius;
    }
}
