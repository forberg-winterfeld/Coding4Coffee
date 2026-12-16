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
        /// <param name="dispatcher">A control owned by the UI thread of all supplied controls.</param>
        /// <returns>A task that completes after the controls have been updated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="dispatcher"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// The dispatcher must have a created handle and a running message loop and must remain usable until the task completes.
        /// All supplied controls must belong to its UI thread; this requirement is not checked by the command.
        /// Exceptions raised during the update are propagated through the returned task.
        /// </remarks>
        public Task ExecuteAsync(Control dispatcher)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            return dispatcher.InvokeAsync(() => Execute(null));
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
