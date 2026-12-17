using System;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed record ReplyInboxEntry(string Text, BitmapSource? Image, DateTimeOffset When);
