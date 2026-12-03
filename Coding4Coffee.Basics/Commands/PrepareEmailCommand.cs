using Coding4Coffee.Basics.Extensions;
using MimeKit;
using System.Windows.Input;

namespace Coding4Coffee.Basics.Commands
{
    /// <summary>
    /// Prepares an email as an EML file and opens it with the associated application.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This provides an alternative to Outlook COM interop for preparing a message for the user to review and edit
    /// before sending. The command does not send the message; editing behavior depends on the associated application
    /// and its version or configuration.
    /// </para>
    /// <para>
    /// Each execution uses a GUID-based file name to minimize collisions, including when an earlier message is still open.
    /// Files are not deleted by this command. Applications using a dedicated <see cref="EmailSaveFolder"/> should clean it
    /// up on shutdown, accounting for files still in use. The default is <see cref="Path.GetTempPath"/>; applications may
    /// leave cleanup to the operating system, but should not assume when or whether it will occur. EML files may contain
    /// sensitive message content and recipient information.
    /// </para>
    /// </remarks>
    public class PrepareEmailCommand : ICommand
    {
        private readonly Func<IEnumerable<MailboxAddress>>? _fromProvider;
        private readonly Func<IEnumerable<MailboxAddress>>? _toProvider;
        private readonly Func<IEnumerable<MailboxAddress>>? _ccProvider;
        private readonly Func<IEnumerable<MailboxAddress>>? _bccProvider;
        private readonly Func<IEnumerable<MailboxAddress>>? _replyToProvider;
        private readonly Func<string>? _subjectProvider;
        private readonly Func<TextPart>? _bodyProvider;
        private readonly Func<object?, bool>? _canExecuteProvider;
        private readonly OpenFileCommand _openFileCommand;
        private readonly Action<DirectoryInfo> _ensureDirectory;
        private readonly Action<MimeMessage, string> _writeMessage;

        /// <summary>
        /// Initializes a command that obtains email content from optional providers.
        /// </summary>
        /// <param name="fromProvider">Provides sender addresses, or <see langword="null"/> to leave them empty.</param>
        /// <param name="toProvider">Provides recipient addresses, or <see langword="null"/> to leave them empty.</param>
        /// <param name="ccProvider">Provides CC addresses, or <see langword="null"/> to leave them empty.</param>
        /// <param name="bccProvider">Provides BCC addresses, or <see langword="null"/> to leave them empty.</param>
        /// <param name="replyToProvider">Provides reply-to addresses, or <see langword="null"/> to leave them empty.</param>
        /// <param name="subjectProvider">Provides the subject; if absent or returning <see langword="null"/>, uses <c>Email subject</c>.</param>
        /// <param name="bodyProvider">Provides a text body; if absent or returning <see langword="null"/>, uses a plain-text <c>Email body</c>.</param>
        /// <param name="canExecuteProvider">Optional predicate receiving the command parameter to determine whether execution is allowed.</param>
        /// <param name="emailSaveFolder">Directory for generated files, or <see langword="null"/> to use <see cref="Path.GetTempPath"/>.</param>
        /// <remarks>Providers are evaluated during each execution. The command creates the destination directory if needed.</remarks>
        public PrepareEmailCommand(Func<IEnumerable<MailboxAddress>>? fromProvider = null,
                                   Func<IEnumerable<MailboxAddress>>? toProvider = null,
                                   Func<IEnumerable<MailboxAddress>>? ccProvider = null,
                                   Func<IEnumerable<MailboxAddress>>? bccProvider = null,
                                   Func<IEnumerable<MailboxAddress>>? replyToProvider = null,
                                   Func<string>? subjectProvider = null,
                                   Func<TextPart>? bodyProvider = null,
                                   Func<object?, bool>? canExecuteProvider = null,
                                   DirectoryInfo? emailSaveFolder = null)
            : this(fromProvider, toProvider, ccProvider, bccProvider, replyToProvider, subjectProvider,
                   bodyProvider, canExecuteProvider, emailSaveFolder, null, null, null)
        {
        }

