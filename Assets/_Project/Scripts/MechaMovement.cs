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
        /// <summary>現在のステート</summary>
        private MoveState _moveState = MoveState.Idle;
        /// <summary>接地面の法線ベクトル</summary>
        private Vector3 _groundNormal = Vector3.up;
        /// <summary>後退しているかどうか</summary>
        private bool _isBack;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();    // Rigidbodyを取得
            _rb.mass = _mechaData.Mass;         // 質量を設定から反映
        }

        private void FixedUpdate()
        {
            GroundCheck();          // 地面との接触判定
            UpdateState();          // ステートを切り替える
            _rb.useGravity = false; // 初期状態では重力を無効にする

            if(_moveDir != Vector3.zero && Vector3.Angle(_moveDir, -_cameraForward) < _mechaData.BackAngle)
            {
                Debug.Log("後退中");
                _isBack = true;
            }
            else
            {
                Debug.Log("後退中じゃない！");
                _isBack = false;
            }   // 入力方向とカメラ向きの角度から後退中かを判断

            // 各状態に応じて行動を決定
            switch (_moveState)
            {
                // 空中にいる場合
                case MoveState.Airborne:
                    Debug.Log("空中");
                    _rb.useGravity = true;  // 重力を加える（下に落ちる）
                    break;
                // ローラーダッシュ中の場合
                case MoveState.Dash:
                    Debug.Log("ローラーダッシュ");
                    Move(_mechaData.DashForce, _mechaData.DashDrag);// 移動
                    DashRotate();                                   // 回転
                    break;
                // 歩行中の場合
                case MoveState.Walk:
                    Debug.Log("歩行");
                    Move(_mechaData.WalkForce, _mechaData.WalkDrag);     // 移動
                    Rotate(_mechaData.WalkRotateSpeed);   // 回転
                    break;
                // 滑走減速中の場合
                case MoveState.DashDecel:
                    Debug.Log("滑走減速");
                    Move(0f, _mechaData.DashDrag);  // 移動
                    DashRotate();              // 旋回
                    break;
                // 待機状態の場合
                case MoveState.Idle:
                    Debug.Log("待機");
                    Move(0f, _mechaData.WalkDrag);     // 移動
                    break;
            }

        }

        /// <summary>
        /// 入力情報を受け取るためのメソッド
        /// </summary>
        public void SetInputInfo(Vector3 moveDir, Vector3 cameraForward, bool isDashed)
        {
            _moveDir = moveDir;
            _cameraForward = cameraForward;
            _isDashPressed = isDashed;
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
        /// ステートを切り替えるための専用のUpdate
        /// </summary>
        private void UpdateState()
        {
            if (_isGrounded == false)
            {
                _moveState = MoveState.Airborne;
            }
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
