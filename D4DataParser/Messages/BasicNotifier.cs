using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Text;
using D4DataParser.Entities;

namespace D4DataParser.Messages
{
    public static class BasicNotifier
    {
        public static void Info(string message, bool showAsDialog)
        {
            WeakReferenceMessenger.Default.Send(new NotificationMessage(new NotificationMessageParams
            {
                Notification = new Notification
                {
                    Type = NotificationType.Info,
                    Message = message,
                    ShowAsDialog = showAsDialog
                }
            }));
        }

        public static void Warn(string message, bool showAsDialog)
        {
            WeakReferenceMessenger.Default.Send(new NotificationMessage(new NotificationMessageParams
            {
                Notification = new Notification
                {
                    Type = NotificationType.Warn,
                    Message = message,
                    ShowAsDialog = showAsDialog
                }
            }));
        }

        public static void Error(string message, bool showAsDialog)
        {
            WeakReferenceMessenger.Default.Send(new NotificationMessage(new NotificationMessageParams
            {
                Notification = new Notification
                {
                    Type = NotificationType.Error,
                    Message = message,
                    ShowAsDialog = showAsDialog
                }
            }));
        }
    }
}
