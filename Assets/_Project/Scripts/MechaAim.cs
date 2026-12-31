using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// 上半身の回転を制御するクラス
    /// </summary>
    public class MechaAim : MonoBehaviour
    {
        [Tooltip("機体の各種諸源データ")]
        [SerializeField] private MechaData _mechaData;
        [Tooltip("上半身を回転させる腰パーツ")]
        [SerializeField] private GameObject _waist;
        /// <summary>上半身の目標となる地点</summary>
        private Vector3 _aimPoint;
        /// <summary>シーン開始時の腰の回転を保存</summary>
        private Quaternion _localRot;
        /// <summary>現在の上半身の回転</summary>
        private float _currentWaistYaw;
        /// <summary>現在動いているか</summary>
        private bool _isMoving;
        /// <summary>ロックオン状態か</summary>
        private bool _isLockedOn;
        /// <summary>カメラが回っているか</summary>
        private bool _isCameraRotating;
        /// <summary>視点操作をしていない時間</summary>
        private float _currentCameraTime;

        private void Awake()
        {
            _localRot = _waist.transform.localRotation;
        }

        // 毎フレーム Waist を目標角へ一定速度で回転させて最大角度で止める処理

        private void Update()
        {            
            // 上半身の向きとカメラの向きがどれくらいずれているのかを求める
            Vector3 targetPoint = _aimPoint - _waist.transform.position;
            targetPoint.y = 0f;

            // 上半身の向きを制御する
            if (targetPoint.magnitude < 0.0001f)
            {
                return;
            }   // 入力がない場合は何もしない

            // 目標地点まで腰を回転させる
            float rotDiff = Vector3.SignedAngle(transform.forward, targetPoint, Vector3.up);                                // ずれを求める
            rotDiff = Mathf.Clamp(rotDiff, -_mechaData.MaxWaistAngle, _mechaData.MaxWaistAngle);                            // 回転を制限
            _currentWaistYaw = Mathf.MoveTowards(_currentWaistYaw, rotDiff, _mechaData.WaistRotateSpeed * Time.deltaTime);  // 回転速度に合わせて回転させる
            _waist.transform.localRotation = _localRot * Quaternion.AngleAxis(_currentWaistYaw, Vector3.forward);           // 腰を回転させる
            // 視点移動していない場合の処理

            // 入力情報から現在視点入力があるかどうかを確認する

            // 視点入力があるかどうかに応じて秒数を変化させる

            // 一定時間以上であれば目標角度（rotDiff）を0にする
            // 多分この処理は目標地点まで腰を回転させる、という奴の上に持ってくるべきだな
        }

        /// <summary>
        /// 目標照準点を受け取る窓口
        /// </summary>
        /// <param name="aimPoint"></param>
        public void SetAimPoint(Vector3 aimPoint, bool isMoving, bool isLockedOn, bool isCameraRotating)
        {
            _aimPoint = aimPoint;
            _isMoving = isMoving;
            _isLockedOn = isLockedOn;
            _isCameraRotating = isCameraRotating;
        }
    }
}
