using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Doulong.WizardV3;

namespace Doulong.NextEconomy;

public static class WardrobeOpenPerformance
{
	private sealed class WindowState
	{
		public bool Queued;

		public bool Attached;
	}

	private const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly ConditionalWeakTable<Window, WindowState> Pending = new ConditionalWeakTable<Window, WindowState>();

	private static readonly Lazy<Task<(bool Moon, bool Postman)>> Prepared = new Lazy<Task<(bool, bool)>>(() => Task.Run(delegate
	{
		bool num = StageBridge.MoonReady();
		_ = SailorPreview.Value;
		if (num)
		{
			_ = MoonPreview.Value;
		}
		bool flag = StageBridge.PostmanReady();
		if (flag)
		{
			_ = PostmanPreview.Value;
		}
		return (verified: num, postman: flag);
	}), LazyThreadSafetyMode.ExecutionAndPublication);

	private static readonly Lazy<BitmapSource?> SailorPreview = new Lazy<BitmapSource>(() => GetThumb("Preview", parameter: true));

	private static readonly Lazy<BitmapSource?> MoonPreview = new Lazy<BitmapSource>(() => GetThumb("MoonPreview", parameter: false));

	private static readonly Lazy<BitmapSource?> PostmanPreview = new Lazy<BitmapSource>(() => GetThumb("PostmanPreview", parameter: false));

	private static BitmapSource? GetThumb(string method, bool parameter)
	{
		try
		{
			BitmapSource bitmapSource = Assembly.Load("Doulong03Visual").GetType("Doulong03.Visual")?.GetMethod(method)?.Invoke(null, parameter ? new object[1] : null) as BitmapSource;
			if (bitmapSource != null && !((Freezable)bitmapSource).IsFrozen && ((Freezable)bitmapSource).CanFreeze)
			{
				((Freezable)bitmapSource).Freeze();
			}
			return (bitmapSource != null && ((Freezable)bitmapSource).IsFrozen) ? bitmapSource : null;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is TargetInvocationException || ex is InvalidOperationException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public static Array FilterReady(Array all)
	{
		Task<(bool, bool)> value = Prepared.Value;
		return StageBridge.FilterVerified(all, value.IsCompletedSuccessfully && value.Result.Item1, value.IsCompletedSuccessfully && value.Result.Item2);
	}

	public static BitmapSource? CachedThumbnail(string key, BitmapSource? fallback)
	{
		BitmapSource? bitmapSource = Runtime.Thumbnail(key, fallback);
		if (bitmapSource != null)
		{
			return bitmapSource;
		}
		Task<(bool, bool)> value = Prepared.Value;
		if (!value.IsCompleted)
		{
			return fallback;
		}
		if (key == "moon-laurel-v1")
		{
			if (!value.IsCompletedSuccessfully || !value.Result.Item1)
			{
				return null;
			}
			return MoonPreview.Value;
		}
		if (key == "postman-v1")
		{
			if (!value.IsCompletedSuccessfully || !value.Result.Item2)
			{
				return null;
			}
			return PostmanPreview.Value;
		}
		return SailorPreview.Value ?? fallback;
	}

	public static void Queue(Window window, FrameworkElement? shelf, Action refresh)
    {
        WindowState state = Pending.GetValue(window, _ => new WindowState());
        if (shelf is { MinHeight: < 148.0 }) shelf.MinHeight = 148.0;
        var prepare = Prepared.Value;
        if (!state.Attached && !prepare.IsCompleted)
        {
            state.Attached = true;
            _ = prepare.ContinueWith(_ =>
            {
                if (!window.Dispatcher.HasShutdownStarted)
                    window.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
                        (Action)(() => { if (window.IsVisible) Queue(window, shelf, refresh); }));
            }, TaskScheduler.Default);
        }
        if (state.Queued) return;
        state.Queued = true;
        window.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, (Action)(() =>
        {
            state.Queued = false;
            if (window.IsVisible) refresh();
        }));
    }
}