        internal PrepareEmailCommand(Func<IEnumerable<MailboxAddress>>? fromProvider,
                                     Func<IEnumerable<MailboxAddress>>? toProvider,
                                     Func<IEnumerable<MailboxAddress>>? ccProvider,
                                     Func<IEnumerable<MailboxAddress>>? bccProvider,
                                     Func<IEnumerable<MailboxAddress>>? replyToProvider,
                                     Func<string>? subjectProvider,
                                     Func<TextPart>? bodyProvider,
                                     Func<object?, bool>? canExecuteProvider,
                                     DirectoryInfo? emailSaveFolder,
                                     OpenFileCommand? openFileCommand,
                                     Action<DirectoryInfo>? ensureDirectory,
                                     Action<MimeMessage, string>? writeMessage)
        {
            _fromProvider = fromProvider;
            _toProvider = toProvider;
            _ccProvider = ccProvider;
            _bccProvider = bccProvider;
            _replyToProvider = replyToProvider;
            _subjectProvider = subjectProvider;
            _bodyProvider = bodyProvider;
            _canExecuteProvider = canExecuteProvider;

            EmailSaveFolder = emailSaveFolder ?? new DirectoryInfo(Path.GetTempPath());
            _openFileCommand = openFileCommand ?? new OpenFileCommand
            {
                WorkingDirectory = EmailSaveFolder.FullName
            };
            _ensureDirectory = ensureDirectory ?? (directory => directory.EnsureExits());
            _writeMessage = writeMessage ?? ((message, path) => message.WriteTo(path));
            _openFileCommand.Executed += (s, e) => RaiseExecuted();
        }

        private void RaiseExecuted()
            => Executed?.Invoke(this, EventArgs.Empty);

        /// <summary>
        /// Gets the directory in which generated EML files are saved.
        /// </summary>
        /// <remarks>Defaults to <see cref="Path.GetTempPath"/>. The command does not remove generated files.</remarks>
        public DirectoryInfo EmailSaveFolder { get; }

        /// <summary>
        /// Occurs when the command's ability to execute may have changed.
        /// </summary>
        public event EventHandler? CanExecuteChanged;

        /// <summary>
        /// Occurs after the generated file has been launched, not when the email is edited or sent.
        /// </summary>
        public event EventHandler? Executed;

        /// <summary>
        /// Occurs when preparing or opening the email fails. Without a subscriber, the exception is rethrown.
        /// </summary>
        /// <remarks>
        /// The event includes the original exception. A subscriber suppresses the original exception unless it throws;
        /// <see cref="CommandErrorEventArgs.Handled"/> is not inspected. Exceptions from the execution predicate propagate directly.
        /// </remarks>
        public event EventHandler<CommandErrorEventArgs>? ExecutionFailed;

        /// <summary>
        /// Determines whether the command may execute using the configured predicate.
        /// </summary>
        /// <param name="parameter">The parameter passed to the optional predicate.</param>
        /// <returns>The predicate result, or <see langword="true"/> when no predicate is configured.</returns>
        public bool CanExecute(object? parameter)
            => _canExecuteProvider?.Invoke(parameter) ?? true;

        /// <summary>
        /// Creates an EML file and launches it using the associated application when execution is permitted.
        /// </summary>
        /// <param name="parameter">The parameter passed to the optional execution predicate.</param>
        /// <remarks>When <see cref="CanExecute"/> returns <see langword="false"/>, no file is created or opened.</remarks>
        public void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
                return;

            try
            {
                var path = Path.Combine(EmailSaveFolder.FullName, $"{Guid.NewGuid()}.eml");

                var message = new MimeMessage();

                if (_fromProvider != null)
                    message.From.AddRange(_fromProvider());
                if (_toProvider != null)
                    message.To.AddRange(_toProvider());
                if (_ccProvider != null)
                    message.Cc.AddRange(_ccProvider());
                if (_bccProvider != null)
                    message.Bcc.AddRange(_bccProvider());
                if (_replyToProvider != null)
                    message.ReplyTo.AddRange(_replyToProvider());

                message.Subject = _subjectProvider?.Invoke() ?? "Email subject";
                message.Body = _bodyProvider?.Invoke() ?? new TextPart("plain") { Text = "Email body" };

                _ensureDirectory(EmailSaveFolder);

                _writeMessage(message, path);
                _openFileCommand.Execute(path);
            }
            catch (Exception ex)
            {
                var handler = ExecutionFailed;
                if (handler == null)
                    throw;

                handler(this, new CommandErrorEventArgs(ex));
            }
        }

        /// <summary>
        /// Raises <see cref="CanExecuteChanged"/> to notify subscribers that execution availability may have changed.
        /// </summary>
        public void RaiseCanExecuteChanged()
            => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
