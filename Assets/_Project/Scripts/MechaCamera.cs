using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// カメラの設定を行う
    /// </summary>
    public class MechaCamera : MonoBehaviour
    {
        private void Awake()
        {
            // プレイ開始時にカーソル設定
            Cursor.lockState = CursorLockMode.Locked;   // カーソルを中央に固定
            Cursor.visible = false;                     // カーソルを非表示
        }
    }
}
