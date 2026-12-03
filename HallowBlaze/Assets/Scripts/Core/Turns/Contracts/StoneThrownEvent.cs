using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;

namespace HallowBlaze.Core.Turns.Contracts
{
    /// <summary>One accepted unit consumed into an exact landing; it creates neither damage nor a recoverable ground stone.</summary>
    public sealed class StoneThrownEvent : GameEvent
    {
        /// <summary>Captures the committed origin, pile accounting and same immutable noise used by Listener hearing.</summary>
        public StoneThrownEvent(EntityId playerId, string instanceId, GridPosition origin, int remainingQuantity, BoardNoise noise)
        { PlayerId = playerId; InstanceId = instanceId; Origin = origin; RemainingQuantity = remainingQuantity; Noise = noise; }
        /// <summary>Gets the stable ordered presentation tag.</summary>
        public override string EventType => "StoneThrown";
        /// <summary>Gets the board-local throwing player.</summary>
        public EntityId PlayerId { get; }
        /// <summary>Gets the consumed pile's stable identity, including when its last unit removed the pile.</summary>
        public string InstanceId { get; }
        /// <summary>Gets the validated source cell before its owning primary, or after ground entry.</summary>
        public GridPosition Origin { get; }
        /// <summary>Gets units left immediately after this throw, zero when the source pile was exhausted.</summary>
        public int RemainingQuantity { get; }
        /// <summary>Gets the exact emitted landing footprint; replay must not recompute it or emit another signal.</summary>
        public BoardNoise Noise { get; }
    }
}