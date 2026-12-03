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
        /// <summary>ターンピックの残りクールタイム</summary>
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

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if(_groundCheckOrigin == null)
            {
                _groundCheckOrigin = transform;
            }
        }

        private void FixedUpdate()
        {
            if (_config == null) return;  
            UpdateGroundCheck();
            UpdateStateTransition();
            ApplyMovementAndRotation(Time.fixedDeltaTime);
        }

        /// <summary>
        /// 接地・着地チェック
        /// </summary>
        private void UpdateGroundCheck()
        {
            Vector3 origin = _groundCheckOrigin.position;

            // 足元少し上から下向きにSphereCast
            if(Physics.SphereCast(origin + Vector3.up * (_config.GroundCheckRadius + 0.05f),
                _config.GroundCheckRadius, Vector3.down, out RaycastHit hit, 
                _config.GroundCheckDistance + 0.05f, _config.GroundLayerMask, QueryTriggerInteraction.Ignore))
            {
                // 地面に当たり、かつ、斜面角度が設定値よりも小さければ
                if(Vector3.Angle(hit.normal, Vector3.up) <= _config.MaxSlopeAngle)
                {
                    IsGrounded = true;          // 接地判定
                    _groundNormal = hit.normal; // 垂直方向は地面の上向き
                }
                else
                {
                    IsGrounded = false;
                    _groundNormal = Vector3.up;
                }
            }
            else
            {
                IsGrounded = false;
                _groundNormal = Vector3.up;
            }

            // 接地した瞬間だけ呼び出す
            if(!_wasGrounded && IsGrounded)
            {
                OnLanded?.Invoke();
            }

            // 最後に更新
            _wasGrounded = IsGrounded;
        }

        /// <summary>
        /// 3つの状態を切り替え
        /// </summary>
        private void UpdateStateTransition()
        {
            Vector3 horizontalVel = _rb.linearVelocity;
            horizontalVel.y = 0f;

            CurrentHorizontalSpeed = horizontalVel.magnitude;

            // 接地しており、現在の水平方向速度が閾値以下なら
            if(IsGrounded && CurrentHorizontalSpeed <= _config.StationarySpeedThreshold)
            {
                // 静止している
                IsStationary = true;
            }
            else
            {
                IsStationary = false;
            }

            // 現在の状態を判定
            MechaMoveState nextState;
            if(!IsGrounded)
            {
                nextState = MechaMoveState.Airborne;
            }
            else if(!_isMovementLocked && _currentCommand.MoveDirection.magnitude > _config.MoveInputDeadzone)
            {
                nextState = MechaMoveState.Walk;
            }
            else
            {
                nextState = MechaMoveState.Idle;
            }

            // 状態が変化したら放送
            if(nextState != CurrentState)
            {
                MechaMoveState prevState = CurrentState;
                CurrentState = nextState;
                OnStateChanged?.Invoke(prevState, CurrentState);
            }
        }

        /// <summary>
        /// 実際に移動を適用する
        /// </summary>
        /// <param name="fixedDeltaTime"></param>
        private void ApplyMovementAndRotation(float fixedDeltaTime)
        {
            Vector3 currentVel = _rb.linearVelocity;
            Vector3 horizontalVel = new Vector3(currentVel.x, 0f, currentVel.z);

            switch (CurrentState)
            {
                case MechaMoveState.Walk:
                    // 移動
                    Vector3 targetVel = _currentCommand.MoveDirection * _config.WalkMaxSpeed;
                    Vector3 nextHorizontalVel = Vector3.MoveTowards(horizontalVel, targetVel, _config.WalkAcceleration * fixedDeltaTime);

                    _rb.linearVelocity = new Vector3(nextHorizontalVel.x, currentVel.y, nextHorizontalVel.z);

                    // 回転
                    if(_currentCommand.MoveDirection.sqrMagnitude > 0.0001f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(_currentCommand.MoveDirection, Vector3.up);
                        Quaternion nextRot = Quaternion.RotateTowards(_rb.rotation, targetRot, _config.WalkTurnSpeed * fixedDeltaTime);

                        _rb.MoveRotation(nextRot);
                    }
                    break;
                case MechaMoveState.Idle:
                    Vector3 deltaStopVel = Vector3.MoveTowards(horizontalVel, Vector3.zero, _config.WalkStopDeceleration * fixedDeltaTime);
                    _rb.linearVelocity = new Vector3(deltaStopVel.x, currentVel.y, deltaStopVel.z);

                    break;
                case MechaMoveState.Airborne:

                    break;
            }
        }
    }
}
