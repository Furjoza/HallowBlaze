using System;
using System.Threading;
using System.Threading.Tasks;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using UnityEngine;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>Owns one free, transient pocket selection; final keyboard/hotbar presentation belongs to M10.7.</summary>
    public sealed class QuickPocketPresenter : MonoBehaviour, IDisposable
    {
        private BoardRuntime runtime;
        private CommandPresentationCoordinator coordinator;
        private Func<bool> inputAllowed;
        private Func<string, bool> beginStoneAim;
        private bool disposed;

        /// <summary>Gets the selected exact snapshot, or null for an ordinary unmodified next command.</summary>
        public QuickPocketOption Selection { get; private set; }

        /// <summary>Borrows one board lifetime and the existing sole command coordinator.</summary>
        public void Bind(BoardRuntime runtime, CommandPresentationCoordinator coordinator, Func<bool> inputAllowed = null,
            Func<string, bool> beginStoneAim = null)
        {
            if (this.runtime != null || disposed) throw new InvalidOperationException("A quick selection belongs to one board.");
            this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            this.coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            this.inputAllowed = inputAllowed;
            this.beginStoneAim = beginStoneAim;
        }

        /// <summary>Chooses or replaces one legal pocket snapshot for free; pause, setup, replay and other modals cannot select.</summary>
        public bool TrySelect(string pocketId, GridPosition? landing = null)
        {
            if (!CanSelect()) return false;
            QuickPocketOption option = runtime.QuickPockets.GetOption(runtime.BoardState, runtime.RunState, runtime.PlayerId, pocketId, landing);
            if (option == null) return false;
            if (option.Effect.IsStoneThrow && !landing.HasValue && beginStoneAim != null) return beginStoneAim(pocketId);
            Selection = option;
            return true;
        }

        /// <summary>Clears only the uncommitted selection for free while idle; it never discards a carried item.</summary>
        public bool ClearSelection()
        {
            if (!CanSelect()) return false;
            Selection = null;
            return true;
        }

        /// <summary>Forgets a modifier on entering the mutually exclusive bag session or lifecycle cleanup, without consuming an item.</summary>
        public void ForgetSelection() => Selection = null;

        /// <summary>Submits the chosen snapshot with one primary through the sole coordinator; blocked/canceled attempts preserve it.</summary>
        public async Task<CommandSubmission> SubmitAsync(PlayerCommand primary, CancellationToken token = default)
        {
            if (disposed) return new CommandSubmission(CommandSubmissionStatus.Blocked);
            PlayerCommand command = Selection == null ? primary : Selection.CreateCommand(primary);
            CommandSubmission submission = await coordinator.SubmitAsync(command, token);
            Complete(submission);
            return submission;
        }

        /// <summary>Forgets a resolved or rejected snapshot, including a pickup modal's frozen selection; no automatic retargeting occurs.</summary>
        public void Complete(CommandSubmission submission)
        {
            if (submission?.Result != null) Selection = null;
        }

        private bool CanSelect() => !disposed && runtime != null && !runtime.IsDisposed && !runtime.Controller.IsTerminal &&
            runtime.RunState.Status == Core.State.RunStatus.Active && coordinator.CanSubmit && (inputAllowed?.Invoke() ?? true);

        private void OnDisable() => Selection = null;
        private void OnDestroy() => Dispose();
        /// <summary>Forgets this lifetime's selection without touching borrowed runtime, resources, items or other input owners.</summary>
        public void Dispose() { disposed = true; Selection = null; }
    }
}