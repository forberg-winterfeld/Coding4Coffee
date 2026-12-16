using Coding4Coffee.WinForms.Commands;

namespace Coding4Coffee.WinForms.Tests.Commands
{
    public class ControlStateCommandsTests
    {
        [Fact]
        public void DisableControlsCommand_Execute_DisablesAllSuppliedControls()
        {
            using var firstControl = new Control();
            using var secondControl = new Control();
            var command = new DisableControlsCommand(firstControl, secondControl);

            command.Execute(null);

            Assert.False(firstControl.Enabled);
            Assert.False(secondControl.Enabled);
        }

        [Fact]
        public void DisableControlsCommand_Execute_EventHandlerOverload_DisablesSuppliedControls()
        {
            using var control = new Control();
            var command = new DisableControlsCommand(control);

            command.Execute(new object(), EventArgs.Empty);

            Assert.False(control.Enabled);
        }

        [Fact]
        public void DisableControlsCommand_Constructor_NullControls_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new DisableControlsCommand((Control[])null!));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void DisableControlsCommand_Constructor_NullEntry_IdentifiesArgumentAndIndex(int index)
        {
            using var control = new Control();
            var controls = new[] { control, control };
            controls[index] = null!;

            var exception = Assert.Throws<ArgumentException>(() => new DisableControlsCommand(controls));

            Assert.Equal("controls", exception.ParamName);
            Assert.Contains($"index {index}", exception.Message);
        }

        [Fact]
        public void DisableControlsCommand_Constructor_CopiesControlsArray()
        {
            using var originalControl = new Control();
            using var replacementControl = new Control();
            var controls = new[] { originalControl };
            var command = new DisableControlsCommand(controls);
            controls[0] = replacementControl;

            command.Execute(null);

            Assert.False(originalControl.Enabled);
            Assert.True(replacementControl.Enabled);
        }

        [Fact]
        public void EnableControlsCommand_Execute_EnablesAllSuppliedControls()
        {
            using var firstControl = new Control { Enabled = false };
            using var secondControl = new Control { Enabled = false };
            var command = new EnableControlsCommand(firstControl, secondControl);

            command.Execute(null);

            Assert.True(firstControl.Enabled);
            Assert.True(secondControl.Enabled);
        }

        [Fact]
        public void EnableControlsCommand_Execute_EventHandlerOverload_EnablesSuppliedControls()
        {
            using var control = new Control { Enabled = false };
            var command = new EnableControlsCommand(control);

            command.Execute(new object(), EventArgs.Empty);

            Assert.True(control.Enabled);
        }

