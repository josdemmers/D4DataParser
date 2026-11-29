using CommunityToolkit.Mvvm.Messaging.Messages;
using System;
using System.Collections.Generic;
using System.Text;
using D4DataParser.Entities;

namespace D4DataParser.Messages
{
    public class NotificationMessage(NotificationMessageParams notificationMessageParams) : ValueChangedMessage<NotificationMessageParams>(notificationMessageParams)
    {
    }

    public class NotificationMessageParams
    {
        public Notification Notification { get; set; } = new();
    }
}
