using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// 上半身の回転を制御するクラス
    /// </summary>
    public class MechaAim : MonoBehaviour
    {
        [SerializeField] private MechaData _mechaData;
        /// <summary>上半身の目標となる地点</summary>
        private Vector3 _aimPoint;
        /// <summary>回転させる腰パーツ</summary>
        private GameObject _waist;
        private Quaternion _localRot;
        private float _currentWaistYaw;


        /// <summary>
        /// 目標照準点を受け取る窓口
        /// </summary>
        /// <param name="aimPoint"></param>
        public void GetAimPoint(Vector3 aimPoint)
        {
            _aimPoint = aimPoint;
        }

        private void Awake()
        {
            _localRot = _waist.transform.localRotation;
        }

        // 毎フレーム Waist を目標角へ一定速度で回転させて最大角度で止める処理

        private void Update()
        {
            // 上半身の向きを制御する
            if (_aimPoint.magnitude < 0.0001f)
            {
                return;
            }   // 入力がない場合は何もしない



            Vector3 targetPoint = _aimPoint - _waist.transform.position;
            targetPoint.y = 0f;
            //Quaternion targetRot = Quaternion.LookRotation(targetPoint);  // 向きたい方向を入力から作成する
            // 初期位置からどれくらいずれているかを求める
            float rotDiff = Vector3.SignedAngle(Camera.main.transform.forward, targetPoint, Vector3.up);    // ずれを求める
            Mathf.Clamp(rotDiff, -_mechaData.MaxWaistAngle, _mechaData.MaxWaistAngle);                      // 回転を制限
            Mathf.MoveTowards(_currentWaistYaw, rotDiff, _mechaData.WaistRotateSpeed * Time.deltaTime);

        }
    }
}
