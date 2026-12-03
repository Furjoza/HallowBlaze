using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HallowBlaze.Core.Persistence.Dto;
using HallowBlaze.Core.Persistence.Mapping;
using HallowBlaze.Core.State;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace HallowBlaze.Core.Persistence
{
    /// <summary>
    /// Serializes and validates current profile and run persistence documents.
    /// </summary>
    public static class PersistenceJsonSerializer
    {
        private static readonly JsonSerializerSettings SerializerSettings =
            new JsonSerializerSettings
            {
                Culture = CultureInfo.InvariantCulture,
                Formatting = Formatting.Indented,
                MissingMemberHandling = MissingMemberHandling.Error,
                NullValueHandling = NullValueHandling.Include
            };

        /// <summary>Serializes all durable knowledge, including recognized fixed sources, as a schema v4 document.</summary>
        /// <param name="profile">The validated profile to serialize.</param>
        /// <returns>The profile JSON document.</returns>
        public static string SerializeProfile(ProfileState profile)
        {
            return Serialize(ProfileStateMapper.ToCurrentDto(profile));
        }

        /// <summary>Restores durable knowledge or migrates older profiles without inferring new observations or sources.</summary>
        /// <param name="json">The profile JSON document.</param>
        /// <returns>The materialized profile.</returns>
        public static ProfileState DeserializeProfile(string json)
        {
            JObject document = ParseDocument(json);
            int version = ReadSchemaVersion(document);
            if (version == ProfileStateDto.CurrentSchemaVersion)
                return ProfileStateMapper.FromDto(Deserialize<ProfileStateDto>(json, version));
            if (version == ProfileStateV3Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(ProfileStateV3Dto), string.Empty);
                return ProfileStateMapper.FromCurrentDto(Deserialize<ProfileStateV3Dto>(json, version));
            }
            DtoValidation.RequireCurrentSchemaVersion(version, CurrentProfileSchemaVersion);
            ValidateTravelTokenTypes(document, typeof(ProfileStateV4Dto), string.Empty);
            return ProfileStateMapper.FromCurrentDto(Deserialize<ProfileStateV4Dto>(json, version));
        }

        internal const int CurrentProfileSchemaVersion = ProfileStateV4Dto.CurrentSchemaVersion;
        internal const int CurrentRunSchemaVersion = RunStateV11Dto.CurrentSchemaVersion;

        /// <summary>Writes the validated v10 run boundary including the route observation checkpoint.</summary>
        public static string SerializeRun(RunState run)
        {
            return SerializeTravelRun(run);
        }

        /// <summary>Reads v1-v10 with empty default item content; nonempty inventory requires the trusted-content overload.</summary>
        public static RunState DeserializeRun(string json)
        {
            return DeserializeTravelRun(json);
        }

        /// <summary>Reads v1-v10 using trusted content; older formats start with no retained route observations.</summary>
        /// <exception cref="ArgumentNullException">The trusted content is null.</exception>
        /// <exception cref="PersistenceDataException">The schema, boundary or any required inventory reference is invalid.</exception>
        public static RunState DeserializeRun(string json, InventoryContent content) => DeserializeTravelRun(json, content);

        /// <summary>Writes all carried ownership and one resource configuration; no mid-board snapshot or draft is implied.</summary>
        public static string SerializeTravelRun(RunState run)
        {
            var prior = RunStateV9Mapper.ToDto(run);
            var dto = new RunStateV11Dto
            {
                SchemaVersion = CurrentRunSchemaVersion,
                Inventory = prior.Inventory,
                TakenToolSourceIds = run.TakenToolSourceIds.ToArray(),
                ToolSourceExchanges = run.ToolSourceExchanges.Select(exchange => new ToolSourceExchangeDto
                {
                    SourceId = exchange.SourceId, LegId = exchange.LegId, InstanceId = exchange.Tool.InstanceId,
                    DefinitionId = exchange.Tool.DefinitionId, Charges = exchange.Tool.Charges
                }).ToArray(),
                ActiveObservations = run.ActiveLeg?.ResourceObservations.Select(value => new SegmentResourceObservationDto
                    { SegmentId = value.Key, Counts = ProfileStateMapper.WriteCounts(value.Value) }).ToArray() ?? Array.Empty<SegmentResourceObservationDto>(),
                CompletedObservations = run.CompletedResourceObservations.Select(ProfileStateMapper.WriteObservation).ToArray()
            };
            RunStateV9Mapper.CopyBoundary(prior, dto);
            return Serialize(dto);
        }

        /// <summary>Reads v1-v10 with empty default content, retaining historical resource and RNG migration rules.</summary>
        /// <exception cref="PersistenceDataException">Schema, JSON structure or required references are invalid.</exception>
        public static RunState DeserializeTravelRun(string json) => DeserializeTravelRun(json, InventoryContent.Empty);

        /// <summary>Restores complete carried ownership against caller-supplied content; never drops unknown items or effects.</summary>
        /// <exception cref="ArgumentNullException">The trusted content is null.</exception>
        /// <exception cref="PersistenceDataException">Schema, JSON structure or required references are invalid.</exception>
        public static RunState DeserializeTravelRun(string json, InventoryContent content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            RunState run = ReadTravelRun(json, content);
            if (!ReferenceEquals(run.InventoryContent, content))
                run.RestoreInventoryState(content, run.InventoryRevision, run.Inventory.Placements, run.ItemSplitSequence);
            return run;
        }

        private static RunState ReadTravelRun(string json, InventoryContent content)
        {
            JObject document = ParseDocument(json);
            int version = ReadSchemaVersion(document);
            if (version == RunStateDto.CurrentSchemaVersion)
                return RunStateV2Mapper.FromDto(RunStateV1Migration.Migrate(Deserialize<RunStateDto>(json, version)));
            if (version == RunStateV2Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV2Dto), string.Empty);
                return RunStateV2Mapper.FromDto(Deserialize<RunStateV2Dto>(json, version));
            }
            if (version == RunStateV3Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV3Dto), string.Empty);
                return RunStateV3Mapper.FromDto(Deserialize<RunStateV3Dto>(json, version));
            }
            if (version == RunStateV4Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV4Dto), string.Empty);
                return RunStateV4Mapper.FromDto(Deserialize<RunStateV4Dto>(json, version));
            }
            if (version == RunStateV5Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV5Dto), string.Empty);
                return RunStateV5Mapper.FromDto(Deserialize<RunStateV5Dto>(json, version));
            }
            if (version == RunStateV6Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV6Dto), string.Empty);
                return RunStateV6Mapper.FromDto(Deserialize<RunStateV6Dto>(json, version));
            }
            if (version == RunStateV7Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV7Dto), string.Empty);
                return RunStateV7Mapper.FromDto(Deserialize<RunStateV7Dto>(json, version));
            }
            if (version == RunStateV8Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV8Dto), string.Empty);
                return RunStateV8Mapper.FromDto(Deserialize<RunStateV8Dto>(json, version), content);
            }
            if (version == RunStateV9Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV9Dto), string.Empty);
                return RunStateV9Mapper.FromDto(Deserialize<RunStateV9Dto>(json, version), content);
            }
            RunStateV10Dto dto;
            if (version == RunStateV10Dto.CurrentSchemaVersion)
            {
                ValidateTravelTokenTypes(document, typeof(RunStateV10Dto), string.Empty);
                dto = Deserialize<RunStateV10Dto>(json, version);
            }
            else
            {
                DtoValidation.RequireCurrentSchemaVersion(version, CurrentRunSchemaVersion);
                ValidateTravelTokenTypes(document, typeof(RunStateV11Dto), string.Empty);
                dto = Deserialize<RunStateV11Dto>(json, version);
            }
            dto.SchemaVersion = RunStateV9Dto.CurrentSchemaVersion;
            RunState run = RunStateV9Mapper.FromDto(dto, content);
            try
            {
                var observed = new Dictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.Ordinal);
                foreach (var value in dto.ActiveObservations)
                {
                    if (value == null || value.SegmentId == null || !observed.TryAdd(value.SegmentId, ProfileStateMapper.ReadCounts(value.Counts)))
                        DtoValidation.ThrowInvalidValue("activeResourceObservations");
                }
                if (observed.Count != 0)
                {
                    ActiveRouteLegState leg = run.ActiveLeg;
                    if (leg == null) DtoValidation.ThrowInvalidValue("activeResourceObservations");
                    run.RestoreTravelState(run.CompletedDayCount, run.ReachedCheckpointNodeId, run.TraversalSequence, run.TravelHistory,
                        new ActiveRouteLegState(leg.LegId, leg.EdgeId, leg.FromNodeId, leg.ToNodeId, leg.Segments, leg.DayNumber,
                            leg.SegmentIndex, leg.CompletedSegmentCount, leg.IntroState, leg.BoardPlan, observed));
                }
                run.RestoreCompletedResourceObservations(dto.CompletedObservations.Select(ProfileStateMapper.ReadObservation));
                if (dto is RunStateV11Dto current)
                {
                    ProfileStateMapper.RestoreSourceIds(current.TakenToolSourceIds, run.MarkToolSourceTaken, "takenToolSourceIds");
                    foreach (ToolSourceExchangeDto exchange in current.ToolSourceExchanges)
                    {
                        if (exchange == null || !run.RecordToolSourceExchange(new ToolSourceExchange(exchange.SourceId, exchange.LegId,
                            new ToolInstanceState(exchange.InstanceId, exchange.DefinitionId, exchange.Charges))))
                            DtoValidation.ThrowInvalidValue("toolSourceExchanges");
                    }
                }
                return run;
            }
            catch (ArgumentException) { DtoValidation.ThrowInvalidValue("routeResourceObservations"); return null; }
        }

        private static void ValidateTravelTokenTypes(JToken token, Type expectedType, string path)
        {
            if (token == null || token.Type == JTokenType.Null)
                return;
            expectedType = Nullable.GetUnderlyingType(expectedType) ?? expectedType;
            if (expectedType == typeof(int) || expectedType == typeof(string) || expectedType == typeof(bool))
            {
                JTokenType required = expectedType == typeof(int) ? JTokenType.Integer :
                    expectedType == typeof(bool) ? JTokenType.Boolean : JTokenType.String;
                if (token.Type != required)
                    DtoValidation.ThrowInvalidValue(path);
                if (expectedType == typeof(int) && !int.TryParse(token.ToString(Formatting.None),
                    System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _))
                    DtoValidation.ThrowInvalidValue(path);
                return;
            }
            if (expectedType.IsArray)
            {
                if (!(token is JArray array))
                {
                    DtoValidation.ThrowInvalidValue(path);
                    return;
                }
                for (int index = 0; index < array.Count; index++)
                    ValidateTravelTokenTypes(array[index], expectedType.GetElementType(), path + "[" + index + "]");
                return;
            }
            if (!(token is JObject document))
            {
                DtoValidation.ThrowInvalidValue(path);
                return;
            }
            var contract = (JsonObjectContract)JsonSerializer.Create(SerializerSettings).ContractResolver.ResolveContract(expectedType);
            foreach (JProperty field in document.Properties())
            {
                string fieldPath = path.Length == 0 ? field.Name : path + "." + field.Name;
                JsonProperty property = contract.Properties.GetProperty(field.Name, StringComparison.Ordinal);
                if (property == null || property.Ignored)
                    DtoValidation.ThrowInvalidValue(fieldPath);
                ValidateTravelTokenTypes(field.Value, property.PropertyType, fieldPath);
            }
        }

        private static string Serialize<T>(T dto)
        {
            return JsonConvert.SerializeObject(dto, SerializerSettings);
        }

        private static T Deserialize<T>(string json, int currentSchemaVersion)
        {
            JObject document = ParseDocument(json);
            ValidateSchemaVersion(document, currentSchemaVersion);

            try
            {
                JsonSerializer serializer = JsonSerializer.Create(SerializerSettings);
                T dto = document.ToObject<T>(serializer);
                if (dto == null)
                {
                    throw new PersistenceDataException(
                        PersistenceDataError.InvalidJson,
                        string.Empty,
                        "The persisted document could not be read.");
                }

                return dto;
            }
            catch (JsonSerializationException)
            {
                throw new PersistenceDataException(
                    PersistenceDataError.MissingField,
                    string.Empty,
                    "The persisted document has missing or invalid fields.");
            }
        }

        private static JObject ParseDocument(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new PersistenceDataException(
                    PersistenceDataError.EmptyDocument,
                    string.Empty,
                    "The persisted document is empty.");
            }

            try
            {
                using (StringReader stringReader = new StringReader(json))
                using (JsonTextReader jsonReader = new JsonTextReader(stringReader))
                {
                    jsonReader.DateParseHandling = DateParseHandling.None;
                    JToken token = JToken.ReadFrom(
                        jsonReader,
                        new JsonLoadSettings
                        {
                            DuplicatePropertyNameHandling =
                                DuplicatePropertyNameHandling.Error,
                            LineInfoHandling = LineInfoHandling.Load
                        });

                    if (jsonReader.Read() || !(token is JObject document))
                    {
                        throw new PersistenceDataException(
                            PersistenceDataError.InvalidJson,
                            string.Empty,
                            "The persisted document must be one JSON object.");
                    }

                    return document;
                }
            }
            catch (JsonReaderException)
            {
                throw new PersistenceDataException(
                    PersistenceDataError.InvalidJson,
                    string.Empty,
                    "The persisted document is not valid JSON.");
            }
        }

        private static void ValidateSchemaVersion(
            JObject document,
            int currentSchemaVersion)
        {
            DtoValidation.RequireCurrentSchemaVersion(ReadSchemaVersion(document), currentSchemaVersion);
        }

        private static int ReadSchemaVersion(JObject document)
        {
            if (!document.TryGetValue(
                    "schemaVersion",
                    StringComparison.Ordinal,
                    out JToken versionToken))
            {
                throw new PersistenceDataException(
                    PersistenceDataError.MissingField,
                    "schemaVersion",
                    "The persisted document has no schema version.");
            }

            if (versionToken.Type != JTokenType.Integer)
                DtoValidation.ThrowInvalidValue("schemaVersion");

            int schemaVersion;
            try
            {
                schemaVersion = versionToken.Value<int>();
            }
            catch (Exception exception) when (
                exception is FormatException ||
                exception is InvalidCastException ||
                exception is OverflowException)
            {
                DtoValidation.ThrowInvalidValue("schemaVersion");
                return 0;
            }

            return schemaVersion;
        }
    }
}