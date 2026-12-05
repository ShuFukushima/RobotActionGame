using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// プレイヤーの入力を受け取り、カメラを考慮した数値に変換する
    /// </summary>
    public class PlayerMechaInput : MonoBehaviour
    {
        [Header("参照")]
        [Tooltip("プレイヤーの入力")]
        [SerializeField] private RobotInputActions _inputActions;
        [Tooltip("移動の基準となるカメラ位置")]
        [SerializeField] private Transform _camera;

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

        private void Update()
        {

            // インプットを受け取る
            //Vector2 test = _inputActions.Mecha.Move.ReadValue<Vector2>(); // こんな感じで受け取れる

            // インプットとカメラから移動方向を算出

            // 変数に入力と移動方向の情報をまとめて、publicメソッドで参照させる？
        }


    }
}
