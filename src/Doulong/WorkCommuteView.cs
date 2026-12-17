using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Doulong;

internal sealed class WorkCommuteView : UserControl, IDisposable
{
	private static readonly string[] StageNames = new string[8] { "列车进站", "车门打开", "豆龙上车", "车门关闭", "到站", "豆龙下车", "走到工位", "坐到工位" };

	private static readonly Lazy<BitmapSource[]?> Artwork = new Lazy<BitmapSource[]>(LoadOwnArt);

	private readonly Image _image;

	private readonly Image _ambience;

	private readonly BitmapSource[]? _frames;

	private readonly DispatcherTimer _timer;

	private readonly Stopwatch _elapsed = new Stopwatch();

	private readonly WorkCommuteLifetime _lifetime;

	private int _last = -1;

	internal WorkCommuteView(Action reachedDesk)
	{
		_lifetime = new WorkCommuteLifetime(reachedDesk);
		_frames = Artwork.Value;
		_image = new Image
		{
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false
		};
		_ambience = new Image
		{
			Stretch = Stretch.UniformToFill,
			Opacity = 0.52,
			IsHitTestVisible = false,
			Effect = new BlurEffect
			{
				Radius = 22.0
			}
		};
		Grid grid = new Grid
		{
			ClipToBounds = true,
			Background = new SolidColorBrush(Color.FromRgb(73, 46, 99))
		};
		grid.Children.Add(_ambience);
		grid.Children.Add(_image);
		base.Content = grid;
		base.Focusable = false;
		base.IsHitTestVisible = false;
		RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);
		_timer = new DispatcherTimer(DispatcherPriority.Background, base.Dispatcher)
		{
			Interval = TimeSpan.FromMilliseconds(24L)
		};
		_timer.Tick += Tick;
		base.Loaded += Start;
		base.Unloaded += Removed;
		if (_frames != null)
		{
			Paint(WorkCommuteStage.Approach);
		}
	}

	private void Start(object sender, RoutedEventArgs e)
	{
		if (!_lifetime.Ended && !_elapsed.IsRunning)
		{
			if (_frames == null)
			{
				base.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Complete));
				return;
			}
			_elapsed.Restart();
			_timer.Start();
		}
	}

	private void Tick(object? sender, EventArgs e)
	{
		if (!_lifetime.Ended)
		{
			long elapsedMilliseconds = _elapsed.ElapsedMilliseconds;
			Paint(WorkCommuteTimeline.At(elapsedMilliseconds));
			if (WorkCommuteTimeline.Complete(elapsedMilliseconds))
			{
				Complete();
			}
		}
	}

	private void Paint(WorkCommuteStage stage)
	{
		if (_last != (int)stage && _frames != null)
		{
			_last = (int)stage;
			_image.Source = _frames[(int)stage];
			_ambience.Source = _frames[(int)stage];
			AutomationProperties.SetName(this, StageNames[(int)stage]);
		}
	}

	private void Complete()
	{
		Action action = _lifetime.Take();
		if (action != null)
		{
			Detach();
			action();
		}
	}

	private void Removed(object sender, RoutedEventArgs e)
	{
		Stop();
	}

	internal void Stop()
	{
		if (_lifetime.Take() != null)
		{
			Detach();
		}
	}

	private void Detach()
	{
		_elapsed.Stop();
		_timer.Stop();
		_timer.Tick -= Tick;
		base.Loaded -= Start;
		base.Unloaded -= Removed;
	}

	public void Dispose()
	{
		Stop();
	}

	private static BitmapSource[]? LoadOwnArt()
	{
		try
		{
			string path = Path.Combine(AppContext.BaseDirectory, "Art", "ui", "Doulong-Work-Commute.png");
			if (!File.Exists(path))
			{
				return null;
			}
			using FileStream bitmapStream = File.OpenRead(path);
			return ReadCels(BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad));
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException || ex is NotSupportedException || ex is FileFormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private static BitmapSource[]? ReadCels(BitmapSource atlas)
	{
		if (atlas.PixelWidth % 4 != 0 || atlas.PixelHeight % 2 != 0 || atlas.PixelWidth > 4096 || atlas.PixelHeight > 4096)
		{
			return null;
		}
		int num = atlas.PixelWidth / 4;
		int num2 = atlas.PixelHeight / 2;
		if (num < 24 || num2 < 24)
		{
			return null;
		}
		BitmapSource[] array = new BitmapSource[8];
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i < array.Length; i++)
		{
			CroppedBitmap croppedBitmap = new CroppedBitmap(atlas, new Int32Rect(i % 4 * num, i / 4 * num2, num, num2));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(croppedBitmap, PixelFormats.Bgra32, null, 0.0);
			byte[] array2;
			int num4;
			checked
			{
				int num3 = num * 4;
				array2 = new byte[num3 * num2];
				formatConvertedBitmap.CopyPixels(array2, num3, 0);
				num4 = 0;
			}
			for (int j = 0; j < array2.Length; j += 4)
			{
				if (array2[j + 3] >= 32)
				{
					num4++;
				}
				else
				{
					array2[j] = (array2[j + 1] = (array2[j + 2] = (array2[j + 3] = 0)));
				}
			}
			if (num4 < Math.Max(12, num * num2 / 200) || !hashSet.Add(Convert.ToHexString(SHA256.HashData(array2))))
			{
				return null;
			}
			croppedBitmap.Freeze();
			array[i] = croppedBitmap;
		}
		return array;
	}

	internal static bool HasCommuteArt()
	{
		BitmapSource[] value = Artwork.Value;
		if (value != null)
		{
			return value.Length == 8;
		}
		return false;
	}
}
