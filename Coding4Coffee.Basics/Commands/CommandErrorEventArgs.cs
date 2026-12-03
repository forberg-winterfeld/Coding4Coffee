namespace Coding4Coffee.Basics.Commands
{
    /// <summary>
    /// Provides details of an error that occurred during command execution.
    /// </summary>
    /// <param name="exception">The exception raised during execution.</param>
    public class CommandErrorEventArgs(Exception exception) : EventArgs
    {
        /// <summary>
        /// Gets the exception that occurred during command execution.
        /// </summary>
        public Exception Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));

        /// <summary>
        /// Gets or sets a value indicating whether the exception has been handled by the subscriber.
        /// </summary>
        /// <remarks>
        /// Defaults to <see langword="false"/>. This flag is available to subscribers and custom error handlers;
        /// commands do not inspect it unless explicitly documented otherwise.
        /// </remarks>
        public bool Handled { get; set; }
    }
}
