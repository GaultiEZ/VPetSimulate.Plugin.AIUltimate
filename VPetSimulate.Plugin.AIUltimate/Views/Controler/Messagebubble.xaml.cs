using GLAIStudio.AINetSupportCSS;
using System.Windows;
using System.Windows.Controls;

namespace VPetSimulator.Plugin.AIUltimate.Views.Controler
{

    public partial class MessageBubble : UserControl
    {
        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register("Message", typeof(MessageModel), typeof(MessageBubble), new PropertyMetadata(null));

        public MessageModel Message
        {
            get { return (MessageModel)GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        public MessageBubble()
        {
            InitializeComponent();
        }
    }

    public class MessageModel
    {
        public string Role { get; set; }
        public string Content { get; set; }
        public bool IsToolCall { get; set; }
        public Message Original { get; set; }
    }
}