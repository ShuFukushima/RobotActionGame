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
        /// <summary>ダッシュ押下状態</summary>
        private bool _isDashed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();    // Rigidbodyを取得
            _rb.mass = _mechaData.Mass;         // 質量を設定から反映
        }

        private void FixedUpdate()
        {
            Move();     // 移動
            Rotate();   // 回転

        }

        /// <summary>
        /// 移動をまとめたメソッド
        /// </summary>
        private void Move()
        {
            // 物理的な力を適用する
            float walkForce = _moveDir.magnitude * _mechaData.WalkForce;    // 力の大きさを求める
            _rb.AddForce(transform.forward * walkForce);                    // 現在の機体の向きに対して入力された力を加える
            // 抵抗を加える
            Vector3 horizontalVelocity = _rb.linearVelocity;// 現在の速度を取り出す
            horizontalVelocity.y = 0f;                      // y方向を0にする
            Vector3 dragVel = -horizontalVelocity;          // 現在の速度の反対を求める
            _rb.AddForce(dragVel * _mechaData.WalkDrag);    // 抵抗をかけて適用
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

            // SphereCast の情報から、接地しているかどうかを判定する

            // 接地情報に合わせてState を更新
        }
    }
}
