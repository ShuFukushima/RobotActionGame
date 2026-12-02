using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// 機体の足回り6状態
    /// </summary>
    public enum MechaMoveState
    {
        Idle,       // 停止中
        Walk,       // 二足歩行・あとずさり
        Dash,       // ローラーダッシュ
        DashDecel,  // ダッシュ後の減速中
        QuickTurn,  // ターンピック
        Airborne    // 空中
    }

    /// <summary>
    /// ターンピック発動時の種別
    /// </summary>
    public enum QuickTurnType
    {
        Turn,   // 方向入力あり
        Brake   // 方向入力なし または 正面ほぼ同方向での入力
    }

    /// <summary>
    /// 操縦側から足回りへマイフレーム渡すデータ型を定義
    /// </summary>
    public struct MechaMoveCommand
    {
        /// <summary>ワールド空間での目標移動方向（Y = 0, 長さ0.0～1.0へ正規化）</summary>
        public Vector3 MoveDirection { get; }
        /// <summary>基準正面入力（Y = 0, 単位ベクトル プレイヤーはカメラ前方向、AIは視線方向）</summary>
        public Vector3 ReferenceForward {  get; }
        /// <summary>ローラーダッシュ入力を続けているか</summary>
        public bool IsDashHeld {  get; }

        // コンストラクタ
        public MechaMoveCommand(Vector3 moveDirection, Vector3 referenceForward, bool isDashHeld)
        {
            MoveDirection = moveDirection;
            ReferenceForward = referenceForward;
            IsDashHeld = isDashHeld;
        }


    }
}
