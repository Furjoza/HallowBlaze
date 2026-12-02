using System;
using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;

namespace HallowBlaze.Core.Turns.Resolution
{
    /// <summary>Detached legal landing and exact hearing footprint; observing it performs no emission or turn.</summary>
    public sealed class StoneLandingOption
    {
        internal StoneLandingOption(GridPosition origin, GridPosition landing, IReadOnlyList<GridPosition> audibleCells)
        { Origin = origin; Landing = landing; AudibleCells = audibleCells; }
        /// <summary>Gets the pre-primary pocket/bag origin, or post-primary ground-use origin.</summary>
        public GridPosition Origin { get; }
        /// <summary>Gets the fixed empty walkable landing cell.</summary>
        public GridPosition Landing { get; }
        /// <summary>Gets the exact coordinate-ordered footprint computed by the board's emission model.</summary>
        public IReadOnlyList<GridPosition> AudibleCells { get; }
    }

    /// <summary>Shared stone-only grid validation, independent of presentation, item consumption and enemy planning.</summary>
    public sealed class StoneThrowQuery
    {
        /// <summary>Maximum Manhattan distance; intermediate obstacles do not block a throw.</summary>
        public const int Range = 3;
        /// <summary>Orthogonal hearing budget at the landing, not a player-origin interaction sound.</summary>
        public const int NoiseStrength = 4;
        /// <summary>Four accepted commands of lifetime, excluding the creation command; rejected commands never age it.</summary>
        public const int NoiseLifetime = 4;

        /// <summary>Reads legal empty-cell targeting without allocating emissions or modifying quantities, hearing or RNG.</summary>
        /// <param name="board">The authoritative board used by the eventual resolver.</param>
        /// <param name="origin">The source cell from which range is measured.</param>
        /// <param name="landing">The exact requested landing, never a replacement selected by the query.</param>
        /// <param name="option">The detached preview on success, otherwise null.</param>
        /// <param name="relocatedActor">An actor already validated to leave its old cell in the same ground-pickup primary.</param>
        /// <returns>Whether target geometry and one available emission are legal now; ownership is validated by the command owner.</returns>
        /// <exception cref="ArgumentNullException">The board is null.</exception>
        public bool TryGetLanding(BoardState board, GridPosition origin, GridPosition landing,
            out StoneLandingOption option, EntityId? relocatedActor = null)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            option = null;
            if (!board.Bounds.Contains(origin) || !board.Bounds.Contains(landing) || origin.Equals(landing) ||
                Math.Abs((long)origin.X - landing.X) + Math.Abs((long)origin.Y - landing.Y) > Range || !board.CanEmitNoises(1) ||
                !board.TryGetEntity(BoardLayer.Terrain, landing, out BoardEntityState terrain) || !terrain.Definition.Traits.IsWalkable ||
                board.TryGetEntity(BoardLayer.Obstacle, landing, out _) || board.TryGetEntity(BoardLayer.Item, landing, out _) ||
                board.TryGetEntity(BoardLayer.Actor, landing, out BoardEntityState actor) &&
                (!relocatedActor.HasValue || !actor.Id.Equals(relocatedActor.Value))) return false;
            option = new StoneLandingOption(origin, landing, board.PreviewNoise(landing, NoiseStrength));
            return true;
        }
    }
}