using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// カメラの設定を行う
    /// </summary>
    public class MechaCamera : MonoBehaviour
    {
        [Tooltip("レイヤー設定（自機除外用）")]
        [SerializeField] private LayerMask _aimTargetLayer;
        [Header("照準最大・最小距離")]
        [Tooltip("最大照準距離（m）")]
        [SerializeField] private float _maxAimLen = 500.0f;
        [Tooltip("最小照準距離（m）")]
        [SerializeField] private float _minAimLen = 1.0f;
        /// <summary>カメラの参照</summary>
        private Transform _camera;
        /// <summary>Ray が当たった先の座標</summary>
        private Vector3 _aimPoint;
        /// <summary>Ray が当たった先のカメラからの距離</summary>
        private float _aimDistance;

        private void Awake()
        {
            // プレイ開始時にカーソル設定
            Cursor.lockState = CursorLockMode.Locked;   // カーソルを中央に固定
            Cursor.visible = false;                     // カーソルを非表示
            // カメラの参照
            _camera = Camera.main.transform;
        }

        private void LateUpdate()
        {
            // Ray がヒットし、最小照準距離以上ならば
            if (Physics.Raycast(_camera.position, _camera.forward, out RaycastHit hit, _maxAimLen, _aimTargetLayer))
            {
                if(hit.distance < _minAimLen)
                {
                    _aimPoint = _camera.position + _camera.forward * _minAimLen;
                    _aimDistance = -1.0f;
                }   // 最小照準距離未満なら
                else
                {
                    _aimPoint = hit.point;      // 当たった先の座標を記録                
                    _aimDistance = hit.distance;// 当たった先のカメラからの距離を取得
                }   // 最小照準距離以上なら
            }   // Ray が当たった場合
            else
            {
                _aimPoint = _camera.position + _camera.forward * _maxAimLen;
                _aimDistance = -1.0f;
            }   // Ray が当たらなかった場合
        }

        // プロパティ
        /// <summary>Ray が当たった先の座標</summary>
        public Vector3 AimPoint => _aimPoint;
        /// <summary>Ray が当たった先のカメラからの距離</summary>
        public float AimDistance => _aimDistance;

        // 描画専用のメソッドに分離する
        private void OnDrawGizmos()
        {
            // 再生中以外はコンポーネントが初期化されていない可能性があるため処理をスキップする
            if (!Application.isPlaying) return;

            // Ray を表示する
            if (_aimDistance != -1.0f)
            {
                // 線を描画
                Gizmos.color = Color.green;                                         // ヒット時は緑色
                Gizmos.DrawRay(_camera.position, _camera.forward * _aimDistance);   // カメラの正面から線を描画
                Gizmos.DrawWireSphere(_aimPoint, 1.0f);                             // ヒット位置も示す
            }   // Hit したら緑
            else
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(_camera.position, _aimPoint);
                Gizmos.DrawWireSphere(_aimPoint, 1.0f);
            }   // Hit しなければ最大距離まで赤色で
        }
    }
}
