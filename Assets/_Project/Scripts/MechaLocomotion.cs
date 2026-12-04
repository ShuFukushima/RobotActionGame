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

        // ターンピック関連のプライベート変数
        /// <summary>ターンピックの予約フラグ</summary>
        private bool _hasPendingQuickTurn;
        /// <summary>ターンピックの予約された目標方向</summary>
        private Vector3 _pendingQuickTurnDir;
        /// <summary>ターンピック実行中が Turn か Brake か</summary>
        private QuickTurnType _activeQuickTurnType;
        /// <summary>急旋回の目標向き</summary>
        private Vector3 _quickTurnTargetDir;
        /// <summary>ターンピック操作ロックの残り秒数</summary>
        private float _quickTurnTimer;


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
            // ターンピックの予約を記録する
            _hasPendingQuickTurn = true;            // ターンピックの予約フラグを真に
            _pendingQuickTurnDir = desiredDirection;// 予約方向を引数から受け取る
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
            UpdateTimers(Time.fixedDeltaTime);
            ProcessPendingQuickTurn();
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
            else if (CurrentState == MechaMoveState.QuickTurn && _quickTurnTimer > 0f)
            {
                nextState = MechaMoveState.QuickTurn; 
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

                if (prevState == MechaMoveState.QuickTurn) 
                {
                    QuickTurnCooldownRemaining = _config.QuickTurnCooldown; 
                }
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
                // ターンピック
                case MechaMoveState.QuickTurn:
                    if(_activeQuickTurnType == QuickTurnType.Turn)
                    {
                        if(_quickTurnTargetDir.sqrMagnitude > 0.0001f)
                        {
                            float quickTurnSpeed = 180f / Mathf.Max(0.05f, _config.QuickTurnDuration) * 1.5f;
                            RotateTowardsDirection(_quickTurnTargetDir, quickTurnSpeed, fixedDeltaTime);
                        }

                    }
                    else
                    {
                        _rb.linearVelocity = Vector3.MoveTowards(currentVel, Vector3.zero, _config.QuickBrakeDeceleration * fixedDeltaTime);
                        _rb.useGravity = false;
                    }

                    break;
                // 待機
                case MechaMoveState.Idle:
                    _rb.linearVelocity = Vector3.MoveTowards(currentVel, Vector3.zero, _config.WalkStopDeceleration * fixedDeltaTime);
                    _rb.useGravity = false;

                    break;
                // 空中
                case MechaMoveState.Airborne:

                    break;
            }
        }

        /// <summary>
        /// 後退しているかどうかを判定するためのメソッド
        /// </summary>
        /// <param name="moveDir"></param>
        /// <param name="referenceForward"></param>
        /// <returns></returns>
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
        /// ターンピック時の操作ロック時間更新用メソッド
        /// </summary>
        /// <param name="dt"></param>
        private void UpdateTimers(float dt)
        {
            // 現在のステートで操作ロック時間を更新する
            if(CurrentState == MechaMoveState.QuickTurn)
            {
                _quickTurnTimer -= dt;
            }
            else
            {
                QuickTurnCooldownRemaining = Mathf.Max(0f, QuickTurnCooldownRemaining - dt);
            }
        }

        private void ProcessPendingQuickTurn()
        {
            if (!_hasPendingQuickTurn)
                return;

            _hasPendingQuickTurn = false;

            if (!IsGrounded || CurrentState == MechaMoveState.QuickTurn || QuickTurnCooldownRemaining > 0f || _isMovementLocked)
                return;

            Vector3 currentVel = _rb.linearVelocity;
            float currentSpeed = new Vector3(currentVel.x, 0f, currentVel.z).magnitude;

            Vector3 bodyForward = transform.forward;
            bodyForward.y = 0f;
            bodyForward.Normalize();

            if (_pendingQuickTurnDir.magnitude > _config.MoveInputDeadzone)
            {
                Vector3 moveDir = _pendingQuickTurnDir.normalized;                                      // 進みたい方向
                bool isBackward = EvaluateIsBackward(moveDir, _currentCommand.ReferenceForward);        // 現在後退中かどうかを判定
                Vector3 targetFacing = isBackward ? -moveDir : moveDir;                                 // 後ろ入力なら反転せずに向きを維持
                bool needsTurn = Vector3.Angle(targetFacing, bodyForward) >= _config.QuickTurnMinAngle; // 体を回す必要があるか
                bool needsReverse = (currentSpeed >= _config.QuickBrakeMinSpeed) &&
                    Vector3.Angle(moveDir, new Vector3(currentVel.x, 0f, currentVel.z)) >= _config.QuickTurnMinAngle;// 前進中に後ろへ切り返すなど、進行方向を大きく変える必要があるか

                if (needsTurn || needsReverse)
                {
                    _activeQuickTurnType = QuickTurnType.Turn;
                    _quickTurnTargetDir = targetFacing;
                    Vector3 slopeDir = Vector3.ProjectOnPlane(moveDir, _groundNormal).normalized;

                    _rb.linearVelocity = slopeDir * (currentSpeed * _config.QuickTurnSpeedCarryRatio);
                }
                else if(currentSpeed >= _config.QuickBrakeMinSpeed)
                {
                    _activeQuickTurnType = QuickTurnType.Brake;

                    _quickTurnTargetDir = bodyForward;
                }
                else
                {
                    return;
                }
                
            }
            else
            {
                if (currentSpeed >= _config.QuickBrakeMinSpeed)
                {
                    _activeQuickTurnType = QuickTurnType.Brake;
                    _quickTurnTargetDir = bodyForward;
                }
                else
                {
                    return;
                }
            }

            _quickTurnTimer = _config.QuickTurnDuration;
            MechaMoveState prevState = CurrentState;
            CurrentState = MechaMoveState.QuickTurn;
            OnStateChanged?.Invoke(prevState, CurrentState);
            OnQuickTurnStarted?.Invoke(_activeQuickTurnType, _quickTurnTargetDir);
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
