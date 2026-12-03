using Coding4Coffee.Basics.Commands;
using MimeKit;

namespace Coding4Coffee.Basics.Tests.Commands
{
    public class PrepareEmailCommandTests
    {
        [Fact]
        public void Execute_WhenCanExecuteIsFalse_DoesNotInvokeProviders()
        {
            bool providerCalled = false;
            var command = new PrepareEmailCommand(
                subjectProvider: () => { providerCalled = true; return "Subject"; },
                canExecuteProvider: _ => false);

            command.Execute(null);

            Assert.False(providerCalled);
        }

        [Fact]
        public void Execute_WhenProviderFails_PropagatesException()
        {
            var expected = new InvalidOperationException("Provider failed");
            var command = new PrepareEmailCommand(subjectProvider: () => throw expected);

            Assert.Same(expected, Assert.Throws<InvalidOperationException>(() => command.Execute(null)));
        }

        [Fact]
        public void Execute_WhenProviderFails_NotifiesSubscriber()
        {
            var expected = new InvalidOperationException("Provider failed");
            var command = new PrepareEmailCommand(subjectProvider: () => throw expected);
            object? sender = null;
            CommandErrorEventArgs? error = null;
            bool executed = false;
            command.ExecutionFailed += (s, e) => { sender = s; error = e; };
            command.Executed += (_, _) => executed = true;

            command.Execute(null);

            Assert.Same(command, sender);
            Assert.NotNull(error);
            Assert.Same(expected, error.Exception);
            Assert.False(executed);
        }

        [Fact]
        public void Execute_WhenFailureHandlerThrows_PropagatesHandlerException()
        {
            var expected = new InvalidOperationException("Handler failed");
            var command = new PrepareEmailCommand(subjectProvider: () => throw new InvalidOperationException("Provider failed"));
            command.ExecutionFailed += (_, _) => throw expected;

            Assert.Same(expected, Assert.Throws<InvalidOperationException>(() => command.Execute(null)));
        }

