using UnityEngine;

namespace RobotActionGame
{
    [CreateAssetMenu(fileName = "MechaMovementConfig", menuName = "RobotActionGame/Mecha Movement Config")]
    public class MechaMovementConfig : ScriptableObject
    {
        [Header("歩行パラメータ")]
        /// <summary>歩行最高速度（m/s）</summary>
        [SerializeField] private float walkMaxSpeed;
        /// <summary>後ずさり時の速度倍率</summary>
        [SerializeField] private float walkBackwardSpeedMultiplier;
        /// <summary>歩行加速度</summary>
        [SerializeField] private float walkAcceleration;
        /// <summary>歩行時の下半身旋回速度</summary>
        [SerializeField] private float walkTurnSpeed;
        /// <summary>歩行停止時の減速力</summary>
        [SerializeField] private float walkStopDeceleration;

        [Header("車輪ダッシュ・滑走パラメータ")]
        /// <summary>ローラーダッシュ最高速度（m/s）</summary>
        [SerializeField] private float dashMaxSpeed;
        /// <summary>後退ダッシュ時の速度倍率</summary>
        [SerializeField] private float dashBackwardSpeedMultiplier;
        /// <summary>ローラーダッシュ加速度</summary>
        [SerializeField] private float dashAcceleration;
        /// <summary>滑走減速時の物理抵抗</summary>
        [SerializeField] private float dashSlideLinearDamping;
        /// <summary>低速時の車輪旋回速度（deg/s）</summary>
        [SerializeField] private float dashLowSpeedTurnSpeed;
        /// <summary>高速時のローラー旋回速度（deg/s 低速時より小さくする）</summary>
        [SerializeField] private float dashHighSpeedTurnSpeed;

        [Header("判定境界・坂道パラメータ")]
        /// <summary>入力ありとみなす最小長さ</summary>
        [SerializeField] private float moveInputDeadzone;
        /// <summary>基準正面から何度以上後ろなら後退扱いにするか</summary>
        [SerializeField] private float backwardAngleThreshold;
        /// <summary>静止とみなす水平速度上限</summary>
        [SerializeField] private float stationarySpeedThreshold;
        /// <summary>足元の接地判定距離（m）</summary>
        [SerializeField] private float groundCheckDistance;
        /// <summary>SphereCast等の判定半径（m）</summary>
        [SerializeField] private float groundCheckRadius;
        /// <summary>地面とみなすレイヤー</summary>
        [SerializeField] private LayerMask groundLayerMask;
        /// <summary>登坂・静止維持できる最大傾斜角度</summary>
        [SerializeField] private float maxSlopeAngle;

        [Header("ターンピック（急旋回・急ブレーキ）パラメータ")]
        /// <summary>発動中の操作ロック時間 (例：0.35 秒)</summary>
        [SerializeField] private float quickTurnDuration;
        /// <summary>再使用までのクールタイム (例：1.5〜2.5 秒)</summary>
        [SerializeField] private float quickTurnCooldown;
        /// <summary>急ブレーキ発動に必要な最低水平速度 (m/s)</summary>
        [SerializeField] private float quickBrakeMinSpeed;
        /// <summary>急旋回とみなす最小角度差 (例：15 度。未満で移動中なら急ブレーキ、停止中なら不発)</summary>
        [SerializeField] private float quickTurnMinAngle;
        /// <summary>急旋回後の新方向へ引き継ぐ元速度の割合 (例：0.3〜0.5)</summary>
        [SerializeField] private float quickTurnSpeedCarryRatio;
        /// <summary>急ブレーキ時の強い制動力</summary>
        [SerializeField] private float quickBrakeDeceleration;

        // プロパティ
        public float WalkMaxSpeed => walkMaxSpeed;
        public float WalkBackwardSpeedMultiplier => walkBackwardSpeedMultiplier;
        public float WalkAcceleration => walkAcceleration;
        public float WalkTurnSpeed => walkTurnSpeed;
        public float WalkStopDeceleration => walkStopDeceleration;
        public float DashMaxSpeed => dashMaxSpeed;
        public float DashBackwardSpeedMultiplier => dashBackwardSpeedMultiplier;
        public float DashAcceleration => dashAcceleration;
        public float DashSlideLinearDamping => dashSlideLinearDamping;
        public float DashLowSpeedTurnSpeed => dashLowSpeedTurnSpeed;
        public float DashHighSpeedTurnSpeed => dashHighSpeedTurnSpeed;
        public float MoveInputDeadzone => moveInputDeadzone;
        public float BackwardAngleThreshold => backwardAngleThreshold;
        public float StationarySpeedThreshold => stationarySpeedThreshold;
        public float GroundCheckDistance => groundCheckDistance;
        public float GroundCheckRadius => groundCheckRadius;
        public LayerMask GroundLayerMask => groundLayerMask;
        public float MaxSlopeAngle => maxSlopeAngle;
        public float QuickTurnDuration => quickTurnDuration;
        public float QuickTurnCooldown => quickTurnCooldown;
        public float QuickBrakeMinSpeed => quickBrakeMinSpeed;
        public float QuickTurnMinAngle => quickTurnMinAngle;
        public float QuickTurnSpeedCarryRatio => quickTurnSpeedCarryRatio;
        public float QuickBrakeDeceleration => quickBrakeDeceleration;

    }
}
