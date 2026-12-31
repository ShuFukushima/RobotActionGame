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
        [Tooltip("ローラーダッシュ中の推力（kN）")]
        [SerializeField] private float _dashForce = 300f;
        [Tooltip("歩行時の水平抵抗（kN/(m/s)）")]
        [SerializeField] private float _walkDrag = 40f;
        [Tooltip("ローラーダッシュ中の水平抵抗(kN/(m/s))")]
        [SerializeField] private float _dashDrag = 25f;
        [Tooltip("歩行時の旋回速度（deg/s）")]
        [SerializeField] private float _walkRotateSpeed = 60f;
        [Tooltip("ローラーダッシュ中の旋回速度（deg/s）")]
        [SerializeField] private float _dashRotateSpeed = 30f;
        [Tooltip("歩行復帰の速度閾値（m/s） 減速中この速度以下でWalk/Idle へ遷移")]
        [SerializeField] private float _walkThreshold = 5.5f;
        [Tooltip("静止判定の速度上限（m/s） この速度以下でIdle へ遷移")]
        [SerializeField] private float _idleThreshold = 0.1f;
        [Tooltip("「後退」と判定するカメラと入力の角度（deg）")]
        [SerializeField] private float _backAngle = 60f;
        [Tooltip("後退時の速度倍率")]
        [SerializeField] private float _backSpeedScale = 0.85f;
        [Header("ターンピック")]
        [Tooltip("ターンピッククールタイム")]
        [SerializeField] private float _quickTurnCooldown = 2.0f;
        [Tooltip("硬直時間")]
        [SerializeField] private float _quickTurnLockTime = 0.35f;
        [Tooltip("急旋回の最小角度（deg）")]
        [SerializeField] private float _quickTurnMinAngle = 15f;
        [Tooltip("急ブレーキの最低速度（m/s）")]
        [SerializeField] private float _quickBrakeMinSpeed = 3.0f;
        [Tooltip("急旋回時の速度引継ぎ率（0～1）")]
        [SerializeField, Range(0f, 1f)] private float _quickTurnCarryRate = 0.4f;
        [Tooltip("急ブレーキの抵抗（kN/(m/s)）")]
        [SerializeField] private float _quickBrakeDrag = 140f;
        [Header("地面との当たり判定")]
        [Tooltip("SphereCast の足裏から下への余裕（m）")]
        [SerializeField] private float _groundCheckDistance = 0.2f;
        [Tooltip("SphereCast の半径（m）")]
        [SerializeField] private float _groundCheckRadius = 1f;
        [Tooltip("地面レイヤー")]
        [SerializeField] private LayerMask _groundLayer;
        [Tooltip("最大登坂角度（deg）")]
        [SerializeField] private float _maxClimbAngle = 35f;
        [Header("上半身の旋回設定")]
        [Tooltip("上半身旋回設定（deg/s）、自動旋回時も適用")]
        [SerializeField] private float _waistRotateSpeed = 30f;
        [Tooltip("上半身最大旋回角度（deg）")]
        [SerializeField] private float _maxWaistAngle = 90f;
        [Tooltip("上半身の自動戻りをしているかどうか")]
        [SerializeField] private bool _isWaistMoving = false;
        [Tooltip("自動戻りが発動するまでの待機時間")]
        [SerializeField] private float _waistMoveTime = 0.5f;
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
        /// <summary>ローラーダッシュ中の推力（kN）</summary>
        public float DashForce => _dashForce;
        /// <summary>ローラーダッシュ中の水平抵抗(kN/(m/s))</summary>
        public float DashDrag => _dashDrag;
        /// <summary>ローラーダッシュ中の旋回速度（deg/s）</summary>
        public float DashRotateSpeed => _dashRotateSpeed;
        /// <summary>歩行復帰の速度閾値（m/s） 減速中この速度以下でWalk/Idle へ遷移</summary>
        public float WalkThreshold => _walkThreshold;
        /// <summary>静止判定の速度上限（m/s） この速度以下でIdle へ遷移</summary>
        public float IdleThreshold => _idleThreshold;
        /// <summary>「後退」と判定するカメラと入力の角度（deg）</summary>
        public float BackAngle => _backAngle;
        /// <summary>後退時の速度倍率</summary>
        public float BackSpeedScale => _backSpeedScale;
        /// <summary>ターンピッククールタイム</summary>
        public float QuickTurnCooldown => _quickTurnCooldown;
        /// <summary>硬直時間</summary>
        public float QuickTurnLockTime => _quickTurnLockTime;
        /// <summary>急旋回の最小角度（deg）</summary>
        public float QuickTurnMinAngle => _quickTurnMinAngle;
        /// <summary>急ブレーキの最低速度（m/s）</summary>
        public float QuickBrakeMinSpeed => _quickBrakeMinSpeed;
        /// <summary>急旋回時の速度引継ぎ率（0～1）</summary>
        public float QuickTurnCarryRate => _quickTurnCarryRate;
        /// <summary>急ブレーキの抵抗（kN/(m/s)）</summary>
        public float QuickBrakeDrag => _quickBrakeDrag;
        /// <summary>上半身旋回設定（deg/s）</summary>
        public float WaistRotateSpeed => _waistRotateSpeed;
        /// <summary>上半身旋回設定（deg/s）</summary>
        public float MaxWaistAngle => _maxWaistAngle;
        /// <summary>上半身の自動戻りをしているかどうか</summary>
        public bool IsWaistMoving => _isWaistMoving;
        /// <summary>自動戻りが発動するまでの待機時間</summary>
        public float WaistMoveTime => _waistMoveTime;
    }
}
