using System.Windows.Forms;
using System.Windows.Input;

namespace Coding4Coffee.WinForms.Commands
{
    /// <summary>
    /// Command to read data from the Windows Clipboard and make it available to paste handlers.
    /// </summary>
    /// <remarks>
    /// Raises <see cref="Pasted"/> with the clipboard <see cref="IDataObject"/> so consumers can retrieve text,
    /// files, images, or other formats supported by the clipboard.
    /// </remarks>
    public class PasteFromClipboardCommand : ICommand
    {
        private readonly Func<IDataObject?> _clipboardGetter;
        private readonly Func<object?, bool>? _canExecute;

        /// <summary>
        /// Gets the most recent data object read from the clipboard by this command.
        /// </summary>
        public IDataObject? LastPastedData { get; private set; }

        /// <summary>
        /// Event that is raised when the command's ability to execute changes.
        /// </summary>
        public event EventHandler? CanExecuteChanged;

        /// <summary>
        /// Event that is raised after data has been read from the clipboard.
        /// </summary>
        public event EventHandler<IDataObject>? Pasted;

        /// <summary>
        /// Initializes a new instance of the <see cref="PasteFromClipboardCommand"/> class.
        /// </summary>
        /// <param name="canExecute">Optional predicate to determine whether the command can execute.</param>
        public PasteFromClipboardCommand(Func<object?, bool>? canExecute = null)
            : this(Clipboard.GetDataObject, canExecute)
        {
        }

        internal PasteFromClipboardCommand(Func<IDataObject?> clipboardGetter, Func<object?, bool>? canExecute)
        {
            ArgumentNullException.ThrowIfNull(clipboardGetter);
            _clipboardGetter = clipboardGetter;
            _canExecute = canExecute;
        }

        /// <summary>
        /// Determines whether clipboard data is available and any configured predicate passes.
        /// </summary>
        /// <param name="parameter">An optional parameter passed to the configured predicate.</param>
        /// <returns><see langword="true"/> if the clipboard contains data; otherwise, <see langword="false"/>.</returns>
        public virtual bool CanExecute(object? parameter)
        {
            IDataObject? data = _clipboardGetter();
            return HasData(data) && (_canExecute?.Invoke(parameter) ?? true);
        }

        /// <summary>
        /// Reads the current clipboard data and raises <see cref="Pasted"/>.
        /// </summary>
        /// <param name="parameter">An optional parameter passed to the configured predicate.</param>
        public virtual void Execute(object? parameter)
        {
            IDataObject? data = _clipboardGetter();
            if (data is null || data.GetFormats().Length == 0 || !(_canExecute?.Invoke(parameter) ?? true))
                return;

            LastPastedData = data;
            OnPasted(data);
        }

        /// <summary>
        /// Raises the <see cref="CanExecuteChanged"/> event.
        /// </summary>
        public void RaiseCanExecuteChanged()
            => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

        /// <summary>
        /// Raises the <see cref="Pasted"/> event.
        /// </summary>
        /// <param name="data">The data read from the clipboard.</param>
        protected virtual void OnPasted(IDataObject data)
            => Pasted?.Invoke(this, data);

        private static bool HasData(IDataObject? data)
            => data?.GetFormats().Length > 0;
    }
}
