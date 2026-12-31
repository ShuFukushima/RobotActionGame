using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// プレイヤーの入力を受け取り、カメラを考慮した数値に変換する
    /// </summary>
    public class PlayerMechaInput : MonoBehaviour
    {
        [Header("参照")]
        [Tooltip("移動の基準となるカメラ位置")]
        [SerializeField] private Transform _camera;
        [Tooltip("入力から実際にPAを移動させるクラス")]
        [SerializeField] private MechaMovement _mechaMovement;
        [Tooltip("プレイヤーのカメラ")]
        [SerializeField] private MechaCamera _mechaCamera;
        [Tooltip("上半身を回すために Ray が当たった先を受け渡す")]
        [SerializeField] private MechaAim _mechaAim;

        /// <summary>プレイヤーの入力</summary>
        private RobotInputActions _inputActions;

        private void Awake()
        {
            _inputActions = new RobotInputActions();    // インスタンスを作成
        }

        private void OnEnable()
        {
            _inputActions.Enable(); // 入力の受付を開始する
        }

        private void OnDisable()
        {
            _inputActions.Disable();    // 入力の受付を終える
        }

        private void OnDestroy()
        {
            _inputActions.Dispose();
        }

        private void Update()
        {
            // 入力を受け取る
            Vector2 horizontalInput = _inputActions.Mecha.Move.ReadValue<Vector2>();// 水平方向の移動入力
            bool isDashPressed = _inputActions.Mecha.Dash.IsPressed();              // ローラーダッシュキーの押下状態
            // カメラの方向を取得
            Vector3 cameraForward = _camera.forward;    // カメラ前向き
            Vector3 cameraRight = _camera.right;        // カメラ右向き
            // カメラのVector3のYを0にして正規化する
            cameraForward.y = 0f;
            cameraForward.Normalize();
            cameraRight.y = 0f;
            cameraRight.Normalize();
            // ワールド座標系で進みたい方向と大きさにする
            Vector3 moveDir = cameraForward * horizontalInput.y + cameraRight * horizontalInput.x;  // ワールド座標系での進みたい方向を出す
            moveDir = Vector3.ClampMagnitude(moveDir, 1.0f);                                        // 長さが1を超えるときだけ1にする（パッドの少し倒した時用）
            // 入力情報を受け渡す
            if (_inputActions.Mecha.QuickTurn.WasPressedThisFrame())
            {
                _mechaMovement.RequestQuickTurn();
            }   // ターンピックが押下された瞬間のみ呼び出す
            
            _mechaMovement.SetInputInfo(moveDir, cameraForward, isDashPressed); // 変換した方向を受け渡す
            // 視点入力があるかどうかを判定する
            Vector2 aimMove = _inputActions.Mecha.CameraRotate.ReadValue<Vector2>();   // カメラの動きを受け取る
            bool isAimMoving = false;

            if(aimMove.magnitude > 0.01f)
            {
                isAimMoving = true;
            }   // 少しでも動いていれば真を返す
            // 視点と移動、ロックオン、視点移動情報を受け渡す
            _mechaAim.SetAimPoint(_mechaCamera.AimPoint, _mechaMovement.IsMoving(), false, isAimMoving);

        }
    }
}
