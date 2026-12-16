using Coding4Coffee.Basics.Commands;
using System;
using System.Collections.Generic;

namespace Coding4Coffee.WinForms.Commands
{
    /// <summary>
    /// Enables the controls supplied to the command.
    /// </summary>
    /// <remarks>
    /// Sets each control's <see cref="Control.Enabled"/> property to <see langword="true"/>.
    /// Execute must be called on the owning UI thread of all supplied controls; use <see cref="ExecuteAsync(Control)"/>
    /// to dispatch from another thread. A control remains effectively disabled while its parent is disabled.
    /// </remarks>
    /// <remarks>
    /// Initializes a command that enables the specified controls.
    /// </remarks>
    /// <param name="controls">The controls to enable.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="controls"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when a control in <paramref name="controls"/> is <see langword="null"/>.</exception>
    /// <remarks>The supplied array is copied when the command is created.</remarks>
    public class EnableControlsCommand(params Control[] controls) : AlwaysExecutableCommand
    {
        /// <summary>
        /// Gets the default control used to dispatch asynchronous execution to the UI thread.
        /// </summary>
        /// <remarks>An explicit dispatcher passed to <see cref="ExecuteAsync(Control)"/> takes precedence.</remarks>
        public Control? Dispatcher { get; init; }

        private readonly IReadOnlyList<Control> _controls = ControlCommandHelper.CopyAndValidate(controls);

        /// <summary>
        /// Enables the associated controls.
        /// </summary>
        /// <param name="_">Unused.</param>
        public override void Execute(object? _)
        {
            foreach (var control in _controls)
                control.Enabled = true;
        }

        /// <summary>
        /// Dispatches the command to the UI thread associated with the specified control.
        /// </summary>
        /// <param name="dispatcher">A control owned by the UI thread of all supplied controls, or <see langword="null"/> to use <see cref="Dispatcher"/>.</param>
        /// <returns>A task that completes after the controls have been updated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when both <paramref name="dispatcher"/> and <see cref="Dispatcher"/> are <see langword="null"/>.</exception>
        /// <remarks>
        /// An explicit dispatcher takes precedence over <see cref="Dispatcher"/>.
        /// The dispatcher must have a created handle and a running message loop and must remain usable until the task completes.
        /// All supplied controls must belong to its UI thread; this requirement is not checked by the command.
        /// Exceptions raised during the update are propagated through the returned task.
        /// </remarks>
        /// <exception cref="ObjectDisposedException">Thrown when the dispatcher is disposed or disposing.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the dispatcher's handle has not been created.</exception>
        public Task ExecuteAsync(Control? dispatcher = null)
            => ExecuteAsync(dispatcher, CancellationToken.None);

        /// <summary>
        /// Dispatches the command to the UI thread, with support for cancellation.
        /// </summary>
        /// <param name="dispatcher">The dispatcher, or <see langword="null"/> to use <see cref="Dispatcher"/>.</param>
        /// <param name="cancellationToken">A token cancelled when execution should no longer be awaited.</param>
        /// <returns>A task representing the dispatch and update.</returns>
        /// <exception cref="ArgumentNullException">Thrown when neither dispatcher is supplied.</exception>
        /// <exception cref="ObjectDisposedException">Thrown when the dispatcher is disposed or disposing.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the dispatcher's handle has not been created.</exception>
        /// <exception cref="OperationCanceledException">Thrown when cancellation is requested.</exception>
        /// <remarks>
        /// Cancel the token when the dispatcher closes or its handle is destroyed, so an outstanding call does not wait indefinitely.
        /// Cancellation may complete the task while an update is already running; updates are not atomic and are not rolled back.
        /// The dispatcher must belong to the UI thread of all supplied controls and have a running message loop.
        /// </remarks>
        public Task ExecuteAsync(Control? dispatcher, CancellationToken cancellationToken)
        {
            dispatcher ??= Dispatcher;
            ArgumentNullException.ThrowIfNull(dispatcher);

            return ControlCommandHelper.ExecuteAsync(dispatcher, () => Execute(null), cancellationToken);
        }

        /// <summary>
        /// Executes the command in response to an event on the controls' owning UI thread.
        /// </summary>
        /// <param name="_">The event sender; ignored.</param>
        /// <param name="__">The event data; ignored.</param>
        public void Execute(object _, EventArgs __)
            => Execute(null);
    }
}
