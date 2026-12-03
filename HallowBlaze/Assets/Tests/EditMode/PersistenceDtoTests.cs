using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HallowBlaze.Core.Persistence;
using HallowBlaze.Core.Persistence.Dto;
using HallowBlaze.Core.Persistence.Mapping;
using HallowBlaze.Core.Persistence.Storage;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.Random;
using HallowBlaze.Core.World;
using HallowBlaze.Presentation.Runtime;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace HallowBlaze.Tests.EditMode
{
    public sealed class PersistenceDtoTests
    {
        [Test]
        public void FixedSourceSaveKeepsKnowledgeSeparateFromRunDepletion()
        {
            var profile = new ProfileState("profile", "world", 1);
            var run = RouteLegTests.NewRun();
            profile.DiscoverToolSource("source.axe");
            profile.DiscoverToolSource("source.shovel");
            run.MarkToolSourceTaken("source.axe");
            string profileJson = PersistenceJsonSerializer.SerializeProfile(profile);
            string runJson = PersistenceJsonSerializer.SerializeRun(run);
            Assert.That(PersistenceJsonSerializer.DeserializeProfile(profileJson).DiscoveredToolSourceIds,
                Is.EqualTo(new[] { "source.axe", "source.shovel" }));
            Assert.That(PersistenceJsonSerializer.DeserializeRun(runJson).TakenToolSourceIds, Is.EqualTo(new[] { "source.axe" }));
            JObject oldProfile = JObject.Parse(profileJson);
            oldProfile["schemaVersion"] = 3;
            oldProfile.Remove("discoveredToolSourceIds");
            JObject oldRun = JObject.Parse(runJson);
            oldRun["schemaVersion"] = 10;
            oldRun.Remove("takenToolSourceIds");
            oldRun.Remove("toolSourceExchanges");
            Assert.That(PersistenceJsonSerializer.DeserializeProfile(oldProfile.ToString()).DiscoveredToolSourceIds, Is.Empty);
            Assert.That(PersistenceJsonSerializer.DeserializeRun(oldRun.ToString()).TakenToolSourceIds, Is.Empty);
        }

        /// <summary>The real travel service checkpoints new version 7 legs, but imported RNG retains legacy/1 without receiving stones.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void GroundStoneRouteStartPersistsNewOrRetainedGenerationWithoutGrants(bool legacyRandom)
        {
            string worldJson = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "GameData/World/prototype-world.json"));
            WorldDefinition world = WorldDefinitionJson.Deserialize(worldJson);
            InventoryContent content = GroundPickupContent.Load();
            var configuration = new RunStateConfiguration(100, 100, 0, world.StartNodeId, inventoryContent: content);
            RunState run = legacyRandom ? new RunState("stone-route", 512, configuration,
                RunState.LegacyRandomAlgorithmId, RunState.LegacyRandomAlgorithmVersion) : new RunState("stone-route", 512, configuration);
            var session = new GameSession(new ProfileState("stone-route-profile", world.WorldDefinitionId, world.Version));
            session.ContinueRun(run);
            string root = Path.Combine(Path.GetTempPath(), "HB-M512-route-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new FileSystemSaveStore(root, inventoryContent: content);
                Assert.That(new RouteTravelService(session, world, store).StartRoute("road.shelter-warm-up").IsSuccess, Is.True);
                RunState saved = store.LoadRun().Data;
                Assert.That(saved.ActiveLeg.Segments.All(segment => segment.GenerationConfigurationId == (legacyRandom ? "legacy.board.v1" : "ordinary.board.v1") &&
                    segment.GenerationVersion == (legacyRandom ? 1 : 7)), Is.True);
                BoardAddress address = BoardAddressFactory.Create(saved, world);
                Assert.That(address, Is.EqualTo(BoardAddressFactory.Create(run, world)));
                Assert.That(saved.Inventory.Placements, Is.Empty);
                if (!legacyRandom)
                {
                    var manifest = new JObject
                    {
                        ["schemaVersion"] = 1, ["publicationId"] = "stone-route-publication", ["publicationVersion"] = 1,
                        ["worldDefinitionId"] = world.WorldDefinitionId, ["worldVersion"] = world.Version,
                        ["edgeId"] = "road.shelter-warm-up", ["sources"] = new JArray()
                    };
                    BoardPoolPublication publication = BoardPoolPublication.Read(worldJson, manifest.ToString(), Array.Empty<string>(), OrdinaryBoardContent.CreateAuthoringCatalog());
                    RouteBoardPlan plan = publication.Select(saved.RunId, saved.RunSeed, saved.ActiveLeg);
                    Assert.That(plan.Selections, Is.Empty);
                    saved.PinBoardPlan(plan);
                    Assert.That(publication.Resolve(saved, address), Is.Null);
                    Assert.That(saved.Inventory.Placements, Is.Empty);
                }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        /// <summary>The former one-board Day 1 opening retains its exact saved identity after publication of version 7.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void GroundStonePublicationRetainsHistoricalSingleBoardOpening(int version)
        {
            WorldDefinition world = WorldDefinitionJson.Deserialize(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "GameData/World/prototype-world.json")));
            var run = new RunState("old-opening", 512, new RunStateConfiguration(100, 100, 0, world.StartNodeId));
            run.StartLeg("road.shelter-warm-up", world.StartNodeId, "forest.start", new[]
            {
                new RouteSegmentState("segment.shelter-warm-up.day1", "ordinary.board.v1", version)
            });
            BoardAddress saved = BoardAddressFactory.CreateFromState(run);
            RunState restored = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run), GroundPickupContent.Load());
            Assert.That(BoardAddressFactory.Create(restored, world), Is.EqualTo(saved));
            Assert.That(restored.Inventory.Placements, Is.Empty);
        }

        /// <summary>New roads publish version 7 while Continue retains saved layouts, stone identities, quantities and allocation without refills.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void GroundStonePublicationRetainsSavedGenerationAndInventory(int version)
        {
            WorldDefinition world = WorldDefinitionJson.Deserialize(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "GameData/World/prototype-world.json")));
            Assert.That(world.Edges.SelectMany(edge => edge.Segments).Where(segment => segment.GenerationConfigurationId == "ordinary.board.v1")
                .All(segment => segment.GenerationVersion == 7), Is.True);
            foreach (string edgeId in new[] { "road.shelter-warm-up", "road.start-west-trail" })
            {
                WorldEdgeDefinition edge = world.Edges.Single(candidate => candidate.EdgeId == edgeId);
                InventoryContent content = GroundPickupContent.Load();
                var run = new RunState("stone-continue", 512, new RunStateConfiguration(100, 100, 0, edge.FromNodeId, inventoryContent: content));
                run.RestoreInventoryState(content, 9, new[]
                {
                    new InventoryPlacement(new ItemInstanceState("saved.pocket", StoneItemContent.DefinitionId, 2), InventoryContainer.LeftPocket),
                    new InventoryPlacement(new ItemInstanceState("saved.bag", StoneItemContent.DefinitionId, 4), InventoryContainer.MainGrid)
                }, 12);
                run.StartLeg(edge.EdgeId, edge.FromNodeId, edge.ToNodeId,
                    edge.Segments.Select(segment => new RouteSegmentState(segment.SegmentId, segment.GenerationConfigurationId, version)));
                BoardAddress saved = BoardAddressFactory.CreateFromState(run);
                string json = PersistenceJsonSerializer.SerializeRun(run);
                RunState restored = PersistenceJsonSerializer.DeserializeRun(json, content);
                Assert.That(BoardAddressFactory.Create(restored, world), Is.EqualTo(saved));
                Assert.That(restored.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(2));
                Assert.That(restored.Inventory.GetMainGridItem(0, 0).Quantity, Is.EqualTo(4));
                Assert.That(restored.InventoryRevision, Is.EqualTo(9));
                Assert.That(restored.ItemSplitSequence, Is.EqualTo(12));
                Assert.That(PersistenceJsonSerializer.SerializeRun(restored), Is.EqualTo(json));
            }
        }

        [TestCase("checkpoint")]
        [TestCase("pending")]
        [TestCase("consumed")]
        [TestCase("intermediate")]
        [TestCase("complete")]
        [TestCase("dead")]
        [TestCase("won")]
        public void StoneInventoryV9RetainsQuantitiesSplitSequenceAndEveryBoundary(string boundary)
        {
            RunState run = TravelBoundary(boundary);
            InventoryContent content = StoneTestContent();
            run.RestoreInventoryState(content, 11, new[]
            {
                new InventoryPlacement(new ItemInstanceState("grid", StoneItemContent.DefinitionId, 5), InventoryContainer.MainGrid, 2, 2),
                new InventoryPlacement(new ItemInstanceState("left", StoneItemContent.DefinitionId, 2), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("right", StoneItemContent.DefinitionId), InventoryContainer.RightPocket)
            }, 19);
            string json = PersistenceJsonSerializer.SerializeRun(run);
            RunState restored = PersistenceJsonSerializer.DeserializeRun(json, content);
            AssertTravelEquals(run, restored);
            Assert.That(restored.ItemSplitSequence, Is.EqualTo(19));
            Assert.That(restored.InventoryRevision, Is.EqualTo(11));
            Assert.That(restored.Inventory.GetMainGridItem(2, 2).Quantity, Is.EqualTo(5));
            Assert.That(restored.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(2));
            Assert.That(restored.Inventory.GetPocketItem(InventoryContainer.RightPocket).Quantity, Is.EqualTo(1));
            Assert.That(PersistenceJsonSerializer.SerializeRun(restored), Is.EqualTo(json));
            Assert.That(restored.Inventory, Is.Not.SameAs(run.Inventory));
        }

        [Test]
        public void StoneInventoryV8MigrationRetainsIdentitiesAndAssignsOneWithoutGrants()
        {
            RunState run = InventoryFullRun();
            string oldJson = JsonConvert.SerializeObject(RunStateV8Mapper.ToDto(run));
            RunState restored = PersistenceJsonSerializer.DeserializeRun(oldJson, run.InventoryContent);
            AssertTravelEquals(run, restored);
            Assert.That(restored.InventoryRevision, Is.EqualTo(run.InventoryRevision));
            Assert.That(restored.ItemSplitSequence, Is.Zero);
            Assert.That(restored.Inventory.Placements.Select(value => value.Item.InstanceId),
                Is.EquivalentTo(run.Inventory.Placements.Select(value => value.Item.InstanceId)));
            Assert.That(restored.Inventory.Placements.All(value => value.Item.Quantity == 1), Is.True);
            Assert.That(restored.Inventory.Placements.All(value => value.Item.DefinitionId != StoneItemContent.DefinitionId), Is.True);
            Assert.That(JObject.Parse(PersistenceJsonSerializer.SerializeRun(restored))["schemaVersion"].Value<int>(), Is.EqualTo(11));
        }

        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("6")]
        [TestCase("2147483648")]
        [TestCase("2.5")]
        [TestCase("\"2\"")]
        [TestCase("null")]
        [TestCase("missing")]
        [TestCase("ordinary-stack")]
        [TestCase("split-negative")]
        [TestCase("split-overflow")]
        [TestCase("split-missing")]
        public void StoneInventoryV9RejectsMalformedQuantitiesAndAllocationWithoutMutation(string value)
        {
            RunState run = TravelBoundary("checkpoint");
            InventoryContent content = StoneTestContent();
            run.RestoreInventoryState(content, 0, new[]
            { new InventoryPlacement(new ItemInstanceState("pile", StoneItemContent.DefinitionId, 3), InventoryContainer.MainGrid) });
            string source = PersistenceJsonSerializer.SerializeRun(run);
            JObject document = JObject.Parse(source);
            JObject inventory = (JObject)document["inventory"];
            JObject item = (JObject)inventory["items"][0];
            if (value == "missing") item.Remove("quantity");
            else if (value == "ordinary-stack") item["definitionId"] = "test.berry";
            else if (value == "split-negative") inventory["splitSequence"] = -1;
            else if (value == "split-overflow") inventory["splitSequence"] = (long)int.MaxValue + 1;
            else if (value == "split-missing") inventory.Remove("splitSequence");
            else item["quantity"] = JToken.Parse(value);
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(document.ToString(), content));
            Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(source));
        }

        internal static InventoryContent StoneTestContent() => new InventoryContent(
            new ItemCatalog(new[] { StoneItemContent.Definition,
                new ItemDefinition("test.berry", 1, 1, "satiety", "consumable", true, "test.restore") }),
            new ConsumableEffectCatalog(new[] { ConsumableEffectDefinition.StoneThrow,
                new ConsumableEffectDefinition("test.restore", ConsumableResource.Satiety, 5) }));

        [TestCase(1, 0)]
        [TestCase(3, 2)]
        [TestCase(int.MaxValue, int.MaxValue - 1)]
        public void StoneInventoryV9RejectsSplitIdentityBeyondItsAllocationHighWaterMark(int identity, int sequence)
        {
            RunState run = StoneLureTests.NewRun();
            JObject document = JObject.Parse(PersistenceJsonSerializer.SerializeRun(run));
            string splitId = RunState.GetSplitItemId(identity);
            document["inventory"]["items"][0]["instanceId"] = splitId;
            document["inventory"]["leftPocket"] = splitId;
            document["inventory"]["splitSequence"] = sequence;
            PersistenceDataException error = Assert.Throws<PersistenceDataException>(() =>
                PersistenceJsonSerializer.DeserializeRun(document.ToString(), run.InventoryContent));
            Assert.That(error.Error, Is.EqualTo(PersistenceDataError.InvalidValue));
            document["inventory"]["splitSequence"] = identity;
            Assert.That(PersistenceJsonSerializer.DeserializeRun(document.ToString(), run.InventoryContent).ItemSplitSequence, Is.EqualTo(identity));
        }

        [TestCase("checkpoint")]
        [TestCase("pending")]
        [TestCase("consumed")]
        [TestCase("intermediate")]
        [TestCase("complete")]
        [TestCase("dead")]
        [TestCase("won")]
        public void InventoryV8RoundTripsEveryContainerRevisionAndRetainedBoundary(string boundary)
        {
            RunState run = TravelBoundary(boundary);
            InventoryContent content = InventoryTestContent();
            run.RestoreInventoryState(content, 103, new[]
            {
                new InventoryPlacement(new ItemInstanceState("grid-1", "test.meal"), InventoryContainer.MainGrid, 1, 1),
                new InventoryPlacement(new ItemInstanceState("left-1", "test.drink"), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("right-1", "test.drink"), InventoryContainer.RightPocket)
            });
            string json = PersistenceJsonSerializer.SerializeRun(run);
            Assert.That(JObject.Parse(json)["schemaVersion"].Value<int>(), Is.EqualTo(11));
            RunState restored = PersistenceJsonSerializer.DeserializeRun(json, content);
            AssertTravelEquals(run, restored);
            Assert.That(restored.InventoryRevision, Is.EqualTo(103));
            Assert.That(restored.Inventory.GetMainGridItem(1, 1).InstanceId, Is.EqualTo("grid-1"));
            Assert.That(restored.Inventory.GetMainGridItem(2, 1).DefinitionId, Is.EqualTo("test.meal"));
            Assert.That(restored.Inventory.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo("left-1"));
            Assert.That(restored.Inventory.GetPocketItem(InventoryContainer.RightPocket).InstanceId, Is.EqualTo("right-1"));
            Assert.That(restored.Inventory.Placements, Has.Count.EqualTo(3));
            Assert.That(restored.Inventory, Is.Not.SameAs(run.Inventory));
            Assert.That(restored.Inventory.Placements[0].Item, Is.Not.SameAs(run.Inventory.Placements[0].Item));
            Assert.That(PersistenceJsonSerializer.SerializeRun(restored), Is.EqualTo(json));
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(json));
        }

        internal static InventoryContent InventoryTestContent(bool includeEffects = true)
        {
            return new InventoryContent(new ItemCatalog(new[]
            {
                new ItemDefinition("test.meal", 2, 1, "satiety", "consumable", false, "test.restore"),
                new ItemDefinition("test.drink", 1, 2, "satiety", "consumable", true, "test.restore"),
                new ItemDefinition("test.berry", 1, 1, "satiety", "consumable", true, "test.restore")
            }), new ConsumableEffectCatalog(includeEffects ? new[]
            { new ConsumableEffectDefinition("test.restore", ConsumableResource.Satiety, 5) }
                : Array.Empty<ConsumableEffectDefinition>()));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void LegacyInventoryMigrationStartsEmptyAndDoesNotChangeProfileOrPreviousBoundary(int version)
        {
            RunState original = TravelBoundary("consumed");
            object dto;
            switch (version)
            {
                case 1: dto = RunStateMapper.ToDto(original); break;
                case 2: dto = RunStateV2Mapper.ToDto(original); break;
                case 3: dto = RunStateV3Mapper.ToDto(original); break;
                case 4: dto = RunStateV4Mapper.ToDto(original); break;
                case 5: dto = RunStateV5Mapper.ToDto(original); break;
                case 6: dto = RunStateV6Mapper.ToDto(original); break;
                default: dto = RunStateV7Mapper.ToDto(original); break;
            }
            var profile = new ProfileState("inventory-profile", "world.default", 1);
            profile.DiscoverFact("fact.kept");
            profile.AdvanceNodeDiscovery("a", NodeDiscoveryState.Visited);
            string profileBefore = PersistenceJsonSerializer.SerializeProfile(profile);
            InventoryContent content = InventoryTestContent();
            string source = JsonConvert.SerializeObject(dto);
            RunState before = PersistenceJsonSerializer.DeserializeRun(source);
            RunState migrated = PersistenceJsonSerializer.DeserializeRun(source, content);
            Assert.That(migrated.InventoryContent, Is.SameAs(content));
            Assert.That(migrated.InventoryRevision, Is.Zero);
            Assert.That(migrated.Inventory.Placements, Is.Empty);
            Assert.That(migrated.Inventory.GetPocketItem(InventoryContainer.LeftPocket), Is.Null);
            Assert.That(migrated.Inventory.GetPocketItem(InventoryContainer.RightPocket), Is.Null);
            Assert.That(PersistenceJsonSerializer.SerializeRun(migrated), Is.EqualTo(PersistenceJsonSerializer.SerializeRun(before)));
            Assert.That(PersistenceJsonSerializer.SerializeProfile(profile), Is.EqualTo(profileBefore));
            Assert.That(new GameSession(profile).StartNewRun("fresh", 3,
                new RunStateConfiguration(100, 100, 0, "a", inventoryContent: content)).InventoryRevision, Is.Zero);
        }

        [TestCase("missing-inventory")]
        [TestCase("null-inventory")]
        [TestCase("negative-revision")]
        [TestCase("revision-type")]
        [TestCase("revision-overflow")]
        [TestCase("null-items")]
        [TestCase("null-item")]
        [TestCase("duplicate-instance")]
        [TestCase("unknown-definition")]
        [TestCase("unowned-item")]
        [TestCase("missing-grid")]
        [TestCase("null-grid-anchor")]
        [TestCase("missing-anchor-field")]
        [TestCase("bad-anchor-type")]
        [TestCase("bounds")]
        [TestCase("overlap")]
        [TestCase("duplicate-placement")]
        [TestCase("unknown-instance")]
        [TestCase("incompatible-pocket")]
        [TestCase("duplicate-pocket-owner")]
        [TestCase("missing-pocket")]
        [TestCase("pocket-type")]
        [TestCase("whitespace-id")]
        [TestCase("unknown-effect")]
        [TestCase("unknown-inventory-field")]
        [TestCase("future-schema")]
        public void InventoryV8RejectsMalformedOrUnresolvedOwnershipWithoutMutatingTheSource(string corruption)
        {
            RunState run = InventoryFullRun();
            string source = PersistenceJsonSerializer.SerializeRun(run);
            JObject document = JObject.Parse(source);
            JObject inventory = (JObject)document["inventory"];
            var items = (JArray)inventory["items"];
            var grid = (JArray)inventory["mainGrid"];
            InventoryContent content = run.InventoryContent;
            switch (corruption)
            {
                case "missing-inventory": document.Remove("inventory"); break;
                case "null-inventory": document["inventory"] = null; break;
                case "negative-revision": inventory["revision"] = -1; break;
                case "revision-type": inventory["revision"] = "1"; break;
                case "revision-overflow": inventory["revision"] = (long)int.MaxValue + 1; break;
                case "null-items": inventory["items"] = null; break;
                case "null-item": items[0] = null; break;
                case "duplicate-instance": items.Add(items[0].DeepClone()); break;
                case "unknown-definition": items[0]["definitionId"] = "test.missing"; break;
                case "unowned-item": items.Add(JObject.FromObject(new ItemInstanceDto { InstanceId = "orphan", DefinitionId = "test.berry" })); break;
                case "missing-grid": inventory.Remove("mainGrid"); break;
                case "null-grid-anchor": grid[0] = null; break;
                case "missing-anchor-field": ((JObject)grid[0]).Remove("column"); break;
                case "bad-anchor-type": grid[0]["column"] = 0.5; break;
                case "bounds": grid[0]["column"] = int.MaxValue; break;
                case "overlap": grid[1]["column"] = grid[0]["column"].DeepClone(); grid[1]["row"] = grid[0]["row"].DeepClone(); break;
                case "duplicate-placement": grid[1]["instanceId"] = grid[0]["instanceId"].DeepClone(); break;
                case "unknown-instance": grid[0]["instanceId"] = "missing"; break;
                case "incompatible-pocket": items.Single(value => value["instanceId"].Value<string>() == "left")["definitionId"] = "test.meal"; break;
                case "duplicate-pocket-owner": inventory["rightPocket"] = inventory["leftPocket"].DeepClone(); break;
                case "missing-pocket": inventory.Remove("leftPocket"); break;
                case "pocket-type": inventory["leftPocket"] = 1; break;
                case "whitespace-id": items[0]["instanceId"] = " bad "; break;
                case "unknown-effect": content = InventoryTestContent(false); break;
                case "unknown-inventory-field": inventory["draft"] = true; break;
                case "future-schema": document["schemaVersion"] = 12; break;
            }
            PersistenceDataException error = Assert.Throws<PersistenceDataException>(() =>
                PersistenceJsonSerializer.DeserializeRun(document.ToString(), content));
            if (corruption == "unknown-definition" || corruption == "unknown-effect")
                Assert.That(error.Error, Is.EqualTo(PersistenceDataError.MissingInventoryContent));
            Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(source));
        }

        internal static RunState InventoryFullRun()
        {
            RunState run = TravelBoundary("consumed");
            var placements = Enumerable.Range(0, 9).Select(index => new InventoryPlacement(
                new ItemInstanceState("grid-" + index, "test.berry"), InventoryContainer.MainGrid, index % 3, index / 3)).ToList();
            placements.Add(new InventoryPlacement(new ItemInstanceState("left", "test.drink"), InventoryContainer.LeftPocket));
            placements.Add(new InventoryPlacement(new ItemInstanceState("right", "test.drink"), InventoryContainer.RightPocket));
            run.RestoreInventoryState(InventoryTestContent(), 17, placements);
            return run;
        }

        [Test]
        public void InventoryDtoFieldMatrixAndRepeatedFullBagCopiesRetainEveryFieldWithoutMutableAliases()
        {
            Assert.That(typeof(RunStateV8Dto).GetProperties().Select(property => property.Name),
                Is.EquivalentTo(new[] { "SchemaVersion", "RunId", "RunSeed", "CompletedDayCount", "ReachedCheckpointNodeId",
                    "TraversalSequence", "Health", "Satiety", "Status", "ToolSlots", "TravelHistory", "ActiveLeg",
                    "RandomAlgorithmId", "RandomAlgorithmVersion", "ToolInstanceSequence", "ActiveLandmark", "CompletedLandmarks",
                    "BoardSelectionPlan", "ResourceRules", "Inventory" }));
            Assert.That(typeof(InventoryDto).GetProperties().Select(property => property.Name),
                Is.EquivalentTo(new[] { "Revision", "Items", "MainGrid", "LeftPocket", "RightPocket" }));
            Assert.That(typeof(ItemInstanceDto).GetProperties().Select(property => property.Name),
                Is.EquivalentTo(new[] { "InstanceId", "DefinitionId" }));
            Assert.That(typeof(InventoryAnchorDto).GetProperties().Select(property => property.Name),
                Is.EquivalentTo(new[] { "InstanceId", "Column", "Row" }));
            RunState original = InventoryFullRun();
            RunState copy = original;
            string expected = PersistenceJsonSerializer.SerializeRun(original);
            for (int iteration = 0; iteration < 25; iteration++)
            {
                copy = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(copy), original.InventoryContent);
                Assert.That(PersistenceJsonSerializer.SerializeRun(copy), Is.EqualTo(expected), "iteration " + iteration);
                Assert.That(copy.Inventory.Placements, Has.Count.EqualTo(11));
            }
            RunStateV8Dto dto = RunStateV8Mapper.ToDto(copy);
            dto.Inventory.Items[0].DefinitionId = "changed";
            dto.Inventory.MainGrid[0].Column = 2;
            dto.Inventory.Revision = 1;
            Assert.That(PersistenceJsonSerializer.SerializeRun(original), Is.EqualTo(expected));
            Assert.That(PersistenceJsonSerializer.SerializeRun(copy), Is.EqualTo(expected));
            InventoryPlacement[] removed = copy.Inventory.Placements.Skip(1).ToArray();
            Assert.That(copy.TryCommitInventory(17, removed, out _), Is.True);
            Assert.That(copy.InventoryRevision, Is.EqualTo(18));
            Assert.That(original.Inventory.Placements, Has.Count.EqualTo(11));
            Assert.That(original.InventoryRevision, Is.EqualTo(17));
        }

        [Test]
        public void SatietySchemaHasOneResourceAndPreservesCustomConfigurationOnContinue()
        {
            var rules = new ResourceRules(80, 150, 60, 2, 3);
            var run = new RunState("resource-v7", 102, new RunStateConfiguration(70, 140, 0, "start", rules));
            run.EquipTool(0, run.CreateToolInstance(new ToolDefinition("test.tool", "Tool", 3)));
            string json = PersistenceJsonSerializer.SerializeRun(run);
            JObject document = JObject.Parse(json);
            Assert.That((int)document["schemaVersion"], Is.EqualTo(11));
            Assert.That(document["food"], Is.Null);
            Assert.That((int)document["satiety"], Is.EqualTo(140));
            RunState restored = PersistenceJsonSerializer.DeserializeRun(json);
            Assert.That(restored.Health, Is.EqualTo(70));
            Assert.That(restored.Satiety, Is.EqualTo(140));
            Assert.That(restored.ResourceRules.MaximumHealth, Is.EqualTo(80));
            Assert.That(restored.ResourceRules.MaximumSatiety, Is.EqualTo(150));
            Assert.That(restored.ResourceRules.SelectActionCost(60), Is.EqualTo(2));
            Assert.That(restored.ResourceRules.SelectActionCost(61), Is.EqualTo(3));
            Assert.That(restored.ToolSlots[0].Instance.InstanceId, Is.EqualTo(run.ToolSlots[0].Instance.InstanceId));
            Assert.That(PersistenceJsonSerializer.SerializeRun(restored), Is.EqualTo(json));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void EveryLegacySchemaClampsResourcesWithoutChangingIdentityOrRng(int version)
        {
            RunState run = TravelBoundary("checkpoint");
            object dto;
            switch (version)
            {
                case 1: dto = RunStateMapper.ToDto(run); break;
                case 2: dto = RunStateV2Mapper.ToDto(run); break;
                case 3: dto = RunStateV3Mapper.ToDto(run); break;
                case 4: dto = RunStateV4Mapper.ToDto(run); break;
                case 5: dto = RunStateV5Mapper.ToDto(run); break;
                default: dto = RunStateV6Mapper.ToDto(run); break;
            }
            JObject document = JObject.FromObject(dto);
            document["health"] = int.MaxValue;
            document["food"] = int.MaxValue;
            string source = document.ToString();
            RunState migrated = PersistenceJsonSerializer.DeserializeRun(source);
            Assert.That(migrated.RunId, Is.EqualTo(run.RunId));
            Assert.That(migrated.RunSeed, Is.EqualTo(run.RunSeed));
            Assert.That(migrated.Health, Is.EqualTo(100));
            Assert.That(migrated.Satiety, Is.EqualTo(200));
            Assert.That(migrated.RandomAlgorithmId, Is.EqualTo(version < 3 ? RunState.LegacyRandomAlgorithmId : run.RandomAlgorithmId));
            Assert.That(PersistenceJsonSerializer.SerializeRun(migrated), Does.Contain("\"satiety\": 200").And.Not.Contain("\"food\""));
            document["food"] = -1;
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(document.ToString()));
            Assert.That(document.ToString(), Is.Not.EqualTo(source));
        }

        [TestCase("missing-satiety")]
        [TestCase("duplicate-food")]
        [TestCase("high-satiety")]
        [TestCase("high-health")]
        [TestCase("wrong-type")]
        [TestCase("missing-rules")]
        [TestCase("future-rules")]
        [TestCase("bad-threshold")]
        [TestCase("zero-cost")]
        public void CurrentResourceSchemaRejectsMissingMalformedAndOutOfRangeData(string corruption)
        {
            JObject document = JObject.Parse(PersistenceJsonSerializer.SerializeRun(TravelBoundary("pending")));
            switch (corruption)
            {
                case "missing-satiety": document.Remove("satiety"); break;
                case "duplicate-food": document["food"] = 100; break;
                case "high-satiety": document["satiety"] = 201; break;
                case "high-health": document["health"] = 101; break;
                case "wrong-type": document["satiety"] = "100"; break;
                case "missing-rules": document.Remove("resourceRules"); break;
                case "future-rules": document["resourceRules"]["version"] = 99; break;
                case "bad-threshold": document["resourceRules"]["normalSatietyThreshold"] = 201; break;
                case "zero-cost": document["resourceRules"]["satedActionCost"] = 0; break;
            }
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(document.ToString()));
        }

        [Test]
        public void RunV2Dto_HasExplicitTravelSchemaWithoutV1Cutover()
        {
            Assert.That(RunStateV2Dto.CurrentSchemaVersion, Is.EqualTo(2));
            Assert.That(RunStateDto.CurrentSchemaVersion, Is.EqualTo(1));
            Assert.That(typeof(RunStateV2Dto).GetProperties().Select(property => property.Name),
                Is.EquivalentTo(new[] { "SchemaVersion", "RunId", "RunSeed", "CompletedDayCount", "ReachedCheckpointNodeId",
                    "TraversalSequence", "Health", "Food", "Status", "ToolSlots", "TravelHistory", "ActiveLeg" }));
            foreach (Type type in new[] { typeof(RunStateV2Dto), typeof(TravelHistoryDto), typeof(ActiveRouteLegDto), typeof(RouteSegmentDto) })
                Assert.That(type.GetProperties().Any(property => typeof(UnityEngine.Object).IsAssignableFrom(property.PropertyType)), Is.False);
        }

        [TestCase("checkpoint")]
        [TestCase("pending")]
        [TestCase("consumed")]
        [TestCase("intermediate")]
        [TestCase("complete")]
        [TestCase("dead")]
        [TestCase("won")]
        public void RunV2Mapper_RoundTripsAllStableTravelBoundaries(string boundary)
        {
            RunState original = TravelBoundary(boundary);
            RunStateV2Dto dto = RunStateV2Mapper.ToDto(original);
            RunState restored = RunStateV2Mapper.FromDto(dto);
            AssertTravelEquals(original, restored);
            dto.TravelHistory = Array.Empty<TravelHistoryDto>();
            if (dto.ActiveLeg != null)
                dto.ActiveLeg.Segments[0].SegmentId = "mutated.dto";
            Assert.That(restored.ActiveLeg?.Segments[0].SegmentId, Is.Not.EqualTo("mutated.dto"));
            if (original.ActiveLeg != null && original.Status == RunStatus.Active)
                Assert.That(BoardAddressFactory.CreateFromState(restored), Is.EqualTo(BoardAddressFactory.CreateFromState(original)));
            if (boundary == "complete")
                Assert.That(restored.StartLeg("return", "b", "a", RouteLegTests.Segments()).LegId, Is.EqualTo("leg.2"));
        }

        [TestCase(RunStatus.Active, 0)]
        [TestCase(RunStatus.Active, int.MaxValue)]
        [TestCase(RunStatus.Dead, 7)]
        [TestCase(RunStatus.Won, 4)]
        public void RunV1Migration_PreservesCheckpointWithoutInventedTravel(RunStatus status, int day)
        {
            RunStateDto legacy = CreateRunDto();
            legacy.CurrentDay = day;
            legacy.Health = int.MaxValue;
            legacy.Food = int.MaxValue;
            legacy.Route = new[] { "node.start", "node.start" };
            legacy.ToolSlots[0] = new ToolSlotDto { ToolId = "axe", RemainingUses = 3 };
            legacy.Status = status == RunStatus.Active ? "active" : status == RunStatus.Dead ? "dead" : "won";
            RunState restored = RunStateV2Mapper.FromDto(RunStateV1Migration.Migrate(legacy));
            AssertRunEquals(RunStateMapper.FromDto(legacy), restored);
            Assert.That(restored.CompletedDayCount, Is.EqualTo(day));
            Assert.That(restored.ActiveLeg, Is.Null);
            Assert.That(restored.TraversalSequence, Is.Zero);
            Assert.That(restored.TravelHistory.All(entry => entry.Kind == TravelHistoryKind.LegacyCheckpoint &&
                entry.LegId == null && entry.EdgeId == null && entry.FromNodeId == null && entry.DayNumber == null), Is.True);
            if (status == RunStatus.Active && day == int.MaxValue)
                Assert.Throws<OverflowException>(() => restored.StartLeg("edge", restored.WorldNodeId, "b", RouteLegTests.Segments()));
            legacy.Route[0] = " invalid ";
            Assert.Throws<PersistenceDataException>(() => RunStateV1Migration.Migrate(legacy));
        }

        [Test]
        public void TravelRunReader_DispatchesSupportedSchemasOrRejects()
        {
            const string v1 = "{\"schemaVersion\":1,\"runId\":\"legacy\",\"runSeed\":7,\"currentDay\":3,\"worldNodeId\":\"a\",\"health\":80,\"food\":90,\"status\":\"active\",\"toolSlots\":[{\"toolId\":\"axe\",\"remainingUses\":2},{\"toolId\":\"\",\"remainingUses\":0}],\"route\":[\"a\",\"a\"]}";
            RunState migrated = PersistenceJsonSerializer.DeserializeTravelRun(v1);
            Assert.That(migrated.CompletedDayCount, Is.EqualTo(3));
            Assert.That(migrated.TravelHistory, Has.Count.EqualTo(2));
            Assert.That(migrated.ActiveLeg, Is.Null);
            foreach (string bad in new[] { "{\"schemaVersion\":3}", "{\"schemaVersion\":0}",
                "{\"schemaVersion\":2,\"schemaVersion\":2}", "{\"schemaVersion\":2} {}", "{\"schemaVersion\":2}", "{}" })
                Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeTravelRun(bad), bad);
        }

        [Test]
        public void TravelRunWriter_EmitsCompleteV4StableState()
        {
            string json = PersistenceJsonSerializer.SerializeTravelRun(TravelBoundary("pending"));
            Assert.That(json, Does.Contain("\"schemaVersion\": 11").And.Contain("\"introState\": \"pending\""));
            Assert.That(json, Does.Not.Contain("\"route\":").And.Not.Contain("\"boardSeed\":").And.Not.Contain("\"currentDay\":"));
            AssertTravelEquals(TravelBoundary("pending"), PersistenceJsonSerializer.DeserializeTravelRun(json));
            Assert.That(RunStateDto.CurrentSchemaVersion, Is.EqualTo(1));
        }

        [TestCase("checkpoint")]
        [TestCase("pending")]
        [TestCase("consumed")]
        [TestCase("intermediate")]
        [TestCase("complete")]
        [TestCase("dead")]
        [TestCase("won")]
        public void TravelPersistence_RoundTripsMigratesAndRejectsCorruption(string boundary)
        {
            RunState original = TravelBoundary(boundary);
            string json = PersistenceJsonSerializer.SerializeTravelRun(original);
            RunState once = PersistenceJsonSerializer.DeserializeTravelRun(json);
            RunState twice = PersistenceJsonSerializer.DeserializeTravelRun(PersistenceJsonSerializer.SerializeTravelRun(once));
            AssertTravelEquals(original, once);
            AssertTravelEquals(original, twice);
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeTravelRun(json + " {}"));
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeTravelRun(
                json.Insert(json.IndexOf('{') + 1, "\"unknownField\":true,")));
            if (original.ActiveLeg != null)
            {
                Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeTravelRun(
                    json.Replace("\"introState\": \"" + (original.ActiveLeg.IntroState == DayIntroState.Pending ? "pending" : "consumed") + "\"",
                        "\"introState\": \"presented\"")));
                RunStateV2Dto bad = RunStateV2Mapper.ToDto(original);
                bad.ActiveLeg.CompletedSegmentCount++;
                PersistenceDataException error = Assert.Throws<PersistenceDataException>(() => RunStateV2Mapper.FromDto(bad));
                Assert.That(error.FieldPath, Is.EqualTo("activeLeg.segmentIndex"));
                bad = RunStateV2Mapper.ToDto(original);
                bad.TraversalSequence++;
                Assert.Throws<PersistenceDataException>(() => RunStateV2Mapper.FromDto(bad));
                bad = RunStateV2Mapper.ToDto(original);
                bad.TravelHistory[0].LegId = "fabricated";
                Assert.Throws<PersistenceDataException>(() => RunStateV2Mapper.FromDto(bad));
            }
        }

        [Test]
        public void DefaultRunSchema_UsesV4EquipmentWithoutProfileChange()
        {
            ProfileState profile = new ProfileState("profile", "world.test", 1);
            profile.AdvanceNodeDiscovery("a", NodeDiscoveryState.Visited);
            string profileJson = PersistenceJsonSerializer.SerializeProfile(profile);
            RunState run = TravelBoundary("intermediate");
            string runJson = PersistenceJsonSerializer.SerializeRun(run);
            Assert.That(runJson, Does.Contain("\"schemaVersion\": 11"));
            AssertTravelEquals(run, PersistenceJsonSerializer.DeserializeRun(runJson));
            Assert.That(PersistenceJsonSerializer.SerializeProfile(profile), Is.EqualTo(profileJson));
            Assert.That(ProfileStateDto.CurrentSchemaVersion, Is.EqualTo(2));
            Assert.That(RunStateDto.CurrentSchemaVersion, Is.EqualTo(1));
        }

        /// <summary>Equipment identities, depletion, allocator gaps and unknown definitions survive a detached v4 round-trip.</summary>
        [Test]
        public void ToolInstancesRoundTripWithoutAliasingAndRetainUnknownDefinition()
        {
            RunState run = TravelBoundary("consumed");
            run.ClearTool(0);
            run.ClearTool(1);
            ToolInstanceState removed = run.CreateToolInstance(new ToolDefinition("axe.basic", "Axe", 3));
            ToolInstanceState unknown = run.CreateToolInstance(new ToolDefinition("uninstalled.tool", "Unknown", 1));
            run.EquipTool(1, unknown);
            run.TrySpendToolCharge(1, unknown.InstanceId);
            RunStateV4Dto dto = RunStateV4Mapper.ToDto(run);
            RunState restored = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run));
            Assert.That(restored.ToolSlots[0].IsEmpty, Is.True);
            Assert.That(restored.ToolSlots[1].Instance.DefinitionId, Is.EqualTo("uninstalled.tool"));
            Assert.That(restored.ToolSlots[1].Instance.InstanceId, Is.EqualTo(unknown.InstanceId));
            Assert.That(restored.ToolSlots[1].Instance.Charges, Is.Zero);
            Assert.That(restored.ToolInstanceSequence, Is.EqualTo(run.ToolInstanceSequence));
            Assert.That(BoardAddressFactory.CreateFromState(restored), Is.EqualTo(BoardAddressFactory.CreateFromState(run)));
            dto.ToolSlots[1].Charges = 99;
            Assert.That(restored.ToolSlots[1].Instance.Charges, Is.Zero);
            Assert.That(run.ToolSlots[1].Instance.Charges, Is.Zero);
            Assert.That(restored.CreateToolInstance(new ToolDefinition("axe.basic", "Axe", 3)).InstanceId,
                Is.Not.EqualTo(removed.InstanceId).And.Not.EqualTo(unknown.InstanceId));
        }

        /// <summary>All retained schemas preserve a depleted axe snapshot; reusable behavior never requires save rewriting or refill.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void RetainedAxeChargesStayUnchangedAcrossAllRunSchemas(int version)
        {
            RunState original = TravelBoundary("checkpoint");
            original.ClearTool(0);
            original.ClearTool(1);
            ToolInstanceState axe = original.CreateToolInstance(new ToolDefinition("axe.basic", "Axe", 3));
            original.EquipTool(0, axe);
            for (int index = 0; index < 3; index++) Assert.That(original.TrySpendToolCharge(0, axe.InstanceId), Is.True);
            object dto;
            switch (version)
            {
                case 1: dto = RunStateMapper.ToDto(original); break;
                case 2: dto = RunStateV2Mapper.ToDto(original); break;
                case 3: dto = RunStateV3Mapper.ToDto(original); break;
                case 4: dto = RunStateV4Mapper.ToDto(original); break;
                case 5: dto = RunStateV5Mapper.ToDto(original); break;
                default: dto = RunStateV6Mapper.ToDto(original); break;
            }
            RunState restored = PersistenceJsonSerializer.DeserializeRun(JsonConvert.SerializeObject(dto));
            Assert.That(restored.ToolSlots[0].ToolId, Is.EqualTo("axe.basic"));
            Assert.That(restored.ToolSlots[0].Instance.Charges, Is.Zero);
            Assert.That(restored.ToolSlots[1].IsEmpty, Is.True);
            Assert.That(restored.Satiety, Is.EqualTo(original.Satiety));
            Assert.That(restored.Health, Is.EqualTo(original.Health));
            if (version >= 4) Assert.That(restored.ToolSlots[0].Instance.InstanceId, Is.EqualTo(axe.InstanceId));
            string rewritten = PersistenceJsonSerializer.SerializeRun(restored);
            Assert.That(PersistenceJsonSerializer.DeserializeRun(rewritten).ToolSlots[0].Instance.Charges, Is.Zero);
        }

        /// <summary>All historical schemas acquire deterministic instance IDs and preserve existing rewards, RNG and tool values.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void LegacyToolSlotsMigrateWithoutLosingChargesAndEmptySlotsStayEmpty(int version)
        {
            RunState original = TravelBoundary("checkpoint");
            original.ClearTool(1);
            object dto = version == 1 ? (object)RunStateMapper.ToDto(original) :
                version == 2 ? RunStateV2Mapper.ToDto(original) : (object)RunStateV3Mapper.ToDto(original);
            RunState migrated = PersistenceJsonSerializer.DeserializeRun(JsonConvert.SerializeObject(dto));
            Assert.That(migrated.ToolSlots[0].Instance.InstanceId, Is.EqualTo("tool.1"));
            Assert.That(migrated.ToolSlots[0].ToolId, Is.EqualTo(original.ToolSlots[0].ToolId));
            Assert.That(migrated.ToolSlots[0].RemainingUses, Is.EqualTo(original.ToolSlots[0].RemainingUses));
            Assert.That(migrated.ToolSlots[1].IsEmpty, Is.True);
            Assert.That(migrated.ToolInstanceSequence, Is.EqualTo(1));
            original.ClearTool(0);
            dto = version == 1 ? (object)RunStateMapper.ToDto(original) :
                version == 2 ? RunStateV2Mapper.ToDto(original) : (object)RunStateV3Mapper.ToDto(original);
            RunState empty = PersistenceJsonSerializer.DeserializeRun(JsonConvert.SerializeObject(dto));
            Assert.That(empty.ToolSlots.All(slot => slot.IsEmpty), Is.True);
            Assert.That(empty.ToolInstanceSequence, Is.Zero);
        }

        /// <summary>Malformed v4 equipment is rejected rather than coerced, partially restored or silently replaced.</summary>
        [TestCase("count")]
        [TestCase("duplicate")]
        [TestCase("unallocated")]
        [TestCase("negative")]
        [TestCase("coerced")]
        [TestCase("missing")]
        [TestCase("source-as-instance")]
        public void ToolPersistenceRejectsMalformedEquipment(string invalid)
        {
            JObject json = JObject.Parse(PersistenceJsonSerializer.SerializeRun(TravelBoundary("consumed")));
            if (invalid == "count") ((JArray)json["toolSlots"]).RemoveAt(1);
            if (invalid == "duplicate") json["toolSlots"][1] = json["toolSlots"][0].DeepClone();
            if (invalid == "unallocated") json["toolInstanceSequence"] = 0;
            if (invalid == "negative") json["toolSlots"][0]["charges"] = -1;
            if (invalid == "coerced") json["toolSlots"][0]["charges"] = "3";
            if (invalid == "missing") ((JObject)json["toolSlots"][0]).Remove("definitionId");
            if (invalid == "source-as-instance") json["toolSlots"][0]["instanceId"] = "atlas.source.axe";
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(json.ToString()));
        }

        [TestCase("checkpoint")]
        [TestCase("pending")]
        [TestCase("consumed")]
        [TestCase("intermediate")]
        [TestCase("complete")]
        [TestCase("dead")]
        [TestCase("won")]
        public void RunV3RoundTripAndV2MigrationPreserveTheExplicitRngIdentity(string boundary)
        {
            RunState original = TravelBoundary(boundary);
            RunState current = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(original));
            AssertTravelEquals(original, current);
            Assert.That(current.RandomAlgorithmId, Is.EqualTo(RandomStreamProvider.AlgorithmId));
            Assert.That(current.RandomAlgorithmVersion, Is.EqualTo(RandomStreamProvider.AlgorithmVersion));
            string oldJson = JsonConvert.SerializeObject(RunStateV2Mapper.ToDto(original));
            RunState migrated = PersistenceJsonSerializer.DeserializeRun(oldJson);
            AssertTravelEquals(original, migrated);
            Assert.That(migrated.RandomAlgorithmId, Is.EqualTo(RunState.LegacyRandomAlgorithmId));
            Assert.That(migrated.RandomAlgorithmVersion, Is.EqualTo(RunState.LegacyRandomAlgorithmVersion));
            RunState savedAgain = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(migrated));
            Assert.That(savedAgain.RandomAlgorithmId, Is.EqualTo(migrated.RandomAlgorithmId));
            Assert.That(savedAgain.RandomAlgorithmVersion, Is.EqualTo(migrated.RandomAlgorithmVersion));
            AssertTravelEquals(migrated, savedAgain);
            migrated.Reset("fresh", 4, new RunStateConfiguration(100, 100, 0, "a"));
            Assert.That(migrated.RandomAlgorithmId, Is.EqualTo(RandomStreamProvider.AlgorithmId));
            Assert.That(migrated.RandomAlgorithmVersion, Is.EqualTo(RandomStreamProvider.AlgorithmVersion));
        }

        [Test]
        public void RunV3RejectsMissingCoercedAndUnsupportedRngMetadata()
        {
            JObject document = JObject.Parse(PersistenceJsonSerializer.SerializeRun(TravelBoundary("pending")));
            foreach (string field in new[] { "randomAlgorithmId", "randomAlgorithmVersion" })
            {
                JObject missing = (JObject)document.DeepClone();
                missing.Remove(field);
                Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(missing.ToString()));
                missing[field] = JValue.CreateNull();
                Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(missing.ToString()));
            }
            foreach (JToken invalid in new JToken[] { new JValue(0), new JValue(-1), new JValue(2), new JValue("1"), new JValue(1.25) })
            {
                JObject changed = (JObject)document.DeepClone();
                changed["randomAlgorithmVersion"] = invalid;
                Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(changed.ToString()));
            }
            foreach (JToken invalid in new JToken[] { new JValue("unknown"), new JValue(""), new JValue(1) })
            {
                JObject changed = (JObject)document.DeepClone();
                changed["randomAlgorithmId"] = invalid;
                Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeRun(changed.ToString()));
            }
            Assert.That(RunStateV2Dto.CurrentSchemaVersion, Is.EqualTo(2));
            Assert.That(RunStateV3Dto.CurrentSchemaVersion, Is.EqualTo(3));
        }

        [TestCase("runId", "\"run.test\"", "123")]
        [TestCase("runSeed", "1729", "\"1729\"")]
        [TestCase("completedDayCount", "0", "0.25")]
        [TestCase("dayNumber", "1", "1.25")]
        [TestCase("segmentIndex", "0", "0.25")]
        [TestCase("generationVersion", "1", "\"1\"")]
        [TestCase("generationConfigurationId", "\"legacy.board.v1\"", "123")]
        public void TravelJson_RejectsCoercedScalarTypes(string field, string valid, string invalid)
        {
            string json = PersistenceJsonSerializer.SerializeTravelRun(TravelBoundary("pending"));
            string malformed = json.Replace("\"" + field + "\": " + valid, "\"" + field + "\": " + invalid);
            Assert.That(malformed, Is.Not.EqualTo(json));
            PersistenceDataException error = Assert.Throws<PersistenceDataException>(() =>
                PersistenceJsonSerializer.DeserializeTravelRun(malformed), field);
            Assert.That(error.Error, Is.EqualTo(PersistenceDataError.InvalidValue));
            Assert.That(error.FieldPath, Does.Contain(field));
        }

        [Test]
        public void TravelJson_RejectsCaseAliasesAndDuplicateBindings()
        {
            string json = PersistenceJsonSerializer.SerializeTravelRun(TravelBoundary("pending"));
            string alias = json.Insert(json.IndexOf('{') + 1, "\"RunId\":123,");
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeTravelRun(alias));
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeTravelRun(json.Replace("\"runId\"", "\"RunId\"")));
            string duplicate = json.Insert(json.IndexOf('{') + 1, "\"runId\":\"foreign\",");
            Assert.Throws<PersistenceDataException>(() => PersistenceJsonSerializer.DeserializeTravelRun(duplicate));
        }

        internal static RunState TravelBoundary(string boundary)
        {
            RunState run = RouteLegTests.NewRun();
            run.RecordRouteNode("a");
            run.EquipTool(0, new ToolSlotState("axe", 3));
            if (boundary == "checkpoint")
                return run;
            run.StartLeg("edge", "a", "b", RouteLegTests.Segments());
            if (boundary != "pending")
                run.TryConsumeIntro("leg.1");
            if (boundary == "intermediate" || boundary == "complete" || boundary == "dead" || boundary == "won")
                run.TryAdvanceSegment("leg.1", "segment.1");
            if (boundary == "complete")
                run.TryCompleteLeg("leg.1", "segment.2");
            if (boundary == "dead")
                run.MarkDead();
            if (boundary == "won")
                run.MarkWon();
            return run;
        }

        internal static void AssertTravelEquals(RunState expected, RunState actual)
        {
            AssertRunEquals(expected, actual);
            Assert.That(actual.CompletedDayCount, Is.EqualTo(expected.CompletedDayCount));
            Assert.That(actual.TraversalSequence, Is.EqualTo(expected.TraversalSequence));
            Assert.That(actual.TravelHistory, Is.EqualTo(expected.TravelHistory));
            Assert.That(actual.ActiveLeg == null, Is.EqualTo(expected.ActiveLeg == null));
            if (actual.ActiveLeg != null)
            {
                Assert.That(actual.ActiveLeg.LegId, Is.EqualTo(expected.ActiveLeg.LegId));
                Assert.That(actual.ActiveLeg.EdgeId, Is.EqualTo(expected.ActiveLeg.EdgeId));
                Assert.That(actual.ActiveLeg.FromNodeId, Is.EqualTo(expected.ActiveLeg.FromNodeId));
                Assert.That(actual.ActiveLeg.ToNodeId, Is.EqualTo(expected.ActiveLeg.ToNodeId));
                Assert.That(actual.ActiveLeg.DayNumber, Is.EqualTo(expected.ActiveLeg.DayNumber));
                Assert.That(actual.ActiveLeg.SegmentIndex, Is.EqualTo(expected.ActiveLeg.SegmentIndex));
                Assert.That(actual.ActiveLeg.CompletedSegmentCount, Is.EqualTo(expected.ActiveLeg.CompletedSegmentCount));
                Assert.That(actual.ActiveLeg.IntroState, Is.EqualTo(expected.ActiveLeg.IntroState));
                Assert.That(actual.ActiveLeg.Segments.Select(segment => segment.SegmentId + "|" + segment.GenerationConfigurationId + "|" + segment.GenerationVersion),
                    Is.EqualTo(expected.ActiveLeg.Segments.Select(segment => segment.SegmentId + "|" + segment.GenerationConfigurationId + "|" + segment.GenerationVersion)));
            }
        }

        [Test]
        public void ProfileRoundTripPreservesCompleteStateAndInsertionOrder()
        {
            ProfileState original = new ProfileState(
                "profile-main",
                "world.default",
                int.MaxValue);
            original.AdvanceNodeDiscovery("node.rumored", NodeDiscoveryState.Rumored);
            original.AdvanceNodeDiscovery("node.visited", NodeDiscoveryState.Visited);
            original.AdvanceNodeDiscovery("node.sighted", NodeDiscoveryState.Sighted);
            original.AdvanceEdgeDiscovery("edge.sighted", EdgeDiscoveryState.Sighted);
            original.AdvanceEdgeDiscovery("edge.traversed", EdgeDiscoveryState.Traversed);
            original.DiscoverFact("fact.weather");
            original.AddPersistentNote("note.safe-route");
            original.RecordRunSummary(
                new ProfileRunSummary("run-won", int.MaxValue, RunStatus.Won));

            string json = PersistenceJsonSerializer.SerializeProfile(original);
            ProfileState restored = PersistenceJsonSerializer.DeserializeProfile(json);

            Assert.That(restored.ProfileId, Is.EqualTo(original.ProfileId));
            Assert.That(restored.WorldDefinitionId, Is.EqualTo(original.WorldDefinitionId));
            Assert.That(
                restored.WorldDefinitionVersion,
                Is.EqualTo(original.WorldDefinitionVersion));
            Assert.That(
                restored.NodeDiscoveries.Select(ToSnapshot),
                Is.EqualTo(original.NodeDiscoveries.Select(ToSnapshot)));
            Assert.That(
                restored.EdgeDiscoveries.Select(ToSnapshot),
                Is.EqualTo(original.EdgeDiscoveries.Select(ToSnapshot)));
            Assert.That(restored.DiscoveredFactIds, Is.EqualTo(original.DiscoveredFactIds));
            Assert.That(restored.PersistentNoteIds, Is.EqualTo(original.PersistentNoteIds));
            Assert.That(restored.RunSummaries, Has.Count.EqualTo(1));
            Assert.That(restored.RunSummaries[0].RunId, Is.EqualTo("run-won"));
            Assert.That(restored.RunSummaries[0].DaysSurvived, Is.EqualTo(int.MaxValue));
            Assert.That(restored.RunSummaries[0].Status, Is.EqualTo(RunStatus.Won));
            Assert.That(restored.CompletedRunCount, Is.EqualTo(1));
            Assert.That(restored.WonRunCount, Is.EqualTo(1));
            Assert.That(restored.LostRunCount, Is.Zero);
            Assert.That(restored.TotalDaysSurvived, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void MinimalProfileRoundTripPreservesEmptyCollections()
        {
            ProfileState original = new ProfileState("profile-min", "world.min", 1);

            ProfileState restored = PersistenceJsonSerializer.DeserializeProfile(
                PersistenceJsonSerializer.SerializeProfile(original));

            Assert.That(restored.ProfileId, Is.EqualTo("profile-min"));
            Assert.That(restored.NodeDiscoveries, Is.Empty);
            Assert.That(restored.EdgeDiscoveries, Is.Empty);
            Assert.That(restored.DiscoveredFactIds, Is.Empty);
            Assert.That(restored.PersistentNoteIds, Is.Empty);
            Assert.That(restored.RunSummaries, Is.Empty);
            Assert.That(restored.CompletedRunCount, Is.Zero);
        }

        [Test]
        public void ActiveRunRoundTripPreservesMaximumValuesToolsAndRoute()
        {
            RunState original = new RunState(
                "run-maximum",
                int.MinValue,
                new RunStateConfiguration(
                    100,
                    200,
                    int.MaxValue,
                    "node.current"));
            original.RecordRouteNode("node.start");
            original.RecordRouteNode("node.current");
            original.EquipTool(0, new ToolSlotState("tool.axe", int.MaxValue));
            original.EquipTool(1, new ToolSlotState("tool.shovel", 0));

            string json = PersistenceJsonSerializer.SerializeRun(original);
            RunState restored = PersistenceJsonSerializer.DeserializeRun(json);

            AssertRunEquals(original, restored);
        }

        [TestCase(RunStatus.Dead)]
        [TestCase(RunStatus.Won)]
        public void TerminalRunRoundTripPreservesOutcome(RunStatus status)
        {
            RunState original = CreateMinimalRun();
            if (status == RunStatus.Dead)
                original.MarkDead();
            else
                original.MarkWon();

            RunState restored = PersistenceJsonSerializer.DeserializeRun(
                PersistenceJsonSerializer.SerializeRun(original));

            AssertRunEquals(original, restored);
            Assert.Throws<InvalidOperationException>(() => restored.AdvanceDay());
        }

        [Test]
        public void MinimalRunRoundTripPreservesEmptySlotsAndZeroValues()
        {
            RunState original = CreateMinimalRun();

            RunState restored = PersistenceJsonSerializer.DeserializeRun(
                PersistenceJsonSerializer.SerializeRun(original));

            AssertRunEquals(original, restored);
            Assert.That(restored.ToolSlots, Has.Count.EqualTo(RunState.ToolSlotCount));
            Assert.That(restored.ToolSlots.All(slot => slot.IsEmpty), Is.True);
            Assert.That(restored.Route, Is.Empty);
        }

        [Test]
        public void MissingRequiredIdReturnsControlledErrorWithoutProfileData()
        {
            const string privateValue = "private-fact-that-must-not-leak";
            string json =
                "{\"schemaVersion\":2," +
                "\"worldDefinitionId\":\"world.default\"," +
                "\"worldDefinitionVersion\":1," +
                "\"nodeDiscoveries\":[]," +
                "\"edgeDiscoveries\":[]," +
                $"\"discoveredFactIds\":[\"{privateValue}\"]," +
                "\"persistentNoteIds\":[],\"runSummaries\":[]}";

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => PersistenceJsonSerializer.DeserializeProfile(json));

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.MissingField));
            Assert.That(exception.Message, Does.Not.Contain(privateValue));
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase("discoveredFactIds")]
        [TestCase("persistentNoteIds")]
        public void DuplicateProfileCollectionIdReturnsControlledError(string fieldName)
        {
            ProfileStateDto dto = CreateProfileDto();
            typeof(ProfileStateDto)
                .GetProperty(ToPropertyName(fieldName))
                .SetValue(dto, new[] { "duplicate.id", "duplicate.id" });

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => ProfileStateMapper.FromDto(dto));

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.DuplicateId));
            Assert.That(exception.FieldPath, Does.StartWith(fieldName));
        }

        [Test]
        public void DuplicateNodeDiscoveryIdReturnsControlledError()
        {
            ProfileStateDto dto = CreateProfileDto();
            dto.NodeDiscoveries = new[]
            {
                new NodeDiscoveryDto { NodeId = "node.same", State = "rumored" },
                new NodeDiscoveryDto { NodeId = "node.same", State = "visited" }
            };

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => ProfileStateMapper.FromDto(dto));

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.DuplicateId));
            Assert.That(exception.FieldPath, Is.EqualTo("nodeDiscoveries[1].nodeId"));
        }

        [Test]
        public void DuplicateEdgeDiscoveryIdReturnsControlledError()
        {
            ProfileStateDto dto = CreateProfileDto();
            dto.EdgeDiscoveries = new[]
            {
                new EdgeDiscoveryDto { EdgeId = "edge.same", State = "sighted" },
                new EdgeDiscoveryDto { EdgeId = "edge.same", State = "traversed" }
            };

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => ProfileStateMapper.FromDto(dto));

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.DuplicateId));
            Assert.That(exception.FieldPath, Is.EqualTo("edgeDiscoveries[1].edgeId"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void UnknownDiscoveryStateReturnsControlledError(bool node)
        {
            ProfileStateDto dto = CreateProfileDto();
            if (node)
            {
                dto.NodeDiscoveries = new[]
                {
                    new NodeDiscoveryDto { NodeId = "node.invalid", State = "unknown" }
                };
            }
            else
            {
                dto.EdgeDiscoveries = new[]
                {
                    new EdgeDiscoveryDto { EdgeId = "edge.invalid", State = "unknown" }
                };
            }

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => ProfileStateMapper.FromDto(dto));

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.InvalidValue));
            Assert.That(
                exception.FieldPath,
                Is.EqualTo(node ? "nodeDiscoveries[0].state" : "edgeDiscoveries[0].state"));
        }

        [Test]
        public void DuplicateRunSummaryIdReturnsControlledError()
        {
            ProfileStateDto dto = CreateProfileDto();
            dto.RunSummaries = new[]
            {
                new ProfileRunSummaryDto
                {
                    RunId = "run-duplicate",
                    DaysSurvived = 1,
                    Status = RunStatusIds.Dead
                },
                new ProfileRunSummaryDto
                {
                    RunId = "run-duplicate",
                    DaysSurvived = 2,
                    Status = RunStatusIds.Won
                }
            };

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => ProfileStateMapper.FromDto(dto));

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.DuplicateId));
            Assert.That(exception.FieldPath, Is.EqualTo("runSummaries[1].runId"));
        }

        [Test]
        public void DuplicateJsonPropertyIsRejectedInsteadOfUsingEitherValue()
        {
            const string json = "{\"schemaVersion\":1,\"schemaVersion\":2}";

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => PersistenceJsonSerializer.DeserializeProfile(json));

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.InvalidJson));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FutureSchemaIsRejectedBeforeInterpretingVersionOneFields(bool profile)
        {
            string futureDocument = profile
                ? "{\"schemaVersion\":5}"
                : "{\"schemaVersion\":12}";

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(() =>
            {
                if (profile)
                    PersistenceJsonSerializer.DeserializeProfile(futureDocument);
                else
                    PersistenceJsonSerializer.DeserializeRun(futureDocument);
            });

            Assert.That(
                exception.Error,
                Is.EqualTo(PersistenceDataError.UnsupportedSchemaVersion));
            Assert.That(exception.FieldPath, Is.EqualTo("schemaVersion"));
        }

        [Test]
        public void MissingCollectionsAndInvalidToolSlotShapeReturnControlledErrors()
        {
            ProfileStateDto profileDto = CreateProfileDto();
            profileDto.NodeDiscoveries = null;
            RunStateDto runDto = CreateRunDto();
            runDto.ToolSlots = new[] { new ToolSlotDto() };

            PersistenceDataException profileException =
                Assert.Throws<PersistenceDataException>(
                    () => ProfileStateMapper.FromDto(profileDto));
            PersistenceDataException runException = Assert.Throws<PersistenceDataException>(
                () => RunStateMapper.FromDto(runDto));

            Assert.That(profileException.Error, Is.EqualTo(PersistenceDataError.MissingField));
            Assert.That(profileException.FieldPath, Is.EqualTo("nodeDiscoveries"));
            Assert.That(runException.Error, Is.EqualTo(PersistenceDataError.InvalidValue));
            Assert.That(runException.FieldPath, Is.EqualTo("toolSlots"));
        }

        [Test]
        public void NullToolIdReturnsMissingFieldWhileEmptyToolIdRemainsAnEmptySlot()
        {
            RunStateDto missingToolIdDto = CreateRunDto();
            missingToolIdDto.ToolSlots[0].ToolId = null;

            PersistenceDataException exception = Assert.Throws<PersistenceDataException>(
                () => RunStateMapper.FromDto(missingToolIdDto));
            RunState restored = RunStateMapper.FromDto(CreateRunDto());

            Assert.That(exception.Error, Is.EqualTo(PersistenceDataError.MissingField));
            Assert.That(exception.FieldPath, Is.EqualTo("toolSlots[0].toolId"));
            Assert.That(restored.ToolSlots[0].IsEmpty, Is.True);
        }

        [Test]
        public void PersistenceDtosAndAssemblyHaveNoUnityObjectReferences()
        {
            Type[] dtoTypes =
            {
                typeof(ProfileStateDto),
                typeof(NodeDiscoveryDto),
                typeof(EdgeDiscoveryDto),
                typeof(ProfileRunSummaryDto),
                typeof(RunStateDto),
                typeof(ToolSlotDto)
            };

            foreach (Type dtoType in dtoTypes)
            {
                PropertyInfo[] properties = dtoType.GetProperties(
                    BindingFlags.Instance | BindingFlags.Public);
                Assert.That(
                    properties.Any(property =>
                        typeof(UnityEngine.Object).IsAssignableFrom(property.PropertyType)),
                    Is.False,
                    dtoType.FullName);
            }

            string[] assemblyReferences = typeof(ProfileStateDto).Assembly
                .GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .ToArray();
            Assert.That(
                assemblyReferences.Any(name =>
                    name.StartsWith("UnityEngine", StringComparison.Ordinal)),
                Is.False);
        }

        private static RunState CreateMinimalRun()
        {
            return new RunState(
                "run-minimum",
                0,
                new RunStateConfiguration(0, 0, 0, "node.start"));
        }

        private static ProfileStateDto CreateProfileDto()
        {
            return new ProfileStateDto
            {
                SchemaVersion = ProfileStateDto.CurrentSchemaVersion,
                ProfileId = "profile-main",
                WorldDefinitionId = "world.default",
                WorldDefinitionVersion = 1,
                NodeDiscoveries = Array.Empty<NodeDiscoveryDto>(),
                EdgeDiscoveries = Array.Empty<EdgeDiscoveryDto>(),
                DiscoveredFactIds = Array.Empty<string>(),
                PersistentNoteIds = Array.Empty<string>(),
                RunSummaries = Array.Empty<ProfileRunSummaryDto>()
            };
        }


        private static string ToSnapshot(NodeDiscovery discovery)
        {
            return $"{discovery.NodeId}:{discovery.State}";
        }

        private static string ToSnapshot(EdgeDiscovery discovery)
        {
            return $"{discovery.EdgeId}:{discovery.State}";
        }
        private static RunStateDto CreateRunDto()
        {
            return new RunStateDto
            {
                SchemaVersion = RunStateDto.CurrentSchemaVersion,
                RunId = "run-main",
                RunSeed = 1,
                CurrentDay = 1,
                WorldNodeId = "node.start",
                Health = 100,
                Food = 100,
                Status = RunStatusIds.Active,
                ToolSlots = new[] { new ToolSlotDto(), new ToolSlotDto() },
                Route = Array.Empty<string>()
            };
        }

        private static void AssertRunEquals(RunState expected, RunState actual)
        {
            Assert.That(actual.RunId, Is.EqualTo(expected.RunId));
            Assert.That(actual.RunSeed, Is.EqualTo(expected.RunSeed));
            Assert.That(actual.CurrentDay, Is.EqualTo(expected.CurrentDay));
            Assert.That(actual.WorldNodeId, Is.EqualTo(expected.WorldNodeId));
            Assert.That(actual.Health, Is.EqualTo(expected.Health));
            Assert.That(actual.Satiety, Is.EqualTo(expected.Satiety));
            Assert.That(actual.Status, Is.EqualTo(expected.Status));
            Assert.That(actual.Route, Is.EqualTo(expected.Route));
            Assert.That(actual.ToolSlots, Has.Count.EqualTo(expected.ToolSlots.Count));
            for (int index = 0; index < expected.ToolSlots.Count; index++)
            {
                Assert.That(
                    actual.ToolSlots[index].ToolId,
                    Is.EqualTo(expected.ToolSlots[index].ToolId));
                Assert.That(
                    actual.ToolSlots[index].RemainingUses,
                    Is.EqualTo(expected.ToolSlots[index].RemainingUses));
            }
        }

        private static string ToPropertyName(string jsonFieldName)
        {
            return char.ToUpperInvariant(jsonFieldName[0]) + jsonFieldName.Substring(1);
        }
    }
}