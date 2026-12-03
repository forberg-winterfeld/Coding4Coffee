using Coding4Coffee.WinForms.Commands;
using System.Windows.Forms;
using Xunit;

namespace Coding4Coffee.WinForms.Tests.Commands
{
    public class PasteFromClipboardCommandTests
    {
        [Fact]
        public void CanExecute_ReturnsFalseWhenClipboardIsEmpty()
        {
            var command = new PasteFromClipboardCommand(() => null, canExecute: null);

            Assert.False(command.CanExecute(null));
        }

        [Fact]
        public void CanExecute_ReturnsTrueWhenClipboardContainsData()
        {
            var clipboardData = new DataObject();
            clipboardData.SetText("Clipboard text");
            var command = new PasteFromClipboardCommand(() => clipboardData, canExecute: null);

            Assert.True(command.CanExecute(null));
        }

        [Fact]
        public void CanExecute_RespectsPredicate()
        {
            var clipboardData = new DataObject();
            clipboardData.SetText("Clipboard text");
            var command = new PasteFromClipboardCommand(() => clipboardData, _ => false);

            Assert.False(command.CanExecute(null));
        }

        [Fact]
        public void Execute_RaisesPastedEventAndStoresClipboardData()
        {
            var clipboardData = new DataObject();
            clipboardData.SetText("Clipboard text");
            var command = new PasteFromClipboardCommand(() => clipboardData, canExecute: null);
            IDataObject? receivedData = null;
            command.Pasted += (_, data) => receivedData = data;

            command.Execute(null);

            Assert.Same(clipboardData, command.LastPastedData);
            Assert.Same(clipboardData, receivedData);
        }

        [Fact]
        public void Execute_WhenClipboardIsEmpty_DoesNothing()
        {
            var command = new PasteFromClipboardCommand(() => null, canExecute: null);
            bool eventRaised = false;
            command.Pasted += (_, _) => eventRaised = true;

            command.Execute(null);

            Assert.False(eventRaised);
            Assert.Null(command.LastPastedData);
        }

        [Fact]
        public void RaiseCanExecuteChanged_FiresEvent()
        {
            var command = new PasteFromClipboardCommand(() => null, canExecute: null);
            bool eventFired = false;
            command.CanExecuteChanged += (_, _) => eventFired = true;

            command.RaiseCanExecuteChanged();

            Assert.True(eventFired);
        }
    }
}
