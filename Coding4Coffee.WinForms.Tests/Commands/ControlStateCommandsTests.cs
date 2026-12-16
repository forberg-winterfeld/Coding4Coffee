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

                            await Task.Run(async () =>
                            {
                                Assert.NotEqual(uiThread, Environment.CurrentManagedThreadId);
                                if (enable)
                                    await enableCommand.ExecuteAsync(form);
                                else
                                    await disableCommand.ExecuteAsync(form);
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
    }
}
