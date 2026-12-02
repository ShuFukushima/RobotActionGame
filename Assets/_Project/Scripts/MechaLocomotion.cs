using System;
using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// 実際にメカを動かす
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MechaLocomotion : MonoBehaviour, IMechaLocomotion
    {
        [Tooltip("移動・旋回・ターンピック等のパラメータ設定アセット")]
        [SerializeField] private MechaMovementConfig _config;
        [Tooltip("足元の接地判定の起点（未指定時は自身の Transform を使用）")]
        [SerializeField] private Transform _groundCheckOrigin;
        private Rigidbody _rb;
        /// <summary>操縦側（プレイヤー／AI）から受け取った最新の移動命令</summary>
        private MechaMoveCommand _currentCommand;
        /// <summary>外部（105mm反動硬直など）により移動入力がロックされているか</summary>
        private bool _isMovementLocked;
        /// <summary>現在接地している床の法線ベクトル（傾斜角度の判定用）</summary>
        private Vector3 _groundNormal = Vector3.up;
        /// <summary>直前の物理フレームで接地していたか（着地瞬間の検知用）</summary>
        private bool _wasGrounded;


        // インターフェースのプロパティ
        //  {  get; private set; }と記述すると、外部からは読み取りだけ、内部からは書き換えできる
        /// <summary>現在のステートを取得</summary>
        public MechaMoveState CurrentState { get; private set; }
        /// <summary>地面についているか</summary>
        public bool IsGrounded {  get; private set; }
        /// <summary>静止しているか（接地中かつ水平速度がしきい値以下。静止射撃判定用）</summary>
        public bool IsStationary {  get; private set; }
        /// <summary>後退しているか</summary>
        public bool IsMovingBackward { get; private set; }
        /// <summary>現在の水平方向の速度</summary>
        public float CurrentHorizontalSpeed { get; private set; }
        /// <summary>ターンピックのクールタイム</summary>
        public float QuickTurnCooldownRemaining { get; private set; }

        /// <summary>移動ステートが変化したときに通知（前の状態, 新しい状態）</summary>
        public event Action<MechaMoveState, MechaMoveState> OnStateChanged;
        /// <summary>ターンピック発動時に通知（種別, 目標方向）</summary>
        public event Action<QuickTurnType, Vector3> OnQuickTurnStarted;
        /// <summary>空中から地面に着地した瞬間に通知</summary>
        public event Action OnLanded;

        /// <inheritdoc /> 
        public void RequestQuickTurn(Vector3 desiredDirection)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc />
        public void SetMoveCommand(MechaMoveCommand command)
        {
            _currentCommand = command;
        }

        /// <inheritdoc />
        public void SetMovementLocked(bool isLocked)
        {
            _isMovementLocked = isLocked;
        }

        private void FixedUpdate()
        {
            
        }

        /// <summary>
        /// 接地・着地チェック
        /// </summary>
        private void UpdateGroundCheck()
        {

        }
    }
}
