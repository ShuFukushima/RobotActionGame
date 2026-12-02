using UnityEngine;
using UnityEngine.InputSystem;

namespace RobotActionGame
{
    public class PlayerMechaInput : MonoBehaviour
    {
        [Header("参照")]
        [Tooltip("カメラのトランスフォーム（未指定時はCamera.main）")]
        [SerializeField] private Transform _cameraTransform;

        /// <summary>同じオブジェクトから取得</summary>
        private IMechaLocomotion _locomotion;
        /// <summary>自動生成した Input System クラス</summary>
        private RobotInputActions _inputActions;


        /// <summary>
        /// ターンピックが放送されたら行うメソッド
        /// </summary>
        /// <param name="context"></param>
        private void OnQuickTurnPerformed(InputAction.CallbackContext context)
        {
            // ターンピック要求処理を記述
            // ターンピックが押された瞬間の前後左右移動を取得
            Vector2 rawInput = _inputActions.Mecha.Move.ReadValue<Vector2>();
            Vector3 desiredDir = CalculateWorldMoveDirection(rawInput); // 入力からターンピック入力時に移動したい方向を求める
            // ターンピックを呼び出す
            _locomotion?.RequestQuickTurn(desiredDir);

            // 動作確認用ログ
            Debug.Log($"QuickTurn! dir={desiredDir}");
        }

        private void Awake()
        {
            // 足回りのインターフェースを取得
            _locomotion = GetComponent<IMechaLocomotion>();
            // 入力クラスを生成
            _inputActions = new RobotInputActions();

            // _cameraTransform が null かつ Camera.main があれば代入
            if( _cameraTransform == null && Camera.main != null )
            {
                _cameraTransform = Camera.main.transform;
            }
        }

        private void OnEnable()
        {
            _inputActions.Mecha.Enable();   // Input Action を有効化
            _inputActions.Mecha.QuickTurn.performed += OnQuickTurnPerformed;    // OnQuickTurnPerformed をターンピックキー・ボタンが押された際に呼び出す
        }

        private void OnDisable()
        {
            _inputActions.Mecha.QuickTurn.performed -= OnQuickTurnPerformed;    // 登録したイベントを削除
            _inputActions.Mecha.Disable();  // Input Action を無効化
        }

        private void OnDestroy()
        {
            _inputActions?.Dispose();   // 後片付け
        }

        private void Update()
        {
            // 入力を読む
            Vector2 rawInput = _inputActions.Mecha.Move.ReadValue<Vector2>();
            bool isDashHeld = _inputActions.Mecha.Dash.IsPressed();

            // 移動方向を求める
            Vector3 moveDir = CalculateWorldMoveDirection(rawInput);
            Vector3 referenceForward = GetHorizontalCameraForward();

            // 現在の移動方向・基準正面・ダッシュ入力を更新する
            _locomotion?.SetMoveCommand(new MechaMoveCommand(moveDir, referenceForward, isDashHeld)); 
        }

        /// <summary>
        /// カメラの前方向を正規化して取得
        /// </summary>
        private Vector3 GetHorizontalCameraForward()
        {
            // 万が一カメラがない場合
            if(_cameraTransform  == null) return Vector3.forward;

            Vector3 camForward = _cameraTransform.forward;
            camForward.y = 0f;
            if(camForward.sqrMagnitude < 0.0001f)
            {
                camForward = Vector3.forward;
            }
            camForward = camForward.normalized;

            return camForward;
        }

        /// <summary>
        /// ワールド座標での移動方向を求める
        /// </summary>
        /// <param name="rawInput"></param>
        /// <returns></returns>
        private Vector3 CalculateWorldMoveDirection(Vector2 rawInput)
        {
            // カメラの正面方向を取得
            Vector3 camForward = GetHorizontalCameraForward();
            Vector3 camRight = Vector3.Cross(Vector3.up, camForward);    // 外積で横方向を取得
            // 移動方向を計算
            Vector3 moveDir = camForward * rawInput.y + camRight * rawInput.x;
            
            return Vector3.ClampMagnitude(moveDir, 1f);  // 斜め入力時に大きさが1を超えないようにする
        }
    }
}
