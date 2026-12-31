using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// PAの物理的な挙動を反映させるクラス
    /// </summary>
    public class MechaMovement : MonoBehaviour
    {
        [Header("参照")]
        [Tooltip("PAの設定データ")]
        [SerializeField] private MechaData _mechaData;
        public enum MoveState
        {
            Idle,
            Walk,
            Dash,
            DashDecel,
            QuickTurn,
            Airborne
        }
        private Rigidbody _rb;
        // 毎フレーム保持する情報
        /// <summary>移動したい方向</summary>
        private Vector3 _moveDir;
        /// <summary>基準正面方向（後退判定用）</summary>
        private Vector3 _cameraForward;
        /// <summary>接地しているかどうか</summary>
        private bool _isGrounded = false;
        /// <summary>ダッシュ押下状態</summary>
        private bool _isDashPressed;
        /// <summary>ターンピック押下情報</summary>
        private bool _isQuickTurnPressed = false;
        /// <summary>現在のステート</summary>
        private MoveState _moveState = MoveState.Idle;
        /// <summary>接地面の法線ベクトル</summary>
        private Vector3 _groundNormal = Vector3.up;
        /// <summary>後退しているかどうか</summary>
        private bool _isBack;
        // ターンピックに必要な変数
        /// <summary>ターンピックのクールタイムを格納</summary>
        private float _quickTurnCooldown;
        /// <summary>ターンピック時の硬直時間</summary>
        private float _quickTurnLockTime;
        /// <summary>急ブレーキなら true、急旋回なら false</summary>
        private bool _isQuickBraking = false;
        /// <summary>急旋回時の目標回転</summary>
        private Quaternion _quickTurnTargetRot;
        /// <summary>計算したrotSpeed</summary>
        private float _quickTurnRotateSpeed;
        /// <summary>計算したcarrySpeed</summary>
        private float _quickTurnCarrySpeed;
        /// <summary>バック切り返しなら true（終了時の進行方向に使う）</summary>
        private bool _isQuickTurnBack = false;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();    // Rigidbodyを取得
            _rb.mass = _mechaData.Mass;         // 質量を設定から反映
        }

        private void FixedUpdate()
        {
            GroundCheck();          // 地面との接触判定

            if (_moveDir != Vector3.zero && Vector3.Angle(_moveDir, -_cameraForward) < _mechaData.BackAngle)
            {
                _isBack = true;
            }
            else
            {
                _isBack = false;
            }   // 入力方向とカメラ向きの角度から後退中かを判断

            UpdateQuickTurn();      // ターンピックのタイマー更新と発動判定
            UpdateState();          // ステートを切り替える
            _rb.useGravity = false; // 初期状態では重力を無効にする

            // 各状態に応じて行動を決定
            switch (_moveState)
            {
                // 空中にいる場合
                case MoveState.Airborne:
                    _rb.useGravity = true;  // 重力を加える（下に落ちる）
                    break;
                // ターンピックの場合
                case MoveState.QuickTurn:
                    Move(0f, _mechaData.QuickBrakeDrag);    // 共通で杭を打って踏ん張る

                    if(!_isQuickBraking)
                    {
                        _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, _quickTurnTargetRot, _quickTurnRotateSpeed * Time.fixedDeltaTime));
                    } // 急ブレーキでない場合（ターンピックの場合）一気に回す

                    break;
                // ローラーダッシュ中の場合
                case MoveState.Dash:
                    Move(_mechaData.DashForce, _mechaData.DashDrag);// 移動
                    DashRotate();                                   // 回転
                    break;
                // 歩行中の場合
                case MoveState.Walk:
                    Move(_mechaData.WalkForce, _mechaData.WalkDrag);     // 移動
                    Rotate(_mechaData.WalkRotateSpeed);   // 回転
                    break;
                // 滑走減速中の場合
                case MoveState.DashDecel:
                    Move(0f, _mechaData.DashDrag);  // 移動
                    DashRotate();              // 旋回
                    break;
                // 待機状態の場合
                case MoveState.Idle:
                    Move(0f, _mechaData.WalkDrag);     // 移動
                    break;
            }

        }

        /// <summary>
        /// ターンピック以外の入力情報を受け取るためのメソッド
        /// </summary>
        public void SetInputInfo(Vector3 moveDir, Vector3 cameraForward, bool isDashed)
        {
            _moveDir = moveDir;
            _cameraForward = cameraForward;
            _isDashPressed = isDashed;
        }

        /// <summary>
        /// ターンピックの押下情報を受け取る
        /// </summary>
        public void RequestQuickTurn()
        {
            _isQuickTurnPressed = true;
        }

        /// <summary>
        /// 現在動いているかどうかを返すメソッド
        /// </summary>
        /// <returns></returns>
        public bool IsMoving()
        {
            if (_moveState == MoveState.Airborne || _moveState == MoveState.Idle)
            {
                return false;
            }   // 停止中または空中の場合は停止中
            else
            {
                return true;
            }   // それ以外の場合は移動中
        }

        /// <summary>
        /// 移動をまとめたメソッド
        /// </summary>
        private void Move(float moveForce, float drag)
        {
            // 物理的な力を適用する
            Vector3 moveDir;
            float force;

            // 進行方向と力の大きさを作成
            if(_isBack)
            {
                moveDir = Vector3.ProjectOnPlane(-transform.forward, _groundNormal).normalized;
                force = _moveDir.magnitude * moveForce * _mechaData.BackSpeedScale;             // 後退中は速度を緩める
            }
            else
            {
                moveDir = Vector3.ProjectOnPlane(transform.forward, _groundNormal).normalized;
                force = _moveDir.magnitude * moveForce;
            }   

            _rb.AddForce(moveDir * force);                                                      // 現在の機体の向きに対して入力された力を加える
            // 抵抗を加える
            Vector3 currentVelocity = _rb.linearVelocity;   // 現在の速度を取り出す
            Vector3 dragVel = -currentVelocity;             // 現在の速度の反対を求める
            _rb.AddForce(dragVel * drag);                   // 抵抗をかけて適用
        }

        /// <summary>
        /// 回転をまとめたメソッド
        /// </summary>
        private void Rotate(float rotSpeed)
        {
            // 下半身の向きを制御する
            if (_moveDir.magnitude < 0.0001f)
            {
                return;
            }   // 入力がない場合は何もしない

            Quaternion targetRot;    // 向きたい方向を入力から作成する

            if(_isBack)
            {
                targetRot = Quaternion.LookRotation(-_moveDir);
            }
            else
            {
                targetRot = Quaternion.LookRotation(_moveDir);
            }   // 向きたい方向を入力と後退中かどうかで決定する

            Quaternion deltaRot = Quaternion.RotateTowards(
                    _rb.rotation,
                    targetRot,
                    rotSpeed * Time.fixedDeltaTime);  // 現在の回転から少しずつ近づける回転を作成する
            _rb.MoveRotation(deltaRot);                                 // 回転を反映する
        }

        /// <summary>
        /// ローラーダッシュで速度が変化する場合の回転をまとめたメソッド
        /// </summary>
        private void DashRotate()
        {
            // 現在の速度から、歩行～ローラーダッシュの間で旋回速度を滑らかに変化させる
            // 必要な変数を定義
            float maxSpeed = _mechaData.DashForce / _mechaData.DashDrag;
            float minSpeed = _mechaData.WalkThreshold;
            float currentSpeed = _rb.linearVelocity.magnitude;
            float maxRotSpeed = _mechaData.WalkRotateSpeed;
            float minRotSpeed = _mechaData.DashRotateSpeed;
            // 速度から旋回速度を計算する
            float t = Mathf.InverseLerp(minSpeed, maxSpeed, currentSpeed);
            float rotSpeed = Mathf.Lerp(maxRotSpeed, minRotSpeed, t);
            // Rotateを呼び出す
            Rotate(rotSpeed);
        }

        /// <summary>
        /// 地面に接地しているかどうかの判定処理をまとめるメソッド
        /// </summary>
        private void GroundCheck()
        {
            // 毎フレームSphereCast を発生させる
            Vector3 origin = _rb.transform.position + Vector3.up * (_mechaData.GroundCheckRadius + 0.2f);   // SphereCast の開始中心位置
            Vector3 direction = -_rb.transform.up;                                                          // SphereCast の方向
            RaycastHit hit;                                                                                 // コライダー情報
            float radius = _mechaData.GroundCheckRadius;                                                    // SphereCast の半径
            float distance = _mechaData.GroundCheckDistance + 0.2f;                                         // SphereCastの最大判定距離
            LayerMask layerMask = _mechaData.GroundLayer;                                                   // 対象レイヤー

            // 接地関連情報の初期化
            _isGrounded = false;            // 接地判定を偽に
            _groundNormal = Vector3.up;     // 接地面の法線方向を初期化
            // SphereCast の接触情報から、接地しているかどうかを判定する
            if (Physics.SphereCast(origin, radius, direction, out hit, distance, layerMask))
            {
                if (Vector3.Angle(Vector3.up, hit.normal) <= _mechaData.MaxClimbAngle)
                {
                    _isGrounded = true;             // 接地判定を真に
                    _groundNormal = hit.normal;     // 接地面の法線方向を更新
                }   // 接触しており、かつ、急斜面でないなら接地している
            }       
        }

        /// <summary>
        /// ターンピックの設定とタイマー、一部物理処理をまとめたメソッド
        /// </summary>
        private void UpdateQuickTurn()
        {
            // クールタイム減算処理
            if(_quickTurnCooldown > 0)
            {
                _quickTurnCooldown -= Time.fixedDeltaTime;
            }   // クールタイム中なら減算処理

            // 硬直中の処理
            if(_quickTurnLockTime > 0)
            {
                if(_isGrounded == false)
                {
                    _quickTurnLockTime = 0;
                }   // 空中になったら即座に操作可能にする
                else
                {
                    _quickTurnLockTime -= Time.fixedDeltaTime;  // 硬直時間減算
                    // 減算直後に硬直時間が明け（ターンピックの旋回が終了し）、急ブレーキでないなら
                    if (_quickTurnLockTime <= 0f && !_isQuickBraking)
                    {
                        Vector3 moveDir;
                        if(_isQuickTurnBack)
                        {
                            moveDir = -transform.forward;
                        }
                        else
                        {
                            moveDir = transform.forward;
                        }   // 進行方向を決定

                        // 速度の引継ぎを行う
                        moveDir = Vector3.ProjectOnPlane(moveDir, _groundNormal).normalized;    // 坂を考慮したベクトル
                        _rb.linearVelocity = moveDir * _quickTurnCarrySpeed;                    // 引き継ぐ速度をかけて代入
                    }   

                }
            }   // ターンピック時の操作不能時間の更新

            // リクエスト判定
            if (!TryStartQuickTurn()) return;   // ターンピック要求で偽なら抜ける
            // ターンピックリクエストが通った際に設定を行う
            ApplyQuickTurn();

        }   

        /// <summary>
        /// ターンピック要求時にできるかどうかを返す
        /// </summary>
        /// <returns></returns>
        private bool TryStartQuickTurn()
        {
            // ターンピック要求がなければその段階で終了
            if (!_isQuickTurnPressed) return false;

            _isQuickTurnPressed = false;    // かならずここで初期化しておく

            // 接地しており かつ クールタイムが明けていたら
            if (_isGrounded && _quickTurnCooldown <= 0f) return true;

            return false;
        }

        /// <summary>
        /// ターンピックリクエストが通った際に設定を行うメソッド
        /// </summary>
        private void ApplyQuickTurn()
        {
            // 現在の進行方向と入力角度を調査する
            float targetAngle;
            Vector3 targetDir = _rb.transform.forward;

            if (_isBack)
            {
                targetAngle = Vector3.Angle(targetDir, -_moveDir);
            }
            else
            {
                targetAngle = Vector3.Angle(targetDir, _moveDir);
            }   // 後退中なら正面逆向きと比較する

            // 目標角度が一定以上ならターンピック
            if (_moveDir != Vector3.zero && targetAngle >= _mechaData.QuickTurnMinAngle)
            {
                // 各種設定をセット
                _quickTurnCooldown = _mechaData.QuickTurnCooldown;                                  // クールタイムをリセット
                _quickTurnLockTime = _mechaData.QuickTurnLockTime;                                  // 操作不能時間をリセット
                _quickTurnRotateSpeed = targetAngle / _mechaData.QuickTurnLockTime;                 // 旋回速度（目標角度を旋回時間で割った値 今後改善余地あり）
                _quickTurnCarrySpeed = _rb.linearVelocity.magnitude * _mechaData.QuickTurnCarryRate;// 旋回後に引き継ぐ速度
                _isQuickTurnBack = _isBack;                                                         // 後退中かどうか

                if (_isBack)
                {
                    _quickTurnTargetRot = Quaternion.LookRotation(-_moveDir);
                }
                else
                {
                    _quickTurnTargetRot = Quaternion.LookRotation(_moveDir);
                }   // 目標回転は後退中かどうかで引数を変える

                _isQuickBraking = false;                                                            // 急ブレーキフラグを偽に
            }
            else if (_rb.linearVelocity.magnitude >= _mechaData.QuickBrakeMinSpeed)
            {
                _quickTurnCooldown = _mechaData.QuickTurnCooldown;  // クールタイムをリセット
                _quickTurnLockTime = _mechaData.QuickTurnLockTime;  // 操作不能時間をリセット
                _isQuickBraking = true;                             // 急ブレーキフラグを真に
            }   // 角度は一定未満だが速度が出ている場合は急ブレーキ
        }

        /// <summary>
        /// ステートを切り替えるための専用のUpdate
        /// </summary>
        private void UpdateState()
        {
            if (_isGrounded == false)
            {
                _moveState = MoveState.Airborne;
            }
            else if (_quickTurnLockTime > 0f)
            {
                _moveState = MoveState.QuickTurn;
            }   // 操作不能時間が0より大きければ、ターンピック中と判断できる
            else if (_moveDir != Vector3.zero && _isDashPressed)
            {
                _moveState = MoveState.Dash;
            }
            else if (_rb.linearVelocity.magnitude > _mechaData.WalkThreshold)
            {
                _moveState = MoveState.DashDecel;
            }
            else if (_rb.linearVelocity.magnitude > _mechaData.IdleThreshold || _moveDir != Vector3.zero)
            {
                _moveState = MoveState.Walk;
            }
            else
            {
                _moveState = MoveState.Idle;
            }
        }

        // 描画専用のメソッドに分離する
        private void OnDrawGizmos()
        {
            // 再生中以外はコンポーネントが初期化されていない可能性があるため処理をスキップする
            if (!Application.isPlaying) return;
            // 表示する当たり判定の設定を発生させる
            Vector3 origin = _rb.transform.position + Vector3.up * (_mechaData.GroundCheckRadius + 0.2f);   // SphereCast の開始中心位置
            Vector3 direction = -_rb.transform.up;                                                          // SphereCast の方向
            float radius = _mechaData.GroundCheckRadius;                                                    // SphereCast の半径
            float distance = _mechaData.GroundCheckDistance + 0.2f;                                         // SphereCastの最大判定距離
            // 当たり判定を表示
            if (_isGrounded)
            {
                Gizmos.color = Color.green;
            }   // ヒット時は緑
            else
            {
                Gizmos.color = Color.red;
            }   //　未ヒット時は赤
            // 最大距離まで線を引く
            Gizmos.DrawRay(origin, direction * distance);
            // 最大距離到達時の球体の位置を描画
            Gizmos.DrawWireSphere(origin + direction * distance, radius);
        }
    }
}
