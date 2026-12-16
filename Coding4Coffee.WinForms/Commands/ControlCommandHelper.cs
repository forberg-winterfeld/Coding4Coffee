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
    }
}
