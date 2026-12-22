using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// 上半身の回転を制御するクラス
    /// </summary>
    public class MechaAim : MonoBehaviour
    {
        /// <summary>上半身の目標となる地点</summary>
        private Vector3 _aimPoint;

        /// <summary>
        /// 目標照準点を受け取る窓口
        /// </summary>
        /// <param name="aimPoint"></param>
        public void GetAimPoint(Vector3 aimPoint)
        {
            _aimPoint = aimPoint;
        }

        // 毎フレーム Waist を目標角へ一定速度で回転させて最大角度で止める処理
    }
}
