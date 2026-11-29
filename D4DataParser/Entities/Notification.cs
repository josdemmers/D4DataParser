using System;
using System.Collections.Generic;
using System.Text;

namespace D4DataParser.Entities
{
    public enum NotificationType
    {
        Info,
        Warn,
        Error,
    }

    public class Notification
    {
        public DateTime DateTime { get; set; } = DateTime.Now;
        public string Message { get; set; } = string.Empty;
        public NotificationType Type { get; set; } = NotificationType.Info;
        public bool ShowAsDialog { get; set; }
    }
}