        [Fact]
        public void EnableControlsCommand_Constructor_NullControls_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new EnableControlsCommand((Control[])null!));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void EnableControlsCommand_Constructor_NullEntry_IdentifiesArgumentAndIndex(int index)
        {
            using var control = new Control();
            var controls = new[] { control, control };
            controls[index] = null!;

            var exception = Assert.Throws<ArgumentException>(() => new EnableControlsCommand(controls));

            Assert.Equal("controls", exception.ParamName);
            Assert.Contains($"index {index}", exception.Message);
        }

        [Fact]
        public void EnableControlsCommand_Constructor_CopiesControlsArray()
        {
            using var originalControl = new Control { Enabled = false };
            using var replacementControl = new Control { Enabled = false };
            var controls = new[] { originalControl };
            var command = new EnableControlsCommand(controls);
            controls[0] = replacementControl;

            command.Execute(null);

            Assert.True(originalControl.Enabled);
            Assert.False(replacementControl.Enabled);
        }

        [Fact]
        public void EnableControlsCommand_Execute_WithDisabledParent_EnablesChildWhenParentIsEnabled()
        {
            using var parent = new Panel { Enabled = false };
            using var child = new Button { Enabled = false };
            parent.Controls.Add(child);
            var command = new EnableControlsCommand(child);

            command.Execute(null);

            Assert.False(child.Enabled);
            parent.Enabled = true;
            Assert.True(child.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_NullDispatcher_ThrowsArgumentNullException(bool enable)
        {
            using var control = new Control();
            var enableCommand = new EnableControlsCommand(control);
            var disableCommand = new DisableControlsCommand(control);

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            {
                if (enable)
                    await enableCommand.ExecuteAsync(null!);
                else
                    await disableCommand.ExecuteAsync(null!);
            });

            Assert.Equal("dispatcher", exception.ParamName);
        }

        [Fact]
        public async Task EnableControlsCommand_ExecuteAsync_WithoutDispatcher_ThrowsArgumentNullException()
        {
            using var control = new Control { Enabled = false };
            var command = new EnableControlsCommand(control);

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => command.ExecuteAsync());

            Assert.Equal("dispatcher", exception.ParamName);
            Assert.False(control.Enabled);
        }

        [Fact]
        public async Task EnableControlsCommand_ExecuteAsync_DefaultDispatcherWithoutHandle_ThrowsInvalidOperationException()
        {
            using var dispatcher = new Control();
            using var control = new Control { Enabled = false };
            var command = new EnableControlsCommand(control) { Dispatcher = dispatcher };

            await Assert.ThrowsAsync<InvalidOperationException>(() => command.ExecuteAsync());

            Assert.False(control.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_DispatcherWithoutHandle_ThrowsInvalidOperationException(bool enable)
        {
            using var dispatcher = new Control();
            using var control = new Control { Enabled = !enable };
            var enableCommand = new EnableControlsCommand(control);
            var disableCommand = new DisableControlsCommand(control);

            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                if (enable)
                    await enableCommand.ExecuteAsync(dispatcher);
                else
                    await disableCommand.ExecuteAsync(dispatcher);
            });
            Assert.Equal(!enable, control.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_DisposedDispatcher_ThrowsObjectDisposedException(bool enable)
        {
            var dispatcher = new Control();
            dispatcher.Dispose();
            using var control = new Control { Enabled = !enable };
            var enableCommand = new EnableControlsCommand(control) { Dispatcher = dispatcher };
            var disableCommand = new DisableControlsCommand(control) { Dispatcher = dispatcher };

            await Assert.ThrowsAsync<ObjectDisposedException>(() =>
                enable ? enableCommand.ExecuteAsync() : disableCommand.ExecuteAsync());

            Assert.Equal(!enable, control.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_DisposingDispatcher_ThrowsObjectDisposedException(bool enable)
        {
            using var dispatcher = new Control();
            using var control = new Control { Enabled = !enable };
            var enableCommand = new EnableControlsCommand(control) { Dispatcher = dispatcher };
            var disableCommand = new DisableControlsCommand(control) { Dispatcher = dispatcher };
            Task? operation = null;
            bool wasDisposing = false;
            dispatcher.HandleDestroyed += (_, _) =>
            {
                wasDisposing = dispatcher.Disposing;
                operation = enable ? enableCommand.ExecuteAsync() : disableCommand.ExecuteAsync();
            };
            _ = dispatcher.Handle;

            dispatcher.Dispose();

            Assert.True(wasDisposing);
            Assert.NotNull(operation);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => operation);
            Assert.Equal(!enable, control.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_AlreadyCancelled_DoesNotChangeControls(bool enable)
        {
            using var dispatcher = new Control();
            using var control = new Control { Enabled = !enable };
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            var enableCommand = new EnableControlsCommand(control) { Dispatcher = dispatcher };
            var disableCommand = new DisableControlsCommand(control) { Dispatcher = dispatcher };

            var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                enable ? enableCommand.ExecuteAsync(null, cancellation.Token) : disableCommand.ExecuteAsync(null, cancellation.Token));

            Assert.Equal(cancellation.Token, exception.CancellationToken);
            Assert.Equal(!enable, control.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_CancelledAfterDispatcherIsDisposed_CompletesWithoutChangingControls(bool enable)
        {
            var completion = new TaskCompletionSource<(Task Operation, bool Enabled)>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var cancellation = new CancellationTokenSource();
            var thread = new Thread(() =>
            {
                try
                {
                    using var form = new Form();
                    using var control = new Control { Enabled = !enable };
                    form.Shown += (_, _) =>
                    {
                        try
                        {
                            var enableCommand = new EnableControlsCommand(control) { Dispatcher = form };
                            var disableCommand = new DisableControlsCommand(control) { Dispatcher = form };
                            var operation = enable
                                ? enableCommand.ExecuteAsync(null, cancellation.Token)
                                : disableCommand.ExecuteAsync(null, cancellation.Token);

                            form.Dispose();
                            cancellation.Cancel();
                            completion.TrySetResult((operation, control.Enabled));
                        }
                        catch (Exception ex)
                        {
                            completion.TrySetException(ex);
                            form.Close();
                        }
                    };
                    Application.Run(form);
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => result.Operation.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Equal(cancellation.Token, exception.CancellationToken);
            Assert.Equal(!enable, result.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_CancelledWhileQueued_DoesNotChangeControls(bool enable)
        {
            var completion = new TaskCompletionSource<(Task Operation, bool Enabled)>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var cancellation = new CancellationTokenSource();
            var thread = new Thread(() =>
            {
                try
                {
                    using var form = new Form();
                    using var control = new Control { Enabled = !enable };
                    form.Shown += (_, _) =>
                    {
                        try
                        {
                            var enableCommand = new EnableControlsCommand(control) { Dispatcher = form };
                            var disableCommand = new DisableControlsCommand(control) { Dispatcher = form };
                            var operation = enable
                                ? enableCommand.ExecuteAsync(null, cancellation.Token)
                                : disableCommand.ExecuteAsync(null, cancellation.Token);

                            cancellation.Cancel();
                            form.BeginInvoke((Action)(() =>
                            {
                                completion.TrySetResult((operation, control.Enabled));
                                form.Close();
                            }));
                        }
                        catch (Exception ex)
                        {
                            completion.TrySetException(ex);
                            form.Close();
                        }
                    };
                    Application.Run(form);
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => result.Operation.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Equal(cancellation.Token, exception.CancellationToken);
            Assert.Equal(!enable, result.Enabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExecuteAsync_FromBackgroundThread_ChangesControlOnUiThread(bool enable)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    using var form = new Form();
                    using var control = new Button { Enabled = !enable };
                    form.Controls.Add(control);
                    form.Shown += async (_, _) =>
                    {
                        try
                        {
                            int uiThread = Environment.CurrentManagedThreadId;
                            int eventThread = 0;
                            control.EnabledChanged += (_, _) => eventThread = Environment.CurrentManagedThreadId;
                            var enableCommand = new EnableControlsCommand(control);
                            var disableCommand = new DisableControlsCommand(control);
                            using var cancellation = new CancellationTokenSource();

                            await Task.Run(async () =>
                            {
                                Assert.NotEqual(uiThread, Environment.CurrentManagedThreadId);
                                if (enable)
                                    await enableCommand.ExecuteAsync(form, cancellation.Token);
                                else
                                    await disableCommand.ExecuteAsync(form, cancellation.Token);
                            });

                            Assert.Equal(enable, control.Enabled);
                            Assert.Equal(uiThread, eventThread);

                            var expected = new InvalidOperationException("Control update failed.");
                            control.EnabledChanged += (_, _) => throw expected;
                            var actual = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                                enable ? disableCommand.ExecuteAsync(form) : enableCommand.ExecuteAsync(form));
                            Assert.Same(expected, actual);
                            completion.TrySetResult();
                        }
                        catch (Exception ex)
                        {
                            completion.TrySetException(ex);
                        }
                        finally
                        {
                            form.Close();
                        }
                    };
                    Application.Run(form);
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            await completion.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public async Task EnableControlsCommand_ExecuteAsync_SelectsDispatcherAndEnablesControlsOnUiThread(int dispatcherMode)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    using var form = new Form();
                    using var unusedDispatcher = new Control();
                    using var firstControl = new Button { Enabled = false };
                    using var secondControl = new Button { Enabled = false };
                    form.Controls.Add(firstControl);
                    form.Controls.Add(secondControl);
                    form.Shown += async (_, _) =>
                    {
                        try
                        {
                            int uiThread = Environment.CurrentManagedThreadId;
                            int firstEventThread = 0;
                            int secondEventThread = 0;
                            firstControl.EnabledChanged += (_, _) => firstEventThread = Environment.CurrentManagedThreadId;
                            secondControl.EnabledChanged += (_, _) => secondEventThread = Environment.CurrentManagedThreadId;
                            var command = new EnableControlsCommand(firstControl, secondControl)
                            {
                                Dispatcher = dispatcherMode == 2 ? unusedDispatcher : form
                            };

                            await Task.Run(async () =>
                            {
                                Assert.NotEqual(uiThread, Environment.CurrentManagedThreadId);
                                if (dispatcherMode == 0)
                                    await command.ExecuteAsync();
                                else if (dispatcherMode == 1)
                                    await command.ExecuteAsync(null);
                                else
                                    await command.ExecuteAsync(form);
                            });

                            Assert.True(firstControl.Enabled);
                            Assert.True(secondControl.Enabled);
                            Assert.Equal(uiThread, firstEventThread);
                            Assert.Equal(uiThread, secondEventThread);
                            completion.TrySetResult();
                        }
                        catch (Exception ex)
                        {
                            completion.TrySetException(ex);
                        }
                        finally
                        {
                            form.Close();
                        }
                    };
                    Application.Run(form);
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            await completion.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }
}
