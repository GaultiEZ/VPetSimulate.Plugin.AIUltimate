using System.Reflection;
using System.Windows.Controls;
using VPet_Simulator.Core;

namespace VPetSimulator.Plugin.AIUltimate.Tools
{

    public static class MessageBarHelper
    {
        private static readonly FieldInfo LNameField = typeof(MessageBar).GetField(
            "LName",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        public static Label GetNameLabel(MessageBar messageBar)
        {
            if (messageBar == null)
            {
                return null;
            }

            if (!messageBar.Dispatcher.CheckAccess())
            {
                return messageBar.Dispatcher.Invoke(() => GetNameLabel(messageBar));
            }

            if (messageBar.FindName("LName") is Label label)
            {
                return label;
            }

            return LNameField?.GetValue(messageBar) as Label;
        }

        public static void SetNameText(MessageBar messageBar, string text)
        {
            if (messageBar == null)
            {
                return;
            }

            if (!messageBar.Dispatcher.CheckAccess())
            {
                messageBar.Dispatcher.Invoke(() => SetNameText(messageBar, text));
                return;
            }

            Label label = GetNameLabel(messageBar);
            if (label != null)
            {
                label.Content = text;
            }
        }
    }
}
