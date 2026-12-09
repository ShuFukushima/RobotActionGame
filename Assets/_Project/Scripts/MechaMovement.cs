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
        private bool _isDashed;
        /// <summary>現在のステート</summary>
        private MoveState _moveState = MoveState.Idle;
        /// <summary>接地面の法線ベクトル</summary>
        private Vector3 _groundNormal = Vector3.up;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();    // Rigidbodyを取得
            _rb.mass = _mechaData.Mass;         // 質量を設定から反映
        }

        private void FixedUpdate()
        {
            GroundCheck();  // 地面との接触判定
            UpdateState();  // ステートを切り替える
            // 各状態に応じて行動を決定
            switch (_moveState)
            {
                // 空中にいる場合
                case MoveState.Airborne:
                    _rb.useGravity = true;  // 重力を加える（下に落ちる）
                    break;
                // 待機状態の場合
                case MoveState.Idle:
                    _rb.useGravity = false; // 重力を無効にする（坂でずり落ちない）
                    Move();     // 移動
                    Rotate();   // 回転
                    break;
            }

        }

        /// <summary>
        /// 入力情報を受け取るためのメソッド
        /// </summary>
        public void SetInputInfo(Vector3 moveDir, Vector3 cameraForward)
        {
            _moveDir = moveDir;
            _cameraForward = cameraForward;
        }

        /// <summary>
        /// 移動をまとめたメソッド
        /// </summary>
        private void Move()
        {
            // 物理的な力を適用する
            Vector3 walkDir = Vector3.ProjectOnPlane(transform.forward, _groundNormal).normalized;  // 接地面の向きに沿った方向を作成する
            float walkForce = _moveDir.magnitude * _mechaData.WalkForce;                            // 力の大きさを求める
            _rb.AddForce(walkDir * walkForce);                                                      // 現在の機体の向きに対して入力された力を加える
            // 抵抗を加える
            Vector3 currentVelocity = _rb.linearVelocity;   // 現在の速度を取り出す
            Vector3 dragVel = -currentVelocity;             // 現在の速度の反対を求める
            _rb.AddForce(dragVel * _mechaData.WalkDrag);    // 抵抗をかけて適用
        }

        /// <summary>
        /// 回転をまとめたメソッド
        /// </summary>
        private void Rotate()
        {
            // 下半身の向きを制御する
            if (_moveDir.magnitude < 0.0001f)
            {
                return;
            }   // 入力がない場合は何もしない

            Quaternion targetRot = Quaternion.LookRotation(_moveDir);    // 向きたい方向を入力から作成する
            Quaternion deltaRot = Quaternion.RotateTowards(
                    _rb.rotation,
                    targetRot,
                    _mechaData.WalkRotateSpeed * Time.fixedDeltaTime);  // 現在の回転から少しずつ近づける回転を作成する
            _rb.MoveRotation(deltaRot);                                 // 回転を反映する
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

            // SphereCast の接触情報から、接地しているかどうかを判定する
            if (Physics.SphereCast(origin, radius, direction, out hit, distance, layerMask))
            {
                if (Vector3.Angle(Vector3.up, hit.normal) <= _mechaData.MaxClimbAngle)
                {
                    _isGrounded = true;             // 接地判定を真に
                    _groundNormal = hit.normal;     // 接地面の法線方向を更新
                }   // 接触しており、かつ、急斜面でないなら接地している
            }       
            else
            {
                _isGrounded = false;            // 接地判定を偽に
                _groundNormal = Vector3.up;     // 接地面の法線方向を初期化
            }   // GroundLayer に接触していない場合はステートを空中判定に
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
