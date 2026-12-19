using System;

namespace HallowBlaze.Core.World
{
    /// <summary>Defines the shared terrain behavior of a directed road independently of its name and destination.</summary>
    public sealed class BiomeDefinition
    {
        /// <summary>Gets the forest biome, which keeps the ordinary floor unchanged.</summary>
        public static BiomeDefinition Forest { get; } = new BiomeDefinition("temperate-forest", "Forest", false);

        /// <summary>Gets the cold biome, which covers ordinary floor in snow.</summary>
        public static BiomeDefinition ColdZone { get; } = new BiomeDefinition("cold-zone", "Cold zone", true);

        private BiomeDefinition(string id, string displayName, bool coversOrdinaryFloorWithSnow)
        {
            Id = id;
            DisplayName = displayName;
            CoversOrdinaryFloorWithSnow = coversOrdinaryFloorWithSnow;
        }

        /// <summary>Gets the stable identifier persisted by the world catalogue.</summary>
        public string Id { get; }

        /// <summary>Gets the display label, which is not part of road identity.</summary>
        public string DisplayName { get; }

        /// <summary>Gets whether ordinary floor uses snow appearance and footstep propagation.</summary>
        public bool CoversOrdinaryFloorWithSnow { get; }

        /// <summary>Resolves an explicit biome ID, preserving null for legacy roads without an authored biome.</summary>
        /// <exception cref="ArgumentException">The explicit biome ID is unknown.</exception>
        public static BiomeDefinition Resolve(string id)
        {
            if (id == null) return null;
            if (id == Forest.Id) return Forest;
            if (id == ColdZone.Id) return ColdZone;
            throw new ArgumentException("Unknown route biome: " + id, nameof(id));
        }
    }
}