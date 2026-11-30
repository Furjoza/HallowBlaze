namespace HallowBlaze.Core.State
{
    /// <summary>Trusted stone-only pile identity and geometry; declaring content grants no starting items or drops.</summary>
    public static class StoneItemContent
    {
        /// <summary>Stable content reference shared by carried and ground stone piles.</summary>
        public const string DefinitionId = "consumable.stone";
        /// <summary>Stable reference to the targeted throw operation, never a resource restoration.</summary>
        public const string EffectId = "stone.throw";
        /// <summary>Maximum units occupying one main-grid cell or one pocket.</summary>
        public const int MaximumQuantity = 5;
        /// <summary>Gets the immutable one-cell pocket-eligible pile definition without allocating an instance.</summary>
        public static ItemDefinition Definition { get; } = new ItemDefinition(
            DefinitionId, 1, 1, "stone", "distraction", true, EffectId);
    }
}