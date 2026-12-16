namespace Coding4Coffee.WinForms.Commands
{
    internal static class ControlCommandHelper
    {
        internal static Control[] CopyAndValidate(Control[] controls)
        {
            ArgumentNullException.ThrowIfNull(controls);

            var copy = (Control[])controls.Clone();
            for (int i = 0; i < copy.Length; i++)
                if (copy[i] is null)
                    throw new ArgumentException($"The control at index {i} must not be null.", nameof(controls));

            return copy;
        }

        internal static async Task ExecuteAsync(Control dispatcher, Action action, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            cancellationToken.ThrowIfCancellationRequested();
            ObjectDisposedException.ThrowIf(dispatcher.IsDisposed || dispatcher.Disposing, dispatcher);

            var executed = false;
            await dispatcher.InvokeAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                ObjectDisposedException.ThrowIf(dispatcher.IsDisposed || dispatcher.Disposing, dispatcher);
                Volatile.Write(ref executed, true);
                action();
            }, cancellationToken).ConfigureAwait(false);

            if (!Volatile.Read(ref executed))
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw new InvalidOperationException("The dispatched action did not execute.");
            }
        }
    }
}