        [Fact]
        public void CommandErrorEventArgs_NullException_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new CommandErrorEventArgs(null!));
        }

        [Fact]
        public void AsyncCommandErrorEventArgs_InheritsCommonErrorProperties()
        {
            var exception = new InvalidOperationException("Failure");
            var parameter = new object();
            var asyncArgs = new AsyncCommandErrorEventArgs(exception, parameter);
            CommandErrorEventArgs args = asyncArgs;

            Assert.Same(exception, args.Exception);
            Assert.Same(parameter, asyncArgs.Parameter);
            Assert.False(args.Handled);
            args.Handled = true;
            Assert.True(asyncArgs.Handled);
        }

        [Fact]
        public void CanExecute_UsesPredicateAndPassesParameter()
        {
            var parameter = new object();
            var command = new PrepareEmailCommand(canExecuteProvider: value => ReferenceEquals(value, parameter));

            Assert.True(command.CanExecute(parameter));
            Assert.False(command.CanExecute(null));
            Assert.True(new PrepareEmailCommand().CanExecute(null));
        }

        [Fact]
        public void RaiseCanExecuteChanged_NotifiesSubscribers()
        {
            var command = new PrepareEmailCommand();
            object? sender = null;
            EventArgs? eventArgs = null;
            command.CanExecuteChanged += (s, e) => { sender = s; eventArgs = e; };

            command.RaiseCanExecuteChanged();

            Assert.Same(command, sender);
            Assert.Same(EventArgs.Empty, eventArgs);
        }

        [Fact]
        public void Execute_WritesProvidedMessageThenOpensGeneratedPath()
        {
            var folder = new DirectoryInfo(Path.Combine(Path.GetTempPath(), "prepare-email-test", "nested"));
            var launcher = new FakeOpenFileCommand();
            var order = new List<string>();
            MimeMessage? capturedMessage = null;
            string? capturedPath = null;
            DirectoryInfo? ensuredFolder = null;
            var body = new TextPart("plain") { Text = "Message text" };
            var command = CreateCommand(
                launcher, folder,
                directory => { order.Add("ensure"); ensuredFolder = directory; },
                (message, path) => { order.Add("write"); capturedMessage = message; capturedPath = path; },
                from: () => [new MailboxAddress("Sender", "sender@example.com")],
                to: () => [new MailboxAddress("Recipient", "to@example.com")],
                cc: () => [new MailboxAddress("Copy", "cc@example.com")],
                bcc: () => [new MailboxAddress("Blind", "bcc@example.com")],
                replyTo: () => [new MailboxAddress("Reply", "reply@example.com")],
                subject: () => "Test subject", body: () => body);
            launcher.OnExecute = path => order.Add("open");
            object? eventSender = null;
            int executedCount = 0;
            command.Executed += (sender, _) => { eventSender = sender; executedCount++; order.Add("executed"); };

            command.Execute(null);

            Assert.Equal(new[] { "ensure", "write", "open", "executed" }, order);
            Assert.Same(folder, ensuredFolder);
            Assert.NotNull(capturedPath);
            Assert.Equal(folder.FullName, Path.GetDirectoryName(capturedPath));
            Assert.Equal(".eml", Path.GetExtension(capturedPath));
            Assert.True(Guid.TryParse(Path.GetFileNameWithoutExtension(capturedPath), out _));
            Assert.Equal(capturedPath, launcher.Path);
            Assert.NotNull(capturedMessage);
            Assert.Equal("sender@example.com", Assert.Single(capturedMessage.From.Mailboxes).Address);
            Assert.Equal("to@example.com", Assert.Single(capturedMessage.To.Mailboxes).Address);
            Assert.Equal("cc@example.com", Assert.Single(capturedMessage.Cc.Mailboxes).Address);
            Assert.Equal("bcc@example.com", Assert.Single(capturedMessage.Bcc.Mailboxes).Address);
            Assert.Equal("reply@example.com", Assert.Single(capturedMessage.ReplyTo.Mailboxes).Address);
            Assert.Equal("Test subject", capturedMessage.Subject);
            Assert.Same(body, capturedMessage.Body);
            Assert.Same(command, eventSender);
            Assert.Equal(1, executedCount);
        }

        [Fact]
        public void Execute_WithoutProviders_UsesDefaultMessageAndTempFolder()
        {
            var launcher = new FakeOpenFileCommand();
            MimeMessage? capturedMessage = null;
            DirectoryInfo? ensuredFolder = null;
            var command = CreateCommand(launcher, null, directory => ensuredFolder = directory,
                (message, _) => capturedMessage = message);

            command.Execute(null);

            Assert.Equal(new DirectoryInfo(Path.GetTempPath()).FullName, command.EmailSaveFolder.FullName);
            Assert.Same(command.EmailSaveFolder, ensuredFolder);
            Assert.NotNull(capturedMessage);
            Assert.Empty(capturedMessage.From);
            Assert.Empty(capturedMessage.To);
            Assert.Empty(capturedMessage.Cc);
            Assert.Empty(capturedMessage.Bcc);
            Assert.Empty(capturedMessage.ReplyTo);
            Assert.Equal("Email subject", capturedMessage.Subject);
            Assert.Equal("Email body", Assert.IsType<TextPart>(capturedMessage.Body).Text);
            Assert.NotNull(launcher.Path);
        }

        [Theory]
        [InlineData("ensure")]
        [InlineData("write")]
        [InlineData("open")]
        public void Execute_WhenStepFails_NotifiesSubscriberAndDoesNotRaiseExecuted(string failingStep)
        {
            var failure = new IOException(failingStep);
            var launcher = new FakeOpenFileCommand();
            var steps = new List<string>();
            void Step(string name)
            {
                steps.Add(name);
                if (name == failingStep)
                    throw failure;
            }
            launcher.OnExecute = _ => Step("open");
            var command = CreateCommand(launcher, null, _ => Step("ensure"), (_, _) => Step("write"));
            CommandErrorEventArgs? error = null;
            int executedCount = 0;
            command.ExecutionFailed += (_, e) => error = e;
            command.Executed += (_, _) => executedCount++;

            command.Execute(null);

            Assert.NotNull(error);
            Assert.Same(failure, error.Exception);
            Assert.Equal(0, executedCount);
            Assert.Equal(failingStep switch
            {
                "ensure" => new[] { "ensure" },
                "write" => new[] { "ensure", "write" },
                _ => new[] { "ensure", "write", "open" }
            }, steps);
        }

        private static PrepareEmailCommand CreateCommand(
            OpenFileCommand launcher, DirectoryInfo? folder, Action<DirectoryInfo> ensure,
            Action<MimeMessage, string> write,
            Func<IEnumerable<MailboxAddress>>? from = null, Func<IEnumerable<MailboxAddress>>? to = null,
            Func<IEnumerable<MailboxAddress>>? cc = null, Func<IEnumerable<MailboxAddress>>? bcc = null,
            Func<IEnumerable<MailboxAddress>>? replyTo = null, Func<string>? subject = null,
            Func<TextPart>? body = null)
            => new(from, to, cc, bcc, replyTo, subject, body, null, folder, launcher, ensure, write);

        private sealed class FakeOpenFileCommand : OpenFileCommand
        {
            public string? Path { get; private set; }
            public Action<string>? OnExecute { get; set; }

            public override void Execute(object? parameter)
            {
                Path = Assert.IsType<string>(parameter);
                OnExecute?.Invoke(Path);
                OnExecuted(Path);
            }
        }
    }
}
