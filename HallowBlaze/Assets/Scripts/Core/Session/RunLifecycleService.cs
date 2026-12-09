using System;
using System.Linq;
using HallowBlaze.Core.Persistence.Storage;
using HallowBlaze.Core.State;

namespace HallowBlaze.Core.Session
{
    public sealed class RunLifecycleService
    {
        private readonly GameSession session;
        private readonly ISaveStore saveStore;
        private bool pendingAbandonEvidence;

        public RunLifecycleService(GameSession session, ISaveStore saveStore)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.saveStore = saveStore ?? throw new ArgumentNullException(nameof(saveStore));
        }

        public SaveStoreResult StartNewRun(
            string runId,
            int runSeed,
            RunStateConfiguration configuration)
        {
            RunState run = new RunState(runId, runSeed, configuration);
            SaveStoreResult profileResult = saveStore.SaveProfile(session.Profile);
            if (profileResult.IsFailure)
                return profileResult;

            SaveStoreResult saveResult = saveStore.SaveRun(run);
            if (saveResult.IsFailure)
                return saveResult;

            session.ContinueRun(run);
            return saveResult;
        }

        public SaveStoreResult<RunState> ContinueRun()
        {
            SaveStoreResult<RunState> loadResult = InspectContinue(saveStore);
            if (loadResult.IsFailure)
                return loadResult;

            RunState run = loadResult.Data;
            if (session.Profile.RunSummaries.Any(summary => summary.RunId == run.RunId))
                return SaveStoreResultExtensions.Corrupt<RunState>(
                    "The run save is not an active resumable run.");

            session.ContinueRun(run);
            return loadResult;
        }

        public static SaveStoreResult<RunState> InspectContinue(ISaveStore saveStore)
        {
            if (saveStore == null)
                throw new ArgumentNullException(nameof(saveStore));

            SaveStoreResult<ProfileState> profileResult = saveStore.LoadProfile();
            if (profileResult.IsFailure)
                return CopyFailure<RunState>(profileResult);

            SaveStoreResult<RunState> runResult = saveStore.LoadRun();
            if (runResult.IsFailure)
                return runResult;

            RunState run = runResult.Data;
            if (run == null ||
                run.Status != RunStatus.Active ||
                profileResult.Data.RunSummaries.Any(summary => summary.RunId == run.RunId))
                return SaveStoreResultExtensions.Corrupt<RunState>(
                    "The run save is not an active resumable run.");

            return runResult;
        }

        public SaveStoreResult SaveBoardBoundary()
        {
            return saveStore.SaveRun(RequireActiveRun());
        }

        /// <summary>Commits only a fixed-source transfer into the existing board checkpoint, not local board turns.</summary>
        public SaveStoreResult SaveToolSourceTransfer(BoardRequest request, string sourceId, int slotIndex,
            ToolInstanceState incoming, ToolInstanceState displaced)
        {
            var stored = saveStore.LoadRun();
            if (stored.IsFailure) return new SaveStoreResult(stored.Type, stored.ErrorMessage);
            RunState checkpoint = stored.Data;
            if (sourceId == null || incoming == null || slotIndex < 0 || slotIndex >= RunState.ToolSlotCount ||
                request?.Address == null || !BoardOutcomeIdentityGuard.ValidateRequest(request, checkpoint, out _))
                return SaveStoreResult.Corrupt("Fixed source transfer does not match the saved board.");
            if (checkpoint.IsToolSourceTaken(sourceId)) return SaveStoreResult.Success();
            var equipped = checkpoint.ToolSlots.Select(slot => slot.Instance).ToArray();
            if (equipped[slotIndex]?.InstanceId != displaced?.InstanceId)
                return SaveStoreResult.Corrupt("Fixed source transfer disagrees with saved equipment ownership.");
            equipped[slotIndex] = incoming;
            checkpoint.RestoreToolState(Math.Max(checkpoint.ToolInstanceSequence, RequireActiveRun().ToolInstanceSequence), equipped);
            checkpoint.MarkToolSourceTaken(sourceId);
            if (displaced != null)
            {
                if (!checkpoint.RecordToolSourceExchange(new ToolSourceExchange(sourceId, request.Address.LegId, displaced)))
                    return SaveStoreResult.Corrupt("Displaced tool could not be retained at its source board.");
            }
            return saveStore.SaveRun(checkpoint);
        }

        public SaveStoreResult ExitToMenu()
        {
            RequireActiveRun();
            session.AbandonRun();
            return SaveStoreResult.Success();
        }

        public SaveStoreResult DeleteRunAndAbandon()
        {
            if (session.ActiveRun != null)
                pendingAbandonEvidence |= RecordResourceEvidence(session.ActiveRun);
            if (pendingAbandonEvidence)
            {
                SaveStoreResult saved = saveStore.SaveProfile(session.Profile);
                if (saved.IsFailure) return saved;
                pendingAbandonEvidence = false;
            }
            SaveStoreResult deleteResult = saveStore.DeleteRun();
            if (deleteResult.IsSuccess)
                session.AbandonRun();

            return deleteResult;
        }

        /// <summary>Closes the dead run, retaining only fully completed days in its profile summary.</summary>
        /// <returns>The save/delete result; failed finalization can be retried without duplicating the summary.</returns>
        public SaveStoreResult MarkDead()
        {
            return CompleteRun(RunStatus.Dead);
        }

        /// <summary>Closes the won run and records its completed-day total without counting an active leg.</summary>
        /// <returns>The save/delete result; failed finalization can be retried without duplicating the summary.</returns>
        public SaveStoreResult MarkWon()
        {
            return CompleteRun(RunStatus.Won);
        }

        private SaveStoreResult CompleteRun(RunStatus outcome)
        {
            if (outcome != RunStatus.Dead && outcome != RunStatus.Won)
                throw new ArgumentException("A terminal run outcome is required.", nameof(outcome));

            RunState run = session.GetCurrentRun();
            if (run.Status == RunStatus.Active)
            {
                if (outcome == RunStatus.Dead)
                    session.MarkDead();
                else
                    session.MarkWon();
            }
            else if (run.Status != outcome)
            {
                throw new InvalidOperationException(
                    "A completed run cannot be finalized with a different outcome.");
            }

            session.Profile.RecordRunSummary(
                new ProfileRunSummary(run.RunId, run.CompletedDayCount, outcome));
            RecordResourceEvidence(run);

            SaveStoreResult profileResult = saveStore.SaveProfile(session.Profile);
            if (profileResult.IsFailure)
                return profileResult;

            SaveStoreResult deleteResult = saveStore.DeleteRun();
            if (deleteResult.IsSuccess)
                session.AbandonRun();

            return deleteResult;
        }

        private bool RecordResourceEvidence(RunState run)
        {
            bool changed = false;
            foreach (RouteResourceObservation sample in run.CompletedResourceObservations)
                changed |= session.Profile.RecordResourceObservation(sample);
            RouteResourceObservation partial = run.ActiveLeg?.SummarizeResources(run.RunId, false);
            if (partial != null) changed |= session.Profile.RecordResourceObservation(partial);
            return changed;
        }

        private RunState RequireActiveRun()
        {
            RunState run = session.GetCurrentRun();
            if (run.Status != RunStatus.Active)
                throw new InvalidOperationException("The current run is already complete.");

            return run;
        }

        private static SaveStoreResult<T> CopyFailure<T>(SaveStoreResult<ProfileState> result)
        {
            return new SaveStoreResult<T>(result.Type, default, result.ErrorMessage);
        }
    }
}