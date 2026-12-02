using System;
using UnityEngine;

namespace RobotActionGame
{
    /// <summary>
    /// メカの足回りに対するインターフェース
    /// </summary>
    public interface IMechaLocomotion
    {
        // 命令メソッド
        /// <summary>
        /// 現在の移動方向・基準正面・ダッシュ入力を更新する
        /// </summary>
        /// <param name="command"></param>
        void SetMoveCommand(MechaMoveCommand command);

        /// <summary>
        /// ターンピックを1回予約する（方向入力無しならVector3.zero）
        /// </summary>
        /// <param name="desiredDirection"></param>
        void RequestQuickTurn(Vector3 desiredDirection);

        /// <summary>
        /// 外部（105mm砲など）から通常移動をロック/解除する
        /// </summary>
        /// <param name="isLocked"></param>
        void SetMovementLocked(bool isLocked);

        // 状態参照プロパティ
        MechaMoveState CurrentState { get; }
        bool IsGrounded { get; }
        bool IsStationary { get; }
        bool IsMovingBackward { get; }
        float CurrentHorizontalSpeed { get; }
        float QuickTurnCooldownRemaining { get; }

        // イベント
        // 前の状態、新しい状態を通知
        event Action<MechaMoveState, MechaMoveState> OnStateChanged;
        // ターンピックの種別と目標方向を通知
        event Action<QuickTurnType, Vector3> OnQuickTurnStarted;
        // 着地した瞬間を通知
        event Action OnLanded;
    }
}
