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
                // 登録されているメソッドを呼び出す
                OnLanded?.Invoke();
            }

            // 最後に更新
            _wasGrounded = IsGrounded;
        }

        /// <summary>
        /// 状態を切り替え
        /// </summary>
        private void UpdateStateTransition()
        {
            Vector3 horizontalVel = _rb.linearVelocity;
            horizontalVel.y = 0f;
            CurrentHorizontalSpeed = horizontalVel.magnitude;

            bool hasMoveInput = _currentCommand.MoveDirection.magnitude > _config.MoveInputDeadzone;

            // 後退しているかを判定する
            if(!_isMovementLocked && hasMoveInput)
            {
                IsMovingBackward = EvaluateIsBackward(_currentCommand.MoveDirection, _currentCommand.ReferenceForward);
            }
            else
            {
                IsMovingBackward = false;
            }

            // 接地しており、現在の水平方向速度が閾値以下なら
            if (IsGrounded && CurrentHorizontalSpeed <= _config.StationarySpeedThreshold)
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
                // 地面についていなければ空中
                nextState = MechaMoveState.Airborne;
            }
            else if(!_isMovementLocked && hasMoveInput && _currentCommand.IsDashHeld)
            {
                // 移動がロックされておらず、移動入力されており、ダッシュ入力があればダッシュ
                nextState = MechaMoveState.Dash;
            }
            else if(CurrentHorizontalSpeed > _config.WalkMaxSpeed)
            {
                // 現在の水平方向の速度が歩行最高速よりも速ければ減速中
                nextState = MechaMoveState.DashDecel;
            }
            else if(!_isMovementLocked && hasMoveInput)
            {
                // 移動がロックされておらず、移動入力の大きさが移動していないと判定される範囲より大きければ歩行
                nextState = MechaMoveState.Walk;
            }
            else
            {
                // 上記すべてに当てはまらなければ待機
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

            Vector3 targetVel;
            Vector3 nextHorizontalVel;

            _rb.linearDamping = 0f;
            _rb.useGravity = true;

            // 正面の方向を決定
            Vector3 facingDir = IsMovingBackward ? -_currentCommand.MoveDirection : _currentCommand.MoveDirection;

            switch (CurrentState)
            {
                // 歩行
                case MechaMoveState.Walk:
                    // 移動
                    float walkSpeed = IsMovingBackward ? 
                        _config.WalkMaxSpeed * _config.WalkBackwardSpeedMultiplier : 
                        _config.WalkMaxSpeed;   // 後退中と前進中で速度を分ける
                    targetVel = _currentCommand.MoveDirection * walkSpeed;
                    nextHorizontalVel = Vector3.MoveTowards(horizontalVel, targetVel, _config.WalkAcceleration * fixedDeltaTime);

                    _rb.linearVelocity = new Vector3(nextHorizontalVel.x, currentVel.y, nextHorizontalVel.z);

                    // 旋回
                    if(_currentCommand.MoveDirection.sqrMagnitude > 0.0001f)
                    {
                        RotateTowardsDirection(facingDir, _config.WalkTurnSpeed, fixedDeltaTime);
                    }

                    break;
                // ダッシュ
                case MechaMoveState.Dash:
                    float dashSpeed = IsMovingBackward ? 
                        _config.DashMaxSpeed * _config.DashBackwardSpeedMultiplier : 
                        _config.DashMaxSpeed;
                    targetVel = _currentCommand.MoveDirection * dashSpeed;
                    nextHorizontalVel = Vector3.MoveTowards(horizontalVel, targetVel, _config.DashAcceleration * fixedDeltaTime);

                    _rb.linearVelocity = new Vector3(nextHorizontalVel.x, currentVel.y, nextHorizontalVel.z);

                    // 大回りの旋回
                    if (_currentCommand.MoveDirection.sqrMagnitude > 0.0001f)
                    {
                        ApplyDashRotation(facingDir, fixedDeltaTime);
                    }

                    break;
                // 減速
                case MechaMoveState.DashDecel:
                    // 速度は物理の慣性に任せる
                    _rb.linearDamping = _config.DashSlideLinearDamping;

                    // 旋回
                    if (_currentCommand.MoveDirection.sqrMagnitude > 0.0001f && !_isMovementLocked)
                    {
                        ApplyDashRotation(facingDir, fixedDeltaTime);
                    }

                    break;
                // 待機
                case MechaMoveState.Idle:
                    nextHorizontalVel = Vector3.MoveTowards(horizontalVel, Vector3.zero, _config.WalkStopDeceleration * fixedDeltaTime);
                    _rb.linearVelocity = Vector3.MoveTowards(currentVel, Vector3.zero, _config.WalkStopDeceleration * fixedDeltaTime);

                    break;
                // 空中
                case MechaMoveState.Airborne:

                    break;
            }
        }

        private bool EvaluateIsBackward(Vector3 moveDir, Vector3 referenceForward)
        {
            // 引数のうち、どちらかが長さほぼ0ならfalse
            if(moveDir.magnitude < 0.001f || referenceForward.magnitude < 0.001f)
            {
                return false;
            }

            // 2つの引数のなす角が一定以上なら後退していると判定
            if(Vector3.Angle(referenceForward, moveDir) >= _config.BackwardAngleThreshold)
            {
                return true;
            }
            else
            {
                return false;
            }

        }

        /// <summary>
        /// 旋回する際の計算と適用を行うプライベートメソッド
        /// </summary>
        /// <param name="dir"></param>
        /// <param name="turnSpeed"></param>
        /// <param name="dt"></param>
        private void RotateTowardsDirection(Vector3 dir, float turnSpeed, float dt)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion nextRot = Quaternion.RotateTowards(_rb.rotation, targetRot, turnSpeed * dt);

            _rb.MoveRotation(nextRot);
        }

        /// <summary>
        /// ダッシュ中の旋回計算を共通化したプライベートメソッド
        /// </summary>
        /// <param name="dt"></param>
        private void ApplyDashRotation(Vector3 dir, float dt)
        {
            float speedRatio = 0.0f;
            if (_config.DashMaxSpeed > 0f)
            {
                speedRatio = Mathf.Clamp01(CurrentHorizontalSpeed / _config.DashMaxSpeed);                              // 速度割合
            }
            float turnSpeed = Mathf.Lerp(_config.DashLowSpeedTurnSpeed, _config.DashHighSpeedTurnSpeed, speedRatio);    // 現在の旋回速度

            RotateTowardsDirection(dir, turnSpeed, dt);
        }

    }
}
