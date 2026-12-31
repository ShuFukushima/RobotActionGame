using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// 上半身の回転を制御するクラス
    /// </summary>
    public class MechaAim : MonoBehaviour
    {
        [SerializeField] private MechaData _mechaData;
        [Tooltip("上半身を回転させる腰パーツ")]
        [SerializeField] private GameObject _waist;
        /// <summary>上半身の目標となる地点</summary>
        private Vector3 _aimPoint;
        /// <summary>シーン開始時の腰の回転を保存</summary>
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
            
            // 上半身の向きとカメラの向きがどれくらいずれているのかを求める
            Vector3 targetPoint = _aimPoint - _waist.transform.position;
            targetPoint.y = 0f;
            // 目標地点まで腰を回転させる
            float rotDiff = Vector3.SignedAngle(transform.forward, targetPoint, Vector3.up);                                // ずれを求める
            rotDiff = Mathf.Clamp(rotDiff, -_mechaData.MaxWaistAngle, _mechaData.MaxWaistAngle);                            // 回転を制限
            _currentWaistYaw = Mathf.MoveTowards(_currentWaistYaw, rotDiff, _mechaData.WaistRotateSpeed * Time.deltaTime);  // 回転速度に合わせて回転させる
            _waist.transform.localRotation = _localRot * Quaternion.AngleAxis(_currentWaistYaw, Vector3.forward);           // 腰を回転させる
        }
    }
}
