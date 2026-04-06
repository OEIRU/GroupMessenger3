using GroupMessenger02.MVVM.Models;
using Microsoft.Maui.Controls;

namespace GroupMessenger02.MVVM.View
{
    public class MessageTemplateSelector : DataTemplateSelector
    {
        public DataTemplate OwnMessageTemplate { get; set; }
        public DataTemplate OtherMessageTemplate { get; set; }

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            if (item is Message message && message.IsOwnMessage)
                return OwnMessageTemplate;

            return OtherMessageTemplate;
        }
    }
}
