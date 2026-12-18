using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using Doulong.NextEconomy;
using Doulong.WizardV3;
using Doulong03;
using DoulongStudio;

namespace Doulong;

internal sealed partial class PetWindow : Window
{
	private sealed record FinishedDailyActivity(Guid Id, string Marker);

	internal sealed record DesktopToyPlacement(bool Placed, string? Monitor, double Ratio);

	private sealed class DesktopToy(DesktopToyKind kind, DesktopToyPlacement placement)
	{
		internal readonly DesktopToyKind Kind = kind;

		internal DesktopToyPlacement Placement = placement;

		internal Window? Window;

		internal DesktopToyArt? Art;

		internal System.Drawing.Rectangle Bounds;

		internal bool Captured;

		internal bool Dragged;

		internal System.Drawing.Point Press;

		internal int Offset;

		internal DesktopToyPlacement? BeforeDrag;

		internal double Angle;

		internal double Velocity;

		internal double SeesawPressX = 110.0;

		internal double FeedbackX;

		internal long FeedbackUntil;

		internal bool FeedbackBusy;

		internal string? FeedbackLine;
	}

	private enum DesktopToyReadiness
	{
		Ready,
		Waiting,
		Away,
		Sleeping,
		Quiet,
		OtherToy
	}

	private sealed class DesktopToyArt(DesktopToy toy) : FrameworkElement
	{
		private static readonly System.Windows.Media.Brush Outline = new SolidColorBrush(System.Windows.Media.Color.FromRgb(118, 78, 141));

		private static readonly System.Windows.Media.Brush White = new SolidColorBrush(System.Windows.Media.Color.FromArgb(195, byte.MaxValue, byte.MaxValue, byte.MaxValue));

		private static readonly System.Windows.Media.Brush Shadow = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, 93, 60, 120));

		private static readonly System.Windows.Media.Pen Ink = new System.Windows.Media.Pen(Outline, 1.4);

		private static readonly System.Windows.Media.Brush Apricot = Shine("#FFF1C9", "#F3A981");

		private static readonly System.Windows.Media.Brush Lilac = Shine("#F0E6FF", "#B293DC");

		private static readonly System.Windows.Media.Brush Pink = Shine("#FFEDF3", "#EA94BE");

		private static readonly System.Windows.Media.Brush Mint = Shine("#E5FCF5", "#86CDBA");

		private static readonly System.Windows.Media.Brush HitInk = new SolidColorBrush(System.Windows.Media.Color.FromArgb(2, 132, 94, 165));

		private static readonly System.Windows.Media.Pen HitRopeInk = new System.Windows.Media.Pen(HitInk, 11.0)
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round
		};

		protected override void OnRender(DrawingContext d)
		{
			d.DrawRectangle(System.Windows.Media.Brushes.Transparent, null, new System.Windows.Rect(0.0, 0.0, 156.0, 112.0));
			d.DrawEllipse(Shadow, null, new System.Windows.Point(78.0, 108.0), 65.0, 4.0);
			switch (toy.Kind)
			{
			case DesktopToyKind.Slide:
			{
				BitmapSource value3 = DoulongFurnitureArt.Slide.Value;
				if (value3 != null)
				{
					d.DrawImage(value3, SlideArtBounds);
				}
				else
				{
					Rod(d, 23.0, 105.0, 44.0, 27.0, Lilac);
					Rod(d, 34.0, 105.0, 55.0, 27.0, Lilac);
					for (int i = 0; i < 5; i++)
					{
						double num = 43 + i * 12;
						Rod(d, 40 - i * 3, num, 51 - i * 3, num, Apricot, 3.0);
					}
					Rod(d, 58.0, 103.0, 58.0, 39.0, Mint);
					Plate(d, "M43,34 Q47,27 55,29 C86,29 82,93 132,98 L137,103 Q138,109 130,110 C76,108 78,43 47,41 Z", Pink);
					Rod(d, 41.0, 34.0, 41.0, 26.0, Lilac, 3.0);
					Rod(d, 55.0, 33.0, 55.0, 25.0, Lilac, 3.0);
					Spark(d, 67.0, 28.0);
					Spark(d, 125.0, 89.0);
				}
				DrawClickFeedback(d);
				break;
			}
			case DesktopToyKind.Swing:
			{
				BitmapSource value4 = DoulongFurnitureArt.SwingFrame.Value;
				if (value4 != null)
				{
					d.DrawImage(value4, SwingFrameBounds);
				}
				else
				{
					Rod(d, 21.0, 106.0, 37.0, 20.0, Mint, 9.0);
					Rod(d, 135.0, 106.0, 119.0, 20.0, Mint, 9.0);
					Rod(d, 27.0, 104.0, 42.0, 20.0, Lilac, 5.0);
					Rod(d, 129.0, 104.0, 114.0, 20.0, Lilac, 5.0);
					d.DrawRoundedRectangle(Pink, Ink, new System.Windows.Rect(30.0, 12.0, 96.0, 14.0), 7.0, 7.0);
					Spark(d, 36.0, 18.0);
					Spark(d, 120.0, 18.0);
				}
				System.Windows.Rect rectangle = SwingSeatBounds(toy.Angle);
				d.DrawRectangle(HitInk, null, SwingSeatHitBounds(toy.Angle));
				Rope(d, SwingRope(toy, left: true));
				Rope(d, SwingRope(toy, left: false));
				d.PushTransform(new RotateTransform(4.0, rectangle.X + rectangle.Width / 2.0, rectangle.Y + rectangle.Height / 2.0));
				BitmapSource value5 = DoulongFurnitureArt.SwingSeat.Value;
				if (value5 != null)
				{
					d.DrawImage(value5, rectangle);
				}
				else
				{
					d.DrawRoundedRectangle(Apricot, Ink, rectangle, 4.0, 4.0);
					d.DrawEllipse(White, null, new System.Windows.Point(rectangle.X + 10.0, rectangle.Y + 2.0), 4.0, 1.1);
				}
				d.Pop();
				DrawClickFeedback(d);
				break;
			}
			case DesktopToyKind.Seesaw:
			{
				BitmapSource value = DoulongFurnitureArt.SeesawBase.Value;
				if (value != null)
				{
					d.DrawImage(value, SeesawBaseBounds);
				}
				else
				{
					Plate(d, "M55,108 Q53,108 55,103 L73,76 Q77,70 83,77 L102,103 Q105,108 100,108 Z", Lilac);
				}
				d.PushTransform(new RotateTransform(toy.Angle * 180.0 / Math.PI, 78.0, 84.0));
				BitmapSource value2 = DoulongFurnitureArt.SeesawBeam.Value;
				if (value2 != null)
				{
					d.DrawImage(value2, SeesawBeamBounds);
				}
				else
				{
					d.DrawRoundedRectangle(Pink, Ink, new System.Windows.Rect(25.0, 80.0, 106.0, 9.0), 4.5, 4.5);
					d.DrawRoundedRectangle(Apricot, Ink, new System.Windows.Rect(30.0, 76.0, 27.0, 8.0), 4.0, 4.0);
					d.DrawRoundedRectangle(Mint, Ink, new System.Windows.Rect(99.0, 76.0, 27.0, 8.0), 4.0, 4.0);
					Rod(d, 57.0, 81.0, 57.0, 70.0, Lilac, 2.8);
					Rod(d, 99.0, 81.0, 99.0, 70.0, Lilac, 2.8);
					Spark(d, 40.0, 79.0, 2.4);
					Spark(d, 115.0, 79.0, 2.4);
				}
				d.Pop();
				if (value2 == null)
				{
					d.DrawEllipse(Apricot, Ink, new System.Windows.Point(78.0, 84.0), 4.4, 4.4);
				}
				DrawClickFeedback(d);
				break;
			}
			}
		}

		private void DrawClickFeedback(DrawingContext d)
		{
			if (toy.FeedbackUntil > Environment.TickCount64)
			{
				if (toy.FeedbackBusy)
				{
					BusyBadge(d, toy.FeedbackLine ?? "排队中");
				}
				else
				{
					Spark(d, Math.Clamp(toy.FeedbackX, 20.0, 136.0), 63.0, 5.6);
				}
			}
		}

		private void BusyBadge(DrawingContext d, string line)
		{
			d.DrawRoundedRectangle(Pink, Ink, new System.Windows.Rect(37.0, 34.0, 82.0, 21.0), 10.0, 10.0);
			FormattedText formattedText = new FormattedText(line, CultureInfo.GetCultureInfo("zh-CN"), System.Windows.FlowDirection.LeftToRight, new Typeface("Microsoft YaHei UI"), 11.0, Outline, VisualTreeHelper.GetDpi(this).PixelsPerDip);
			d.DrawText(formattedText, new System.Windows.Point(78.0 - formattedText.Width / 2.0, 44.5 - formattedText.Height / 2.0));
		}

		private static void Rope(DrawingContext d, (System.Windows.Point A, System.Windows.Point B) rope)
		{
			d.DrawLine(HitRopeInk, rope.A, rope.B);
			Rod(d, rope.A.X, rope.A.Y, rope.B.X, rope.B.Y, Lilac, 2.4);
		}

		private static System.Windows.Media.Brush Shine(string a, string b)
		{
			return new System.Windows.Media.LinearGradientBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(a), (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(b), 90.0);
		}

		private static void Plate(DrawingContext d, string path, System.Windows.Media.Brush fill)
		{
			d.DrawGeometry(fill, Ink, Geometry.Parse(path));
		}

		private static void Rod(DrawingContext d, double x, double y, double xx, double yy, System.Windows.Media.Brush fill, double width = 6.0)
		{
			System.Windows.Media.Pen pen = new System.Windows.Media.Pen(Outline, width + 2.0)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			};
			System.Windows.Point point = new System.Windows.Point(x, y);
			System.Windows.Point point2 = new System.Windows.Point(xx, yy);
			d.DrawLine(pen, point, point2);
			d.DrawLine(new System.Windows.Media.Pen(fill, width)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			}, point, point2);
		}

		private static void Spark(DrawingContext d, double x, double y, double r = 4.0)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new System.Windows.Point(x, y - r), isFilled: true, isClosed: true);
				streamGeometryContext.PolyLineTo(new System.Windows.Point[7]
				{
					new System.Windows.Point(x + r * 0.25, y - r * 0.25),
					new System.Windows.Point(x + r, y),
					new System.Windows.Point(x + r * 0.25, y + r * 0.25),
					new System.Windows.Point(x, y + r),
					new System.Windows.Point(x - r * 0.25, y + r * 0.25),
					new System.Windows.Point(x - r, y),
					new System.Windows.Point(x - r * 0.25, y - r * 0.25)
				}, isStroked: true, isSmoothJoin: false);
			}
			d.DrawGeometry(White, null, streamGeometry);
		}
	}

	private sealed record ProvisionChoice(string? Key, string Label, int Count = 0);

	private sealed class TravelProvisionSlot
	{
		internal string? Key;

		internal string? DrawnKey;

		internal ProvisionChoice[] Options = Array.Empty<ProvisionChoice>();

		internal System.Windows.Controls.Button Well;

		internal WrapPanel Shelf;

		internal bool IsFish;
	}

	private sealed record GamePreference(bool Auto, string? Game);

	private enum PlayScene
	{
		Farm,
		Pond,
		Travel
	}

	private sealed class SwingFrontLayer : FrameworkElement
	{
		private static readonly Geometry NearLeg = Geometry.Parse("M382,67 L438,70 L434,136 L423,193 L411,258 L409,317 L418,349 L326,350 L331,309 L346,248 L364,190 L378,127 Z");

		private static readonly System.Windows.Media.Pen NearRopeOutline = new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromRgb(118, 78, 141)), 4.4)
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round
		};

		private static readonly System.Windows.Media.Pen NearRopeLight = new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromRgb(226, 198, 242)), 2.4)
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round
		};

		private System.Drawing.Rectangle _toy;

		private int _petX;

		private int _petY;

		private (System.Windows.Point A, System.Windows.Point B) _rope;

		private bool _paint;

		private ImageBrush? _bodyMask;

		internal void Update(System.Drawing.Rectangle toy, int x, int y, (System.Windows.Point A, System.Windows.Point B) rope, ImageSource body)
		{
			if (_paint && base.Visibility == Visibility.Visible && _toy == toy && _petX == x && _petY == y)
			{
				(System.Windows.Point, System.Windows.Point) rope2 = _rope;
				(System.Windows.Point, System.Windows.Point) tuple = rope;
				if (rope2.Item1 == tuple.Item1 && rope2.Item2 == tuple.Item2 && _bodyMask?.ImageSource == body)
				{
					return;
				}
			}
			if (_bodyMask?.ImageSource != body)
			{
				_bodyMask = new ImageBrush(body)
				{
					Stretch = Stretch.Fill,
					TileMode = TileMode.None
				};
				_bodyMask.Freeze();
			}
			_toy = toy;
			_petX = x;
			_petY = y;
			_rope = rope;
			_paint = true;
			base.Visibility = Visibility.Visible;
			InvalidateVisual();
		}

		protected override void OnRender(DrawingContext dc)
		{
			if (_paint && _toy.Width > 0 && _toy.Height > 0)
			{
				DpiScale dpi = VisualTreeHelper.GetDpi(this);
				System.Windows.Media.Matrix matrix = new System.Windows.Media.Matrix((double)_toy.Width / (156.0 * dpi.DpiScaleX), 0.0, 0.0, (double)_toy.Height / (112.0 * dpi.DpiScaleY), (double)(_toy.Left - _petX) / dpi.DpiScaleX, (double)(_toy.Top - _petY) / dpi.DpiScaleY);
				dc.PushClip(new RectangleGeometry(new System.Windows.Rect(base.RenderSize)));
				ImageBrush imageBrush = _bodyMask?.Clone();
				if (imageBrush != null)
				{
					imageBrush.ViewportUnits = BrushMappingMode.Absolute;
					imageBrush.Viewport = new System.Windows.Rect(base.RenderSize);
				}
				dc.PushOpacityMask(imageBrush);
				dc.PushTransform(new MatrixTransform(matrix));
				PaintFront(dc, _rope);
				dc.Pop();
				dc.Pop();
				dc.Pop();
			}
		}

		internal static void PaintFront(DrawingContext dc, (System.Windows.Point A, System.Windows.Point B) rope)
		{
			System.Windows.Point point = rope.A + (rope.B - rope.A) * 0.74;
			dc.DrawLine(NearRopeOutline, point, rope.B);
			dc.DrawLine(NearRopeLight, point, rope.B);
			BitmapSource value = DoulongFurnitureArt.SwingFrame.Value;
			if (value != null)
			{
				dc.PushTransform(new MatrixTransform(SwingFrameBounds.Width / 512.0, 0.0, 0.0, SwingFrameBounds.Height / 350.0, SwingFrameBounds.X, SwingFrameBounds.Y));
				dc.PushClip(NearLeg);
				dc.DrawImage(value, new System.Windows.Rect(0.0, 0.0, 512.0, 350.0));
				dc.Pop();
				dc.Pop();
			}
		}
	}

	private enum ManualScreenResult
	{
		Rejected,
		Accepted,
		Unknown
	}

	private enum BowlVisitPhase
	{
		None,
		Travel,
		Chew
	}

	private sealed record KitchenOption(string Name, string Art, string Emoji, int Price, int Fullness, int Mood, bool IsLiquid = false);

	private readonly record struct FarmVisitStep(string Operation, int Plot, string Crop);

	private sealed record BowlPin(string Screen, double Ratio);

	private readonly record struct ScreenTarget(uint Owner, nint Monitor, System.Drawing.Rectangle Bounds);

	private struct LensPoint
	{
		internal int X;

		internal int Y;
	}

	internal sealed record ManualRegion(string Device, System.Drawing.Rectangle Display, System.Drawing.Rectangle Box);

	private struct ManualNativePoint
	{
		internal int X;

		internal int Y;
	}

	private sealed record MemoEntry(Guid Id, string Title, string Body, DateTimeOffset Updated);

	private enum NestPhase
	{
		Awake,
		Walking,
		Settling,
		Asleep,
		Waking
	}

	private sealed record NestHome(string Monitor, double Ratio);

	private enum Game
	{
		None,
		Pat,
		Ball,
		Caught
	}

	private readonly record struct PoseCue(int Until, int Frame);

	private enum GameOuting
	{
		None,
		Farm,
		Pond
	}

	private sealed class ReplyDragState
	{
		public bool Manual;

		public bool Moving;
	}

	private readonly record struct YarnWetPair(System.Windows.Point Far, System.Windows.Point Near);

	private readonly record struct Frame(BitmapSource Bitmap, int DurationMs, int AlphaBottom);

	private struct Rect
	{
		internal int Left;

		internal int Top;

		internal int Right;

		internal int Bottom;
	}

	private sealed record WorkDeskControls(Grid Root, Border Left, Border Right, System.Windows.Controls.Button PatTarget, System.Windows.Controls.Image Face, TextBlock Touch, System.Windows.Controls.Image LeftPaw, System.Windows.Controls.Image RightPaw, FrameworkElement[] MouseParts, Border Keyboard);

	private sealed class WorkTaskbarCommute : Canvas
	{
		private static readonly Lazy<BitmapSource[]?> Train = new Lazy<BitmapSource[]>(LoadTrain);

		private readonly DispatcherTimer _timer;

		private readonly System.Windows.Controls.Image _train = new System.Windows.Controls.Image
		{
			Width = 540.0,
			Height = 184.0,
			Stretch = Stretch.UniformToFill,
			IsHitTestVisible = false
		};

		private readonly System.Windows.Controls.Image _actor = new System.Windows.Controls.Image
		{
			Width = 137.0,
			Height = 137.0,
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false
		};

		private readonly Frame[] _idle;

		private readonly Frame[] _walk;

		private readonly WorkCommuteLifetime _lifetime;

		private long _start;

		private const double Rail = 454.0;

		internal WorkTaskbarCommute(Frame[] idle, Frame[] walk, Action arrive)
		{
			_idle = idle;
			_walk = walk;
			_lifetime = new WorkCommuteLifetime(arrive);
			base.ClipToBounds = true;
			base.IsHitTestVisible = false;
			base.Children.Add(_train);
			base.Children.Add(_actor);
			RenderOptions.SetBitmapScalingMode(_train, BitmapScalingMode.HighQuality);
			RenderOptions.SetBitmapScalingMode(_actor, BitmapScalingMode.HighQuality);
			_timer = new DispatcherTimer(DispatcherPriority.Render)
			{
				Interval = TimeSpan.FromMilliseconds(24L)
			};
			_timer.Tick += delegate
			{
				RenderAt(Environment.TickCount64 - _start);
			};
			base.Loaded += delegate
			{
				if (!_lifetime.Ended && !_timer.IsEnabled)
				{
					_start = Environment.TickCount64;
					RenderAt(0L);
					if (!_lifetime.Ended)
					{
						_timer.Start();
					}
				}
			};
			base.Unloaded += delegate
			{
				Stop();
			};
			Desk.Capture(this, arrive);
		}

		internal void Stop()
		{
			_lifetime.Take();
			_timer.Stop();
		}

		private void RenderAt(long ms)
		{
			BitmapSource[] value = Train.Value;
			if (value == null || WorkCommuteTimeline.Complete(ms))
			{
				_timer.Stop();
				_lifetime.Take()?.Invoke();
				return;
			}
			(double, double, bool, bool, bool) tuple = AtTime(ms);
			_train.Source = value[tuple.Item3 ? 1u : 0u];
			Canvas.SetLeft(_train, tuple.Item1);
			Canvas.SetTop(_train, 454.0 - _train.Height);
			_train.Visibility = ((tuple.Item1 >= 820.0 || tuple.Item1 + _train.Width <= 0.0) ? Visibility.Collapsed : Visibility.Visible);
			Frame[] array = (tuple.Item5 ? _walk : _idle);
			Frame frame = array[(int)(Math.Max(0L, ms) / 100) % array.Length];
			_actor.Source = frame.Bitmap;
			Canvas.SetTop(_actor, 454.0 - _actor.Height);
			Canvas.SetLeft(_actor, tuple.Item2);
			_actor.Visibility = ((!tuple.Item4) ? Visibility.Hidden : Visibility.Visible);
		}

		internal static (double Train, double Actor, bool Open, bool Visible, bool Walk) AtTime(long ms)
		{
			if (ms < 2540)
			{
				if (ms < 1360)
				{
					if (ms < 780)
					{
						return (Train: Along(820.0, 220.0, ms, 0, 780), Actor: 390.0, Open: false, Visible: true, Walk: false);
					}
					return (Train: 220.0, Actor: 390.0, Open: true, Visible: true, Walk: false);
				}
				if (ms < 2040)
				{
					return (Train: 220.0, Actor: Along(390.0, 307.0, ms, 1360, 2040), Open: true, Visible: ms < 1980, Walk: true);
				}
				return (Train: Along(220.0, -570.0, ms, 2040, 2540), Actor: 480.0, Open: false, Visible: false, Walk: false);
			}
			if (ms < 3980)
			{
				if (ms < 3340)
				{
					return (Train: Along(820.0, 200.0, ms, 2640, 3340), Actor: 480.0, Open: false, Visible: false, Walk: false);
				}
				return (Train: 200.0, Actor: Along(288.0, 565.0, ms, 3340, 3980), Open: true, Visible: ms >= 3400, Walk: true);
			}
			if (ms < 4710)
			{
				return (Train: Along(200.0, -570.0, ms, 3980, 4710), Actor: Along(565.0, 625.0, ms, 3980, 4710), Open: false, Visible: true, Walk: true);
			}
			return (Train: -570.0, Actor: 625.0, Open: false, Visible: true, Walk: false);
			static double Along(double a, double b, long tick, int from, int to)
			{
				return a + (b - a) * Ease(Math.Clamp((double)(tick - from) / (double)(to - from), 0.0, 1.0));
			}
			static double Ease(double p)
			{
				return p * p * (3.0 - 2.0 * p);
			}
		}

		private static BitmapSource[]? LoadTrain()
		{
			BitmapSource bitmapSource = FarmReadArt("Doulong-Work-Train.png");
			if (bitmapSource == null || bitmapSource.PixelWidth % 2 != 0 || bitmapSource.PixelWidth > 4096)
			{
				return null;
			}
			int num = bitmapSource.PixelWidth / 2;
			CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapSource, new Int32Rect(0, 0, num, bitmapSource.PixelHeight));
			CroppedBitmap croppedBitmap2 = new CroppedBitmap(bitmapSource, new Int32Rect(num, 0, num, bitmapSource.PixelHeight));
			croppedBitmap.Freeze();
			croppedBitmap2.Freeze();
			return new BitmapSource[2] { croppedBitmap, croppedBitmap2 };
		}

		internal static bool HasTrainArt()
		{
			BitmapSource[] value = Train.Value;
			if (value != null && value.Length == 2 && AtTime(0L).Train >= 820.0 && AtTime(850L).Open && AtTime(1600L).Walk && !AtTime(2800L).Visible && AtTime(3450L).Open && AtTime(3700L).Visible)
			{
				return AtTime(5100L).Train <= -540.0;
			}
			return false;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass310_0
	{
		public System.Windows.Controls.Button close;

		public PetWindow _003C_003E4__this;

		public Window win;

		public TextBlock result;

		public UniformGrid shelf;

		public System.Windows.Controls.Button hats;

		public WardrobeSlot slot;

		public System.Windows.Controls.Button clothes;

		public TextBlock away;

		public System.Windows.Controls.Image preview;

		public Func<OutfitItem, bool> _003C_003E9__10;

		internal bool _003COpenDoulongWardrobe_003Eb__0()
		{
			return close.IsMouseOver;
		}

		internal void _003COpenDoulongWardrobe_003Eb__1(object? _, EventArgs args)
		{
			if (!_003C_003E4__this.RestoreUiWindowPosition(win, "wardrobe"))
			{
				_003C_003E4__this.PinNearPet(win, above: true);
			}
		}

		internal void _003COpenDoulongWardrobe_003Eb__2(object _, RoutedEventArgs args)
		{
			win.Close();
		}

		internal void _003COpenDoulongWardrobe_003Eb__3(object? _, EventArgs args)
		{
			_003C_003E4__this._wardrobeWindow = null;
			_003C_003E4__this._wardrobeRefresh = null;
		}

		internal void _003COpenDoulongWardrobe_003Eg__Status_007C4(string message)
		{
			result.Text = message;
			result.Visibility = (string.IsNullOrWhiteSpace(message) ? Visibility.Collapsed : Visibility.Visible);
		}

		internal void _003COpenDoulongWardrobe_003Eg__Refresh_007C5()
		{
			shelf.Children.Clear();
			PaintCandy(hats, slot == WardrobeSlot.Head);
			PaintCandy(clothes, slot == WardrobeSlot.Body);
			DoulongFarmCore core = _003C_003E4__this.FarmCore();
			WardrobeSave wardrobe = core.Wardrobe;
			bool flag = (_003C_003E4__this._wardrobeLastAway = _003C_003E4__this.WardrobeWearLocked);
			away.Text = (_003C_003E4__this.TravelActive ? "旅行中" : (_003C_003E4__this.PondAway ? "在鱼塘" : "在农场"));
			away.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
			preview.Source = _003C_003E4__this.DressPortrait(_003C_003E4__this._strips["idle"][0].Bitmap);
			foreach (OutfitItem item in ((OutfitItem[])WardrobeOpenPerformance.FilterReady(OutfitCatalog.VisibleItems)).Where((OutfitItem i) => i.Slot == slot))
			{
				bool owned = wardrobe.Unlocked.Contains(item.Key);
				bool on = ((slot == WardrobeSlot.Head) ? wardrobe.Head : wardrobe.Body) == item.Key;
				int num = StageBridge.OutfitProgress(wardrobe.Shards, item.Key);
				StackPanel stackPanel = new StackPanel
				{
					Margin = new Thickness(6.0, 5.0, 6.0, 6.0)
				};
				string key = item.Key;
				BitmapSource bitmapSource = WardrobeOpenPerformance.CachedThumbnail(key, ReadWardrobeArt(key));
				if (bitmapSource != null)
				{
					System.Windows.Controls.Image image = new System.Windows.Controls.Image
					{
						Source = bitmapSource,
						Height = 57.0,
						Width = 83.0,
						Stretch = Stretch.Uniform,
						Opacity = (owned ? 1.0 : 0.83)
					};
					RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
					stackPanel.Children.Add(image);
				}
				else
				{
					TextBlock textBlock = PetText(item.Glyph, 26.0, PetPurple);
					textBlock.Height = 57.0;
					textBlock.TextAlignment = TextAlignment.Center;
					stackPanel.Children.Add(textBlock);
				}
				TextBlock textBlock2 = PetText(item.Name, 14.0, PetInk);
				textBlock2.FontWeight = FontWeights.SemiBold;
				textBlock2.TextAlignment = TextAlignment.Center;
				stackPanel.Children.Add(textBlock2);
				TextBlock textBlock3 = PetText(owned ? (on ? "穿戴中" : "已拥有") : $"碎片 {num}/6", 12.0, PetPurple);
				textBlock3.Margin = new Thickness(0.0, 3.0, 0.0, 3.0);
				textBlock3.TextAlignment = TextAlignment.Center;
				stackPanel.Children.Add(textBlock3);
				System.Windows.Controls.Button button = PetButton(owned ? (on ? "脱下" : "穿戴") : "兑换", owned && !on);
				button.IsEnabled = (owned ? (!flag) : (num >= 6));
				button.Margin = new Thickness(2.0, 1.0, 2.0, 0.0);
				AutomationProperties.SetName(button, item.Name + " " + button.Content);
				stackPanel.Children.Add(button);
				button.Click += delegate
				{
					if (owned && _003C_003E4__this.WardrobeWearLocked)
					{
						_003COpenDoulongWardrobe_003Eg__Status_007C4("豆龙不在桌面，回来再换装。");
						_003COpenDoulongWardrobe_003Eg__Refresh_007C5();
					}
					else
					{
						string message;
						bool num2 = (owned ? core.TryEquipOutfit(item.Slot, on ? null : item.Key, out message) : core.TryRedeemOutfit(item.Key, out message));
						_003COpenDoulongWardrobe_003Eg__Status_007C4(message);
						_003COpenDoulongWardrobe_003Eg__Refresh_007C5();
						if (num2)
						{
							Frame? renderedFrame = _003C_003E4__this._renderedFrame;
							if (renderedFrame.HasValue)
							{
								Frame valueOrDefault = renderedFrame.GetValueOrDefault();
								_003C_003E4__this.SetRenderedFrame(valueOrDefault);
							}
						}
					}
				};
				shelf.Children.Add(new Border
				{
					Child = stackPanel,
					Background = CandyBrush(on ? "Peach" : "Milk"),
					BorderBrush = PetWhite,
					BorderThickness = new Thickness(1.2),
					CornerRadius = new CornerRadius(17.0),
					Margin = new Thickness(4.0)
				});
			}
		}

		internal bool _003COpenDoulongWardrobe_003Eb__10(OutfitItem i)
		{
			return i.Slot == slot;
		}

		internal void _003COpenDoulongWardrobe_003Eb__6(object _, RoutedEventArgs args)
		{
			slot = WardrobeSlot.Head;
			_003COpenDoulongWardrobe_003Eg__Status_007C4("");
			_003COpenDoulongWardrobe_003Eg__Refresh_007C5();
		}

		internal void _003COpenDoulongWardrobe_003Eb__7(object _, RoutedEventArgs args)
		{
			slot = WardrobeSlot.Body;
			_003COpenDoulongWardrobe_003Eg__Status_007C4("");
			_003COpenDoulongWardrobe_003Eg__Refresh_007C5();
		}

		internal void _003COpenDoulongWardrobe_003Eb__8(object _, RoutedEventArgs args)
		{
			_003C_003E4__this.ShowCapsuleMachine();
		}

		internal void _003COpenDoulongWardrobe_003Eb__9(object? _, EventArgs args)
		{
			WardrobeOpenPerformance.Queue(win, shelf, _003COpenDoulongWardrobe_003Eg__Refresh_007C5);
		}
	}

	private Window? _capsuleMachineWindow;

	private Window? _capsuleCollectionWindow;

	private Action? _capsuleCollectionRedraw;

	private static readonly Lazy<BitmapSource?> CapsuleMachineSprite = new Lazy<BitmapSource>(() => FarmReadArt("Doulong-Capsule-Machine.png"));

	private static readonly Lazy<BitmapSource?[]> CapsuleSprites = new Lazy<BitmapSource[]>(LoadCapsuleSprites);

	private static readonly Lazy<BitmapSource?[]> ProduceIcons = new Lazy<BitmapSource[]>(LoadProduceIcons);

	private readonly Queue<FinishedDailyActivity> _dailyCompletionQueue = new Queue<FinishedDailyActivity>();

	private string? _dailyCompletionBinding;

	private CancellationTokenSource? _dailyCompletionSending;

	private long _dailyCompletionAfter;

	private Window? _dailyShop;

	private bool IsDailyActivityPlaying;

	private Visibility _petBeforeDaily;

	private Window? _dailyDesktopScene;

	private DispatcherTimer? _dailyDesktopTimer;

	private static readonly Dictionary<string, int> DailyGround = new Dictionary<string, int>(StringComparer.Ordinal);

	private static readonly Dictionary<string, BitmapSource[]?> DailyArt = new Dictionary<string, BitmapSource[]>(StringComparer.Ordinal);

	private static readonly Lazy<Frame[]?>[] FurnitureRideStrips = new Lazy<Frame[]>[4]
	{
		new Lazy<Frame[]>(() => LoadFurnitureRide("Doulong-Toy-Body-Climb.png")),
		new Lazy<Frame[]>(() => LoadFurnitureRide("Doulong-Toy-Body-Slide.png")),
		new Lazy<Frame[]>(() => LoadFurnitureRide("Doulong-Toy-Body-Swing-ForeAft.png")),
		new Lazy<Frame[]>(() => LoadFurnitureRide("Doulong-Toy-Body-Seesaw.png"))
	};

	private Frame[]? _fittedSwingRide;

	private int _fittedSwingSize;

	private readonly Dictionary<DesktopToyKind, DesktopToy> _desktopToys = new Dictionary<DesktopToyKind, DesktopToy>();

	private DesktopToy? _desktopToyActive;

	private (DesktopToy Toy, double X, long Expires)? _queuedDesktopToy;

	private string? _desktopToyRouteMonitor;

	private string? _desktopToyNextMonitor;

	private long _desktopToyBegin;

	private long _desktopToyFrame;

	private long _desktopToyTimeout;

	private long _desktopToyCheck;

	private long _desktopToyImpulse;

	private static readonly System.Windows.Rect SlideArtBounds = new System.Windows.Rect(7.0, 31.0, 142.0, 79.0);

	private static readonly System.Windows.Rect SwingFrameBounds = new System.Windows.Rect(9.5, 19.0, 137.0, 91.0);

	private static readonly System.Windows.Rect SeesawBaseBounds = new System.Windows.Rect(53.0, 84.0, 50.0, 26.0);

	private static readonly System.Windows.Rect SeesawBeamBounds = new System.Windows.Rect(23.0, 63.0, 110.0, 30.0);

	private const double SwingRopeTolerance = 5.5;

	private const double SwingSeatTilt = 4.0;

	private Window? _travelJournal;

	private Action? _travelRedraw;

	private Guid? _travelSignId;

	private Frame? _travelSign;

	private readonly DispatcherTimer _travelClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromSeconds(1L)
	};

	private static readonly Lazy<ControlTemplate> TravelCandyTemplate = new Lazy<ControlTemplate>(() => (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\n                 xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"Button\">\n  <Grid SnapsToDevicePixels=\"True\">\n    <Border CornerRadius=\"13\" Background=\"{TemplateBinding BorderBrush}\" Margin=\"0,3,0,0\"/>\n    <Grid x:Name=\"Face\" Margin=\"0,0,0,3\">\n      <Border CornerRadius=\"13\" Background=\"{TemplateBinding Background}\" BorderBrush=\"{TemplateBinding BorderBrush}\"\n              BorderThickness=\"1.2\"/>\n      <Border Margin=\"2,2,2,1\" CornerRadius=\"11\" BorderBrush=\"#D0FFFFFF\" BorderThickness=\"1,1,1,0\"\n              IsHitTestVisible=\"False\"/>\n      <Border Margin=\"4,3,4,0\" Height=\"12\" CornerRadius=\"10,10,6,6\" VerticalAlignment=\"Top\" IsHitTestVisible=\"False\">\n        <Border.Background><LinearGradientBrush StartPoint=\"0,0\" EndPoint=\"0,1\">\n          <GradientStop Color=\"#A9FFFFFF\" Offset=\"0\"/><GradientStop Color=\"#0DFFFFFF\" Offset=\"1\"/>\n        </LinearGradientBrush></Border.Background>\n      </Border>\n      <Ellipse Width=\"9\" Height=\"4\" Margin=\"7,5,0,0\" Fill=\"#F2FFFFFF\"\n               HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" IsHitTestVisible=\"False\"/>\n      <Ellipse Width=\"3\" Height=\"3\" Margin=\"18,4,0,0\" Fill=\"#F2FFFFFF\"\n               HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" IsHitTestVisible=\"False\"/>\n      <Border x:Name=\"Glow\" Background=\"White\" Opacity=\"0\" CornerRadius=\"13\" IsHitTestVisible=\"False\"/>\n      <ContentPresenter HorizontalAlignment=\"{TemplateBinding HorizontalContentAlignment}\"\n                        VerticalAlignment=\"{TemplateBinding VerticalContentAlignment}\" Margin=\"{TemplateBinding Padding}\"/>\n      <Border x:Name=\"KeyFocus\" Margin=\"2\" CornerRadius=\"11\" BorderBrush=\"#673A90\" BorderThickness=\"1.7\"\n              Opacity=\"0\" IsHitTestVisible=\"False\"/>\n    </Grid>\n  </Grid>\n  <ControlTemplate.Triggers>\n    <Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"Glow\" Property=\"Opacity\" Value=\".17\"/></Trigger>\n    <Trigger Property=\"IsPressed\" Value=\"True\"><Setter TargetName=\"Face\" Property=\"Margin\" Value=\"0,2,0,1\"/></Trigger>\n    <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"KeyFocus\" Property=\"Opacity\" Value=\"1\"/></Trigger>\n    <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter Property=\"Opacity\" Value=\".58\"/></Trigger>\n  </ControlTemplate.Triggers>\n</ControlTemplate>"));

	private static readonly Lazy<BitmapSource?[]> ExtraCropAtlas = new Lazy<BitmapSource[]>(LoadExtraCropAtlas);

	private Window? _cropWarehouse;

	private Window? _gameMap;

	private const string GameMapTitle = "豆龙的游戏地图";

	private static readonly Lazy<Task<BitmapSource?[]>> MapPreviewCache = new Lazy<Task<BitmapSource[]>>(StartMapPreviews);

	private readonly DispatcherTimer _gameFocusClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromMilliseconds(600L)
	};

	private readonly Queue<Action> _gameNotices = new Queue<Action>();

	private System.Windows.Controls.MenuItem? _gameManual;

	private System.Windows.Controls.MenuItem? _gameAuto;

	private System.Windows.Controls.MenuItem? _gameConfirm;

	private GamePreference _gamePreference = new GamePreference(Auto: false, null);

	private string? _gameCandidate;

	private long _gameLearnAt;

	private bool _gameQuiet;

	private bool _gameClosed;

	private Action<bool>? OnGameFocusTransition;

	private bool _gameBubbleVisible;

	private Window? _gardenShopWindow;

	private long _nextSupplyStockCheck;

	private long? _observedSupplyWindow;

	private bool _pendingSupplyRestock;

	private static readonly Lazy<Style> AutoSupplyCheckboxStyle = new Lazy<Style>(() => (Style)XamlReader.Parse("<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"\n       TargetType=\"{x:Type CheckBox}\">\n <Setter Property=\"Foreground\" Value=\"#55396F\"/>\n <Setter Property=\"FontFamily\" Value=\"Microsoft YaHei UI\"/>\n <Setter Property=\"FontSize\" Value=\"13\"/>\n <Setter Property=\"Cursor\" Value=\"Hand\"/>\n <Setter Property=\"Template\">\n  <Setter.Value>\n   <ControlTemplate TargetType=\"{x:Type CheckBox}\">\n    <Border x:Name=\"Pill\" CornerRadius=\"10\" Padding=\"9,5\" BorderThickness=\"1\" BorderBrush=\"#DDC1E6\">\n     <Border.Background>\n      <LinearGradientBrush StartPoint=\"0,0\" EndPoint=\"0,1\">\n       <GradientStop Color=\"#FFFBF5\" Offset=\"0\"/>\n       <GradientStop Color=\"#F1DDF5\" Offset=\"1\"/>\n      </LinearGradientBrush>\n     </Border.Background>\n     <StackPanel Orientation=\"Horizontal\">\n      <Grid Width=\"15\" Height=\"15\" Margin=\"0,0,6,0\" VerticalAlignment=\"Center\">\n       <Border x:Name=\"MarkField\" BorderThickness=\"1\" BorderBrush=\"#A784BE\" Background=\"#FFF8FC\" CornerRadius=\"4\"/>\n       <Path x:Name=\"TickMark\" Data=\"M3,7 L6,10 L11,4\" Stroke=\"#69458C\" StrokeThickness=\"1.6\"\n             StrokeStartLineCap=\"Round\" StrokeEndLineCap=\"Round\" StrokeLineJoin=\"Round\" Visibility=\"Collapsed\"/>\n      </Grid>\n      <ContentPresenter VerticalAlignment=\"Center\" RecognizesAccessKey=\"True\"/>\n     </StackPanel>\n    </Border>\n    <ControlTemplate.Triggers>\n     <Trigger Property=\"IsChecked\" Value=\"True\">\n      <Setter TargetName=\"TickMark\" Property=\"Visibility\" Value=\"Visible\"/>\n      <Setter TargetName=\"MarkField\" Property=\"Background\" Value=\"#ECD8FF\"/>\n      <Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#AA85CE\"/>\n     </Trigger>\n     <Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#9B6ABF\"/></Trigger>\n     <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#7B56A4\"/></Trigger>\n     <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter TargetName=\"Pill\" Property=\"Opacity\" Value=\".55\"/></Trigger>\n    </ControlTemplate.Triggers>\n   </ControlTemplate>\n  </Setter.Value>\n </Setter>\n</Style>"));

	private UIElement? _nestPointerTarget;

	private bool _nestPointerOccupied;

	private int _nestMaskWidth;

	private int _nestMaskHeight;

	private int _nestMaskBottom;

	private ProactiveEventPrefs _activeEvents = new ProactiveEventPrefs();

	private int _activeEventRevision;

	private bool _legacyEventMirrorsDirty;

	private long _nextActiveEvent = Environment.TickCount64 + 60000;

	private Window? _eventPrefsWindow;

	private Window? _scratchCardWindow;

	private static readonly Lazy<BitmapSource?[]> ShopArtwork = new Lazy<BitmapSource[]>(LoadShopArtwork);

	private static readonly Lazy<BitmapSource?[]> PaintedSupplyArtwork = new Lazy<BitmapSource[]>(() => ReadPaintedShopAtlas("Doulong-Supply-Icons-Painted.png", 4, 2));

	private static readonly Lazy<BitmapSource?[]> PaintedShopTrim = new Lazy<BitmapSource[]>(() => ReadPaintedShopAtlas("Doulong-Shop-Trim-Painted.png", 2, 2));

	private readonly SwingFrontLayer _swingFront = new SwingFrontLayer
	{
		IsHitTestVisible = false,
		Visibility = Visibility.Collapsed
	};

	private Window? _toyShop;

	private Window? _desktopFurniture;

	private static readonly Lazy<Dictionary<string, BitmapSource?>> PaintedToyArtwork = new Lazy<Dictionary<string, BitmapSource>>(() => new Dictionary<string, BitmapSource>(StringComparer.Ordinal)
	{
		["slide"] = FarmReadArt("Doulong-Toy-Slide-Preview.png"),
		["swing"] = FarmReadArt("Doulong-Toy-Swing-Preview.png"),
		["seesaw"] = FarmReadArt("Doulong-Toy-Seesaw-Preview.png"),
		["feeder"] = FarmReadArt("Doulong-Feeder-Body.png")
	});

	private Window? _travelAlbum;

	private Action? _travelAlbumRedraw;

	private const int TravelPhotosPerLeaf = 2;

	private const int TravelPhotosPerSpread = 4;

	private TravelAlbumStore? _travelAlbumStore;

	private bool _scannedLegacyTravelAlbum;

	private const int TravelMediaSearchLimit = 96;

	private const int TravelMediaScanPeriod = 4000;

	private long _nextTravelMediaScan;

	private long _nextTravelPrepScan;

	private long _nextTravelMediaSubmit;

	private CancellationTokenSource? _travelMediaSubmit;

	private bool _travelMediaClosed;

	private Window? _wardrobeWindow;

	private Action? _wardrobeRefresh;

	private bool _wardrobeLastAway;

	private string? _wardrobeCachedHead;

	private string? _wardrobeCachedBody;

	private bool _wardrobeCached;

	private readonly Dictionary<(BitmapSource, bool?), BitmapSource> _wardrobeFrames = new Dictionary<(BitmapSource, bool?), BitmapSource>();

	private readonly Dictionary<(BitmapSource, bool?), WardrobeRig?> _wardrobeRigs = new Dictionary<(BitmapSource, bool?), WardrobeRig?>();

	private static readonly Dictionary<string, BitmapSource?> WardrobeArt = new Dictionary<string, BitmapSource>(StringComparer.Ordinal);

	private static readonly Lazy<Style> WarehouseRail = new Lazy<Style>(() => (Style)XamlReader.Parse("<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\n       xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"{x:Type ScrollBar}\">\n <Setter Property=\"Width\" Value=\"17\"/>\n <Setter Property=\"Template\">\n  <Setter.Value>\n   <ControlTemplate TargetType=\"{x:Type ScrollBar}\">\n    <Grid Background=\"Transparent\">\n     <Border Margin=\"3,0\" Background=\"#ECDEF7\" BorderBrush=\"#DEC8EC\" BorderThickness=\"1\" CornerRadius=\"6\"/>\n     <Track x:Name=\"PART_Track\" IsDirectionReversed=\"True\"\n            Minimum=\"{TemplateBinding Minimum}\" Maximum=\"{TemplateBinding Maximum}\"\n            Value=\"{Binding Value,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}\"\n            ViewportSize=\"{TemplateBinding ViewportSize}\" Orientation=\"Vertical\">\n      <Track.DecreaseRepeatButton>\n       <RepeatButton Command=\"{x:Static ScrollBar.PageUpCommand}\" Focusable=\"False\">\n        <RepeatButton.Template><ControlTemplate TargetType=\"{x:Type RepeatButton}\"><Border Background=\"Transparent\"/></ControlTemplate></RepeatButton.Template>\n       </RepeatButton>\n      </Track.DecreaseRepeatButton>\n      <Track.IncreaseRepeatButton>\n       <RepeatButton Command=\"{x:Static ScrollBar.PageDownCommand}\" Focusable=\"False\">\n        <RepeatButton.Template><ControlTemplate TargetType=\"{x:Type RepeatButton}\"><Border Background=\"Transparent\"/></ControlTemplate></RepeatButton.Template>\n       </RepeatButton>\n      </Track.IncreaseRepeatButton>\n      <Track.Thumb>\n       <Thumb MinHeight=\"24\" Cursor=\"Hand\">\n        <Thumb.Template>\n         <ControlTemplate TargetType=\"{x:Type Thumb}\">\n          <Border x:Name=\"Pill\" Margin=\"2,0\" CornerRadius=\"7\" BorderBrush=\"#A889C8\" BorderThickness=\"1\">\n           <Border.Background>\n            <LinearGradientBrush StartPoint=\"0,0\" EndPoint=\"1,0\">\n             <GradientStop Color=\"#F1E4FD\" Offset=\"0\"/>\n             <GradientStop Color=\"#C7A6E6\" Offset=\"1\"/>\n            </LinearGradientBrush>\n           </Border.Background>\n          </Border>\n          <ControlTemplate.Triggers>\n           <Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"Background\" Value=\"#C5A3E5\"/></Trigger>\n           <Trigger Property=\"IsDragging\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"Background\" Value=\"#AC81D0\"/></Trigger>\n          </ControlTemplate.Triggers>\n         </ControlTemplate>\n        </Thumb.Template>\n       </Thumb>\n      </Track.Thumb>\n     </Track>\n    </Grid>\n   </ControlTemplate>\n  </Setter.Value>\n </Setter>\n</Style>"));

	private static readonly Lazy<ResourceDictionary> Candy = new Lazy<ResourceDictionary>(LoadCandy);

	private const string CandyFallback = "<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">\n  <LinearGradientBrush x:Key=\"Sky\" StartPoint=\"0,0\" EndPoint=\"1,1\">\n    <GradientStop Color=\"#DCC9FF\" Offset=\"0\"/><GradientStop Color=\"#F8D9F0\" Offset=\".63\"/><GradientStop Color=\"#FFE6D9\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <LinearGradientBrush x:Key=\"Lilac\" StartPoint=\"0,0\" EndPoint=\"0,1\">\n    <GradientStop Color=\"#C2A2FC\" Offset=\"0\"/><GradientStop Color=\"#9266D6\" Offset=\".45\"/><GradientStop Color=\"#8051BD\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <LinearGradientBrush x:Key=\"Milk\" StartPoint=\"0,0\" EndPoint=\"0,1\">\n    <GradientStop Color=\"#FFFCFF\" Offset=\"0\"/><GradientStop Color=\"#E5D5FF\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <LinearGradientBrush x:Key=\"Peach\" StartPoint=\"0,0\" EndPoint=\"0,1\">\n    <GradientStop Color=\"#FFF2F5\" Offset=\"0\"/><GradientStop Color=\"#FFBECE\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <ControlTemplate x:Key=\"Candy\" TargetType=\"Button\">\n    <Grid>\n      <Border CornerRadius=\"16\" Background=\"{TemplateBinding BorderBrush}\" Margin=\"0,3,0,0\"/>\n      <Grid x:Name=\"Face\" Margin=\"0,0,0,3\">\n        <Border Background=\"{TemplateBinding Background}\" BorderBrush=\"{TemplateBinding BorderBrush}\" BorderThickness=\"1.2\" CornerRadius=\"16\"/>\n        <Border Margin=\"2,2,2,1\" BorderBrush=\"#96FFFFFF\" BorderThickness=\"1,1,1,0\" CornerRadius=\"14\"/>\n        <Ellipse Width=\"8\" Height=\"4\" Margin=\"7,5,0,0\" Fill=\"White\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" RenderTransformOrigin=\".5,.5\">\n          <Ellipse.RenderTransform><RotateTransform Angle=\"-24\"/></Ellipse.RenderTransform>\n        </Ellipse>\n        <Ellipse Width=\"3\" Height=\"3\" Margin=\"16,4,0,0\" Fill=\"#F8FFFFFF\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\"/>\n        <Border x:Name=\"Glow\" Background=\"White\" Opacity=\"0\" CornerRadius=\"16\"/>\n        <ContentPresenter HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" Margin=\"{TemplateBinding Padding}\"/>\n      </Grid>\n    </Grid>\n    <ControlTemplate.Triggers>\n      <Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"Glow\" Property=\"Opacity\" Value=\".17\"/></Trigger>\n      <Trigger Property=\"IsPressed\" Value=\"True\"><Setter TargetName=\"Face\" Property=\"Margin\" Value=\"0,2,0,1\"/></Trigger>\n      <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter Property=\"Opacity\" Value=\".48\"/></Trigger>\n    </ControlTemplate.Triggers>\n  </ControlTemplate>\n  <ControlTemplate x:Key=\"Field\" TargetType=\"TextBox\">\n    <Border x:Name=\"Box\" CornerRadius=\"10\" Background=\"#FFFDFF\" BorderBrush=\"#DECBF1\" BorderThickness=\"1.5\">\n      <ScrollViewer x:Name=\"PART_ContentHost\"/>\n    </Border>\n    <ControlTemplate.Triggers>\n      <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"Box\" Property=\"BorderBrush\" Value=\"#A883E0\"/></Trigger>\n    </ControlTemplate.Triggers>\n  </ControlTemplate>\n  <ControlTemplate x:Key=\"Rail\" TargetType=\"RepeatButton\">\n    <Border Background=\"Transparent\"><Border Height=\"12\" CornerRadius=\"6\" Background=\"{TemplateBinding Background}\"/></Border>\n  </ControlTemplate>\n  <ControlTemplate x:Key=\"Pearl\" TargetType=\"Slider\">\n    <Grid Height=\"40\" Background=\"Transparent\">\n      <Border Margin=\"12,0\" Height=\"12\" CornerRadius=\"6\" Background=\"#E8DCF5\"/>\n      <Track x:Name=\"PART_Track\">\n        <Track.DecreaseRepeatButton>\n          <RepeatButton Command=\"Slider.DecreaseLarge\" Background=\"{StaticResource Lilac}\" Template=\"{StaticResource Rail}\"/>\n        </Track.DecreaseRepeatButton>\n        <Track.Thumb>\n          <Thumb Width=\"32\" Height=\"32\" Cursor=\"Hand\">\n            <Thumb.Template>\n              <ControlTemplate TargetType=\"Thumb\">\n                <Grid>\n                  <Ellipse Fill=\"#AC6EAB\"/>\n                  <Ellipse Margin=\"1,1,1,4\" Fill=\"{StaticResource Peach}\" Stroke=\"White\" StrokeThickness=\"2\"/>\n                  <Ellipse Width=\"9\" Height=\"6\" Fill=\"White\" Margin=\"7,6,0,0\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\"/>\n                  <Ellipse Width=\"4\" Height=\"4\" Fill=\"White\" Margin=\"18,6,0,0\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\"/>\n                </Grid>\n              </ControlTemplate>\n            </Thumb.Template>\n          </Thumb>\n        </Track.Thumb>\n        <Track.IncreaseRepeatButton>\n          <RepeatButton Command=\"Slider.IncreaseLarge\" Background=\"Transparent\" Template=\"{StaticResource Rail}\"/>\n        </Track.IncreaseRepeatButton>\n      </Track>\n    </Grid>\n  </ControlTemplate>\n</ResourceDictionary>";

	private const string BowlEatAtlas = "Doulong-Eat-Frames.png";

	internal const int BowlHungryAt = 55;

	private BowlVisitPhase _bowlVisit;

	private Frame?[][]? _bowlEatArt;

	private string? _bowlWalkFrom;

	private string? _bowlWalkInto;

	private string? _bowlDestination;

	private System.Drawing.Rectangle _bowlVisitBounds;

	private long _bowlVisitAt;

	private long _bowlNextAt = Environment.TickCount64 + 1400;

	private long _bowlChewAt;

	private long _bowlRevision;

	private int _bowlSourceWidth;

	private int _bowlSourceHeight;

	private int _bowlChewFrame;

	private bool _bowlFaceRight;

	private BowlChewSequence? _bowlChew;

	private readonly DispatcherTimer _syncClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromMilliseconds(2600L)
	};

	private readonly CancellationTokenSource _syncLife = new CancellationTokenSource();

	private long? _bubbleCursor;

	private bool _syncBusy;

	private System.Windows.Controls.MenuItem? _syncToggle;

	private long _nextSyncAttempt;

	private long _fastUntil;

	private int _syncFailures;

	private int _syncGeneration;

	private string? _bubblePairScope;

	private long _bubbleCheckpointAt;

	private static readonly HttpClient BubbleHttp = new HttpClient(new OfflineChatHandler());

	private const string CarryAtlas = "Doulong-Carry-Frames.png";

	private Frame?[]? _carryArt;

	private long _carryStarted;

	private long _carryReleased;

	private int _carryPose = -1;

	private int _carryHeldPose;

	private Window? _chatPanel;

	private Window? _bubble;
	private Window? _dotSubscriptionWindow;
	private Window? _dotIntegrationHelp;
	private Border? _dotSubscriptionHint;

	private readonly ChatSubmitGate _submitGate = new ChatSubmitGate();

	private static readonly Uri? ChatRoot = null;

	private static readonly HttpClient ChatHttp = new HttpClient(new OfflineChatHandler());

	private readonly string? _chatAccess = null;

	private readonly DispatcherTimer _chatterClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromSeconds(60L)
	};

	private System.Windows.Controls.MenuItem? _chatterToggle;

	private Window? _chanceDialog;

	private CancellationTokenSource? _chatterRun;

	private int _chatterChance = 10;

	private static readonly Lazy<BitmapSource[]?> FarmChoreFrames = new Lazy<BitmapSource[]>(() => LoadPetWorkAtlas("Doulong-Farm-Chores-Atlas.png"));

	private static readonly Lazy<BitmapSource[]?> PondChoreFrames = new Lazy<BitmapSource[]>(() => LoadPetWorkAtlas("Doulong-Pond-Chores-Atlas.png"));

	private System.Windows.Controls.TextBox? _chatInput;

	private static readonly System.Windows.Media.FontFamily PetFont = new System.Windows.Media.FontFamily("Segoe UI, Microsoft YaHei UI");

	private static readonly System.Windows.Media.Brush PetPaper = Tone(251, 248, byte.MaxValue);

	private static readonly System.Windows.Media.Brush PetInk = Tone(42, 29, 58);

	private static readonly System.Windows.Media.Brush PetMuted = Tone(97, 76, 119);

	private static readonly System.Windows.Media.Brush PetLine = Tone(220, 205, 238);

	private static readonly System.Windows.Media.Brush PetPurple = Tone(94, 59, 159);

	private static readonly System.Windows.Media.Brush PetLavender = Tone(237, 228, 250);

	private static readonly System.Windows.Media.Brush PetWhite = Tone(byte.MaxValue, byte.MaxValue, byte.MaxValue);

	private DoulongCareClock? _careClock;

	private long _careLast = -1L;

	private long _careCheckpoint;

	private long _lastPlayMood = -360000L;

	private readonly TextBlock _careRef = new TextBlock
	{
		FontSize = 24.0,
		FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji"),
		IsHitTestVisible = false,
		HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
		VerticalAlignment = VerticalAlignment.Top,
		Margin = new Thickness(0.0, 5.0, 8.0, 0.0)
	};

	private readonly System.Windows.Controls.Image _careIcon = new System.Windows.Controls.Image
	{
		Width = 26.0,
		Height = 26.0,
		IsHitTestVisible = false,
		Stretch = Stretch.Uniform,
		HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
		VerticalAlignment = VerticalAlignment.Top,
		Margin = new Thickness(0.0, 3.0, 5.0, 0.0)
	};

	private Frame?[]? _careArt;

	private BitmapSource?[]? _careIcons;

	private int _careDraw = -1;

	private readonly Popup _careHover = new Popup
	{
		AllowsTransparency = true,
		StaysOpen = true,
		IsHitTestVisible = false,
		Placement = PlacementMode.Custom
	};

	private readonly TextBlock[] _careValues = new TextBlock[3];

	private readonly Border[] _careFills = new Border[3];

	private long _careHoverSince = -1L;

	private readonly byte[] _careProbePixel = new byte[4];

	private long _careNextHoverCheck;

	private readonly TextBlock[] _toolbarCareNumbers = new TextBlock[3];

	private readonly Border[] _toolbarCareBars = new Border[3];

	private DoulongFarmCore? _doulongFarm;

	private Window? _doulongFarmWindow;

	private Action? _farmRefresh;

	private string _farmLastAction = "";

	internal static readonly (int Price, int Fullness, int Mood) KitchenDefault = (Price: 3, Fullness: 7, Mood: 1);

	private static readonly KitchenOption[] KitchenMenu = new KitchenOption[3]
	{
		new KitchenOption("热牛奶", "Doulong-Food-Milk.png", "\ud83e\udd5b", KitchenDefault.Price, KitchenDefault.Fullness, KitchenDefault.Mood, IsLiquid: true),
		new KitchenOption("奶香饭团", "Doulong-Food-RiceBall.png", "\ud83c\udf59", 6, 17, 4),
		new KitchenOption("星星松饼", "Doulong-Food-Pancakes.png", "\ud83e\udd5e", 10, 33, 8)
	};

	private Window? _doulongKitchen;

	private DoulongPondCore? _pond;

	private Window? _pondWindow;

	private Action? _pondRefresh;

	private bool _farmAway;

	private int _farmScenePlot = -1;

	private int _farmSceneFromPlot = -1;

	private int _farmSceneTravelMs = 2600;

	private long _farmSceneAppliedAt = -1L;

	private int _farmStepsApplied;

	private bool _farmVisitManual;

	private bool _farmVisitAsChatter;

	private Guid _farmBatchId;

	private string? _farmBatchDirectory;

	private string? _farmBatchLine;

	private readonly Queue<FarmVisitStep> _farmSteps = new Queue<FarmVisitStep>();

	private FarmVisitStep? _farmCurrentStep;

	private long _farmSceneAt;

	private string _farmSceneOperation = "";

	private long _farmBackAt;

	private readonly HashSet<(string Operation, int Plot)> _farmAttempted = new HashSet<(string, int)>();

	private System.Windows.Controls.MenuItem? _farmComeBack;

	private bool _farmVisitPending;

	private Frame? _farmSign;

	private readonly CancellationTokenSource _farmLife = new CancellationTokenSource();

	private readonly DispatcherTimer _farmClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromSeconds(4L)
	};

	private bool _signPress;

	private bool _signDragging;

	private int _signOffset;

	private System.Drawing.Point _signStart;

	private BowlPin? _foodBowlPin;

	private BowlPin? _foodBowlDraft;

	private Window? _foodBowlWindow;

	private Window? _foodCursorWindow;

	private Window? _milkPourWindow;

	private DispatcherTimer? _milkPourClock;

	private Grid? _foodBowlPlate;

	private FrameworkElement? _foodBowlFood;

	private System.Windows.Controls.Image? _foodBowlImage;

	private BitmapSource? _foodBowlEmpty;

	private BitmapSource?[]? _foodBowlMeals;

	private System.Drawing.Rectangle _foodBowlBounds;

	private System.Drawing.Point _foodDragStart;

	private int _foodDragOffset;

	private int _foodBowlDraw = -2;

	private bool _foodBowlDragging;

	private bool _foodBowlPointerDown;

	private int _foodHeld = -1;

	private readonly List<Window> _foodClickShields = new List<Window>();

	private bool _foodShieldPress;

	private bool _foodShieldCancel;

	private Action? _foodPlacementRefresh;

	private Border? _foodBowlHighlight;

	private BitmapSource?[]? _bowlIcons;

	private readonly DispatcherTimer _foodBowlClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromMilliseconds(220L)
	};

	private readonly DispatcherTimer _foodCursorClock = new DispatcherTimer(DispatcherPriority.Input)
	{
		Interval = TimeSpan.FromMilliseconds(19L)
	};

	private static readonly string GlanceFolder = System.IO.Path.Combine(ChatterPath, "GlanceInbox");

	private static int _glanceWorker;

	private Window? _interestLens;

	private DispatcherTimer? _interestClock;

	private Window? _manualScreenPanel;

	private Func<bool>? _memoCanClose;

	private const string NestAtlas = "Doulong-Nest-Sleep-Atlas.png";

	private NestPhase _nestPhase;

	private Frame[]? _nestFrames;

	private Screen? _nestScreen;

	private int _nestGoal;

	private int _nestFrame = -1;

	private long _nestPhaseAt;

	private long _nestNext = Environment.TickCount64 + 8000;

	private long _nestRestRefusalAt = -10000L;

	private System.Windows.Controls.MenuItem? _nestAction;

	private System.Windows.Controls.MenuItem? _autoNest;

	private double _nestHomeRatio = 0.82;

	private double _nestDragRatio;

	private string? _nestHomeMonitor;

	private string? _nestWalkFrom;

	private string? _nestWalkInto;

	private bool _nestPointerDown;

	private bool _nestDragging;

	private System.Drawing.Point _nestPointerStart;

	private Screen? _nestDragScreen;

	private int _nestPointerOffset;

	private Window? _emptyNest;

	private HwndSource? _emptyNestSource;

	private byte[]? _nestMask;

	private System.Drawing.Rectangle? _emptyNestPlacement;

	private readonly DispatcherTimer _emptyNestClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromMilliseconds(230L)
	};

	private bool _emptyNestDraining;

	private bool _nestArtTried;

	private string? _nestDropScreen;

	private Window? _notebook;

	private Action? _refreshReminderSheet;

	private BookReminders? _bookReminders;

	private readonly DispatcherTimer _reminderPulse = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromSeconds(2L)
	};

	private readonly CancellationTokenSource _bookLife = new CancellationTokenSource();

	private static readonly System.Windows.Media.Brush BookCover = Tone(91, 62, 120);

	private static readonly System.Windows.Media.Brush BookBookmark = Tone(228, 210, 250);

	private static readonly System.Windows.Media.Brush BookRule = Tone(221, 202, 241);

	private static readonly System.Windows.Media.Brush BookSepia = Tone(111, 87, 136);

	private static readonly CultureInfo BookCulture = CultureInfo.GetCultureInfo("zh-CN");

	private Game _play;

	private long _playStart;

	private long _playEnds;

	private long _lastYarnTick;

	private readonly Canvas _playLayer = new Canvas
	{
		IsHitTestVisible = false,
		Visibility = Visibility.Collapsed
	};

	private readonly TextBlock _playMarker = new TextBlock
	{
		IsHitTestVisible = false,
		FontWeight = FontWeights.Bold,
		FontFamily = new System.Windows.Media.FontFamily("Segoe UI Symbol")
	};

	private Window? _yarnBall;

	private YarnFlight? _yarn;

	private YarnHunter? _hunter;

	private YarnFlight.Arena? _ballArena;

	private double? _oldBallX;

	private double? _oldBallY;

	private string? _playScreen;

	private string? _hunterScreen;

	private string? _crossTo;

	private YarnLaneCrossing? _laneCrossing;

	private long _ballScreenSince;

	private double _petPosition;

	private double _yarnUnit;

	private long _kickAt;

	private Ellipse? _kickRing;

	private readonly System.Windows.Controls.Image[] _playSprites = new System.Windows.Controls.Image[2]
	{
		new System.Windows.Controls.Image
		{
			IsHitTestVisible = false,
			Stretch = Stretch.Uniform
		},
		new System.Windows.Controls.Image
		{
			IsHitTestVisible = false,
			Stretch = Stretch.Uniform
		}
	};

	private BitmapSource?[] _playArt = new BitmapSource[4];

	private RotateTransform? _rollingYarn;

	private Frame?[][] _poseStrips = Array.Empty<Frame?[]>();

	private bool _playingBody;

	private Frame?[] _jumpFrames = Array.Empty<Frame?>();

	private int _lastPose = -1;

	private int _lastStrip = -1;

	private static readonly string[] BodyAtlases = new string[2] { "Doulong-Pat-Frames.png", "Doulong-Yarn-Frames.png" };

	private static readonly PoseCue[][] BodyTiming = new PoseCue[2][]
	{
		new PoseCue[7]
		{
			new PoseCue(100, 0),
			new PoseCue(240, 1),
			new PoseCue(420, 2),
			new PoseCue(780, 3),
			new PoseCue(1070, 4),
			new PoseCue(1430, 5),
			new PoseCue(1610, -1)
		},
		new PoseCue[11]
		{
			new PoseCue(120, 0),
			new PoseCue(255, 1),
			new PoseCue(490, 2),
			new PoseCue(720, 3),
			new PoseCue(890, 4),
			new PoseCue(1080, 3),
			new PoseCue(1250, 4),
			new PoseCue(1460, 3),
			new PoseCue(1650, 4),
			new PoseCue(2200, 5),
			new PoseCue(2350, -1)
		}
	};

	private readonly PetClickGate _petClicks = new PetClickGate();

	private bool _pondAway;

	private bool _pondVisitPending;

	private int _pondScenePlot = -1;

	private string _pondSceneOperation = "";

	private long _pondSceneAt;

	private long _pondBackAt;

	private long _pondReelPoseAt;

	private PondCast? _pondAutoLine;

	private Frame? _pondSign;

	private readonly CancellationTokenSource _pondLife = new CancellationTokenSource();

	private readonly MouseShake _mouseShake = new MouseShake();

	private readonly Canvas _reactionLayer = new Canvas
	{
		IsHitTestVisible = false,
		Visibility = Visibility.Collapsed
	};

	private readonly Polygon[] _stars = new Polygon[3];

	private long _dizzyStarted;

	private long _dizzyUntil;

	private int _lastReactionLeft = int.MinValue;

	private int _lastReactionTop = int.MinValue;

	private readonly List<(Border Card, ReplyInboxEntry Entry)> _visibleReplies = new List<(Border, ReplyInboxEntry)>();

	private readonly Dictionary<Border, TextBlock> _archiveErrors = new Dictionary<Border, TextBlock>();

	private ReplyInboxStore _replyStore = ReplyInboxStore.Local();

	private Window? _replyInbox;

	private StackPanel? _inboxRows;

	private TextBlock? _inboxCount;

	private readonly ReplyDragState _inboxDrag = new ReplyDragState();

	private int _inboxPage;

	private string _inboxNotice = "";

	private readonly DispatcherTimer _replyMediaClock = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromMilliseconds(1200L)
	};

	private StackPanel? _replyCards;

	private System.Windows.Shapes.Path? _replyTail;

	private Canvas? _replyTailArea;

	private ScrollViewer? _replyScroll;

	private bool _repinScheduled;

	private bool _scrollToNewest;

	private int _bubbleProbeWrites;

	private readonly ReplyDragState _bubbleDrag = new ReplyDragState();


	private const string SadWalkAtlas = "Doulong-Sad-Walk-Frames.png";

	private const string SadCarryAtlas = "Doulong-Sad-Carry-Frames.png";

	private const string SadThinkAtlas = "Doulong-Sad-Think-Frames.png";

	private static readonly int[] SadWalkRegistration = new int[6] { 257, 245, 242, 253, 245, 241 };

	private const int SadWalkFrameMs = 96;

	private long? _sadWalkStarted;

	private Frame?[]? _sadWalkLeft;

	private Frame?[]? _sadWalkRight;

	private Frame?[]? _sadCarry;

	private Frame?[]? _sadThink;

	private const string ThinkAtlas = "Doulong-Think-Frames.png";

	private Frame?[]? _thinkFrames;

	private int _thinkingToken;

	private int _thinkingPose = -1;

	private readonly PendingThoughts _pendingThoughts = new PendingThoughts();

	private long _thinkingStarted;

	private Window? _thinkingCloud;

	private readonly Ellipse[] _thinkDots = new Ellipse[3];

	private DispatcherTimer? _thinkClock;

	private int _placedThoughtX = int.MinValue;

	private int _placedThoughtY = int.MinValue;

	private const string ToolbarSkin = "<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">\n  <SolidColorBrush x:Key=\"ToolOutline\" Color=\"#9C77C4\"/>\n  <SolidColorBrush x:Key=\"ToolText\" Color=\"#4B2D6A\"/>\n  <ItemsPanelTemplate x:Key=\"ToolbarPanel\">\n    <StackPanel Orientation=\"Horizontal\" KeyboardNavigation.DirectionalNavigation=\"Cycle\"/>\n  </ItemsPanelTemplate>\n  <ControlTemplate x:Key=\"ToolbarShell\" TargetType=\"{x:Type ContextMenu}\">\n    <Border BorderBrush=\"{StaticResource ToolOutline}\" BorderThickness=\"1.5\" CornerRadius=\"26\" Padding=\"9,8\"\n            SnapsToDevicePixels=\"True\">\n      <Border.Background>\n        <LinearGradientBrush StartPoint=\"0,0\" EndPoint=\"1,.6\">\n          <GradientStop Color=\"#E4D3FF\" Offset=\"0\"/><GradientStop Color=\"#FFEAFA\" Offset=\".6\"/><GradientStop Color=\"#FFE3DF\" Offset=\"1\"/>\n        </LinearGradientBrush>\n      </Border.Background>\n      <StackPanel Orientation=\"Vertical\">\n        <StackPanel Orientation=\"Horizontal\">\n          <ContentPresenter Content=\"{TemplateBinding Tag}\" VerticalAlignment=\"Center\"/>\n          <ItemsPresenter VerticalAlignment=\"Center\" KeyboardNavigation.TabNavigation=\"Cycle\"/>\n        </StackPanel>\n        <ContentPresenter Content=\"{Binding RelativeSource={RelativeSource TemplatedParent}, Path=DataContext}\"\n            HorizontalAlignment=\"Center\" Margin=\"0,5,0,0\"/>\n      </StackPanel>\n    </Border>\n  </ControlTemplate>\n  <Style x:Key=\"ToolbarDivider\" TargetType=\"{x:Type Separator}\">\n    <Setter Property=\"Height\" Value=\"9\"/>\n    <Setter Property=\"Template\">\n      <Setter.Value><ControlTemplate TargetType=\"{x:Type Separator}\">\n        <Border Height=\"1\" Margin=\"7,0\" Background=\"#EAD9F4\" VerticalAlignment=\"Center\"/>\n      </ControlTemplate></Setter.Value>\n    </Setter>\n  </Style>\n  <Style x:Key=\"ToolbarEntry\" TargetType=\"{x:Type MenuItem}\">\n    <Setter Property=\"FontFamily\" Value=\"Microsoft YaHei UI, Segoe UI\"/>\n    <Setter Property=\"FontSize\" Value=\"13\"/>\n    <Setter Property=\"Foreground\" Value=\"{StaticResource ToolText}\"/>\n    <Setter Property=\"Padding\" Value=\"8,6,10,6\"/>\n    <Setter Property=\"MinHeight\" Value=\"32\"/>\n    <Setter Property=\"Margin\" Value=\"1,1\"/>\n    <Setter Property=\"Template\">\n      <Setter.Value>\n        <ControlTemplate TargetType=\"{x:Type MenuItem}\">\n          <Grid>\n            <Border x:Name=\"Hot\" CornerRadius=\"9\" Background=\"Transparent\" Padding=\"{TemplateBinding Padding}\">\n              <Grid>\n                <Grid.ColumnDefinitions><ColumnDefinition Width=\"20\"/><ColumnDefinition Width=\"*\"/><ColumnDefinition Width=\"12\"/></Grid.ColumnDefinitions>\n                <Border x:Name=\"Box\" Width=\"12\" Height=\"12\" Background=\"#F6EBFF\" BorderBrush=\"#B195CF\" BorderThickness=\"1\" CornerRadius=\"4\"\n                        HorizontalAlignment=\"Left\" VerticalAlignment=\"Center\" Visibility=\"Collapsed\"/>\n                <Path x:Name=\"Tick\" Data=\"M1,6 L4,9 L10,2\" Stroke=\"#6D4898\" StrokeThickness=\"1.65\" StrokeStartLineCap=\"Round\" StrokeEndLineCap=\"Round\"\n                      HorizontalAlignment=\"Left\" VerticalAlignment=\"Center\" Margin=\"0,0,1,1\" Visibility=\"Collapsed\"/>\n                <ContentPresenter Grid.Column=\"1\" ContentSource=\"Header\" RecognizesAccessKey=\"True\" VerticalAlignment=\"Center\"/>\n                <Path x:Name=\"Arrow\" Grid.Column=\"2\" Data=\"M1,1 L5,5 L1,9\" Stroke=\"#8F6BAE\" StrokeThickness=\"1.5\" HorizontalAlignment=\"Center\"\n                      VerticalAlignment=\"Center\" Visibility=\"Collapsed\"/>\n              </Grid>\n            </Border>\n            <Popup x:Name=\"PART_Popup\" IsOpen=\"{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}\" AllowsTransparency=\"True\"\n                   Placement=\"Right\" PlacementTarget=\"{Binding ElementName=Hot}\" HorizontalOffset=\"4\" Focusable=\"False\">\n              <Border Background=\"#FFF9FD\" BorderBrush=\"{StaticResource ToolOutline}\" BorderThickness=\"1.5\" CornerRadius=\"15\" Padding=\"5\">\n                <ItemsPresenter KeyboardNavigation.DirectionalNavigation=\"Cycle\"/>\n              </Border>\n            </Popup>\n          </Grid>\n          <ControlTemplate.Triggers>\n            <Trigger Property=\"IsHighlighted\" Value=\"True\"><Setter TargetName=\"Hot\" Property=\"Background\" Value=\"#F0E1FF\"/></Trigger>\n            <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"Hot\" Property=\"Background\" Value=\"#F0E1FF\"/></Trigger>\n            <Trigger Property=\"IsSubmenuOpen\" Value=\"True\"><Setter TargetName=\"Hot\" Property=\"Background\" Value=\"#F0E1FF\"/></Trigger>\n            <Trigger Property=\"IsCheckable\" Value=\"True\"><Setter TargetName=\"Box\" Property=\"Visibility\" Value=\"Visible\"/></Trigger>\n            <Trigger Property=\"IsChecked\" Value=\"True\"><Setter TargetName=\"Tick\" Property=\"Visibility\" Value=\"Visible\"/></Trigger>\n            <Trigger Property=\"HasItems\" Value=\"True\"><Setter TargetName=\"Arrow\" Property=\"Visibility\" Value=\"Visible\"/></Trigger>\n            <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter TargetName=\"Hot\" Property=\"Opacity\" Value=\".42\"/></Trigger>\n          </ControlTemplate.Triggers>\n        </ControlTemplate>\n      </Setter.Value>\n    </Setter>\n  </Style>\n  <Style x:Key=\"ToolbarChip\" TargetType=\"{x:Type MenuItem}\">\n    <Setter Property=\"Margin\" Value=\"3,0\"/>\n    <Setter Property=\"Padding\" Value=\"9,6,10,6\"/>\n    <Setter Property=\"MinHeight\" Value=\"37\"/>\n    <Setter Property=\"MinWidth\" Value=\"63\"/>\n    <Setter Property=\"Template\">\n      <Setter.Value>\n        <ControlTemplate TargetType=\"{x:Type MenuItem}\">\n          <Grid>\n            <Border CornerRadius=\"18\" Background=\"#B497CF\" Margin=\"0,3,0,0\"/>\n            <Grid x:Name=\"Cap\" Margin=\"0,0,0,3\">\n              <Border x:Name=\"Pill\" CornerRadius=\"18\" Background=\"{TemplateBinding Background}\" BorderBrush=\"#BFA1DC\" BorderThickness=\"1\"\n                      Padding=\"12,8,12,6\" MinHeight=\"39\" MinWidth=\"{TemplateBinding MinWidth}\">\n                <ContentPresenter ContentSource=\"Header\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" RecognizesAccessKey=\"True\"/>\n              </Border>\n              <Border IsHitTestVisible=\"False\" CornerRadius=\"16\" Margin=\"2\" BorderBrush=\"#CFFFFFFF\" BorderThickness=\"1\"/>\n              <Ellipse Width=\"9\" Height=\"4\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Margin=\"8,5,0,0\" Fill=\"White\" IsHitTestVisible=\"False\">\n                <Ellipse.RenderTransform><RotateTransform Angle=\"-20\" CenterX=\"4\" CenterY=\"2\"/></Ellipse.RenderTransform>\n              </Ellipse>\n              <Ellipse Width=\"3.5\" Height=\"3.5\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Margin=\"19,4,0,0\" Fill=\"White\" IsHitTestVisible=\"False\"/>\n            </Grid>\n            <Popup x:Name=\"PART_Popup\" IsOpen=\"{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}\" AllowsTransparency=\"True\"\n                   Placement=\"Top\" PlacementTarget=\"{Binding ElementName=Pill}\" VerticalOffset=\"-8\" Focusable=\"False\">\n              <Border Background=\"#FFF9FD\" BorderBrush=\"{StaticResource ToolOutline}\" BorderThickness=\"1.5\" CornerRadius=\"15\" Padding=\"5\" MinWidth=\"142\">\n                <ItemsPresenter KeyboardNavigation.DirectionalNavigation=\"Cycle\"/>\n              </Border>\n            </Popup>\n          </Grid>\n          <ControlTemplate.Triggers>\n            <Trigger Property=\"IsHighlighted\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#AC81CC\"/><Setter TargetName=\"Pill\" Property=\"Background\" Value=\"#EDDAFF\"/></Trigger>\n            <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#AC81CC\"/></Trigger>\n            <Trigger Property=\"IsSubmenuOpen\" Value=\"True\"><Setter TargetName=\"Cap\" Property=\"Margin\" Value=\"0,2,0,1\"/><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#9666BD\"/><Setter TargetName=\"Pill\" Property=\"Background\" Value=\"#EDDAFF\"/></Trigger>\n            <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter TargetName=\"Pill\" Property=\"Opacity\" Value=\".42\"/></Trigger>\n          </ControlTemplate.Triggers>\n        </ControlTemplate>\n      </Setter.Value>\n    </Setter>\n  </Style>\n</ResourceDictionary>";

	private System.Drawing.Point? _toolbarPinned;

	private System.Drawing.Point _toolbarDragPointer;

	private System.Drawing.Point _toolbarDragOffset;

	private bool _toolbarPress;

	private bool _toolbarMoving;

	private readonly Dictionary<string, System.Drawing.Point> _uiWindowPositions = new Dictionary<string, System.Drawing.Point>(StringComparer.Ordinal);

	private static readonly int[] UpPounceRegistration = new int[6] { 267, 243, 239, 272, 251, 239 };

	private const string UpPounceAtlas = "Doulong-Up-Jump-Frames.png";

	private static readonly (int X, int Y)[] PounceMouths = new(int, int)[6]
	{
		(266, 182),
		(249, 168),
		(238, 149),
		(270, 136),
		(253, 160),
		(237, 184)
	};

	private Frame?[]? _sadPounceFrames;

	private const string InviteAtlas = "Doulong-Yarn-Invite-Frames.png";

	private readonly YarnInvitationGate _yarnInvite = new YarnInvitationGate();

	private readonly Dictionary<(bool Wet, bool Right, bool Walking), Frame?[]> _yarnInviteFrames = new Dictionary<(bool, bool, bool), Frame?[]>();

	private bool _inviteMoving;

	private bool _inviteFacingRight;

	private long _inviteMoveAt;

	private long _inviteTick;

	private int _inviteFrame = -1;

	private readonly long _inviteBootDelay = Environment.TickCount64 + 8000;

	private readonly Canvas _inviteLayer = new Canvas
	{
		IsHitTestVisible = false,
		Visibility = Visibility.Collapsed
	};

	private readonly Ellipse _inviteRing = new Ellipse
	{
		IsHitTestVisible = false
	};

	private const double YarnX = 0.344;

	private const double YarnY = 0.648;

	private static readonly int[] InvitePoseAt = new int[6] { 160, 320, 510, 680, 840, 2147483647 };

	private YarnLaneCrossing? _inviteCrossing;

	private string? _invitePointerScreen;

	private long _invitePointerSince;

	private static readonly YarnWetPair[] HoldingWetEyes = new YarnWetPair[6]
	{
		new YarnWetPair(new System.Windows.Point(46.0, 126.0), new System.Windows.Point(95.0, 136.0)),
		new YarnWetPair(new System.Windows.Point(47.0, 130.0), new System.Windows.Point(89.0, 141.0)),
		new YarnWetPair(new System.Windows.Point(43.0, 115.0), new System.Windows.Point(91.0, 122.0)),
		new YarnWetPair(new System.Windows.Point(46.0, 99.0), new System.Windows.Point(93.0, 113.0)),
		new YarnWetPair(new System.Windows.Point(49.0, 93.0), new System.Windows.Point(94.0, 109.0)),
		new YarnWetPair(new System.Windows.Point(45.0, 100.0), new System.Windows.Point(106.0, 110.0))
	};

	private static readonly YarnWetPair[] WalkingWetEyes = new YarnWetPair[6]
	{
		new YarnWetPair(new System.Windows.Point(45.0, 102.0), new System.Windows.Point(89.0, 117.0)),
		new YarnWetPair(new System.Windows.Point(45.0, 102.0), new System.Windows.Point(88.0, 117.0)),
		new YarnWetPair(new System.Windows.Point(46.0, 104.0), new System.Windows.Point(88.0, 117.0)),
		new YarnWetPair(new System.Windows.Point(45.0, 108.0), new System.Windows.Point(89.0, 121.0)),
		new YarnWetPair(new System.Windows.Point(47.0, 105.0), new System.Windows.Point(93.0, 118.0)),
		new YarnWetPair(new System.Windows.Point(46.0, 105.0), new System.Windows.Point(92.0, 118.0))
	};

	private readonly System.Windows.Controls.Image _pet = new System.Windows.Controls.Image
	{
		Stretch = Stretch.Uniform
	};

	private readonly DispatcherTimer _timer = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromMilliseconds(32L)
	};

	private readonly Dictionary<string, Frame[]> _strips = new Dictionary<string, Frame[]>(StringComparer.Ordinal);

	private readonly System.Windows.Controls.MenuItem _roamToggle = new System.Windows.Controls.MenuItem
	{
		Header = "自动巡游",
		IsCheckable = true,
		IsChecked = true,
		StaysOpenOnClick = false
	};

	private readonly System.Windows.Controls.MenuItem _gazeToggle = new System.Windows.Controls.MenuItem
	{
		Header = "跟随鼠标视线",
		IsCheckable = true,
		IsChecked = true
	};

	private int? _gazeFrame;

	private string _state = "idle";

	private int _index;

	private long _frameUntil;

	private long _nextRoam = Environment.TickCount64 + 8000;

	private long _moveUntil;

	private int? _goalX;

	private Screen? _roamDestination;

	private int _roamDirection;

	private int _roamsUntilSwitch = 1;

	private Screen? _bridgeDestination;

	private int _bridgeEntryX;

	private int _lane;

	private WorkArea _laneScreen;

	private bool _laneProbeRecorded;

	private bool _dragging;

	private Screen? _dragScreen;

	private int _dragOffsetX;

	private long _nextAnchorCheck;

	private bool _anchorProbeRecorded;

	private readonly TranslateTransform _footShift = new TranslateTransform();

	private Frame? _renderedFrame;

	private Window? _sizeDialog;

	private int _sizePercent = PetSize.Read();

	private readonly System.Windows.Controls.ContextMenu _menu = new System.Windows.Controls.ContextMenu();

	private nint _handle;

	private const uint DesktopFixturePositionFlags = 528u;

	private readonly bool _shopSmoke;

	private Window? _feederEntity;

	private Window? _feederConfig;

	private Canvas? _feederCanvas;

	private FrameworkElement? _feederGate;

	private Window? _feederLanding;

	private static readonly Lazy<BitmapSource?> FeederBodyArt = new Lazy<BitmapSource>(() => ReadFeederArt("Doulong-Feeder-Body.png", 384));

	private static readonly Lazy<BitmapSource?> FeederPanelArt = new Lazy<BitmapSource>(() => ReadFeederArt("Doulong-Feeder-Pantry.png", 900));

	private UIElement? _feederStream;

	private FrameworkElement[] _feederDrops = Array.Empty<FrameworkElement>();

	private FrameworkElement? _feederGlyph;

	private TextBlock? _feederCount;

	private int _feederVisualFood = -1;

	private int _feederFood = -1;

	private long _feederStart;

	private long _feederRetry;

	private bool _feederPress;

	private bool _feederLeft;

	private string? _feederDockMonitor;

	private const int FeederEntityWidth = 76;

	private const int FeederEntityHeight = 79;

	private Action? _feederRefresh;

	private const int FeederPortY = 58;

	private Window? _workShift;

	private static readonly string[] WorkRows = new string[4] { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };

	private YarnFurnitureMode _yarnFurniture = YarnFurnitureMode.Legacy;

	private bool _yarnMouthPickup;

	private bool _yarnPlacementRequested;

	private bool _yarnSessionSuspended;

	private System.Drawing.Point? _yarnResumePoint;

	private long _yarnRestoreAfter;

	private int _yarnMouthDirection = -1;

	private Window? _yarnStorageZone;

	private Border? _yarnStorageOutline;

	private System.Windows.Controls.Image? _yarnStorageImage;

	private System.Drawing.Rectangle _yarnStorageBounds;

	private string? _yarnStorageDevice;

	private static BitmapSource[] SailorPondFrames;

	private static BitmapSource[] SailorHatPondFrames;

	private int _manualTravelOutingRevision;

	private long _travelAbortClickUntil;

	private static SolidColorBrush CapsuleInk => Tone(83, 51, 114);

	private static string DesktopToySave => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "desktop-toys.json");

	private bool TravelActive => (object)FarmCore().State.Travel?.Active != null;

	private bool GameQuietActive => _gameQuiet;

	private static string GamePreferenceFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "game-focus.v1.json");

	private bool OccupiedNestVisible
	{
		get
		{
			NestPhase nestPhase = _nestPhase;
			if ((uint)(nestPhase - 2) <= 2u)
			{
				return true;
			}
			return false;
		}
	}

	private bool ProactiveEventsEnabled => _activeEvents.Enabled;

	private static string EventPrefsPath => System.IO.Path.Combine(BookFolder, "proactive-events.v1.json");

	private static string TravelPhotoOutbox => System.IO.Path.Combine(BookFolder, "TravelPhotoOutbox");

	private static string TravelPhotoPrepOutbox => System.IO.Path.Combine(BookFolder, "TravelPhotoPrepOutbox");

	private static string TravelPhotoAlbumPath => System.IO.Path.Combine(BookFolder, "TravelCardPhotos");

	private bool WardrobeWearLocked => ActivityAway;

	private static string BubbleCursorPath => System.IO.Path.Combine(ChatterPath, "bubble-cursor.v1.json");

	private static string ManualScreenFolder => System.IO.Path.Combine(ChatterPath, "SnapshotOutbox");

	private bool ManualScreenPaired
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(_chatAccess))
			{
				System.Windows.Controls.MenuItem syncToggle = _syncToggle;
				if (syncToggle != null && syncToggle.IsChecked)
				{
					return !File.Exists(SyncPausePath);
				}
			}
			return false;
		}
	}

	private bool BowlEatingActive => _bowlVisit != BowlVisitPhase.None;

	private static string SyncPausePath => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "ChatPair", "bubble-sync-paused");

	private static string ChatterPath => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "ChatPair");

	private static string ChatterMasterFlag => System.IO.Path.Combine(ChatterPath, "proactive-app-category.enabled");

	internal bool StartWithManualGlance { get; init; }

	private static string ChatterChancePath => System.IO.Path.Combine(ChatterPath, "proactive-chance.txt");

	private DoulongCareClock CareClock
	{
		get
		{
			DoulongCareClock doulongCareClock = _careClock;
			if (doulongCareClock == null)
			{
				DoulongCareSave care = FarmCore().State.Care;
				doulongCareClock = (_careClock = new DoulongCareClock(((object)care != null && care.Valid) ? care : DoulongCareSave.Fresh));
			}
			return doulongCareClock;
		}
	}

	internal bool StartFarmProbe { get; init; }

	private bool FarmAway => _farmAway;

	private static string FarmAutoOff => System.IO.Path.Combine(BookFolder, "auto-farm.off");

	private static string FarmOutbox => System.IO.Path.Combine(ChatterPath, "FarmOutbox");

	private bool GamePlanBridgeAvailable
	{
		get
		{
			System.Windows.Controls.MenuItem? syncToggle = _syncToggle;
			if (syncToggle != null && syncToggle.IsChecked && !File.Exists(SyncPausePath))
			{
				return !string.IsNullOrWhiteSpace(_chatAccess);
			}
			return false;
		}
	}

	private long FoodBowlRevision { get; set; }

	private bool FoodBowlBeingDragged => _foodBowlPointerDown;

	private static string BowlPinFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "food-bowl-x.v1.json");

	private bool HasServedFood
	{
		get
		{
			DispatcherTimer milkPourClock = _milkPourClock;
			if (milkPourClock == null || !milkPourClock.IsEnabled)
			{
				return FarmCore().State.Bowl?.Valid ?? false;
			}
			return false;
		}
	}

	private bool FoodPlacementAvailable
	{
		get
		{
			if (_foodHeld < 0 && FarmCore().Ready)
			{
				return (object)FarmCore().State.Bowl == null;
			}
			return false;
		}
	}

	private static string GlanceFlag => System.IO.Path.Combine(ChatterPath, "creative-window-glance.enabled");

	private static string WideGlanceFlag => System.IO.Path.Combine(ChatterPath, "foreground-window-glance.enabled");

	private static string MemoFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "memos.v1.json");

	private bool NestActive => _nestPhase != NestPhase.Awake;

	private static string NestHomeFile => System.IO.Path.ChangeExtension(NestPositionFile, "home.v2.json");

	private static string NestPositionFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "nest-x.v1");

	private static string NestAutoOff => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "auto-energy-rest.off");

	private bool EmptyNestWanted
	{
		get
		{
			if ((uint)_nestPhase <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	internal bool TestNotebookDelivery { get; init; }

	private static string BookFolder => _isolatedSmokeData ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity");

	private static string ReminderOutbox => System.IO.Path.Combine(ChatterPath, "ReminderOutbox");

	private double PlayBallSize => Math.Clamp(base.ActualWidth * 0.205, 16.0, 42.0);

	private bool PondAway => _pondAway;

	private bool ActivityAway
	{
		get
		{
			if (!FarmAway)
			{
				if (!PondAway && !TravelActive)
				{
					return WorkShiftOpen || _friendVisitAway;
				}
				return true;
			}
			return true;
		}
	}

	private static string PondAutoOff => System.IO.Path.Combine(BookFolder, "auto-pond.off");

	private static string PondOutbox => System.IO.Path.Combine(ChatterPath, "PondOutbox");

	private static string ReplyMediaPath => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "ChatPair", "ReplyMedia");

	private double PaintedYarnX
	{
		get
		{
			if (_inviteFrame < 12)
			{
				return 0.344;
			}
			return 0.29;
		}
	}

	private bool IsFeederPlaced
	{
		get
		{
			if (ToyShopOwns("feeder"))
			{
				return FarmCore().Feeder.Placed;
			}
			return false;
		}
	}

	private bool WorkShiftOpen => _workShift != null;

	private static string YarnStateFile => System.IO.Path.Combine(BookFolder, "desktop-yarn.v1");

	private bool IsYarnFurniturePlaced
	{
		get
		{
			YarnFurnitureMode yarnFurniture = _yarnFurniture;
			if (yarnFurniture == YarnFurnitureMode.Ready || yarnFurniture == YarnFurnitureMode.Mouth)
			{
				return true;
			}
			return false;
		}
	}

	private bool YarnFurnitureReady => _yarnFurniture == YarnFurnitureMode.Ready;

	private bool YarnFurnitureStored => _yarnFurniture == YarnFurnitureMode.Stored;

	private bool YarnCarryMouth => _yarnFurniture == YarnFurnitureMode.Mouth;

	private bool YarnOwnsPlayVisual
	{
		get
		{
			Game play = _play;
			bool playingOrCelebrating = (uint)(play - 2) <= 1u;
			return ThinkingPlayback.YarnTakesPriority(playingOrCelebrating, _yarnInvite.Active, _yarnInvite.Pressed, YarnCarryMouth);
		}
	}

	internal static int CheckBonusGames()
	{
		if (CheckGameMapArt() != 0 || CapsuleMachineSprite.Value == null || CapsuleSprites.Value.Count((BitmapSource i) => i != null) != 12)
		{
			return 241;
		}
		if (new[] { "sailor-hat", "moon-laurel-v1", "postman-v1", "wizard-v3" }.Any(key => StageBridge.Allowed(key) != key || StageBridge.WardrobePreview(key, ReadWardrobeArt(key)) is not BitmapSource art || art.PixelWidth < 24 || art.PixelHeight < 24))
		{
			return 250;
		}
		ScratchCoating scratchCoating = new ScratchCoating(408, 152);
		WriteableBitmap writeableBitmap = new WriteableBitmap(408, 152, 96.0, 96.0, PixelFormats.Bgra32, null);
		writeableBitmap.WritePixels(new Int32Rect(0, 0, 408, 152), scratchCoating.Pixels, 1632, 0);
		int num = 0;
		for (int num2 = 11; num2 < 152; num2 += 21)
		{
			if (scratchCoating.Enough)
			{
				break;
			}
			var (num3, num4, width, height) = scratchCoating.Erase(5.0, num2, 401.0, num2, 15.0);
			if (scratchCoating.Cleared <= num)
			{
				return 242;
			}
			writeableBitmap.WritePixels(new Int32Rect(num3, num4, width, height), scratchCoating.Pixels, 1632, num3, num4);
			num = scratchCoating.Cleared;
		}
		byte[] array = new byte[4];
		writeableBitmap.CopyPixels(new Int32Rect(100, 50, 1, 1), array, 4, 0);
		if (!scratchCoating.Enough || array[3] != 0)
		{
			return 243;
		}
		int[] array2 = new int[3] { 22, 35, 50 };
		double num5 = 0.0;
		ScratchTier[] tiers = DoulongScratchOdds.Tiers;
		int num6 = 0;
		while (num6 < tiers.Length)
		{
			ScratchTier tier = tiers[num6];
			int[] source = (from i in Enumerable.Range(0, 100)
				select DoulongScratchOdds.Prize(tier, i)).ToArray();
			double num7 = (double)source.Sum() / (100.0 * (double)tier.Price);
			if (!(num7 >= 1.0) && !(num7 <= num5) && source.Distinct().Count() == 5 && source.Count((int i) => i >= tier.Price) == array2[tier.Index - 1] && tier.BreakEvenPercent == array2[tier.Index - 1])
			{
				ScratchTier? scratchTier = DoulongScratchOdds.Find(tier.Index, 0);
				if ((object)scratchTier != null && scratchTier.BreakEvenPercent == 22)
				{
					num5 = num7;
					num6++;
					continue;
				}
			}
			return 244;
		}
		ScratchCardSave scratchCardSave = JsonSerializer.Deserialize<ScratchCardSave>("{\"Id\":\"ab618bf2-b614-4c71-9ba1-8cc8f7b12030\",\"Prize\":95,\"Tier\":3}");
		if ((object)scratchCardSave == null || scratchCardSave.OddsVersion != 0 || !ScratchCardSave.Valid(scratchCardSave))
		{
			return 237;
		}
		string text = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Doulong-Bonus-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		try
		{
			string file = System.IO.Path.Combine(text, "private-fixture.json");
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(file);
			if (!doulongFarmCore.SavePond(new PondSave(new PondCast[1]), 2485))
			{
				num6 = 245;
			}
			else
			{
				int num8 = 0;
				while (true)
				{
					string message;
					if (num8 < 6)
					{
						if (!doulongFarmCore.TryDrawCapsules(1, new Random(42), out CapsuleDrop[] drops, out message) || drops.Length != 1)
						{
							num6 = 246;
							break;
						}
						num8++;
						continue;
					}
					string key = doulongFarmCore.Wardrobe.Shards.Single().Key;
					WardrobeSlot slot = OutfitCatalog.Find(key).Slot;
					if (doulongFarmCore.State.Coins != 2200 || doulongFarmCore.Wardrobe.Shards[key] != 6 || !doulongFarmCore.TryRedeemOutfit(key, out message) || !doulongFarmCore.TryEquipOutfit(slot, key, out message) || !doulongFarmCore.BuyScratchCard(2, out message))
					{
						num6 = 247;
						break;
					}
					ScratchCardSave scratchCard = doulongFarmCore.State.ScratchCard;
					doulongFarmCore = new DoulongFarmCore(file);
					num6 = ((doulongFarmCore.Ready && doulongFarmCore.State.Coins == 2175 && !(doulongFarmCore.State.ScratchCard != scratchCard) && !(((slot == WardrobeSlot.Head) ? doulongFarmCore.Wardrobe.Head : doulongFarmCore.Wardrobe.Body) != key) && !doulongFarmCore.Wardrobe.Shards.ContainsKey(key) && !doulongFarmCore.BuyScratchCard(1, out message)) ? ((!doulongFarmCore.FinishScratchCard(scratchCard.Id, out message) || doulongFarmCore.State.Coins != 2175 + scratchCard.Prize || doulongFarmCore.FinishScratchCard(scratchCard.Id, out message) || !doulongFarmCore.State.ScratchCard.Paid) ? 249 : 0) : 248);
					break;
				}
			}
		}
		finally
		{
			Directory.Delete(text, recursive: true);
		}
		return num6;
	}

	private static BitmapSource?[] LoadCapsuleSprites()
	{
		BitmapSource[] array = new BitmapSource[12];
		BitmapSource bitmapSource = FarmReadArt("Doulong-Capsule-Collectibles.png");
		bool flag = bitmapSource == null;
		if (!flag)
		{
			int pixelWidth = bitmapSource.PixelWidth;
			bool flag2 = ((pixelWidth < 160 || pixelWidth > 8192) ? true : false);
			flag = flag2;
		}
		bool flag3 = flag;
		if (!flag3)
		{
			int pixelWidth = bitmapSource.PixelHeight;
			bool flag2 = ((pixelWidth < 120 || pixelWidth > 8192) ? true : false);
			flag3 = flag2;
		}
		if (flag3)
		{
			return array;
		}
		for (int i = 0; i < array.Length; i++)
		{
			int num = i % 4 * bitmapSource.PixelWidth / 4;
			int num2 = i / 4 * bitmapSource.PixelHeight / 3;
			int width = (i % 4 + 1) * bitmapSource.PixelWidth / 4 - num;
			int height = (i / 4 + 1) * bitmapSource.PixelHeight / 3 - num2;
			CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapSource, new Int32Rect(num, num2, width, height));
			croppedBitmap.Freeze();
			array[i] = croppedBitmap;
		}
		return array;
	}

	private static SolidColorBrush CapsuleTint(CapsuleTier tier)
	{
		return tier switch
		{
			CapsuleTier.Common => Tone(239, 223, 249), 
			CapsuleTier.Rare => Tone(218, 231, byte.MaxValue), 
			_ => Tone(byte.MaxValue, 225, 163), 
		};
	}

	private static FrameworkElement CapsuleArt(CapsuleCollectible item, double size, bool known = true)
	{
		if (known)
		{
			BitmapSource bitmapSource = CapsuleSprites.Value[item.Tile];
			if (bitmapSource != null)
			{
				System.Windows.Controls.Image obj = new System.Windows.Controls.Image
				{
					Source = bitmapSource,
					Width = size,
					Height = size,
					Stretch = Stretch.Uniform,
					IsHitTestVisible = false
				};
				RenderOptions.SetBitmapScalingMode(obj, BitmapScalingMode.HighQuality);
				return obj;
			}
		}
		return new TextBlock
		{
			Text = (known ? item.Glyph : "?"),
			FontSize = size * 0.68,
			Width = size,
			Height = size,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			TextAlignment = TextAlignment.Center,
			Foreground = CapsuleInk,
			IsHitTestVisible = false
		};
	}

	private Window CapsuleWindow(string title, double width, double maxHeight, out StackPanel body, out TextBlock wallet, string slot)
	{
		Window window = new Window
		{
			Title = title,
			Width = width,
			MaxHeight = maxHeight,
			SizeToContent = SizeToContent.Height,
			Owner = this,
			WindowStyle = WindowStyle.None,
			AllowsTransparency = true,
			ResizeMode = ResizeMode.NoResize,
			Background = System.Windows.Media.Brushes.Transparent,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI Emoji")
		};
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(15.0, 10.0, 15.0, 12.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true
		};
		System.Windows.Controls.Button close = TravelCandyButton("×");
		close.IsCancel = true;
		close.Margin = new Thickness(5.0, 0.0, 0.0, 0.0);
		close.Click += delegate
		{
			window.Close();
		};
		DockPanel.SetDock(close, Dock.Right);
		dockPanel.Children.Add(close);
		wallet = BookText("", 13.0, CapsuleInk, strong: true);
		wallet.VerticalAlignment = VerticalAlignment.Center;
		DockPanel.SetDock(wallet, Dock.Right);
		dockPanel.Children.Add(wallet);
		TextBlock textBlock = BookText(title, 24.0, CapsuleInk, strong: true);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		dockPanel.Children.Add(textBlock);
		stackPanel.Children.Add(dockPanel);
		UseDragHeader(window, dockPanel, slot, () => close.IsMouseOver);
		body = new StackPanel
		{
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(new ScrollViewer
		{
			Content = body,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			MaxHeight = maxHeight - 81.0
		});
		window.Content = new Border
		{
			CornerRadius = new CornerRadius(20.0),
			BorderBrush = Tone(199, 174, 229),
			BorderThickness = new Thickness(1.6),
			Background = new System.Windows.Media.LinearGradientBrush(Tone(byte.MaxValue, 250, 241).Color, Tone(234, 216, 249).Color, 90.0),
			Child = stackPanel
		};
		window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				window.Close();
			}
		};
		return window;
	}

	private void ShowCapsuleMachine()
	{
		Window capsuleMachineWindow = _capsuleMachineWindow;
		if (capsuleMachineWindow != null)
		{
			capsuleMachineWindow.Activate();
			return;
		}
		StackPanel body;
		TextBlock wallet;
		Window window = (_capsuleMachineWindow = CapsuleWindow("豆龙扭蛋机", 570.0, 690.0, out body, out wallet, "capsule-machine"));
		System.Windows.Controls.Button button = TravelCandyButton("收藏册");
		button.Click += delegate
		{
			ShowCapsuleCollection();
		};
		System.Windows.Controls.Button button2 = TravelCandyButton("衣柜");
		button2.Click += delegate
		{
			OpenDoulongWardrobe();
		};
		Grid grid = new Grid
		{
			Height = 174.0,
			Margin = new Thickness(0.0, 1.0, 0.0, 8.0),
			ClipToBounds = true
		};
		grid.Children.Add(new Border
		{
			Background = new System.Windows.Media.LinearGradientBrush(Tone(242, 224, 254).Color, Tone(byte.MaxValue, 248, 218).Color, 25.0),
			CornerRadius = new CornerRadius(18.0),
			BorderThickness = new Thickness(1.0),
			BorderBrush = Tone(219, 193, 233)
		});
		BitmapSource value = CapsuleMachineSprite.Value;
		if (value != null)
		{
			grid.Children.Add(new System.Windows.Controls.Image
			{
				Source = value,
				Height = 167.0,
				Width = 185.0,
				Stretch = Stretch.Uniform,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				IsHitTestVisible = false
			});
		}
		else
		{
			Canvas canvas = new Canvas
			{
				Width = 126.0,
				Height = 146.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				IsHitTestVisible = false
			};
			Ellipse element = new Ellipse
			{
				Width = 100.0,
				Height = 90.0,
				Fill = Tone(247, 238, byte.MaxValue),
				Stroke = Tone(178, 144, 220),
				StrokeThickness = 4.0
			};
			Canvas.SetLeft(element, 13.0);
			canvas.Children.Add(element);
			for (int num = 0; num < 6; num++)
			{
				Ellipse element2 = new Ellipse
				{
					Width = 23.0,
					Height = 23.0,
					Fill = CapsuleTint((CapsuleTier)(num % 3)),
					Stroke = Tone(192, 168, 214),
					StrokeThickness = 1.0
				};
				Canvas.SetLeft(element2, 29 + num % 3 * 23);
				Canvas.SetTop(element2, 28 + num / 3 * 18);
				canvas.Children.Add(element2);
			}
			Border element3 = new Border
			{
				Width = 106.0,
				Height = 61.0,
				Background = Tone(195, 150, 224),
				CornerRadius = new CornerRadius(13.0),
				BorderBrush = Tone(145, 109, 184),
				BorderThickness = new Thickness(2.0)
			};
			Canvas.SetLeft(element3, 10.0);
			Canvas.SetTop(element3, 78.0);
			canvas.Children.Add(element3);
			TextBlock element4 = new TextBlock
			{
				Text = "✦",
				FontSize = 33.0,
				Foreground = System.Windows.Media.Brushes.White
			};
			Canvas.SetLeft(element4, 48.0);
			Canvas.SetTop(element4, 84.0);
			canvas.Children.Add(element4);
			grid.Children.Add(canvas);
		}
		Grid capsule = new Grid
		{
			Width = 58.0,
			Height = 59.0,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			Margin = new Thickness(250.0, 40.0, 0.0, 0.0),
			Opacity = 0.0,
			IsHitTestVisible = false,
			RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
		};
		RotateTransform turn = new RotateTransform();
		TranslateTransform floatY = new TranslateTransform();
		TransformGroup transformGroup = new TransformGroup();
		transformGroup.Children.Add(turn);
		transformGroup.Children.Add(floatY);
		capsule.RenderTransform = transformGroup;
		capsule.Children.Add(new Ellipse
		{
			Fill = new System.Windows.Media.LinearGradientBrush(Tone(byte.MaxValue, 250, 242).Color, Tone(191, 150, 239).Color, 70.0),
			Stroke = Tone(143, 105, 192),
			StrokeThickness = 2.0
		});
		capsule.Children.Add(new Border
		{
			Height = 3.0,
			Background = Tone(174, 120, 209),
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(4.0, 0.0, 4.0, 0.0)
		});
		TextBlock textBlock = BookText("✦", 23.0, CapsuleInk, strong: true);
		textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		capsule.Children.Add(textBlock);
		grid.Children.Add(capsule);
		body.Children.Add(grid);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center
		};
		System.Windows.Controls.Button one = TravelCandyButton("扭 1 次 · 50 金币", primary: true);
		System.Windows.Controls.Button ten = TravelCandyButton("扭 10 次 · 450 金币");
		stackPanel.Children.Add(one);
		stackPanel.Children.Add(ten);
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(button2);
		body.Children.Add(stackPanel);
		TextBlock textBlock2 = BookText("仅用游戏金币。卡片普通 70% · 稀有 24% · 特别 6%。凑满 6 枚同款套装碎片，在衣柜兑换整套。", 12.0, CapsuleInk);
		textBlock2.TextWrapping = TextWrapping.Wrap;
		textBlock2.Margin = new Thickness(4.0, 8.0, 4.0, 5.0);
		body.Children.Add(textBlock2);
		TextBlock status = BookText("", 13.0, CapsuleInk, strong: true);
		status.Margin = new Thickness(4.0, 1.0, 4.0, 4.0);
		status.TextWrapping = TextWrapping.Wrap;
		body.Children.Add(status);
		UniformGrid results = new UniformGrid
		{
			Columns = 5
		};
		body.Children.Add(results);
		bool spinning = false;
		DispatcherTimer reveal = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(720L)
		};
		CapsuleDrop[] pending = Array.Empty<CapsuleDrop>();
		one.Click += delegate
		{
			Turn(1);
		};
		ten.Click += delegate
		{
			Turn(10);
		};
		reveal.Tick += delegate
		{
			reveal.Stop();
			spinning = false;
			capsule.Opacity = 0.35;
			ShowResults(pending);
			Refresh();
			status.Text = $"新收藏 {pending.Count((CapsuleDrop d) => !d.Duplicate)} 件 · 套装碎片 ＋{pending.Count((CapsuleDrop d) => d.OutfitShardStored)} · 星星碎片 ＋{pending.Sum((CapsuleDrop d) => d.Fragments)}";
		};
		DispatcherTimer refreshClock = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		refreshClock.Tick += delegate
		{
			Refresh();
		};
		window.Closed += delegate
		{
			reveal.Stop();
			refreshClock.Stop();
			_capsuleMachineWindow = null;
		};
		CapsuleDrop[] last = FarmCore().CapsuleCollection.Last;
		if (last != null)
		{
			status.Text = "上次扭蛋";
			ShowResults(last);
		}
		Refresh();
		window.Show();
		refreshClock.Start();
		void Refresh()
		{
			DoulongFarmCore doulongFarmCore = FarmCore();
			wallet.Text = $"{doulongFarmCore.State.Coins} 金币";
			one.IsEnabled = !spinning && doulongFarmCore.Ready && doulongFarmCore.State.Coins >= 50;
			ten.IsEnabled = !spinning && doulongFarmCore.Ready && doulongFarmCore.State.Coins >= 450;
			one.ToolTip = ((doulongFarmCore.State.Coins < 50) ? "还差一点游戏金币。" : null);
			ten.ToolTip = ((doulongFarmCore.State.Coins < 450) ? "还差一点游戏金币。" : null);
		}
		void ShowResults(CapsuleDrop[] drops)
		{
			results.Children.Clear();
			foreach (CapsuleDrop capsuleDrop in drops)
			{
				CapsuleCollectible capsuleCollectible = CapsuleCatalog.Find(capsuleDrop.Key);
				if ((object)capsuleCollectible != null)
				{
					StackPanel stackPanel2 = new StackPanel
					{
						Margin = new Thickness(4.0, 2.0, 4.0, 4.0)
					};
					stackPanel2.Children.Add(CapsuleArt(capsuleCollectible, 47.0));
					TextBlock textBlock3 = BookText(capsuleCollectible.Name, 11.0, CapsuleInk, strong: true);
					textBlock3.TextAlignment = TextAlignment.Center;
					textBlock3.TextWrapping = TextWrapping.Wrap;
					stackPanel2.Children.Add(textBlock3);
					TextBlock textBlock4 = BookText(capsuleDrop.Duplicate ? StageBridge.ResultDuplicateLabel(capsuleDrop) : ("新收藏 · " + CapsuleCatalog.TierName(capsuleCollectible.Tier)), 9.0, CapsuleInk);
					textBlock4.TextAlignment = TextAlignment.Center;
					textBlock4.TextWrapping = TextWrapping.Wrap;
					stackPanel2.Children.Add(textBlock4);
					OutfitItem outfitItem = OutfitCatalog.Find(capsuleDrop.OutfitShard);
					if ((object)outfitItem != null)
					{
						TextBlock textBlock5 = BookText(capsuleDrop.OutfitShardStored ? (outfitItem.Name + " · 碎片 ＋1") : (outfitItem.Name + "重复 · 转星星"), 9.0, CapsuleInk);
						textBlock5.TextAlignment = TextAlignment.Center;
						textBlock5.TextWrapping = TextWrapping.Wrap;
						stackPanel2.Children.Add(textBlock5);
					}
					results.Children.Add(new Border
					{
						Margin = new Thickness(2.0),
						CornerRadius = new CornerRadius(8.0),
						Background = CapsuleTint(capsuleCollectible.Tier),
						Child = stackPanel2
					});
				}
			}
		}
		void Turn(int count)
		{
			if (!spinning)
			{
				if (!FarmCore().TryDrawCapsules(count, Random.Shared, out pending, out string message))
				{
					status.Text = message;
					Refresh();
				}
				else
				{
					spinning = true;
					Refresh();
					results.Children.Clear();
					status.Text = "转动摇柄，扭蛋掉出来啦…";
					_capsuleCollectionRedraw?.Invoke();
					capsule.Opacity = 1.0;
					turn.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-150.0, 16.0, TimeSpan.FromMilliseconds(650L)));
					floatY.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-67.0, 4.0, TimeSpan.FromMilliseconds(640L))
					{
						EasingFunction = new BounceEase
						{
							Bounces = 2,
							Bounciness = 3.0,
							EasingMode = EasingMode.EaseOut
						}
					});
					reveal.Start();
				}
			}
		}
	}

	private void ShowCapsuleCollection()
	{
		Window capsuleCollectionWindow = _capsuleCollectionWindow;
		if (capsuleCollectionWindow != null)
		{
			capsuleCollectionWindow.Activate();
			return;
		}
		StackPanel body;
		TextBlock wallet;
		Window window = (_capsuleCollectionWindow = CapsuleWindow("扭蛋收藏册", 630.0, 670.0, out body, out wallet, "capsule-collection"));
		TextBlock textBlock = BookText("重复卡会叠加。集齐 12 种卡可各消耗 1 张，兑换 450 游戏金币；多余卡保留。已有星星碎片仍可补缺卡。", 13.0, CapsuleInk);
		textBlock.TextWrapping = TextWrapping.Wrap;
		textBlock.Margin = new Thickness(4.0, 0.0, 4.0, 7.0);
		body.Children.Add(textBlock);
		TextBlock message = BookText("", 13.0, CapsuleInk, strong: true);
		message.Margin = new Thickness(4.0, 0.0, 4.0, 6.0);
		body.Children.Add(message);
		UniformGrid tiles = new UniformGrid
		{
			Columns = 4
		};
		body.Children.Add(tiles);
		_capsuleCollectionRedraw = Redraw;
		StageBridge.AddCardSetButton(body, message, this);
		window.Closed += delegate
		{
			_capsuleCollectionWindow = null;
			_capsuleCollectionRedraw = null;
		};
		Redraw();
		window.Show();
		void Redraw()
		{
			DoulongFarmCore farm = FarmCore();
			CapsuleSave capsuleCollection = farm.CapsuleCollection;
			wallet.Text = $"✦ {capsuleCollection.Fragments} 碎片 · {capsuleCollection.Owned.Length}/{CapsuleCatalog.Items.Length}";
			tiles.Children.Clear();
			CapsuleCollectible[] items = CapsuleCatalog.Items;
			foreach (CapsuleCollectible item in items)
			{
				bool flag = capsuleCollection.Owned.Contains<string>(item.Key, StringComparer.Ordinal);
				int num = CapsuleCatalog.RedeemCost(item.Tier);
				StackPanel stackPanel = new StackPanel
				{
					Margin = new Thickness(5.0),
					MinHeight = 117.0
				};
				stackPanel.Children.Add(CapsuleArt(item, 47.0, flag));
				TextBlock textBlock2 = BookText(item.Name, 12.0, CapsuleInk, strong: true);
				textBlock2.TextAlignment = TextAlignment.Center;
				stackPanel.Children.Add(textBlock2);
				TextBlock textBlock3 = BookText(CapsuleCatalog.TierName(item.Tier), 10.0, CapsuleInk);
				textBlock3.TextAlignment = TextAlignment.Center;
				stackPanel.Children.Add(textBlock3);
				System.Windows.Controls.Button button = TravelCandyButton(flag ? StageBridge.CardCountLabel(capsuleCollection, item.Key) : $"兑换 · {num} ✦");
				button.Margin = new Thickness(2.0, 3.0, 2.0, 0.0);
				button.IsEnabled = !flag && farm.Ready && capsuleCollection.Fragments >= num;
				button.Click += delegate
				{
					farm.TryRedeemCapsule(item.Key, out string message2);
					message.Text = message2;
					Redraw();
				};
				stackPanel.Children.Add(button);
				tiles.Children.Add(new Border
				{
					Margin = new Thickness(3.0),
					CornerRadius = new CornerRadius(11.0),
					Background = CapsuleTint(item.Tier),
					Child = stackPanel
				});
			}
		}
	}

	private static BitmapSource?[] LoadProduceIcons()
	{
		BitmapSource[] array = new BitmapSource[3];
		BitmapSource bitmapSource = FarmReadArt("Doulong-Crop-Produce.png");
		if (bitmapSource == null || bitmapSource.PixelHeight < 64 || bitmapSource.PixelWidth != bitmapSource.PixelHeight * 3)
		{
			return array;
		}
		int pixelHeight = bitmapSource.PixelHeight;
		for (int i = 0; i < 3; i++)
		{
			CroppedBitmap source = new CroppedBitmap(bitmapSource, new Int32Rect(pixelHeight * i, 0, pixelHeight, pixelHeight));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
			int num = pixelHeight * 4;
			byte[] array2 = new byte[num * pixelHeight];
			formatConvertedBitmap.CopyPixels(array2, num, 0);
			int num2 = pixelHeight;
			int num3 = pixelHeight;
			int num4 = -1;
			int num5 = -1;
			for (int j = 0; j < pixelHeight; j++)
			{
				for (int k = 0; k < pixelHeight; k++)
				{
					if (array2[j * num + k * 4 + 3] >= 96)
					{
						num2 = Math.Min(num2, k);
						num3 = Math.Min(num3, j);
						num4 = Math.Max(num4, k);
						num5 = Math.Max(num5, j);
					}
				}
			}
			if (num4 >= num2 && num5 >= num3)
			{
				int num6 = Math.Max(4, pixelHeight / 28);
				num2 = Math.Max(0, num2 - num6);
				num3 = Math.Max(0, num3 - num6);
				num4 = Math.Min(pixelHeight - 1, num4 + num6);
				num5 = Math.Min(pixelHeight - 1, num5 + num6);
				CroppedBitmap croppedBitmap = new CroppedBitmap(source, new Int32Rect(num2, num3, num4 - num2 + 1, num5 - num3 + 1));
				croppedBitmap.Freeze();
				array[i] = croppedBitmap;
			}
		}
		return array;
	}

	private static BitmapSource? CropProduceSprite(string? key)
	{
		return key switch
		{
			"carrot" => ProduceIcons.Value[0], 
			"strawberry" => ProduceIcons.Value[1], 
			"sunflower" => ProduceIcons.Value[2], 
			_ => ExtraCropTile(key, 3), 
		};
	}

	private static FrameworkElement CropProduceVisual(string? key, double width, double height)
	{
		BitmapSource bitmapSource = CropProduceSprite(key);
		if (bitmapSource != null)
		{
			System.Windows.Controls.Image obj = new System.Windows.Controls.Image
			{
				Source = bitmapSource,
				Width = width,
				Height = height,
				Stretch = Stretch.Uniform,
				IsHitTestVisible = false
			};
			RenderOptions.SetBitmapScalingMode(obj, BitmapScalingMode.HighQuality);
			return obj;
		}
		if (key == "sunflower")
		{
			return new System.Windows.Shapes.Path
			{
				Width = width,
				Height = height,
				Stretch = Stretch.Uniform,
				IsHitTestVisible = false,
				Stroke = Tone(79, 65, 65),
				StrokeThickness = 1.08,
				Fill = Tone(190, 163, 146),
				Data = Geometry.Parse("M6,22 C1,11 8,3 13,5 C19,11 13,21 8,25 Z M14,26 C13,15 21,8 25,10 C28,15 24,24 18,28 Z M8,21 L12,8 M17,25 L24,13")
			};
		}
		return new TextBlock
		{
			Text = (DoulongFarmCore.Crop(key)?.Glyph ?? "\ud83e\udd55"),
			FontSize = Math.Min(width, height) * 0.67,
			Width = width,
			Height = height,
			TextAlignment = TextAlignment.Center,
			IsHitTestVisible = false
		};
	}

	internal static int CheckCropProduce()
	{
		HashSet<string> hashSet = new HashSet<string>();
		FarmCrop[] crops = DoulongFarmCore.Crops;
		foreach (FarmCrop farmCrop in crops)
		{
			if (ExtraCropRow(farmCrop.Key) < 0 || FarmReadArt("Doulong-Extra-Crops.png") != null)
			{
				BitmapSource bitmapSource = CropProduceSprite(farmCrop.Key);
				if (bitmapSource == null || !bitmapSource.IsFrozen || bitmapSource.PixelWidth < 20 || bitmapSource.PixelHeight < 20)
				{
					return 241;
				}
				FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(bitmapSource, PixelFormats.Bgra32, null, 0.0);
				int num = bitmapSource.PixelWidth * 4;
				byte[] array = new byte[num * bitmapSource.PixelHeight];
				formatConvertedBitmap.CopyPixels(array, num, 0);
				if (!hashSet.Add(Convert.ToHexString(SHA256.HashData(array))))
				{
					return 242;
				}
			}
		}
		int i = hashSet.Count;
		bool flag = ((i == 3 || i == 5) ? true : false);
		if (!flag || !(DoulongFarmCore.Crop("sunflower")?.ProductName == "瓜子") || !(DoulongFarmCore.Crop("corn")?.ProductName == "玉米穗"))
		{
			return 243;
		}
		return 0;
	}

	private void QueueDailyCompletion(Guid id, string? marker)
	{
		if (DailyCompletionEnvelope.Valid(marker, id) && !string.IsNullOrWhiteSpace(_chatAccess))
		{
			if (!string.Equals(_dailyCompletionBinding, _chatAccess, StringComparison.Ordinal))
			{
				_dailyCompletionQueue.Clear();
				_dailyCompletionBinding = _chatAccess;
			}
			if (_dailyCompletionQueue.Count < 128)
			{
				_dailyCompletionQueue.Enqueue(new FinishedDailyActivity(id, marker));
				TickDailyCompletionEvents();
			}
		}
	}

	private async void TickDailyCompletionEvents()
	{
		if (_dailyCompletionSending != null || _dailyCompletionQueue.Count == 0)
		{
			return;
		}
		if (!string.Equals(_dailyCompletionBinding, _chatAccess, StringComparison.Ordinal))
		{
			_dailyCompletionQueue.Clear();
			_dailyCompletionBinding = null;
			return;
		}
		long tickCount = Environment.TickCount64;
		if (tickCount < _dailyCompletionAfter || GameQuietActive)
		{
			return;
		}
		System.Windows.Controls.MenuItem? syncToggle = _syncToggle;
		if (syncToggle == null || !syncToggle.IsChecked || File.Exists(SyncPausePath) || _submitGate.IsBusy || _travelMediaSubmit != null)
		{
			return;
		}
		FinishedDailyActivity item = _dailyCompletionQueue.Peek();
		CancellationTokenSource run = (_dailyCompletionSending = new CancellationTokenSource(TimeSpan.FromSeconds(15L)));
		_dailyCompletionAfter = tickCount + 15000;
		try
		{
			using HttpResponseMessage httpResponseMessage = await ChatSubmit(_dailyCompletionBinding, item.Id, item.Marker, run.Token);
			int statusCode = (int)httpResponseMessage.StatusCode;
			bool flag = httpResponseMessage.IsSuccessStatusCode || httpResponseMessage.StatusCode == HttpStatusCode.Conflict;
			if (!flag)
			{
				bool flag2 = statusCode >= 400 && statusCode < 500;
				if (flag2)
				{
					bool flag3;
					switch (statusCode)
					{
					case 401:
					case 403:
					case 408:
					case 429:
						flag3 = true;
						break;
					default:
						flag3 = false;
						break;
					}
					flag2 = !flag3;
				}
				flag = flag2;
			}
			if (flag && _dailyCompletionQueue.TryPeek(out FinishedDailyActivity result) && (object)item == result)
			{
				_dailyCompletionQueue.Dequeue();
			}
			if ((statusCode == 401 || statusCode == 403 || statusCode == 429) ? true : false)
			{
				_dailyCompletionAfter = Environment.TickCount64 + 300000;
			}
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is OperationCanceledException || ex is InvalidOperationException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			if (_dailyCompletionSending == run)
			{
				_dailyCompletionSending = null;
			}
			run.Dispose();
		}
	}

	private void StopDailyCompletionEvents()
	{
		_dailyCompletionQueue.Clear();
		_dailyCompletionBinding = null;
		_dailyCompletionSending?.Cancel();
	}

	internal static int CheckDailyCompletionEvents()
	{
		return DailyCompletionEnvelope.Check();
	}

	private static BitmapSource[]? DailyFrames(DailyActivityOffer item)
	{
		if (DailyArt.TryGetValue(item.Key, out BitmapSource[] value))
		{
			return value;
		}
		BitmapSource[] array = null;
		try
		{
			using FileStream bitmapStream = File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", item.ArtFile));
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			if (bitmapFrame.PixelWidth == 1152 && bitmapFrame.PixelHeight == 240)
			{
				array = new BitmapSource[4];
				for (int i = 0; i < 4; i++)
				{
					CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(i * 288, 0, 288, 240));
					if ((double)AlphaBottom(croppedBitmap) < 76.8)
					{
						array = null;
						break;
					}
					croppedBitmap.Freeze();
					array[i] = croppedBitmap;
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is InvalidDataException || ex is FileFormatException) ? 1 : 0) != 0)
		{
		}
		if (array != null)
		{
			DailyGround[item.Key] = Array.ConvertAll(array, (BitmapSource f) => AlphaBottom(f)).Max();
		}
		DailyArt[item.Key] = array;
		return array;
	}

	private bool DailyPetReady()
	{
		if (base.IsVisible && !IsDailyActivityPlaying && !ActivityAway && !NestActive && !BowlEatingActive && !GameQuietActive && _state != "dizzy" && !_dragging && !_playingBody && _play == Game.None && _desktopToyActive == null && !_farmVisitPending && !_pondVisitPending && !_petClicks.IsPressed)
		{
			Window? sizeDialog = _sizeDialog;
			if (sizeDialog == null || !sizeDialog.IsVisible)
			{
				Window? foodCursorWindow = _foodCursorWindow;
				if (foodCursorWindow == null)
				{
					return true;
				}
				return !foodCursorWindow.IsVisible;
			}
		}
		return false;
	}

	private void BeginDailyCharacters(long now)
	{
		if (_yarnInvite.Active)
		{
			FinishYarnInvite(now, 30000);
		}
		EndRoam(now);
		_petBeforeDaily = _pet.Visibility;
		_pet.Visibility = Visibility.Hidden;
		TextBlock careRef = _careRef;
		Visibility visibility = (_careIcon.Visibility = Visibility.Collapsed);
		careRef.Visibility = visibility;
		_careDraw = -1;
		IsDailyActivityPlaying = true;
	}

	private void EndDailyCharacters(long now)
	{
		if (IsDailyActivityPlaying)
		{
			IsDailyActivityPlaying = false;
			_dailyDesktopTimer?.Stop();
			_dailyDesktopTimer = null;
			Window? dailyDesktopScene = _dailyDesktopScene;
			_dailyDesktopScene = null;
			dailyDesktopScene?.Close();
			_pet.Visibility = _petBeforeDaily;
			SetState("idle", now);
			_nextRoam = now + 3500;
		}
	}

	private static System.Drawing.Rectangle DailyDesktopBounds(System.Drawing.Rectangle pet, System.Drawing.Rectangle work, int ground)
	{
		int num = Math.Clamp((int)Math.Round((double)pet.Width * 1.62), 80, 420);
		int num2 = (int)Math.Round((double)(num * 240) / 288.0);
		int x = Math.Clamp(pet.Left + (pet.Width - num) / 2, work.Left, Math.Max(work.Left, work.Right - num));
		int y = work.Bottom - (int)Math.Round((double)(num2 * Math.Clamp(ground, 1, 240)) / 240.0);
		return new System.Drawing.Rectangle(x, y, num, num2);
	}

	private static Window NewDailyScene(System.Windows.Controls.Image actor)
	{
		Window scene = new Window
		{
			Title = "豆龙日常动作",
			Width = 100.0,
			Height = 100.0,
			Left = -30000.0,
			Top = -30000.0,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			WindowStartupLocation = WindowStartupLocation.Manual,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			Topmost = true,
			ShowActivated = false,
			ShowInTaskbar = false,
			IsHitTestVisible = false,
			Content = actor
		};
		scene.SourceInitialized += delegate
		{
			nint handle = new WindowInteropHelper(scene).Handle;
			PlaySetWindowLong(handle, -20, PlayGetWindowLong(handle, -20) | 0x80000A0);
		};
		return scene;
	}

	private void StartDailyDesktopScene(DailyActivityOffer offer, BitmapSource[] frames, System.Drawing.Rectangle bounds)
	{
		frames = Doulong03.Visual.Daily(frames, offer.ArtFile, FarmCore().Wardrobe.Head, FarmCore().Wardrobe.Body);
		DailyActivityOffer offer2 = offer;
		BitmapSource[] frames2 = frames;
		long began = Environment.TickCount64;
		DailyCompletionGate completion = new DailyCompletionGate(offer2.Key, Guid.NewGuid(), began + offer2.HoldMs);
		System.Windows.Controls.Image image = new System.Windows.Controls.Image
		{
			Source = frames2[0],
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		Window scene = NewDailyScene(image);
		scene.Owner = this;
		_dailyDesktopScene = scene;
		BeginDailyCharacters(began);
		DispatcherTimer ticker = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromMilliseconds(55L)
		};
		_dailyDesktopTimer = ticker;
		int cel = 0;
		SetWindowPos(new WindowInteropHelper(scene).EnsureHandle(), new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 16u);
		scene.Show();
		SetWindowPos(new WindowInteropHelper(scene).Handle, new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 16u);
		ticker.Tick += delegate
		{
			long tickCount = Environment.TickCount64;
			if (GameQuietActive || !base.IsVisible || ActivityAway)
			{
				completion.Cancel();
				EndDailyCharacters(tickCount);
			}
			else
			{
				int num = DailyActivityCatalog.Cel(offer2, tickCount - began);
				if (num != cel)
				{
					cel = num;
					image.Source = frames2[num];
				}
				if (completion.Take(tickCount, out string marker))
				{
					EndDailyCharacters(tickCount);
					QueueDailyCompletion(completion.Id, marker);
				}
			}
		};
		scene.Closed += delegate
		{
			ticker.Stop();
			if (_dailyDesktopScene == scene)
			{
				_dailyDesktopScene = null;
				completion.Cancel();
				EndDailyCharacters(Environment.TickCount64);
			}
		};
		ticker.Start();
	}

	private void OpenDoulongDailyShop()
	{
		Window dailyShop = _dailyShop;
		TextBlock wallet;
		TextBlock status;
		List<(DailyActivityOffer Offer, System.Windows.Controls.Button Button, bool Drawn)> choices;
		if (dailyShop != null)
		{
			dailyShop.Activate();
		}
		else
		{
			if (GameQuietActive)
			{
				return;
			}
			SolidColorBrush color = Tone(74, 48, 103);
			SolidColorBrush borderBrush = Tone(181, 143, 215);
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(13.0)
			};
			DockPanel dockPanel = new DockPanel
			{
				Background = System.Windows.Media.Brushes.Transparent
			};
			System.Windows.Controls.Button close = TravelCandyButton("×");
			close.Width = 38.0;
			close.Height = 36.0;
			close.Margin = new Thickness(0.0);
			DockPanel.SetDock(close, Dock.Right);
			dockPanel.Children.Add(close);
			wallet = PetText("", 16.0, color);
			wallet.Margin = new Thickness(8.0, 0.0, 9.0, 0.0);
			wallet.VerticalAlignment = VerticalAlignment.Center;
			DockPanel.SetDock(wallet, Dock.Right);
			dockPanel.Children.Add(wallet);
			TextBlock textBlock = PetText("豆龙的日常", 24.0, color);
			textBlock.FontWeight = FontWeights.SemiBold;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			dockPanel.Children.Add(textBlock);
			stackPanel.Children.Add(dockPanel);
			UniformGrid uniformGrid = new UniformGrid
			{
				Rows = 1,
				Columns = 5,
				Margin = new Thickness(0.0, 11.0, 0.0, 0.0)
			};
			stackPanel.Children.Add(uniformGrid);
			status = PetText("", 14.0, color);
			status.Margin = new Thickness(6.0, 8.0, 6.0, 0.0);
			status.Visibility = Visibility.Collapsed;
			stackPanel.Children.Add(status);
			Window window = new Window
			{
				Owner = this,
				Title = "豆龙的日常",
				Width = 760.0,
				SizeToContent = SizeToContent.Height,
				WindowStyle = WindowStyle.None,
				ResizeMode = ResizeMode.NoResize,
				AllowsTransparency = true,
				Background = System.Windows.Media.Brushes.Transparent,
				Topmost = true,
				ShowInTaskbar = false,
				WindowStartupLocation = WindowStartupLocation.CenterScreen,
				Content = new Border
				{
					Background = CandyBrush("Sky"),
					BorderBrush = borderBrush,
					BorderThickness = new Thickness(2.0),
					CornerRadius = new CornerRadius(20.0),
					Child = new Border
					{
						Margin = new Thickness(3.0),
						CornerRadius = new CornerRadius(17.0),
						Background = CandyBrush("Milk"),
						Child = stackPanel
					}
				}
			};
			_dailyShop = window;
			UseDragHeader(window, dockPanel, "daily-shop", () => close.IsMouseOver);
			close.Click += delegate
			{
				window.Close();
			};
			window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
			{
				if (e.Key == Key.Escape)
				{
					e.Handled = true;
					window.Close();
				}
			};
			choices = new List<(DailyActivityOffer, System.Windows.Controls.Button, bool)>();
			DailyActivityOffer[] all = DailyActivityCatalog.All;
			foreach (DailyActivityOffer offer in all)
			{
				BitmapSource[] frames = DailyFrames(offer);
				System.Windows.Controls.Image image = new System.Windows.Controls.Image();
				BitmapSource[] array = frames;
				image.Source = ((array != null) ? array[0] : null);
				image.Height = 93.0;
				image.Stretch = Stretch.Uniform;
				image.IsHitTestVisible = false;
				System.Windows.Controls.Image image2 = image;
				RenderOptions.SetBitmapScalingMode(image2, BitmapScalingMode.HighQuality);
				TextBlock textBlock2 = PetText(offer.Name, 15.0, color);
				textBlock2.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
				textBlock2.FontWeight = FontWeights.SemiBold;
				System.Windows.Controls.Button button = TravelCandyButton($"{offer.Price} 金币", primary: true);
				button.Margin = new Thickness(1.0, 3.0, 1.0, 1.0);
				button.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
				AutomationProperties.SetName(button, $"{offer.Name}，{offer.Price} 金币");
				button.Click += delegate
				{
					if (!DailyPetReady() || frames == null || !TryGetPetRect(out var rect))
					{
						Notice("豆龙还没空。");
						Refresh();
					}
					else
					{
						System.Drawing.Rectangle bounds = DailyDesktopBounds(rect, Screen.FromRectangle(rect).WorkingArea, DailyGround[offer.Key]);
						if (!FarmCore().TrySpendOnDaily(offer.Key, CareClock.State, out DoulongCareSave after, out string error))
						{
							Notice(error);
							Refresh();
						}
						else
						{
							CareClock.State = after;
							window.Close();
							StartDailyDesktopScene(offer, frames, bounds);
						}
					}
				};
				choices.Add((offer, button, frames != null));
				StackPanel stackPanel2 = new StackPanel
				{
					Margin = new Thickness(5.0)
				};
				stackPanel2.Children.Add(image2);
				stackPanel2.Children.Add(textBlock2);
				stackPanel2.Children.Add(button);
				uniformGrid.Children.Add(new Border
				{
					Margin = new Thickness(3.0, 0.0, 3.0, 0.0),
					CornerRadius = new CornerRadius(13.0),
					BorderBrush = Tone(232, 200, 234),
					BorderThickness = new Thickness(1.2),
					Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 251, 247), System.Windows.Media.Color.FromRgb(251, 229, 247), 100.0),
					Child = stackPanel2
				});
			}
			DispatcherTimer ticker = new DispatcherTimer(DispatcherPriority.Background)
			{
				Interval = TimeSpan.FromMilliseconds(450L)
			};
			ticker.Tick += delegate
			{
				if (GameQuietActive)
				{
					window.Close();
				}
				else
				{
					Refresh();
				}
			};
			window.Closed += delegate
			{
				ticker.Stop();
				if (_dailyShop == window)
				{
					_dailyShop = null;
				}
			};
			Refresh();
			window.Show();
			ticker.Start();
		}
		void Notice(string line)
		{
			status.Text = line;
			status.Visibility = (string.IsNullOrWhiteSpace(line) ? Visibility.Collapsed : Visibility.Visible);
		}
		void Refresh()
		{
			DoulongFarmCore doulongFarmCore = FarmCore();
			wallet.Text = $"{doulongFarmCore.State.Coins} 金币";
			bool flag = DailyPetReady() && doulongFarmCore.Ready;
			foreach (var item in choices)
			{
				item.Button.IsEnabled = flag && item.Drawn && doulongFarmCore.State.Coins >= item.Offer.Price;
			}
		}
	}

	internal static int CheckDailyDesktopScene()
	{
		System.Drawing.Rectangle work = new System.Drawing.Rectangle(-1920, 40, 1920, 1040);
		System.Drawing.Rectangle rectangle = DailyDesktopBounds(new System.Drawing.Rectangle(-150, 950, 120, 130), work, 216);
		if (rectangle.Left < work.Left || rectangle.Right > work.Right || Math.Abs((double)rectangle.Top + (double)rectangle.Height * 0.9 - (double)work.Bottom) > 1.0)
		{
			return 84;
		}
		DailyActivityOffer[] all = DailyActivityCatalog.All;
		foreach (DailyActivityOffer dailyActivityOffer in all)
		{
			if (dailyActivityOffer.HoldMs < 9000 || DailyActivityCatalog.Cel(dailyActivityOffer, 0L) != 0 || DailyActivityCatalog.Cel(dailyActivityOffer, dailyActivityOffer.HoldMs - 1) != 3 || DailyActivityCatalog.Cel(dailyActivityOffer, dailyActivityOffer.Milliseconds[0] + 1) != 1 || DailyActivityCatalog.Cel(dailyActivityOffer, dailyActivityOffer.Milliseconds[0] + dailyActivityOffer.Milliseconds[1] + 1) != 2 || DailyActivityCatalog.Cel(dailyActivityOffer, dailyActivityOffer.Milliseconds[0] + dailyActivityOffer.Milliseconds[1] + dailyActivityOffer.Milliseconds[2] + 1) != 1)
			{
				return 85;
			}
		}
		Window window = NewDailyScene(new System.Windows.Controls.Image
		{
			IsHitTestVisible = false
		});
		try
		{
			nint num = new WindowInteropHelper(window).EnsureHandle();
			if (num == IntPtr.Zero || window.IsVisible || (PlayGetWindowLong(num, -20) & 0x80000A0) != 134217888)
			{
				return 86;
			}
		}
		finally
		{
			window.Close();
		}
		return CheckDailyActivityArt();
	}

	internal static int CheckDailyActivityArt()
	{
		int num = DoulongFarmCore.CheckDailyWallet();
		if (num != 0)
		{
			return num;
		}
		for (int i = 0; i < DailyActivityCatalog.All.Length; i++)
		{
			BitmapSource[] array = DailyFrames(DailyActivityCatalog.All[i]);
			if (array == null || array.Length != 4)
			{
				return 51 + i;
			}
			HashSet<string> hashSet = new HashSet<string>();
			BitmapSource[] array2 = array;
			foreach (BitmapSource bitmapSource in array2)
			{
				if (!bitmapSource.IsFrozen || bitmapSource.PixelWidth != 288 || bitmapSource.PixelHeight != 240)
				{
					return 61 + i;
				}
				FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(bitmapSource, PixelFormats.Bgra32, null, 0.0);
				byte[] array3 = new byte[bitmapSource.PixelWidth * bitmapSource.PixelHeight * 4];
				formatConvertedBitmap.CopyPixels(array3, bitmapSource.PixelWidth * 4, 0);
				int num2 = 0;
				int num3 = 0;
				for (int k = 0; k < bitmapSource.PixelHeight; k++)
				{
					for (int l = 0; l < bitmapSource.PixelWidth; l++)
					{
						byte num4 = array3[(k * bitmapSource.PixelWidth + l) * 4 + 3];
						if (num4 == 0)
						{
							num3++;
						}
						if (num4 >= 96)
						{
							num2++;
							if (l < 2 || l >= bitmapSource.PixelWidth - 2 || k < 2 || k >= bitmapSource.PixelHeight - 2)
							{
								return 81 + i;
							}
						}
					}
				}
				if (num2 < bitmapSource.PixelWidth * bitmapSource.PixelHeight / 12 || num3 < bitmapSource.PixelWidth * bitmapSource.PixelHeight / 15)
				{
					return 86 + i;
				}
				if (!hashSet.Add(Convert.ToHexString(SHA256.HashData(array3))))
				{
					return 71 + i;
				}
			}
		}
		return 0;
	}

	private static Frame[]? LoadFurnitureRide(string filename)
	{
		Frame[] array;
		try
		{
			using FileStream bitmapStream = File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", filename));
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			if (bitmapFrame.PixelWidth != 768 || bitmapFrame.PixelHeight != 208)
			{
				array = null;
			}
			else
			{
				Frame[] array2 = new Frame[4];
				int num = 0;
				while (true)
				{
					if (num < array2.Length)
					{
						CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(num * 192, 0, 192, 208));
						croppedBitmap.Freeze();
						if ((double)AlphaBottom(croppedBitmap) < 128.96)
						{
							array = null;
							break;
						}
						array2[num] = new Frame(croppedBitmap, 120, 208);
						num++;
						continue;
					}
					array = array2;
					break;
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			array = null;
		}
		Frame[] array3 = array;
		Doulong03.Visual.RegisterRide(array3, filename);
		return array3;
	}

	internal static int CheckFurnitureRideArt()
	{
		for (int i = 0; i < FurnitureRideStrips.Length; i++)
		{
			Frame[] value = FurnitureRideStrips[i].Value;
			if (value == null || value.Length != 4)
			{
				return 40 + i;
			}
			HashSet<string> hashSet = new HashSet<string>();
			Frame[] array = value;
			for (int j = 0; j < array.Length; j++)
			{
				Frame frame = array[j];
				if (!frame.Bitmap.IsFrozen || frame.AlphaBottom != 208 || frame.Bitmap.PixelWidth != 192 || frame.Bitmap.PixelHeight != 208)
				{
					return 50 + i;
				}
				FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(frame.Bitmap, PixelFormats.Bgra32, null, 0.0);
				byte[] array2 = new byte[159744];
				formatConvertedBitmap.CopyPixels(array2, 768, 0);
				int num = 0;
				for (int k = 0; k < 208; k++)
				{
					for (int l = 0; l < 192; l++)
					{
						if (array2[(k * 192 + l) * 4 + 3] >= 96)
						{
							num++;
							if (l < 2 || l >= 190 || k < 2 || k >= 206)
							{
								return 60 + i;
							}
						}
					}
				}
				if (num < 6656 || num > 31948)
				{
					return 70 + i;
				}
				if (!hashSet.Add(Convert.ToHexString(SHA256.HashData(array2))))
				{
					return 80 + i;
				}
			}
		}
		if (SwingFit(50) == 1.0 && !(SwingFit(100) >= 1.0) && !(SwingFit(200) * PetSize.Height(200) > 90.001))
		{
			Frame[] value2 = FurnitureRideStrips[2].Value;
			if (value2 != null && FitSwingBody(value2[0], SwingFit(100)).Bitmap.PixelHeight == 208)
			{
				for (int m = 50; m <= 200; m += 10)
				{
					int num2 = (int)Math.Round(PetSize.Height(m));
					double num3 = DesktopToyBodyPolicy.UnitY(num2, 181);
					double num4 = (double)(num2 * 181) / 208.0;
					if (Math.Abs(num3 + num4 - (double)num2) > 1E-07)
					{
						return 90;
					}
				}
				DesktopToyKind[] values = Enum.GetValues<DesktopToyKind>();
				for (int j = 0; j < values.Length; j++)
				{
					DesktopToyBodyCue? desktopToyBodyCue = DesktopToyBodyPolicy.Select(values[j], 1300L, 0.26, 1.0);
					if (!desktopToyBodyCue.HasValue || desktopToyBodyCue.Value.AnchorY != 181 || desktopToyBodyCue.Value.AnchorX != 96)
					{
						return 91;
					}
				}
				return 0;
			}
		}
		return 92;
	}

	private static double SwingFit(int size)
	{
		return Math.Min(1.0, 90.0 / PetSize.Height(size));
	}

	private static Frame FitSwingBody(Frame source, double scale)
	{
		if (scale >= 0.999)
		{
			return source;
		}
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawImage(source.Bitmap, new System.Windows.Rect(96.0 * (1.0 - scale), 181.0 * (1.0 - scale), 192.0 * scale, 208.0 * scale));
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		Frame frame = new Frame(renderTargetBitmap, source.DurationMs, source.AlphaBottom);
		InteractionWardrobe.MarkSwing(frame.Bitmap, source.Bitmap, scale);
		Frame frame2 = frame;
		Doulong03.Visual.RegisterSwing(frame2, source, scale);
		return frame2;
	}

	private bool PaintFurnitureRide(DesktopToyBodyCue cue)
	{
		Frame[] array = FurnitureRideStrips[(int)cue.Strip].Value;
		if (array == null)
		{
			return false;
		}
		if (cue.Strip == DesktopToyBodyStrip.Swing)
		{
			if (_fittedSwingRide == null || _fittedSwingSize != _sizePercent)
			{
				double scale = SwingFit(_sizePercent);
				_fittedSwingRide = Array.ConvertAll(array, (Frame frame) => FitSwingBody(frame, scale));
				_fittedSwingSize = _sizePercent;
			}
			array = _fittedSwingRide;
		}
		Frame renderedFrame = array[cue.Cel];
		if (_renderedFrame?.Bitmap != renderedFrame.Bitmap)
		{
			SetRenderedFrame(renderedFrame);
		}
		return true;
	}

	private static string DesktopToyName(DesktopToyKind kind)
	{
		return kind switch
		{
			DesktopToyKind.Slide => "滑梯", 
			DesktopToyKind.Swing => "秋千", 
			_ => "跷跷板", 
		};
	}

	private static string DesktopToyKey(DesktopToyKind kind)
	{
		return kind.ToString().ToLowerInvariant();
	}

	private bool IsDesktopToyPlaced(string key)
	{
		return _desktopToys.Values.Any((DesktopToy toy) => DesktopToyKey(toy.Kind) == key && toy.Placement.Placed);
	}

	private bool ToggleDesktopToy(string key)
	{
		if (ToyShopOwns(key))
		{
			DesktopToy desktopToy = _desktopToys.Values.FirstOrDefault((DesktopToy x) => DesktopToyKey(x.Kind) == key);
			if (desktopToy != null)
			{
				if (desktopToy.Placement.Placed && _desktopToyActive == desktopToy)
				{
					CancelDesktopToyActivity(Environment.TickCount64);
				}
				(DesktopToy, double, long)? queuedDesktopToy = _queuedDesktopToy;
				if (queuedDesktopToy.HasValue && queuedDesktopToy.GetValueOrDefault().Item1 == desktopToy)
				{
					_queuedDesktopToy = null;
				}
				string monitor = desktopToy.Placement.Monitor ?? DesktopToyScreen(desktopToy).DeviceName;
				desktopToy.Placement = desktopToy.Placement with
				{
					Placed = !desktopToy.Placement.Placed,
					Monitor = monitor
				};
				SaveDesktopToys();
				ShowDesktopToy(desktopToy);
				return true;
			}
		}
		return false;
	}

	private void AddDesktopToysMenu(System.Windows.Controls.MenuItem interaction)
	{
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "家具…"
		};
		menuItem.Click += delegate
		{
			OpenDesktopFurniture();
		};
		interaction.Items.Add(menuItem);
		Dictionary<DesktopToyKind, DesktopToyPlacement> dictionary = null;
		try
		{
			if (File.Exists(DesktopToySave))
			{
				dictionary = JsonSerializer.Deserialize<Dictionary<DesktopToyKind, DesktopToyPlacement>>(File.ReadAllText(DesktopToySave));
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
		DesktopToyKind[] values = Enum.GetValues<DesktopToyKind>();
		foreach (DesktopToyKind desktopToyKind in values)
		{
			DesktopToyPlacement value;
			DesktopToyPlacement placement = ((dictionary != null && dictionary.TryGetValue(desktopToyKind, out value) && (object)value != null && double.IsFinite(value.Ratio)) ? value with
			{
				Ratio = Math.Clamp(value.Ratio, 0.0, 1.0)
			} : new DesktopToyPlacement(Placed: false, null, 0.2 + (double)desktopToyKind * 0.22));
			_desktopToys.Add(desktopToyKind, new DesktopToy(desktopToyKind, placement));
		}
		base.Closed += delegate
		{
			CloseDesktopToys();
		};
	}

	private void SaveDesktopToys()
	{
		string desktopToySave = DesktopToySave;
		string text = desktopToySave + "." + Environment.ProcessId + ".tmp";
		try
		{
			Directory.CreateDirectory(System.IO.Path.GetDirectoryName(desktopToySave));
			File.WriteAllText(text, JsonSerializer.Serialize(_desktopToys.ToDictionary<KeyValuePair<DesktopToyKind, DesktopToy>, DesktopToyKind, DesktopToyPlacement>((KeyValuePair<DesktopToyKind, DesktopToy> x) => x.Key, (KeyValuePair<DesktopToyKind, DesktopToy> x) => x.Value.Placement)));
			File.Move(text, desktopToySave, overwrite: true);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			try
			{
				File.Delete(text);
			}
			catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
	}

	private void CloseDesktopToys()
	{
		_desktopToyActive = null;
		foreach (DesktopToy value in _desktopToys.Values)
		{
			value.Window?.Close();
		}
	}

	private Screen DesktopToyScreen(DesktopToy toy)
	{
		System.Drawing.Rectangle rect;
		return Screen.AllScreens.FirstOrDefault((Screen x) => x.DeviceName == toy.Placement.Monitor) ?? ((toy.Placement.Monitor == null && TryGetPetRect(out rect)) ? Screen.FromRectangle(rect) : Screen.PrimaryScreen) ?? Screen.AllScreens[0];
	}

	private void ShowDesktopToy(DesktopToy toy)
	{
		if (WorkShiftOpen)
		{
			return;
		}
		if (!toy.Placement.Placed || !ToyShopOwns(DesktopToyKey(toy.Kind)) || GameQuietActive || _handle == IntPtr.Zero)
		{
			Window? window = toy.Window;
			if (window != null && window.IsVisible)
			{
				FinishDesktopToyPointer(toy, click: false);
				toy.Window.Hide();
			}
			return;
		}
		DesktopToyArt art;
		if (toy.Window == null)
		{
			art = new DesktopToyArt(toy);
			Window window2 = new Window
			{
				Title = DesktopToyName(toy.Kind),
				WindowStyle = WindowStyle.None,
				ResizeMode = ResizeMode.NoResize,
				AllowsTransparency = true,
				Background = System.Windows.Media.Brushes.Transparent,
				Topmost = true,
				ShowInTaskbar = false,
				ShowActivated = false,
				Width = 156.0,
				Height = 112.0,
				WindowStartupLocation = WindowStartupLocation.Manual,
				Content = art,
				Left = -30000.0,
				Top = -30000.0
			};
			window2.SourceInitialized += delegate
			{
				nint handle2 = new WindowInteropHelper(window2).Handle;
				PlaySetWindowLong(handle2, -20, PlayGetWindowLong(handle2, -20) | 0x8000080);
				HwndSource.FromHwnd(handle2)?.AddHook(delegate(nint h, int msg, nint w, nint l, ref bool handled)
				{
					return DesktopToyWindowMessage(toy, msg, l, BeginPointer, delegate
					{
						DragDesktopToy(toy);
						FinishDesktopToyPointer(toy, click: true);
					}, ref handled);
				});
			};
			AutomationProperties.SetName(art, DesktopToyName(toy.Kind));
			art.Cursor = System.Windows.Input.Cursors.Hand;
			RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.HighQuality);
			art.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
			{
				BeginPointer(System.Windows.Forms.Cursor.Position);
				e.Handled = true;
			};
			art.MouseMove += delegate
			{
				DragDesktopToy(toy);
			};
			art.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
			{
				DragDesktopToy(toy);
				FinishDesktopToyPointer(toy, click: true);
				e.Handled = true;
			};
			window2.DpiChanged += delegate
			{
				window2.Dispatcher.BeginInvoke((Action)delegate
				{
					ShowDesktopToy(toy);
				});
			};
			toy.Art = art;
			toy.Window = window2;
		}
		Window window3 = toy.Window;
		if (!window3.IsVisible)
		{
			window3.Show();
		}
		nint handle = new WindowInteropHelper(window3).Handle;
		DpiScale dpi = VisualTreeHelper.GetDpi(window3);
		int num = (int)Math.Round(156.0 * dpi.DpiScaleX);
		int num2 = (int)Math.Round(112.0 * dpi.DpiScaleY);
		Screen screen = DesktopToyScreen(toy);
		System.Drawing.Rectangle workingArea = screen.WorkingArea;
		int? lane = GetLane(screen, num, num2);
		if (lane.HasValue)
		{
			int valueOrDefault = lane.GetValueOrDefault();
			int num3 = workingArea.Left + (int)Math.Round((double)Math.Max(0, workingArea.Width - num) * toy.Placement.Ratio);
			System.Drawing.Rectangle rectangle = new System.Drawing.Rectangle(num3, valueOrDefault, num, num2);
			Rect rect;
			bool geometryChanged = toy.Bounds != rectangle || !GetWindowRect(handle, out rect) || rect.Left != num3 || rect.Top != valueOrDefault || rect.Right - rect.Left != num || rect.Bottom - rect.Top != num2;
			if (PositionDesktopFixtureBehindPet(handle, _handle, num3, valueOrDefault, num, num2, geometryChanged))
			{
				toy.Bounds = rectangle;
			}
		}
		else
		{
			window3.Hide();
		}
		void BeginPointer(System.Drawing.Point press)
		{
			if (!toy.Captured)
			{
				toy.Press = press;
				toy.Offset = toy.Press.X - toy.Bounds.Left;
				toy.BeforeDrag = toy.Placement;
				toy.Captured = true;
				art.CaptureMouse();
			}
		}
	}

	private static System.Windows.Rect SwingSeatBounds(double angle)
	{
		(double, double, double) tuple = DesktopToyMotion.SwingArc(angle);
		double num = 44.0 + 8.0 * tuple.Item3;
		double num2 = 10.0 + 2.5 * tuple.Item3;
		return new System.Windows.Rect(tuple.Item1 - num / 2.0, tuple.Item2 - num2 / 2.0, num, num2);
	}

	private static nint DesktopToyWindowMessage(DesktopToy toy, int msg, nint l, Action<System.Drawing.Point> press, Action release, ref bool handled)
	{
		if (msg == 33)
		{
			handled = true;
			return new IntPtr(3);
		}
		long num = ((IntPtr)l).ToInt64();
		System.Drawing.Point pixel = new System.Drawing.Point((short)(num & 0xFFFF), (short)((num >> 16) & 0xFFFF));
		if ((msg == 513 || msg == 515) ? true : false)
		{
			System.Drawing.Point point = new System.Drawing.Point(toy.Bounds.Left + pixel.X, toy.Bounds.Top + pixel.Y);
			if (DesktopToyScreenHit(toy, point))
			{
				press(point);
				handled = true;
				return IntPtr.Zero;
			}
		}
		if (msg == 514 && toy.Captured)
		{
			release();
			handled = true;
			return IntPtr.Zero;
		}
		if (msg != 132 || toy.Captured || toy.Bounds.Width == 0)
		{
			return IntPtr.Zero;
		}
		handled = true;
		return new IntPtr(DesktopToyScreenHit(toy, pixel) ? 1 : (-1));
	}

	[DllImport("user32.dll", EntryPoint = "SendMessageW")]
	private static extern nint DesktopToyTestMessage(nint hwnd, uint msg, nint wParam, nint lParam);

	private static bool DesktopToyScreenHit(DesktopToy toy, System.Drawing.Point pixel)
	{
		System.Drawing.Rectangle bounds = toy.Bounds;
		if (bounds.Width > 0 && bounds.Height > 0 && bounds.Contains(pixel))
		{
			return DesktopToyHit(toy, (double)(pixel.X - bounds.Left) * 156.0 / (double)bounds.Width, (double)(pixel.Y - bounds.Top) * 112.0 / (double)bounds.Height);
		}
		return false;
	}

	private static bool DesktopToyHit(DesktopToy toy, double x, double y)
	{
		if (x < 0.0 || x > 156.0 || y < 0.0 || y > 112.0)
		{
			return false;
		}
		if (toy.Kind == DesktopToyKind.Slide)
		{
			BitmapSource value = DoulongFurnitureArt.Slide.Value;
			if (value != null)
			{
				return DoulongFurnitureArt.Hit(value, SlideArtBounds, x, y);
			}
			if (x >= 16.0 && x <= 62.0 && y >= 21.0 && y <= 111.0)
			{
				return true;
			}
			for (int i = 0; i <= 20; i++)
			{
				double d = (double)i / 20.0;
				DesktopToySample desktopToySample = DesktopToyMotion.Sample(DesktopToyKind.Slide, 900 + (long)(820.0 * Math.Sqrt(d)), 0.0);
				if (Math.Abs(x - desktopToySample.X) <= 9.0 && Math.Abs(y - desktopToySample.Y) <= 9.0)
				{
					return true;
				}
			}
			return false;
		}
		if (toy.Kind == DesktopToyKind.Swing)
		{
			BitmapSource value2 = DoulongFurnitureArt.SwingFrame.Value;
			if (value2 != null)
			{
				if (DoulongFurnitureArt.Hit(value2, SwingFrameBounds, x, y))
				{
					return true;
				}
			}
			else
			{
				if (y >= 9.0 && y <= 30.0 && x >= 28.0 && x <= 128.0)
				{
					return true;
				}
				double num = 37.0 - 0.18 * (y - 20.0);
				if (y >= 20.0 && (Math.Abs(x - num) < 10.0 || Math.Abs(x - (156.0 - num)) < 10.0))
				{
					return true;
				}
			}
			if (SwingSeatHitBounds(toy.Angle).Contains(x, y))
			{
				return true;
			}
			if (!SwingRopeHit(SwingRope(toy, left: true), x, y))
			{
				return SwingRopeHit(SwingRope(toy, left: false), x, y);
			}
			return true;
		}
		double num2 = x - 78.0;
		double num3 = y - 84.0;
		double num4 = Math.Cos(toy.Angle);
		double num5 = Math.Sin(toy.Angle);
		double num6 = num4 * num2 + num5 * num3;
		double num7 = (0.0 - num5) * num2 + num4 * num3;
		BitmapSource value3 = DoulongFurnitureArt.SeesawBeam.Value;
		BitmapSource value4 = DoulongFurnitureArt.SeesawBase.Value;
		if (value3 != null && value4 != null)
		{
			if (!SeesawArtHit(value3, SeesawBeamBounds, num6 + 78.0, num7 + 84.0))
			{
				return SeesawArtHit(value4, SeesawBaseBounds, x, y);
			}
			return true;
		}
		if (!(Math.Abs(num6) <= 54.0) || !(num7 >= -15.0) || !(num7 <= 8.0))
		{
			if (y >= 82.0 && x >= 55.0 && x <= 103.0)
			{
				return Math.Abs(num2) <= y - 78.0;
			}
			return false;
		}
		return true;
	}

	private static System.Windows.Rect SwingSeatHitBounds(double angle)
	{
		System.Windows.Rect result = SwingSeatBounds(angle);
		result.Inflate(7.0, 7.0);
		return result;
	}

	private static (System.Windows.Point A, System.Windows.Point B) SwingRope(DesktopToy toy, bool left)
	{
		System.Windows.Rect rect = SwingSeatBounds(toy.Angle);
		System.Windows.Point item = new System.Windows.Point(left ? 55 : 101, left ? 29 : 31);
		double num = ((!left) ? 1 : (-1));
		double num2 = rect.Width * 0.4;
		double num3 = Math.PI / 45.0;
		System.Windows.Point item2 = new System.Windows.Point(rect.X + rect.Width / 2.0 + num * num2 * Math.Cos(num3), rect.Y + rect.Height * 0.4 + num * num2 * Math.Sin(num3));
		return (A: item, B: item2);
	}

	private static bool SwingRopeHit((System.Windows.Point A, System.Windows.Point B) rope, double x, double y)
	{
		return Near(rope.A, rope.B, x, y);
	}

	private static bool Near(System.Windows.Point a, System.Windows.Point b, double x, double y)
	{
		double num = b.X - a.X;
		double num2 = b.Y - a.Y;
		double num3 = Math.Clamp(((x - a.X) * num + (y - a.Y) * num2) / Math.Max(0.001, num * num + num2 * num2), 0.0, 1.0);
		double num4 = x - a.X - num3 * num;
		double num5 = y - a.Y - num3 * num2;
		return num4 * num4 + num5 * num5 <= 30.25;
	}

	internal static int CheckSwingInput()
	{
		if (DoulongFurnitureArt.SwingFrame.Value == null || DoulongFurnitureArt.SwingSeat.Value == null)
		{
			return 291;
		}
		DesktopToy desktopToy = new DesktopToy(DesktopToyKind.Swing, new DesktopToyPlacement(Placed: true, null, 0.5));
		System.Windows.Rect rect = SwingSeatBounds(-0.47);
		System.Windows.Rect rect2 = SwingSeatBounds(0.47);
		if (rect.Y >= rect2.Y || rect.Width >= rect2.Width || rect.X + rect.Width / 2.0 <= rect2.X + rect2.Width / 2.0 || DesktopToyMotion.SwingArc(0.66).Y >= DesktopToyMotion.SwingArc(0.3).Y)
		{
			return 289;
		}
		if (DesktopToyGate(away: false, sleeping: false, quiet: false, physical: false, otherToy: false) != DesktopToyReadiness.Ready || DesktopToyGate(away: false, sleeping: false, quiet: false, physical: true, otherToy: false) != DesktopToyReadiness.Waiting || DesktopToyGate(away: false, sleeping: false, quiet: false, physical: false, otherToy: true) != DesktopToyReadiness.OtherToy || DesktopToyGate(away: true, sleeping: false, quiet: false, physical: false, otherToy: false) != DesktopToyReadiness.Away || DesktopToyGate(away: false, sleeping: true, quiet: false, physical: false, otherToy: false) != DesktopToyReadiness.Sleeping || DesktopToyGate(away: false, sleeping: false, quiet: true, physical: false, otherToy: false) != DesktopToyReadiness.Quiet)
		{
			return 295;
		}
		double[] array = new double[3] { -0.47, 0.0, 0.47 };
		for (int i = 0; i < array.Length; i++)
		{
			double num = (desktopToy.Angle = array[i]);
			System.Windows.Rect rect3 = SwingSeatBounds(num);
			DesktopToySample desktopToySample = DesktopToyMotion.Sample(DesktopToyKind.Swing, 1000L, num);
			if (Math.Abs(desktopToySample.X - rect3.X - rect3.Width / 2.0) > 0.001 || Math.Abs(desktopToySample.Y - rect3.Y - rect3.Height / 2.0) > 0.001)
			{
				return 290;
			}
			if (!DesktopToyHit(desktopToy, rect3.X + rect3.Width / 2.0, rect3.Y - 3.0) || !DesktopToyHit(desktopToy, rect3.Right - 2.0, rect3.Bottom + 3.0) || DesktopToyHit(desktopToy, 3.0, 10.0) || DesktopToyHit(desktopToy, 153.0, 113.0))
			{
				return 292;
			}
			(System.Windows.Point, System.Windows.Point) tuple = SwingRope(desktopToy, left: true);
			(System.Windows.Point, System.Windows.Point) tuple2 = SwingRope(desktopToy, left: false);
			if (tuple.Item1 != new System.Windows.Point(55.0, 29.0) || tuple2.Item1 != new System.Windows.Point(101.0, 31.0))
			{
				return 293;
			}
			(System.Windows.Point, System.Windows.Point)[] array2 = new(System.Windows.Point, System.Windows.Point)[2] { tuple, tuple2 };
			for (int j = 0; j < array2.Length; j++)
			{
				(System.Windows.Point, System.Windows.Point) tuple3 = array2[j];
				System.Windows.Point point = tuple3.Item1 + (tuple3.Item2 - tuple3.Item1) * 0.5;
				if (!DesktopToyHit(desktopToy, point.X, point.Y) || !SwingSeatHitBounds(num).Contains(tuple3.Item2))
				{
					return 294;
				}
			}
			if (num == 0.0 && DesktopToyHit(desktopToy, 78.0, 46.0))
			{
				return 296;
			}
		}
		return 0;
	}

	private static bool SeesawArtHit(BitmapSource image, System.Windows.Rect bounds, double x, double y)
	{
		if (!DoulongFurnitureArt.Hit(image, bounds, x, y) && !DoulongFurnitureArt.Hit(image, bounds, x - 4.0, y) && !DoulongFurnitureArt.Hit(image, bounds, x + 4.0, y) && !DoulongFurnitureArt.Hit(image, bounds, x, y - 4.0) && !DoulongFurnitureArt.Hit(image, bounds, x, y + 4.0) && !DoulongFurnitureArt.Hit(image, bounds, x - 2.8, y - 2.8) && !DoulongFurnitureArt.Hit(image, bounds, x + 2.8, y - 2.8) && !DoulongFurnitureArt.Hit(image, bounds, x - 2.8, y + 2.8))
		{
			return DoulongFurnitureArt.Hit(image, bounds, x + 2.8, y + 2.8);
		}
		return true;
	}

	internal static int CheckDesktopFixtureStack()
	{
		Window window = Make();
		Window window2 = Make();
		try
		{
			window.Show();
			window2.Show();
			nint handle = new WindowInteropHelper(window).Handle;
			nint handle2 = new WindowInteropHelper(window2).Handle;
			if (handle == IntPtr.Zero || handle2 == IntPtr.Zero)
			{
				return 285;
			}
			string[] array = new string[6] { "跷跷板", "滑梯", "秋千", "饭盆", "喂食器", "空窝" };
			foreach (string title in array)
			{
				window2.Title = title;
				if (!SetWindowPos(handle2, new IntPtr(-1), 0, 0, 0, 0, 531u) || !DesktopFixtureAbovePet(handle2, handle) || !GetWindowRect(handle2, out var rect))
				{
					return 286;
				}
				if (!PositionDesktopFixtureBehindPet(handle2, handle, 0, 0, 0, 0, geometryChanged: false) || DesktopFixtureAbovePet(handle2, handle) || !GetWindowRect(handle2, out var rect2) || rect.Left != rect2.Left || rect.Top != rect2.Top || rect.Right != rect2.Right || rect.Bottom != rect2.Bottom)
				{
					return 287;
				}
				if (!PositionDesktopFixtureBehindPet(handle2, handle, rect.Left + 1, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top, geometryChanged: true) || DesktopFixtureAbovePet(handle2, handle))
				{
					return 288;
				}
			}
			return 0;
		}
		finally
		{
			window2.Close();
			window.Close();
		}
		static Window Make()
		{
			return new Window
			{
				Width = 24.0,
				Height = 24.0,
				Left = -25000.0,
				Top = -25000.0,
				WindowStyle = WindowStyle.None,
				ResizeMode = ResizeMode.NoResize,
				AllowsTransparency = true,
				Background = System.Windows.Media.Brushes.Transparent,
				ShowActivated = false,
				ShowInTaskbar = false,
				Topmost = true
			};
		}
	}

	internal static int CheckSeesawInput()
	{
		if (DoulongFurnitureArt.SeesawBeam.Value == null || DoulongFurnitureArt.SeesawBase.Value == null)
		{
			return 275;
		}
		DesktopToy desktopToy = new DesktopToy(DesktopToyKind.Seesaw, new DesktopToyPlacement(Placed: true, null, 0.5));
		double[] array = new double[3] { -0.44, 0.0, 0.44 };
		for (int i = 0; i < array.Length; i++)
		{
			double num = (desktopToy.Angle = array[i]);
			double[] array2 = new double[2] { 33.0, 123.0 };
			for (int j = 0; j < array2.Length; j++)
			{
				double num2 = array2[j] - 78.0;
				double num3 = -2.0;
				double x = 78.0 + num2 * Math.Cos(num) - num3 * Math.Sin(num);
				double y = 84.0 + num2 * Math.Sin(num) + num3 * Math.Cos(num);
				if (!DesktopToyHit(desktopToy, x, y))
				{
					return 276;
				}
			}
			if (DesktopToyHit(desktopToy, 9.0, 30.0) || DesktopToyHit(desktopToy, 140.0, 30.0))
			{
				return 277;
			}
		}
		if (DesktopToyMotion.SeesawPressedVelocity(30.0) >= 0.0 || DesktopToyMotion.SeesawPressedVelocity(120.0) <= 0.0 || DesktopToyMotion.PressedSeesaw(3.0, 30.0) >= 0.0 || DesktopToyMotion.PressedSeesaw(-3.0, 120.0) <= 0.0)
		{
			return 278;
		}
		return 0;
	}

	internal static int CheckDesktopToyRouting()
	{
		int num = CheckSwingInput();
		int num2 = CheckSeesawInput();
		if (num != 0)
		{
			return num;
		}
		if (num2 != 0)
		{
			return num2;
		}
		if (DoulongFurnitureArt.Slide.Value == null)
		{
			return 297;
		}
		DesktopToyKind[] values = Enum.GetValues<DesktopToyKind>();
		foreach (DesktopToyKind desktopToyKind in values)
		{
			DesktopToy toy = new DesktopToy(desktopToyKind, new DesktopToyPlacement(Placed: true, null, 0.5))
			{
				Bounds = new System.Drawing.Rectangle(-551, 275, 312, 224)
			};
			if (Seen(2.0, 3.0) || Seen(153.0, 110.0) || DesktopToyScreenHit(toy, new System.Drawing.Point(-551, 274)))
			{
				return 298;
			}
			if (desktopToyKind == DesktopToyKind.Slide && (!Seen(61.0, 49.0) || !Seen(109.0, 96.0)))
			{
				return 299;
			}
			if (desktopToyKind == DesktopToyKind.Swing && (!Seen(78.0, 84.0) || !Seen(55.0, 29.0)))
			{
				return 300;
			}
			if (desktopToyKind == DesktopToyKind.Seesaw && (!Seen(33.0, 82.0) || !Seen(123.0, 82.0)))
			{
				return 301;
			}
			int num3 = CheckDesktopToyWindow(toy);
			if (num3 != 0)
			{
				return num3;
			}
			bool Seen(double x, double y)
			{
				return DesktopToyScreenHit(toy, new System.Drawing.Point(toy.Bounds.Left + (int)Math.Round(x * 2.0), toy.Bounds.Top + (int)Math.Round(y * 2.0)));
			}
		}
		return 0;
	}

	private static int CheckDesktopToyWindow(DesktopToy toy)
	{
		Window win = new Window
		{
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			ShowInTaskbar = false,
			ShowActivated = false,
			Width = 156.0,
			Height = 112.0,
			Left = -20000.0,
			Top = -20000.0,
			WindowStartupLocation = WindowStartupLocation.Manual,
			Content = new DesktopToyArt(toy)
		};
		int downs = 0;
		int ups = 0;
		System.Drawing.Point last = default(System.Drawing.Point);
		win.SourceInitialized += delegate
		{
			nint handle2 = new WindowInteropHelper(win).Handle;
			PlaySetWindowLong(handle2, -20, PlayGetWindowLong(handle2, -20) | 0x8000080);
			HwndSource.FromHwnd(handle2)?.AddHook(delegate(nint ignored, int msg, nint w, nint l, ref bool accepted)
			{
				return DesktopToyWindowMessage(toy, msg, l, delegate(System.Drawing.Point point3)
				{
					toy.Captured = true;
					last = point3;
					downs++;
				}, delegate
				{
					toy.Captured = false;
					ups++;
				}, ref accepted);
			});
		};
		try
		{
			win.Show();
			nint handle = new WindowInteropHelper(win).Handle;
			if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
			{
				return 302;
			}
			toy.Bounds = new System.Drawing.Rectangle(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
			if (((IntPtr)DesktopToyTestMessage(handle, 33u, 0, 0)).ToInt64() != 3)
			{
				return 303;
			}
			System.Drawing.Point point = toy.Kind switch
			{
				DesktopToyKind.Slide => new System.Drawing.Point(61, 49), 
				DesktopToyKind.Swing => new System.Drawing.Point(78, 84), 
				_ => new System.Drawing.Point(123, 82), 
			};
			int num = (int)Math.Round((double)(toy.Bounds.Width * point.X) / 156.0);
			int num2 = (int)Math.Round((double)(toy.Bounds.Height * point.Y) / 112.0);
			System.Drawing.Point point2 = new System.Drawing.Point(toy.Bounds.Left + num, toy.Bounds.Top + num2);
			if (((IntPtr)DesktopToyTestMessage(handle, 132u, 0, Pack(point2.X, point2.Y))).ToInt64() != 1 || ((IntPtr)DesktopToyTestMessage(handle, 132u, 0, Pack(toy.Bounds.Left + 1, toy.Bounds.Top + 1))).ToInt64() != -1)
			{
				return (int)(304 + toy.Kind);
			}
			DesktopToyTestMessage(handle, 513u, 1, Pack(num, num2));
			DesktopToyTestMessage(handle, 514u, 0, Pack(num, num2));
			if (downs != 1 || ups != 1 || last != point2 || toy.Captured)
			{
				return (int)(307 + toy.Kind);
			}
			DesktopToyTestMessage(handle, 513u, 1, Pack(1, 1));
			DesktopToyTestMessage(handle, 514u, 0, Pack(1, 1));
			return (int)((downs != 1 || ups != 1) ? (310 + toy.Kind) : DesktopToyKind.Slide);
		}
		finally
		{
			win.Close();
		}
		static nint Pack(int x, int y)
		{
			return new IntPtr((y << 16) | (x & 0xFFFF));
		}
	}

	private void DragDesktopToy(DesktopToy toy)
	{
		if (!toy.Captured)
		{
			return;
		}
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		System.Drawing.Size dragSize = SystemInformation.DragSize;
		int val = ((toy.Kind != DesktopToyKind.Slide) ? ((int)Math.Ceiling((double)(6 * toy.Bounds.Width) / 156.0)) : 0);
		int val2 = ((toy.Kind != DesktopToyKind.Slide) ? ((int)Math.Ceiling((double)(6 * toy.Bounds.Height) / 112.0)) : 0);
		if (toy.Dragged || NestIsDrag(toy.Press, position, Math.Max(val, dragSize.Width / 2), Math.Max(val2, dragSize.Height / 2)))
		{
			if (!toy.Dragged && _desktopToyActive == toy)
			{
				CancelDesktopToyActivity(Environment.TickCount64);
			}
			toy.Dragged = true;
			Screen screen = Screen.FromPoint(position);
			if (!TaskbarLane.PointerEntered(AsWorkArea(screen.Bounds), position.X, position.Y))
			{
				screen = DesktopToyScreen(toy);
			}
			System.Drawing.Rectangle workingArea = screen.WorkingArea;
			int num = Math.Max(1, workingArea.Width - toy.Bounds.Width);
			toy.Placement = toy.Placement with
			{
				Monitor = screen.DeviceName,
				Ratio = Math.Clamp((double)(position.X - toy.Offset - workingArea.Left) / (double)num, 0.0, 1.0)
			};
			ShowDesktopToy(toy);
		}
	}

	private void FinishDesktopToyPointer(DesktopToy toy, bool click)
	{
		if (!toy.Captured)
		{
			return;
		}
		bool dragged = toy.Dragged;
		toy.Captured = (toy.Dragged = false);
		toy.Art?.ReleaseMouseCapture();
		if (dragged)
		{
			if (click)
			{
				SaveDesktopToys();
			}
			else if ((object)toy.BeforeDrag != null)
			{
				toy.Placement = toy.BeforeDrag;
			}
		}
		else if (click && toy.Placement.Placed && toy.Bounds.Width > 0)
		{
			double x = (double)(toy.Press.X - toy.Bounds.X) * 156.0 / (double)toy.Bounds.Width;
			long tickCount = Environment.TickCount64;
			RequestDesktopToy(toy, x, tickCount);
		}
		toy.BeforeDrag = null;
	}

	private static DesktopToyReadiness DesktopToyGate(bool away, bool sleeping, bool quiet, bool physical, bool otherToy)
	{
		if (!quiet)
		{
			if (!away)
			{
				if (!sleeping)
				{
					if (!otherToy)
					{
						if (!physical)
						{
							return DesktopToyReadiness.Ready;
						}
						return DesktopToyReadiness.Waiting;
					}
					return DesktopToyReadiness.OtherToy;
				}
				return DesktopToyReadiness.Sleeping;
			}
			return DesktopToyReadiness.Away;
		}
		return DesktopToyReadiness.Quiet;
	}

	private DesktopToyReadiness DesktopToyState(DesktopToy toy)
	{
		bool activityAway = ActivityAway;
		bool nestActive = NestActive;
		bool gameQuietActive = GameQuietActive;
		int physical;
		if (!IsDailyActivityPlaying && !BowlEatingActive && !_dragging && !_playingBody && !(_state == "dizzy") && _play == Game.None && !_petClicks.IsPressed)
		{
			Window? foodCursorWindow = _foodCursorWindow;
			if (foodCursorWindow == null || !foodCursorWindow.IsVisible)
			{
				physical = (_yarnInvite.Pressed ? 1 : 0);
				goto IL_009c;
			}
		}
		physical = 1;
		goto IL_009c;
		IL_009c:
		return DesktopToyGate(activityAway, nestActive, gameQuietActive, (byte)physical != 0, _desktopToyActive != null && _desktopToyActive != toy);
	}

	private static void DesktopToyFeedback(DesktopToy toy, double x, long now, string? line, int duration)
	{
		toy.FeedbackX = Math.Clamp(x, 24.0, 132.0);
		toy.FeedbackBusy = line != null;
		toy.FeedbackLine = line;
		toy.FeedbackUntil = now + duration;
		toy.Art?.InvalidateVisual();
	}

	private void RequestDesktopToy(DesktopToy toy, double x, long now)
	{
		(DesktopToy, double, long)? queuedDesktopToy = _queuedDesktopToy;
		if (queuedDesktopToy.HasValue)
		{
			(DesktopToy, double, long) valueOrDefault = queuedDesktopToy.GetValueOrDefault();
			if (valueOrDefault.Item1 != toy)
			{
				valueOrDefault.Item1.FeedbackUntil = 0L;
				valueOrDefault.Item1.Art?.InvalidateVisual();
			}
		}
		_queuedDesktopToy = null;
		if (!ToyShopOwns(DesktopToyKey(toy.Kind)) || !toy.Placement.Placed)
		{
			return;
		}
		Window? window = toy.Window;
		if (window != null && window.IsVisible)
		{
			switch (DesktopToyState(toy))
			{
			case DesktopToyReadiness.Ready:
				DesktopToyFeedback(toy, x, now, UseDesktopToy(toy, x, now) ? null : "暂时过不来", 1000);
				break;
			case DesktopToyReadiness.Waiting:
			case DesktopToyReadiness.OtherToy:
				_queuedDesktopToy = (toy, x, now + 15000);
				DesktopToyFeedback(toy, x, now, "排队中", 15000);
				break;
			case DesktopToyReadiness.Away:
				DesktopToyFeedback(toy, x, now, "豆龙外出中", 1200);
				break;
			case DesktopToyReadiness.Sleeping:
				DesktopToyFeedback(toy, x, now, "豆龙在睡觉", 1200);
				break;
			case DesktopToyReadiness.Quiet:
				break;
			}
		}
	}

	private void RunQueuedDesktopToy(long now)
	{
		(DesktopToy, double, long)? queuedDesktopToy = _queuedDesktopToy;
		if (!queuedDesktopToy.HasValue)
		{
			return;
		}
		(DesktopToy, double, long) valueOrDefault = queuedDesktopToy.GetValueOrDefault();
		if (now < valueOrDefault.Item3 && valueOrDefault.Item1.Placement.Placed)
		{
			Window? window = valueOrDefault.Item1.Window;
			if (window != null && window.IsVisible)
			{
				bool flag;
				switch (DesktopToyState(valueOrDefault.Item1))
				{
				case DesktopToyReadiness.Ready:
					RequestDesktopToy(valueOrDefault.Item1, valueOrDefault.Item2, now);
					return;
				case DesktopToyReadiness.Away:
				case DesktopToyReadiness.Sleeping:
				case DesktopToyReadiness.Quiet:
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					_queuedDesktopToy = null;
					valueOrDefault.Item1.FeedbackUntil = 0L;
					valueOrDefault.Item1.Art?.InvalidateVisual();
				}
				return;
			}
		}
		_queuedDesktopToy = null;
	}

	private bool UseDesktopToy(DesktopToy toy, double x, long now)
	{
		if (ToyShopOwns(DesktopToyKey(toy.Kind)) && toy.Placement.Placed && DesktopToyState(toy) == DesktopToyReadiness.Ready)
		{
			Window? window = toy.Window;
			if (window != null && window.IsVisible)
			{
				PositionDesktopFixtureBehindPet(new WindowInteropHelper(toy.Window).Handle, _handle, 0, 0, 0, 0, geometryChanged: false);
				if (toy == _desktopToyActive)
				{
					if (_desktopToyBegin == 0L)
					{
						if (toy.Kind == DesktopToyKind.Seesaw)
						{
							toy.SeesawPressX = x;
						}
						return true;
					}
					if (now - _desktopToyImpulse < 170)
					{
						return true;
					}
					if (toy.Kind == DesktopToyKind.Swing)
					{
						double num = ((Math.Abs(toy.Velocity) > 0.1) ? Math.Sign(toy.Velocity) : (-Math.Sign(toy.Angle)));
						if (num == 0.0)
						{
							num = 1.0;
						}
						toy.Velocity = Math.Clamp(toy.Velocity + num * 1.9, -3.2, 3.2);
					}
					else
					{
						if (toy.Kind != DesktopToyKind.Seesaw)
						{
							return true;
						}
						toy.Velocity = DesktopToyMotion.PressedSeesaw(toy.Velocity, x);
					}
					_desktopToyImpulse = now;
					if (now - _desktopToyBegin > 1000)
					{
						_desktopToyBegin = now - 1000;
					}
					return true;
				}
				if (_desktopToyActive != null || !TryGetPetRect(out var rect))
				{
					return false;
				}
				Screen screen = Screen.FromRectangle(rect);
				Screen screen2 = DesktopToyScreen(toy);
				if (screen.DeviceName != screen2.DeviceName && NestNextScreen(screen, screen2, rect.Width, rect.Height) == null)
				{
					return false;
				}
				if (_yarnInvite.Active)
				{
					FinishYarnInvite(now, 30000);
				}
				EndRoam(now);
				_desktopToyActive = toy;
				_desktopToyRouteMonitor = screen.DeviceName;
				_desktopToyNextMonitor = null;
				_desktopToyTimeout = now + 22000;
				_desktopToyBegin = 0L;
				_desktopToyImpulse = 0L;
				toy.SeesawPressX = x;
				toy.Angle = (toy.Velocity = 0.0);
				return true;
			}
		}
		return false;
	}

	private bool TickDesktopToys(long now)
	{
		foreach (DesktopToy value in _desktopToys.Values)
		{
			if (value.FeedbackUntil != 0L && now >= value.FeedbackUntil)
			{
				value.FeedbackUntil = 0L;
				value.Art?.InvalidateVisual();
			}
			if (value.Captured)
			{
				DragDesktopToy(value);
				if ((System.Windows.Forms.Control.MouseButtons & MouseButtons.Left) == 0)
				{
					FinishDesktopToyPointer(value, click: true);
				}
			}
		}
		if (now >= _desktopToyCheck)
		{
			_desktopToyCheck = now + 300;
			foreach (DesktopToy value2 in _desktopToys.Values)
			{
				ShowDesktopToy(value2);
			}
		}
		RunQueuedDesktopToy(now);
		DesktopToy desktopToyActive = _desktopToyActive;
		if (desktopToyActive == null)
		{
			return false;
		}
		System.Drawing.Rectangle rect;
		WorkArea workArea;
		int valueOrDefault;
		int num;
		int num2;
		if (DesktopToyState(desktopToyActive) == DesktopToyReadiness.Ready && desktopToyActive.Placement.Placed)
		{
			Window? window = desktopToyActive.Window;
			if (window != null && window.IsVisible && now < _desktopToyTimeout && TryGetPetRect(out rect))
			{
				Screen screen = Screen.AllScreens.FirstOrDefault((Screen s) => s.DeviceName == _desktopToyRouteMonitor) ?? Screen.FromRectangle(rect);
				Screen screen2 = DesktopToyScreen(desktopToyActive);
				workArea = AsWorkArea(screen2.WorkingArea);
				int? lane = GetLane(screen2, rect.Width, rect.Height);
				if (lane.HasValue)
				{
					valueOrDefault = lane.GetValueOrDefault();
					if (workArea.Right - workArea.Left >= rect.Width)
					{
						num = Math.Clamp(desktopToyActive.Bounds.Left + (int)(DesktopToyMotion.Entry(desktopToyActive.Kind) * (double)desktopToyActive.Bounds.Width / 156.0) - rect.Width / 2, workArea.Left, workArea.Right - rect.Width);
						if (_desktopToyBegin == 0L)
						{
							num2 = valueOrDefault;
							if (screen.DeviceName != screen2.DeviceName)
							{
								Screen screen3 = Screen.AllScreens.FirstOrDefault((Screen s) => s.DeviceName == _desktopToyNextMonitor) ?? NestNextScreen(screen, screen2, rect.Width, rect.Height);
								if (screen3 != null)
								{
									lane = GetLane(screen3, rect.Width, rect.Height);
									if (lane.HasValue)
									{
										int valueOrDefault2 = lane.GetValueOrDefault();
										int direction = ((screen3.Bounds.Left >= screen.Bounds.Left) ? 1 : (-1));
										_desktopToyNextMonitor = screen3.DeviceName;
										num = TaskbarLane.TransferEdgeX(AsWorkArea(screen3.WorkingArea), rect.Width, direction, entering: true);
										num2 = valueOrDefault2;
										if (rect.Left == num && rect.Top == num2)
										{
											_desktopToyRouteMonitor = screen3.DeviceName;
											_desktopToyNextMonitor = null;
											return true;
										}
										goto IL_0380;
									}
								}
								CancelDesktopToyActivity(now);
								return false;
							}
							goto IL_0380;
						}
						goto IL_0446;
					}
				}
				CancelDesktopToyActivity(now);
				return false;
			}
		}
		CancelDesktopToyActivity(now);
		return false;
		IL_0380:
		if (rect.Left != num || rect.Top != num2)
		{
			PaintDesktopToyPose((rect.Left <= num) ? DesktopToyPose.WalkRight : DesktopToyPose.WalkLeft, now);
			MoveNative(RoamGeometry.Step(rect.Left, num, 8), RoamGeometry.Step(rect.Top, num2, 8));
			return true;
		}
		_desktopToyBegin = (_desktopToyFrame = now);
		DesktopToy desktopToy = desktopToyActive;
		desktopToy.Velocity = desktopToyActive.Kind switch
		{
			DesktopToyKind.Swing => 2.4, 
			DesktopToyKind.Seesaw => DesktopToyMotion.SeesawPressedVelocity(desktopToyActive.SeesawPressX), 
			_ => 0.0, 
		};
		goto IL_0446;
		IL_0446:
		long num3 = now - _desktopToyBegin;
		double num4 = ((desktopToyActive.Kind == DesktopToyKind.Swing) ? 4900 : 3900);
		double num5 = ((desktopToyActive.Kind == DesktopToyKind.Swing) ? 280 : 300);
		if ((double)num3 >= num5)
		{
			DesktopToyMotion.Advance(desktopToyActive.Kind, ref desktopToyActive.Angle, ref desktopToyActive.Velocity, (double)(now - _desktopToyFrame) / 1000.0, (double)num3 >= num4 - 550.0);
		}
		_desktopToyFrame = now;
		DesktopToySample desktopToySample = DesktopToyMotion.Sample(desktopToyActive.Kind, num3, desktopToyActive.Angle);
		if (desktopToySample.Done)
		{
			CancelDesktopToyActivity(now);
			RewardPlayMood(3, now);
			return true;
		}
		DesktopToyBodyCue? desktopToyBodyCue = DesktopToyBodyPolicy.Select(desktopToyActive.Kind, num3, desktopToyActive.Angle, desktopToyActive.Velocity);
		bool flag = desktopToyBodyCue.HasValue && PaintFurnitureRide(desktopToyBodyCue.Value);
		if (!flag)
		{
			PaintDesktopToyPose(desktopToySample.Pose, num3);
		}
		double num6 = (flag ? DesktopToyBodyPolicy.UnitX(rect.Width, desktopToyBodyCue.Value.AnchorX) : ((double)rect.Width / 2.0));
		double num7 = (flag ? desktopToyBodyCue.Value.SeatOffset : 0.0);
		double num8 = (flag ? DesktopToyBodyPolicy.UnitY(rect.Height, desktopToyBodyCue.Value.AnchorY) : 0.0);
		int num9 = (flag ? ((int)((double)rect.Width * 0.12)) : 0);
		int num10 = Math.Clamp(desktopToyActive.Bounds.Left + (int)Math.Round(desktopToySample.X * (double)desktopToyActive.Bounds.Width / 156.0 - num6), workArea.Left - num9, workArea.Right - rect.Width + num9);
		int num11 = valueOrDefault + (int)Math.Round((desktopToySample.Y - 110.0 + num7) * (double)desktopToyActive.Bounds.Height / 112.0 + num8);
		desktopToyActive.Art?.InvalidateVisual();
		MoveNative(num10, num11);
		UpdateSwingDepth(desktopToyActive, num10, num11, flag);
		return true;
	}

	private void PaintDesktopToyPose(DesktopToyPose pose, long time)
	{
		Frame renderedFrame;
		if (pose == DesktopToyPose.Jump && _jumpFrames.Length != 0)
		{
			renderedFrame = _jumpFrames[Math.Min(_jumpFrames.Length - 1, (int)(Math.Max(0L, time) / 110 % _jumpFrames.Length))] ?? _strips["idle"][0];
		}
		else
		{
			Frame[] array = _strips[pose switch
			{
				DesktopToyPose.WalkRight => "right", 
				DesktopToyPose.WalkLeft => "left", 
				_ => "idle", 
			}];
			renderedFrame = array[(int)(Math.Max(0L, time) / 112 % array.Length)];
		}
		if (_renderedFrame?.Bitmap != renderedFrame.Bitmap)
		{
			SetRenderedFrame(renderedFrame);
		}
	}

	private void CancelDesktopToyActivity(long now)
	{
		ClearSwingDepth();
		DesktopToy desktopToyActive = _desktopToyActive;
		if (desktopToyActive != null)
		{
			_desktopToyActive = null;
			desktopToyActive.Angle = (desktopToyActive.Velocity = 0.0);
			desktopToyActive.Art?.InvalidateVisual();
			if (TryGetPetRect(out var rect))
			{
				AnchorToTaskbar(Screen.FromRectangle(rect));
			}
			SetState("idle", now);
			_nextRoam = now + 10000;
		}
	}

	private bool UpdateTravelPresence(long now)
	{
		TravelTicket travelTicket = FarmCore().State.Travel?.Active;
		if ((object)travelTicket == null)
		{
			Guid? travelSignId = _travelSignId;
			if (travelSignId.HasValue)
			{
				EndFarmSignPress(mayOpen: false);
				_travelSign = null;
				_travelSignId = null;
				SetState("idle", now);
				AutomationProperties.SetName(_pet, "豆龙");
				_nextRoam = now + 10000;
				QueueBubblePosition();
			}
			return false;
		}
		Frame? travelSign;
		if (!(_travelSignId != travelTicket.Id))
		{
			travelSign = _travelSign;
			if (travelSign.HasValue)
			{
				goto IL_0146;
			}
		}
		EndRoam(now);
		_travelSign = ComposeFarmSign("travel", pond: false, TravelJournal.Find(travelTicket.Destination)?.Name ?? "旅行中");
		_travelSignId = travelTicket.Id;
		AutomationProperties.SetName(_pet, "豆龙去旅行");
		QueueBubblePosition();
		goto IL_0146;
		IL_0146:
		travelSign = _travelSign;
		if (travelSign.HasValue)
		{
			Frame valueOrDefault = travelSign.GetValueOrDefault();
			travelSign = _renderedFrame;
			if (!travelSign.HasValue || travelSign.GetValueOrDefault().Bitmap != valueOrDefault.Bitmap)
			{
				SetRenderedFrame(valueOrDefault);
			}
		}
		if (now >= _nextAnchorCheck)
		{
			_nextAnchorCheck = now + 800;
			ClampToScreen();
		}
		return true;
	}

	private void ConfigureTravelMenu(System.Windows.Controls.MenuItem game)
	{
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "旅行手帐…"
		};
		menuItem.Click += delegate
		{
			ShowTravelJournal();
		};
		game.Items.Add(menuItem);
		_travelClock.Tick += delegate
		{
			TickTravel();
		};
		base.ContentRendered += delegate
		{
			_travelClock.Start();
			TickTravel();
		};
		base.Closed += delegate
		{
			_travelClock.Stop();
			StopTravelMedia();
			StopDailyCompletionEvents();
		};
	}

	private void TickTravel()
	{
		DoulongFarmCore doulongFarmCore = FarmCore();
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		TickTravelPrep(doulongFarmCore.State.Travel, utcNow);
		if (TravelJournal.TryArrive(doulongFarmCore.State.Travel, utcNow, out TravelSave result))
		{
			TravelArrival travelArrival = result?.Latest;
			if ((object)travelArrival != null)
			{
				TravelDestination travelDestination = TravelJournal.Find(travelArrival.Destination);
				if ((object)travelDestination != null)
				{
					DoulongCareSave doulongCareSave = CareClock.State.Change(0, TravelJournal.CareCost(travelDestination, travelArrival.Provisions).ReturnMood);
					if (doulongFarmCore.SaveTravel(result, 0, doulongCareSave))
					{
						_travelAbortClickUntil = Environment.TickCount64 + 1250;
						CareClock.State = doulongCareSave;
						_nextTravelMediaScan = 0L;
						UpdateTravelPresence(Environment.TickCount64);
						_farmRefresh?.Invoke();
						_travelAlbumRedraw?.Invoke();
						_wardrobeRefresh?.Invoke();
					}
				}
			}
		}
		TravelArrival travelArrival2 = doulongFarmCore.State.Travel?.Pending;
		if ((object)travelArrival2 != null && TryQueueTravelMedia(travelArrival2) && TravelJournal.TryMarkRead(doulongFarmCore.State.Travel, travelArrival2.Id, out TravelSave result2))
		{
			doulongFarmCore.SaveTravel(result2, 0);
		}
		TickTravelMedia();
		TickDailyCompletionEvents();
		PollWardrobeAvailability();
		_travelRedraw?.Invoke();
	}

	private bool CanShowTravelBubble()
	{
		if (!GameQuietActive && !NestActive && !ActivityAway && _thinkingToken == 0)
		{
			Window? chatPanel = _chatPanel;
			if (chatPanel == null)
			{
				return true;
			}
			return !chatPanel.IsVisible;
		}
		return false;
	}

	private bool TryStartTravel(TravelDestination town, bool automatic, out string error, TravelProvisions? bag = null)
	{
		DoulongFarmCore doulongFarmCore = FarmCore();
		if (!automatic)
		{
			string text = ManualTravelConflict();
			if (text != null)
			{
				error = text;
				return false;
			}
		}
		else
		{
			if (IsDailyActivityPlaying || _desktopToyActive != null || ActivityAway || NestActive || GameQuietActive || _farmVisitPending || _pondVisitPending || _play != Game.None || BowlEatingActive || _thinkingToken != 0 || _dragging || _playingBody || _submitGate.IsBusy)
			{
				error = "豆龙正在忙，等她回桌面再出发吧。";
				return false;
			}
			if (automatic && (!ProactiveEventsEnabled || !CareClock.State.CanVisit))
			{
				error = "豆龙现在想休息一下。";
				return false;
			}
		}
		if (!doulongFarmCore.TryBookTravel(town, CareClock.State, bag, DateTimeOffset.UtcNow, Guid.NewGuid(), out DoulongCareSave after, out error, automatic))
		{
			if (error.Length == 0)
			{
				error = "这趟暂时出发不了。";
			}
			return false;
		}
		if (!automatic && (_farmVisitPending || _pondVisitPending))
		{
			_manualTravelOutingRevision++;
		}
		CareClock.State = after;
		UpdateTravelPresence(Environment.TickCount64);
		_farmRefresh?.Invoke();
		_pondRefresh?.Invoke();
		_travelRedraw?.Invoke();
		_wardrobeRefresh?.Invoke();
		return true;
	}

	internal static int CheckTravelStatusAndSign()
	{
		TravelDestination travelDestination = TravelJournal.Find("park");
		TravelDestination town = TravelJournal.Find("beach");
		DoulongCareSave doulongCareSave = TravelJournal.ChargeTripCare(travelDestination, new DoulongCareSave(3, 30, 2));
		if (doulongCareSave != new DoulongCareSave(0, 30, 0) || TravelJournal.ChargeTripCare(travelDestination, new DoulongCareSave(30, 30, 25)) != new DoulongCareSave(25, 30, 17))
		{
			return 211;
		}
		if (TravelJournal.ChargeTripCare(town, new DoulongCareSave(88, 84, 92)) != new DoulongCareSave(76, 84, 74))
		{
			return 212;
		}
		string text = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Doulong-Travel-Test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		string text2 = System.IO.Path.Combine(text, "farm.json");
		try
		{
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(text2);
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			if (!doulongFarmCore.SavePond(new PondSave(new PondCast[4]), -15) || doulongFarmCore.State.Coins != 0)
			{
				return 213;
			}
			if (doulongFarmCore.TryBookTravel(town, new DoulongCareSave(3, 30, 2), null, utcNow, Guid.NewGuid(), out DoulongCareSave _, out string issue) || (object)doulongFarmCore.State.Travel != null)
			{
				return 214;
			}
			if (doulongFarmCore.TryBookTravel(travelDestination, new DoulongCareSave(3, 30, 2), null, utcNow, Guid.NewGuid(), out DoulongCareSave after2, out issue) && !(after2 != doulongCareSave))
			{
				TravelSave travel = doulongFarmCore.State.Travel;
				if ((object)travel != null && doulongFarmCore.State.Coins == 0 && !(new DoulongFarmCore(text2).State.Care != doulongCareSave))
				{
					if (TravelJournal.TryArrive(travel, utcNow.AddSeconds(299.0), out TravelSave _) || !TravelJournal.TryArrive(travel, utcNow.AddMinutes(5.0), out TravelSave result2) || (object)result2?.Active != null || !doulongFarmCore.SaveTravel(result2, 0, doulongCareSave.Change(0, TravelJournal.CareCost(travelDestination).ReturnMood)) || new DoulongFarmCore(text2).State.Care != new DoulongCareSave(0, 34, 0))
					{
						return 216;
					}
					Frame frame = ComposeFarmSign("travel", pond: false, travelDestination.Name);
					if (frame.Bitmap.PixelWidth <= 0 || frame.Bitmap.PixelHeight <= 0 || !frame.Bitmap.IsFrozen)
					{
						return 217;
					}
					return 0;
				}
			}
			return 215;
		}
		finally
		{
			File.Delete(text2);
			Directory.Delete(text, recursive: false);
		}
	}

	private static System.Windows.Controls.Button TravelCandyButton(string label, bool primary = false)
	{
		System.Windows.Controls.Button button = BookButton(label, primary);
		button.Template = TravelCandyTemplate.Value;
		button.FocusVisualStyle = null;
		button.HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center;
		button.VerticalContentAlignment = VerticalAlignment.Center;
		return button;
	}

	private void ShowTravelJournal()
	{
		Window travelJournal = _travelJournal;
		if (travelJournal != null)
		{
			travelJournal.Activate();
			return;
		}
		SolidColorBrush ink = new SolidColorBrush(System.Windows.Media.Color.FromRgb(64, 45, 84));
		SolidColorBrush background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 249, 234));
		SolidColorBrush background2 = new SolidColorBrush(System.Windows.Media.Color.FromRgb(229, 216, 246));
		SolidColorBrush shell = new SolidColorBrush(System.Windows.Media.Color.FromRgb(92, 68, 123));
		new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 253, 247));
		Window window = new Window
		{
			Title = "豆龙旅行手帐",
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Width = 716.0,
			SizeToContent = SizeToContent.Height,
			Background = System.Windows.Media.Brushes.Transparent,
			AllowsTransparency = true,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			ShowInTaskbar = false,
			Topmost = true
		};
		_travelJournal = window;
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(18.0),
			Background = background
		};
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true,
			Background = background,
			Margin = new Thickness(0.0, 0.0, 0.0, 9.0)
		};
		System.Windows.Controls.Button close = TravelCandyButton("×");
		close.Width = 36.0;
		close.Height = 35.0;
		close.Padding = new Thickness(0.0, 0.0, 0.0, 3.0);
		close.FontSize = 20.0;
		close.Margin = new Thickness(0.0);
		close.VerticalAlignment = VerticalAlignment.Center;
		DockPanel.SetDock(close, Dock.Right);
		close.Click += delegate
		{
			window.Close();
		};
		dockPanel.Children.Add(close);
		StackPanel sceneNav = SceneNavigation(PlayScene.Travel, window);
		DockPanel.SetDock(sceneNav, Dock.Right);
		dockPanel.Children.Add(sceneNav);
		TextBlock textBlock = Word("旅行手帐", 28.0, heavy: true);
		textBlock.Margin = new Thickness(0.0, 2.0, 0.0, 0.0);
		dockPanel.Children.Add(textBlock);
		UseDragHeader(window, dockPanel, "travel-journal", () => close.IsMouseOver || sceneNav.IsMouseOver);
		stackPanel.Children.Add(dockPanel);
		DockPanel dockPanel2 = new DockPanel
		{
			LastChildFill = true
		};
		System.Windows.Controls.Button button = TravelCandyButton("旅行相册");
		button.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
		DockPanel.SetDock(button, Dock.Right);
		button.Click += delegate
		{
			ShowTravelAlbum();
		};
		dockPanel2.Children.Add(button);
		stackPanel.Children.Add(dockPanel2);
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
		stackPanel2.Children.Add(Word("旅途行囊", 17.0, heavy: true));
		Grid bagGrid = new Grid
		{
			Margin = new Thickness(0.0, 5.0, 0.0, 0.0)
		};
		bagGrid.ColumnDefinitions.Add(new ColumnDefinition());
		bagGrid.ColumnDefinitions.Add(new ColumnDefinition());
		TravelProvisions travelProvisions = FarmCore().State.Travel?.Packed;
		TravelProvisionSlot fishStock = new TravelProvisionSlot
		{
			IsFish = true,
			Key = travelProvisions?.Fish
		};
		TravelProvisionSlot cropStock = new TravelProvisionSlot
		{
			Key = travelProvisions?.Crop
		};
		BitmapSource?[] fishIcons = PondIcons();
		string error = "";
		stackPanel2.Children.Add(bagGrid);
		TextBlock packedStatus = Word("", 13.0);
		packedStatus.Margin = new Thickness(0.0, 5.0, 0.0, 3.0);
		stackPanel2.Children.Add(packedStatus);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		System.Windows.Controls.Button prepare = TravelCandyButton("备好行囊");
		System.Windows.Controls.Button clearPack = TravelCandyButton("清空行囊");
		clearPack.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		stackPanel3.Children.Add(prepare);
		stackPanel3.Children.Add(clearPack);
		stackPanel2.Children.Add(stackPanel3);
		stackPanel.Children.Add(stackPanel2);
		TextBlock hints = Word("", 14.0);
		hints.Margin = new Thickness(1.0, 7.0, 1.0, 0.0);
		System.Windows.Controls.ProgressBar progress = new System.Windows.Controls.ProgressBar
		{
			Height = 9.0,
			Minimum = 0.0,
			Maximum = 100.0,
			Value = 0.0,
			Visibility = Visibility.Collapsed,
			Background = background2,
			Foreground = shell,
			BorderThickness = new Thickness(0.0),
			Margin = new Thickness(1.0, 6.0, 1.0, 0.0)
		};
		AutomationProperties.SetName(progress, "旅行进度");
		System.Windows.Controls.Button go = TravelCandyButton("去旅行", primary: true);
		go.Padding = new Thickness(18.0, 6.0, 18.0, 7.0);
		go.FontSize = 16.0;
		go.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
		go.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
		Guid AbortShownTripId = default(Guid);
		go.Click += delegate
		{
			if (!(AbortShownTripId == Guid.Empty))
			{
				TryAbortTravel(AbortShownTripId, out error);
				Redraw();
			}
			else if (_travelAbortClickUntil <= Environment.TickCount64 && SlotsAvailable())
			{
				TravelProvisions bag = PickBag();
				TickTravel();
				int? num = FarmCore().PackedTravelValue(bag);
				if (num.HasValue)
				{
					int valueOrDefault = num.GetValueOrDefault();
					TravelDestination town = TravelJournal.PickDestination(valueOrDefault, Random.Shared);
					if (TryStartTravel(town, automatic: false, out error, bag))
					{
						fishStock.Key = (cropStock.Key = null);
						error = "";
					}
					Redraw();
				}
				else
				{
					error = "所选补给已经不在仓库，请重新选择。";
					Redraw();
				}
			}
		};
		stackPanel.Children.Add(go);
		stackPanel.Children.Add(hints);
		stackPanel.Children.Add(progress);
		prepare.Click += delegate
		{
			if (SlotsAvailable())
			{
				FarmCore().TryPrepareTravelPack(PickBag(), out error);
				Redraw();
			}
		};
		clearPack.Click += delegate
		{
			if (FarmCore().TryPrepareTravelPack(null, out error))
			{
				fishStock.Key = (cropStock.Key = null);
			}
			Redraw();
		};
		window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				window.Close();
			}
		};
		window.Content = new Border
		{
			Padding = new Thickness(3.0),
			CornerRadius = new CornerRadius(16.0),
			Background = shell,
			Child = new Border
			{
				CornerRadius = new CornerRadius(13.0),
				Background = background,
				Child = stackPanel
			}
		};
		_travelRedraw = Redraw;
		window.Closed += delegate
		{
			_travelJournal = null;
			_travelRedraw = null;
		};
		AddProvisionSlot("鱼获", 0, fishStock);
		AddProvisionSlot("作物", 1, cropStock);
		TickTravel();
		Redraw();
		window.Show();
		void AddProvisionSlot(string label, int column, TravelProvisionSlot slot)
		{
			StackPanel stackPanel4 = new StackPanel
			{
				Margin = new Thickness((column != 0) ? 5 : 0, 0.0, (column == 0) ? 5 : 0, 0.0)
			};
			stackPanel4.Children.Add(Word(label, 13.0, heavy: true));
			slot.Well = TravelCandyButton(" ");
			slot.Well.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
			slot.Well.HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch;
			slot.Well.Margin = new Thickness(0.0, 3.0, 0.0, 4.0);
			slot.Well.MinHeight = 55.0;
			slot.Well.Click += delegate
			{
				slot.Key = null;
				error = "";
				Redraw();
			};
			stackPanel4.Children.Add(slot.Well);
			slot.Shelf = new WrapPanel
			{
				MinHeight = 52.0
			};
			stackPanel4.Children.Add(WrapGrowingShelf(slot.Shelf, this, "旅行行囊物品列表", 137.0));
			Grid.SetColumn(stackPanel4, column);
			bagGrid.Children.Add(stackPanel4);
		}
		TravelProvisions PickBag()
		{
			return new TravelProvisions(fishStock.Key, cropStock.Key);
		}
		void Redraw()
		{
			DoulongFarmCore doulongFarmCore = FarmCore();
			TravelSave travelSave = TravelJournal.Read(doulongFarmCore.State.Travel);
			Dictionary<string, int> fish = doulongFarmCore.State.Pond?.Inventory;
			RefreshPicker(fishStock, new ProvisionChoice[1]
			{
				new ProvisionChoice(null, "不带鱼获")
			}.Concat(from x in DoulongPondCore.Species.Where(delegate(PondSpecies x)
				{
					Dictionary<string, int> dictionary = fish;
					return dictionary != null && dictionary.GetValueOrDefault(x.Key) > 0;
				})
				select new ProvisionChoice(x.Key, x.Name, fish[x.Key])).ToArray());
			Dictionary<string, int> crops = doulongFarmCore.State.CropInventory;
			RefreshPicker(cropStock, new ProvisionChoice[1]
			{
				new ProvisionChoice(null, "不带作物")
			}.Concat(from x in DoulongFarmCore.Crops.Where(delegate(FarmCrop x)
				{
					Dictionary<string, int> dictionary = crops;
					return dictionary != null && dictionary.GetValueOrDefault(x.Key) > 0;
				})
				select new ProvisionChoice(x.Key, x.ProductName, crops[x.Key])).ToArray());
			TravelProvisions travelProvisions2 = PickBag();
			int? num = doulongFarmCore.PackedTravelValue(travelProvisions2);
			bool flag = SlotsAvailable() && num.HasValue;
			prepare.IsEnabled = doulongFarmCore.Ready && flag && (travelProvisions2.Fish != null || travelProvisions2.Crop != null);
			clearPack.IsEnabled = doulongFarmCore.Ready && (object)travelSave.Packed != null;
			TravelProvisions packed = travelSave.Packed;
			bool flag2 = (object)packed != null && packed == travelProvisions2;
			bool flag3 = (object)travelSave.Packed != null && !doulongFarmCore.PackedTravelValue(travelSave.Packed).HasValue;
			prepare.Content = (flag2 ? "已备好" : "备好行囊");
			prepare.IsEnabled = prepare.IsEnabled && !flag2;
			packedStatus.Visibility = ((!flag3) ? Visibility.Collapsed : Visibility.Visible);
			if (flag3)
			{
				packedStatus.Text = "行囊库存不足";
			}
			go.IsEnabled = flag && doulongFarmCore.Ready && TravelJournal.IsValid(travelSave) && (object)travelSave.Active == null && (object)travelSave.Pending == null;
			TravelTicket active = travelSave.Active;
			if ((object)active != null)
			{
				TravelDestination travelDestination = TravelJournal.Find(active.Destination);
				if ((object)travelDestination != null)
				{
					TimeSpan timeSpan = active.DueUtc - DateTimeOffset.UtcNow;
					progress.Visibility = Visibility.Visible;
					double num2 = Math.Max(1.0, (active.DueUtc - active.DepartedUtc).TotalSeconds);
					progress.Value = 100.0 * Math.Clamp(1.0 - timeSpan.TotalSeconds / num2, 0.0, 1.0);
					go.Content = "中止旅行";
					AbortShownTripId = active.Id;
					go.IsEnabled = true;
					go.ToolTip = "立即回到桌面；本次不发旅行奖励，已使用的行囊不会返还。";
					int num3 = (int)Math.Clamp(Math.Ceiling(timeSpan.TotalSeconds), 0.0, 2100.0);
					hints.Text = $"豆龙在{travelDestination.Name} · {num3 / 60}:{num3 % 60:00} 后回来";
					return;
				}
			}
			progress.Visibility = Visibility.Collapsed;
			go.Content = "去旅行";
			AbortShownTripId = Guid.Empty;
			go.ToolTip = null;
			if (_travelAbortClickUntil > Environment.TickCount64)
			{
				go.IsEnabled = false;
			}
			hints.Text = ((error.Length != 0) ? error : (flag ? $"{TravelJournal.DistanceName(TravelJournal.DistanceForFood(num.Value))} · 补给价值 {num.Value}" : "所选补给已经不在仓库，请重新选择。"));
		}
		void RefreshPicker(TravelProvisionSlot slot, ProvisionChoice[] options)
		{
			if (slot.Well.Content is Grid && slot.DrawnKey == slot.Key && slot.Options.SequenceEqual(options))
			{
				return;
			}
			slot.Options = options;
			slot.DrawnKey = slot.Key;
			ProvisionChoice provisionChoice = options.FirstOrDefault((ProvisionChoice x) => x.Key == slot.Key);
			Grid grid = new Grid
			{
				ColumnDefinitions = 
				{
					new ColumnDefinition
					{
						Width = new GridLength(43.0)
					},
					new ColumnDefinition()
				},
				Children = { (UIElement)SupplyArt(slot, slot.Key, 36.0) }
			};
			TextBlock textBlock2 = Word((provisionChoice?.Key != null) ? provisionChoice.Label : ((slot.Key == null) ? "空槽" : "库存不足"), 14.0, heavy: true);
			textBlock2.VerticalAlignment = VerticalAlignment.Center;
			Grid.SetColumn(textBlock2, 1);
			grid.Children.Add(textBlock2);
			PaintCandy(slot.Well, provisionChoice?.Key != null);
			if (provisionChoice?.Key != null)
			{
				textBlock2.Foreground = System.Windows.Media.Brushes.White;
			}
			slot.Well.Content = grid;
			slot.Well.IsEnabled = slot.Key != null;
			slot.Well.ToolTip = ((slot.Key == null) ? null : "移除补给");
			AutomationProperties.SetName(slot.Well, (slot.IsFish ? "鱼获" : "作物") + "槽 · " + textBlock2.Text);
			slot.Shelf.Children.Clear();
			if (options.Length == 1)
			{
				TextBlock textBlock3 = Word("仓库暂无", 12.0);
				textBlock3.Opacity = 0.65;
				textBlock3.Margin = new Thickness(4.0, 9.0, 0.0, 0.0);
				slot.Shelf.Children.Add(textBlock3);
			}
			foreach (ProvisionChoice choice in options.Where((ProvisionChoice x) => x.Key != null))
			{
				System.Windows.Controls.Button button2 = TravelCandyButton(" ", choice.Key == slot.Key);
				button2.Margin = new Thickness(0.0, 0.0, 5.0, 4.0);
				button2.Padding = new Thickness(5.0, 3.0, 5.0, 3.0);
				Grid grid2 = new Grid
				{
					Width = 47.0,
					Height = 43.0
				};
				grid2.Children.Add(SupplyArt(slot, choice.Key, 35.0));
				Border element = new Border
				{
					Child = new TextBlock
					{
						Text = $"×{choice.Count}",
						Foreground = System.Windows.Media.Brushes.White,
						FontSize = 10.0
					},
					Background = shell,
					CornerRadius = new CornerRadius(6.0),
					Padding = new Thickness(3.0, 0.0, 3.0, 1.0),
					HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
					VerticalAlignment = VerticalAlignment.Bottom
				};
				grid2.Children.Add(element);
				button2.Content = grid2;
				button2.ToolTip = choice.Label;
				AutomationProperties.SetName(button2, $"{choice.Label}，库存 {choice.Count}");
				button2.Click += delegate
				{
					slot.Key = ((slot.Key == choice.Key) ? null : choice.Key);
					error = "";
					Redraw();
				};
				slot.Shelf.Children.Add(button2);
			}
		}
		bool SlotsAvailable()
		{
			if (fishStock.Options.Any((ProvisionChoice x) => x.Key == fishStock.Key))
			{
				return cropStock.Options.Any((ProvisionChoice x) => x.Key == cropStock.Key);
			}
			return false;
		}
		FrameworkElement SupplyArt(TravelProvisionSlot slot, string? key, double size)
		{
			BitmapSource bitmapSource = null;
			if (slot.IsFish)
			{
				PondSpecies pondSpecies = DoulongPondCore.Kind(key);
				if ((object)pondSpecies != null && pondSpecies.Sprite >= 0 && pondSpecies.Sprite < fishIcons.Length)
				{
					bitmapSource = fishIcons[pondSpecies.Sprite];
					goto IL_0072;
				}
			}
			if (!slot.IsFish)
			{
				FarmCrop farmCrop = DoulongFarmCore.Crop(key);
				if ((object)farmCrop != null)
				{
					return CropProduceVisual(farmCrop.Key, size, size);
				}
			}
			goto IL_0072;
			IL_0072:
			if (bitmapSource != null)
			{
				System.Windows.Controls.Image obj = new System.Windows.Controls.Image
				{
					Source = bitmapSource,
					Width = size,
					Height = size,
					Stretch = Stretch.Uniform,
					IsHitTestVisible = false
				};
				RenderOptions.SetBitmapScalingMode(obj, BitmapScalingMode.HighQuality);
				return obj;
			}
			System.Windows.Shapes.Path path = new System.Windows.Shapes.Path
			{
				Width = size,
				Height = size,
				Stretch = Stretch.Uniform,
				IsHitTestVisible = false,
				Stroke = ink,
				StrokeThickness = 1.0,
				Fill = ((key == null) ? System.Windows.Media.Brushes.Transparent : (slot.IsFish ? System.Windows.Media.Brushes.LightSkyBlue : System.Windows.Media.Brushes.SandyBrown)),
				Data = Geometry.Parse(slot.IsFish ? "M 2,14 Q 11,3 24,13 L 33,7 L 32,22 L 24,16 Q 12,27 2,14 Z M 9,13 L 10,13" : "M 8,31 Q 8,22 11,14 Q 18,7 24,13 Q 24,21 8,31 Z M 19,11 Q 18,3 25,2 L 24,10 L 31,5 L 28,13 L 21,14")
			};
			if (key == null)
			{
				path.Opacity = 0.35;
			}
			return path;
		}
		TextBlock Word(string text, double size = 15.0, bool heavy = false)
		{
			return new TextBlock
			{
				Text = text,
				FontSize = size,
				Foreground = ink,
				TextWrapping = TextWrapping.Wrap,
				FontWeight = (heavy ? FontWeights.SemiBold : FontWeights.Normal),
				FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI")
			};
		}
	}

	private static int ExtraCropRow(string? key)
	{
		if (!(key == "corn"))
		{
			if (key == "blueberry")
			{
				return 1;
			}
			return -1;
		}
		return 0;
	}

	private static BitmapSource? ExtraCropTile(string? key, int col)
	{
		int num = ExtraCropRow(key);
		if (num < 0 || col < 0 || col >= 4)
		{
			return null;
		}
		return ExtraCropAtlas.Value[num * 4 + col];
	}

	private static BitmapSource?[] LoadExtraCropAtlas()
	{
		BitmapSource[] array = new BitmapSource[8];
		BitmapSource bitmapSource = FarmReadArt("Doulong-Extra-Crops.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 128 || bitmapSource.PixelHeight < 64 || bitmapSource.PixelWidth > 8192 || bitmapSource.PixelHeight > 4096 || bitmapSource.PixelWidth * 10 < 12 * bitmapSource.PixelHeight || bitmapSource.PixelWidth * 10 > 34 * bitmapSource.PixelHeight)
		{
			return array;
		}
		for (int i = 0; i < 8; i++)
		{
			int num = i % 4 * bitmapSource.PixelWidth / 4;
			int num2 = i / 4 * bitmapSource.PixelHeight / 2;
			int num3 = (i % 4 + 1) * bitmapSource.PixelWidth / 4 - num;
			int num4 = (i / 4 + 1) * bitmapSource.PixelHeight / 2 - num2;
			CroppedBitmap source = new CroppedBitmap(bitmapSource, new Int32Rect(num, num2, num3, num4));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
			int num5 = num3 * 4;
			byte[] array2 = new byte[num5 * num4];
			formatConvertedBitmap.CopyPixels(array2, num5, 0);
			int num6 = num3;
			int num7 = -1;
			int num8 = num4;
			int num9 = -1;
			for (int j = 0; j < num4; j++)
			{
				for (int k = 0; k < num3; k++)
				{
					if (array2[j * num5 + k * 4 + 3] >= 120)
					{
						num6 = Math.Min(num6, k);
						num7 = Math.Max(num7, k);
						num8 = Math.Min(num8, j);
						num9 = Math.Max(num9, j);
					}
				}
			}
			if (num7 - num6 >= 8 && num9 - num8 >= 8)
			{
				int num10 = Math.Max(3, num3 / 28);
				num6 = Math.Max(0, num6 - num10);
				num7 = Math.Min(num3 - 1, num7 + num10);
				num8 = Math.Max(0, num8 - num10);
				num9 = Math.Min(num4 - 1, num9 + num10);
				CroppedBitmap croppedBitmap = new CroppedBitmap(source, new Int32Rect(num6, num8, num7 - num6 + 1, num9 - num8 + 1));
				croppedBitmap.Freeze();
				array[i] = croppedBitmap;
			}
		}
		return array;
	}

	private static FrameworkElement ExtraCropVisual(string key, int col, double w, double h, double glyphSize)
	{
		BitmapSource bitmapSource = ExtraCropTile(key, col);
		if (bitmapSource != null)
		{
			System.Windows.Controls.Image obj = new System.Windows.Controls.Image
			{
				Source = bitmapSource,
				Width = w,
				Height = h,
				Stretch = Stretch.Uniform,
				IsHitTestVisible = false
			};
			RenderOptions.SetBitmapScalingMode(obj, BitmapScalingMode.HighQuality);
			return obj;
		}
		return new TextBlock
		{
			Text = ((col == 1) ? "\ud83c\udf31" : (DoulongFarmCore.Crop(key)?.Glyph ?? "\ud83c\udf31")),
			Width = w,
			Height = h,
			FontSize = glyphSize,
			TextAlignment = TextAlignment.Center,
			FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Microsoft YaHei UI"),
			IsHitTestVisible = false
		};
	}

	private void OpenCropWarehouse()
	{
		Window cropWarehouse = _cropWarehouse;
		if (cropWarehouse != null)
		{
			cropWarehouse.Activate();
			return;
		}
		DoulongFarmCore core = FarmCore();
		SolidColorBrush ink = Tone(69, 47, 98);
		SolidColorBrush muted = Tone(112, 82, 137);
		SolidColorBrush background = Tone(byte.MaxValue, 247, 226);
		SolidColorBrush background2 = Tone(236, 222, 249);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(14.0)
		};
		System.Windows.Controls.Button close = PetButton("×", primary: false);
		Grid grid = TitleRow("农场仓库", "", close);
		stackPanel.Children.Add(grid);
		Grid grid2 = new Grid
		{
			Margin = new Thickness(0.0, 10.0, 0.0, 5.0)
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(157.0)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		StackPanel groups = new StackPanel
		{
			Margin = new Thickness(5.0)
		};
		StackPanel detail = new StackPanel
		{
			Margin = new Thickness(6.0),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center
		};
		ScrollViewer groupsView = WarehouseScroller(groups, Math.Clamp(SystemParameters.WorkArea.Height - 180.0, 155.0, 236.0));
		Border element = new Border
		{
			Background = background2,
			CornerRadius = new CornerRadius(12.0),
			Child = groupsView,
			Padding = new Thickness(4.0),
			Margin = new Thickness(0.0, 0.0, 9.0, 0.0)
		};
		Border element2 = new Border
		{
			Background = background,
			CornerRadius = new CornerRadius(12.0),
			Child = detail,
			Padding = new Thickness(9.0),
			MinHeight = 183.0
		};
		Grid.SetColumn(element2, 1);
		grid2.Children.Add(element);
		grid2.Children.Add(element2);
		stackPanel.Children.Add(grid2);
		TextBlock notice = PetText("", 12.0, muted);
		stackPanel.Children.Add(notice);
		Window win = PetChrome("农场仓库", 478.0, stackPanel);
		_cropWarehouse = win;
		UseDragHeader(win, grid, "crop-warehouse", () => close.IsMouseOver);
		win.ContentRendered += delegate
		{
			if (!RestoreUiWindowPosition(win, "crop-warehouse"))
			{
				PinNearPet(win, above: true);
			}
		};
		close.Click += delegate
		{
			win.Close();
		};
		win.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				win.Close();
			}
		};
		string selected = null;
		string previous = null;
		DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		clock.Tick += delegate
		{
			Refresh();
		};
		win.Closed += delegate
		{
			clock.Stop();
			_cropWarehouse = null;
		};
		Refresh();
		win.Show();
		clock.Start();
		static FrameworkElement CropArt(FarmCrop crop, double size)
		{
			return CropProduceVisual(crop.Key, size, size);
		}
		void Refresh()
		{
			FarmCrop[] array = DoulongFarmCore.Crops.Where((FarmCrop c) => core.CropCount(c.Key) > 0).ToArray();
			if (selected == null || !array.Any((FarmCrop c) => c.Key == selected))
			{
				selected = array.FirstOrDefault()?.Key;
			}
			string text = selected + ":" + core.State.Coins + ":" + string.Join(",", array.Select((FarmCrop c) => c.Key + core.CropCount(c.Key)));
			if (!(previous == text))
			{
				previous = text;
				double verticalOffset = groupsView.VerticalOffset;
				groups.Children.Clear();
				detail.Children.Clear();
				WarehouseReturnOffset(groupsView, verticalOffset);
				if (array.Length == 0)
				{
					groups.Children.Add(PetText("仓库空空的", 14.0, ink));
				}
				else
				{
					FarmCrop[] array2 = array;
					foreach (FarmCrop crop in array2)
					{
						StackPanel stackPanel2 = new StackPanel
						{
							Orientation = System.Windows.Controls.Orientation.Horizontal
						};
						stackPanel2.Children.Add(CropArt(crop, 31.0));
						stackPanel2.Children.Add(PetText($"{crop.ProductName} ×{core.CropCount(crop.Key)}", 12.0, ink));
						System.Windows.Controls.Button button = PetButton("", crop.Key == selected);
						button.Content = stackPanel2;
						button.Margin = new Thickness(0.0, 2.0, 0.0, 3.0);
						button.Click += delegate
						{
							selected = crop.Key;
							notice.Text = "";
							Refresh();
						};
						groups.Children.Add(button);
					}
					FarmCrop item = DoulongFarmCore.Crop(selected);
					if ((object)item != null)
					{
						detail.Children.Add(CropArt(item, 92.0));
						detail.Children.Add(PetText($"{item.ProductName} · 库存 {core.CropCount(item.Key)}", 19.0, ink));
						detail.Children.Add(PetText($"售价 {item.Yield} 金币／份", 13.0, muted));
						System.Windows.Controls.Button button2 = PetButton($"卖出 1 份  ＋{item.Yield}", primary: true);
						button2.IsEnabled = core.Ready && core.State.Coins <= 1000000 - item.Yield;
						button2.Click += delegate
						{
							if (core.SellCropOne(item.Key, out string status))
							{
								_farmRefresh?.Invoke();
								_pondRefresh?.Invoke();
							}
							notice.Text = status;
							Refresh();
						};
						detail.Children.Add(button2);
					}
				}
			}
		}
	}

	private static (string Title, string File, System.Windows.Media.Color Tint)[] MapSpots()
	{
		return new(string, string, System.Windows.Media.Color)[9]
		{
			("农场", "Doulong-Farm-Scene.png", System.Windows.Media.Color.FromRgb(123, 164, 104)),
			("鱼塘", "Doulong-Pond-Scene.png", System.Windows.Media.Color.FromRgb(103, 162, 186)),
			("旅行", "Doulong-Travel-Postcards.png", System.Windows.Media.Color.FromRgb(172, 123, 171)),
			("补给商店", "", System.Windows.Media.Color.FromRgb(227, 159, 187)),
			("玩具商店", "toy-store", System.Windows.Media.Color.FromRgb(239, 205, 231)),
			("扭蛋机", "Doulong-Capsule-Machine.png", System.Windows.Media.Color.FromRgb(228, 204, 243)),
			("刮刮卡", "Doulong-Map-Scratch.png", System.Windows.Media.Color.FromRgb(244, 219, 197)),
			("日常消费", "Doulong-Map-Daily.png", System.Windows.Media.Color.FromRgb(245, 208, 217)),
			("衣柜", "Doulong-Map-Wardrobe.png", System.Windows.Media.Color.FromRgb(221, 205, 238))
		};
	}

	private void QueueGameMapWarmup()
	{
		base.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, (Action)delegate
		{
			if (_gameMap == null && base.IsLoaded && !base.Dispatcher.HasShutdownStarted)
			{
				WarmGameMap(GetGameMap());
			}
		});
	}

	private void OpenDoulongGameMap()
	{
		Window gameMap = GetGameMap();
		if (!gameMap.IsVisible)
		{
			gameMap.Show();
		}
		gameMap.Activate();
	}

	private Window GetGameMap()
	{
		Window gameMap = _gameMap;
		if (gameMap != null)
		{
			return gameMap;
		}
		Window window = CreateGameMap(GameMapRoutes(), delegate(Window map, DockPanel header, System.Windows.Controls.Button close)
		{
			UseDragHeader(map, header, "game-map", () => close.IsMouseOver || (header.Children.Count == 3 && header.Children[1].IsMouseOver));
		}, OpenWorkShift);
		_gameMap = window;
		window.Closed += delegate
		{
			if (_gameMap == window)
			{
				_gameMap = null;
			}
		};
		return window;
	}

	private Action[] GameMapRoutes()
	{
		return new Action[9] { OpenDoulongFarm, OpenDoulongPond, ShowTravelJournal, OpenDoulongShop, OpenToyShop, ShowCapsuleMachine, OpenDoulongScratchCard, OpenDoulongDailyShop, OpenDoulongWardrobe };
	}

	private static void WarmGameMap(Window window)
	{
		new WindowInteropHelper(window).EnsureHandle();
		if (window.Content is FrameworkElement frameworkElement)
		{
			frameworkElement.Measure(new System.Windows.Size(window.Width, double.PositiveInfinity));
			frameworkElement.Arrange(new System.Windows.Rect(0.0, 0.0, window.Width, frameworkElement.DesiredSize.Height));
		}
	}

	private static Window CreateGameMap(Action[] routes, Action<Window, DockPanel, System.Windows.Controls.Button>? setupDrag = null, Action? openWork = null)
	{
		Window window = new Window
		{
			Title = "豆龙的游戏地图",
			Width = 793.0,
			SizeToContent = SizeToContent.Height,
			ResizeMode = ResizeMode.NoResize,
			WindowStyle = WindowStyle.None,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			ShowInTaskbar = false,
			Topmost = true
		};
		SolidColorBrush background = Tone(byte.MaxValue, 249, 240);
		SolidColorBrush color = Tone(70, 46, 97);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(20.0, 17.0, 20.0, 19.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 12.0),
			Background = System.Windows.Media.Brushes.Transparent
		};
		System.Windows.Controls.Button button = PetButton("×", primary: false);
		button.Width = 35.0;
		button.Height = 32.0;
		DockPanel.SetDock(button, Dock.Right);
		dockPanel.Children.Add(button);
		if (openWork != null)
		{
			System.Windows.Controls.Button button2 = TravelCandyButton("去打工", primary: true);
			button2.Height = 32.0;
			button2.Margin = new Thickness(4.0, 0.0, 7.0, 0.0);
			DockPanel.SetDock(button2, Dock.Right);
			dockPanel.Children.Add(button2);
			button2.Click += delegate
			{
				window.Hide();
				openWork();
			};
		}
		TextBlock textBlock = PetText("豆龙的游戏地图", 25.0, color);
		textBlock.FontWeight = FontWeights.SemiBold;
		dockPanel.Children.Add(textBlock);
		button.Click += delegate
		{
			window.Hide();
		};
		setupDrag?.Invoke(window, dockPanel, button);
		stackPanel.Children.Add(dockPanel);
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 3,
			Rows = 3
		};
		(string, string, System.Windows.Media.Color)[] array = MapSpots();
		System.Windows.Controls.Image[] images = new System.Windows.Controls.Image[array.Length];
		for (int num = 0; num < array.Length; num++)
		{
			(string, string, System.Windows.Media.Color) tuple = array[num];
			Action open = routes[num];
			System.Windows.Controls.Button button3 = PetButton(" ", primary: false);
			button3.Margin = new Thickness(5.0, 4.0, 5.0, 4.0);
			button3.Padding = new Thickness(0.0);
			button3.HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch;
			button3.VerticalContentAlignment = VerticalAlignment.Stretch;
			Grid grid = new Grid
			{
				Height = 140.0,
				ClipToBounds = true
			};
			System.Windows.Controls.Image image = new System.Windows.Controls.Image
			{
				Stretch = ((num >= 3) ? Stretch.Uniform : Stretch.UniformToFill),
				Margin = ((num >= 3) ? new Thickness(9.0, 7.0, 9.0, 38.0) : new Thickness(0.0)),
				IsHitTestVisible = false
			};
			images[num] = image;
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(10.0),
				Background = new SolidColorBrush(tuple.Item3),
				Child = image
			});
			grid.Children.Add(new Border
			{
				VerticalAlignment = VerticalAlignment.Bottom,
				Height = 53.0,
				IsHitTestVisible = false,
				Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromArgb(0, 33, 22, 45), System.Windows.Media.Color.FromArgb(219, 33, 22, 45), 90.0)
			});
			TextBlock textBlock2 = PetText(tuple.Item1 + "  ›", 20.0, System.Windows.Media.Brushes.White);
			textBlock2.FontWeight = FontWeights.SemiBold;
			textBlock2.VerticalAlignment = VerticalAlignment.Bottom;
			textBlock2.Margin = new Thickness(12.0, 0.0, 0.0, 12.0);
			textBlock2.IsHitTestVisible = false;
			grid.Children.Add(textBlock2);
			button3.Content = grid;
			AutomationProperties.SetName(button3, tuple.Item1);
			button3.Click += delegate
			{
				window.Hide();
				open();
			};
			uniformGrid.Children.Add(button3);
		}
		stackPanel.Children.Add(uniformGrid);
		window.Content = new Border
		{
			Background = background,
			BorderBrush = Tone(166, 131, 196),
			BorderThickness = new Thickness(2.0),
			CornerRadius = new CornerRadius(20.0),
			Child = stackPanel
		};
		window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				window.Hide();
			}
		};
		bool closed = false;
		window.Closed += delegate
		{
			closed = true;
		};
		if (MapPreviewCache.IsValueCreated && MapPreviewCache.Value.IsCompletedSuccessfully)
		{
			ApplyMapPreviews(images, MapPreviewCache.Value.Result);
		}
		else
		{
			window.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(LoadArt));
		}
		return window;
		async void LoadArt()
		{
			try
			{
				BitmapSource[] previews = await MapPreviewCache.Value;
				if (!closed)
				{
					ApplyMapPreviews(images, previews);
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is InvalidOperationException || ex is UnauthorizedAccessException || ex is NotSupportedException) ? 1 : 0) != 0)
			{
			}
		}
	}

	private static void ApplyMapPreviews(System.Windows.Controls.Image[] images, BitmapSource?[] previews)
	{
		for (int i = 0; i < images.Length && i < previews.Length; i++)
		{
			images[i].Source = previews[i];
		}
	}

	private static Task<BitmapSource?[]> StartMapPreviews()
	{
		TaskCompletionSource<BitmapSource?[]> done = new TaskCompletionSource<BitmapSource[]>(TaskCreationOptions.RunContinuationsAsynchronously);
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				(string, string, System.Windows.Media.Color)[] array = MapSpots();
				BitmapSource[] array2 = new BitmapSource[array.Length];
				BitmapSource bitmapSource = ReadMapPreview("Doulong-Shop-Trim-Painted.png", 512);
				for (int i = 0; i < array.Length; i++)
				{
					string item = array[i].Item2;
					BitmapSource bitmapSource2 = ((item.Length != 0 && !(item == "toy-store")) ? ReadMapPreview(item, (i == 2) ? 1024 : 512) : ((bitmapSource != null && bitmapSource.PixelWidth == 512 && bitmapSource.PixelHeight == 512) ? CopyMapPixels(new CroppedBitmap(bitmapSource, new Int32Rect((item.Length != 0) ? 256 : 0, 0, 256, 256))) : MapStoreFallback()));
					if (i == 2 && bitmapSource2 != null && bitmapSource2.PixelWidth > 2)
					{
						bitmapSource2 = CopyMapPixels(new CroppedBitmap(bitmapSource2, new Int32Rect(0, 0, bitmapSource2.PixelWidth / 2, bitmapSource2.PixelHeight)));
					}
					if (bitmapSource2 != null && !bitmapSource2.IsFrozen)
					{
						bitmapSource2.Freeze();
					}
					array2[i] = bitmapSource2;
				}
				done.TrySetResult(array2);
			}
			catch (Exception exception)
			{
				done.TrySetException(exception);
			}
		});
		thread.IsBackground = true;
		thread.Name = "Doulong map previews";
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		return done.Task;
	}

	private static BitmapSource CopyMapPixels(BitmapSource input)
	{
		FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(input, PixelFormats.Pbgra32, null, 0.0);
		checked
		{
			int num = formatConvertedBitmap.PixelWidth * 4;
			byte[] pixels = new byte[num * formatConvertedBitmap.PixelHeight];
			formatConvertedBitmap.CopyPixels(pixels, num, 0);
			BitmapSource bitmapSource = BitmapSource.Create(formatConvertedBitmap.PixelWidth, formatConvertedBitmap.PixelHeight, 96.0, 96.0, PixelFormats.Pbgra32, null, pixels, num);
			bitmapSource.Freeze();
			return bitmapSource;
		}
	}

	private static BitmapSource? ReadMapPreview(string file, int pixels)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "ui", file));
			if (!fileInfo.Exists || fileInfo.Length > 24000000 || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return null;
			}
			using FileStream streamSource = fileInfo.OpenRead();
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.DecodePixelWidth = pixels;
			bitmapImage.StreamSource = streamSource;
			bitmapImage.EndInit();
			if (bitmapImage.PixelWidth > 4096 || bitmapImage.PixelHeight > 4096)
			{
				return null;
			}
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch (Exception ex) when (((ex is IOException || ex is InvalidOperationException || ex is NotSupportedException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	internal static int CheckGameMapLatency()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		(string, string, System.Windows.Media.Color)[] array = MapSpots();
		int i;
		for (i = 0; i < array.Length; i++)
		{
			if (MapSpotArt(array[i].Item2) == null)
			{
				return 232;
			}
		}
		long elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
		stopwatch.Restart();
		Task<BitmapSource[]> value = MapPreviewCache.Value;
		long elapsedMilliseconds2 = stopwatch.ElapsedMilliseconds;
		if (!value.Wait(TimeSpan.FromSeconds(10L)))
		{
			return 233;
		}
		BitmapSource[] result = value.Result;
		long elapsedMilliseconds3 = stopwatch.ElapsedMilliseconds;
		if (result.Length != 9)
		{
			return 234;
		}
		int[] array2 = new int[7] { 0, 1, 2, 5, 6, 7, 8 };
		i = 0;
		BitmapSource bitmapSource;
		while (i < array2.Length)
		{
			int num = array2[i];
			bitmapSource = result[num];
			if (bitmapSource != null && bitmapSource.IsFrozen)
			{
				int pixelWidth = bitmapSource.PixelWidth;
				if (pixelWidth >= 24 && pixelWidth <= 512 && bitmapSource.PixelHeight >= 24)
				{
					i++;
					continue;
				}
			}
			return 235;
		}
		bitmapSource = result[3];
		if (bitmapSource != null && bitmapSource.IsFrozen)
		{
			bitmapSource = result[4];
			if (bitmapSource != null && bitmapSource.IsFrozen)
			{
				if (value != MapPreviewCache.Value)
				{
					return 237;
				}
				Console.WriteLine($"map_original_ms={elapsedMilliseconds};dispatch_ms={elapsedMilliseconds2};previews_ms={elapsedMilliseconds3}");
				return 0;
			}
		}
		return 236;
	}

	internal static int CheckGameMapReuse()
	{
		int opened = 0;
		Action[] array = new Action[9];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = delegate
			{
				opened++;
			};
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		Window window = CreateGameMap(array);
		window.ShowActivated = false;
		window.Opacity = 0.0;
		try
		{
			if (window.IsVisible)
			{
				return 238;
			}
			WarmGameMap(window);
			long elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
			if (window.IsVisible)
			{
				return 239;
			}
			nint handle = new WindowInteropHelper(window).Handle;
			if (handle == IntPtr.Zero)
			{
				return 240;
			}
			long[] array2 = new long[7];
			UniformGrid uniformGrid = (UniformGrid)((StackPanel)((Border)window.Content).Child).Children[1];
			if (uniformGrid.Children.Count != 9)
			{
				return 241;
			}
			for (int num = 0; num < array2.Length; num++)
			{
				stopwatch.Restart();
				window.Show();
				window.UpdateLayout();
				array2[num] = stopwatch.ElapsedMilliseconds;
				if (!window.IsVisible || new WindowInteropHelper(window).Handle != handle)
				{
					return 242;
				}
				System.Windows.Controls.Button button = (System.Windows.Controls.Button)uniformGrid.Children[num];
				button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
				if (window.IsVisible || opened != num + 1)
				{
					return 243;
				}
			}
			System.Windows.Controls.Button button2 = (System.Windows.Controls.Button)((DockPanel)((StackPanel)((Border)window.Content).Child).Children[0]).Children[0];
			window.Show();
			button2.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button2));
			if (window.IsVisible || opened != array2.Length)
			{
				return 244;
			}
			Console.WriteLine($"map_prepare_ms={elapsedMilliseconds};first_show_ms={array2[0]};reopens_ms={string.Join(",", array2[1..])}");
			return 0;
		}
		finally
		{
			window.Close();
		}
	}

	private static BitmapSource? MapSpotArt(string file)
	{
		if (file == "toy-store")
		{
			return ToyShopPreview("store");
		}
		if (file.Length != 0)
		{
			return FarmReadArt(file);
		}
		BitmapSource bitmapSource = ShopIcon("storefront");
		if (bitmapSource != null)
		{
			return bitmapSource;
		}
		return MapStoreFallback();
	}

	private static BitmapSource MapStoreFallback()
	{
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			System.Windows.Media.LinearGradientBrush brush = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 223, 233), System.Windows.Media.Color.FromRgb(238, 194, 222), 90.0);
			drawingContext.DrawRectangle(brush, null, new System.Windows.Rect(0.0, 0.0, 220.0, 230.0));
			drawingContext.DrawEllipse(Paint(244, 178, 202), null, new System.Windows.Point(110.0, 198.0), 128.0, 39.0);
			drawingContext.DrawRoundedRectangle(Paint(byte.MaxValue, 245, 232), new System.Windows.Media.Pen(Paint(179, 116, 151), 3.0), new System.Windows.Rect(33.0, 76.0, 154.0, 96.0), 12.0, 12.0);
			drawingContext.DrawRoundedRectangle(Paint(byte.MaxValue, 205, 171), new System.Windows.Media.Pen(Paint(179, 116, 151), 2.0), new System.Windows.Rect(115.0, 108.0, 48.0, 64.0), 8.0, 8.0);
			drawingContext.DrawEllipse(Paint(190, 134, 111), null, new System.Windows.Point(125.0, 139.0), 2.8, 2.8);
			drawingContext.DrawRoundedRectangle(Paint(202, 227, 235), new System.Windows.Media.Pen(Paint(179, 116, 151), 2.0), new System.Windows.Rect(50.0, 103.0, 48.0, 35.0), 6.0, 6.0);
			drawingContext.DrawLine(new System.Windows.Media.Pen(Paint(byte.MaxValue, 245, 238), 3.0), new System.Windows.Point(74.0, 104.0), new System.Windows.Point(74.0, 137.0));
			drawingContext.DrawLine(new System.Windows.Media.Pen(Paint(byte.MaxValue, 245, 238), 3.0), new System.Windows.Point(51.0, 121.0), new System.Windows.Point(97.0, 121.0));
			drawingContext.DrawGeometry(Paint(209, 132, 173), null, Geometry.Parse("M 31,62 L 45,39 175,39 190,62 196,82 24,82 Z"));
			for (int i = 0; i < 7; i++)
			{
				double x = 25.0 + (double)i * 24.3;
				drawingContext.DrawRoundedRectangle(((i & 1) == 0) ? Paint(byte.MaxValue, 233, 220) : Paint(243, 162, 191), null, new System.Windows.Rect(x, 61.0, 23.4, 29.0), 9.0, 9.0);
			}
			drawingContext.DrawEllipse(Paint(253, 226, 244), null, new System.Windows.Point(171.0, 30.0), 11.0, 11.0);
			drawingContext.DrawEllipse(Paint(254, 236, 229), null, new System.Windows.Point(35.0, 25.0), 6.0, 6.0);
			drawingContext.DrawEllipse(Paint(254, 236, 229), null, new System.Windows.Point(187.0, 46.0), 4.0, 4.0);
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(220, 230, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
		static System.Windows.Media.Brush Paint(byte r, byte g, byte b)
		{
			return Tone(r, g, b);
		}
	}

	internal static int CheckMapShopRoutes()
	{
		if (PaintedShopTrim.IsValueCreated)
		{
			return 72;
		}
		Task<BitmapSource[]> value = MapPreviewCache.Value;
		if (!value.Wait(TimeSpan.FromSeconds(10L)) || value.Result[3] == null || value.Result[4] == null)
		{
			return 73;
		}
		if (PaintedShopTrim.IsValueCreated)
		{
			return 74;
		}
		string text = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Doulong-shop-route-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		PetWindow petWindow = new PetWindow(shopSmoke: true)
		{
			_doulongFarm = new DoulongFarmCore(System.IO.Path.Combine(text, "farm.json"))
		};
		Window window = CreateGameMap(petWindow.GameMapRoutes());
		window.Opacity = 0.0;
		window.ShowActivated = false;
		try
		{
			UniformGrid uniformGrid = (UniformGrid)((StackPanel)((Border)window.Content).Child).Children[1];
			int[] array = new int[4] { 4, 3, 4, 3 };
			foreach (int num in array)
			{
				window.Show();
				window.UpdateLayout();
				System.Windows.Controls.Button button = (System.Windows.Controls.Button)uniformGrid.Children[num];
				button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
				Window window2 = ((num == 3) ? petWindow._gardenShopWindow : petWindow._toyShop);
				if (window.IsVisible || window2 == null || !window2.IsVisible)
				{
					return 75 + num;
				}
				window2.UpdateLayout();
				if (window2.ActualWidth < 200.0 || window2.ActualHeight < 100.0)
				{
					return 80 + num;
				}
				window2.Close();
			}
			return 0;
		}
		finally
		{
			petWindow._gardenShopWindow?.Close();
			petWindow._toyShop?.Close();
			window.Close();
			petWindow.Close();
			string[] files = Directory.GetFiles(text);
			for (int i = 0; i < files.Length; i++)
			{
				File.Delete(files[i]);
			}
			Directory.Delete(text);
		}
	}

	internal static int CheckGameMapArt()
	{
		(string, string, System.Windows.Media.Color)[] array = MapSpots();
		if (array.Length != 9)
		{
			return 232;
		}
		(string, string, System.Windows.Media.Color)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			BitmapSource bitmapSource = MapSpotArt(array2[i].Item2);
			if (bitmapSource == null || bitmapSource.PixelWidth < 24 || bitmapSource.PixelHeight < 24)
			{
				return 233;
			}
		}
		return 0;
	}

	private bool QueueGameNoticeIfQuiet(Action show)
	{
		if (!_gameQuiet)
		{
			return false;
		}
		_gameNotices.Enqueue(show);
		return true;
	}

	private void SaveGameFocus()
	{
		string text = null;
		try
		{
			string gamePreferenceFile = GamePreferenceFile;
			DirectoryInfo directoryInfo = Directory.CreateDirectory(System.IO.Path.GetDirectoryName(gamePreferenceFile));
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) == 0 && (!File.Exists(gamePreferenceFile) || (File.GetAttributes(gamePreferenceFile) & FileAttributes.ReparsePoint) == 0))
			{
				text = System.IO.Path.Combine(directoryInfo.FullName, Guid.NewGuid().ToString("N") + ".game.tmp");
				using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					JsonSerializer.Serialize(fileStream, _gamePreference);
					fileStream.Flush(flushToDisk: true);
				}
				File.Move(text, gamePreferenceFile, overwrite: true);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			if (text != null)
			{
				try
				{
					File.Delete(text);
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
	}

	private void ConfigureGameFocus(System.Windows.Controls.MenuItem parent)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(GamePreferenceFile);
			if (fileInfo.Exists && fileInfo.Length <= 384 && (fileInfo.Attributes & FileAttributes.ReparsePoint) == 0)
			{
				GamePreference gamePreference = JsonSerializer.Deserialize<GamePreference>(File.ReadAllText(fileInfo.FullName));
				if ((object)gamePreference != null && GameFocusPolicy.CanChoose(gamePreference.Game))
				{
					_gamePreference = gamePreference;
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "打游戏模式"
		};
		parent.Items.Add(menuItem);
		_gameManual = new System.Windows.Controls.MenuItem
		{
			Header = "现在开启（本次）",
			IsCheckable = true
		};
		_gameAuto = new System.Windows.Controls.MenuItem
		{
			Header = "打开指定游戏时自动开启",
			IsCheckable = true,
			IsEnabled = (_gamePreference.Game != null),
			IsChecked = _gamePreference.Auto
		};
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
		{
			Header = "选择游戏：点后 6 秒内切到游戏"
		};
		_gameConfirm = new System.Windows.Controls.MenuItem
		{
			Header = "没有待确认的游戏",
			IsEnabled = false
		};
		System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem
		{
			Header = "忘记已选游戏"
		};
		System.Windows.Controls.MenuItem[] array = new System.Windows.Controls.MenuItem[5] { _gameManual, _gameAuto, menuItem2, _gameConfirm, menuItem3 };
		foreach (System.Windows.Controls.MenuItem newItem in array)
		{
			menuItem.Items.Add(newItem);
		}
		menuItem2.Click += delegate
		{
			_gameLearnAt = Environment.TickCount64 + 6000;
			_gameCandidate = null;
			Labels();
		};
		_gameConfirm.Click += delegate
		{
			if (GameFocusPolicy.CanChoose(_gameCandidate))
			{
				_gamePreference = new GamePreference(Auto: true, _gameCandidate);
				_gameCandidate = null;
				SaveGameFocus();
				Labels();
				UpdateGameFocus();
			}
		};
		menuItem3.Click += delegate
		{
			_gamePreference = new GamePreference(Auto: false, null);
			_gameCandidate = null;
			_gameLearnAt = 0L;
			SaveGameFocus();
			Labels();
			UpdateGameFocus();
		};
		_gameAuto.Click += delegate
		{
			_gamePreference = _gamePreference with
			{
				Auto = _gameAuto.IsChecked
			};
			SaveGameFocus();
			UpdateGameFocus();
		};
		_gameManual.Click += delegate
		{
			UpdateGameFocus();
		};
		_gameFocusClock.Tick += delegate
		{
			if (_gameLearnAt != 0L && Environment.TickCount64 >= _gameLearnAt)
			{
				_gameLearnAt = 0L;
				string text = GameForegroundExe();
				_gameCandidate = (GameFocusPolicy.CanChoose(text) ? text : null);
				Labels();
			}
			UpdateGameFocus();
			if (!_gameQuiet && _gameNotices.TryDequeue(out Action result))
			{
				result();
			}
		};
		base.ContentRendered += delegate
		{
			UpdateGameFocus();
			_gameFocusClock.Start();
		};
		base.Closed += delegate
		{
			_gameClosed = true;
			_gameFocusClock.Stop();
			_gameNotices.Clear();
		};
		Labels();
		void Labels()
		{
			System.Windows.Controls.MenuItem? gameAuto = _gameAuto;
			string game = _gamePreference.Game;
			gameAuto.Header = ((game != null) ? ("打开 " + game + " 时自动开启") : "打开指定游戏时自动开启");
			_gameAuto.IsEnabled = _gamePreference.Game != null;
			_gameAuto.IsChecked = _gamePreference.Auto;
			System.Windows.Controls.MenuItem? gameConfirm = _gameConfirm;
			string gameCandidate = _gameCandidate;
			gameConfirm.Header = ((gameCandidate != null) ? ("确认选择：" + gameCandidate) : ((_gameLearnAt != 0L) ? "正在等你切换游戏…" : "没有待确认的游戏"));
			_gameConfirm.IsEnabled = _gameCandidate != null;
		}
	}

	private void UpdateGameFocus()
	{
		if (!_gameClosed)
		{
			bool flag = GameFocusPolicy.Active(_gameManual?.IsChecked ?? false, _gamePreference.Auto, _gamePreference.Game, _gamePreference.Auto ? GameForegroundExe() : null);
			if (_gameQuiet != flag)
			{
				_gameQuiet = flag;
				OnGameFocusTransition?.Invoke(flag);
			}
		}
	}

	private static string? GameForegroundExe()
	{
		nint num = GameForegroundWindow();
		if (num == IntPtr.Zero || GameWindowProcess(num, out var pid) == 0 || pid == 0 || pid == (uint)Environment.ProcessId)
		{
			return null;
		}
		try
		{
			using Process process = Process.GetProcessById((int)pid);
			return process.ProcessName;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	[DllImport("user32.dll", EntryPoint = "GetForegroundWindow")]
	private static extern nint GameForegroundWindow();

	[DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
	private static extern uint GameWindowProcess(nint hwnd, out uint pid);

	private void ApplyGameQuiet(bool quiet)
	{
		if (quiet)
		{
			_chatterRun?.Cancel();
			CloseInterestLens();
			int? goalX = _goalX;
			if (goalX.HasValue || _bridgeDestination != null)
			{
				EndRoam(Environment.TickCount64);
			}
			if (_yarnInvite.Active)
			{
				FinishYarnInvite(Environment.TickCount64, 30000);
			}
			if (_play != Game.None)
			{
				StopPetPlay(Environment.TickCount64);
			}
			if (_state == "idle" && !_playingBody && !NestActive && !ActivityAway && !BowlEatingActive && _careDraw < 0 && _thinkingToken == 0)
			{
				SetState("idle", Environment.TickCount64);
			}
			else
			{
				RefreshGaze();
			}
			_gameBubbleVisible = _bubble?.IsVisible ?? false;
			if (_gameBubbleVisible)
			{
				_bubble?.Hide();
			}
			if (_foodCursorWindow != null)
			{
				_foodCursorWindow.Hide();
				CloseFoodClickShields();
			}
		}
		else
		{
			if (_gameBubbleVisible && _bubble != null)
			{
				_bubble.ShowActivated = false;
				_bubble.Show();
				QueueBubblePosition();
			}
			_gameBubbleVisible = false;
		}
		UpdateEmptyNest();
		UpdateFoodBowl();
	}

	private void UpdateSupplyRestock(long monotonic)
	{
		if (monotonic < _nextSupplyStockCheck)
		{
			return;
		}
		_nextSupplyStockCheck = monotonic + 1100;
		DoulongFarmCore doulongFarmCore = FarmCore();
		if (doulongFarmCore.EnsureShopStock(DateTimeOffset.UtcNow))
		{
			ShopStock shop = doulongFarmCore.State.Shop;
			if ((object)shop != null)
			{
				long? observedSupplyWindow = _observedSupplyWindow;
				int num;
				if (observedSupplyWindow.HasValue)
				{
					long valueOrDefault = observedSupplyWindow.GetValueOrDefault();
					num = ((shop.Window > valueOrDefault) ? 1 : 0);
				}
				else
				{
					num = 0;
				}
				_observedSupplyWindow = shop.Window;
				if (num != 0)
				{
					_pendingSupplyRestock = !doulongFarmCore.ShopAutoPurchase;
					if (doulongFarmCore.ShopAutoPurchase)
					{
						_farmRefresh?.Invoke();
						_pondRefresh?.Invoke();
					}
				}
			}
		}
		if (doulongFarmCore.ShopAutoPurchase)
		{
			_pendingSupplyRestock = false;
		}
		else if (_pendingSupplyRestock && !GameQuietActive && !ActivityAway && !NestActive)
		{
			_pendingSupplyRestock = false;
			AppendPersistentBubble("小铺补货啦！");
		}
	}

	internal static int CheckAutoSupplyUi()
	{
		System.Windows.Controls.CheckBox checkBox = new System.Windows.Controls.CheckBox
		{
			Style = AutoSupplyCheckboxStyle.Value,
			Content = "自动补货",
			IsChecked = false
		};
		checkBox.Measure(new System.Windows.Size(160.0, 34.0));
		checkBox.Arrange(new System.Windows.Rect(0.0, 0.0, 160.0, 34.0));
		checkBox.ApplyTemplate();
		if (!(checkBox.Template.FindName("TickMark", checkBox) is FrameworkElement { Visibility: Visibility.Collapsed } frameworkElement))
		{
			return 304;
		}
		checkBox.IsChecked = true;
		checkBox.UpdateLayout();
		if (frameworkElement.Visibility != Visibility.Visible)
		{
			return 305;
		}
		return 0;
	}

	private void OpenDoulongShop()
	{
		Window gardenShopWindow = _gardenShopWindow;
		if (gardenShopWindow != null)
		{
			gardenShopWindow.Activate();
			return;
		}
		System.Windows.Media.Brush purple = Ink(78, 49, 105);
		System.Windows.Media.Brush soft = Ink(122, 90, 145);
		System.Windows.Media.Brush cream = Ink(byte.MaxValue, 251, 243);
		System.Windows.Media.Brush edge = Ink(198, 163, 218);
		Window win = new Window
		{
			Title = "豆龙的小铺",
			Width = 556.0,
			SizeToContent = SizeToContent.Height,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			Topmost = true,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen
		};
		_gardenShopWindow = win;
		if (_shopSmoke)
		{
			win.Opacity = 0.0;
			win.ShowActivated = false;
		}
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(15.0, 11.0, 15.0, 11.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true,
			Background = System.Windows.Media.Brushes.Transparent
		};
		System.Windows.Controls.Button close = TravelCandyButton("×");
		close.FontSize = 20.0;
		close.Margin = new Thickness(0.0);
		close.Click += delegate
		{
			win.Close();
		};
		DockPanel.SetDock(close, Dock.Right);
		dockPanel.Children.Add(close);
		TextBlock wallet = Text("", 15.0, purple, bold: true);
		wallet.Margin = new Thickness(0.0, 0.0, 10.0, 0.0);
		wallet.VerticalAlignment = VerticalAlignment.Center;
		DockPanel.SetDock(wallet, Dock.Right);
		dockPanel.Children.Add(wallet);
		dockPanel.Children.Add(ShopHeading("补给商店", purple, 0));
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(PaintedShopDivider(185.0));
		UseDragHeader(win, dockPanel, "garden-shop", () => close.IsMouseOver);
		DockPanel dockPanel2 = new DockPanel
		{
			LastChildFill = true,
			Margin = new Thickness(3.0, 6.0, 3.0, 0.0)
		};
		System.Windows.Controls.Button expand = TravelCandyButton("开一格", primary: true);
		expand.Margin = new Thickness(0.0);
		DockPanel.SetDock(expand, Dock.Right);
		dockPanel2.Children.Add(expand);
		TextBlock slots = Text("", 13.0, soft, bold: true);
		slots.VerticalAlignment = VerticalAlignment.Center;
		dockPanel2.Children.Add(slots);
		stackPanel.Children.Add(dockPanel2);
		long expandUnlockAt = 0L;
		int displayedSlots = 0;
		UniformGrid rack = new UniformGrid
		{
			Columns = 2,
			Margin = new Thickness(0.0, 9.0, 0.0, 2.0)
		};
		ScrollViewer shelfScroll = new ScrollViewer
		{
			Content = rack,
			MaxHeight = 445.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		stackPanel.Children.Add(shelfScroll);
		DockPanel dockPanel3 = new DockPanel
		{
			LastChildFill = true,
			Margin = new Thickness(4.0, 5.0, 4.0, 0.0)
		};
		System.Windows.Controls.CheckBox auto = new System.Windows.Controls.CheckBox
		{
			Content = "自动补货",
			Style = AutoSupplyCheckboxStyle.Value,
			VerticalAlignment = VerticalAlignment.Center
		};
		DockPanel.SetDock(auto, Dock.Right);
		dockPanel3.Children.Add(auto);
		TextBlock countdown = Text("", 12.0, soft, bold: true);
		countdown.VerticalAlignment = VerticalAlignment.Center;
		countdown.Margin = new Thickness(7.0, 0.0, 11.0, 0.0);
		DockPanel.SetDock(countdown, Dock.Right);
		dockPanel3.Children.Add(countdown);
		TextBlock result = Text("", 13.0, purple, bold: true);
		dockPanel3.Children.Add(result);
		stackPanel.Children.Add(dockPanel3);
		System.Windows.Media.LinearGradientBrush background = new System.Windows.Media.LinearGradientBrush(new GradientStopCollection
		{
			new GradientStop(System.Windows.Media.Color.FromRgb(247, 224, 251), 0.0),
			new GradientStop(System.Windows.Media.Color.FromRgb(byte.MaxValue, 242, 249), 0.53),
			new GradientStop(System.Windows.Media.Color.FromRgb(249, 219, 232), 1.0)
		}, new System.Windows.Point(0.0, 0.0), new System.Windows.Point(1.0, 1.0));
		win.Content = new Border
		{
			CornerRadius = new CornerRadius(17.0),
			Background = background,
			BorderBrush = edge,
			BorderThickness = new Thickness(1.5),
			Child = stackPanel
		};
		string displayed = "";
		auto.Click += delegate
		{
			DoulongFarmCore doulongFarmCore = FarmCore();
			if (doulongFarmCore.SetShopAutoPurchase(auto.IsChecked == true, DateTimeOffset.UtcNow))
			{
				_pendingSupplyRestock = false;
				_observedSupplyWindow = doulongFarmCore.State.Shop?.Window;
				result.Text = "";
			}
			else
			{
				result.Text = "未能保存自动补货设置。";
			}
			Redraw();
		};
		expand.Click += delegate
		{
			long tickCount = Environment.TickCount64;
			if (tickCount >= expandUnlockAt)
			{
				expandUnlockAt = tickCount + Math.Max(650, SystemInformation.DoubleClickTime + 50);
				DoulongFarmCore doulongFarmCore = FarmCore();
				double offset = shelfScroll.VerticalOffset;
				doulongFarmCore.TryExpandShop(displayedSlots, DateTimeOffset.UtcNow, out string message);
				result.Text = message;
				Redraw();
				win.Dispatcher.InvokeAsync(delegate
				{
					if (win.IsVisible)
					{
						shelfScroll.ScrollToVerticalOffset(offset);
					}
				}, DispatcherPriority.Loaded);
			}
		};
		DispatcherTimer timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		timer.Tick += delegate
		{
			Redraw();
		};
		win.Closed += delegate
		{
			timer.Stop();
			_gardenShopWindow = null;
		};
		win.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				win.Close();
			}
		};
		Redraw();
		win.Show();
		timer.Start();
		FrameworkElement CountChip(string value, System.Windows.Media.Brush color)
		{
			TextBlock textBlock = Text(value, 12.0, soft, bold: true);
			textBlock.TextWrapping = TextWrapping.NoWrap;
			return new Border
			{
				Child = textBlock,
				Background = color,
				BorderBrush = Ink(250, 237, 246),
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(8.0),
				Padding = new Thickness(5.0, 2.0, 5.0, 2.0),
				Margin = new Thickness(0.0, 0.0, 3.0, 0.0)
			};
		}
		static System.Windows.Media.Brush Ink(byte r, byte g, byte b)
		{
			return new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
		}
		FrameworkElement Picture(string key, bool seed)
		{
			Grid grid = new Grid
			{
				Width = 86.0,
				Height = 84.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Center
			};
			System.Windows.Media.Color endColor = key switch
			{
				"carrot" => System.Windows.Media.Color.FromRgb(247, 226, 190), 
				"strawberry" => System.Windows.Media.Color.FromRgb(252, 214, 226), 
				"sunflower" => System.Windows.Media.Color.FromRgb(250, 226, 161), 
				"corn" => System.Windows.Media.Color.FromRgb(254, 234, 170), 
				"blueberry" => System.Windows.Media.Color.FromRgb(217, 220, 253), 
				"goldfish" => System.Windows.Media.Color.FromRgb(252, 230, 190), 
				"koi" => System.Windows.Media.Color.FromRgb(244, 213, 237), 
				"bluefish" => System.Windows.Media.Color.FromRgb(216, 222, byte.MaxValue), 
				_ => System.Windows.Media.Color.FromRgb(243, 229, 252), 
			};
			System.Windows.Media.LinearGradientBrush background2 = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromArgb(115, byte.MaxValue, byte.MaxValue, byte.MaxValue), endColor, 90.0);
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(22.0),
				Background = background2,
				BorderBrush = Ink(250, 235, 249),
				BorderThickness = new Thickness(1.0),
				Margin = new Thickness(3.0, 4.0, 4.0, 4.0)
			});
			BitmapSource bitmapSource = ShopIcon(key);
			if (bitmapSource != null)
			{
				System.Windows.Controls.Image image = new System.Windows.Controls.Image
				{
					Source = bitmapSource,
					Width = 79.0,
					Height = 78.0,
					Stretch = Stretch.Uniform,
					IsHitTestVisible = false
				};
				RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
				grid.Children.Add(image);
			}
			else
			{
				TextBlock textBlock = Text((ExtraCropRow(key) < 0) ? (seed ? "种" : "饵") : (DoulongFarmCore.Crop(key)?.Glyph ?? "种"), 22.0, purple, bold: true);
				textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
				textBlock.VerticalAlignment = VerticalAlignment.Center;
				grid.Children.Add(textBlock);
			}
			return grid;
		}
		void Redraw()
		{
			DoulongFarmCore farm = FarmCore();
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			ShopOffer[] array = farm.ShopView(utcNow);
			auto.IsChecked = farm.ShopAutoPurchase;
			auto.IsEnabled = farm.Ready;
			wallet.Text = $"{farm.State.Coins} 金币";
			displayedSlots = farm.ShopShelfSlots;
			int? shopNextExpansionCost = farm.ShopNextExpansionCost;
			slots.Text = $"货架 {displayedSlots} / {SupplyShop.MaxSlots}";
			expand.Visibility = ((!shopNextExpansionCost.HasValue) ? Visibility.Collapsed : Visibility.Visible);
			if (shopNextExpansionCost.HasValue)
			{
				int valueOrDefault = shopNextExpansionCost.GetValueOrDefault();
				expand.Content = $"开一格 · {valueOrDefault} 金币";
				AutomationProperties.SetName(expand, $"开一格，{valueOrDefault} 金币");
				expand.IsEnabled = farm.Ready && farm.State.Coins >= valueOrDefault && Environment.TickCount64 >= expandUnlockAt;
			}
			int num = (int)Math.Clamp(Math.Ceiling((farm.ShopNextRefresh(utcNow) - utcNow).TotalSeconds), 0.0, 86400.0);
			countdown.Text = ((num >= 3600) ? $"{num / 3600}:{num / 60 % 60:00}:{num % 60:00} 后补货" : $"{num / 60}:{num % 60:00} 后补货");
			string text = string.Join("|", array.Select((ShopOffer shopOffer) => $"{shopOffer.Key}:{shopOffer.Price}:{shopOffer.Stock}:{shopOffer.Owned}:{farm.State.Coins >= shopOffer.Price}:{farm.Ready}"));
			if (!(text == displayed) || rack.Children.Count <= 0)
			{
				displayed = text;
				rack.Children.Clear();
				ShopOffer[] array2 = array;
				foreach (ShopOffer item in array2)
				{
					StackPanel stackPanel2 = new StackPanel
					{
						Margin = new Thickness(7.0, 6.0, 7.0, 7.0)
					};
					DockPanel dockPanel4 = new DockPanel
					{
						LastChildFill = true,
						Margin = new Thickness(0.0, 0.0, 0.0, 5.0)
					};
					FrameworkElement element = Picture(item.Key, item.Kind == "seed");
					DockPanel.SetDock(element, Dock.Left);
					dockPanel4.Children.Add(element);
					StackPanel stackPanel3 = new StackPanel
					{
						VerticalAlignment = VerticalAlignment.Center,
						Margin = new Thickness(5.0, 0.0, 0.0, 0.0)
					};
					stackPanel3.Children.Add(Text(item.Name, 17.0, purple, bold: true));
					WrapPanel wrapPanel = new WrapPanel
					{
						Margin = new Thickness(0.0, 5.0, 0.0, 0.0)
					};
					wrapPanel.Children.Add(CountChip($"剩 {item.Stock}", Ink(253, 232, 238)));
					wrapPanel.Children.Add(CountChip($"已有 {item.Owned}", Ink(240, 227, 249)));
					stackPanel3.Children.Add(wrapPanel);
					dockPanel4.Children.Add(stackPanel3);
					stackPanel2.Children.Add(dockPanel4);
					System.Windows.Controls.Button button = TravelCandyButton((item.Stock == 0) ? "已售罄" : ((item.Price == 0) ? "免费领取" : $"{item.Price} 金币"), primary: true);
					button.Margin = new Thickness(0.0);
					button.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
					button.IsEnabled = farm.Ready && item.Stock > 0 && farm.State.Coins >= item.Price;
					AutomationProperties.SetName(button, $"购买{item.Name}，{item.Price} 金币");
					button.Click += delegate
					{
						result.Text = ((!farm.BuyShopItem(item.Key, DateTimeOffset.UtcNow, out string error)) ? error : ((item.Price == 0) ? ("领到" + item.Name + "，未扣金币") : ("已买到" + item.Name)));
						displayed = "";
						Redraw();
						_farmRefresh?.Invoke();
						_pondRefresh?.Invoke();
					};
					stackPanel2.Children.Add(button);
					rack.Children.Add(new Border
					{
						Child = stackPanel2,
						CornerRadius = new CornerRadius(13.0),
						Background = cream,
						BorderBrush = edge,
						BorderThickness = new Thickness(1.0),
						Margin = new Thickness(3.0)
					});
				}
				if (rack.Children.Count == 0)
				{
					StackPanel stackPanel4 = new StackPanel
					{
						Margin = new Thickness(10.0)
					};
					stackPanel4.Children.Add(Picture("basket", seed: false));
					stackPanel4.Children.Add(Text("货架暂空", 15.0, soft));
					rack.Children.Add(stackPanel4);
				}
			}
		}
		static TextBlock Text(string value, double size, System.Windows.Media.Brush tone, bool bold = false)
		{
			return new TextBlock
			{
				Text = value,
				FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
				FontSize = size,
				Foreground = tone,
				FontWeight = (bold ? FontWeights.SemiBold : FontWeights.Normal),
				TextWrapping = TextWrapping.Wrap
			};
		}
	}

	private void CheckMirrorReceipt(string delivered, Border card)
	{
		try
		{
			string folder = System.IO.Path.Combine(ChatterPath, "BubbleRenderProbe");
			DirectoryInfo directoryInfo = new DirectoryInfo(folder);
			if (!directoryInfo.Exists || directoryInfo.Parent == null || directoryInfo.Parent.Parent == null || ((directoryInfo.Attributes | directoryInfo.Parent.Attributes | directoryInfo.Parent.Parent.Attributes) & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return;
			}
			FileInfo fileInfo = new FileInfo(System.IO.Path.Combine(folder, "expect.json"));
			bool flag = !fileInfo.Exists;
			if (!flag)
			{
				long length = fileInfo.Length;
				bool flag2 = ((length < 70 || length > 320) ? true : false);
				flag = flag2;
			}
			if (flag || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllBytes(fileInfo.FullName));
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object || !rootElement.TryGetProperty("nonce", out var value) || value.ValueKind != JsonValueKind.String || !Guid.TryParseExact(value.GetString(), "N", out var nonce) || !rootElement.TryGetProperty("sha256", out var value2) || value2.ValueKind != JsonValueKind.String || !rootElement.TryGetProperty("expiresUtc", out var value3) || value3.ValueKind != JsonValueKind.String || !value3.TryGetDateTimeOffset(out var until) || until.Offset != TimeSpan.Zero)
			{
				return;
			}
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			if (until <= utcNow || until > utcNow.AddMinutes(3.0) || !string.Equals(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(delivered))), value2.GetString(), StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			base.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)delegate
			{
				if (!(DateTimeOffset.UtcNow >= until))
				{
					Window? bubble = _bubble;
					if (bubble != null && bubble.IsVisible && card.IsVisible && !(card.ActualWidth <= 0.0) && !(card.ActualHeight <= 0.0))
					{
						StackPanel? replyCards = _replyCards;
						if (replyCards != null && replyCards.Children.Contains(card))
						{
							string path = System.IO.Path.Combine(folder, nonce.ToString("N") + ".shown");
							try
							{
								using FileStream fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
								fileStream.Write("shown"u8);
								fileStream.Flush(flushToDisk: true);
							}
							catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
							{
							}
						}
					}
				}
			});
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
	}

	internal static int CheckRoomBridgeProtocol()
	{
		string text = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DoulongBridge-" + Guid.NewGuid().ToString("N"), "pair", "RoomThinking");
		Directory.CreateDirectory(text);
		try
		{
			string path = System.IO.Path.Combine(text, "ab618bf2b6144c719ba18cc8f7b12030.json");
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			if (RoomThoughtMarker.AnyActive(text, utcNow))
			{
				return 259;
			}
			File.WriteAllText(path, JsonSerializer.Serialize(new
			{
				active = true,
				expiresUtc = utcNow.AddSeconds(30.0).ToString("o", CultureInfo.InvariantCulture)
			}));
			if (!RoomThoughtMarker.AnyActive(text, DateTimeOffset.UtcNow) || RoomThoughtMarker.AnyActive(text, utcNow.AddMinutes(2.0)))
			{
				return 260;
			}
			File.Delete(path);
			if (RoomThoughtMarker.AnyActive(text, DateTimeOffset.UtcNow))
			{
				return 261;
			}
			string line = new string('龙', 1800);
			IEnumerable<int> source = Enumerable.Range(1, 6);
			using JsonDocument jsonDocument = JsonDocument.Parse(JsonSerializer.Serialize(new
			{
				cursor = 6,
				items = source.Select((int i) => new
				{
					seq = i,
					text = line
				})
			}));
			if (!BubbleSyncCheckpoint.TryFeed(jsonDocument.RootElement, 0L, out long cursor, out List<string> texts) || cursor != 6 || texts.Count != 6)
			{
				return 262;
			}
			return 0;
		}
		finally
		{
			Directory.Delete(Directory.GetParent(text).Parent.FullName, recursive: true);
		}
	}

	private bool BeginNestPointer(UIElement target, System.Drawing.Rectangle bounds, bool occupied)
	{
		if (_nestPointerDown || GameQuietActive)
		{
			return false;
		}
		_nestPointerStart = System.Windows.Forms.Cursor.Position;
		_nestPointerOffset = Math.Clamp(_nestPointerStart.X - bounds.Left, 0, Math.Max(0, bounds.Width - 1));
		_nestDragScreen = Screen.FromRectangle(bounds);
		_nestDragRatio = _nestHomeRatio;
		_nestPointerOccupied = occupied;
		_nestPointerTarget = target;
		_nestDragging = false;
		_nestPointerDown = true;
		target.CaptureMouse();
		return true;
	}

	private static bool NestLeftHeld()
	{
		return (PlayGetMouseState(1) & 0x8000) != 0;
	}

	private void PollNestPointer()
	{
		if (!_nestPointerDown)
		{
			return;
		}
		UIElement nestPointerTarget = _nestPointerTarget;
		if (nestPointerTarget != null)
		{
			if (GameQuietActive || (_nestPointerOccupied && !OccupiedNestVisible) || (!_nestPointerOccupied && (_emptyNest == null || !_emptyNest.IsVisible)))
			{
				EndNestPointer(nestPointerTarget, clickAllowed: false);
			}
			else if (NestLeftHeld())
			{
				UpdateNestDrag(System.Windows.Forms.Cursor.Position);
			}
			else
			{
				EndNestPointer(nestPointerTarget, _nestDragging);
			}
		}
	}

	private void LostNestCapture(UIElement target)
	{
		if (_nestPointerDown && target == _nestPointerTarget && !NestLeftHeld())
		{
			EndNestPointer(target, _nestDragging);
		}
	}

	private bool TryBeginOccupiedNestPointer()
	{
		if (OccupiedNestVisible && TryGetPetRect(out var rect))
		{
			return BeginNestPointer(_pet, rect, occupied: true);
		}
		return false;
	}

	private void MoveOccupiedNest(Screen screen, double ratio)
	{
		if (TryGetPetRect(out var rect))
		{
			int? lane = GetLane(screen, rect.Width, rect.Height);
			if (lane.HasValue)
			{
				int valueOrDefault = lane.GetValueOrDefault();
				MoveNative(NestHomeX(AsWorkArea(screen.WorkingArea), rect.Width, ratio), valueOrDefault);
			}
		}
	}

	private static Grid PlainPondWater()
	{
		return new Grid
		{
			Background = System.Windows.Media.Brushes.Transparent,
			Children = { (UIElement)new Ellipse
			{
				Width = 170.0,
				Height = 86.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Fill = System.Windows.Media.Brushes.Black,
				Opacity = 0.35,
				IsHitTestVisible = false
			} }
		};
	}

	internal static int CheckPlainPondWater()
	{
		Grid grid = PlainPondWater();
		grid.Measure(new System.Windows.Size(186.0, 108.0));
		grid.Arrange(new System.Windows.Rect(0.0, 0.0, 186.0, 108.0));
		if (grid.Children.Count != 1 || !(grid.Children[0] is Ellipse { Stroke: null, IsHitTestVisible: false }) || grid.Background != System.Windows.Media.Brushes.Transparent || grid.ToolTip != null || VisualTreeHelper.HitTest(grid, new System.Windows.Point(2.0, 2.0))?.VisualHit != grid)
		{
			return 255;
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(186, 108, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(grid);
		byte[] array = new byte[4];
		renderTargetBitmap.CopyPixels(new Int32Rect(93, 54, 1, 1), array, 4, 0);
		if (array[0] != 0 || array[1] != 0 || array[2] != 0 || array[3] < 80 || array[3] > 100)
		{
			return 255;
		}
		renderTargetBitmap.CopyPixels(new Int32Rect(20, 20, 1, 1), array, 4, 0);
		if (array[3] != 0)
		{
			return 255;
		}
		return 0;
	}

	private bool IsCurrentProactiveEvent(int revision)
	{
		if (ProactiveEventsEnabled)
		{
			return revision == _activeEventRevision;
		}
		return false;
	}

	private void ConfigureProactiveEvents()
	{
		try
		{
			if (File.Exists(EventPrefsPath))
			{
				_activeEvents = ProactiveEventPrefs.Read(File.ReadAllText(EventPrefsPath));
			}
			else if (File.Exists(FarmAutoOff) || File.Exists(PondAutoOff))
			{
				_activeEvents = new ProactiveEventPrefs(Enabled: false);
				SaveEventPrefs(_activeEvents);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			_activeEvents = new ProactiveEventPrefs(Enabled: false);
		}
		SyncLegacyEventMirrors();
		System.Windows.Controls.MenuItem toggle = new System.Windows.Controls.MenuItem
		{
			Header = "主动事件",
			IsCheckable = true,
			IsChecked = _activeEvents.Enabled,
			ToolTip = "独立于主动搭话。每分钟判定，符合条件才会自动照料农场、钓鱼或旅行。"
		};
		System.Windows.Controls.MenuItem chance = new System.Windows.Controls.MenuItem();
		Refresh();
		toggle.Click += delegate
		{
			if (!SaveEventPrefs(_activeEvents with
			{
				Enabled = toggle.IsChecked
			}))
			{
				toggle.IsChecked = _activeEvents.Enabled;
				AppendPersistentBubble("主动事件设置没保存成功。");
			}
		};
		chance.Click += delegate
		{
			ShowEventChance(Refresh);
		};
		_menu.Items.Add(toggle);
		_menu.Items.Add(chance);
		void Refresh()
		{
			chance.Header = $"主动事件概率…（{_activeEvents.FarmChance}% / {_activeEvents.PondChance}% / {_activeEvents.TravelChance}%）";
		}
	}

	private bool SaveEventPrefs(ProactiveEventPrefs next)
	{
		string eventPrefsPath = EventPrefsPath;
		string text = eventPrefsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			Directory.CreateDirectory(BookFolder);
			File.WriteAllText(text, JsonSerializer.Serialize(next));
			File.Move(text, eventPrefsPath, overwrite: true);
			if (_activeEvents.Enabled != next.Enabled)
			{
				_activeEventRevision++;
			}
			_activeEvents = next;
			SyncLegacyEventMirrors();
			_nextActiveEvent = Environment.TickCount64 + 60000;
			return true;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return false;
		}
		finally
		{
			try
			{
				File.Delete(text);
			}
			catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
	}

	private void SyncLegacyEventMirrors()
	{
		_legacyEventMirrorsDirty = false;
		string[] array = new string[2] { FarmAutoOff, PondAutoOff };
		foreach (string path in array)
		{
			try
			{
				if (ProactiveEventsEnabled)
				{
					if (File.Exists(path))
					{
						File.Delete(path);
					}
				}
				else if (!File.Exists(path))
				{
					Directory.CreateDirectory(BookFolder);
					File.WriteAllText(path, "off");
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				_legacyEventMirrorsDirty = true;
			}
		}
	}

	private void ShowEventChance(Action refresh)
	{
		Window eventPrefsWindow = _eventPrefsWindow;
		if (eventPrefsWindow != null)
		{
			eventPrefsWindow.Activate();
			return;
		}
		StackPanel stack = new StackPanel
		{
			Margin = new Thickness(18.0)
		};
		TextBlock textBlock = new TextBlock
		{
			Text = "各事件独立判定",
			Foreground = Tone(71, 48, 109)
		};
		TextBlock textBlock2 = BookText("每分钟各判定一次，同时触发只选一项。", 13.0, BookCover);
		textBlock2.Margin = new Thickness(0.0, 3.0, 0.0, 11.0);
		textBlock2.TextWrapping = TextWrapping.Wrap;
		TextBlock detail = new TextBlock
		{
			Visibility = Visibility.Collapsed,
			TextWrapping = TextWrapping.Wrap,
			Foreground = Tone(71, 48, 109)
		};
		stack.Children.Add(textBlock);
		stack.Children.Add(textBlock2);
		Slider farm = AddChance("农场", _activeEvents.FarmChance);
		Slider pond = AddChance("鱼塘", _activeEvents.PondChance);
		Slider travel = AddChance("旅行", _activeEvents.TravelChance);
		System.Windows.Controls.Button button = BookButton("保存", primary: true);
		button.IsDefault = true;
		button.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
		button.Margin = new Thickness(0.0, 18.0, 0.0, 0.0);
		stack.Children.Add(detail);
		stack.Children.Add(button);
		Window window = new Window
		{
			Title = "主动事件概率",
			Width = 365.0,
			SizeToContent = SizeToContent.Height,
			ResizeMode = ResizeMode.NoResize,
			FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
			Background = DoulongUiArt.Page,
			Owner = this,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Content = stack
		};
		StyleAdjustment(window, stack, textBlock, farm);
		_eventPrefsWindow = window;
		window.Closed += delegate
		{
			_eventPrefsWindow = null;
		};
		window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				window.Close();
			}
		};
		button.Click += delegate
		{
			if (SaveEventPrefs(_activeEvents with
			{
				FarmChance = (int)farm.Value,
				PondChance = (int)pond.Value,
				TravelChance = (int)travel.Value
			}))
			{
				refresh();
				window.Close();
			}
			else
			{
				detail.Text = "保存失败，原来的概率没有改动。";
				detail.Visibility = Visibility.Visible;
			}
		};
		window.Show();
		Slider AddChance(string label, int value)
		{
			TextBlock title = BookText("", 15.0, BookCover, strong: true);
			Slider bar = new Slider
			{
				Minimum = 0.0,
				Maximum = 100.0,
				Value = value,
				IsSnapToTickEnabled = true,
				TickFrequency = 1.0,
				SmallChange = 1.0,
				LargeChange = 10.0,
				IsMoveToPointEnabled = true,
				Margin = new Thickness(0.0, 7.0, 0.0, 10.0),
				AutoToolTipPlacement = AutoToolTipPlacement.TopLeft,
				Template = CandyTemplate("Pearl")
			};
			AutomationProperties.SetName(bar, label + "每分钟概率百分比");
			Update();
			bar.ValueChanged += delegate
			{
				Update();
			};
			stack.Children.Add(title);
			stack.Children.Add(bar);
			return bar;
			void Update()
			{
				title.Text = $"{label} · {(int)bar.Value}%";
			}
		}
	}

	private void UpdateProactiveEvents()
	{
		long tickCount = Environment.TickCount64;
		if (tickCount < _nextActiveEvent)
		{
			return;
		}
		_nextActiveEvent = tickCount + 60000;
		if (_legacyEventMirrorsDirty)
		{
			SyncLegacyEventMirrors();
		}
		if (!ProactiveEventsEnabled || TravelActive || GameQuietActive || !CanDoAutomaticGame() || !PondHours(DateTime.Now.TimeOfDay) || _farmVisitPending || _pondVisitPending || _yarnInvite.Active)
		{
			return;
		}
		Window? eventPrefsWindow = _eventPrefsWindow;
		if (eventPrefsWindow != null && eventPrefsWindow.IsVisible)
		{
			return;
		}
		Window? travelJournal = _travelJournal;
		if ((travelJournal == null || !travelJournal.IsVisible) && !PondBusy() && !FarmBusy(manual: false))
		{
			DoulongFarmCore doulongFarmCore = FarmCore();
			DateTimeOffset now = DateTimeOffset.Now;
			bool farm = GamePlanBridgeAvailable && doulongFarmCore.Allowed(now).Length != 0;
			bool pond = GamePlanBridgeAvailable && PondCore().Allowed(now).Length != 0;
			int? num = null;
			if (_activeEvents.TravelChance > 0 && doulongFarmCore.Ready && TravelJournal.IsValid(doulongFarmCore.State.Travel) && (object)doulongFarmCore.State.Travel?.Pending == null)
			{
				num = doulongFarmCore.PackedTravelValue(doulongFarmCore.State.Travel?.Packed);
			}
			switch (ProactiveEventPolicy.Roll(_activeEvents, farm, pond, num.HasValue, Random.Shared))
			{
			case ProactiveEvent.Farm:
				AskFarmAgent(manual: false);
				break;
			case ProactiveEvent.Pond:
				AskPondAgent();
				break;
			case ProactiveEvent.Travel:
			{
				TryStartTravel(TravelJournal.PickDestination(num.Value, Random.Shared), automatic: true, out string _);
				break;
			}
			}
		}
	}

	private StackPanel SceneNavigation(PlayScene from, Window current)
	{
		return CreateSceneNavigation(from, delegate(PlayScene destination)
		{
			if (current.IsVisible)
			{
				current.Close();
				switch (destination)
				{
				case PlayScene.Farm:
					OpenDoulongFarm();
					break;
				case PlayScene.Pond:
					OpenDoulongPond();
					break;
				case PlayScene.Travel:
					ShowTravelJournal();
					break;
				}
			}
		});
	}

	private static StackPanel CreateSceneNavigation(PlayScene from, Action<PlayScene> open)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center,
			FlowDirection = System.Windows.FlowDirection.LeftToRight
		};
		PlayScene[] array = new PlayScene[3]
		{
			PlayScene.Farm,
			PlayScene.Pond,
			PlayScene.Travel
		};
		foreach (PlayScene destination in array)
		{
			if (destination != from)
			{
				string text = destination switch
				{
					PlayScene.Farm => "农场", 
					PlayScene.Pond => "鱼塘", 
					_ => "旅行", 
				};
				System.Windows.Controls.Button button = TravelCandyButton(text + "  ›");
				button.Margin = new Thickness(0.0, 0.0, 7.0, 0.0);
				button.Padding = new Thickness(11.0, 2.0, 10.0, 2.0);
				button.Height = 34.0;
				button.MinWidth = 73.0;
				button.FontSize = 14.0;
				button.Cursor = System.Windows.Input.Cursors.Hand;
				AutomationProperties.SetName(button, "打开" + text);
				button.Click += delegate
				{
					open(destination);
				};
				stackPanel.Children.Add(button);
			}
		}
		return stackPanel;
	}

	internal static int CheckSceneNav()
	{
		PlayScene[] values = Enum.GetValues<PlayScene>();
		foreach (PlayScene source in values)
		{
			PlayScene? hit = null;
			StackPanel stackPanel = CreateSceneNavigation(source, delegate(PlayScene next)
			{
				hit = next;
			});
			PlayScene[] array = (from next in Enum.GetValues<PlayScene>()
				where next != source
				select next).ToArray();
			if (stackPanel.Children.Count != 2 || stackPanel.Orientation != System.Windows.Controls.Orientation.Horizontal)
			{
				return 252;
			}
			for (int num = 0; num < 2; num++)
			{
				if (!(stackPanel.Children[num] is System.Windows.Controls.Button { IsEnabled: not false } button) || AutomationProperties.GetName(button).Length < 4)
				{
					return 253;
				}
				hit = null;
				button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
				if (hit != array[num])
				{
					return 254;
				}
			}
		}
		return 0;
	}

	private void OpenDoulongScratchCard()
	{
		Window scratchCardWindow = _scratchCardWindow;
		if (scratchCardWindow != null)
		{
			scratchCardWindow.Activate();
			return;
		}
		DoulongFarmCore core = FarmCore();
		System.Windows.Media.Brush color = ToneLocal(71, 47, 98);
		System.Windows.Media.Brush color2 = ToneLocal(113, 80, 143);
		System.Windows.Media.Brush background = ToneLocal(byte.MaxValue, 249, 231);
		System.Windows.Media.Brush violet = ToneLocal(230, 213, 248);
		System.Windows.Media.Brush borderBrush = ToneLocal(189, 149, 212);
		Window win = new Window
		{
			Title = "豆龙的刮刮卡",
			Width = 497.0,
			SizeToContent = SizeToContent.Height,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Topmost = true
		};
		_scratchCardWindow = win;
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(16.0, 11.0, 16.0, 13.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true,
			Background = System.Windows.Media.Brushes.Transparent
		};
		System.Windows.Controls.Button close = TravelCandyButton("×");
		close.FontSize = 20.0;
		close.Margin = new Thickness(0.0);
		close.Click += delegate
		{
			win.Close();
		};
		DockPanel.SetDock(close, Dock.Right);
		dockPanel.Children.Add(close);
		TextBlock wallet = Text("", 15.0, color, bold: true);
		wallet.VerticalAlignment = VerticalAlignment.Center;
		wallet.Margin = new Thickness(0.0, 0.0, 9.0, 0.0);
		DockPanel.SetDock(wallet, Dock.Right);
		dockPanel.Children.Add(wallet);
		dockPanel.Children.Add(Text("豆龙的刮刮卡", 24.0, color, bold: true));
		stackPanel.Children.Add(dockPanel);
		UseDragHeader(win, dockPanel, "scratch-card", () => close.IsMouseOver);
		Grid mat = new Grid
		{
			Width = 408.0,
			Height = 152.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			ClipToBounds = true,
			Background = ToneLocal(245, 229, 252)
		};
		System.Windows.Controls.Image resultArt = new System.Windows.Controls.Image
		{
			Source = FarmReadArt("Doulong-Map-Scratch.png"),
			Width = 100.0,
			Height = 120.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(18.0, 0.0, 0.0, 0.0),
			Opacity = 0.65,
			IsHitTestVisible = false
		};
		mat.Children.Add(resultArt);
		TextBlock prize = Text("", 28.0, color, bold: true);
		prize.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		prize.VerticalAlignment = VerticalAlignment.Center;
		mat.Children.Add(prize);
		System.Windows.Controls.Image coatingArt = new System.Windows.Controls.Image
		{
			Stretch = Stretch.Fill,
			IsHitTestVisible = false
		};
		mat.Children.Add(coatingArt);
		TextBlock foilWords = Text("✧   刮开涂层   ✧", 19.0, System.Windows.Media.Brushes.White, bold: true);
		foilWords.VerticalAlignment = VerticalAlignment.Center;
		foilWords.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		foilWords.IsHitTestVisible = false;
		mat.Children.Add(foilWords);
		Canvas flecks = new Canvas
		{
			IsHitTestVisible = false,
			ClipToBounds = true
		};
		mat.Children.Add(flecks);
		Border element = new Border
		{
			Child = mat,
			Background = background,
			BorderBrush = borderBrush,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(14.0),
			Padding = new Thickness(9.0),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 10.0, 0.0, 7.0)
		};
		stackPanel.Children.Add(element);
		TextBlock state = Text("", 14.0, color, bold: true);
		state.Margin = new Thickness(0.0, 0.0, 0.0, 4.0);
		state.TextAlignment = TextAlignment.Center;
		stackPanel.Children.Add(state);
		ScratchTier selected = DoulongScratchOdds.Tiers[0];
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 1.0, 0.0, 6.0)
		};
		System.Windows.Controls.Button[] tierButtons = DoulongScratchOdds.Tiers.Select((ScratchTier scratchTier) => TravelCandyButton($"{scratchTier.Title} · {scratchTier.Price} 金")).ToArray();
		System.Windows.Controls.Button[] array = tierButtons;
		foreach (System.Windows.Controls.Button element2 in array)
		{
			stackPanel2.Children.Add(element2);
		}
		stackPanel.Children.Add(stackPanel2);
		System.Windows.Controls.Button buy = TravelCandyButton("", primary: true);
		buy.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		buy.Margin = new Thickness(0.0, 0.0, 0.0, 6.0);
		stackPanel.Children.Add(buy);
		TextBlock odds = Text("", 12.0, color2);
		odds.TextAlignment = TextAlignment.Center;
		stackPanel.Children.Add(odds);
		win.Content = new Border
		{
			Child = stackPanel,
			Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(230, 213, 248), System.Windows.Media.Color.FromRgb(byte.MaxValue, 249, 231), 90.0),
			BorderBrush = borderBrush,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(18.0)
		};
		AutomationProperties.SetName(mat, "刮刮卡涂层");
		Guid currentId = Guid.Empty;
		ScratchCoating mask = null;
		WriteableBitmap bitmap = null;
		System.Windows.Point from = default(System.Windows.Point);
		bool painting = false;
		long lastDust = -200L;
		mat.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (mask != null && bitmap != null)
			{
				ScratchCardSave scratchCard = core.State.ScratchCard;
				if ((object)scratchCard != null && !scratchCard.Paid)
				{
					from = e.GetPosition(mat);
					painting = mat.CaptureMouse();
					e.Handled = painting;
				}
			}
		};
		mat.MouseMove += delegate(object _, System.Windows.Input.MouseEventArgs e)
		{
			if (painting && mask != null && bitmap != null)
			{
				if (e.LeftButton != MouseButtonState.Pressed)
				{
					StopPaint();
				}
				else
				{
					System.Windows.Point position = e.GetPosition(mat);
					position = new System.Windows.Point(Math.Clamp(position.X, 0.0, 408.0), Math.Clamp(position.Y, 0.0, 152.0));
					if (!((position - from).LengthSquared < 4.0))
					{
						int cleared = mask.Cleared;
						(int X, int Y, int W, int H) tuple = mask.Erase(from.X, from.Y, position.X, position.Y, 15.0);
						int item = tuple.X;
						int item2 = tuple.Y;
						int item3 = tuple.W;
						int item4 = tuple.H;
						from = position;
						if (mask.Cleared != cleared && item3 != 0 && item4 != 0)
						{
							bitmap.WritePixels(new Int32Rect(item, item2, item3, item4), mask.Pixels, 1632, item, item2);
							Dust(position);
							if (mask.Cleared > 250)
							{
								foilWords.Visibility = Visibility.Collapsed;
							}
							state.Text = $"已刮开 {100 * mask.Cleared / 62016}%";
							if (mask.Enough)
							{
								Finish();
							}
						}
					}
				}
			}
		};
		mat.MouseLeftButtonUp += delegate
		{
			StopPaint();
		};
		mat.LostMouseCapture += delegate
		{
			painting = false;
		};
		buy.Click += delegate
		{
			ScratchCardSave scratchCard = core.State.ScratchCard;
			if ((object)scratchCard != null && !scratchCard.Paid)
			{
				Finish();
			}
			else
			{
				core.BuyScratchCard(selected.Index, out string message);
				Refresh(string.IsNullOrEmpty(message) ? null : message);
				_farmRefresh?.Invoke();
				_pondRefresh?.Invoke();
			}
		};
		for (int num2 = 0; num2 < tierButtons.Length; num2++)
		{
			ScratchTier tier = DoulongScratchOdds.Tiers[num2];
			tierButtons[num2].Click += delegate
			{
				ScratchCardSave scratchCard = core.State.ScratchCard;
				if ((object)scratchCard == null || scratchCard.Paid)
				{
					selected = tier;
					Refresh();
				}
			};
		}
		win.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				win.Close();
			}
		};
		win.Closed += delegate
		{
			StopPaint();
			_scratchCardWindow = null;
		};
		Refresh();
		win.Show();
		void Dust(System.Windows.Point point)
		{
			long tickCount = Environment.TickCount64;
			if (tickCount - lastDust >= 32 && flecks.Children.Count < 30)
			{
				lastDust = tickCount;
				for (int i = 0; i < 3; i++)
				{
					System.Windows.Shapes.Rectangle bit = new System.Windows.Shapes.Rectangle
					{
						Width = 2.0 + Random.Shared.NextDouble() * 4.0,
						Height = 2.0,
						Opacity = 0.92,
						Fill = violet
					};
					Canvas.SetLeft(bit, point.X + (double)Random.Shared.Next(-8, 9));
					Canvas.SetTop(bit, point.Y + (double)Random.Shared.Next(-5, 6));
					TranslateTransform translateTransform = new TranslateTransform();
					bit.RenderTransform = translateTransform;
					flecks.Children.Add(bit);
					TimeSpan timeSpan = TimeSpan.FromMilliseconds(290 + Random.Shared.Next(120));
					translateTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Random.Shared.Next(-24, 25), timeSpan));
					translateTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Random.Shared.Next(10, 33), timeSpan));
					DoubleAnimation doubleAnimation = new DoubleAnimation(0.9, 0.0, timeSpan);
					doubleAnimation.Completed += delegate
					{
						flecks.Children.Remove(bit);
					};
					bit.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
				}
			}
		}
		void Finish()
		{
			StopPaint();
			ScratchCoating scratchCoating = mask;
			if (scratchCoating != null && scratchCoating.Enough)
			{
				core.FinishScratchCard(currentId, out string message);
				Refresh(message);
				_farmRefresh?.Invoke();
				_pondRefresh?.Invoke();
			}
		}
		void Refresh(string? message = null)
		{
			ScratchCardSave scratchCard = core.State.ScratchCard;
			bool flag = (object)scratchCard != null && !scratchCard.Paid;
			ScratchTier scratchTier = (flag ? (DoulongScratchOdds.Find(scratchCard.Tier, scratchCard.OddsVersion) ?? selected) : selected);
			if (flag && scratchTier.Index != 0)
			{
				selected = DoulongScratchOdds.Find(scratchTier.Index) ?? selected;
			}
			odds.Text = scratchTier.OddsLabel;
			for (int i = 0; i < tierButtons.Length; i++)
			{
				tierButtons[i].IsEnabled = !flag;
				PaintCandy(tierButtons[i], DoulongScratchOdds.Tiers[i].Index == scratchTier.Index);
			}
			wallet.Text = $"{core.State.Coins} 金币";
			buy.Content = $"买一张 · {selected.Price} 金币";
			buy.IsEnabled = core.Ready && ((!flag) ? (core.State.Coins >= selected.Price) : (mask?.Enough ?? false));
			if ((object)scratchCard == null)
			{
				currentId = Guid.Empty;
				mask = null;
				bitmap = null;
				coatingArt.Source = null;
				foilWords.Visibility = Visibility.Collapsed;
				resultArt.Opacity = 0.26;
				prize.Text = "还没买卡";
				mat.Cursor = System.Windows.Input.Cursors.Arrow;
				state.Text = message ?? "";
			}
			else
			{
				resultArt.Opacity = 0.75;
				prize.Text = ((scratchCard.Prize == 0) ? "谢谢参与" : $"+ {scratchCard.Prize} 金币");
				if (scratchCard.Paid)
				{
					StopPaint();
					currentId = scratchCard.Id;
					mask = null;
					bitmap = null;
					coatingArt.Source = null;
					foilWords.Visibility = Visibility.Collapsed;
					mat.Cursor = System.Windows.Input.Cursors.Arrow;
					buy.Content = $"再买一张 · {selected.Price} 金币";
					state.Text = message ?? "已结算";
				}
				else
				{
					if (currentId != scratchCard.Id || mask == null)
					{
						currentId = scratchCard.Id;
						mask = new ScratchCoating(408, 152);
						bitmap = new WriteableBitmap(408, 152, 96.0, 96.0, PixelFormats.Bgra32, null);
						bitmap.WritePixels(new Int32Rect(0, 0, 408, 152), mask.Pixels, 1632, 0);
						coatingArt.Source = bitmap;
						foilWords.Visibility = Visibility.Visible;
					}
					mat.Cursor = System.Windows.Input.Cursors.Cross;
					buy.Content = (mask.Enough ? "结算这张" : "刮完本张再买");
					buy.IsEnabled = mask.Enough;
					state.Text = message ?? "按住鼠标，在涂层上来回刮";
				}
			}
		}
		void StopPaint()
		{
			painting = false;
			if (mat.IsMouseCaptured)
			{
				mat.ReleaseMouseCapture();
			}
		}
		static TextBlock Text(string title, double px, System.Windows.Media.Brush foreground, bool bold = false)
		{
			return new TextBlock
			{
				Text = title,
				FontSize = px,
				FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
				Foreground = foreground,
				FontWeight = (bold ? FontWeights.SemiBold : FontWeights.Normal),
				TextWrapping = TextWrapping.Wrap
			};
		}
		static System.Windows.Media.Brush ToneLocal(byte r, byte g, byte b)
		{
			return new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
		}
	}

	private static BitmapSource?[] ReadPaintedShopAtlas(string filename, int columns, int rows)
	{
		BitmapSource[] array = new BitmapSource[columns * rows];
		BitmapSource bitmapSource = FarmReadArt(filename);
		if (bitmapSource == null || bitmapSource.PixelWidth != columns * 256 || bitmapSource.PixelHeight != rows * 256)
		{
			return array;
		}
		for (int i = 0; i < array.Length; i++)
		{
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(new CroppedBitmap(bitmapSource, new Int32Rect(i % columns * 256, i / columns * 256, 256, 256)), PixelFormats.Bgra32, null, 0.0);
			formatConvertedBitmap.Freeze();
			array[i] = formatConvertedBitmap;
		}
		return array;
	}

	private static BitmapSource? PaintedTrim(int key)
	{
		return PaintedShopTrim.Value[key];
	}

	private static FrameworkElement ShopHeading(string label, System.Windows.Media.Brush color, int icon, double height = 45.0)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		BitmapSource bitmapSource = PaintedTrim(icon);
		if (bitmapSource != null)
		{
			System.Windows.Controls.Image image = new System.Windows.Controls.Image
			{
				Source = bitmapSource,
				Width = height,
				Height = height,
				Margin = new Thickness(-2.0, 0.0, 6.0, 0.0),
				Stretch = Stretch.Uniform,
				IsHitTestVisible = false
			};
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			stackPanel.Children.Add(image);
		}
		TextBlock textBlock = PetText(label, 24.0, color);
		textBlock.FontWeight = FontWeights.SemiBold;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(textBlock);
		return stackPanel;
	}

	private static FrameworkElement PaintedShopDivider(double width)
	{
		System.Windows.Controls.Image image = new System.Windows.Controls.Image
		{
			IsHitTestVisible = false,
			Width = width,
			Height = 15.0,
			Stretch = Stretch.Uniform,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			Margin = new Thickness(0.0, -3.0, 0.0, 1.0)
		};
		BitmapSource bitmapSource = PaintedTrim(2);
		if (bitmapSource != null)
		{
			CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapSource, new Int32Rect(4, 88, 248, 80));
			croppedBitmap.Freeze();
			image.Source = croppedBitmap;
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		}
		else
		{
			image.Visibility = Visibility.Collapsed;
		}
		return image;
	}

	private static BitmapSource? ShopIcon(string key)
	{
		int num = key switch
		{
			"carrot" => 0, 
			"strawberry" => 1, 
			"sunflower" => 2, 
			"corn" => 3, 
			"blueberry" => 4, 
			"goldfish" => 5, 
			"koi" => 6, 
			"bluefish" => 7, 
			_ => -1, 
		};
		if (num >= 0)
		{
			BitmapSource bitmapSource = PaintedSupplyArtwork.Value[num];
			if (bitmapSource != null)
			{
				return bitmapSource;
			}
		}
		if (key == "storefront")
		{
			BitmapSource bitmapSource2 = PaintedTrim(0);
			if (bitmapSource2 != null)
			{
				return bitmapSource2;
			}
		}
		if (key == "basket")
		{
			BitmapSource bitmapSource3 = PaintedTrim(3);
			if (bitmapSource3 != null)
			{
				return bitmapSource3;
			}
		}
		if (ExtraCropRow(key) >= 0)
		{
			return ExtraCropTile(key, 0);
		}
		int num2 = key switch
		{
			"carrot" => 0, 
			"strawberry" => 1, 
			"sunflower" => 2, 
			"storefront" => 3, 
			"goldfish" => 4, 
			"koi" => 5, 
			"bluefish" => 6, 
			"basket" => 7, 
			_ => -1, 
		};
		if (num2 >= 0)
		{
			return ShopArtwork.Value[num2];
		}
		return null;
	}

	private static BitmapSource?[] LoadShopArtwork()
	{
		BitmapSource[] array = new BitmapSource[8];
		BitmapSource bitmapSource = FarmReadArt("Doulong-Shop-Icons.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 256 || bitmapSource.PixelHeight < 128 || Math.Abs(bitmapSource.PixelWidth - 2 * bitmapSource.PixelHeight) > 8)
		{
			return array;
		}
		for (int i = 0; i < 8; i++)
		{
			int num = i % 4;
			int num2 = i / 4;
			int num3 = num * bitmapSource.PixelWidth / 4;
			int num4 = num2 * bitmapSource.PixelHeight / 2;
			int num5 = (num + 1) * bitmapSource.PixelWidth / 4 - num3;
			int num6 = (num2 + 1) * bitmapSource.PixelHeight / 2 - num4;
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(new CroppedBitmap(bitmapSource, new Int32Rect(num3, num4, num5, num6)), PixelFormats.Bgra32, null, 0.0);
			int num7 = num5 * 4;
			byte[] array2 = new byte[num7 * num6];
			formatConvertedBitmap.CopyPixels(array2, num7, 0);
			int num8 = num5;
			int num9 = num6;
			int num10 = -1;
			int num11 = -1;
			for (int j = 0; j < num6; j++)
			{
				for (int k = 0; k < num5; k++)
				{
					if (array2[j * num7 + k * 4 + 3] >= 144)
					{
						num8 = Math.Min(num8, k);
						num9 = Math.Min(num9, j);
						num10 = Math.Max(num10, k);
						num11 = Math.Max(num11, j);
					}
				}
			}
			if (num10 < num8 || num11 < num9)
			{
				continue;
			}
			num8 = Math.Max(0, num8 - 7);
			num9 = Math.Max(0, num9 - 7);
			num10 = Math.Min(num5 - 1, num10 + 7);
			num11 = Math.Min(num6 - 1, num11 + 7);
			int num12 = num10 - num8 + 1;
			int num13 = num11 - num9 + 1;
			int num14 = num12 * 4;
			byte[] array3 = new byte[num14 * num13];
			for (int l = 0; l < num13; l++)
			{
				Buffer.BlockCopy(array2, (num9 + l) * num7 + num8 * 4, array3, l * num14, num14);
				for (int m = 0; m < num14; m += 4)
				{
					int num15 = l * num14 + m;
					byte b = array3[num15 + 3];
					if (b < 32)
					{
						Array.Clear(array3, num15, 4);
					}
					else if (b < 96)
					{
						array3[num15 + 3] = (byte)(96 * (b - 32) / 64);
					}
				}
			}
			BitmapSource bitmapSource2 = BitmapSource.Create(num12, num13, 96.0, 96.0, PixelFormats.Bgra32, null, array3, num14);
			bitmapSource2.Freeze();
			array[i] = bitmapSource2;
		}
		return array;
	}

	internal static int CheckShopIcons()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		string[] array = new string[10] { "carrot", "strawberry", "sunflower", "corn", "blueberry", "storefront", "goldfish", "koi", "bluefish", "basket" };
		for (int i = 0; i < array.Length; i++)
		{
			BitmapSource bitmapSource = ShopIcon(array[i]);
			if (bitmapSource == null || !bitmapSource.IsFrozen || bitmapSource.PixelWidth < 65 || bitmapSource.PixelHeight < 65)
			{
				return 245;
			}
			byte[] array2 = new byte[bitmapSource.PixelWidth * bitmapSource.PixelHeight * 4];
			bitmapSource.CopyPixels(array2, bitmapSource.PixelWidth * 4, 0);
			if (array2[3] > 0 || !hashSet.Add(Convert.ToHexString(SHA256.HashData(array2))))
			{
				return 246;
			}
		}
		if (hashSet.Count != 10 || PaintedTrim(1) == null || PaintedTrim(2) == null)
		{
			return 247;
		}
		return 0;
	}

	private void UpdateSwingDepth(DesktopToy toy, int petX, int petY, bool riding)
	{
		if (!riding || toy.Kind != DesktopToyKind.Swing || _pet.Source == null)
		{
			ClearSwingDepth();
		}
		else
		{
			_swingFront.Update(toy.Bounds, petX, petY, SwingRope(toy, left: false), _pet.Source);
		}
	}

	private void ClearSwingDepth()
	{
		if (_swingFront.Visibility != Visibility.Collapsed)
		{
			_swingFront.Visibility = Visibility.Collapsed;
		}
	}

	internal static int CheckSwingDepthLayer()
	{
		DesktopToy desktopToy = new DesktopToy(DesktopToyKind.Swing, new DesktopToyPlacement(Placed: true, null, 0.5));
		if (DoulongFurnitureArt.SwingFrame.Value == null)
		{
			return 230;
		}
		double[] array = new double[3] { -0.55, 0.0, 0.55 };
		foreach (double angle in array)
		{
			desktopToy.Angle = angle;
			DrawingVisual drawingVisual = new DrawingVisual();
			using (DrawingContext dc = drawingVisual.RenderOpen())
			{
				SwingFrontLayer.PaintFront(dc, SwingRope(desktopToy, left: false));
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(156, 112, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			byte[] rgba = new byte[69888];
			renderTargetBitmap.CopyPixels(rgba, 624, 0);
			if (At(63, 31) != 0 || At(29, 88) != 0 || At(108, 89) < 5)
			{
				return 231;
			}
			int At(int x, int y)
			{
				return rgba[(y * 156 + x) * 4 + 3];
			}
		}
		return 0;
	}

	private bool ToyShopOwns(string key)
	{
		return FarmCore().OwnsToy(key);
	}

	private void OpenToyShop()
	{
		Window toyShop = _toyShop;
		if (toyShop != null)
		{
			toyShop.Activate();
			return;
		}
		SolidColorBrush ink = Tone(81, 55, 105);
		SolidColorBrush edge = Tone(228, 195, 228);
		SolidColorBrush paper = Tone(byte.MaxValue, 248, 235);
		FrameworkElement element = ShopHeading("玩具商店", ink, 1);
		TextBlock wallet = PetText("", 15.0, ink);
		wallet.VerticalAlignment = VerticalAlignment.Center;
		wallet.Margin = new Thickness(4.0, 0.0, 10.0, 0.0);
		System.Windows.Controls.Button close = TravelCandyButton("×");
		close.Margin = new Thickness(0.0);
		close.Width = 36.0;
		close.Height = 34.0;
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true,
			Background = System.Windows.Media.Brushes.Transparent
		};
		DockPanel.SetDock(close, Dock.Right);
		dockPanel.Children.Add(close);
		DockPanel.SetDock(wallet, Dock.Right);
		dockPanel.Children.Add(wallet);
		dockPanel.Children.Add(element);
		UniformGrid rack = new UniformGrid
		{
			Columns = 2,
			Rows = 2,
			Margin = new Thickness(0.0, 10.0, 0.0, 2.0)
		};
		TextBlock result = PetText("", 13.0, ink);
		result.Margin = new Thickness(5.0, 4.0, 0.0, 0.0);
		result.Visibility = Visibility.Collapsed;
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(16.0, 11.0, 16.0, 13.0)
		};
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(PaintedShopDivider(210.0));
		stackPanel.Children.Add(rack);
		stackPanel.Children.Add(result);
		Window window = new Window
		{
			Title = "豆龙玩具商店",
			Width = 595.0,
			SizeToContent = SizeToContent.Height,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			Topmost = true,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Content = new Border
			{
				Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(250, 232, 253), System.Windows.Media.Color.FromRgb(250, 219, 235), 112.0),
				BorderBrush = edge,
				BorderThickness = new Thickness(2.0),
				CornerRadius = new CornerRadius(19.0),
				Child = stackPanel
			}
		};
		_toyShop = window;
		if (_shopSmoke)
		{
			window.Opacity = 0.0;
			window.ShowActivated = false;
		}
		close.Click += delegate
		{
			window.Close();
		};
		UseDragHeader(window, dockPanel, "toy-shop", () => close.IsMouseOver);
		string shown = "";
		DispatcherTimer timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		timer.Tick += delegate
		{
			Redraw();
		};
		window.Closed += delegate
		{
			timer.Stop();
			if (_toyShop == window)
			{
				_toyShop = null;
			}
		};
		window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				window.Close();
			}
		};
		Redraw();
		window.Show();
		timer.Start();
		void Message(string content)
		{
			result.Text = content;
			result.Visibility = (string.IsNullOrEmpty(content) ? Visibility.Collapsed : Visibility.Visible);
		}
		bool Placed(string key)
		{
			if (!(key == "feeder"))
			{
				return IsDesktopToyPlaced(key);
			}
			return IsFeederPlaced;
		}
		void Redraw()
		{
			DoulongFarmCore core = FarmCore();
			wallet.Text = $"{core.State.Coins} 金币";
			string text = core.State.Coins + ":" + core.State.ToyUnlocks + ":" + string.Join(",", DoulongFarmCore.ToyShopCatalog.Select((ToyShopProduct toyShopProduct) => Placed(toyShopProduct.Key)));
			if (!(text == shown))
			{
				shown = text;
				rack.Children.Clear();
				ToyShopProduct[] toyShopCatalog = DoulongFarmCore.ToyShopCatalog;
				foreach (ToyShopProduct p in toyShopCatalog)
				{
					bool flag = ToyShopOwns(p.Key);
					bool flag2 = Placed(p.Key);
					StackPanel stackPanel2 = new StackPanel
					{
						Margin = new Thickness(9.0, 6.0, 9.0, 8.0)
					};
					System.Windows.Controls.Image image = new System.Windows.Controls.Image
					{
						Source = ToyShopPreview(p.Key),
						Stretch = Stretch.Uniform,
						Height = 96.0,
						IsHitTestVisible = false
					};
					RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
					stackPanel2.Children.Add(image);
					TextBlock textBlock = PetText(p.Name, 18.0, ink);
					textBlock.TextAlignment = TextAlignment.Center;
					textBlock.FontWeight = FontWeights.SemiBold;
					stackPanel2.Children.Add(textBlock);
					DockPanel dockPanel2 = new DockPanel
					{
						LastChildFill = true,
						Margin = new Thickness(0.0, 5.0, 0.0, 0.0)
					};
					if (flag && p.Key == "feeder")
					{
						System.Windows.Controls.Button button = TravelCandyButton("装粮");
						button.Margin = new Thickness(5.0, 0.0, 0.0, 0.0);
						button.Click += delegate
						{
							OpenFeederControls();
						};
						DockPanel.SetDock(button, Dock.Right);
						dockPanel2.Children.Add(button);
					}
					System.Windows.Controls.Button button2 = TravelCandyButton(flag ? (flag2 ? "收纳" : "摆放") : $"{p.Price} 金币", primary: true);
					button2.Margin = new Thickness(0.0);
					button2.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
					button2.IsEnabled = core.Ready && (flag || core.State.Coins >= p.Price);
					AutomationProperties.SetName(button2, flag ? ((flag2 ? "收纳" : "摆放") + p.Name) : $"购买{p.Name}，{p.Price}金币");
					button2.Click += delegate
					{
						if (!ToyShopOwns(p.Key))
						{
							core.TryBuyToy(p.Key, out string status);
							Message(status);
						}
						else
						{
							bool flag3 = ((p.Key == "feeder") ? ToggleFeederPlacement() : ToggleDesktopToy(p.Key));
							Message(flag3 ? "" : "暂时不能摆放。");
						}
						shown = "";
						Redraw();
					};
					dockPanel2.Children.Add(button2);
					stackPanel2.Children.Add(dockPanel2);
					rack.Children.Add(new Border
					{
						Background = paper,
						BorderBrush = edge,
						BorderThickness = new Thickness(1.0),
						CornerRadius = new CornerRadius(14.0),
						Margin = new Thickness(4.0),
						Child = stackPanel2
					});
				}
			}
		}
	}

	private void OpenDesktopFurniture()
	{
		Window desktopFurniture = _desktopFurniture;
		if (desktopFurniture != null)
		{
			desktopFurniture.Activate();
			return;
		}
		SolidColorBrush ink = Tone(81, 55, 105);
		SolidColorBrush edge = Tone(228, 195, 228);
		SolidColorBrush paper = Tone(byte.MaxValue, 248, 235);
		System.Windows.Controls.Button close = TravelCandyButton("×");
		close.Margin = new Thickness(0.0);
		close.Width = 35.0;
		close.Height = 33.0;
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true,
			Background = System.Windows.Media.Brushes.Transparent
		};
		DockPanel.SetDock(close, Dock.Right);
		dockPanel.Children.Add(close);
		dockPanel.Children.Add(ShopHeading("家具", ink, 3, 39.0));
		StackPanel rows = new StackPanel
		{
			Margin = new Thickness(0.0, 5.0, 0.0, 0.0)
		};
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(13.0, 10.0, 13.0, 12.0)
		};
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(WrapGrowingShelf(rows, this, "桌面家具列表", 207.0));
		Window window = new Window
		{
			Title = "豆龙家具",
			Width = 305.0,
			SizeToContent = SizeToContent.Height,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			Topmost = true,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Content = new Border
			{
				Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(250, 232, 253), System.Windows.Media.Color.FromRgb(250, 219, 235), 112.0),
				BorderBrush = edge,
				BorderThickness = new Thickness(2.0),
				CornerRadius = new CornerRadius(19.0),
				Child = stackPanel
			}
		};
		_desktopFurniture = window;
		close.Click += delegate
		{
			window.Close();
		};
		UseDragHeader(window, dockPanel, "desktop-furniture", () => close.IsMouseOver);
		List<(System.Windows.Controls.Button Action, string Name, Func<bool> Placed)> buttons = new List<(System.Windows.Controls.Button, string, Func<bool>)>();
		string structure = "";
		DispatcherTimer timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(400L)
		};
		timer.Tick += delegate
		{
			Sync();
		};
		window.Closed += delegate
		{
			timer.Stop();
			if (_desktopFurniture == window)
			{
				_desktopFurniture = null;
			}
		};
		window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				window.Close();
			}
		};
		Sync();
		window.Show();
		timer.Start();
		void Row(string name, BitmapSource? art, Func<bool> placed, Func<bool> toggle)
		{
			DockPanel dockPanel2 = new DockPanel
			{
				LastChildFill = true
			};
			System.Windows.Controls.Button button = TravelCandyButton("", primary: true);
			button.Margin = new Thickness(0.0);
			button.MinWidth = 61.0;
			DockPanel.SetDock(button, Dock.Right);
			dockPanel2.Children.Add(button);
			System.Windows.Controls.Image element = new System.Windows.Controls.Image
			{
				Source = art,
				Width = 49.0,
				Height = 41.0,
				Stretch = Stretch.Uniform,
				Margin = new Thickness(1.0, 0.0, 5.0, 0.0),
				IsHitTestVisible = false
			};
			DockPanel.SetDock(element, Dock.Left);
			dockPanel2.Children.Add(element);
			TextBlock textBlock = PetText(name, 16.0, ink);
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			dockPanel2.Children.Add(textBlock);
			rows.Children.Add(new Border
			{
				Child = dockPanel2,
				Background = paper,
				BorderBrush = edge,
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(11.0),
				Margin = new Thickness(0.0, 5.0, 0.0, 0.0),
				Padding = new Thickness(5.0, 3.0, 5.0, 3.0)
			});
			buttons.Add((button, name, placed));
			button.Click += delegate
			{
				toggle();
				Sync();
			};
		}
		void Sync()
		{
			ToyShopProduct[] array = DoulongFarmCore.ToyShopCatalog.Where((ToyShopProduct toyShopProduct) => ToyShopOwns(toyShopProduct.Key)).ToArray();
			string text = string.Join("|", array.Select((ToyShopProduct toyShopProduct) => toyShopProduct.Key));
			if (structure != text || rows.Children.Count == 0)
			{
				structure = text;
				rows.Children.Clear();
				buttons.Clear();
				Row("毛球", YarnFurnitureIcon(), () => IsYarnFurniturePlaced, ToggleYarnFurniturePlacement);
				ToyShopProduct[] array2 = array;
				foreach (ToyShopProduct p in array2)
				{
					bool feeder = p.Key == "feeder";
					Row(p.Name, ToyShopPreview(p.Key), () => (!feeder) ? IsDesktopToyPlaced(p.Key) : IsFeederPlaced, () => (!feeder) ? ToggleDesktopToy(p.Key) : ToggleFeederPlacement());
				}
			}
			foreach (var item in buttons)
			{
				string text2 = (item.Placed() ? "收纳" : "摆放");
				item.Action.Content = text2;
				AutomationProperties.SetName(item.Action, text2 + item.Name);
			}
		}
	}

	internal static int CheckPaintedFurniture()
	{
		foreach (KeyValuePair<string, BitmapSource> item in PaintedToyArtwork.Value)
		{
			BitmapSource value = item.Value;
			if (value == null || value.PixelWidth < 110 || value.PixelHeight < 95 || ToyShopPreview(item.Key) != value)
			{
				return 250;
			}
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(value, PixelFormats.Bgra32, null, 0.0);
			byte[] array = new byte[4];
			formatConvertedBitmap.CopyPixels(new Int32Rect(0, 0, 1, 1), array, 4, 0);
			if (array[3] != 0)
			{
				return 251;
			}
		}
		if (FarmReadArt("Doulong-Feeder-Pantry.png") == null)
		{
			return 252;
		}
		if (!new Lazy<BitmapSource>[6]
		{
			DoulongFurnitureArt.Slide,
			DoulongFurnitureArt.SwingFrame,
			DoulongFurnitureArt.SwingSeat,
			DoulongFurnitureArt.SeesawBase,
			DoulongFurnitureArt.SeesawBeam,
			DoulongFurnitureArt.YarnBasket
		}.Any((Lazy<BitmapSource> sprite) => sprite.Value == null))
		{
			return 0;
		}
		return 253;
	}

	private static BitmapSource ToyShopPreview(string key)
	{
		if (key == "store")
		{
			BitmapSource bitmapSource = PaintedTrim(1);
			if (bitmapSource != null)
			{
				return bitmapSource;
			}
		}
		if (PaintedToyArtwork.Value.TryGetValue(key, out BitmapSource value) && value != null)
		{
			return value;
		}
		DrawingVisual drawingVisual = new DrawingVisual();
		SolidColorBrush solidColorBrush = Tone(byte.MaxValue, 242, 221);
		System.Windows.Media.Pen pen = new System.Windows.Media.Pen(Tone(145, 106, 177), 4.0)
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round,
			LineJoin = PenLineJoin.Round
		};
		System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 195, 223), System.Windows.Media.Color.FromRgb(223, 114, 171), 90.0);
		System.Windows.Media.LinearGradientBrush brush = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(232, 203, byte.MaxValue), System.Windows.Media.Color.FromRgb(164, 130, 222), 95.0);
		System.Windows.Media.LinearGradientBrush brush2 = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 222, 164), System.Windows.Media.Color.FromRgb(234, 164, 137), 90.0);
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawEllipse(Tone(243, 227, 249), null, new System.Windows.Point(100.0, 93.0), 75.0, 10.0);
			switch (key)
			{
			case "slide":
			{
				drawingContext.DrawLine(pen, new System.Windows.Point(52.0, 89.0), new System.Windows.Point(75.0, 20.0));
				drawingContext.DrawLine(pen, new System.Windows.Point(70.0, 89.0), new System.Windows.Point(93.0, 20.0));
				for (int j = 0; j < 5; j++)
				{
					drawingContext.DrawLine(pen, new System.Windows.Point(54 + 4 * j, 80 - 12 * j), new System.Windows.Point(72 + 4 * j, 80 - 12 * j));
				}
				drawingContext.DrawGeometry(linearGradientBrush, pen, Geometry.Parse("M74,14 Q82,8 101,15 C126,29 128,67 155,72 L177,74 Q182,77 177,87 L153,87 C115,81 112,48 92,29 L77,29 Z"));
				drawingContext.DrawLine(new System.Windows.Media.Pen(solidColorBrush, 3.0), new System.Windows.Point(109.0, 26.0), new System.Windows.Point(122.0, 43.0));
				break;
			}
			case "swing":
				drawingContext.DrawGeometry(brush, pen, Geometry.Parse("M41,89 L62,13 L139,13 L160,89 L147,89 L132,27 L69,27 L53,89 Z"));
				drawingContext.DrawLine(pen, new System.Windows.Point(83.0, 30.0), new System.Windows.Point(83.0, 72.0));
				drawingContext.DrawLine(pen, new System.Windows.Point(118.0, 30.0), new System.Windows.Point(118.0, 72.0));
				drawingContext.DrawRoundedRectangle(linearGradientBrush, pen, new System.Windows.Rect(72.0, 67.0, 57.0, 15.0), 7.0, 7.0);
				break;
			case "seesaw":
				drawingContext.DrawGeometry(brush, pen, Geometry.Parse("M78,90 L100,53 L122,90 Z"));
				drawingContext.DrawGeometry(brush2, pen, Geometry.Parse("M31,61 L164,39 Q172,40 172,49 L38,72 Q31,69 31,61 Z"));
				drawingContext.DrawRoundedRectangle(linearGradientBrush, pen, new System.Windows.Rect(34.0, 53.0, 30.0, 11.0), 5.0, 5.0);
				drawingContext.DrawRoundedRectangle(linearGradientBrush, pen, new System.Windows.Rect(142.0, 34.0, 29.0, 11.0), 5.0, 5.0);
				drawingContext.DrawEllipse(solidColorBrush, pen, new System.Windows.Point(100.0, 55.0), 7.0, 7.0);
				break;
			case "store":
			{
				drawingContext.DrawRoundedRectangle(brush, pen, new System.Windows.Rect(43.0, 22.0, 114.0, 65.0), 14.0, 14.0);
				drawingContext.DrawRoundedRectangle(solidColorBrush, pen, new System.Windows.Rect(66.0, 75.0, 68.0, 18.0), 8.0, 8.0);
				for (int k = 0; k < 5; k++)
				{
					drawingContext.DrawRoundedRectangle((k % 2 == 0) ? ((System.Windows.Media.Brush)linearGradientBrush) : ((System.Windows.Media.Brush)solidColorBrush), pen, new System.Windows.Rect(42 + k * 23, 27.0, 24.0, 22.0), 7.0, 7.0);
				}
				drawingContext.DrawEllipse(brush2, pen, new System.Windows.Point(121.0, 69.0), 11.0, 10.0);
				drawingContext.DrawEllipse(linearGradientBrush, pen, new System.Windows.Point(86.0, 69.0), 13.0, 10.0);
				break;
			}
			default:
			{
				drawingContext.DrawRoundedRectangle(brush, pen, new System.Windows.Rect(63.0, 14.0, 75.0, 76.0), 18.0, 18.0);
				drawingContext.DrawRoundedRectangle(linearGradientBrush, pen, new System.Windows.Rect(63.0, 12.0, 75.0, 14.0), 7.0, 7.0);
				drawingContext.DrawRoundedRectangle(solidColorBrush, pen, new System.Windows.Rect(79.0, 33.0, 43.0, 32.0), 10.0, 10.0);
				for (int i = 0; i < 5; i++)
				{
					drawingContext.DrawEllipse(brush2, null, new System.Windows.Point(86 + i * 7, 52 - i % 2 * 5), 5.0, 4.0);
				}
				drawingContext.DrawRoundedRectangle(brush2, pen, new System.Windows.Rect(91.0, 70.0, 23.0, 15.0), 5.0, 5.0);
				break;
			}
			}
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(200, 110, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}

	private static int TravelAlbumPages(int count)
	{
		if (count > 0)
		{
			return 1 + (count - 1) / 4;
		}
		return 0;
	}

	private static System.Windows.Controls.Image TravelAlbumFitImage(BitmapSource source)
	{
		System.Windows.Controls.Image obj = new System.Windows.Controls.Image
		{
			Source = source,
			Stretch = Stretch.Uniform,
			StretchDirection = StretchDirection.DownOnly,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		RenderOptions.SetBitmapScalingMode(obj, BitmapScalingMode.HighQuality);
		return obj;
	}

	internal static int CheckTravelAlbumArt()
	{
		if (TravelAlbumPages(0) != 0 || TravelAlbumPages(1) != 1 || TravelAlbumPages(4) != 1 || TravelAlbumPages(5) != 2 || TravelAlbumPages(26) != 7 || TravelAlbumPages(int.MaxValue) != 536870912)
		{
			return 1;
		}
		(int, int)[] array = new(int, int)[6]
		{
			(800, 500),
			(500, 800),
			(500, 500),
			(960, 160),
			(160, 960),
			(37, 27)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(int, int) tuple = array[i];
			int item = tuple.Item1;
			int item2 = tuple.Item2;
			BitmapSource source = BitmapSource.Create(item, item2, 96.0, 96.0, PixelFormats.Gray8, null, new byte[item * item2], item);
			(double, double)[] array2 = new(double, double)[4]
			{
				(330.0, 275.0),
				(152.0, 126.0),
				(330.0, 160.0),
				(532.0, 226.0)
			};
			for (int j = 0; j < array2.Length; j++)
			{
				(double, double) tuple2 = array2[j];
				double item3 = tuple2.Item1;
				double item4 = tuple2.Item2;
				System.Windows.Controls.Image image = TravelAlbumFitImage(source);
				Grid grid = new Grid();
				grid.Children.Add(image);
				System.Windows.Size size = new System.Windows.Size(item3, item4);
				grid.Measure(size);
				grid.Arrange(new System.Windows.Rect(new System.Windows.Point(0.0, 0.0), size));
				grid.UpdateLayout();
				double num = Math.Min(1.0, Math.Min(item3 / (double)item, item4 / (double)item2));
				double num2 = (double)item * num;
				double num3 = (double)item2 * num;
				System.Windows.Rect rect = image.TransformToAncestor(grid).TransformBounds(new System.Windows.Rect(new System.Windows.Point(0.0, 0.0), image.RenderSize));
				if (Math.Abs(rect.Width - num2) > 1.0 || Math.Abs(rect.Height - num3) > 1.0 || rect.X < -0.5 || rect.Y < -0.5 || rect.Right > item3 + 0.5 || rect.Bottom > item4 + 0.5)
				{
					return 2;
				}
			}
		}
		return 0;
	}

	private void ShowTravelAlbum()
	{
		Window travelAlbum = _travelAlbum;
		if (travelAlbum != null)
		{
			travelAlbum.Activate();
			return;
		}
		System.Windows.Media.Brush background = ColorOf(83, 56, 106);
		System.Windows.Media.Brush ink = ColorOf(71, 48, 87);
		System.Windows.Media.Brush accent = ColorOf(123, 97, 137);
		System.Windows.Media.Brush paper = ColorOf(byte.MaxValue, 249, 234);
		System.Windows.Media.Brush gold = ColorOf(210, 178, 134);
		System.Windows.Media.Brush ivory = ColorOf(byte.MaxValue, 254, 247);
		System.Windows.Media.Brush lilac = ColorOf(231, 215, 242);
		Window win = new Window
		{
			Title = "豆龙的旅行相册",
			Width = 792.0,
			SizeToContent = SizeToContent.Height,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			ShowInTaskbar = false,
			Topmost = true
		};
		_travelAlbum = win;
		Grid grid = new Grid();
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(13.0, 10.0, 13.0, 9.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			LastChildFill = true,
			Background = background,
			Margin = new Thickness(5.0, 0.0, 5.0, 8.0)
		};
		System.Windows.Controls.Button close = BookButton("×");
		close.Margin = new Thickness(0.0);
		close.FontSize = 20.0;
		close.Click += delegate
		{
			win.Close();
		};
		DockPanel.SetDock(close, Dock.Right);
		dockPanel.Children.Add(close);
		TextBlock albumCount = Text("", 14, System.Windows.Media.Brushes.White);
		albumCount.VerticalAlignment = VerticalAlignment.Center;
		albumCount.Margin = new Thickness(0.0, 0.0, 12.0, 0.0);
		DockPanel.SetDock(albumCount, Dock.Right);
		dockPanel.Children.Add(albumCount);
		dockPanel.Children.Add(Text("旅行相册", 27, System.Windows.Media.Brushes.White, bold: true));
		UseDragHeader(win, dockPanel, "travel-album", () => close.IsMouseOver);
		stackPanel.Children.Add(dockPanel);
		Grid grid2 = new Grid
		{
			Height = 342.0
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(15.0)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		Grid left = new Grid
		{
			Margin = new Thickness(12.0, 10.0, 12.0, 11.0)
		};
		Grid right = new Grid
		{
			Margin = new Thickness(12.0, 10.0, 12.0, 11.0)
		};
		(Grid, int)[] array = new(Grid, int)[2]
		{
			(left, 0),
			(right, 2)
		};
		for (int num = 0; num < array.Length; num++)
		{
			(Grid, int) tuple = array[num];
			Grid item = tuple.Item1;
			int item2 = tuple.Item2;
			Border element = new Border
			{
				Child = item,
				CornerRadius = new CornerRadius((item2 == 0) ? 9 : 2, (item2 == 0) ? 2 : 9, (item2 == 0) ? 2 : 9, (item2 == 0) ? 9 : 2),
				Background = paper,
				BorderBrush = gold,
				BorderThickness = new Thickness(1.0)
			};
			Grid.SetColumn(element, item2);
			grid2.Children.Add(element);
		}
		Border element2 = new Border
		{
			CornerRadius = new CornerRadius(5.0),
			Margin = new Thickness(2.0, 2.0, 2.0, 2.0),
			Background = new System.Windows.Media.LinearGradientBrush(new GradientStopCollection
			{
				new GradientStop(System.Windows.Media.Color.FromRgb(103, 72, 118), 0.0),
				new GradientStop(System.Windows.Media.Color.FromRgb(180, 141, 136), 0.45),
				new GradientStop(System.Windows.Media.Color.FromRgb(229, 200, 154), 0.55),
				new GradientStop(System.Windows.Media.Color.FromRgb(115, 81, 119), 1.0)
			}, new System.Windows.Point(0.0, 0.5), new System.Windows.Point(1.0, 0.5))
		};
		Grid.SetColumn(element2, 1);
		grid2.Children.Add(element2);
		stackPanel.Children.Add(grid2);
		DockPanel dockPanel2 = new DockPanel
		{
			LastChildFill = true,
			Margin = new Thickness(4.0, 9.0, 4.0, 0.0)
		};
		System.Windows.Controls.Button prev = BookButton("‹ 上一页");
		prev.Margin = new Thickness(0.0);
		System.Windows.Controls.Button next = BookButton("下一页 ›");
		next.Margin = new Thickness(0.0);
		DockPanel.SetDock(prev, Dock.Left);
		dockPanel2.Children.Add(prev);
		DockPanel.SetDock(next, Dock.Right);
		dockPanel2.Children.Add(next);
		TextBlock position = Text("", 14, System.Windows.Media.Brushes.White, bold: true);
		position.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		position.VerticalAlignment = VerticalAlignment.Center;
		dockPanel2.Children.Add(position);
		stackPanel.Children.Add(dockPanel2);
		grid.Children.Add(new Border
		{
			Background = background,
			BorderBrush = gold,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(17.0),
			Child = stackPanel
		});
		Border overlay = new Border
		{
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(188, 54, 34, 72)),
			CornerRadius = new CornerRadius(17.0),
			Visibility = Visibility.Collapsed
		};
		grid.Children.Add(overlay);
		TravelAlbumEntry[] entries = Array.Empty<TravelAlbumEntry>();
		int pageIndex = 0;
		Guid? previewId = null;
		bool confirmDelete = false;
		string previewError = "";
		prev.Click += delegate
		{
			if (pageIndex > 0)
			{
				pageIndex--;
				Render();
			}
		};
		next.Click += delegate
		{
			if (pageIndex + 1 < TravelAlbumPages(entries.Length))
			{
				pageIndex++;
				Render();
			}
		};
		overlay.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (e.OriginalSource == overlay)
			{
				ClosePreview();
			}
		};
		win.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key != Key.Escape)
			{
				return;
			}
			if (confirmDelete && previewId.HasValue)
			{
				Guid id = previewId.GetValueOrDefault();
				TravelAlbumEntry travelAlbumEntry = entries.FirstOrDefault((TravelAlbumEntry x) => x.Id == id);
				if ((object)travelAlbumEntry != null)
				{
					confirmDelete = false;
					previewError = "";
					OpenPreview(travelAlbumEntry);
					goto IL_00a2;
				}
			}
			if (previewId.HasValue)
			{
				ClosePreview();
			}
			else
			{
				win.Close();
			}
			goto IL_00a2;
			IL_00a2:
			e.Handled = true;
		};
		win.Content = grid;
		win.Closed += delegate
		{
			_travelAlbum = null;
			_travelAlbumRedraw = null;
		};
		_travelAlbumRedraw = Refresh;
		Render();
		Refresh();
		win.Show();
		void ClosePreview()
		{
			previewId = null;
			confirmDelete = false;
			previewError = "";
			overlay.Visibility = Visibility.Collapsed;
			overlay.Child = null;
		}
		static System.Windows.Media.Brush ColorOf(byte r, byte g, byte b)
		{
			SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
			solidColorBrush.Freeze();
			return solidColorBrush;
		}
		static string Date(TravelAlbumEntry entry)
		{
			return entry.ArrivedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
		}
		FrameworkElement ImageFor(TravelAlbumEntry entry, int width)
		{
			BitmapSource bitmapSource = ReadTravelAlbumPhoto(entry, width);
			if (bitmapSource == null)
			{
				return new Border
				{
					Background = lilac,
					Child = new TextBlock
					{
						Text = "照片暂不可读",
						Foreground = accent,
						HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
						VerticalAlignment = VerticalAlignment.Center
					}
				};
			}
			return TravelAlbumFitImage(bitmapSource);
		}
		void OpenPreview(TravelAlbumEntry entry)
		{
			previewId = entry.Id;
			overlay.Visibility = Visibility.Visible;
			StackPanel stackPanel2 = new StackPanel
			{
				Margin = new Thickness(15.0, 11.0, 15.0, 12.0)
			};
			DockPanel dockPanel3 = new DockPanel
			{
				LastChildFill = true,
				Background = ivory
			};
			System.Windows.Controls.Button back = BookButton("返回相册");
			back.Margin = new Thickness(0.0);
			back.Click += delegate
			{
				ClosePreview();
			};
			DockPanel.SetDock(back, Dock.Right);
			dockPanel3.Children.Add(back);
			StackPanel element3 = new StackPanel
			{
				Children = 
				{
					(UIElement)Text(Where(entry), 19, ink, bold: true),
					(UIElement)Text(Date(entry), 12, accent)
				}
			};
			dockPanel3.Children.Add(element3);
			UseDragHeader(win, dockPanel3, "travel-album", () => back.IsMouseOver);
			stackPanel2.Children.Add(dockPanel3);
			if (!confirmDelete)
			{
				Border element4 = new Border
				{
					Height = 226.0,
					Margin = new Thickness(0.0, 8.0, 0.0, 6.0),
					Background = paper,
					Child = ImageFor(entry, 960)
				};
				stackPanel2.Children.Add(element4);
				if (!string.IsNullOrWhiteSpace(entry.Story))
				{
					TextBlock textBlock = Text(entry.Story, 15, ink);
					textBlock.TextWrapping = TextWrapping.Wrap;
					textBlock.TextTrimming = TextTrimming.None;
					stackPanel2.Children.Add(new ScrollViewer
					{
						Content = textBlock,
						MaxHeight = 73.0,
						VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
						Margin = new Thickness(2.0, 1.0, 2.0, 5.0)
					});
				}
			}
			DockPanel dockPanel4 = new DockPanel
			{
				LastChildFill = true,
				Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
			};
			System.Windows.Controls.Button button = BookButton(confirmDelete ? "确认删除" : "删除照片");
			button.Margin = new Thickness(0.0);
			DockPanel.SetDock(button, Dock.Right);
			dockPanel4.Children.Add(button);
			if (confirmDelete)
			{
				System.Windows.Controls.Button button2 = BookButton("取消");
				button2.Margin = new Thickness(0.0, 0.0, 7.0, 0.0);
				DockPanel.SetDock(button2, Dock.Right);
				dockPanel4.Children.Add(button2);
				button2.Click += delegate
				{
					confirmDelete = false;
					previewError = "";
					OpenPreview(entry);
				};
				dockPanel4.Children.Add(Text((previewError.Length == 0) ? "只从相册移除这张照片。" : previewError, 14, ink, bold: true));
			}
			button.Click += delegate
			{
				if (!confirmDelete)
				{
					confirmDelete = true;
					previewError = "";
					OpenPreview(entry);
				}
				else if (TryDeleteTravelAlbumEntry(entry.Id))
				{
					ClosePreview();
					Refresh();
				}
				else
				{
					previewError = "删除失败，照片仍保留。";
					OpenPreview(entry);
				}
			};
			stackPanel2.Children.Add(dockPanel4);
			overlay.Child = new Border
			{
				Background = ivory,
				CornerRadius = new CornerRadius(13.0),
				BorderBrush = gold,
				BorderThickness = new Thickness(1.0),
				Width = 563.0,
				Child = stackPanel2,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			back.Focus();
		}
		void Refresh()
		{
			if (!win.Dispatcher.CheckAccess())
			{
				win.Dispatcher.InvokeAsync(Refresh);
			}
			else if (_travelAlbum == win)
			{
				TravelAlbumEntry[] array2 = ReadTravelAlbumEntries();
				if (!entries.SequenceEqual(array2))
				{
					bool num2 = entries.Length == 0 || pageIndex >= TravelAlbumPages(entries.Length) - 1;
					entries = array2;
					if (num2)
					{
						pageIndex = Math.Max(0, TravelAlbumPages(entries.Length) - 1);
					}
					Render();
					if (previewId.HasValue)
					{
						Guid id = previewId.GetValueOrDefault();
						TravelAlbumEntry travelAlbumEntry = entries.FirstOrDefault((TravelAlbumEntry e) => e.Id == id);
						if ((object)travelAlbumEntry == null)
						{
							ClosePreview();
						}
						else if (!confirmDelete)
						{
							OpenPreview(travelAlbumEntry);
						}
					}
				}
			}
		}
		void Render()
		{
			int num2 = TravelAlbumPages(entries.Length);
			pageIndex = Math.Clamp(pageIndex, 0, Math.Max(0, num2 - 1));
			TravelAlbumEntry[] source = entries.Skip(pageIndex * 4).Take(4).ToArray();
			RenderLeaf(left, source.Take(2));
			RenderLeaf(right, source.Skip(2));
			albumCount.Text = $"{entries.Length} 张照片";
			position.Text = ((num2 == 0) ? "" : $"{pageIndex + 1} / {num2}");
			prev.IsEnabled = pageIndex > 0;
			next.IsEnabled = pageIndex + 1 < num2;
			if (num2 == 0)
			{
				TextBlock textBlock = Text("还没有旅行照片", 18, accent, bold: true);
				textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
				textBlock.VerticalAlignment = VerticalAlignment.Center;
				left.Children.Add(textBlock);
			}
		}
		void RenderLeaf(Grid leaf, IEnumerable<TravelAlbumEntry> photos)
		{
			leaf.Children.Clear();
			leaf.ColumnDefinitions.Clear();
			leaf.RowDefinitions.Clear();
			TravelAlbumEntry[] array2 = photos.ToArray();
			if (array2.Length != 0)
			{
				if (array2.Length == 1)
				{
					leaf.Children.Add(Thumbnail(array2[0]));
				}
				else
				{
					leaf.RowDefinitions.Add(new RowDefinition());
					leaf.RowDefinitions.Add(new RowDefinition());
					for (int i = 0; i < array2.Length; i++)
					{
						FrameworkElement frameworkElement = Thumbnail(array2[i]);
						frameworkElement.Margin = new Thickness((i == 0) ? 17 : 8, frameworkElement.Margin.Top, (i == 0) ? 8 : 17, frameworkElement.Margin.Bottom);
						Grid.SetRow(frameworkElement, i);
						leaf.Children.Add(frameworkElement);
					}
				}
			}
		}
		static TextBlock Text(string text, int size, System.Windows.Media.Brush color, bool bold = false)
		{
			return new TextBlock
			{
				Text = text,
				FontSize = size,
				FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
				Foreground = color,
				FontWeight = (bold ? FontWeights.SemiBold : FontWeights.Normal),
				TextTrimming = TextTrimming.CharacterEllipsis
			};
		}
		FrameworkElement Thumbnail(TravelAlbumEntry entry)
		{
			Grid grid3 = new Grid
			{
				RowDefinitions = 
				{
					new RowDefinition(),
					new RowDefinition
					{
						Height = GridLength.Auto
					}
				},
				Children = { (UIElement)ImageFor(entry, 520) }
			};
			TextBlock textBlock = Text(Where(entry), 12, ink, bold: true);
			textBlock.Margin = new Thickness(3.0, 4.0, 3.0, 0.0);
			Grid.SetRow(textBlock, 1);
			grid3.Children.Add(textBlock);
			System.Windows.Controls.Button button = new System.Windows.Controls.Button
			{
				Cursor = System.Windows.Input.Cursors.Hand,
				Padding = new Thickness(4.0),
				Content = grid3,
				Background = ivory,
				BorderBrush = gold,
				BorderThickness = new Thickness(1.0),
				HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch,
				VerticalContentAlignment = VerticalAlignment.Stretch,
				ToolTip = Where(entry) + " · " + Date(entry)
			};
			FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
			frameworkElementFactory.SetValue(Border.BackgroundProperty, ivory);
			frameworkElementFactory.SetValue(Border.BorderBrushProperty, gold);
			frameworkElementFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1.0));
			frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(4.0));
			frameworkElementFactory.SetValue(Border.PaddingProperty, new Thickness(11.0));
			FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
			frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Stretch);
			frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
			frameworkElementFactory.AppendChild(frameworkElementFactory2);
			ControlTemplate controlTemplate = new ControlTemplate(typeof(System.Windows.Controls.Button))
			{
				VisualTree = frameworkElementFactory
			};
			Trigger trigger = new Trigger
			{
				Property = UIElement.IsMouseOverProperty,
				Value = true
			};
			trigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.84));
			controlTemplate.Triggers.Add(trigger);
			button.Template = controlTemplate;
			AutomationProperties.SetName(button, "放大：" + Where(entry) + "，" + Date(entry));
			button.Click += delegate
			{
				confirmDelete = false;
				previewError = "";
				OpenPreview(entry);
			};
			byte[] array2 = entry.Id.ToByteArray();
			double angle = ((array2[0] % 2 != 0) ? 1 : (-1)) * (2 + array2[1] % 3);
			int num2 = array2[2] % 5;
			Grid grid4 = new Grid
			{
				Margin = new Thickness(8.0, 6 + num2, 8.0, 10 - num2),
				LayoutTransform = new RotateTransform(angle)
			};
			grid4.Children.Add(button);
			(System.Windows.HorizontalAlignment, VerticalAlignment, double)[] array3 = new(System.Windows.HorizontalAlignment, VerticalAlignment, double)[4]
			{
				(System.Windows.HorizontalAlignment.Left, VerticalAlignment.Top, -45.0),
				(System.Windows.HorizontalAlignment.Right, VerticalAlignment.Top, 45.0),
				(System.Windows.HorizontalAlignment.Left, VerticalAlignment.Bottom, 45.0),
				(System.Windows.HorizontalAlignment.Right, VerticalAlignment.Bottom, -45.0)
			};
			for (int num3 = 0; num3 < array3.Length; num3++)
			{
				var (horizontalAlignment, verticalAlignment, angle2) = array3[num3];
				grid4.Children.Add(new Border
				{
					Background = gold,
					Width = 19.0,
					Height = 4.0,
					CornerRadius = new CornerRadius(2.0),
					HorizontalAlignment = horizontalAlignment,
					VerticalAlignment = verticalAlignment,
					RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
					RenderTransform = new RotateTransform(angle2),
					Margin = new Thickness(3.0),
					IsHitTestVisible = false
				});
			}
			return grid4;
		}
		static string Where(TravelAlbumEntry entry)
		{
			return TravelJournal.Find(entry.Destination)?.Name ?? "旅行途中";
		}
	}

	private TravelAlbumStore TravelAlbumStoreCore()
	{
		return _travelAlbumStore ?? (_travelAlbumStore = new TravelAlbumStore(System.IO.Path.Combine(BookFolder, "TravelAlbum")));
	}

	private TravelAlbumEntry[] ReadTravelAlbumEntries()
	{
		MigrateLegacyTravelAlbum();
		return TravelAlbumStoreCore().ReadAll();
	}

	private bool TryDeleteTravelAlbumEntry(Guid id)
	{
		return TravelAlbumStoreCore().Hide(id);
	}

	private BitmapSource? ReadTravelAlbumPhoto(TravelAlbumEntry entry, int decodeWidth)
	{
		try
		{
			return DecodeTravelAlbumImage(TravelAlbumStoreCore().LoadPhoto(entry), decodeWidth);
		}
		catch (Exception ex) when (IsTravelMediaFileError(ex) || ex is COMException)
		{
			return null;
		}
	}

	private static BitmapSource? DecodeTravelAlbumImage(byte[] data, int decodeWidth)
	{
		if (!ReplyImageEnvelope.ValidPng(data))
		{
			return null;
		}
		using MemoryStream streamSource = new MemoryStream(data, writable: false);
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		bitmapImage.StreamSource = streamSource;
		bitmapImage.DecodePixelWidth = Math.Clamp(decodeWidth, 40, 1600);
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		return bitmapImage;
	}

	private void MigrateLegacyTravelAlbum()
	{
		if (_scannedLegacyTravelAlbum)
		{
			return;
		}
		DoulongFarmCore doulongFarmCore = FarmCore();
		if (!doulongFarmCore.Ready)
		{
			return;
		}
		try
		{
			DirectoryInfo directoryInfo = OpenTravelMediaFolder(TravelPhotoOutbox, create: false);
			DirectoryInfo directoryInfo2 = OpenTravelMediaFolder(TravelPhotoAlbumPath, create: false);
			if (directoryInfo == null || directoryInfo2 == null)
			{
				_scannedLegacyTravelAlbum = true;
				return;
			}
			HashSet<string> hashSet = TravelAlbumCards.Owned(doulongFarmCore.State.Travel);
			HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
			TravelAlbumStore travelAlbumStore = TravelAlbumStoreCore();
			foreach (FileInfo item in (from file in directoryInfo.EnumerateFiles("*.story", SearchOption.TopDirectoryOnly)
				orderby file.LastWriteTimeUtc
				select file).ThenBy<FileInfo, string>((FileInfo file) => file.Name, StringComparer.Ordinal))
			{
				try
				{
					string fileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(item.Name);
					if (!Guid.TryParseExact(fileNameWithoutExtension, "N", out var result) || result == Guid.Empty || fileNameWithoutExtension != result.ToString("N") || !PlainFile(item))
					{
						continue;
					}
					string text = System.IO.Path.Combine(directoryInfo.FullName, fileNameWithoutExtension);
					if (!PlainFile(new FileInfo(text + ".displayed")) && !PlainFile(new FileInfo(text + ".advance-displayed")))
					{
						continue;
					}
					byte[] bytes = ReadTravelBytes(item.FullName, 8192);
					if (!TryLegacyStory(result, bytes, out TravelPhotoReady story))
					{
						continue;
					}
					string text2 = story?.CardKey;
					if (text2 == null || !hashSet.Contains(text2) || !hashSet2.Add(text2) || travelAlbumStore.Knows(result))
					{
						continue;
					}
					byte[] array = ReadTravelBytes(System.IO.Path.Combine(directoryInfo2.FullName, text2 + ".png"), 12582912);
					if (DecodeTravelAlbumImage(array, 300) != null)
					{
						DateTimeOffset arrivedUtc = new DateTimeOffset(item.LastWriteTimeUtc, TimeSpan.Zero);
						TravelArrival travelArrival = doulongFarmCore.State.Travel?.Latest;
						if ((object)travelArrival != null && travelArrival.Id == result && travelArrival.CardKey == text2)
						{
							arrivedUtc = travelArrival.ArrivedUtc;
						}
						if (!travelAlbumStore.Save(result, story.Destination, arrivedUtc, story.Caption, array))
						{
							return;
						}
					}
				}
				catch (Exception ex) when (IsTravelMediaFileError(ex) || ex is COMException)
				{
				}
			}
			_scannedLegacyTravelAlbum = true;
		}
		catch (Exception ex2) when (IsTravelMediaFileError(ex2))
		{
		}
	}

	private static bool TryLegacyStory(Guid trip, byte[] bytes, out TravelPhotoReady? story)
	{
		story = null;
		if (bytes.Length == 0)
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(bytes, new JsonDocumentOptions
			{
				MaxDepth = 3
			});
			if (jsonDocument.RootElement.ValueKind == JsonValueKind.Object && jsonDocument.RootElement.TryGetProperty("cardKey", out var value) && value.ValueKind == JsonValueKind.String)
			{
				TravelCard travelCard = TravelAlbumCards.Find(value.GetString());
				if ((object)travelCard != null)
				{
					TravelPhotoRequest request = new TravelPhotoRequest(trip, travelCard.Destination, travelCard.Key, DateTimeOffset.UnixEpoch, Keepsake: false, null, null);
					return TravelPhotoEnvelope.TryReady(bytes, request, out story);
				}
			}
			return false;
		}
		catch (JsonException)
		{
			return false;
		}
	}

	private bool TryQueueTravelMedia(TravelArrival arrival)
	{
		TravelPhotoRequest travelPhotoRequest = TravelPhotoEnvelope.ForArrival(arrival);
		if (!TravelPhotoEnvelope.Valid(travelPhotoRequest))
		{
			return false;
		}
		try
		{
			DirectoryInfo directoryInfo = OpenTravelMediaFolder(TravelPhotoOutbox, create: true);
			if (directoryInfo == null)
			{
				return false;
			}
			string text = System.IO.Path.Combine(directoryInfo.FullName, travelPhotoRequest.Id.ToString("N"));
			if (PlainFile(new FileInfo(text + ".displayed")))
			{
				return true;
			}
			string text2 = text + ".json";
			TravelPhotoRequest request;
			if (PlainFile(new FileInfo(text2)))
			{
				return TravelPhotoEnvelope.TryRequest(ReadTravelBytes(text2, 1024), travelPhotoRequest.Id, out request) && travelPhotoRequest == request;
			}
			return WriteTravelBytesOnce(text2, JsonSerializer.SerializeToUtf8Bytes(travelPhotoRequest));
		}
		catch (Exception ex) when (IsTravelMediaFileError(ex))
		{
			return false;
		}
	}

	private void TickTravelPrep(TravelSave? state, DateTimeOffset utc)
	{
		long tickCount = Environment.TickCount64;
		if (_travelMediaClosed || (object)state?.Active == null || tickCount < _nextTravelPrepScan)
		{
			return;
		}
		_nextTravelPrepScan = tickCount + 4000;
		if (!TravelPhotoEnvelope.TryPlanPrep(state, utc, out TravelPhotoPrep prep))
		{
			return;
		}
		try
		{
			DirectoryInfo directoryInfo = OpenTravelMediaFolder(TravelPhotoPrepOutbox, create: true);
			if (directoryInfo == null)
			{
				return;
			}
			string text = System.IO.Path.Combine(directoryInfo.FullName, prep.Id.ToString("N"));
			string text2 = text + ".json";
			if (PlainFile(new FileInfo(text2)))
			{
				if (!TravelPhotoEnvelope.TryPrep(ReadTravelBytes(text2, 1024), prep.Id, out TravelPhotoPrep prep2) || prep2 != prep)
				{
					return;
				}
			}
			else if (!WriteTravelBytesOnce(text2, JsonSerializer.SerializeToUtf8Bytes(prep)))
			{
				return;
			}
			if (MaySubmitTravelMedia(tickCount, allowQuiet: true) && !PlainFile(new FileInfo(text + ".sent")) && !PlainFile(new FileInfo(text + ".cloud-done")))
			{
				string fileName = System.IO.Path.Combine(TravelPhotoOutbox, prep.TripId.ToString("N") + ".advance.ready");
				if (!TravelMediaPlainAncestry(new DirectoryInfo(TravelPhotoOutbox)) || !PlainFile(new FileInfo(fileName)))
				{
					SubmitTravelMedia(prep.Id, TravelPhotoEnvelope.PrepMarker(prep.Id), text);
				}
			}
		}
		catch (Exception ex) when (IsTravelMediaFileError(ex))
		{
		}
	}

	internal static int CheckTravelAdvance()
	{
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		Guid guid = Guid.NewGuid();
		TravelProvisions bag = new TravelProvisions("koi", "sunflower");
		if (!TravelJournal.TryDepart(null, "park", utcNow, guid, out TravelSave result, out string _, bag) || !TravelPhotoEnvelope.TryPlanPrep(result, utcNow, out TravelPhotoPrep prep) || (object)prep == null || !TravelPhotoEnvelope.TryPlanPrep(result, utcNow.AddMinutes(1.0), out TravelPhotoPrep prep2) || prep != prep2 || prep.Id == guid || prep.TripId != guid || prep.Id.ToString("D")[14] != '4' || "89ab".IndexOf(prep.Id.ToString("D")[19]) < 0 || prep.Fish != "koi" || prep.Crop != "sunflower")
		{
			return 251;
		}
		if (!TravelJournal.TryArrive(result, prep.DueUtc.AddMilliseconds(-1.0), out TravelSave _) && TravelJournal.TryArrive(result, prep.DueUtc, out TravelSave result3))
		{
			TravelArrival travelArrival = result3?.Latest;
			if ((object)travelArrival != null && !(travelArrival.CardKey != prep.CardKey) && travelArrival.NewKeepsake == prep.Keepsake && !TravelPhotoEnvelope.AdvanceDue(TravelPhotoEnvelope.ForArrival(travelArrival), prep.DueUtc.AddMilliseconds(-1.0)) && TravelPhotoEnvelope.AdvanceDue(TravelPhotoEnvelope.ForArrival(travelArrival), prep.DueUtc))
			{
				if (!TravelPhotoEnvelope.TryPrep(JsonSerializer.SerializeToUtf8Bytes(prep), prep.Id, out TravelPhotoPrep prep3) || !(prep3 == prep))
				{
					return 253;
				}
				return 0;
			}
		}
		return 252;
	}

	private bool MaySubmitTravelMedia(long now, bool allowQuiet)
	{
		if (now >= _nextTravelMediaSubmit && _travelMediaSubmit == null && (allowQuiet || !GameQuietActive))
		{
			System.Windows.Controls.MenuItem? syncToggle = _syncToggle;
			if (syncToggle != null && syncToggle.IsChecked && !File.Exists(SyncPausePath))
			{
				return !string.IsNullOrWhiteSpace(_chatAccess);
			}
		}
		return false;
	}

	private void TickTravelMedia()
	{
		long tickCount = Environment.TickCount64;
		if (_travelMediaClosed || tickCount < _nextTravelMediaScan)
		{
			return;
		}
		_nextTravelMediaScan = tickCount + 4000;
		try
		{
			DirectoryInfo directoryInfo = OpenTravelMediaFolder(TravelPhotoOutbox, create: false);
			if (directoryInfo == null)
			{
				return;
			}
			bool flag = CanShowTravelBubble();
			bool flag2 = MaySubmitTravelMedia(tickCount, allowQuiet: false);
			foreach (FileInfo item in from file in directoryInfo.EnumerateFiles("*.json", SearchOption.TopDirectoryOnly).Take(96)
				orderby file.LastWriteTimeUtc
				select file)
			{
				try
				{
					string fileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(item.Name);
					if (!Guid.TryParseExact(fileNameWithoutExtension, "N", out var result) || fileNameWithoutExtension != result.ToString("N") || !PlainFile(item))
					{
						continue;
					}
					string text = System.IO.Path.Combine(directoryInfo.FullName, fileNameWithoutExtension);
					TravelPhotoRequest request;
					bool flag3;
					bool flag4;
					TravelPhotoReady ready;
					if (PlainFile(new FileInfo(text + ".displayed")))
					{
						File.Delete(item.FullName);
					}
					else
					{
						if (!TravelPhotoEnvelope.TryRequest(ReadTravelBytes(item.FullName, 1024), result, out request))
						{
							continue;
						}
						flag3 = PlainFile(new FileInfo(text + ".advance-displayed"));
						flag4 = PlainFile(new FileInfo(text + ".cloud-done"));
						if (!PlainFile(new FileInfo(text + ".ready")))
						{
							goto IL_01eb;
						}
						if (flag3 && TravelPhotoEnvelope.TryReady(ReadTravelBytes(text + ".ready", 8192), request, out ready))
						{
							FinishTravelMedia(text);
							continue;
						}
						if (!flag || !TryShowTravelMedia(request, text, advance: false))
						{
							goto IL_01eb;
						}
						flag = false;
						continue;
					}
					goto end_IL_00a2;
					IL_01eb:
					if (flag3 && flag4)
					{
						FinishTravelMedia(text);
						continue;
					}
					if (!flag3 && TravelPhotoEnvelope.AdvanceDue(request, DateTimeOffset.UtcNow) && PlainFile(new FileInfo(text + ".advance.ready")) && PlainFile(new FileInfo(text + ".advance.png")) && TravelPhotoEnvelope.TryReady(ReadTravelBytes(text + ".advance.ready", 8192), request, out ready) && ReplyImageEnvelope.ValidPng(ReadTravelBytes(text + ".advance.png", 12582912)) && (PlainFile(new FileInfo(text + ".chat-ready")) || WriteTravelBytesOnce(text + ".chat-ready", new byte[1] { 1 })) && flag && TryShowTravelMedia(request, text, advance: true))
					{
						flag = false;
						flag3 = true;
					}
					if (flag3 && flag4)
					{
						FinishTravelMedia(text);
					}
					else if (flag2 && !PlainFile(new FileInfo(text + ".sent")) && !flag4)
					{
						flag2 = false;
						SubmitTravelMedia(request.Id, TravelPhotoEnvelope.Marker(request.Id), text);
					}
					end_IL_00a2:;
				}
				catch (Exception ex) when (IsTravelMediaFileError(ex))
				{
				}
			}
		}
		catch (Exception ex2) when (IsTravelMediaFileError(ex2))
		{
		}
	}

	private async void SubmitTravelMedia(Guid id, string marker, string stem)
	{
		CancellationTokenSource run = (_travelMediaSubmit = new CancellationTokenSource(TimeSpan.FromSeconds(15L)));
		_nextTravelMediaSubmit = Environment.TickCount64 + 30000;
		try
		{
			using HttpResponseMessage httpResponseMessage = await ChatSubmit(_chatAccess, id, marker, run.Token);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				WriteTravelBytesOnce(stem + ".sent", new byte[1] { 1 });
				return;
			}
			HttpStatusCode statusCode = httpResponseMessage.StatusCode;
			if ((statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden) ? true : false)
			{
				_nextTravelMediaSubmit = Environment.TickCount64 + 300000;
			}
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is OperationCanceledException) ? true : false) || IsTravelMediaFileError(ex))
		{
		}
		finally
		{
			if (_travelMediaSubmit == run)
			{
				_travelMediaSubmit = null;
			}
			run.Dispose();
		}
	}

	private void StopTravelMedia()
	{
		_travelMediaClosed = true;
		_travelMediaSubmit?.Cancel();
	}

	private bool TryShowTravelMedia(TravelPhotoRequest request, string stem, bool advance)
	{
		string text = (advance ? (stem + ".advance") : stem);
		byte[] array = ReadTravelBytes(text + ".ready", 8192);
		if (!TravelPhotoEnvelope.TryReady(array, request, out TravelPhotoReady ready))
		{
			return false;
		}
		byte[] array2 = ReadTravelBytes(text + ".png", 12582912);
		if (!ReplyImageEnvelope.ValidPng(array2))
		{
			return false;
		}
		using MemoryStream streamSource = new MemoryStream(array2, writable: false);
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		bitmapImage.StreamSource = streamSource;
		bitmapImage.DecodePixelWidth = 780;
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		if (!TravelAlbumStoreCore().Save(request.Id, request.Destination, request.ArrivedUtc, ready.Caption, array2))
		{
			return false;
		}
		if (!PlainFile(new FileInfo(stem + ".story")) && !WriteTravelBytesOnce(stem + ".story", array))
		{
			return false;
		}
		if (advance && !WriteTravelBytesOnce(stem + ".advance-displayed", new byte[1] { 1 }))
		{
			return false;
		}
		if (!advance && !FinishTravelMedia(stem))
		{
			return false;
		}
		AppendPersistentBubble(ready.Caption, bitmapImage);
		_travelAlbumRedraw?.Invoke();
		return true;
	}

	private static bool FinishTravelMedia(string stem)
	{
		if (!WriteTravelBytesOnce(stem + ".displayed", new byte[1] { 1 }) && !PlainFile(new FileInfo(stem + ".displayed")))
		{
			return false;
		}
		TryRemoveTravelMediaFile(stem + ".json");
		TryRemoveTravelMediaFile(stem + ".ready");
		TryRemoveTravelMediaFile(stem + ".png");
		TryRemoveTravelMediaFile(stem + ".advance.ready");
		TryRemoveTravelMediaFile(stem + ".advance.png");
		return true;
	}

	private static string? TravelStoryFor(TravelArrival arrival)
	{
		try
		{
			DirectoryInfo directoryInfo = OpenTravelMediaFolder(TravelPhotoOutbox, create: false);
			if (directoryInfo == null)
			{
				return null;
			}
			TravelPhotoReady ready;
			return TravelPhotoEnvelope.TryReady(ReadTravelBytes(System.IO.Path.Combine(directoryInfo.FullName, arrival.Id.ToString("N") + ".story"), 8192), TravelPhotoEnvelope.ForArrival(arrival), out ready) ? ready.Caption : null;
		}
		catch (Exception ex) when (IsTravelMediaFileError(ex))
		{
			return null;
		}
	}

	private static void TryRemoveTravelMediaFile(string path)
	{
		try
		{
			if (PlainFile(new FileInfo(path)))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex) when (IsTravelMediaFileError(ex))
		{
		}
	}

	private static DirectoryInfo? OpenTravelMediaFolder(string path, bool create)
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(path);
		if (!TravelMediaPlainAncestry(directoryInfo))
		{
			return null;
		}
		if (create && !directoryInfo.Exists)
		{
			Directory.CreateDirectory(directoryInfo.FullName);
		}
		directoryInfo.Refresh();
		if (!PlainFile(directoryInfo) || !TravelMediaPlainAncestry(directoryInfo))
		{
			return null;
		}
		return directoryInfo;
	}

	private static bool TravelMediaPlainAncestry(DirectoryInfo directory)
	{
		for (DirectoryInfo directoryInfo = directory; directoryInfo != null; directoryInfo = directoryInfo.Parent)
		{
			try
			{
				FileAttributes attributes = File.GetAttributes(directoryInfo.FullName);
				if ((attributes & FileAttributes.ReparsePoint) != FileAttributes.None || (attributes & FileAttributes.Directory) == 0)
				{
					return false;
				}
			}
			catch (DirectoryNotFoundException)
			{
			}
			catch (FileNotFoundException)
			{
			}
		}
		return true;
	}

	private static byte[] ReadTravelBytes(string path, int limit)
	{
		if (!PlainFile(new FileInfo(path)))
		{
			return Array.Empty<byte>();
		}
		using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		if (fileStream.Length <= 0 || fileStream.Length > limit)
		{
			return Array.Empty<byte>();
		}
		byte[] array = new byte[(int)fileStream.Length];
		fileStream.ReadExactly(array);
		return array;
	}

	private static bool WriteTravelBytesOnce(string path, byte[] data)
	{
		string text = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			if (!TravelMediaPlainAncestry(new DirectoryInfo(System.IO.Path.GetDirectoryName(path))))
			{
				return false;
			}
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				fileStream.Write(data);
				fileStream.Flush(flushToDisk: true);
			}
			File.Move(text, path, overwrite: false);
			return true;
		}
		catch (Exception ex) when (IsTravelMediaFileError(ex))
		{
			return false;
		}
		finally
		{
			TryRemoveTravelMediaFile(text);
		}
	}

	private static bool IsTravelMediaFileError(Exception ex)
	{
		if (ex is IOException || ex is UnauthorizedAccessException || ex is FileFormatException || ex is NotSupportedException || ex is ArgumentException)
		{
			return true;
		}
		return false;
	}

	private void PollWardrobeAvailability()
	{
		Action wardrobeRefresh = _wardrobeRefresh;
		if (wardrobeRefresh != null && _wardrobeLastAway != WardrobeWearLocked)
		{
			wardrobeRefresh();
		}
	}

	private static BitmapSource? ReadWardrobeArt(string? key)
	{
		if (key == null || !OutfitCatalog.Items.Any((OutfitItem i) => i.Key == key))
		{
			return null;
		}
		if (WardrobeArt.TryGetValue(key, out BitmapSource value))
		{
			return value;
		}
		BitmapSource bitmapSource = null;
		try
		{
			FileInfo fileInfo = new FileInfo(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "wardrobe", key + ".png"));
			if (fileInfo.Exists)
			{
				long length = fileInfo.Length;
				if (length > 0 && length < 1200000 && (fileInfo.Attributes & FileAttributes.ReparsePoint) == 0)
				{
					using FileStream streamSource = fileInfo.OpenRead();
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.DecodePixelWidth = 256;
					bitmapImage.StreamSource = streamSource;
					bitmapImage.EndInit();
					bitmapImage.Freeze();
					bitmapSource = bitmapImage;
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
		}
		WardrobeArt[key] = bitmapSource;
		return bitmapSource;
	}

	private BitmapSource DressDisplayedPet(Frame frame)
	{
		if (OccupiedNestVisible)
		{
			BitmapSource bitmap = frame.Bitmap;
			WardrobeSave wardrobe = FarmCore().Wardrobe;
			BitmapSource bitmapSource = SailorSceneVisual.ResolveNestWithMoon(this, bitmap, Doulong03.Visual.MoonScopedActive(wardrobe.Head), Doulong03.Visual.MoonScopedActive(wardrobe.Body));
			if (bitmapSource != null)
			{
				return bitmapSource;
			}
		}
		if (OccupiedNestVisible || ActivityAway)
		{
			return frame.Bitmap;
		}
		bool? face = null;
		if (_state == "right" && !_playingBody && !BowlEatingActive && !_yarnInvite.Active && _careDraw < 0)
		{
			face = true;
		}
		else if (_state == "left" && !_playingBody && !BowlEatingActive && !_yarnInvite.Active && _careDraw < 0)
		{
			face = false;
		}
		return DressPortrait(frame.Bitmap, face);
	}

	private BitmapSource DressPortrait(BitmapSource source, bool? face = null)
	{
		WardrobeSave wardrobe = FarmCore().Wardrobe;
		BitmapSource bitmapSource = Doulong03.Visual.Resolve(this, source, Doulong03.Visual.MoonScopedActive(wardrobe.Head), Doulong03.Visual.MoonScopedActive(wardrobe.Body));
		if (bitmapSource != null)
		{
			return bitmapSource;
		}
		WardrobeSave wardrobe2 = FarmCore().Wardrobe;
		string text = Doulong03.Visual.Active(wardrobe2.Head);
		string text2 = Doulong03.Visual.Active(wardrobe2.Body);
		BitmapSource bitmapSource2 = RegisteredWardrobe.Resolve(source, text, text2);
		if (bitmapSource2 != null)
		{
			return bitmapSource2;
		}
		if (text == null && text2 == null)
		{
			return source;
		}
		if (!_wardrobeCached || text != _wardrobeCachedHead || text2 != _wardrobeCachedBody)
		{
			_wardrobeCached = true;
			_wardrobeCachedHead = text;
			_wardrobeCachedBody = text2;
			_wardrobeFrames.Clear();
		}
		(BitmapSource, bool?) key = (source, face);
		if (_wardrobeFrames.TryGetValue(key, out BitmapSource value))
		{
			return value;
		}
		if (!_wardrobeRigs.TryGetValue(key, out var value2))
		{
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
			int pixelWidth = formatConvertedBitmap.PixelWidth;
			int pixelHeight = formatConvertedBitmap.PixelHeight;
			if (pixelWidth > 1200 || pixelHeight > 1200)
			{
				return source;
			}
			byte[] array = new byte[pixelWidth * pixelHeight * 4];
			formatConvertedBitmap.CopyPixels(array, pixelWidth * 4, 0);
			value2 = (WardrobeRig.Locate(array, pixelWidth, pixelHeight, face, out var rig) ? new WardrobeRig?(rig) : ((WardrobeRig?)null));
			if (_wardrobeRigs.Count >= 320)
			{
				_wardrobeRigs.Clear();
			}
			_wardrobeRigs[key] = value2;
		}
		WardrobeRig rig2;
		DrawingContext draw;
		if (value2.HasValue)
		{
			rig2 = value2.GetValueOrDefault();
			BitmapSource bitmapSource3 = ReadWardrobeArt(text);
			BitmapSource bitmapSource4 = ReadWardrobeArt(text2);
			if (bitmapSource3 == null && bitmapSource4 == null)
			{
				return source;
			}
			DrawingVisual drawingVisual = new DrawingVisual();
			System.Windows.Rect rect = new System.Windows.Rect(0.0, 0.0, source.PixelWidth, source.PixelHeight);
			draw = drawingVisual.RenderOpen();
			try
			{
				draw.DrawImage(source, rect);
				if (bitmapSource4 != null)
				{
					WardrobeAnchor body = rig2.Body;
					ImageBrush opacityMask = new ImageBrush(source)
					{
						Stretch = Stretch.Fill,
						Viewbox = new System.Windows.Rect(0.0, 0.0, 1.0, 1.0),
						ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
						Viewport = rect,
						ViewportUnits = BrushMappingMode.Absolute,
						TileMode = TileMode.None
					};
					draw.PushOpacityMask(opacityMask);
					var (fraction, rise) = ((text2 == "sailor-collar") ? (0.77, 0.36) : ((!(text2 == "star-vest")) ? (0.93, 0.34) : (0.64, 0.28)));
					Put(bitmapSource4, body, fraction, rise, rect);
					draw.Pop();
				}
				if (bitmapSource3 != null)
				{
					Put(bitmapSource3, rig2.Head, (text == "moon-hat") ? 0.64 : 0.72, 0.92, rect);
				}
			}
			finally
			{
				if (draw != null)
				{
					((IDisposable)draw).Dispose();
				}
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(source.PixelWidth, source.PixelHeight, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			renderTargetBitmap.Freeze();
			if (_wardrobeFrames.Count >= 192)
			{
				_wardrobeFrames.Clear();
			}
			_wardrobeFrames[key] = renderTargetBitmap;
			return renderTargetBitmap;
		}
		return source;
		void Put(BitmapSource art, WardrobeAnchor anchor, double num2, double num5, System.Windows.Rect frame)
		{
			double num = anchor.Width * num2;
			double num3 = num * (double)art.PixelHeight / (double)art.PixelWidth;
			double x = anchor.X - num * 0.5;
			double num4 = anchor.Y - num3 * num5;
			if (num4 < 2.0 && num5 > 0.8)
			{
				double num6 = Math.Clamp((anchor.Y - 2.0) / (num3 * num5), 0.45, 1.0);
				num *= num6;
				num3 *= num6;
				x = anchor.X - num * 0.5;
				num4 = Math.Max(1.0, anchor.Y - num3 * num5);
			}
			System.Windows.Rect rectangle = new System.Windows.Rect(x, num4, num, num3);
			draw.PushClip(new RectangleGeometry(frame));
			draw.PushTransform(new RotateTransform(anchor.Angle, anchor.X, anchor.Y));
			if (rig2.Flip)
			{
				draw.PushTransform(new ScaleTransform(-1.0, 1.0, anchor.X, anchor.Y));
			}
			draw.DrawImage(art, rectangle);
			if (rig2.Flip)
			{
				draw.Pop();
			}
			draw.Pop();
			draw.Pop();
		}
	}

	private void OpenDoulongWardrobe()
	{
		_003C_003Ec__DisplayClass310_0 CS_0024_003C_003E8__locals67 = new _003C_003Ec__DisplayClass310_0();
		CS_0024_003C_003E8__locals67._003C_003E4__this = this;
		Window wardrobeWindow = _wardrobeWindow;
		if (wardrobeWindow != null && wardrobeWindow.IsVisible)
		{
			Action? wardrobeRefresh = _wardrobeRefresh;
			if (wardrobeRefresh != null)
			{
				WardrobeOpenPerformance.Queue(wardrobeWindow, null, wardrobeRefresh);
			}
			wardrobeWindow.Activate();
			return;
		}
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(14.0, 12.0, 14.0, 13.0)
		};
		CS_0024_003C_003E8__locals67.close = PetButton("×", primary: false);
		Grid grid = TitleRow("豆龙衣柜", "", CS_0024_003C_003E8__locals67.close);
		stackPanel.Children.Add(grid);
		WrapPanel wrapPanel = new WrapPanel
		{
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 7.0, 0.0, 4.0)
		};
		CS_0024_003C_003E8__locals67.hats = PetButton("套装", primary: true);
		CS_0024_003C_003E8__locals67.clothes = Doulong03.Visual.Hide(PetButton("衣服", primary: false));
		System.Windows.Controls.Button button = PetButton("扭蛋机", primary: false);
		System.Windows.Controls.Button[] array = new System.Windows.Controls.Button[3] { CS_0024_003C_003E8__locals67.hats, CS_0024_003C_003E8__locals67.clothes, button };
		foreach (System.Windows.Controls.Button button2 in array)
		{
			button2.Margin = new Thickness(4.0, 0.0, 4.0, 0.0);
			wrapPanel.Children.Add(button2);
		}
		stackPanel.Children.Add(wrapPanel);
		CS_0024_003C_003E8__locals67.preview = new System.Windows.Controls.Image
		{
			Width = 113.0,
			Height = 102.0,
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false
		};
		RenderOptions.SetBitmapScalingMode(CS_0024_003C_003E8__locals67.preview, BitmapScalingMode.HighQuality);
		stackPanel.Children.Add(new Border
		{
			Child = CS_0024_003C_003E8__locals67.preview,
			BorderBrush = PetWhite,
			BorderThickness = new Thickness(1.4),
			CornerRadius = new CornerRadius(52.0),
			Width = 134.0,
			Height = 110.0,
			Background = CandyBrush("Milk"),
			Margin = new Thickness(0.0, 2.0, 0.0, 6.0),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center
		});
		CS_0024_003C_003E8__locals67.away = PetText("旅行中", 13.0, PetPurple);
		CS_0024_003C_003E8__locals67.away.TextAlignment = TextAlignment.Center;
		CS_0024_003C_003E8__locals67.away.Margin = new Thickness(0.0, 4.0, 0.0, 2.0);
		stackPanel.Children.Add(CS_0024_003C_003E8__locals67.away);
		CS_0024_003C_003E8__locals67.shelf = new UniformGrid
		{
			Columns = 3,
			Rows = 0,
			Margin = new Thickness(0.0, 2.0, 0.0, 2.0)
		};
		stackPanel.Children.Add(WrapWardrobeShelf(CS_0024_003C_003E8__locals67.shelf, this));
		CS_0024_003C_003E8__locals67.result = PetText("", 13.0, PetPurple);
		CS_0024_003C_003E8__locals67.result.TextAlignment = TextAlignment.Center;
		CS_0024_003C_003E8__locals67.result.Visibility = Visibility.Collapsed;
		CS_0024_003C_003E8__locals67.result.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		AutomationProperties.SetLiveSetting(CS_0024_003C_003E8__locals67.result, AutomationLiveSetting.Polite);
		stackPanel.Children.Add(CS_0024_003C_003E8__locals67.result);
		CS_0024_003C_003E8__locals67.win = PetChrome("豆龙衣柜", 506.0, stackPanel);
		_wardrobeWindow = CS_0024_003C_003E8__locals67.win;
		UseDragHeader(CS_0024_003C_003E8__locals67.win, grid, "wardrobe", () => CS_0024_003C_003E8__locals67.close.IsMouseOver);
		CS_0024_003C_003E8__locals67.win.ContentRendered += delegate
		{
			if (!CS_0024_003C_003E8__locals67._003C_003E4__this.RestoreUiWindowPosition(CS_0024_003C_003E8__locals67.win, "wardrobe"))
			{
				CS_0024_003C_003E8__locals67._003C_003E4__this.PinNearPet(CS_0024_003C_003E8__locals67.win, above: true);
			}
		};
		CS_0024_003C_003E8__locals67.close.Click += delegate
		{
			CS_0024_003C_003E8__locals67.win.Close();
		};
		CS_0024_003C_003E8__locals67.win.Closed += delegate
		{
			CS_0024_003C_003E8__locals67._003C_003E4__this._wardrobeWindow = null;
			CS_0024_003C_003E8__locals67._003C_003E4__this._wardrobeRefresh = null;
		};
		CS_0024_003C_003E8__locals67.slot = WardrobeSlot.Head;
		_wardrobeRefresh = Refresh;
		CS_0024_003C_003E8__locals67.hats.Click += delegate
		{
			CS_0024_003C_003E8__locals67.slot = WardrobeSlot.Head;
			Status("");
			Refresh();
		};
		CS_0024_003C_003E8__locals67.clothes.Click += delegate
		{
			CS_0024_003C_003E8__locals67.slot = WardrobeSlot.Body;
			Status("");
			Refresh();
		};
		button.Click += delegate
		{
			CS_0024_003C_003E8__locals67._003C_003E4__this.ShowCapsuleMachine();
		};
		CS_0024_003C_003E8__locals67.win.Activated += delegate
		{
			WardrobeOpenPerformance.Queue(CS_0024_003C_003E8__locals67.win, CS_0024_003C_003E8__locals67.shelf, Refresh);
		};
		WardrobeOpenPerformance.Queue(CS_0024_003C_003E8__locals67.win, CS_0024_003C_003E8__locals67.shelf, Refresh);
		if (_shopSmoke) { CS_0024_003C_003E8__locals67.win.Opacity = 0; CS_0024_003C_003E8__locals67.win.ShowActivated = false; }
		CS_0024_003C_003E8__locals67.win.Show();
		void Refresh()
		{
			_003C_003Ec__DisplayClass310_0 _003C_003Ec__DisplayClass310_3 = CS_0024_003C_003E8__locals67;
			CS_0024_003C_003E8__locals67.shelf.Children.Clear();
			PaintCandy(CS_0024_003C_003E8__locals67.hats, CS_0024_003C_003E8__locals67.slot == WardrobeSlot.Head);
			PaintCandy(CS_0024_003C_003E8__locals67.clothes, CS_0024_003C_003E8__locals67.slot == WardrobeSlot.Body);
			DoulongFarmCore core = CS_0024_003C_003E8__locals67._003C_003E4__this.FarmCore();
			WardrobeSave wardrobe = core.Wardrobe;
			bool flag = (CS_0024_003C_003E8__locals67._003C_003E4__this._wardrobeLastAway = CS_0024_003C_003E8__locals67._003C_003E4__this.WardrobeWearLocked);
			CS_0024_003C_003E8__locals67.away.Text = (CS_0024_003C_003E8__locals67._003C_003E4__this.TravelActive ? "旅行中" : (CS_0024_003C_003E8__locals67._003C_003E4__this.PondAway ? "在鱼塘" : "在农场"));
			CS_0024_003C_003E8__locals67.away.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
			CS_0024_003C_003E8__locals67.preview.Source = CS_0024_003C_003E8__locals67._003C_003E4__this.DressPortrait(CS_0024_003C_003E8__locals67._003C_003E4__this._strips["idle"][0].Bitmap);
			foreach (OutfitItem item in ((OutfitItem[])WardrobeOpenPerformance.FilterReady(OutfitCatalog.VisibleItems)).Where((OutfitItem outfitItem) => outfitItem.Slot == CS_0024_003C_003E8__locals67.slot))
			{
				bool owned = wardrobe.Unlocked.Contains(item.Key);
				bool on = ((CS_0024_003C_003E8__locals67.slot == WardrobeSlot.Head) ? wardrobe.Head : wardrobe.Body) == item.Key;
				int num = StageBridge.OutfitProgress(wardrobe.Shards, item.Key);
				StackPanel stackPanel2 = new StackPanel
				{
					Margin = new Thickness(6.0, 5.0, 6.0, 6.0)
				};
				string key = item.Key;
				BitmapSource bitmapSource = WardrobeOpenPerformance.CachedThumbnail(key, ReadWardrobeArt(key));
				if (bitmapSource != null)
				{
					System.Windows.Controls.Image image = new System.Windows.Controls.Image
					{
						Source = bitmapSource,
						Height = 57.0,
						Width = 83.0,
						Stretch = Stretch.Uniform,
						Opacity = (owned ? 1.0 : 0.83)
					};
					RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
					stackPanel2.Children.Add(image);
				}
				else
				{
					TextBlock textBlock = PetText(item.Glyph, 26.0, PetPurple);
					textBlock.Height = 57.0;
					textBlock.TextAlignment = TextAlignment.Center;
					stackPanel2.Children.Add(textBlock);
				}
				TextBlock textBlock2 = PetText(item.Name, 14.0, PetInk);
				textBlock2.FontWeight = FontWeights.SemiBold;
				textBlock2.TextAlignment = TextAlignment.Center;
				stackPanel2.Children.Add(textBlock2);
				TextBlock textBlock3 = PetText(owned ? (on ? "穿戴中" : "已拥有") : $"碎片 {num}/6", 12.0, PetPurple);
				textBlock3.Margin = new Thickness(0.0, 3.0, 0.0, 3.0);
				textBlock3.TextAlignment = TextAlignment.Center;
				stackPanel2.Children.Add(textBlock3);
				System.Windows.Controls.Button button3 = PetButton(owned ? (on ? "脱下" : "穿戴") : "兑换", owned && !on);
				button3.IsEnabled = (owned ? (!flag) : (num >= 6));
				button3.Margin = new Thickness(2.0, 1.0, 2.0, 0.0);
				AutomationProperties.SetName(button3, item.Name + " " + button3.Content);
				stackPanel2.Children.Add(button3);
				button3.Click += delegate
				{
					if (owned && _003C_003Ec__DisplayClass310_3._003C_003E4__this.WardrobeWearLocked)
					{
						Status("豆龙不在桌面，回来再换装。");
						Refresh();
					}
					else
					{
						string message;
						bool num2 = (owned ? core.TryEquipOutfit(item.Slot, on ? null : item.Key, out message) : core.TryRedeemOutfit(item.Key, out message));
						Status(message);
						Refresh();
						if (num2)
						{
							Frame? renderedFrame = _003C_003Ec__DisplayClass310_3._003C_003E4__this._renderedFrame;
							if (renderedFrame.HasValue)
							{
								Frame valueOrDefault = renderedFrame.GetValueOrDefault();
								_003C_003Ec__DisplayClass310_3._003C_003E4__this.SetRenderedFrame(valueOrDefault);
							}
						}
					}
				};
				CS_0024_003C_003E8__locals67.shelf.Children.Add(new Border
				{
					Child = stackPanel2,
					Background = CandyBrush(on ? "Peach" : "Milk"),
					BorderBrush = PetWhite,
					BorderThickness = new Thickness(1.2),
					CornerRadius = new CornerRadius(17.0),
					Margin = new Thickness(4.0)
				});
			}
		}
		void Status(string message)
		{
			CS_0024_003C_003E8__locals67.result.Text = message;
			CS_0024_003C_003E8__locals67.result.Visibility = (string.IsNullOrWhiteSpace(message) ? Visibility.Collapsed : Visibility.Visible);
		}
	}

	private static ScrollViewer WarehouseScroller(FrameworkElement content, double maxHeight)
	{
		ScrollViewer obj = new ScrollViewer
		{
			Content = content,
			MaxHeight = maxHeight,
			CanContentScroll = false,
			VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			PanningMode = PanningMode.VerticalOnly,
			Resources = { [(object)typeof(System.Windows.Controls.Primitives.ScrollBar)] = WarehouseRail.Value }
		};
		AutomationProperties.SetName(obj, "仓库物品列表");
		return obj;
	}

	internal static int CheckWarehouseScroll()
	{
		double[] array = new double[2] { 155.0, 236.0 };
		foreach (double limit in array)
		{
			Border border = new Border
			{
				Height = 700.0
			};
			ScrollViewer list = WarehouseScroller(border, limit);
			Layout();
			if (list.ScrollableHeight < 300.0 || list.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled || !(list.Template.FindName("PART_VerticalScrollBar", list) is System.Windows.Controls.Primitives.ScrollBar scrollBar))
			{
				return 271;
			}
			scrollBar.ApplyTemplate();
			if (!(scrollBar.Template.FindName("PART_Track", scrollBar) is Track { Thumb: not null }) || scrollBar.Visibility != Visibility.Visible)
			{
				return 272;
			}
			list.ScrollToVerticalOffset(140.0);
			Layout();
			if (Math.Abs(list.VerticalOffset - 140.0) > 1.0)
			{
				return 273;
			}
			border.Height = limit + 40.0;
			Layout();
			WarehouseReturnOffset(list, 140.0);
			list.Dispatcher.Invoke(delegate
			{
			}, DispatcherPriority.Background);
			Layout();
			if (Math.Abs(list.VerticalOffset - 40.0) > 1.0 || Math.Abs(list.ScrollableHeight - 40.0) > 1.0)
			{
				return 274;
			}
			void Layout()
			{
				list.ApplyTemplate();
				list.Measure(new System.Windows.Size(220.0, limit));
				list.Arrange(new System.Windows.Rect(0.0, 0.0, 220.0, limit));
				list.UpdateLayout();
			}
		}
		return 0;
	}

	private static void WarehouseReturnOffset(ScrollViewer view, double offset)
	{
		if (!(offset <= 0.0))
		{
			view.Dispatcher.InvokeAsync(delegate
			{
				view.ScrollToVerticalOffset(Math.Clamp(offset, 0.0, view.ScrollableHeight));
			}, DispatcherPriority.Loaded);
		}
	}

	private Frame?[] YarnInviteFrames(bool wet, bool right = false, bool walking = false)
	{
		(bool, bool, bool) key = (wet, right, walking);
		if (!_yarnInviteFrames.TryGetValue(key, out Frame?[] value))
		{
			string text = (walking ? "Doulong-Yarn-Walk-Frames.png" : "Doulong-Yarn-Invite-Frames.png");
			value = (wet ? ReadWetYarnInvitation(text, right, walking) : ReadBodyStrip(text, right, null, 187));
			_yarnInviteFrames[key] = value;
		}
		return value;
	}

	private static ResourceDictionary LoadCandy()
	{
		try
		{
			if (System.Windows.Application.LoadComponent(new Uri("/Doulong;component/CandyTheme.xaml", UriKind.Relative)) is ResourceDictionary resourceDictionary && resourceDictionary["Sky"] is System.Windows.Media.Brush && resourceDictionary["Lilac"] is System.Windows.Media.Brush && resourceDictionary["Milk"] is System.Windows.Media.Brush && resourceDictionary["Peach"] is System.Windows.Media.Brush && resourceDictionary["Candy"] is ControlTemplate && resourceDictionary["Field"] is ControlTemplate && resourceDictionary["Pearl"] is ControlTemplate)
			{
				return resourceDictionary;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is InvalidOperationException || ex is XamlParseException) ? 1 : 0) != 0)
		{
		}
		return (ResourceDictionary)XamlReader.Parse("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">\n  <LinearGradientBrush x:Key=\"Sky\" StartPoint=\"0,0\" EndPoint=\"1,1\">\n    <GradientStop Color=\"#DCC9FF\" Offset=\"0\"/><GradientStop Color=\"#F8D9F0\" Offset=\".63\"/><GradientStop Color=\"#FFE6D9\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <LinearGradientBrush x:Key=\"Lilac\" StartPoint=\"0,0\" EndPoint=\"0,1\">\n    <GradientStop Color=\"#C2A2FC\" Offset=\"0\"/><GradientStop Color=\"#9266D6\" Offset=\".45\"/><GradientStop Color=\"#8051BD\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <LinearGradientBrush x:Key=\"Milk\" StartPoint=\"0,0\" EndPoint=\"0,1\">\n    <GradientStop Color=\"#FFFCFF\" Offset=\"0\"/><GradientStop Color=\"#E5D5FF\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <LinearGradientBrush x:Key=\"Peach\" StartPoint=\"0,0\" EndPoint=\"0,1\">\n    <GradientStop Color=\"#FFF2F5\" Offset=\"0\"/><GradientStop Color=\"#FFBECE\" Offset=\"1\"/>\n  </LinearGradientBrush>\n  <ControlTemplate x:Key=\"Candy\" TargetType=\"Button\">\n    <Grid>\n      <Border CornerRadius=\"16\" Background=\"{TemplateBinding BorderBrush}\" Margin=\"0,3,0,0\"/>\n      <Grid x:Name=\"Face\" Margin=\"0,0,0,3\">\n        <Border Background=\"{TemplateBinding Background}\" BorderBrush=\"{TemplateBinding BorderBrush}\" BorderThickness=\"1.2\" CornerRadius=\"16\"/>\n        <Border Margin=\"2,2,2,1\" BorderBrush=\"#96FFFFFF\" BorderThickness=\"1,1,1,0\" CornerRadius=\"14\"/>\n        <Ellipse Width=\"8\" Height=\"4\" Margin=\"7,5,0,0\" Fill=\"White\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" RenderTransformOrigin=\".5,.5\">\n          <Ellipse.RenderTransform><RotateTransform Angle=\"-24\"/></Ellipse.RenderTransform>\n        </Ellipse>\n        <Ellipse Width=\"3\" Height=\"3\" Margin=\"16,4,0,0\" Fill=\"#F8FFFFFF\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\"/>\n        <Border x:Name=\"Glow\" Background=\"White\" Opacity=\"0\" CornerRadius=\"16\"/>\n        <ContentPresenter HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" Margin=\"{TemplateBinding Padding}\"/>\n      </Grid>\n    </Grid>\n    <ControlTemplate.Triggers>\n      <Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"Glow\" Property=\"Opacity\" Value=\".17\"/></Trigger>\n      <Trigger Property=\"IsPressed\" Value=\"True\"><Setter TargetName=\"Face\" Property=\"Margin\" Value=\"0,2,0,1\"/></Trigger>\n      <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter Property=\"Opacity\" Value=\".48\"/></Trigger>\n    </ControlTemplate.Triggers>\n  </ControlTemplate>\n  <ControlTemplate x:Key=\"Field\" TargetType=\"TextBox\">\n    <Border x:Name=\"Box\" CornerRadius=\"10\" Background=\"#FFFDFF\" BorderBrush=\"#DECBF1\" BorderThickness=\"1.5\">\n      <ScrollViewer x:Name=\"PART_ContentHost\"/>\n    </Border>\n    <ControlTemplate.Triggers>\n      <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"Box\" Property=\"BorderBrush\" Value=\"#A883E0\"/></Trigger>\n    </ControlTemplate.Triggers>\n  </ControlTemplate>\n  <ControlTemplate x:Key=\"Rail\" TargetType=\"RepeatButton\">\n    <Border Background=\"Transparent\"><Border Height=\"12\" CornerRadius=\"6\" Background=\"{TemplateBinding Background}\"/></Border>\n  </ControlTemplate>\n  <ControlTemplate x:Key=\"Pearl\" TargetType=\"Slider\">\n    <Grid Height=\"40\" Background=\"Transparent\">\n      <Border Margin=\"12,0\" Height=\"12\" CornerRadius=\"6\" Background=\"#E8DCF5\"/>\n      <Track x:Name=\"PART_Track\">\n        <Track.DecreaseRepeatButton>\n          <RepeatButton Command=\"Slider.DecreaseLarge\" Background=\"{StaticResource Lilac}\" Template=\"{StaticResource Rail}\"/>\n        </Track.DecreaseRepeatButton>\n        <Track.Thumb>\n          <Thumb Width=\"32\" Height=\"32\" Cursor=\"Hand\">\n            <Thumb.Template>\n              <ControlTemplate TargetType=\"Thumb\">\n                <Grid>\n                  <Ellipse Fill=\"#AC6EAB\"/>\n                  <Ellipse Margin=\"1,1,1,4\" Fill=\"{StaticResource Peach}\" Stroke=\"White\" StrokeThickness=\"2\"/>\n                  <Ellipse Width=\"9\" Height=\"6\" Fill=\"White\" Margin=\"7,6,0,0\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\"/>\n                  <Ellipse Width=\"4\" Height=\"4\" Fill=\"White\" Margin=\"18,6,0,0\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\"/>\n                </Grid>\n              </ControlTemplate>\n            </Thumb.Template>\n          </Thumb>\n        </Track.Thumb>\n        <Track.IncreaseRepeatButton>\n          <RepeatButton Command=\"Slider.IncreaseLarge\" Background=\"Transparent\" Template=\"{StaticResource Rail}\"/>\n        </Track.IncreaseRepeatButton>\n      </Track>\n    </Grid>\n  </ControlTemplate>\n</ResourceDictionary>");
	}

	private static System.Windows.Media.Brush CandyBrush(string name)
	{
		return (System.Windows.Media.Brush)Candy.Value[name];
	}

	private static ControlTemplate CandyTemplate(string name)
	{
		return (ControlTemplate)Candy.Value[name];
	}

	private static void PaintCandy(System.Windows.Controls.Button button, bool selected)
	{
		string text = button.Content as string;
		bool flag = ((text == "删除" || text == "×") ? true : false);
		bool flag2 = flag;
		button.Background = CandyBrush(flag2 ? "Peach" : (selected ? "Lilac" : "Milk"));
		button.BorderBrush = (flag2 ? Tone(212, 133, 161) : (selected ? Tone(104, 65, 158) : Tone(180, 151, 217)));
		button.Foreground = (flag2 ? Tone(130, 49, 85) : (selected ? System.Windows.Media.Brushes.White : BookCover));
	}

	private void StyleAdjustment(Window window, StackPanel content, TextBlock caption, Slider slider)
	{
		window.WindowStyle = WindowStyle.None;
		window.AllowsTransparency = true;
		window.Background = System.Windows.Media.Brushes.Transparent;
		window.Width = 386.0;
		window.FontFamily = PetFont;
		window.Content = null;
		content.Margin = new Thickness(22.0, 15.0, 22.0, 19.0);
		caption.Foreground = BookCover;
		caption.FontWeight = FontWeights.Bold;
		caption.FontSize = 19.0;
		slider.Template = CandyTemplate("Pearl");
		slider.Margin = new Thickness(0.0, 10.0, 0.0, 12.0);
		Grid grid = new Grid
		{
			Margin = new Thickness(15.0, 7.0, 12.0, 7.0),
			Background = System.Windows.Media.Brushes.Transparent
		};
		UIElementCollection children = grid.Children;
		System.Windows.Controls.Image image = new System.Windows.Controls.Image();
		Doulong03.Visual.MenuPortrait(image, _strips["idle"][0].Bitmap, this);
		image.Width = 48.0;
		image.Height = 48.0;
		image.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		children.Add(image);
		TextBlock textBlock = BookText("豆龙  ✦  " + window.Title.Replace("豆龙", ""), 16.0, BookCover, strong: true);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		textBlock.Margin = new Thickness(58.0, 0.0, 44.0, 0.0);
		grid.Children.Add(textBlock);
		System.Windows.Controls.Button close = BookButton("×");
		close.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
		close.VerticalAlignment = VerticalAlignment.Center;
		close.Padding = new Thickness(0.0);
		close.Width = 34.0;
		close.FontSize = 18.0;
		close.Margin = new Thickness(0.0);
		close.IsCancel = true;
		close.Click += delegate
		{
			window.Close();
		};
		grid.Children.Add(close);
		Window window2 = window;
		FrameworkElement header = grid;
		string title = window.Title;
		string key = ((title == "主动搭话概率") ? "chance" : ((!(title == "主动事件概率")) ? "size" : "event-chance"));
		UseDragHeader(window2, header, key, () => close.IsMouseOver);
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(new Border
		{
			Background = Tone(byte.MaxValue, 251, byte.MaxValue),
			CornerRadius = new CornerRadius(19.0),
			Margin = new Thickness(8.0, 0.0, 8.0, 8.0),
			Child = content
		});
		window.Content = new Border
		{
			CornerRadius = new CornerRadius(24.0),
			BorderBrush = Tone(183, 149, 219),
			BorderThickness = new Thickness(2.0),
			Background = CandyBrush("Sky"),
			Child = stackPanel
		};
	}

	private void AddChatGptBannerSwitch()
	{
		_menu.Items.Add(ChatGptBanners.CreateMenu(ChatGptBanners.Supported, ChatGptBanners.Requested,
			enabled =>
			{
				ChatGptBanners.SetRequested(enabled);
				if (enabled)
				{
					try { ChatGptBanners.LaunchForCurrentProcess(); }
					catch { ChatGptBanners.SetRequested(false); throw; }
				}
			}, () => ShowChatBubble("没能更改 ChatGPT 通知横幅，请检查 Windows 通知设置。")));
		ContentRendered += (_, _) =>
		{
			try { ChatGptBanners.LaunchForCurrentProcess(); }
			catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException
				or System.Security.SecurityException or System.ComponentModel.Win32Exception) { }
		};
	}

	private static void CleanManualScreens()
	{
		ManualScreenEnvelope.Cleanup(ManualScreenFolder, DateTimeOffset.UtcNow);
	}

	private static bool TryReadRegionReply(JsonElement data, Guid id, out string reply)
	{
		reply = "";
		if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("id", out var value) || value.ValueKind != JsonValueKind.String || !value.TryGetGuid(out var value2) || value2 != id || !data.TryGetProperty("state", out var value3) || value3.ValueKind != JsonValueKind.String || !value3.ValueEquals("replied") || !data.TryGetProperty("room_verified", out var value4) || value4.ValueKind != JsonValueKind.True || !data.TryGetProperty("reply", out var value5) || value5.ValueKind != JsonValueKind.String)
		{
			return false;
		}
		reply = value5.GetString() ?? "";
		return !string.IsNullOrWhiteSpace(reply);
	}

	private async Task WatchManualScreenReceipt(Guid id, int thinking)
	{
		using CancellationTokenSource limit = new CancellationTokenSource(TimeSpan.FromMinutes(4L));
		CancellationToken ct = limit.Token;
		long started = Environment.TickCount64;
		int delay = 1300;
		string received = null;
		try
		{
			bool flag = false;
			Exception ex2 = default(Exception);
			while (!ct.IsCancellationRequested && ManualScreenPaired && !base.Dispatcher.HasShutdownStarted)
			{
				await Task.Delay(delay, ct);
				if (!ManualScreenPaired || base.Dispatcher.HasShutdownStarted)
				{
					break;
				}
				delay = ReplyTiming.ReceiptDelay(Environment.TickCount64 - started);
				try
				{
					using HttpRequestMessage request = PetChatRequest(HttpMethod.Get, "desktop/v1/messages/" + id.ToString("D"));
					using HttpResponseMessage response = await ChatHttp.SendAsync(request, ct);
					HttpStatusCode statusCode = response.StatusCode;
					if ((statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden || statusCode == HttpStatusCode.Gone) ? true : false)
					{
						break;
					}
					if (!response.IsSuccessStatusCode)
					{
						continue;
					}
					using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
					if (!TryReadRegionReply(jsonDocument.RootElement, id, out string reply))
					{
						continue;
					}
					received = reply;
					ManualScreenEnvelope.Remove(ManualScreenFolder, id);
					break;
				}
				catch (Exception ex) when (((Func<bool>)delegate
				{
					// Could not convert BlockContainer to single expression
					ex2 = ex;
					return ((Func<bool>)delegate
					{
						flag = !ct.IsCancellationRequested;
						if (flag)
						{
							flag = ((ex2 is HttpRequestException || ex2 is OperationCanceledException || ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is JsonException) ? true : false);
						}
						return flag;
					})();
				}).Invoke())
				{
				}
			}
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
		}
		finally
		{
			if (!base.Dispatcher.HasShutdownStarted)
			{
				EndReplyThinking(thinking);
				if (received != null && ManualScreenPaired)
				{
					ShowChatBubble(received);
				}
			}
		}
	}

	internal static int CheckRegionThinking()
	{
		Guid guid = new Guid("f92aa4ac-7532-4332-a5ce-5584db253a07");
		using (JsonDocument jsonDocument = Receipt(guid, "replied", verified: true, "收到框选截图"))
		{
			using JsonDocument jsonDocument2 = Receipt(guid, "accepted", verified: true, "");
			using JsonDocument jsonDocument3 = Receipt(guid, "replied", verified: false, "不能显示");
			if (!TryReadRegionReply(jsonDocument.RootElement, guid, out string reply) || reply != "收到框选截图" || TryReadRegionReply(jsonDocument.RootElement, Guid.NewGuid(), out string reply2) || TryReadRegionReply(jsonDocument2.RootElement, guid, out reply2) || TryReadRegionReply(jsonDocument3.RootElement, guid, out reply2))
			{
				return 171;
			}
			using JsonDocument jsonDocument4 = Receipt(guid, "replied", verified: true, " ");
			if (TryReadRegionReply(jsonDocument4.RootElement, guid, out reply2))
			{
				return 172;
			}
			new System.Windows.Application().ShutdownMode = ShutdownMode.OnExplicitShutdown;
			PetWindow petWindow = new PetWindow
			{
				Opacity = 0.0
			};
			new WindowInteropHelper(petWindow).EnsureHandle();
			try
			{
				int num = petWindow.BeginReplyThinking();
				int num2 = petWindow.BeginReplyThinking();
				if (num != 0 && num2 != num)
				{
					Window thinkingCloud = petWindow._thinkingCloud;
					if (thinkingCloud != null && thinkingCloud.IsVisible)
					{
						petWindow.EndReplyThinking(num2);
						if (petWindow._thinkingToken != 0)
						{
							Window thinkingCloud2 = petWindow._thinkingCloud;
							if (thinkingCloud2 != null && thinkingCloud2.IsVisible)
							{
								petWindow.EndReplyThinking(num);
								if (petWindow._thinkingToken != 0 || petWindow._thinkingCloud != null)
								{
									return 175;
								}
								int num3 = petWindow.BeginReplyThinking();
								if (num3 == 0 || !petWindow.UpdateThinkingPose(Environment.TickCount64) || petWindow._state != "think")
								{
									return 176;
								}
								petWindow.EndReplyThinking(num3);
								return (!(petWindow._state == "idle") || petWindow._thinkingCloud != null) ? 177 : petWindow.CheckYarnThoughtVisual();
							}
						}
						return 174;
					}
				}
				return 173;
			}
			catch (Exception ex)
			{
				File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "region-think-smoke.log"), ex.ToString());
				return 178;
			}
			finally
			{
				petWindow.Close();
			}
		}
		static JsonDocument Receipt(Guid id2, string state, bool verified, string reply3)
		{
			return JsonDocument.Parse(JsonSerializer.Serialize(new
			{
				id = id2,
				state = state,
				room_verified = verified,
				reply = reply3
			}));
		}
	}

	private async Task<ManualScreenResult> QueueManualScreenAsync(BitmapSource image, string question)
	{
		if (!ManualScreenPaired)
		{
			return ManualScreenResult.Rejected;
		}
		Guid id = Guid.NewGuid();
		if (!(await Task.Run(() => ManualScreenEnvelope.Stage(ManualScreenFolder, id, DateTimeOffset.UtcNow, image, question))))
		{
			return ManualScreenResult.Rejected;
		}
		if (!ManualScreenPaired)
		{
			ManualScreenEnvelope.Remove(ManualScreenFolder, id);
			return ManualScreenResult.Rejected;
		}
		bool keep = false;
		int thinking = BeginReplyThinking();
		try
		{
			using HttpResponseMessage httpResponseMessage = await ChatSubmit(_chatAccess, id, ManualScreenEnvelope.Marker(id), CancellationToken.None);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				keep = true;
				WatchManualScreenReceipt(id, thinking);
				return ManualScreenResult.Accepted;
			}
			bool flag;
			switch ((int)httpResponseMessage.StatusCode)
			{
			case 400:
			case 401:
			case 403:
			case 413:
			case 423:
			case 429:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				return ManualScreenResult.Rejected;
			}
			keep = true;
			WatchManualScreenReceipt(id, thinking);
			return ManualScreenResult.Unknown;
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is OperationCanceledException) ? 1 : 0) != 0)
		{
			keep = true;
			WatchManualScreenReceipt(id, thinking);
			return ManualScreenResult.Unknown;
		}
		finally
		{
			if (!keep)
			{
				EndReplyThinking(thinking);
				ManualScreenEnvelope.Remove(ManualScreenFolder, id);
			}
		}
	}

	internal static int CheckBowlAssets()
	{
		BitmapSource bitmapSource = KitchenImage("Doulong-Food-Bowl.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 100 || !CheckFoodBowlBounds())
		{
			return 131;
		}
		if (AlphaBottom(bitmapSource) < bitmapSource.PixelHeight / 2)
		{
			return 132;
		}
		BitmapSource bitmapSource2 = PondFloatArt();
		if (bitmapSource2 == null || bitmapSource2.PixelWidth <= 1 || bitmapSource2.PixelHeight <= 1 || (double)bitmapSource2.PixelHeight < (double)bitmapSource2.PixelWidth * 1.6)
		{
			return 135;
		}
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		PondCast line = new PondCast("goldfish", utcNow, utcNow.AddMilliseconds(1580.0));
		(bool, double, double, double, double, double) tuple = PondFloatMotion(line, utcNow.AddMilliseconds(410.0));
		(bool, double, double, double, double, double) tuple2 = PondFloatMotion(line, utcNow.AddMilliseconds(980.0));
		if (PondFloatMotion(null, utcNow).Visible || Math.Abs(tuple.Item2) > 1.6 || tuple.Item4 != 0.0 || tuple2.Item2 < 12.0 || tuple2.Item4 < 0.85)
		{
			return 136;
		}
		if (!KitchenMenu.Any((KitchenOption k) => k.Price <= 0))
		{
			(int, int, int) kitchenDefault = KitchenDefault;
			if (kitchenDefault.Item1 == 3 && kitchenDefault.Item2 == 7 && kitchenDefault.Item3 == 1 && KitchenMenu[2].Fullness == 33 && KitchenMenu[2].Mood == 8 && KitchenMenu[0].IsLiquid && !KitchenMenu.Skip(1).Any((KitchenOption x) => x.IsLiquid))
			{
				if (ReadDishSprites().Any((BitmapSource frame) => frame == null))
				{
					return 138;
				}
				for (int num = 1; num < KitchenMenu.Length; num++)
				{
					KitchenOption kitchenOption = KitchenMenu[num - 1];
					KitchenOption kitchenOption2 = KitchenMenu[num];
					if (kitchenOption2.Price <= kitchenOption.Price || kitchenOption2.Fullness * kitchenOption.Price <= kitchenOption.Fullness * kitchenOption2.Price || kitchenOption2.Mood * kitchenOption.Price <= kitchenOption.Mood * kitchenOption2.Price)
					{
						return 198;
					}
				}
				YarnInvitationGate yarnInvitationGate = new YarnInvitationGate();
				yarnInvitationGate.Start(100L);
				if (!yarnInvitationGate.TargetReady(9000100L) || !yarnInvitationGate.Press(9000100L, target: true) || yarnInvitationGate.Poll(9000674L, target: true, mouseDown: true) || !yarnInvitationGate.Poll(9000675L, target: false, mouseDown: true) || yarnInvitationGate.Active)
				{
					return 139;
				}
				Frame?[] array = ReadBodyStrip("Doulong-Eat-Frames.png", faceRight: false, null, 187);
				if (!ReadBodyStrip("Doulong-Yarn-Walk-Frames.png").All((Frame? x) => x.HasValue) || !ReadBodyStrip("Doulong-Yarn-Walk-Frames.png", faceRight: true).All((Frame? x) => x.HasValue))
				{
					return 134;
				}
				if (array.Length != 6 || !array.All((Frame? x) => x.HasValue))
				{
					return 133;
				}
				return 0;
			}
		}
		return 137;
	}

	private bool BowlVisitBlocked()
	{
		if (!YarnOwnsPlayVisual && _desktopToyActive == null && !IsDailyActivityPlaying)
		{
			bool flag = FoodBowlBeingDragged || NestActive || ActivityAway || _farmVisitPending || _pondVisitPending || _chatterRun != null || _thinkingToken != 0 || _submitGate.IsBusy || _playingBody || _dragging;
			if (!flag)
			{
				string state = _state;
				flag = ((state == "dizzy" || state == "think") ? true : false);
			}
			if (!flag && !_menu.IsOpen && !_petClicks.IsPressed && _play == Game.None)
			{
				Window chatPanel = _chatPanel;
				if (chatPanel == null || !chatPanel.IsVisible)
				{
					Window notebook = _notebook;
					if (notebook == null || !notebook.IsVisible)
					{
						Window sizeDialog = _sizeDialog;
						if (sizeDialog == null || !sizeDialog.IsVisible)
						{
							Window chanceDialog = _chanceDialog;
							if (chanceDialog == null || !chanceDialog.IsVisible)
							{
								Window manualScreenPanel = _manualScreenPanel;
								if (manualScreenPanel == null || !manualScreenPanel.IsVisible)
								{
									if (_bowlVisit == BowlVisitPhase.Travel)
									{
										return false;
									}
									return System.Windows.Forms.Control.MouseButtons != MouseButtons.None;
								}
							}
						}
					}
				}
			}
		}
		return true;
	}

	internal static (int X, bool FaceRight) BowlApproach(System.Drawing.Rectangle work, System.Drawing.Rectangle bowl, int petWidth, int fromX)
	{
		int num = Math.Max(work.Left, work.Right - petWidth);
		int num2 = Math.Clamp(petWidth / 9, 4, 22);
		int num3 = bowl.Left - petWidth + num2;
		int num4 = bowl.Right - num2;
		bool flag = num3 >= work.Left && num3 <= num;
		bool flag2 = num4 >= work.Left && num4 <= num;
		int num5 = Math.Clamp(num3, work.Left, num);
		int num6 = Math.Clamp(num4, work.Left, num);
		if (!((flag != flag2) ? flag : (Math.Abs(fromX - num5) <= Math.Abs(fromX - num6))))
		{
			return (X: num6, FaceRight: false);
		}
		return (X: num5, FaceRight: true);
	}

	private bool TryStartBowlVisit(long now)
	{
		if (now < _bowlNextAt)
		{
			return false;
		}
		_bowlNextAt = now + 1400;
		if (BowlVisitBlocked() || DoulongNeeds().Fullness > 55 || !HasServedFood || !TryGetFoodBowlTarget(out var bounds) || bounds.Width < 2 || bounds.Height < 2 || !TryGetPetRect(out var rect))
		{
			return false;
		}
		Screen screen = Screen.FromRectangle(rect);
		Screen screen2 = Screen.FromRectangle(bounds);
		if (GetLane(screen, rect.Width, rect.Height).HasValue)
		{
			int? lane = GetLane(screen2, rect.Width, rect.Height);
			if (lane.HasValue)
			{
				int valueOrDefault = lane.GetValueOrDefault();
				if (BowlOnLane(bounds, valueOrDefault, rect.Height) && (!(screen.DeviceName != screen2.DeviceName) || NestNextScreen(screen, screen2, rect.Width, rect.Height) != null))
				{
					if (_bowlEatArt == null)
					{
						Frame?[] array = ReadBodyStrip("Doulong-Eat-Frames.png", faceRight: false, null, 187);
						Frame?[] array2 = ReadBodyStrip("Doulong-Eat-Frames.png", faceRight: true, null, 187);
						if (array.Any((Frame? f) => !f.HasValue) || array2.Any((Frame? f) => !f.HasValue))
						{
							_bowlNextAt = now + 30000;
							return false;
						}
						_bowlEatArt = new Frame?[2][] { array, array2 };
					}
					EndRoam(now);
					_bowlVisit = BowlVisitPhase.Travel;
					_bowlVisitAt = now;
					_bowlVisitBounds = bounds;
					_bowlRevision = FoodBowlRevision;
					_bowlDestination = screen2.DeviceName;
					_bowlWalkFrom = screen.DeviceName;
					_bowlWalkInto = null;
					_bowlSourceWidth = rect.Width;
					_bowlSourceHeight = rect.Height;
					return true;
				}
			}
		}
		return false;
	}

	private static bool BowlOnLane(System.Drawing.Rectangle bowl, int y, int height)
	{
		return Math.Abs(bowl.Bottom - y - height) <= Math.Max(34, height / 3);
	}

	private bool UpdateBowlEating(long now)
	{
		if (!BowlEatingActive && !TryStartBowlVisit(now))
		{
			return false;
		}
		if (BowlVisitBlocked() || now - _bowlVisitAt > 120000 || !TryGetPetRect(out var rect) || (_bowlVisit == BowlVisitPhase.Chew && (rect.Width != _bowlSourceWidth || rect.Height != _bowlSourceHeight)))
		{
			AbortBowlEating(now);
			return false;
		}
		BowlChewSequence bowlChew = _bowlChew;
		if ((bowlChew == null || !bowlChew.Attempted) && (!HasServedFood || DoulongNeeds().Fullness > 55 || !TryGetFoodBowlTarget(out var bounds) || bounds != _bowlVisitBounds || FoodBowlRevision != _bowlRevision))
		{
			AbortBowlEating(now);
			return false;
		}
		if (_bowlVisit == BowlVisitPhase.Chew)
		{
			long num = now - _bowlChewAt;
			PaintBowlChew(BowlChewSequence.FrameAt(num));
			BowlChewSequence bowlChew2 = _bowlChew;
			if (bowlChew2 != null && !bowlChew2.Attempted && num >= 1880 && !_bowlChew.Commit(num, TryConsumeBowlFood))
			{
				AbortBowlEating(now);
				return false;
			}
			if (num < 2230)
			{
				return true;
			}
			AbortBowlEating(now);
			return false;
		}
		Screen[] allScreens = Screen.AllScreens;
		Screen screen = allScreens.FirstOrDefault((Screen s) => s.DeviceName == _bowlWalkFrom);
		Screen screen2 = allScreens.FirstOrDefault((Screen s) => s.DeviceName == _bowlDestination);
		int valueOrDefault;
		bool flag;
		Screen screen3;
		int num2;
		if (screen != null && screen2 != null)
		{
			int? lane = GetLane(screen, rect.Width, rect.Height);
			if (lane.HasValue)
			{
				valueOrDefault = lane.GetValueOrDefault();
				if (rect.Y != valueOrDefault)
				{
					MoveNative(rect.X, RoamGeometry.Step(rect.Y, valueOrDefault, 6));
					return true;
				}
				flag = screen.DeviceName == screen2.DeviceName;
				screen3 = null;
				if (flag)
				{
					if (!BowlOnLane(_bowlVisitBounds, valueOrDefault, rect.Height))
					{
						AbortBowlEating(now);
						return false;
					}
					(num2, _bowlFaceRight) = BowlApproach(screen2.WorkingArea, _bowlVisitBounds, rect.Width, rect.X);
					goto IL_0394;
				}
				screen3 = ((_bowlWalkInto == null) ? NestNextScreen(screen, screen2, rect.Width, rect.Height) : allScreens.FirstOrDefault((Screen s) => s.DeviceName == _bowlWalkInto));
				if (screen3 != null)
				{
					lane = GetLane(screen3, rect.Width, rect.Height);
					if (lane.HasValue)
					{
						int valueOrDefault2 = lane.GetValueOrDefault();
						int direction = ((screen3.Bounds.Left >= screen.Bounds.Left) ? 1 : (-1));
						if (!NestCanWalk(AsWorkArea(screen.WorkingArea), AsWorkArea(screen3.WorkingArea), valueOrDefault, valueOrDefault2, direction))
						{
							AbortBowlEating(now);
							return false;
						}
						_bowlWalkInto = screen3.DeviceName;
						num2 = TaskbarLane.TransferEdgeX(AsWorkArea(screen3.WorkingArea), rect.Width, direction, entering: true);
						goto IL_0394;
					}
				}
				AbortBowlEating(now);
				return false;
			}
		}
		AbortBowlEating(now);
		return false;
		IL_0394:
		int num3 = RoamGeometry.Step(rect.X, num2, 6);
		if (rect.X != num2)
		{
			string text = ((num2 < rect.X) ? "left" : "right");
			if (_state != text)
			{
				SetState(text, now);
			}
			else if (now >= _frameUntil)
			{
				_index = (_index + 1) % _strips[_state].Length;
				ShowFrame(now);
			}
			MoveNative(num3, valueOrDefault);
		}
		if (num3 == num2)
		{
			if (flag)
			{
				_bowlVisit = BowlVisitPhase.Chew;
				_bowlChewAt = now;
				_bowlSourceWidth = rect.Width;
				_bowlSourceHeight = rect.Height;
				_bowlChewFrame = -1;
				_bowlChew = new BowlChewSequence();
				PaintBowlChew(0);
			}
			else
			{
				_bowlWalkFrom = screen3.DeviceName;
				_bowlWalkInto = null;
			}
		}
		return true;
	}

	private void PaintBowlChew(int frame)
	{
		if (_bowlChewFrame != frame)
		{
			_bowlChewFrame = frame;
			Frame?[][] bowlEatArt = _bowlEatArt;
			Frame? frame2 = ((bowlEatArt != null) ? bowlEatArt[_bowlFaceRight ? 1u : 0u][frame] : ((Frame?)null));
			if (frame2.HasValue)
			{
				Frame valueOrDefault = frame2.GetValueOrDefault();
				SetRenderedFrame(valueOrDefault);
			}
		}
	}

	private void AbortBowlEating(long now)
	{
		if (BowlEatingActive)
		{
			_bowlVisit = BowlVisitPhase.None;
			_bowlWalkFrom = (_bowlWalkInto = (_bowlDestination = null));
			_bowlNextAt = now + 7000;
			_bowlChew = null;
			_bowlChewFrame = -1;
			if (!ActivityAway && !NestActive && _play == Game.None && !_playingBody && _thinkingToken == 0 && !_dragging && _state != "dizzy")
			{
				_careDraw = -1;
				SetState("idle", now);
				_nextRoam = now + 3200;
			}
		}
	}

	private void AddBubbleSync()
	{
		bool flag = !string.IsNullOrWhiteSpace(_chatAccess);
		bool flag2 = File.Exists(SyncPausePath);
		if (flag2)
		{
			BubbleSyncCheckpoint.Clear(BubbleCursorPath);
		}
		else if (flag && (object)ChatRoot != null)
		{
			_bubblePairScope = BubbleSyncCheckpoint.Scope(ChatRoot.AbsoluteUri, _chatAccess);
			_bubbleCursor = BubbleSyncCheckpoint.Read(BubbleCursorPath, _bubblePairScope, DateTimeOffset.UtcNow);
		}
		if (flag && (object)ChatRoot != null && _bubblePairScope == null)
		{
			_bubblePairScope = BubbleSyncCheckpoint.Scope(ChatRoot.AbsoluteUri, _chatAccess);
		}
		System.Windows.Controls.MenuItem toggle = new System.Windows.Controls.MenuItem
		{
			Header = "同步对话到气泡",
			IsCheckable = true,
			IsChecked = (flag && !flag2),
			IsEnabled = flag
		};
		_syncToggle = toggle;
		_menu.Items.Insert(1, toggle);
		toggle.Click += delegate
		{
			_syncGeneration++;
			_bubbleCursor = null;
			_bubbleCheckpointAt = 0L;
			BubbleSyncCheckpoint.Clear(BubbleCursorPath);
			_nextSyncAttempt = 0L;
			_syncFailures = 0;
			try
			{
				if (toggle.IsChecked)
				{
					File.Delete(SyncPausePath);
				}
				else
				{
					File.WriteAllText(SyncPausePath, "paused");
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
			if (toggle.IsChecked)
			{
				FavorFastSync();
				_syncClock.Start();
				FetchBubbleNotices();
			}
			else
			{
				_syncClock.Stop();
			}
		};
		_syncClock.Tick += delegate
		{
			FetchBubbleNotices();
		};
		base.ContentRendered += delegate
		{
			if (toggle.IsChecked && !_syncClock.IsEnabled)
			{
				_syncClock.Start();
				FetchBubbleNotices();
			}
		};
		base.Closed += delegate
		{
			_syncClock.Stop();
			_syncLife.Cancel();
		};
	}

	private void FavorFastSync()
	{
		_fastUntil = Environment.TickCount64 + 23000;
		if (_syncClock.Interval.TotalMilliseconds != 1050.0)
		{
			_syncClock.Interval = TimeSpan.FromMilliseconds(1050L);
		}
	}

	private async void FetchBubbleNotices()
	{
		if (GameQuietActive)
		{
			return;
		}
		long tickCount = Environment.TickCount64;
		if (_syncBusy)
		{
			return;
		}
		System.Windows.Controls.MenuItem syncToggle = _syncToggle;
		if (syncToggle == null || !syncToggle.IsChecked || tickCount < _nextSyncAttempt)
		{
			return;
		}
		int num = ((tickCount < _fastUntil) ? 1050 : 2600);
		if (_syncClock.Interval.TotalMilliseconds != (double)num)
		{
			_syncClock.Interval = TimeSpan.FromMilliseconds(num);
		}
		_syncBusy = true;
		int generation = _syncGeneration;
		try
		{
			long? bubbleCursor = _bubbleCursor;
			string path = "desktop/v1/bubbles" + ((!bubbleCursor.HasValue) ? "" : ("?after=" + bubbleCursor.GetValueOrDefault().ToString(CultureInfo.InvariantCulture)));
			using HttpRequestMessage req = PetChatRequest(HttpMethod.Get, path);
			using HttpResponseMessage reply = await BubbleHttp.SendAsync(req, _syncLife.Token);
			if (reply.StatusCode == HttpStatusCode.TooManyRequests || reply.StatusCode == HttpStatusCode.ServiceUnavailable)
			{
				double value = reply.Headers.RetryAfter?.Delta?.TotalMilliseconds ?? (reply.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow)?.TotalMilliseconds ?? 15000.0;
				_nextSyncAttempt = Environment.TickCount64 + (long)Math.Clamp(value, 2500.0, 900000.0);
				return;
			}
			reply.EnsureSuccessStatusCode();
			using JsonDocument jsonDocument = JsonDocument.Parse(await reply.Content.ReadAsStringAsync(_syncLife.Token));
			System.Windows.Controls.MenuItem syncToggle2 = _syncToggle;
			if (GameQuietActive || syncToggle2 == null || !syncToggle2.IsChecked || generation != _syncGeneration || _syncLife.IsCancellationRequested || !BubbleSyncCheckpoint.TryFeed(jsonDocument.RootElement, _bubbleCursor, out long cursor, out List<string> texts))
			{
				return;
			}
			foreach (string item in texts)
			{
				AppendPersistentBubble(item);
				FavorFastSync();
			}
			long tickCount2 = Environment.TickCount64;
			if (_bubblePairScope != null && (_bubbleCursor != cursor || tickCount2 >= _bubbleCheckpointAt))
			{
				_bubbleCheckpointAt = tickCount2 + (BubbleSyncCheckpoint.Write(BubbleCursorPath, _bubblePairScope, cursor, DateTimeOffset.UtcNow) ? 120000 : 15000);
			}
			_bubbleCursor = cursor;
			_syncFailures = 0;
			_nextSyncAttempt = 0L;
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException) ? 1 : 0) != 0)
		{
			if (generation == _syncGeneration && !_syncLife.IsCancellationRequested)
			{
				_nextSyncAttempt = Environment.TickCount64 + ReplyTiming.SyncRetry(++_syncFailures);
			}
		}
		finally
		{
			_syncBusy = false;
		}
	}

	private void BeginCarry(long now)
	{
		_dizzyUntil = 0L;
		_reactionLayer.Visibility = Visibility.Collapsed;
		_mouseShake.Clear();
		if (_carryArt == null)
		{
			_carryArt = ReadBodyStrip("Doulong-Carry-Frames.png", faceRight: false, null, 178);
		}
		_carryReleased = 0L;
		_carryStarted = now;
		PaintCarry(0);
	}

	private void ReleaseCarry(long now)
	{
		if (_carryPose >= 0)
		{
			_carryHeldPose = _carryPose;
			_carryReleased = now;
		}
	}

	private void PaintCarry(int frame)
	{
		Frame renderedFrame = SadCarry(frame) ?? _carryArt[frame] ?? _strips["look"][0];
		if (_carryPose == frame)
		{
			Frame? renderedFrame2 = _renderedFrame;
			if (renderedFrame2.HasValue && renderedFrame2.GetValueOrDefault().Bitmap == renderedFrame.Bitmap)
			{
				return;
			}
		}
		_carryPose = frame;
		SetRenderedFrame(renderedFrame);
	}

	private bool UpdateCarry(long now)
	{
		if (_dragging)
		{
			PaintCarry(CarryPlayback.WhileHeld(now - _carryStarted));
			return true;
		}
		if (_carryReleased == 0L)
		{
			return false;
		}
		int num = CarryPlayback.WhileReleased(now - _carryReleased, _carryHeldPose);
		if (num >= 0)
		{
			PaintCarry(num);
			return true;
		}
		_carryReleased = 0L;
		_carryPose = -1;
		SetState("idle", now);
		return false;
	}

	internal static int CheckCarryArt()
	{
		Frame?[] array = ReadBodyStrip("Doulong-Carry-Frames.png", faceRight: false, null, 178);
		HashSet<string> hashSet = new HashSet<string>();
		byte[] array2 = new byte[159744];
		Frame?[] array3 = array;
		int num = 0;
		while (num < array3.Length)
		{
			Frame? frame = array3[num];
			if (frame.HasValue)
			{
				Frame valueOrDefault = frame.GetValueOrDefault();
				if (valueOrDefault.AlphaBottom >= 197 && valueOrDefault.AlphaBottom <= 207 && valueOrDefault.Bitmap.IsFrozen)
				{
					valueOrDefault.Bitmap.CopyPixels(array2, 768, 0);
					hashSet.Add(Convert.ToHexString(SHA256.HashData(array2)));
					num++;
					continue;
				}
			}
			return 54;
		}
		if (hashSet.Count != 6)
		{
			return 55;
		}
		return 0;
	}

	private void AddChatMenu()
	{
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "和豆龙聊天…"
		};
		menuItem.Click += delegate
		{
			OpenChatPanel();
		};
		_menu.Items.Insert(0, menuItem);
		AddBubbleSync();
		ConfigureReplyMedia();
		ConfigureChatter();
		ConfigureManualScreens();
	}

	private void OpenChatPanel()
	{
		if (_submitGate.IsBusy)
		{
			return;
		}
		if (_chatPanel != null)
		{
			EndRoam(Environment.TickCount64);
			_chatPanel.Show();
			PinNearPet(_chatPanel, above: false);
			_chatPanel.Activate();
			_chatInput?.Focus();
			return;
		}
		EndRoam(Environment.TickCount64);
		bool paired = !string.IsNullOrWhiteSpace(_chatAccess);
		System.Windows.Controls.TextBox input = CreatePetInput();
		_chatInput = input;
		TextBlock status = PetText(paired ? "" : "当前未配对，暂时不能发送。", 12.0, PetMuted);
		System.Windows.Controls.Button send = PetButton("发送", primary: true);
		System.Windows.Controls.Button camera = PetButton("\ud83d\udcf7", primary: false);
		camera.ToolTip = "拉框截图";
		camera.FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Microsoft YaHei UI");
		AutomationProperties.SetName(camera, "框选截图发送给豆龙");
		Window tool = ComposePetChatWindow(input, status, send, paired, camera);
		camera.Click += delegate
		{
			OpenManualScreenPanel(tool, input, status);
		};
		_chatPanel = tool;
		CancellationTokenSource lifetime = new CancellationTokenSource();
		input.TextChanged += delegate
		{
			RefreshSend();
		};
		tool.Loaded += delegate
		{
			input.Focus();
		};
		tool.ContentRendered += delegate
		{
			PinNearPet(tool, above: false);
		};
		tool.Closed += delegate
		{
			lifetime.Cancel();
			_chatPanel = null;
			_chatInput = null;
			_nextRoam = Environment.TickCount64 + 4000;
		};
		bool composing = false;
		TextCompositionManager.AddPreviewTextInputStartHandler(input, delegate
		{
			composing = true;
		});
		TextCompositionManager.AddPreviewTextInputUpdateHandler(input, delegate
		{
			composing = true;
		});
		TextCompositionManager.AddPreviewTextInputHandler(input, delegate
		{
			composing = false;
		});
		input.LostKeyboardFocus += delegate
		{
			composing = false;
		};
		tool.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (!input.IsKeyboardFocusWithin || (!composing && e.Key != Key.ImeProcessed))
			{
				if (e.Key == Key.Escape)
				{
					e.Handled = true;
					tool.Hide();
				}
				else
				{
					ModifierKeys modifiers = Keyboard.Modifiers;
					if (input.IsKeyboardFocusWithin && e.Key == Key.Return && (modifiers == ModifierKeys.None || modifiers == ModifierKeys.Control))
					{
						e.Handled = true;
						if (!e.IsRepeat && send.IsEnabled)
						{
							send.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
						}
					}
				}
			}
		};
		RefreshSend();
		send.Click += async delegate
		{
			if (paired && send.IsEnabled && !_submitGate.IsBusy)
			{
				string text = input.Text.Trim();
				if (text.Length != 0)
				{
					int lease = _submitGate.TryStart();
					if (lease != 0)
					{
						input.IsReadOnly = true;
						RefreshSend();
						if (tool.IsVisible)
						{
							tool.Hide();
						}
						FavorFastSync();
						int thinking = 0;
						Guid id = Guid.NewGuid();
						bool accepted = false;
						bool mayHaveBeenSent = false;
						bool reopenDraft = false;
						try
						{
							thinking = BeginReplyThinking();
							status.Text = "正在提交…";
							try
							{
								using HttpResponseMessage httpResponseMessage = await ChatSubmit(_chatAccess, id, text, lifetime.Token);
								bool flag;
								switch ((int)httpResponseMessage.StatusCode)
								{
								case 400:
								case 401:
								case 403:
								case 413:
								case 423:
								case 429:
									flag = true;
									break;
								default:
									flag = false;
									break;
								}
								if (flag)
								{
									reopenDraft = true;
									status.Text = "没能发送，已保留草稿。";
									return;
								}
								if (httpResponseMessage.IsSuccessStatusCode)
								{
									Accept(ref accepted, lease);
								}
								else
								{
									mayHaveBeenSent = true;
								}
							}
							catch (Exception ex) when (((Func<bool>)delegate
							{
								// Could not convert BlockContainer to single expression
								Exception ex2 = ex;
								return ((Func<bool>)delegate
								{
									bool flag3 = !lifetime.IsCancellationRequested;
									if (flag3)
									{
										flag3 = ((ex2 is HttpRequestException || ex2 is OperationCanceledException) ? true : false);
									}
									return flag3;
								})();
							}).Invoke())
							{
								mayHaveBeenSent = true;
							}
							if (mayHaveBeenSent)
							{
								status.Text = "正在确认是否已发送…";
							}
							long started = Environment.TickCount64;
							long confirmationDeadline = started + 22000;
							long replyDeadline = started + 240000;
							int failures = 0;
							bool flag2 = false;
							Exception ex4 = default(Exception);
							while (Environment.TickCount64 < (accepted ? replyDeadline : confirmationDeadline))
							{
								int delay = ReplyTiming.ReceiptDelay(Environment.TickCount64 - started);
								try
								{
									using HttpRequestMessage req = PetChatRequest(HttpMethod.Get, "desktop/v1/messages/" + id.ToString("D"));
									using HttpResponseMessage read = await ChatHttp.SendAsync(req, lifetime.Token);
									if (read.StatusCode == HttpStatusCode.Gone)
									{
										if (!accepted)
										{
											Accept(ref accepted, lease);
										}
										status.Text = "这条消息已过期，可在 ChatGPT 查看原对话。";
										return;
									}
									HttpStatusCode statusCode = read.StatusCode;
									if ((statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden) ? true : false)
									{
										if (accepted)
										{
											ShowChatBubble("暂时无法取回回复，可在 ChatGPT 查看。");
										}
										else
										{
											status.Text = "未确认发送，已保留草稿。";
										}
										return;
									}
									if (read.StatusCode == HttpStatusCode.TooManyRequests || read.StatusCode == HttpStatusCode.ServiceUnavailable)
									{
										double? num = read.Headers.RetryAfter?.Delta?.TotalMilliseconds;
										double num3;
										if (!num.HasValue)
										{
											TimeSpan? timeSpan = read.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow;
											if (!timeSpan.HasValue)
											{
												int num2 = failures + 1;
												failures = num2;
												num3 = ReplyTiming.SyncRetry(num2);
											}
											else
											{
												num3 = timeSpan.GetValueOrDefault().TotalMilliseconds;
											}
										}
										else
										{
											num3 = num.GetValueOrDefault();
										}
										double value = num3;
										delay = (int)Math.Clamp(value, 750.0, 900000.0);
									}
									else if (read.StatusCode != HttpStatusCode.NotFound)
									{
										read.EnsureSuccessStatusCode();
										using JsonDocument jsonDocument = JsonDocument.Parse(await read.Content.ReadAsStringAsync(lifetime.Token));
										JsonElement rootElement = jsonDocument.RootElement;
										if (rootElement.TryGetProperty("id", out var value2) && value2.ValueKind == JsonValueKind.String && value2.TryGetGuid(out var value3) && value3 == id && rootElement.TryGetProperty("state", out var value4) && value4.ValueKind == JsonValueKind.String)
										{
											Accept(ref accepted, lease);
											failures = 0;
											if (value4.ValueEquals("replied") && rootElement.TryGetProperty("room_verified", out var value5) && value5.ValueKind == JsonValueKind.True && rootElement.TryGetProperty("reply", out var value6) && value6.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value6.GetString()))
											{
												EndReplyThinking(thinking);
												ShowChatBubble(value6.GetString());
												return;
											}
										}
									}
								}
								catch (Exception ex3) when (((Func<bool>)delegate
								{
									// Could not convert BlockContainer to single expression
									ex4 = ex3;
									return ((Func<bool>)delegate
									{
										flag2 = !lifetime.IsCancellationRequested;
										if (flag2)
										{
											flag2 = ((ex4 is HttpRequestException || ex4 is OperationCanceledException || ex4 is JsonException) ? true : false);
										}
										return flag2;
									})();
								}).Invoke())
								{
									int num4 = failures + 1;
									failures = num4;
									delay = ReplyTiming.SyncRetry(num4);
								}
								long num5 = (accepted ? replyDeadline : confirmationDeadline) - Environment.TickCount64;
								if (num5 > 0)
								{
									await Task.Delay((int)Math.Min(delay, num5), lifetime.Token);
								}
							}
							if (accepted)
							{
								ShowChatBubble("还没收到这条回复，可在 ChatGPT 查看原对话。");
							}
							else
							{
								status.Text = "未确认发送，草稿还在。不确定是否已发出时，请先查看原对话。";
							}
						}
						catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
						{
						}
						finally
						{
							EndReplyThinking(thinking);
							if (_submitGate.Release(lease) && !lifetime.IsCancellationRequested)
							{
								input.IsReadOnly = false;
								RefreshSend();
								if (reopenDraft && _chatPanel == tool && !tool.IsVisible)
								{
									tool.Show();
									PinNearPet(tool, above: false);
									tool.Activate();
									input.Focus();
								}
								else if (!accepted && mayHaveBeenSent)
								{
									ShowChatBubble("暂未确认是否发送成功。草稿还在，重发前可以先查看原对话。");
								}
							}
						}
					}
				}
			}
		};
		tool.Show();
		void Accept(ref bool accepted, int lease)
		{
			if (!accepted)
			{
				accepted = true;
				if (_submitGate.Release(lease) && !lifetime.IsCancellationRequested)
				{
					input.Clear();
					status.Text = "";
					input.IsReadOnly = false;
					RefreshSend();
				}
			}
		}
		void RefreshSend()
		{
			send.IsEnabled = paired && !_submitGate.IsBusy && !input.IsReadOnly && !string.IsNullOrWhiteSpace(input.Text);
			camera.IsEnabled = paired && !_submitGate.IsBusy && !input.IsReadOnly;
		}
	}

	private static async Task<HttpResponseMessage> ChatSubmit(string key, Guid id, string message, CancellationToken ct)
	{
		throw new NotSupportedException("The community build is offline.");
	}

	internal static int ChatSelfTest()
	{
		return 1;
	}

	private HttpRequestMessage PetChatRequest(HttpMethod method, string path)
	{
		throw new NotSupportedException("The community build is offline.");
	}

	private void ShowChatBubble(string value)
	{
		AppendPersistentBubble(value);
	}

	private void PinNearPet(Window window, bool above)
	{
		if (!above && window == _chatPanel && RestoreUiWindowPosition(window, "chat"))
		{
			return;
		}
		nint handle = new WindowInteropHelper(window).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect) || !GetWindowRect(_handle, out var rect2))
		{
			return;
		}
		WorkArea area = AreaFor(System.Drawing.Rectangle.FromLTRB(rect2.Left, rect2.Top, rect2.Right, rect2.Bottom));
		int num = rect.Right - rect.Left;
		int num2 = rect.Bottom - rect.Top;
		int item = rect2.Left + (rect2.Right - rect2.Left - num) / 2;
		(int, int) tuple = (item, above ? (rect2.Top - num2 - 9) : (rect2.Bottom + 9));
		(int, int) tuple2 = (item, above ? (rect2.Bottom + 9) : (rect2.Top - num2 - 9));
		(int, int) tuple3 = RoamGeometry.Clamp(area, tuple.Item1, tuple.Item2, num, num2);
		if (tuple.Item2 < area.Top || tuple.Item2 + num2 > area.Bottom)
		{
			tuple3 = RoamGeometry.Clamp(area, tuple2.Item1, tuple2.Item2, num, num2);
		}
		if (above)
		{
			Window chatPanel = _chatPanel;
			if (chatPanel != null && chatPanel.IsVisible && GetWindowRect(new WindowInteropHelper(_chatPanel).Handle, out var rect3))
			{
				(int, int)[] obj = new(int, int)[4]
				{
					tuple3,
					(rect3.Left - num - 12, rect3.Bottom - num2),
					(rect3.Right + 12, rect3.Bottom - num2),
					(item, rect3.Top - num2 - 10)
				};
				int num3 = int.MaxValue;
				(int, int)[] array = obj;
				for (int i = 0; i < array.Length; i++)
				{
					(int, int) tuple4 = array[i];
					(int, int) tuple5 = RoamGeometry.Clamp(area, tuple4.Item1, tuple4.Item2, num, num2);
					int num4 = Math.Max(0, Math.Min(tuple5.Item1 + num, rect3.Right) - Math.Max(tuple5.Item1, rect3.Left)) * Math.Max(0, Math.Min(tuple5.Item2 + num2, rect3.Bottom) - Math.Max(tuple5.Item2, rect3.Top));
					if (num4 < num3)
					{
						num3 = num4;
						tuple3 = tuple5;
					}
					if (num3 == 0)
					{
						break;
					}
				}
			}
		}
		SetWindowPos(handle, IntPtr.Zero, tuple3.Item1, tuple3.Item2, 0, 0, 21u);
	}

	private bool ScreenRouteOn()
	{
		if (!NestActive)
		{
			System.Windows.Controls.MenuItem chatterToggle = _chatterToggle;
			if (chatterToggle != null && chatterToggle.IsChecked)
			{
				System.Windows.Controls.MenuItem syncToggle = _syncToggle;
				if (syncToggle != null && syncToggle.IsChecked)
				{
					return ScreenConsent();
				}
			}
		}
		return false;
	}

	private void ConfigureChatter()
	{
		bool flag = !string.IsNullOrWhiteSpace(_chatAccess);
		System.Windows.Controls.MenuItem toggle = new System.Windows.Controls.MenuItem
		{
			Header = "主动搭话",
			IsCheckable = true,
			IsEnabled = flag,
			IsChecked = (flag && File.Exists(ChatterMasterFlag)),
			ToolTip = "开启后按设置的概率，每分钟判定一次。触发时看一眼当前屏幕。"
		};
		_chatterToggle = toggle;
		_menu.Items.Add(toggle);
		ConfigureChatterChance();
		ConfigureProactiveEvents();
		toggle.Click += delegate
		{
			try
			{
				if (toggle.IsChecked)
				{
					Directory.CreateDirectory(ChatterPath);
					File.WriteAllText(ChatterMasterFlag, "v1");
				}
				else if (File.Exists(ChatterMasterFlag))
				{
					File.Delete(ChatterMasterFlag);
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				toggle.IsChecked = false;
			}
			if (toggle.IsChecked)
			{
				_chatterClock.Start();
			}
			else
			{
				_chatterClock.Stop();
				_chatterRun?.Cancel();
				CloseInterestLens();
			}
		};
		_chatterClock.Tick += async delegate
		{
			await CheckForChatter(manual: false);
		};
		base.ContentRendered += async delegate
		{
			if (toggle.IsChecked)
			{
				_chatterClock.Start();
			}
			if (StartWithManualGlance)
			{
				await CheckForChatter(manual: true);
			}
		};
		base.Closed += delegate
		{
			_chatterClock.Stop();
			_chatterRun?.Cancel();
			CloseInterestLens();
		};
	}

	private async Task CheckForChatter(bool manual)
	{
		if (IsDailyActivityPlaying || GameQuietActive)
		{
			return;
		}
		System.Windows.Controls.MenuItem chatterToggle = _chatterToggle;
		if (chatterToggle == null || !chatterToggle.IsChecked)
		{
			return;
		}
		System.Windows.Controls.MenuItem syncToggle = _syncToggle;
		if (syncToggle == null || !syncToggle.IsChecked || _chatterRun != null || _dragging || _menu.IsOpen || (_sizeDialog?.IsVisible ?? false) || (_chanceDialog?.IsVisible ?? false) || (_chatPanel?.IsVisible ?? false) || _thinkingToken != 0 || NestActive || _yarnInvite.Active || BowlEatingActive || ActivityAway || _play != Game.None || _state == "dizzy" || (!manual && ChatterPolicy.Draw(DateTimeOffset.Now, "screen", _chatterChance, Random.Shared.Next(100)) == null) || !ScreenRouteOn())
		{
			return;
		}
		nint hwnd = ChatterForeground();
		if (!TryScreenTarget(hwnd, out var target))
		{
			return;
		}
		using CancellationTokenSource run = new CancellationTokenSource(TimeSpan.FromSeconds(108L));
		_chatterRun = run;
		Guid id = Guid.NewGuid();
		string png = null;
		try
		{
			png = await CaptureOneMonitor(hwnd, target, id, run.Token);
			if (GameQuietActive || png == null || !ScreenRouteOn() || run.IsCancellationRequested || !SameScreenTarget(hwnd, target))
			{
				return;
			}
			using HttpResponseMessage sent = await ChatSubmit(_chatAccess, id, "@doulong/glance/v1:screen:" + id.ToString("N"), run.Token);
			if (!sent.IsSuccessStatusCode)
			{
				return;
			}
			while (ScreenRouteOn())
			{
				using HttpRequestMessage req = PetChatRequest(HttpMethod.Get, "desktop/v1/messages/" + id.ToString("D"));
				using HttpResponseMessage received = await ChatHttp.SendAsync(req, run.Token);
				HttpStatusCode statusCode = received.StatusCode;
				if ((statusCode == HttpStatusCode.Forbidden || statusCode == HttpStatusCode.Gone) ? true : false)
				{
					return;
				}
				if (received.IsSuccessStatusCode)
				{
					using JsonDocument jsonDocument = JsonDocument.Parse(await received.Content.ReadAsStringAsync(run.Token));
					JsonElement rootElement = jsonDocument.RootElement;
					if (rootElement.TryGetProperty("id", out var value) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var value2) && value2 == id && rootElement.TryGetProperty("state", out var value3) && value3.ValueEquals("replied") && rootElement.TryGetProperty("room_verified", out var value4) && value4.ValueKind == JsonValueKind.True && rootElement.TryGetProperty("reply", out var value5) && value5.ValueKind == JsonValueKind.String)
					{
						string text = value5.GetString();
						if (text != null)
						{
							int length = text.Length;
							if (length > 0 && length <= 240)
							{
								if (!GameQuietActive && ScreenRouteOn())
								{
									MaybeShowLens(id, hwnd, target);
									AppendPersistentBubble(text);
								}
								return;
							}
						}
					}
				}
				await Task.Delay(1700, run.Token);
			}
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			EraseGlance(png);
			EraseGlance(LensPath(id));
			if (_chatterRun == run)
			{
				_chatterRun = null;
			}
		}
	}

	[DllImport("user32.dll", EntryPoint = "GetForegroundWindow")]
	private static extern nint ChatterForeground();

	[DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
	private static extern uint ChatterProcess(nint hwnd, out uint process);

	private void ConfigureChatterChance()
	{
		try
		{
			if (File.Exists(ChatterChancePath) && int.TryParse(File.ReadAllText(ChatterChancePath), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				_chatterChance = Math.Clamp(result, 0, 100);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		System.Windows.Controls.MenuItem choice = new System.Windows.Controls.MenuItem();
		Header();
		_menu.Items.Add(choice);
		choice.Click += delegate
		{
			TextBlock caption;
			Slider slider;
			if (_chanceDialog != null)
			{
				_chanceDialog.Activate();
			}
			else
			{
				SolidColorBrush foreground = Tone(71, 48, 109);
				System.Windows.Controls.Button button = BookButton("保存", primary: true);
				button.IsDefault = true;
				caption = new TextBlock
				{
					FontSize = 21.0,
					FontWeight = FontWeights.SemiBold,
					Foreground = foreground
				};
				slider = new Slider
				{
					Minimum = 0.0,
					Maximum = 100.0,
					Value = _chatterChance,
					IsSnapToTickEnabled = true,
					TickFrequency = 1.0,
					SmallChange = 1.0,
					LargeChange = 10.0,
					IsMoveToPointEnabled = true,
					Margin = new Thickness(0.0, 12.0, 0.0, 12.0),
					AutoToolTipPlacement = AutoToolTipPlacement.TopLeft
				};
				AutomationProperties.SetName(slider, "主动搭话概率百分比");
				Value();
				slider.ValueChanged += delegate
				{
					Value();
				};
				TextBlock tip = new TextBlock
				{
					Visibility = Visibility.Collapsed,
					TextWrapping = TextWrapping.Wrap,
					Foreground = foreground
				};
				StackPanel stackPanel = new StackPanel
				{
					Margin = new Thickness(18.0)
				};
				stackPanel.Children.Add(caption);
				stackPanel.Children.Add(slider);
				stackPanel.Children.Add(tip);
				button.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
				button.Margin = new Thickness(0.0, 18.0, 0.0, 0.0);
				stackPanel.Children.Add(button);
				Window win = new Window
				{
					Title = "主动搭话概率",
					Width = 365.0,
					SizeToContent = SizeToContent.Height,
					ResizeMode = ResizeMode.NoResize,
					FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
					Background = DoulongUiArt.Page,
					Owner = this,
					ShowInTaskbar = false,
					WindowStartupLocation = WindowStartupLocation.CenterScreen,
					Content = stackPanel
				};
				StyleAdjustment(win, stackPanel, caption, slider);
				_chanceDialog = win;
				win.Closed += delegate
				{
					_chanceDialog = null;
				};
				button.Click += delegate
				{
					int chatterChance = (int)slider.Value;
					string text = ChatterChancePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
					try
					{
						Directory.CreateDirectory(ChatterPath);
						try
						{
							File.WriteAllText(text, chatterChance.ToString(CultureInfo.InvariantCulture));
							File.Move(text, ChatterChancePath, overwrite: true);
						}
						finally
						{
							if (File.Exists(text))
							{
								File.Delete(text);
							}
						}
						_chatterChance = chatterChance;
						Header();
						win.Close();
					}
					catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
					{
						tip.Text = "保存失败，原来的概率没有改动。";
						tip.Visibility = Visibility.Visible;
					}
				};
				win.Show();
			}
			void Value()
			{
				caption.Text = $"每分钟搭话概率：{(int)slider.Value}%";
			}
		};
		void Header()
		{
			choice.Header = $"主动搭话概率…（{_chatterChance}%）";
		}
	}

	private static BitmapSource[]? LoadPetWorkAtlas(string name)
	{
		BitmapSource[] array;
		try
		{
			using FileStream bitmapStream = File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", name));
			BitmapFrame bitmapFrame = BitmapDecoder.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
			int num = bitmapFrame.PixelWidth / 4;
			int num2 = bitmapFrame.PixelHeight / 3;
			bool flag = ((num < 85 || num > 1300) ? true : false);
			if (!flag)
			{
				flag = ((num2 < 85 || num2 > 1300) ? true : false);
			}
			if (flag)
			{
				array = null;
			}
			else
			{
				BitmapSource[] array2 = new BitmapSource[12];
				int num3 = num;
				int num4 = num2;
				int num5 = 0;
				int num6 = 0;
				int num7 = 0;
				while (true)
				{
					if (num7 < array2.Length)
					{
						Int32Rect sourceRect = new Int32Rect(num7 % 4 * bitmapFrame.PixelWidth / 4, num7 / 4 * bitmapFrame.PixelHeight / 3, num, num2);
						FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(array2[num7] = new CroppedBitmap(bitmapFrame, sourceRect), PixelFormats.Bgra32, null, 0.0);
						byte[] array3 = new byte[num * num2 * 4];
						formatConvertedBitmap.CopyPixels(array3, num * 4, 0);
						int num8 = num;
						int num9 = num2;
						int num10 = 0;
						int num11 = 0;
						int num12 = 0;
						for (int i = 0; i < num2; i++)
						{
							for (int j = 0; j < num; j++)
							{
								if (array3[(i * num + j) * 4 + 3] >= 175)
								{
									num8 = Math.Min(num8, j);
									num9 = Math.Min(num9, i);
									num10 = Math.Max(num10, j);
									num11 = Math.Max(num11, i);
									num12++;
								}
							}
						}
						if (num12 < num * num2 / 25 || num11 - num9 < num2 / 4)
						{
							array = null;
							break;
						}
						num3 = Math.Min(num3, num8);
						num4 = Math.Min(num4, num9);
						num5 = Math.Max(num5, num10);
						num6 = Math.Max(num6, num11);
						num7++;
						continue;
					}
					num3 = Math.Max(0, num3 - 8);
					num4 = Math.Max(0, num4 - 7);
					num5 = Math.Min(num - 1, num5 + 8);
					num6 = Math.Min(num2 - 1, num6 + 7);
					for (int k = 0; k < array2.Length; k++)
					{
						CroppedBitmap croppedBitmap = new CroppedBitmap(array2[k], new Int32Rect(num3, num4, num5 - num3 + 1, num6 - num4 + 1));
						croppedBitmap.Freeze();
						array2[k] = croppedBitmap;
					}
					array = array2;
					break;
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is FileFormatException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			array = null;
		}
		BitmapSource[] array4 = array;
		Doulong03.Visual.Track(array4, name, mirror: false, null, 0, wet: false, walking: false, worried: false);
		return array4;
	}

	private static int ChoreFrame(long elapsed, long a, long b, long c)
	{
		if (elapsed >= a)
		{
			if (elapsed >= b)
			{
				if (elapsed >= c)
				{
					return 3;
				}
				return 2;
			}
			return 1;
		}
		return 0;
	}

	private static BitmapSource? FarmChorePose(string operation, long age)
	{
		BitmapSource[] value = FarmChoreFrames.Value;
		bool flag = value == null;
		if (!flag)
		{
			flag = ((age < 0 || age >= 7000) ? true : false);
		}
		if (flag)
		{
			return null;
		}
		int num = operation switch
		{
			"plant" => ChoreFrame(age, 470L, 1450L, 2880L), 
			"water" => 4 + ChoreFrame(age, 560L, 1400L, 4350L), 
			"harvest" => 8 + ChoreFrame(age, 500L, 1500L, 3400L), 
			_ => -1, 
		};
		if (num >= 0)
		{
			return value[num];
		}
		return null;
	}

	private static System.Windows.Point PondDockFoot(double progress)
	{
		double num = Math.Clamp(progress, 0.0, 1.0);
		if (num < 0.48)
		{
			double num2 = num / 0.48;
			return new System.Windows.Point(52.0 + 15.0 * num2, 438.0 - 82.0 * num2);
		}
		double num3 = (num - 0.48) / 0.52;
		return new System.Windows.Point(67.0 + 95.0 * num3, 356.0 - 35.0 * num3);
	}

	private static bool MirrorPondChore(BitmapSource frame)
	{
		BitmapSource[]? value = PondChoreFrames.Value;
		return frame != ((value != null) ? value[6] : null);
	}

	private static BitmapSource? PondChorePose(string operation, long age)
	{
		BitmapSource[] value = PondChoreFrames.Value;
		if (value == null || age < 0)
		{
			return null;
		}
		int num = ((operation == "cast") ? ((age >= 2600) ? (4 + ChoreFrame(age - 2600, 320L, 840L, 1600L)) : ChoreFrame(age, 440L, 980L, 1660L)) : ((!(operation == "reel")) ? (-1) : (8 + ChoreFrame(age, 700L, 1420L, 2900L))));
		if (num >= 0)
		{
			return value[num];
		}
		return null;
	}

	internal static int CheckChores()
	{
		BitmapSource[] value = FarmChoreFrames.Value;
		BitmapSource[] value2 = PondChoreFrames.Value;
		if (value == null || value.Length != 12 || value2 == null || value2.Length != 12)
		{
			return 81;
		}
		if (FarmChorePose("plant", 0L) != value[0] || FarmChorePose("plant", 1600L) != value[2] || FarmChorePose("water", 2000L) != value[6] || FarmChorePose("harvest", 3800L) != value[11] || FarmChorePose("plant", 7100L) != null)
		{
			return 82;
		}
		if (PondChorePose("cast", 2000L) != value2[3] || PondChorePose("cast", 3350L) != value2[5] || PondChorePose("reel", 2000L) != value2[10])
		{
			return 83;
		}
		return 0;
	}

	private static SolidColorBrush Tone(byte r, byte g, byte b)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private void PolishPetMenu()
	{
		_menu.FontFamily = PetFont;
		_menu.FontSize = 13.0;
		_menu.Padding = new Thickness(4.0);
		_menu.BorderBrush = PetLine;
		_menu.Background = PetPaper;
		_menu.Foreground = PetInk;
		foreach (object item in (IEnumerable)_menu.Items)
		{
			if (item is System.Windows.Controls.MenuItem menuItem)
			{
				menuItem.Padding = new Thickness(9.0, 5.0, 12.0, 5.0);
				if (menuItem.Header as string == "和豆龙聊天…")
				{
					menuItem.FontWeight = FontWeights.SemiBold;
					menuItem.Foreground = PetPurple;
				}
			}
		}
	}

	private static TextBlock PetText(string value, double size, System.Windows.Media.Brush color)
	{
		return new TextBlock
		{
			Text = value,
			FontFamily = PetFont,
			FontSize = size,
			Foreground = color,
			TextWrapping = TextWrapping.Wrap
		};
	}

	private static System.Windows.Controls.Button PetButton(string caption, bool primary)
	{
		System.Windows.Controls.Button button = BookButton(caption, primary);
		button.Margin = new Thickness(0.0);
		button.MinWidth = (primary ? 85 : 34);
		if (caption == "×")
		{
			button.Padding = new Thickness(0.0);
			button.FontSize = 18.0;
		}
		return button;
	}

	private Border PetCard(UIElement child)
	{
		return new Border
		{
			Background = CandyBrush("Sky"),
			BorderBrush = Tone(177, 143, 210),
			BorderThickness = new Thickness(1.6),
			CornerRadius = new CornerRadius(24.0),
			Child = child,
			Margin = new Thickness(7.0),
			Effect = new DropShadowEffect
			{
				BlurRadius = 15.0,
				ShadowDepth = 2.0,
				Opacity = 0.2,
				Color = System.Windows.Media.Color.FromRgb(58, 33, 84)
			}
		};
	}

	private Window PetChrome(string title, double width, UIElement contents, bool activate = true)
	{
		return new Window
		{
			Owner = this,
			Title = title,
			Width = width,
			SizeToContent = SizeToContent.Height,
			ShowInTaskbar = false,
			ShowActivated = activate,
			Topmost = true,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Content = PetCard(contents)
		};
	}

	private Grid TitleRow(string title, string subtitle, System.Windows.Controls.Button close)
	{
		Grid obj = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(53.0)
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				},
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			}
		};
		System.Windows.Controls.Image image = new System.Windows.Controls.Image();
		Doulong03.Visual.MenuPortrait(image, _strips["idle"][0].Bitmap, this);
		image.Width = 35.0;
		image.Height = 35.0;
		image.Stretch = Stretch.Uniform;
		System.Windows.Controls.Image child = image;
		Border element = new Border
		{
			Width = 43.0,
			Height = 43.0,
			CornerRadius = new CornerRadius(22.0),
			Background = System.Windows.Media.Brushes.White,
			BorderBrush = Tone(194, 162, 228),
			BorderThickness = new Thickness(1.0),
			Child = child,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center
		};
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
		};
		TextBlock textBlock = PetText(title + "  ✦", 16.0, BookCover);
		textBlock.FontWeight = FontWeights.SemiBold;
		stackPanel.Children.Add(textBlock);
		close.VerticalAlignment = VerticalAlignment.Top;
		obj.Children.Add(element);
		Grid.SetColumn(stackPanel, 1);
		obj.Children.Add(stackPanel);
		Grid.SetColumn(close, 2);
		obj.Children.Add(close);
		return obj;
	}

	private static System.Windows.Controls.TextBox CreatePetInput()
	{
		System.Windows.Controls.TextBox obj = new System.Windows.Controls.TextBox
		{
			AcceptsReturn = true,
			TextWrapping = TextWrapping.Wrap,
			MaxLength = 800,
			Height = 74.0,
			Padding = new Thickness(9.0, 7.0, 9.0, 7.0),
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			BorderThickness = new Thickness(0.0),
			Background = System.Windows.Media.Brushes.Transparent,
			Foreground = PetInk,
			CaretBrush = PetPurple,
			FontFamily = PetFont,
			FontSize = 14.0
		};
		AutomationProperties.SetName(obj, "写给豆龙");
		return obj;
	}

	private Window ComposePetChatWindow(System.Windows.Controls.TextBox input, TextBlock status, System.Windows.Controls.Button send, bool paired, System.Windows.Controls.Button camera)
	{
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(15.0)
		};
		System.Windows.Controls.Button close = PetButton("×", primary: false);
		AutomationProperties.SetName(close, "收起聊天");
		Grid grid = TitleRow("和豆龙聊天", "", close);
		grid.Background = System.Windows.Media.Brushes.Transparent;
		stackPanel.Children.Add(grid);
		Grid grid2 = new Grid();
		TextBlock hint = PetText(paired ? "写点什么给豆龙…" : "配对后即可输入", 14.0, PetMuted);
		hint.Margin = new Thickness(10.0, 7.0, 8.0, 0.0);
		hint.VerticalAlignment = VerticalAlignment.Top;
		hint.IsHitTestVisible = false;
		grid2.Children.Add(input);
		grid2.Children.Add(hint);
		input.IsEnabled = paired;
		input.TextChanged += delegate
		{
			hint.Visibility = ((input.Text.Length != 0) ? Visibility.Collapsed : Visibility.Visible);
		};
		Border entry = new Border
		{
			Background = PetWhite,
			BorderBrush = PetLine,
			BorderThickness = new Thickness(1.5),
			CornerRadius = new CornerRadius(16.0),
			Margin = new Thickness(0.0, 12.0, 0.0, 10.0),
			Child = grid2
		};
		input.GotKeyboardFocus += delegate
		{
			entry.BorderBrush = PetPurple;
		};
		input.LostKeyboardFocus += delegate
		{
			entry.BorderBrush = PetLine;
		};
		stackPanel.Children.Add(entry);
		Grid grid3 = new Grid();
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(status);
		AutomationProperties.SetName(status, "发送状态");
		AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		camera.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
		stackPanel3.Children.Add(camera);
		stackPanel3.Children.Add(send);
		grid3.Children.Add(stackPanel2);
		Grid.SetColumn(stackPanel3, 1);
		grid3.Children.Add(stackPanel3);
		stackPanel.Children.Add(grid3);
		Window tool = PetChrome("豆龙聊天", 354.0, stackPanel);
		UseDragHeader(tool, grid, "chat", () => close.IsMouseOver);
		close.Click += delegate
		{
			tool.Hide();
		};
		return tool;
	}

	private (Border Card, System.Windows.Controls.Button Close) ComposePetReplyCard(string value, BitmapSource? picture, string title = "豆龙的回复")
	{
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(14.0)
		};
		System.Windows.Controls.Button button = PetButton("×", primary: false);
		AutomationProperties.SetName(button, "关闭回复");
		stackPanel.UseLayoutRounding = true;
		stackPanel.SnapsToDevicePixels = true;
		TextOptions.SetTextFormattingMode(stackPanel, TextFormattingMode.Display);
		TextOptions.SetTextRenderingMode(stackPanel, TextRenderingMode.Grayscale);
		System.Windows.Media.FontFamily fontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
		Grid grid = TitleRow(title, "", button);
		foreach (UIElement child in grid.Children)
		{
			if (!(child is StackPanel stackPanel2))
			{
				continue;
			}
			foreach (UIElement child2 in stackPanel2.Children)
			{
				if (child2 is TextBlock textBlock)
				{
					textBlock.FontFamily = fontFamily;
				}
			}
		}
		button.FontFamily = fontFamily;
		stackPanel.Children.Add(grid);
		System.Windows.Controls.TextBox textBox = new System.Windows.Controls.TextBox
		{
			Text = value,
			IsReadOnly = true,
			MaxHeight = 235.0,
			MinHeight = 32.0,
			TextWrapping = TextWrapping.Wrap,
			Padding = new Thickness(0.0),
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Background = System.Windows.Media.Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			Foreground = PetInk,
			FontFamily = fontFamily,
			FontSize = 14.0,
			Margin = new Thickness(1.0, 9.0, 1.0, 2.0),
			UseLayoutRounding = true,
			SnapsToDevicePixels = true
		};
		AutomationProperties.SetName(textBox, "豆龙的回复正文");
		if (!string.IsNullOrWhiteSpace(value))
		{
			textBox.Margin = new Thickness(0.0);
			stackPanel.Children.Add(new Border
			{
				Background = Tone(byte.MaxValue, 253, byte.MaxValue),
				CornerRadius = new CornerRadius(6.0, 16.0, 16.0, 16.0),
				BorderBrush = System.Windows.Media.Brushes.White,
				BorderThickness = new Thickness(1.5),
				Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
				Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
				Child = textBox
			});
		}
		if (picture != null)
		{
			System.Windows.Controls.Image image = new System.Windows.Controls.Image
			{
				Source = picture,
				Stretch = Stretch.Uniform,
				StretchDirection = StretchDirection.DownOnly,
				MaxHeight = 220.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				UseLayoutRounding = true,
				SnapsToDevicePixels = true
			};
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			AutomationProperties.SetName(image, "豆龙回复附图");
			stackPanel.Children.Add(new Border
			{
				Child = image,
				Background = PetLavender,
				BorderBrush = PetLine,
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(12.0),
				Padding = new Thickness(5.0),
				Margin = new Thickness(0.0, 8.0, 0.0, 1.0)
			});
		}
		Border border = PetCard(stackPanel);
		border.Margin = new Thickness(7.0, 5.0, 7.0, 4.0);
		return (Card: border, Close: button);
	}

	private (int Fullness, int Mood) DoulongNeeds()
	{
		return (Fullness: CareClock.State.Fullness, Mood: CareClock.State.Mood);
	}

	private int DoulongEnergy()
	{
		return CareClock.State.Energy;
	}

	private bool CanDoAutomaticGame()
	{
		return CareClock.State.CanVisit;
	}

	private static bool NeedEnergy(DoulongCareSave s)
	{
		return s.Energy < 25;
	}

	private void ConfigureCare(Grid root)
	{
		BuildCareHover();
		root.Children.Add(_careRef);
		root.Children.Add(_careIcon);
		TextBlock careRef = _careRef;
		Visibility visibility = (_careIcon.Visibility = Visibility.Collapsed);
		Visibility visibility3 = visibility;
		careRef.Visibility = visibility3;
		base.Closed += delegate
		{
			SaveCareIfChanged();
		};
	}

	private void SaveCareIfChanged()
	{
		if (_careClock != null && FarmCore().State.Care != _careClock.State)
		{
			FarmCore().SaveCare(_careClock.State, 0);
		}
	}

	private bool TryFeedDoulong(int price, int fullness, int mood)
	{
		bool flag = ((price < 0 || price > 100) ? true : false);
		if (!flag)
		{
			flag = ((fullness < 1 || fullness > 100) ? true : false);
		}
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = ((mood < 0 || mood > 100) ? true : false);
		}
		if (flag2 || FarmCore().State.Coins < price)
		{
			return false;
		}
		DoulongCareClock careClock = CareClock;
		DoulongCareSave doulongCareSave = careClock.State.Change(fullness, mood);
		if (careClock.State.Fullness == 100 || doulongCareSave == careClock.State || !FarmCore().SaveCare(doulongCareSave, price))
		{
			return false;
		}
		careClock.State = doulongCareSave;
		return true;
	}

	private void RewardPlayMood(int value, long now)
	{
		if (now - _lastPlayMood >= 8000)
		{
			_lastPlayMood = now;
			CareClock.State = CareClock.State.Change(0, value);
			SaveCareIfChanged();
		}
	}

	private void SpendChoreNeeds()
	{
		CareClock.State = CareClock.State.Change(-2, 0, -3);
		SaveCareIfChanged();
	}

	private static int CareLook(DoulongCareSave s)
	{
		if (s.Fullness >= 30)
		{
			if (s.Mood >= 30)
			{
				if (s.Energy >= 25)
				{
					return -1;
				}
				return 2;
			}
			return 1;
		}
		return 0;
	}

	private void UpdateCareClock(long now)
	{
		DoulongCareClock careClock = CareClock;
		long milliseconds = ((_careLast < 0) ? 0 : (now - _careLast));
		_careLast = now;
		careClock.Advance(milliseconds, _nestPhase == NestPhase.Asleep);
		UpdateCareHover(now, careClock.State);
		if (now >= _careCheckpoint)
		{
			_careCheckpoint = now + 30000;
			SaveCareIfChanged();
		}
		if (_desktopToyActive != null || _nestPhase != NestPhase.Awake || _yarnInvite.Active || BowlEatingActive || ActivityAway || _playingBody || _state != "idle" || _play != Game.None || _dragging || _thinkingToken != 0)
		{
			System.Windows.Controls.Image careIcon = _careIcon;
			Visibility visibility = (_careRef.Visibility = Visibility.Collapsed);
			Visibility visibility3 = visibility;
			careIcon.Visibility = visibility3;
			_careDraw = -1;
		}
	}

	private static int CareAtlasFrame(int pose, bool accent)
	{
		if (pose != 0)
		{
			return pose * 2 + (accent ? 1 : 0);
		}
		if (!accent)
		{
			return 2;
		}
		return 1;
	}

	private bool ShowCarePose(long now)
	{
		int num = CareLook(CareClock.State);
		if (num < 0)
		{
			if (_careDraw != -1)
			{
				_careDraw = -1;
				System.Windows.Controls.Image careIcon = _careIcon;
				Visibility visibility = (_careRef.Visibility = Visibility.Collapsed);
				Visibility visibility3 = visibility;
				careIcon.Visibility = visibility3;
				_gazeFrame = null;
				ShowFrame(now);
			}
			return false;
		}
		if (_careArt == null)
		{
			_careArt = ReadBodyStrip("Doulong-Care-Poses.png", faceRight: false, null, 187);
		}
		if (_careIcons == null)
		{
			_careIcons = ReadKitchenIcons();
		}
		int num2 = num * 2 + ((now % 2100 >= 1400) ? 1 : 0);
		if (_careDraw != num2)
		{
			_careDraw = num2;
			Frame? frame = _careArt[CareAtlasFrame(num, num2 % 2 == 1)];
			Frame renderedFrame;
			if (frame.HasValue)
			{
				renderedFrame = frame.GetValueOrDefault();
			}
			else
			{
				Frame[] array = _strips["idle"];
				renderedFrame = array[num switch
				{
					0 => (num2 % 2 == 0) ? 1 : 3, 
					1 => (num2 % 2 == 0) ? 4 : 2, 
					_ => (num2 % 2 == 0) ? 3 : 2, 
				}];
			}
			SetRenderedFrame(renderedFrame);
		}
		System.Windows.Controls.Image careIcon2 = _careIcon;
		BitmapSource?[]? careIcons = _careIcons;
		System.Windows.Controls.Image image = careIcon2;
		BitmapSource[] array2 = careIcons;
		image.Source = array2[num switch
		{
			0 => 5, 
			1 => 4, 
			_ => 3, 
		}];
		TextBlock careRef = _careRef;
		careRef.Text = num switch
		{
			0 => "\ud83c\udf5e", 
			1 => "♡", 
			_ => "☾", 
		};
		_careIcon.Visibility = ((_careIcon.Source == null) ? Visibility.Collapsed : Visibility.Visible);
		_careRef.Visibility = ((_careIcon.Source != null) ? Visibility.Collapsed : Visibility.Visible);
		return true;
	}

	private void BuildCareHover()
	{
		_careHover.PlacementTarget = _pet;
		_careHover.CustomPopupPlacementCallback = (System.Windows.Size popup, System.Windows.Size target, System.Windows.Point offset) => new CustomPopupPlacement[2]
		{
			new CustomPopupPlacement(new System.Windows.Point((target.Width - popup.Width) / 2.0, 0.0 - popup.Height - 5.0), PopupPrimaryAxis.Horizontal),
			new CustomPopupPlacement(new System.Windows.Point((target.Width - popup.Width) / 2.0, target.Height + 5.0), PopupPrimaryAxis.Horizontal)
		};
		StackPanel stackPanel = new StackPanel
		{
			Width = 145.0
		};
		string[] array = new string[3] { "饱食度", "心情", "精力" };
		System.Windows.Media.Brush[] array2 = new System.Windows.Media.Brush[3]
		{
			Tone(231, 151, 91),
			Tone(219, 113, 160),
			Tone(126, 139, 212)
		};
		for (int num = 0; num < 3; num++)
		{
			StackPanel stackPanel2 = new StackPanel
			{
				Margin = new Thickness(1.0, 2.0, 1.0, 4.0)
			};
			DockPanel dockPanel = new DockPanel
			{
				LastChildFill = false
			};
			TextBlock element = PetText(array[num], 12.0, Tone(75, 48, 100));
			TextBlock textBlock = PetText("", 11.0, Tone(94, 66, 113));
			DockPanel.SetDock(element, Dock.Left);
			DockPanel.SetDock(textBlock, Dock.Right);
			dockPanel.Children.Add(element);
			dockPanel.Children.Add(textBlock);
			stackPanel2.Children.Add(dockPanel);
			Grid grid = new Grid
			{
				Background = Tone(240, 228, 248),
				Height = 5.0,
				Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
			};
			Border border = new Border
			{
				Height = 5.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
				CornerRadius = new CornerRadius(3.0),
				Background = array2[num]
			};
			grid.Children.Add(border);
			stackPanel2.Children.Add(grid);
			stackPanel.Children.Add(stackPanel2);
			_careValues[num] = textBlock;
			_careFills[num] = border;
		}
		_careHover.Child = new Border
		{
			Background = Tone(byte.MaxValue, 249, byte.MaxValue),
			BorderBrush = Tone(185, 147, 212),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(14.0),
			Padding = new Thickness(9.0, 6.0, 9.0, 5.0),
			Child = stackPanel,
			IsHitTestVisible = false
		};
		_careHover.Opened += delegate
		{
			if (PresentationSource.FromVisual(_careHover.Child) is HwndSource hwndSource)
			{
				int num2 = PlayGetWindowLong(hwndSource.Handle, -20);
				PlaySetWindowLong(hwndSource.Handle, -20, num2 | 0x8000020);
			}
		};
		base.Closed += delegate
		{
			_careHover.IsOpen = false;
		};
	}

	private bool HoverOnDoulong()
	{
		if (_pet.IsMouseOver)
		{
			Frame? renderedFrame = _renderedFrame;
			if (renderedFrame.HasValue)
			{
				BitmapSource bitmap = renderedFrame.GetValueOrDefault().Bitmap;
				System.Windows.Point position = Mouse.GetPosition(_pet);
				double num = Math.Min(_pet.ActualWidth / bitmap.Width, _pet.ActualHeight / bitmap.Height);
				if (num <= 0.0)
				{
					return false;
				}
				double num2 = (position.X - (_pet.ActualWidth - bitmap.Width * num) / 2.0) / (bitmap.Width * num);
				double num3 = (position.Y - (_pet.ActualHeight - bitmap.Height * num) / 2.0) / (bitmap.Height * num);
				bool flag = ((num2 < 0.0 || num2 >= 1.0) ? true : false);
				if (!flag)
				{
					flag = ((num3 < 0.0 || num3 >= 1.0) ? true : false);
				}
				if (flag)
				{
					return false;
				}
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmap, new Int32Rect((int)(num2 * (double)bitmap.PixelWidth), (int)(num3 * (double)bitmap.PixelHeight), 1, 1));
				((croppedBitmap.Format == PixelFormats.Bgra32) ? ((BitmapSource)croppedBitmap) : ((BitmapSource)new FormatConvertedBitmap(croppedBitmap, PixelFormats.Bgra32, null, 0.0))).CopyPixels(_careProbePixel, 4, 0);
				return _careProbePixel[3] >= 38;
			}
		}
		return false;
	}

	private void UpdateCareHover(long now, DoulongCareSave state)
	{
		if (now < _careNextHoverCheck)
		{
			return;
		}
		_careNextHoverCheck = now + 85;
		if (_menu.IsOpen)
		{
			FillToolbarCare(state);
			_careHoverSince = -1L;
			_careHover.IsOpen = false;
			return;
		}
		if (!BowlEatingActive && !ActivityAway && !_dragging && !_menu.IsOpen)
		{
			Window chatPanel = _chatPanel;
			if ((chatPanel == null || !chatPanel.IsVisible) && HoverOnDoulong())
			{
				if (_careHoverSince < 0)
				{
					_careHoverSince = now;
				}
				if (now - _careHoverSince >= 350)
				{
					FillCareMeter(0, state.Fullness);
					FillCareMeter(1, state.Mood);
					FillCareMeter(2, state.Energy);
					_careHover.IsOpen = true;
				}
				return;
			}
		}
		_careHoverSince = -1L;
		_careHover.IsOpen = false;
	}

	private FrameworkElement BuildToolbarCareStrip()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			IsHitTestVisible = false
		};
		AutomationProperties.SetName(stackPanel, "豆龙状态栏");
		string[] array = new string[3] { "饱食度", "心情", "精力" };
		System.Windows.Media.Brush[] array2 = new System.Windows.Media.Brush[3]
		{
			Tone(231, 151, 91),
			Tone(219, 113, 160),
			Tone(126, 139, 212)
		};
		for (int i = 0; i < 3; i++)
		{
			StackPanel stackPanel2 = new StackPanel
			{
				Width = 106.0,
				Margin = new Thickness(9.0, 1.0, 9.0, 1.0)
			};
			DockPanel dockPanel = new DockPanel
			{
				LastChildFill = false
			};
			TextBlock element = PetText(array[i], 11.0, Tone(75, 48, 100));
			TextBlock textBlock = PetText("", 11.0, Tone(94, 66, 113));
			DockPanel.SetDock(element, Dock.Left);
			DockPanel.SetDock(textBlock, Dock.Right);
			dockPanel.Children.Add(element);
			dockPanel.Children.Add(textBlock);
			stackPanel2.Children.Add(dockPanel);
			Border border = new Border
			{
				Height = 4.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
				Background = array2[i],
				CornerRadius = new CornerRadius(2.0)
			};
			stackPanel2.Children.Add(new Border
			{
				Height = 4.0,
				Margin = new Thickness(0.0, 3.0, 0.0, 0.0),
				Background = Tone(236, 224, 245),
				CornerRadius = new CornerRadius(2.0),
				Child = border
			});
			stackPanel.Children.Add(stackPanel2);
			_toolbarCareNumbers[i] = textBlock;
			_toolbarCareBars[i] = border;
		}
		_menu.Opened += delegate
		{
			_careHover.IsOpen = false;
			_careHoverSince = -1L;
			FillToolbarCare(CareClock.State);
		};
		_menu.Closed += delegate
		{
			_careHoverSince = -1L;
		};
		return new Border
		{
			Padding = new Thickness(4.0, 4.0, 4.0, 4.0),
			Background = Tone(byte.MaxValue, 247, 253),
			CornerRadius = new CornerRadius(10.0),
			Child = stackPanel,
			IsHitTestVisible = false
		};
	}

	private void FillToolbarCare(DoulongCareSave state)
	{
		int[] array = new int[3] { state.Fullness, state.Mood, state.Energy };
		for (int i = 0; i < 3; i++)
		{
			string text = $"{array[i]}/100";
			if (_toolbarCareNumbers[i].Text != text)
			{
				_toolbarCareNumbers[i].Text = text;
				_toolbarCareBars[i].Width = (double)(106 * array[i]) / 100.0;
			}
		}
	}

	internal static int CheckToolbarCare()
	{
		new System.Windows.Application().ShutdownMode = ShutdownMode.OnExplicitShutdown;
		PetWindow petWindow = new PetWindow
		{
			Opacity = 0.0
		};
		try
		{
			petWindow.Show();
			petWindow.UpdateLayout();
			petWindow._menu.PlacementTarget = petWindow._pet;
			petWindow.CareClock.State = new DoulongCareSave(41, 57, 83);
			petWindow._menu.IsOpen = true;
			petWindow.Dispatcher.Invoke(delegate
			{
			}, DispatcherPriority.Loaded);
			petWindow._menu.ApplyTemplate();
			petWindow.UpdateCareHover(Environment.TickCount64 + 100, new DoulongCareSave(41, 57, 83));
			petWindow._menu.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
			petWindow._menu.Arrange(new System.Windows.Rect(petWindow._menu.DesiredSize));
			petWindow._menu.UpdateLayout();
			File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "toolbar-care-test.log"), $"open={petWindow._menu.IsOpen}; dc={petWindow._menu.DataContext?.GetType().Name}; row={((petWindow._menu.DataContext as Border)?.Child as StackPanel)?.ActualHeight}; values={string.Join(",", Array.ConvertAll(petWindow._toolbarCareNumbers, (TextBlock x) => x?.Text))}; separate={petWindow._careHover.IsOpen}");
			if (!(petWindow._menu.DataContext is Border { Child: StackPanel child }) || child.Children.Count != 3 || child.ActualHeight < 1.0 || petWindow._toolbarCareNumbers[0].Text != "41/100" || petWindow._toolbarCareNumbers[1].Text != "57/100" || petWindow._toolbarCareNumbers[2].Text != "83/100" || petWindow._careHover.IsOpen)
			{
				return 181;
			}
			petWindow.UpdateCareHover(Environment.TickCount64 + 1000, new DoulongCareSave(39, 60, 78));
			if (petWindow._toolbarCareNumbers[1].Text != "60/100" || petWindow._toolbarCareBars[1].Width < 63.0 || petWindow._careHover.IsOpen)
			{
				return 182;
			}
			petWindow._menu.IsOpen = false;
			return (petWindow._careHoverSince != -1) ? 183 : 0;
		}
		catch (Exception ex)
		{
			File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "toolbar-care-test.log"), ex.ToString());
			return 184;
		}
		finally
		{
			petWindow._menu.IsOpen = false;
			petWindow.Close();
		}
	}

	private void FillCareMeter(int i, int value)
	{
		string text = $"{value}/100";
		if (_careValues[i].Text != text)
		{
			_careValues[i].Text = text;
			_careFills[i].Width = (double)(143 * value) / 100.0;
		}
	}

	internal static BitmapSource?[] ReadKitchenIcons()
	{
		BitmapSource[] array = new BitmapSource[6];
		BitmapSource bitmapSource = FarmReadArt("Doulong-Kitchen-Icons.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 300 || bitmapSource.PixelHeight < 200 || bitmapSource.PixelWidth % 3 != 0 || bitmapSource.PixelHeight % 2 != 0)
		{
			return array;
		}
		int num = bitmapSource.PixelWidth / 3;
		int num2 = bitmapSource.PixelHeight / 2;
		for (int i = 0; i < 6; i++)
		{
			CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapSource, new Int32Rect(i % 3 * num, i / 3 * num2, num, num2));
			croppedBitmap.Freeze();
			array[i] = croppedBitmap;
		}
		return array;
	}

	internal static int CheckCare()
	{
		if (CareAtlasFrame(0, accent: false) != 2 || CareAtlasFrame(0, accent: true) != 1 || CareAtlasFrame(1, accent: false) != 2 || CareAtlasFrame(1, accent: true) != 3 || CareAtlasFrame(2, accent: false) != 4 || CareAtlasFrame(2, accent: true) != 5)
		{
			return 243;
		}
		Frame?[] array = ReadBodyStrip("Doulong-Care-Poses.png", faceRight: false, null, 187);
		Frame? frame = array[CareAtlasFrame(0, accent: false)];
		if (frame.HasValue)
		{
			Frame valueOrDefault = frame.GetValueOrDefault();
			frame = array[CareAtlasFrame(0, accent: true)];
			if (frame.HasValue)
			{
				Frame valueOrDefault2 = frame.GetValueOrDefault();
				if (valueOrDefault.AlphaBottom == valueOrDefault2.AlphaBottom && valueOrDefault.Bitmap != valueOrDefault2.Bitmap)
				{
					if (Array.Exists(ReadBodyStrip("Doulong-Care-Poses.png", faceRight: false, null, 187), (Frame? f) => !f.HasValue) || Array.Exists(ReadKitchenIcons(), (BitmapSource f) => f == null))
					{
						return 119;
					}
					DoulongCareClock doulongCareClock = new DoulongCareClock(new DoulongCareSave(31, 31, 25));
					if (!doulongCareClock.State.CanVisit)
					{
						return 120;
					}
					Run(doulongCareClock, 95, sleeping: false);
					if (doulongCareClock.State.Fullness != 30 || doulongCareClock.State.Mood != 31 || !doulongCareClock.State.CanVisit)
					{
						return 121;
					}
					Run(doulongCareClock, 30, sleeping: false);
					if (doulongCareClock.State.Energy != 24 || doulongCareClock.State.CanVisit)
					{
						return 122;
					}
					Run(doulongCareClock, 6, sleeping: true);
					if (doulongCareClock.State.Energy != 26 || !doulongCareClock.State.CanVisit)
					{
						return 123;
					}
					Run(doulongCareClock, 60, sleeping: false);
					if (doulongCareClock.State.CanVisit || doulongCareClock.State.Fullness != 29 || CareLook(doulongCareClock.State) != 0)
					{
						return 124;
					}
					doulongCareClock.State = doulongCareClock.State.Change(24, -5);
					if (doulongCareClock.State.CanVisit || CareLook(doulongCareClock.State) != 1)
					{
						return 125;
					}
					doulongCareClock.State = doulongCareClock.State.Change(0, 16, -12);
					if (doulongCareClock.State.CanVisit || CareLook(doulongCareClock.State) != 2)
					{
						return 126;
					}
					Run(doulongCareClock, 420, sleeping: true);
					if (doulongCareClock.State.Energy != 100 || !doulongCareClock.State.CanVisit)
					{
						return 127;
					}
					string text = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Doulong-care-test-" + Guid.NewGuid().ToString("N"));
					try
					{
						Directory.CreateDirectory(text);
						string text2 = System.IO.Path.Combine(text, "farm.json");
						File.WriteAllText(text2, JsonSerializer.Serialize(new FarmSave(15, new FarmPlot[5], null, null, null, null, null, null, new Dictionary<string, int> { ["carrot"] = 1 })));
						DoulongFarmCore doulongFarmCore = new DoulongFarmCore(text2);
						if (!doulongFarmCore.SaveCare(new DoulongCareSave(50, 70, 41), 6) || doulongFarmCore.State.Coins != 9 || doulongFarmCore.SaveCare(new DoulongCareSave(60, 75, 41), 12))
						{
							return 128;
						}
						if (!doulongFarmCore.SaveCare(new DoulongCareSave(74, 76, 41), 0) || !doulongFarmCore.Work(0, "carrot", DateTimeOffset.Now, out string _) || new DoulongFarmCore(text2).State.Care != new DoulongCareSave(74, 76, 41))
						{
							return 129;
						}
					}
					finally
					{
						string path = System.IO.Path.Combine(text, "farm.json");
						if (File.Exists(path))
						{
							File.Delete(path);
						}
						if (Directory.Exists(text))
						{
							Directory.Delete(text);
						}
					}
					return 0;
				}
			}
		}
		return 244;
		static void Run(DoulongCareClock clock, int seconds, bool sleeping)
		{
			for (int i = 0; i < seconds; i++)
			{
				clock.Advance(1000L, sleeping);
			}
		}
	}

	private DoulongFarmCore FarmCore()
	{
		return _doulongFarm ?? (_doulongFarm = new DoulongFarmCore(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "farm.v1.json")));
	}

	private object GetDoulongFarmPlan()
	{
		DoulongFarmCore doulongFarmCore = FarmCore();
		DateTimeOffset now = DateTimeOffset.Now;
		return new
		{
			ready = doulongFarmCore.Ready,
			coins = doulongFarmCore.State.Coins,
			maxSteps = 5,
			crops = DoulongFarmCore.Crops.Select((FarmCrop c) => new
			{
				key = c.Key,
				name = c.Name,
				seedCost = 0,
				seedShopPrice = c.Seed,
				seedsOwned = doulongFarmCore.SupplyCount(c.Key),
				harvestValue = c.Yield,
				growSeconds = c.Seconds
			}).ToArray(),
			plots = doulongFarmCore.State.Plots.Select((FarmPlot p, int i) => new
			{
				plot = i,
				crop = p?.Key,
				stage = (((object)p == null) ? "empty" : ((now >= p.ReadyAt) ? "ready" : "growing")),
				watered = (p?.Watered ?? false),
				remainingSeconds = (((object)p != null) ? Math.Max(0, (int)Math.Ceiling((p.ReadyAt - now).TotalSeconds)) : 0)
			}).ToArray(),
			actions = (from a in doulongFarmCore.Allowed(now)
				select new
				{
					operation = a.Operation,
					plot = a.Plot,
					crop = a.Crop
				}).ToArray()
		};
	}

	private bool ApplyDoulongFarmPlan(string operation, int plot, string? crop, out string label)
	{
		if (!FarmCore().Apply(operation, plot, crop, DateTimeOffset.Now, out label))
		{
			return false;
		}
		_farmLastAction = "豆龙" + label + "。";
		_farmRefresh?.Invoke();
		return true;
	}

	private bool TryDoulongFarmWork(out string actionLabel)
	{
		if (!FarmCore().Auto(DateTimeOffset.Now, out actionLabel))
		{
			return false;
		}
		_farmLastAction = "豆龙" + actionLabel + "。";
		_farmRefresh?.Invoke();
		return true;
	}

	private static BitmapSource? FarmReadArt(string file)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(System.IO.Path.Combine(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "ui"), file));
			if (!fileInfo.Exists || fileInfo.Length > 24000000 || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return null;
			}
			using FileStream bitmapStream = fileInfo.OpenRead();
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			if (bitmapFrame.PixelWidth > 4096 || bitmapFrame.PixelHeight > 4096)
			{
				return null;
			}
			bitmapFrame.Freeze();
			return bitmapFrame;
		}
		catch (Exception ex) when (((ex is IOException || ex is NotSupportedException || ex is InvalidOperationException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private static BitmapSource?[] FarmAtlas()
	{
		BitmapSource[] array = new BitmapSource[12];
		BitmapSource bitmapSource = FarmReadArt("Doulong-Farm-Game-Atlas.png");
		if (bitmapSource == null)
		{
			return array;
		}
		if (bitmapSource.PixelWidth < 120 || bitmapSource.PixelHeight < 90)
		{
			return array;
		}
		for (int i = 0; i < 12; i++)
		{
			int num = i % 4;
			int num2 = i / 4;
			int num3 = num * bitmapSource.PixelWidth / 4;
			int num4 = num2 * bitmapSource.PixelHeight / 3;
			int num5 = (num + 1) * bitmapSource.PixelWidth / 4 - num3;
			int num6 = (num2 + 1) * bitmapSource.PixelHeight / 3 - num4;
			CroppedBitmap source = new CroppedBitmap(bitmapSource, new Int32Rect(num3, num4, num5, num6));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
			byte[] array2 = new byte[num5 * num6 * 4];
			int num7 = num5;
			int num8 = num6;
			int num9 = -1;
			int num10 = -1;
			formatConvertedBitmap.CopyPixels(array2, num5 * 4, 0);
			for (int j = 0; j < num6; j++)
			{
				for (int k = 0; k < num5; k++)
				{
					if (array2[(j * num5 + k) * 4 + 3] > 48)
					{
						num7 = Math.Min(num7, k);
						num9 = Math.Max(num9, k);
						num8 = Math.Min(num8, j);
						num10 = Math.Max(num10, j);
					}
				}
			}
			if (num9 >= num7 && num10 >= num8)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(source, new Int32Rect(num7, num8, num9 - num7 + 1, num10 - num8 + 1));
				croppedBitmap.Freeze();
				array[i] = croppedBitmap;
			}
		}
		return array;
	}

	private void OpenDoulongFarm()
	{
		if (_doulongFarmWindow != null)
		{
			_doulongFarmWindow.Activate();
			return;
		}
		DoulongFarmCore farm = FarmCore();
		BitmapSource?[] sprites = FarmAtlas();
		SolidColorBrush ink = Tone(83, 50, 101);
		SolidColorBrush outline = Tone(146, 104, 172);
		SolidColorBrush cream = Tone(byte.MaxValue, 246, 226);
		SolidColorBrush glass = Tone(245, 224, 253);
		SolidColorBrush foreground = Tone(97, 66, 118);
		Canvas panel = new Canvas
		{
			Width = 800.0,
			Height = 515.0,
			Background = Tone(207, 237, 179),
			ClipToBounds = true
		};
		BitmapSource bitmapSource = FarmReadArt("Doulong-Farm-Scene.png");
		if (bitmapSource != null)
		{
			panel.Children.Add(new System.Windows.Controls.Image
			{
				Width = 800.0,
				Height = 515.0,
				Source = bitmapSource,
				Stretch = Stretch.UniformToFill,
				IsHitTestVisible = false
			});
		}
		else
		{
			for (int i = 0; i < 5; i++)
			{
				Ellipse element = new Ellipse
				{
					Width = 405.0,
					Height = 105.0,
					Fill = Tone((byte)(186 + i * 6), (byte)(218 + i * 4), 146),
					IsHitTestVisible = false
				};
				Canvas.SetLeft(element, -140 + i * 200);
				Canvas.SetTop(element, 68 + i * 55);
				panel.Children.Add(element);
			}
			System.Windows.Shapes.Path element2 = new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M0 438 C260 405 335 320 400 236 C465 145 640 205 800 165"),
				Stroke = Tone(236, 209, 157),
				StrokeThickness = 30.0,
				IsHitTestVisible = false
			};
			panel.Children.Add(element2);
		}
		Border border = new Border
		{
			Width = 800.0,
			Height = 58.0,
			Background = System.Windows.Media.Brushes.Transparent
		};
		Put(border, 0.0, 0.0);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		stackPanel.Children.Add(Icon(10, 31.0, 27.0, "\ud83e\ude99", 22.0));
		TextBlock coins = new TextBlock
		{
			FontSize = 20.0,
			FontWeight = FontWeights.Bold,
			Foreground = ink,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(6.0, 0.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(coins);
		AutomationProperties.SetName(coins, "农场金币余额");
		Put(Tag(stackPanel, cream), 607.0, 14.0);
		Window win = new Window
		{
			Title = "豆龙的小农场",
			Width = 810.0,
			Height = 532.0,
			MinWidth = 530.0,
			MinHeight = 359.0,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.CanResize,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI Emoji"),
			FontSize = 14.0,
			Background = cream,
			Foreground = ink,
			UseLayoutRounding = true
		};
		_doulongFarmWindow = win;
		StackPanel stackPanel2 = SceneNavigation(PlayScene.Farm, win);
		System.Windows.Controls.Panel.SetZIndex(stackPanel2, 30);
		Put(stackPanel2, 20.0, 15.0);
		UseDragHeader(win, border, "farm");
		UseDragHeader(win, stackPanel, "farm");
		ControlTemplate template = CandyButton();
		System.Windows.Controls.Button button = new System.Windows.Controls.Button
		{
			Template = template,
			Content = "×",
			Width = 42.0,
			Height = 39.0,
			Padding = new Thickness(0.0),
			FontSize = 25.0,
			Foreground = ink,
			Background = cream,
			BorderBrush = outline
		};
		button.Click += delegate
		{
			win.Close();
		};
		Put(button, 741.0, 15.0);
		win.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				win.Close();
			}
		};
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		string seed = DoulongFarmCore.Crops[0].Key;
		System.Windows.Controls.Button[] picks = new System.Windows.Controls.Button[DoulongFarmCore.Crops.Length];
		for (int num = 0; num < picks.Length; num++)
		{
			FarmCrop crop = DoulongFarmCore.Crops[num];
			StackPanel stackPanel4 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			stackPanel4.Children.Add((ExtraCropRow(crop.Key) >= 0) ? ExtraCropVisual(crop.Key, 0, 29.0, 31.0, 21.0) : Icon(CropFrame(crop.Key, mature: true), 29.0, 31.0, crop.Glyph, 21.0));
			stackPanel4.Children.Add(new TextBlock
			{
				Text = $"{crop.Name} ×{farm.SupplyCount(crop.Key)}",
				Foreground = ink,
				FontSize = 12.0,
				TextTrimming = TextTrimming.CharacterEllipsis,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(2.0, 0.0, 0.0, 0.0)
			});
			System.Windows.Controls.Button button2 = new System.Windows.Controls.Button
			{
				Template = template,
				Content = stackPanel4,
				Width = 106.0,
				BorderBrush = outline,
				Margin = new Thickness(2.0, 0.0, 0.0, 0.0),
				Padding = new Thickness(3.0, 1.0, 3.0, 1.0),
				ToolTip = $"播种消耗 1 颗 · 收获售价 {crop.Yield} 金币"
			};
			AutomationProperties.SetName(button2, "选" + crop.Name + "种子");
			button2.Click += delegate
			{
				seed = crop.Key;
				PaintBelt();
			};
			picks[num] = button2;
			stackPanel3.Children.Add(button2);
		}
		PaintBelt();
		Put(Tag(stackPanel3, cream), 142.0, 453.0);
		System.Windows.Controls.Button button3 = new System.Windows.Controls.Button
		{
			Template = template,
			Background = cream,
			Foreground = ink,
			BorderBrush = outline,
			Padding = new Thickness(8.0, 5.0, 8.0, 5.0)
		};
		StackPanel stackPanel5 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		stackPanel5.Children.Add(Icon(9, 29.0, 28.0, "\ud83e\uddfa", 19.0));
		stackPanel5.Children.Add(PetText("仓库", 14.0, ink));
		button3.Content = stackPanel5;
		AutomationProperties.SetName(button3, "农场仓库");
		button3.Click += delegate
		{
			OpenCropWarehouse();
		};
		Put(button3, 26.0, 453.0);
		TextBlock noticeText = new TextBlock
		{
			FontSize = 13.0,
			Foreground = foreground
		};
		Border notice = Tag(noticeText, cream, 10.0);
		notice.Visibility = Visibility.Collapsed;
		Put(notice, 20.0, 76.0);
		(double x, double y)[] spots = new(double, double)[5]
		{
			(112.0, 172.0),
			(324.0, 142.0),
			(536.0, 171.0),
			(220.0, 310.0),
			(439.0, 308.0)
		};
		System.Windows.Controls.Button[] plots = new System.Windows.Controls.Button[5];
		string?[] stamps = new string[plots.Length];
		TextBlock[] badges = new TextBlock[plots.Length];
		Grid[] plantIcons = new Grid[plots.Length];
		Border[] glows = new Border[plots.Length];
		long[] taps = new long[plots.Length];
		FarmPlot?[] lastPlants = new FarmPlot[plots.Length];
		for (int num2 = 0; num2 < plots.Length; num2++)
		{
			int index = num2;
			(double x, double y) tuple = spots[index];
			double item = tuple.x;
			double item2 = tuple.y;
			Grid grid = new Grid
			{
				Background = System.Windows.Media.Brushes.Transparent
			};
			Border border2 = new Border
			{
				Width = 128.0,
				Height = 65.0,
				CornerRadius = new CornerRadius(45.0),
				Background = Tone(byte.MaxValue, 223, 115),
				VerticalAlignment = VerticalAlignment.Bottom,
				Margin = new Thickness(0.0, 0.0, 0.0, 6.0),
				Opacity = 0.0,
				IsHitTestVisible = false
			};
			glows[num2] = border2;
			grid.Children.Add(border2);
			BitmapSource bitmapSource2 = sprites[0];
			FrameworkElement frameworkElement = ((bitmapSource2 != null) ? ((FrameworkElement)new System.Windows.Controls.Image
			{
				Source = bitmapSource2,
				Width = 142.0,
				Height = 81.0,
				Stretch = Stretch.Fill,
				IsHitTestVisible = false
			}) : ((FrameworkElement)new Ellipse
			{
				Width = 142.0,
				Height = 65.0,
				Fill = Tone(153, 104, 77),
				Stroke = Tone(102, 68, 56),
				StrokeThickness = 2.0,
				IsHitTestVisible = false
			}));
			frameworkElement.VerticalAlignment = VerticalAlignment.Bottom;
			frameworkElement.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			frameworkElement.Margin = new Thickness(0.0, 0.0, 0.0, 4.0);
			grid.Children.Add(frameworkElement);
			plantIcons[num2] = new Grid
			{
				IsHitTestVisible = false
			};
			grid.Children.Add(plantIcons[num2]);
			badges[num2] = new TextBlock
			{
				Foreground = ink,
				FontSize = 12.0,
				FontWeight = FontWeights.Bold,
				TextAlignment = TextAlignment.Center
			};
			Border border3 = Tag(badges[num2], cream, 11.0);
			border3.Padding = new Thickness(8.0, 1.0, 8.0, 1.0);
			border3.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			border3.VerticalAlignment = VerticalAlignment.Bottom;
			border3.IsHitTestVisible = false;
			grid.Children.Add(border3);
			Border focus = new Border
			{
				CornerRadius = new CornerRadius(15.0),
				BorderBrush = cream,
				BorderThickness = new Thickness(2.2),
				IsHitTestVisible = false,
				Visibility = Visibility.Collapsed
			};
			grid.Children.Add(focus);
			System.Windows.Controls.Button plot = Tile(grid);
			plots[num2] = plot;
			plot.MouseEnter += delegate
			{
				FocusTile();
			};
			plot.MouseLeave += delegate
			{
				FocusTile();
			};
			plot.GotKeyboardFocus += delegate
			{
				FocusTile();
			};
			plot.LostKeyboardFocus += delegate
			{
				FocusTile();
			};
			plot.Click += delegate
			{
				long tickCount = Environment.TickCount64;
				FarmPlot farmPlot = farm.State.Plots[index];
				DateTimeOffset now = DateTimeOffset.Now;
				if (taps[index] == 0L || tickCount - taps[index] >= 350)
				{
					taps[index] = tickCount;
					if (!farm.Work(index, seed, now, out string status) && ((object)farmPlot == null || !farmPlot.Watered || !(now < farmPlot.ReadyAt)))
					{
						noticeText.Text = status;
						notice.Visibility = Visibility.Visible;
					}
					else
					{
						notice.Visibility = Visibility.Collapsed;
					}
					Refresh();
				}
			};
			Put(plot, item, item2);
			void FocusTile()
			{
				focus.Visibility = ((!plot.IsKeyboardFocused && !plot.IsMouseOver) ? Visibility.Collapsed : Visibility.Visible);
			}
		}
		System.Windows.Controls.Image worker = new System.Windows.Controls.Image
		{
			Width = 91.0,
			Height = 98.0,
			Stretch = Stretch.Uniform,
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false
		};
		System.Windows.Controls.Panel.SetZIndex(worker, 20);
		Put(worker, 0.0, 0.0);
		FrameworkElement gesture = null;
		long seenVisit = long.MinValue;
		DispatcherTimer workerClock = new DispatcherTimer(DispatcherPriority.Render)
		{
			Interval = TimeSpan.FromMilliseconds(64L)
		};
		workerClock.Tick += delegate
		{
			MoveWorker();
		};
		Viewbox child = new Viewbox
		{
			Stretch = Stretch.Uniform,
			Child = panel
		};
		win.Content = new Border
		{
			BorderThickness = new Thickness(3.0),
			BorderBrush = outline,
			Background = cream,
			Child = child
		};
		DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		_farmRefresh = Refresh;
		clock.Tick += delegate
		{
			Refresh();
		};
		win.Closed += delegate
		{
			workerClock.Stop();
			clock.Stop();
			_farmRefresh = null;
			_doulongFarmWindow = null;
		};
		Refresh();
		MoveWorker();
		win.Show();
		clock.Start();
		workerClock.Start();
		static ControlTemplate CandyButton()
		{
			ControlTemplate controlTemplate = new ControlTemplate(typeof(System.Windows.Controls.Button));
			FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
			frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10.0));
			frameworkElementFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
			frameworkElementFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BackgroundProperty));
			frameworkElementFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BorderBrushProperty));
			frameworkElementFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(System.Windows.Controls.Control.PaddingProperty));
			FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
			frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
			frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
			frameworkElementFactory.AppendChild(frameworkElementFactory2);
			controlTemplate.VisualTree = frameworkElementFactory;
			return controlTemplate;
		}
		static int CropFrame(string key, bool mature)
		{
			if (key == "carrot")
			{
				if (!mature)
				{
					return 2;
				}
				return 3;
			}
			if (key == "strawberry")
			{
				if (!mature)
				{
					return 4;
				}
				return 5;
			}
			if (!mature)
			{
				return 6;
			}
			return 7;
		}
		FrameworkElement Icon(int n, double width, double height, string glyph, double glyphSize = 30.0)
		{
			BitmapSource bitmapSource3 = sprites[n];
			if (bitmapSource3 != null)
			{
				return new System.Windows.Controls.Image
				{
					Width = width,
					Height = height,
					Source = bitmapSource3,
					Stretch = Stretch.Uniform,
					IsHitTestVisible = false
				};
			}
			return new TextBlock
			{
				Text = glyph,
				Width = width,
				Height = height,
				TextAlignment = TextAlignment.Center,
				FontSize = glyphSize,
				FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Microsoft YaHei UI"),
				Foreground = ink,
				IsHitTestVisible = false
			};
		}
		static (double x, double y) Lerp((double x, double y) from, (double x, double y) to, double progress)
		{
			return (x: from.x + (to.x - from.x) * Math.Clamp(progress, 0.0, 1.0), y: from.y + (to.y - from.y) * Math.Clamp(progress, 0.0, 1.0));
		}
		void MoveWorker()
		{
			if (!FarmAway || _farmScenePlot < 0 || _farmScenePlot >= spots.Length)
			{
				worker.Visibility = Visibility.Collapsed;
				if (gesture != null)
				{
					gesture.Visibility = Visibility.Collapsed;
				}
			}
			else
			{
				long tickCount = Environment.TickCount64;
				long num3 = Math.Max(0L, tickCount - _farmSceneAt);
				(double x, double y) tuple2 = spots[_farmScenePlot];
				double item3 = tuple2.x;
				double item4 = tuple2.y;
				(double, double) tuple3 = (42.0, 355.0);
				(double, double) tuple4 = (175.0, 376.0);
				(double, double) tuple5 = (item3 + 60.0, item4 + 52.0);
				bool flag = _farmBackAt > tickCount && _farmBackAt - tickCount <= 2600;
				(double, double) tuple6;
				string text;
				if (flag)
				{
					double num4 = 2600 - (_farmBackAt - tickCount);
					tuple6 = ((num4 < 1600.0) ? Lerp(tuple5, tuple4, num4 / 1600.0) : Lerp(tuple4, tuple3, (num4 - 1600.0) / 1000.0));
					text = ((num4 < 1600.0 && tuple5.Item1 < tuple4.Item1) ? "right" : "left");
				}
				else if (num3 < _farmSceneTravelMs && _farmSceneFromPlot >= 0 && _farmSceneFromPlot < spots.Length)
				{
					(double x, double y) tuple7 = spots[_farmSceneFromPlot];
					double item5 = tuple7.x;
					double item6 = tuple7.y;
					(double, double) tuple8 = (item5 + 60.0, item6 + 52.0);
					tuple6 = Lerp(tuple8, tuple5, (double)num3 / (double)_farmSceneTravelMs);
					text = ((tuple5.Item1 < tuple8.Item1) ? "left" : "right");
				}
				else if (num3 < _farmSceneTravelMs)
				{
					tuple6 = ((num3 < 800) ? Lerp(tuple3, tuple4, (double)num3 / 800.0) : Lerp(tuple4, tuple5, (double)(num3 - 800) / 1800.0));
					text = ((num3 >= 800 && tuple5.Item1 < tuple4.Item1) ? "left" : "right");
				}
				else
				{
					tuple6 = tuple5;
					text = "idle";
				}
				long num5 = ((_farmSceneAppliedAt >= 0) ? (tickCount - _farmSceneAppliedAt) : (-1));
				BitmapSource bitmapSource3 = ((!flag && text == "idle" && num5 >= 0) ? ResolvePondOutfitFrame(FarmChorePose(_farmSceneOperation, num5)) : null);
				int num6 = (int)(num3 / ((text == "idle") ? 210 : 115) % 100000);
				Frame[] value;
				if (bitmapSource3 != null)
				{
					if (worker.Source != bitmapSource3)
					{
						worker.Source = bitmapSource3;
					}
				}
				else if (_strips.TryGetValue(text, out value) && value.Length != 0)
				{
					BitmapSource bitmap = value[num6 % value.Length].Bitmap;
					BitmapSource bitmapSource4 = DressSceneTravel(bitmap);
					if (worker.Source != bitmapSource4)
					{
						worker.Source = bitmapSource4;
					}
				}
				Canvas.SetLeft(worker, tuple6.Item1 - worker.Width * 0.5);
				Canvas.SetTop(worker, tuple6.Item2 - worker.Height * 0.78);
				worker.Visibility = Visibility.Visible;
				if (seenVisit != _farmSceneAt)
				{
					seenVisit = _farmSceneAt;
					if (gesture != null)
					{
						panel.Children.Remove(gesture);
					}
					string farmSceneOperation = _farmSceneOperation;
					int n = ((farmSceneOperation == "water") ? 8 : ((!(farmSceneOperation == "harvest")) ? 11 : 9));
					string farmSceneOperation2 = _farmSceneOperation;
					farmSceneOperation = ((farmSceneOperation2 == "water") ? "\ud83d\udca7" : ((!(farmSceneOperation2 == "harvest")) ? "\ud83c\udf31" : "\ud83e\uddfa"));
					string glyph = farmSceneOperation;
					gesture = Icon(n, 45.0, 44.0, glyph, 26.0);
					gesture.Visibility = Visibility.Collapsed;
					System.Windows.Controls.Panel.SetZIndex(gesture, 21);
					Put(gesture, 0.0, 0.0);
				}
				if (gesture != null)
				{
					bool flag2 = FarmChoreFrames.Value == null && !flag && num5 >= 0 && num5 < 7000;
					gesture.Visibility = ((!flag2) ? Visibility.Collapsed : Visibility.Visible);
					if (flag2)
					{
						double num7 = Math.Sin((double)num5 / 290.0) * 5.0;
						Canvas.SetLeft(gesture, tuple6.Item1 + 24.0);
						Canvas.SetTop(gesture, tuple6.Item2 - 29.0 + num7);
					}
				}
			}
		}
		void PaintBelt()
		{
			for (int j = 0; j < picks.Length; j++)
			{
				FarmCrop farmCrop = DoulongFarmCore.Crops[j];
				picks[j].Background = ((farmCrop.Key == seed) ? glass : cream);
				if (picks[j].Content is StackPanel stackPanel6 && stackPanel6.Children[1] is TextBlock textBlock)
				{
					textBlock.Text = $"{farmCrop.Name} ×{farm.SupplyCount(farmCrop.Key)}";
				}
			}
		}
		void Pop(int num3, int sprite, string glyph, string label, FrameworkElement? art = null)
		{
			StackPanel stackPanel6 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				IsHitTestVisible = false
			};
			stackPanel6.Children.Add(art ?? Icon(sprite, 40.0, 38.0, glyph, 23.0));
			stackPanel6.Children.Add(new TextBlock
			{
				Text = label,
				Foreground = ink,
				FontSize = 19.0,
				FontWeight = FontWeights.Bold,
				VerticalAlignment = VerticalAlignment.Center
			});
			Border effect = Tag(stackPanel6, cream, 16.0);
			effect.IsHitTestVisible = false;
			System.Windows.Controls.Panel.SetZIndex(effect, 30);
			(double, double) tuple2 = spots[num3];
			Put(effect, tuple2.Item1 + 48.0, tuple2.Item2 + 16.0);
			TranslateTransform translateTransform = new TranslateTransform();
			effect.RenderTransform = translateTransform;
			DoubleAnimation animation = new DoubleAnimation(0.0, -59.0, TimeSpan.FromMilliseconds(950L));
			DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(750L))
			{
				BeginTime = TimeSpan.FromMilliseconds(240L)
			};
			doubleAnimation.Completed += delegate
			{
				panel.Children.Remove(effect);
			};
			effect.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
			translateTransform.BeginAnimation(TranslateTransform.YProperty, animation);
		}
		void Put(UIElement element3, double x, double y)
		{
			Canvas.SetLeft(element3, x);
			Canvas.SetTop(element3, y);
			panel.Children.Add(element3);
		}
		void Refresh()
		{
			FarmSave state = farm.State;
			coins.Text = state.Coins.ToString(CultureInfo.InvariantCulture);
			PaintBelt();
			DateTimeOffset now = DateTimeOffset.Now;
			if (!farm.Ready)
			{
				noticeText.Text = "农场存档打不开，未覆盖旧数据。";
				notice.Visibility = Visibility.Visible;
			}
			for (int j = 0; j < plots.Length; j++)
			{
				FarmPlot farmPlot = state.Plots[j];
				FarmPlot farmPlot2 = lastPlants[j];
				if ((object)farmPlot2 != null && (object)farmPlot == null)
				{
					Pop(j, 0, "", "＋1 入库", CropProduceVisual(farmPlot2.Key, 40.0, 38.0));
				}
				else if ((object)farmPlot2 != null && !farmPlot2.Watered && (object)farmPlot != null && farmPlot.Watered && farmPlot2.Sown == farmPlot.Sown)
				{
					Pop(j, 8, "\ud83d\udca7", "✦");
				}
				else if (stamps[j] != null && (object)farmPlot2 == null && (object)farmPlot != null)
				{
					Pop(j, 11, "\ud83c\udf31", "✦");
				}
				lastPlants[j] = farmPlot;
				FarmCrop farmCrop = DoulongFarmCore.Crop(farmPlot?.Key);
				bool flag = (object)farmPlot != null && now >= farmPlot.ReadyAt;
				int num3 = (((object)farmPlot != null) ? Math.Max(0, (int)Math.Ceiling((farmPlot.ReadyAt - now).TotalSeconds)) : 0);
				bool flag2 = (object)farmPlot != null && !flag && (now - farmPlot.Sown).TotalSeconds < 8.0;
				bool flag3 = ExtraCropRow(farmPlot?.Key) >= 0;
				bool flag4 = flag3 && (object)farmCrop != null && (double)num3 <= (double)farmCrop.Seconds * 0.37;
				string text = (((object)farmPlot == null) ? "empty" : (farmPlot.Key + (flag ? "/ripe" : (flag2 ? "/sown" : (flag4 ? "/late" : "/sprout")))));
				if (stamps[j] != text)
				{
					stamps[j] = text;
					plantIcons[j].Children.Clear();
					if ((object)farmPlot != null && (object)farmCrop != null)
					{
						FrameworkElement frameworkElement2 = ((flag3 && !flag2) ? ExtraCropVisual(farmPlot.Key, (!(flag || flag4)) ? 1 : 2, flag ? 91 : 60, flag ? 77 : 53, flag ? 45 : 32) : Icon(flag2 ? 1 : CropFrame(farmPlot.Key, flag), flag ? 91 : 60, flag ? 77 : 53, flag2 ? "\ud83c\udf30" : (flag ? farmCrop.Glyph : "\ud83c\udf31"), flag ? 51 : 32));
						frameworkElement2.VerticalAlignment = VerticalAlignment.Bottom;
						frameworkElement2.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
						frameworkElement2.Margin = new Thickness(0.0, 0.0, 0.0, 20.0);
						plantIcons[j].Children.Add(frameworkElement2);
					}
				}
				badges[j].Text = (((object)farmPlot == null) ? "＋" : (flag ? "✦" : ($"{num3 / 60}:{num3 % 60:00}" + (farmPlot.Watered ? "  •" : ""))));
				glows[j].Opacity = (flag ? 0.63 : 0.0);
				string text2 = (((object)farmPlot == null) ? "空地，点击播种" : (farmCrop?.Name + "，" + (flag ? "成熟，可收获" : (farmPlot.Watered ? "正在生长，已浇水" : "正在生长，可浇水"))));
				AutomationProperties.SetName(plots[j], text2);
				plots[j].ToolTip = text2;
			}
		}
		Border Tag(UIElement child2, System.Windows.Media.Brush background, double size = 14.0)
		{
			return new Border
			{
				Child = child2,
				Background = background,
				BorderThickness = new Thickness(1.4),
				BorderBrush = outline,
				CornerRadius = new CornerRadius(size),
				Padding = new Thickness(10.0, 5.0, 10.0, 5.0)
			};
		}
		System.Windows.Controls.Button Tile(Grid parts)
		{
			ControlTemplate controlTemplate = new ControlTemplate(typeof(System.Windows.Controls.Button));
			FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(ContentPresenter));
			frameworkElementFactory.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Stretch);
			frameworkElementFactory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
			controlTemplate.VisualTree = frameworkElementFactory;
			return new System.Windows.Controls.Button
			{
				Template = controlTemplate,
				Content = parts,
				Width = 149.0,
				Height = 108.0,
				Cursor = System.Windows.Input.Cursors.Hand,
				IsEnabled = farm.Ready,
				Background = System.Windows.Media.Brushes.Transparent,
				Focusable = true
			};
		}
	}

	private static BitmapSource? KitchenImage(string name)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "ui", name));
			bool flag = !fileInfo.Exists;
			if (!flag)
			{
				long length = fileInfo.Length;
				flag = ((length <= 0 || length > 12000000) ? true : false);
			}
			if (flag || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return null;
			}
			using FileStream streamSource = fileInfo.OpenRead();
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.DecodePixelWidth = ((name == "Doulong-Kitchen-Bg.png") ? 600 : 144);
			bitmapImage.StreamSource = streamSource;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException || ex is InvalidOperationException || ex is FormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private void OpenDoulongKitchen()
	{
		Window doulongKitchen = _doulongKitchen;
		if (doulongKitchen != null)
		{
			doulongKitchen.Activate();
			return;
		}
		SolidColorBrush background = Tone(byte.MaxValue, 250, 243);
		SolidColorBrush background2 = Tone(240, 224, 253);
		SolidColorBrush borderBrush = Tone(211, 177, 218);
		SolidColorBrush color = Tone(86, 54, 108);
		SolidColorBrush color2 = Tone(103, 79, 119);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(15.0),
			Width = 414.0
		};
		System.Windows.Controls.Button close = PetButton("×", primary: false);
		AutomationProperties.SetName(close, "关闭小厨房");
		Grid grid = TitleRow("豆龙的小厨房", "", close);
		grid.Background = System.Windows.Media.Brushes.Transparent;
		stackPanel.Children.Add(grid);
		Grid grid2 = new Grid
		{
			Height = 86.0,
			ClipToBounds = true
		};
		BitmapSource bitmapSource = KitchenImage("Doulong-Kitchen-Bg.png");
		if (bitmapSource != null)
		{
			grid2.Children.Add(new System.Windows.Controls.Image
			{
				Source = bitmapSource,
				Stretch = Stretch.UniformToFill,
				Opacity = 0.72,
				IsHitTestVisible = false
			});
		}
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(10.0, 4.0, 10.0, 9.0),
			VerticalAlignment = VerticalAlignment.Bottom
		};
		TextBlock wallet = PetText("", 15.0, color);
		wallet.FontWeight = FontWeights.SemiBold;
		TextBlock needs = PetText("", 12.0, color2);
		stackPanel2.Children.Add(wallet);
		stackPanel2.Children.Add(needs);
		grid2.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(10.0),
			Background = Tone(byte.MaxValue, 251, 246),
			BorderBrush = borderBrush,
			BorderThickness = new Thickness(1.0),
			Margin = new Thickness(9.0),
			VerticalAlignment = VerticalAlignment.Bottom,
			Child = stackPanel2
		});
		stackPanel.Children.Add(new Border
		{
			Background = background2,
			BorderBrush = borderBrush,
			BorderThickness = new Thickness(1.15),
			CornerRadius = new CornerRadius(14.0),
			Margin = new Thickness(0.0, 10.0, 0.0, 7.0),
			Child = grid2
		});
		StackPanel stackPanel3 = new StackPanel();
		stackPanel.Children.Add(stackPanel3);
		TextBlock status = PetText("", 12.0, color2);
		status.Margin = new Thickness(4.0, 7.0, 4.0, 0.0);
		status.MinHeight = 19.0;
		AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
		stackPanel.Children.Add(status);
		ScrollViewer contents = new ScrollViewer
		{
			Content = stackPanel,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			MaxHeight = 540.0
		};
		Window win = PetChrome("豆龙的小厨房", 467.0, contents);
		_doulongKitchen = win;
		UseDragHeader(win, grid, "kitchen", () => close.IsMouseOver);
		close.Click += delegate
		{
			win.Close();
		};
		win.ContentRendered += delegate
		{
			if (!RestoreUiWindowPosition(win, "kitchen"))
			{
				PinNearPet(win, above: true);
			}
		};
		System.Windows.Controls.Button[] actions = new System.Windows.Controls.Button[KitchenMenu.Length];
		DoulongFarmCore walletCore = FarmCore();
		bool committing = false;
		BitmapSource[] array = ReadKitchenIcons();
		for (int num = 0; num < KitchenMenu.Length; num++)
		{
			int index = num;
			KitchenOption kitchenOption = KitchenMenu[num];
			Grid grid3 = new Grid();
			grid3.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(52.0)
			});
			grid3.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid3.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			BitmapSource bitmapSource2 = array[num] ?? KitchenImage(kitchenOption.Art);
			FrameworkElement frameworkElement = ((bitmapSource2 != null) ? ((FrameworkElement)new System.Windows.Controls.Image
			{
				Source = bitmapSource2,
				Stretch = Stretch.Uniform,
				Width = 44.0,
				Height = 43.0
			}) : ((FrameworkElement)new TextBlock
			{
				Text = kitchenOption.Emoji,
				FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji"),
				FontSize = 23.0,
				TextAlignment = TextAlignment.Center
			}));
			frameworkElement.IsHitTestVisible = false;
			frameworkElement.VerticalAlignment = VerticalAlignment.Center;
			grid3.Children.Add(frameworkElement);
			StackPanel stackPanel4 = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(5.0, 0.0, 7.0, 0.0)
			};
			TextBlock textBlock = PetText(kitchenOption.Name, 14.0, color);
			textBlock.FontWeight = FontWeights.SemiBold;
			stackPanel4.Children.Add(textBlock);
			stackPanel4.Children.Add(PetText($"饱腹 +{kitchenOption.Fullness}   心情 +{kitchenOption.Mood}", 11.0, color2));
			Grid.SetColumn(stackPanel4, 1);
			grid3.Children.Add(stackPanel4);
			System.Windows.Controls.Button button = PetButton("购买 · " + kitchenOption.Price + " 金币", primary: true);
			button.MinWidth = 84.0;
			button.VerticalAlignment = VerticalAlignment.Center;
			AutomationProperties.SetName(button, $"花费{kitchenOption.Price}金币购买{kitchenOption.Name}");
			Grid.SetColumn(button, 2);
			grid3.Children.Add(button);
			actions[num] = button;
			button.Click += delegate
			{
				if (committing)
				{
					return;
				}
				committing = true;
				try
				{
					status.Text = (BeginFoodPlacement(index) ? "在饭盆上点一下放下食物。" : "没能取出食物，金币没有变。");
				}
				finally
				{
					committing = false;
					Refresh();
				}
			};
			stackPanel3.Children.Add(new Border
			{
				Background = background,
				BorderBrush = borderBrush,
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(12.0),
				Margin = new Thickness(0.0, 3.0, 0.0, 3.0),
				Padding = new Thickness(6.0, 5.0, 8.0, 5.0),
				Child = grid3
			});
		}
		DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromSeconds(2L)
		};
		_foodPlacementRefresh = Refresh;
		clock.Tick += delegate
		{
			Refresh();
		};
		win.Closed += delegate
		{
			clock.Stop();
			_foodPlacementRefresh = null;
			if (_doulongKitchen == win)
			{
				_doulongKitchen = null;
			}
		};
		Refresh();
		win.Show();
		clock.Start();
		void Refresh()
		{
			(int Fullness, int Mood) tuple = DoulongNeeds();
			int item = tuple.Fullness;
			int item2 = tuple.Mood;
			int coins = walletCore.State.Coins;
			wallet.Text = (walletCore.Ready ? $"金币  {coins}" : "金币暂不可用");
			needs.Text = $"饱食度 {item}/100   ·   心情 {item2}/100   ·   精力 {DoulongEnergy()}/100";
			for (int i = 0; i < KitchenMenu.Length; i++)
			{
				KitchenOption kitchenOption2 = KitchenMenu[i];
				actions[i].IsEnabled = !committing && FoodPlacementAvailable && walletCore.Ready && coins >= kitchenOption2.Price;
			}
		}
	}

	private DoulongPondCore PondCore()
	{
		return _pond ?? (_pond = new DoulongPondCore(FarmCore()));
	}

	private object GetDoulongPondPlan()
	{
		DoulongPondCore p = PondCore();
		DateTimeOffset now = DateTimeOffset.Now;
		return new
		{
			ready = p.Ready,
			coins = p.Coins,
			species = DoulongPondCore.Species.Select((PondSpecies s) => new
			{
				key = s.Key,
				name = s.Name,
				baitCost = 0,
				baitShopPrice = s.BaitCost,
				baitOwned = FarmCore().SupplyCount(s.Key),
				catchValue = s.Reward,
				salePrice = s.Reward,
				biteSeconds = 2,
				rare = s.Rare,
				rarity = DoulongPondCore.Rarity(s.Key)
			}).ToArray(),
			bait = DoulongPondCore.Baits.Select(delegate(PondSpecies s, int i)
			{
				(PondSpecies, int)[] source = DoulongPondCore.CatchOdds(s.Key);
				return new
				{
					key = s.Key,
					tier = i + 1,
					cost = 0,
					shopPrice = s.BaitCost,
					owned = FarmCore().SupplyCount(s.Key),
					catchValue = (int)Math.Round((double)source.Sum(((PondSpecies Fish, int Percent) x) => x.Fish.Reward * x.Percent) / 100.0),
					biteSeconds = 2,
					rareAtPlot = (int?)null,
					rareFish = "moonkoi",
					rareNext = false,
					premiumUntilRare = (int?)null
				};
			}).ToArray(),
			queuedLegacyLines = p.QueuedLines,
			plots = new PondCast[1] { p.ActiveLine }.Select((PondCast f) => new
			{
				plot = 0,
				fish = f?.Fish,
				stage = (((object)f == null) ? "empty" : ((now >= DoulongPondCore.HookReady(f)) ? "bite" : "waiting")),
				remainingSeconds = (((object)f != null) ? Math.Max(0, (int)Math.Ceiling((DoulongPondCore.HookReady(f) - now).TotalSeconds)) : 0)
			}).ToArray(),
			inventory = (from s in DoulongPondCore.Species
				where p.FishCount(s.Key) > 0
				select new
				{
					fish = s.Key,
					name = s.Name,
					rarity = DoulongPondCore.Rarity(s.Key),
					count = p.FishCount(s.Key),
					salePrice = s.Reward
				}).ToArray(),
			actions = (from a in p.Allowed(now)
				select new
				{
					operation = a.Operation,
					plot = a.Plot,
					fish = a.Fish
				}).ToArray()
		};
	}

	private bool ApplyDoulongPondPlan(string operation, int plot, string? fish, out string label, int deliveryDelayMs = 0)
	{
		if (!PondCore().Apply(operation, plot, fish, DateTimeOffset.Now, out label, deliveryDelayMs))
		{
			return false;
		}
		_pondRefresh?.Invoke();
		_farmRefresh?.Invoke();
		return true;
	}

	private static BitmapSource? PondImage(string folder, string name)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", folder, name));
			if (!fileInfo.Exists || fileInfo.Length > 18000000 || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return null;
			}
			using FileStream bitmapStream = fileInfo.OpenRead();
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			if (bitmapFrame.PixelWidth > 4096 || bitmapFrame.PixelHeight > 4096)
			{
				return null;
			}
			bitmapFrame.Freeze();
			return bitmapFrame;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private static BitmapSource?[] PondIcons()
	{
		BitmapSource[] array = new BitmapSource[13];
		LoadExtraPondFish(array);
		BitmapSource bitmapSource = PondImage("ui", "Doulong-Pond-Fish-Atlas.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 120 || bitmapSource.PixelHeight < 120)
		{
			return array;
		}
		for (int i = 0; i < 9; i++)
		{
			int num = i % 3;
			int num2 = i / 3;
			int num3 = num * bitmapSource.PixelWidth / 3;
			int num4 = num2 * bitmapSource.PixelHeight / 3;
			int num5 = (num + 1) * bitmapSource.PixelWidth / 3 - num3;
			int num6 = (num2 + 1) * bitmapSource.PixelHeight / 3 - num4;
			CroppedBitmap source = new CroppedBitmap(bitmapSource, new Int32Rect(num3, num4, num5, num6));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
			byte[] array2 = new byte[num5 * num6 * 4];
			formatConvertedBitmap.CopyPixels(array2, num5 * 4, 0);
			int num7 = num5;
			int num8 = num6;
			int num9 = -1;
			int num10 = -1;
			for (int j = 0; j < num6; j++)
			{
				for (int k = 0; k < num5; k++)
				{
					if (array2[(j * num5 + k) * 4 + 3] >= 44)
					{
						num7 = Math.Min(num7, k);
						num8 = Math.Min(num8, j);
						num9 = Math.Max(num9, k);
						num10 = Math.Max(num10, j);
					}
				}
			}
			if (num9 >= num7 && num10 >= num8)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(source, new Int32Rect(num7, num8, num9 - num7 + 1, num10 - num8 + 1));
				croppedBitmap.Freeze();
				array[i] = croppedBitmap;
			}
		}
		return array;
	}

	private static void LoadExtraPondFish(BitmapSource?[] icons)
	{
		BitmapSource bitmapSource = PondImage("ui", "Doulong-Extra-Fish.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 128 || bitmapSource.PixelWidth % 2 != 0 || bitmapSource.PixelHeight < 48)
		{
			return;
		}
		int num = bitmapSource.PixelWidth / 2;
		int pixelHeight = bitmapSource.PixelHeight;
		for (int i = 0; i < 2; i++)
		{
			CroppedBitmap source = new CroppedBitmap(bitmapSource, new Int32Rect(i * num, 0, num, pixelHeight));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
			byte[] array = new byte[num * pixelHeight * 4];
			formatConvertedBitmap.CopyPixels(array, num * 4, 0);
			int num2 = num;
			int num3 = pixelHeight;
			int num4 = -1;
			int num5 = -1;
			for (int j = 0; j < pixelHeight; j++)
			{
				for (int k = 0; k < num; k++)
				{
					if (array[(j * num + k) * 4 + 3] >= 44)
					{
						num2 = Math.Min(num2, k);
						num3 = Math.Min(num3, j);
						num4 = Math.Max(num4, k);
						num5 = Math.Max(num5, j);
					}
				}
			}
			if (num4 >= num2 && num5 >= num3)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(source, new Int32Rect(num2, num3, num4 - num2 + 1, num5 - num3 + 1));
				croppedBitmap.Freeze();
				icons[9 + i * 2] = croppedBitmap;
				icons[10 + i * 2] = croppedBitmap;
			}
		}
	}

	private static BitmapSource? PondFloatArt()
	{
		BitmapSource bitmapSource = PondImage("ui", "Doulong-Pond-Float.png");
		if (bitmapSource == null)
		{
			return null;
		}
		double num = Math.Min(1.0, 512.0 / (double)Math.Max(bitmapSource.PixelWidth, bitmapSource.PixelHeight));
		FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap((num < 1.0) ? new TransformedBitmap(bitmapSource, new ScaleTransform(num, num)) : bitmapSource, PixelFormats.Bgra32, null, 0.0);
		int pixelWidth = formatConvertedBitmap.PixelWidth;
		int pixelHeight = formatConvertedBitmap.PixelHeight;
		int num2 = pixelWidth;
		int num3 = pixelHeight;
		int num4 = -1;
		int num5 = -1;
		byte[] array = new byte[pixelWidth * pixelHeight * 4];
		formatConvertedBitmap.CopyPixels(array, pixelWidth * 4, 0);
		bool flag = false;
		for (int i = 0; i < pixelHeight; i++)
		{
			for (int j = 0; j < pixelWidth; j++)
			{
				byte num6 = array[(i * pixelWidth + j) * 4 + 3];
				if (num6 < 16)
				{
					flag = true;
				}
				if (num6 >= 35)
				{
					num2 = Math.Min(num2, j);
					num4 = Math.Max(num4, j);
					num3 = Math.Min(num3, i);
					num5 = Math.Max(num5, i);
				}
			}
		}
		if (!flag || num4 < num2 || num5 < num3)
		{
			return null;
		}
		num2 = Math.Max(0, num2 - 2);
		num3 = Math.Max(0, num3 - 2);
		num4 = Math.Min(pixelWidth - 1, num4 + 2);
		num5 = Math.Min(pixelHeight - 1, num5 + 2);
		CroppedBitmap croppedBitmap = new CroppedBitmap(formatConvertedBitmap, new Int32Rect(num2, num3, num4 - num2 + 1, num5 - num3 + 1));
		croppedBitmap.Freeze();
		return croppedBitmap;
	}

	private static (bool Visible, double Offset, double Wave, double Splash, double Shadow, double Swim) PondFloatMotion(PondCast? line, DateTimeOffset now)
	{
		if ((object)line == null || now < line.CastAt)
		{
			return (Visible: false, Offset: 0.0, Wave: 0.0, Splash: 0.0, Shadow: 0.0, Swim: 0.0);
		}
		double totalMilliseconds = (now - line.CastAt).TotalMilliseconds;
		if (totalMilliseconds < 210.0)
		{
			return (Visible: true, Offset: -44.0 * Math.Pow(1.0 - totalMilliseconds / 210.0, 2.0), Wave: 0.0, Splash: 0.0, Shadow: 0.0, Swim: 0.0);
		}
		if (totalMilliseconds < 850.0)
		{
			double num = (totalMilliseconds - 210.0) / 640.0;
			return (Visible: true, Offset: Math.Sin(num * Math.PI * 2.0) * 1.25, Wave: 0.0, Splash: 0.0, Shadow: 0.68 * Math.Clamp(num * 6.0, 0.0, 1.0), Swim: 1.0 - Math.Pow(1.0 - num, 2.0));
		}
		double num2 = totalMilliseconds - 850.0;
		if (num2 < 730.0)
		{
			double item = 15.0 * Arc(num2, 260.0) - 6.0 * Arc(num2 - 250.0, 160.0) + 10.0 * Arc(num2 - 420.0, 240.0);
			double item2 = Math.Max(Arc(num2, 390.0), 0.7 * Arc(num2 - 400.0, 300.0));
			return (Visible: true, Offset: item, Wave: 0.02 + num2 / 750.0, Splash: item2, Shadow: 0.68 * Math.Clamp(1.0 - num2 / 120.0, 0.0, 1.0), Swim: 1.0);
		}
		return (Visible: true, Offset: Math.Sin(num2 / 155.0) * 1.5, Wave: 0.0, Splash: 0.0, Shadow: 0.0, Swim: 1.0);
		static double Arc(double t, double len)
		{
			if (!(t >= 0.0) || !(t < len))
			{
				return 0.0;
			}
			return Math.Sin(t * Math.PI / len);
		}
	}

	private void OpenDoulongPond()
	{
		if (_pondWindow != null)
		{
			_pondWindow.Activate();
			return;
		}
		DoulongPondCore pond = PondCore();
		BitmapSource?[] icons = PondIcons();
		SolidColorBrush ink = Tone(70, 51, 102);
		SolidColorBrush paper = Tone(byte.MaxValue, 247, 223);
		SolidColorBrush edge = Tone(122, 111, 163);
		SolidColorBrush soft = Tone(229, 216, 250);
		Canvas board = new Canvas
		{
			Width = 800.0,
			Height = 515.0,
			Background = Tone(178, 225, 180),
			ClipToBounds = true
		};
		BitmapSource bitmapSource = PondImage("ui", "Doulong-Pond-Scene.png");
		if (bitmapSource != null)
		{
			Put(new System.Windows.Controls.Image
			{
				Source = bitmapSource,
				Width = 800.0,
				Height = 515.0,
				Stretch = Stretch.UniformToFill,
				IsHitTestVisible = false
			}, 0.0, 0.0);
		}
		else
		{
			Put(new Ellipse
			{
				Width = 730.0,
				Height = 385.0,
				Fill = Tone(235, 208, 152)
			}, 34.0, 53.0);
			Put(new Ellipse
			{
				Width = 690.0,
				Height = 344.0,
				Fill = Tone(126, 198, 219),
				Stroke = Tone(78, 160, 188),
				StrokeThickness = 4.0
			}, 53.0, 71.0);
			Put(new Border
			{
				Width = 140.0,
				Height = 78.0,
				Background = Tone(185, 137, 94),
				CornerRadius = new CornerRadius(11.0)
			}, 22.0, 342.0);
		}
		ControlTemplate skin = ButtonSkin();
		Border border = new Border
		{
			Width = 800.0,
			Height = 58.0,
			Background = System.Windows.Media.Brushes.Transparent
		};
		Put(border, 0.0, 0.0);
		TextBlock wallet = Text("", 18);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		BitmapSource bitmapSource2 = FarmAtlas()[10];
		if (bitmapSource2 != null)
		{
			BitmapSource source = bitmapSource2;
			System.Windows.Controls.Image image = new System.Windows.Controls.Image
			{
				Source = source,
				Width = 23.0,
				Height = 21.0,
				Stretch = Stretch.Uniform,
				Margin = new Thickness(0.0, 0.0, 5.0, 0.0),
				IsHitTestVisible = false
			};
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			AutomationProperties.SetName(image, "鱼塘金币图标");
			stackPanel.Children.Add(image);
		}
		else
		{
			TextBlock textBlock = Text("金币", 14);
			textBlock.Margin = new Thickness(0.0, 0.0, 5.0, 0.0);
			stackPanel.Children.Add(textBlock);
		}
		AutomationProperties.SetName(wallet, "鱼塘金币余额");
		stackPanel.Children.Add(wallet);
		wallet.FontWeight = FontWeights.Bold;
		Put(Card(stackPanel, paper), 607.0, 14.0);
		Window win = new Window
		{
			Title = "豆龙的小鱼塘",
			Width = 810.0,
			Height = 531.0,
			MinWidth = 510.0,
			MinHeight = 344.0,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.CanResize,
			ShowInTaskbar = false,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Background = paper,
			FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI Emoji"),
			Foreground = ink,
			UseLayoutRounding = true
		};
		_pondWindow = win;
		StackPanel stackPanel2 = SceneNavigation(PlayScene.Pond, win);
		System.Windows.Controls.Panel.SetZIndex(stackPanel2, 30);
		Put(stackPanel2, 20.0, 15.0);
		UseDragHeader(win, border, "pond");
		UseDragHeader(win, stackPanel, "pond");
		System.Windows.Controls.Button button = new System.Windows.Controls.Button
		{
			Template = skin,
			Content = "×",
			Width = 42.0,
			Height = 38.0,
			Background = paper,
			BorderBrush = edge,
			FontSize = 24.0
		};
		button.Click += delegate
		{
			win.Close();
		};
		Put(button, 741.0, 15.0);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		string picked = DoulongPondCore.Species[0].Key;
		System.Windows.Controls.Button[] choices = new System.Windows.Controls.Button[3];
		for (int num = 0; num < 3; num++)
		{
			PondSpecies s = DoulongPondCore.Baits[num];
			StackPanel stackPanel4 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			stackPanel4.Children.Add(Icon(s.Sprite + 1, 33.0, 30.0, s.Glyph));
			UIElementCollection children = stackPanel4.Children;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(3, 2);
			defaultInterpolatedStringHandler.AppendFormatted(num switch
			{
				1 => "进阶", 
				0 => "普通", 
				_ => "高级", 
			});
			defaultInterpolatedStringHandler.AppendLiteral("饵 ×");
			defaultInterpolatedStringHandler.AppendFormatted(FarmCore().SupplyCount(s.Key));
			children.Add(Text(defaultInterpolatedStringHandler.ToStringAndClear()));
			System.Windows.Controls.Button button2 = new System.Windows.Controls.Button
			{
				Template = skin,
				Content = stackPanel4,
				BorderBrush = edge,
				Padding = new Thickness(5.0, 1.0, 5.0, 1.0),
				Margin = new Thickness(3.0, 0.0, 0.0, 0.0),
				ToolTip = "抛竿消耗 1 份 · 咬钩鱼种概率：" + string.Join(" · ", from x in DoulongPondCore.CatchOdds(s.Key)
					select $"{x.Fish.Name} {x.Percent}%")
			};
			button2.Click += delegate
			{
				picked = s.Key;
				SelectBait();
			};
			choices[num] = button2;
			stackPanel3.Children.Add(button2);
		}
		SelectBait();
		Put(Card(stackPanel3, paper), 142.0, 453.0);
		TextBlock note = Text("");
		Border toast = Card(note, paper);
		toast.Visibility = Visibility.Collapsed;
		Put(toast, 21.0, 70.0);
		(double x, double y)[] spots = new(double, double)[1] { (295.0, 172.0) };
		System.Windows.Controls.Button[] tiles = new System.Windows.Controls.Button[1];
		Grid[] animals = new Grid[1];
		FrameworkElement[] bobbers = new FrameworkElement[1];
		Canvas[] meters = new Canvas[1];
		Border[] baselines = new Border[1];
		Border[] sliders = new Border[1];
		double[] drawn = new double[1];
		TranslateTransform[] bob = new TranslateTransform[1];
		Ellipse[] ripple = new Ellipse[1];
		ScaleTransform[] rippleScale = new ScaleTransform[1];
		Canvas[] spray = new Canvas[1];
		TranslateTransform[] sprayLift = new TranslateTransform[1];
		TranslateTransform[] shadowDrift = new TranslateTransform[1];
		BitmapSource bitmapSource3 = PondFloatArt();
		string?[] cached = new string[1];
		PondCast?[] prior = new PondCast[1];
		long[] taps = new long[1];
		bool[] missed = new bool[1];
		Grid grid = new Grid
		{
			Width = 560.0,
			Height = 344.0
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(47.0)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(28.0)
		});
		DockPanel dockPanel = new DockPanel();
		dockPanel.LastChildFill = true;
		System.Windows.Controls.Button dismiss = new System.Windows.Controls.Button
		{
			Template = skin,
			Content = "返回鱼塘",
			Foreground = ink,
			Background = soft,
			BorderBrush = edge,
			Padding = new Thickness(11.0, 4.0, 11.0, 4.0),
			Height = 31.0
		};
		DockPanel.SetDock(dismiss, Dock.Right);
		dockPanel.Children.Add(dismiss);
		dockPanel.Children.Add(Text("鱼篓仓库", 23));
		grid.Children.Add(dockPanel);
		Grid grid2 = new Grid();
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(188.0)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(12.0)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		Grid.SetRow(grid2, 1);
		grid.Children.Add(grid2);
		StackPanel collection = new StackPanel();
		ScrollViewer fishShelf = WarehouseScroller(collection, 236.0);
		grid2.Children.Add(Card(fishShelf, soft));
		StackPanel stackPanel5 = new StackPanel
		{
			HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch
		};
		Grid portrait = new Grid
		{
			Height = 96.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center
		};
		TextBlock fishTitle = Text("", 22);
		fishTitle.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		TextBlock badge = Text("", 14);
		badge.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		TextBlock estimate = Text("", 14);
		estimate.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
		System.Windows.Controls.Button sale = new System.Windows.Controls.Button
		{
			Template = skin,
			Foreground = ink,
			Background = soft,
			BorderBrush = edge,
			Padding = new Thickness(12.0, 6.0, 12.0, 6.0),
			Margin = new Thickness(0.0, 11.0, 0.0, 0.0),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center
		};
		stackPanel5.Children.Add(portrait);
		stackPanel5.Children.Add(fishTitle);
		stackPanel5.Children.Add(badge);
		stackPanel5.Children.Add(estimate);
		stackPanel5.Children.Add(sale);
		Border element = Card(stackPanel5, paper);
		Grid.SetColumn(element, 2);
		grid2.Children.Add(element);
		TextBlock warehouseNote = Text("");
		Grid.SetRow(warehouseNote, 2);
		grid.Children.Add(warehouseNote);
		Border warehouse = Card(grid, paper);
		warehouse.Visibility = Visibility.Collapsed;
		System.Windows.Controls.Panel.SetZIndex(warehouse, 50);
		Put(warehouse, 111.0, 86.0);
		StackPanel stackPanel6 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		Canvas canvas = new Canvas
		{
			Width = 30.0,
			Height = 25.0,
			Margin = new Thickness(0.0, 0.0, 7.0, 0.0),
			IsHitTestVisible = false
		};
		canvas.Children.Add(new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse("M4,12 H26 L23,22 Q22,23 20,23 H10 Q8,23 7,21 Z"),
			Fill = Tone(225, 163, 108),
			Stroke = Tone(127, 81, 107),
			StrokeThickness = 1.6,
			StrokeLineJoin = PenLineJoin.Round
		});
		canvas.Children.Add(new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse("M8,12 C10,3 20,3 22,12 M10,16 H22 M11,20 H21"),
			Stroke = Tone(127, 81, 107),
			StrokeThickness = 1.6,
			StrokeStartLineCap = PenLineCap.Round
		});
		canvas.Children.Add(new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse("M10,9 Q15,3 20,8 L23,5 L23,11 L20,9 Q15,13 10,9 Z"),
			Fill = Tone(160, 225, 229),
			Stroke = Tone(84, 131, 161),
			StrokeThickness = 1.2,
			StrokeLineJoin = PenLineJoin.Round
		});
		stackPanel6.Children.Add(canvas);
		stackPanel6.Children.Add(Text("仓库"));
		System.Windows.Controls.Button storageLink = new System.Windows.Controls.Button
		{
			Template = skin,
			Content = stackPanel6,
			Background = paper,
			Foreground = ink,
			BorderBrush = edge,
			Padding = new Thickness(17.0, 7.0, 17.0, 7.0),
			ToolTip = "检视鱼和出售"
		};
		AutomationProperties.SetName(storageLink, "仓库");
		Put(storageLink, 26.0, 453.0);
		string looking = null;
		string drawnSummary = null;
		int inspectedCount = -1;
		int inspectedGold = -1;
		sale.Click += delegate
		{
			pond.SellOne(looking, out string label);
			warehouseNote.Text = label;
			Refresh();
			_farmRefresh?.Invoke();
		};
		dismiss.Click += delegate
		{
			Dismiss();
		};
		storageLink.Click += delegate
		{
			warehouse.Visibility = Visibility.Visible;
			warehouseNote.Text = "";
			RefreshWarehouse();
			dismiss.Focus();
		};
		win.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				if (warehouse.Visibility == Visibility.Visible)
				{
					Dismiss();
				}
				else
				{
					win.Close();
				}
			}
		};
		for (int num2 = 0; num2 < spots.Length; num2++)
		{
			int n = num2;
			(double x, double y) tuple = spots[num2];
			double item = tuple.x;
			double item2 = tuple.y;
			Grid grid3 = PlainPondWater();
			Canvas canvas2 = new Canvas
			{
				Width = 68.0,
				Height = 60.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(90.0, 25.0, 0.0, 0.0),
				IsHitTestVisible = false
			};
			shadowDrift[num2] = new TranslateTransform();
			animals[num2] = new Grid
			{
				Width = 56.0,
				Height = 23.0,
				Opacity = 0.0,
				IsHitTestVisible = false,
				RenderTransform = shadowDrift[num2]
			};
			animals[num2].Children.Add(new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M2 11 Q11 6 17 8 Q29 -1 46 5 Q52 7 55 11 Q51 17 42 19 Q27 22 17 15 Q9 14 2 19 Q5 15 5 12 Z M24 8 Q27 2 35 1 L33 7 Z"),
				Fill = Tone(28, 86, 117),
				Stroke = Tone(46, 119, 142),
				StrokeThickness = 1.0,
				StrokeLineJoin = PenLineJoin.Round
			});
			Canvas.SetLeft(animals[num2], 5.0);
			Canvas.SetTop(animals[num2], 35.0);
			canvas2.Children.Add(animals[num2]);
			Ellipse element2 = new Ellipse
			{
				Width = 29.0,
				Height = 8.0,
				Stroke = Tone(210, 249, 250),
				StrokeThickness = 1.25,
				Opacity = 0.5
			};
			Canvas.SetLeft(element2, 19.5);
			Canvas.SetTop(element2, 34.0);
			canvas2.Children.Add(element2);
			rippleScale[num2] = new ScaleTransform(0.75, 0.75);
			ripple[num2] = new Ellipse
			{
				Width = 34.0,
				Height = 10.0,
				Stroke = Tone(231, byte.MaxValue, 247),
				StrokeThickness = 1.3,
				Opacity = 0.0,
				RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
				RenderTransform = rippleScale[num2]
			};
			Canvas.SetLeft(ripple[num2], 17.0);
			Canvas.SetTop(ripple[num2], 33.0);
			canvas2.Children.Add(ripple[num2]);
			bob[num2] = new TranslateTransform();
			if (bitmapSource3 != null)
			{
				BitmapSource bitmapSource4 = bitmapSource3;
				double num3 = Math.Min(36.0 / (double)bitmapSource4.PixelWidth, 39.0 / (double)bitmapSource4.PixelHeight);
				double num4 = (double)bitmapSource4.PixelWidth * num3;
				double num5 = (double)bitmapSource4.PixelHeight * num3;
				System.Windows.Controls.Image image2 = new System.Windows.Controls.Image
				{
					Source = bitmapSource4,
					Width = num4,
					Height = num5,
					Stretch = Stretch.Uniform,
					RenderTransform = bob[num2]
				};
				RenderOptions.SetBitmapScalingMode(image2, BitmapScalingMode.HighQuality);
				Canvas canvas3 = new Canvas
				{
					Width = 68.0,
					Height = 39.0,
					ClipToBounds = true,
					IsHitTestVisible = false
				};
				Canvas.SetLeft(image2, (68.0 - num4) / 2.0);
				Canvas.SetTop(image2, 48.0 - num5);
				canvas3.Children.Add(image2);
				canvas2.Children.Add(canvas3);
			}
			else
			{
				Ellipse element3 = new Ellipse
				{
					Width = 12.0,
					Height = 21.0,
					Fill = Tone(242, 103, 110),
					Stroke = paper,
					StrokeThickness = 2.0,
					RenderTransform = bob[num2]
				};
				Canvas.SetLeft(element3, 28.0);
				Canvas.SetTop(element3, 18.0);
				canvas2.Children.Add(element3);
			}
			sprayLift[num2] = new TranslateTransform();
			spray[num2] = new Canvas
			{
				Width = 68.0,
				Height = 45.0,
				Opacity = 0.0,
				RenderTransform = sprayLift[num2]
			};
			System.Windows.Shapes.Path element4 = new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M24 36 Q17 29 15 23 Q23 24 26 33 Z M43 35 Q46 26 54 22 Q52 31 46 36 Z M33 30 Q28 23 33 17 Q38 23 34 30 Z M13 34 A3 3 0 1 0 13.1 34 M55 31 A2.2 2.2 0 1 0 55.1 31"),
				Fill = Tone(225, 254, byte.MaxValue),
				Stroke = Tone(122, 215, 233),
				StrokeThickness = 1.1,
				StrokeLineJoin = PenLineJoin.Round
			};
			spray[num2].Children.Add(element4);
			canvas2.Children.Add(spray[num2]);
			bobbers[num2] = canvas2;
			AutomationProperties.SetName(canvas2, "鱼塘浮漂");
			grid3.Children.Add(canvas2);
			meters[num2] = new Canvas
			{
				Width = 122.0,
				Height = 12.0,
				Background = Tone(69, 89, 125),
				VerticalAlignment = VerticalAlignment.Top,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 11.0, 0.0, 0.0),
				Visibility = Visibility.Collapsed,
				IsHitTestVisible = false
			};
			baselines[num2] = new Border
			{
				Height = 10.0,
				CornerRadius = new CornerRadius(3.0)
			};
			Canvas.SetTop(baselines[num2], 1.0);
			meters[num2].Children.Add(baselines[num2]);
			sliders[num2] = new Border
			{
				Width = 5.0,
				Height = 12.0,
				CornerRadius = new CornerRadius(2.0),
				Background = paper
			};
			meters[num2].Children.Add(sliders[num2]);
			grid3.Children.Add(meters[num2]);
			ControlTemplate controlTemplate = new ControlTemplate(typeof(System.Windows.Controls.Button));
			FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(ContentPresenter));
			frameworkElementFactory.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Stretch);
			frameworkElementFactory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
			controlTemplate.VisualTree = frameworkElementFactory;
			System.Windows.Controls.Button button3 = new System.Windows.Controls.Button
			{
				Template = controlTemplate,
				Content = grid3,
				Width = 186.0,
				Height = 108.0,
				IsEnabled = pond.Ready,
				Cursor = System.Windows.Input.Cursors.Hand
			};
			AutomationProperties.SetName(button3, "鱼塘钓点");
			button3.Click += delegate
			{
				long tickCount = Environment.TickCount64;
				if (taps[n] == 0L || tickCount - taps[n] >= 350)
				{
					taps[n] = tickCount;
					PondCast activeLine = pond.ActiveLine;
					DateTimeOffset now = DateTimeOffset.Now;
					if ((object)activeLine == null || (!(now < DoulongPondCore.HookReady(activeLine)) && meters[n].Visibility == Visibility.Visible))
					{
						if ((object)activeLine != null && !DoulongPondCore.HitsWindow(activeLine.Fish, drawn[n]))
						{
							if (pond.MissReel(n, activeLine, now, out string label))
							{
								missed[n] = true;
								toast.Visibility = Visibility.Collapsed;
								Refresh();
							}
							else
							{
								note.Text = label;
								toast.Visibility = Visibility.Visible;
							}
						}
						else
						{
							if (pond.Apply(((object)activeLine == null) ? "cast" : "reel", n, activeLine?.Fish ?? picked, now, out string label2))
							{
								toast.Visibility = Visibility.Collapsed;
								_farmRefresh?.Invoke();
							}
							else
							{
								note.Text = ((label2.Length != 0) ? label2 : (((object)activeLine == null && FarmCore().SupplyCount(picked) == 0) ? "没有这份鱼饵，先去补给商店。" : "现在不能抛竿或收竿。"));
								toast.Visibility = Visibility.Visible;
							}
							Refresh();
						}
					}
				}
			};
			tiles[num2] = button3;
			Put(button3, item, item2);
		}
		ScaleTransform pondMirrorRight = new ScaleTransform(-1.0, 1.0);
		pondMirrorRight.Freeze();
		System.Windows.Controls.Image worker = new System.Windows.Controls.Image
		{
			Width = 83.0,
			Height = 92.0,
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false,
			Visibility = Visibility.Collapsed
		};
		FrameworkElement rod = Icon(7, 43.0, 45.0, "\ud83c\udfa3");
		rod.Visibility = Visibility.Collapsed;
		System.Windows.Controls.Panel.SetZIndex(worker, 10);
		System.Windows.Controls.Panel.SetZIndex(rod, 11);
		Put(worker, 0.0, 0.0);
		Put(rod, 0.0, 0.0);
		DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		clock.Tick += delegate
		{
			Refresh();
		};
		DispatcherTimer movement = new DispatcherTimer(DispatcherPriority.Render)
		{
			Interval = TimeSpan.FromMilliseconds(30L)
		};
		movement.Tick += delegate
		{
			Motion();
		};
		_pondRefresh = Refresh;
		win.Closed += delegate
		{
			clock.Stop();
			movement.Stop();
			_pondRefresh = null;
			_pondWindow = null;
		};
		win.Content = new Border
		{
			BorderBrush = edge,
			BorderThickness = new Thickness(3.0),
			Child = new Viewbox
			{
				Child = board,
				Stretch = Stretch.Uniform
			}
		};
		Refresh();
		Motion();
		win.Show();
		clock.Start();
		movement.Start();
		static ControlTemplate ButtonSkin()
		{
			ControlTemplate controlTemplate2 = new ControlTemplate(typeof(System.Windows.Controls.Button));
			FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(Border));
			frameworkElementFactory2.SetValue(Border.CornerRadiusProperty, new CornerRadius(11.0));
			frameworkElementFactory2.SetValue(Border.BorderThicknessProperty, new Thickness(1.0));
			frameworkElementFactory2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BackgroundProperty));
			frameworkElementFactory2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BorderBrushProperty));
			frameworkElementFactory2.SetValue(Border.PaddingProperty, new TemplateBindingExtension(System.Windows.Controls.Control.PaddingProperty));
			FrameworkElementFactory frameworkElementFactory3 = new FrameworkElementFactory(typeof(ContentPresenter));
			frameworkElementFactory3.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
			frameworkElementFactory3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
			frameworkElementFactory2.AppendChild(frameworkElementFactory3);
			controlTemplate2.VisualTree = frameworkElementFactory2;
			return controlTemplate2;
		}
		Border Card(UIElement child, System.Windows.Media.Brush bg)
		{
			return new Border
			{
				Child = child,
				Background = bg,
				BorderBrush = edge,
				BorderThickness = new Thickness(1.4),
				CornerRadius = new CornerRadius(13.0),
				Padding = new Thickness(9.0, 4.0, 9.0, 4.0)
			};
		}
		void Dismiss()
		{
			warehouse.Visibility = Visibility.Collapsed;
			warehouseNote.Text = "";
			storageLink.Focus();
		}
		void Fx(int i, int sprite, string glyph, string text)
		{
			StackPanel stackPanel7 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			stackPanel7.Children.Add(Icon(sprite, 39.0, 35.0, glyph));
			stackPanel7.Children.Add(Text(text, 18));
			Border pop = Card(stackPanel7, paper);
			pop.IsHitTestVisible = false;
			System.Windows.Controls.Panel.SetZIndex(pop, 12);
			(double, double) tuple2 = spots[i];
			Put(pop, tuple2.Item1 + 60.0, tuple2.Item2 + 28.0);
			TranslateTransform translateTransform = new TranslateTransform();
			pop.RenderTransform = translateTransform;
			DoubleAnimation animation = new DoubleAnimation(0.0, -54.0, TimeSpan.FromMilliseconds(820L));
			DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(840L));
			doubleAnimation.Completed += delegate
			{
				board.Children.Remove(pop);
			};
			translateTransform.BeginAnimation(TranslateTransform.YProperty, animation);
			pop.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		}
		FrameworkElement Icon(int i, double w, double h, string glyph, int size = 25)
		{
			if (i >= 0)
			{
				BitmapSource bitmapSource5 = icons[i];
				if (bitmapSource5 != null)
				{
					return new System.Windows.Controls.Image
					{
						Source = bitmapSource5,
						Width = w,
						Height = h,
						Stretch = Stretch.Uniform,
						IsHitTestVisible = false
					};
				}
			}
			return new TextBlock
			{
				Text = glyph,
				Width = w,
				Height = h,
				TextAlignment = TextAlignment.Center,
				FontSize = size,
				IsHitTestVisible = false,
				FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Microsoft YaHei UI")
			};
		}
		void Motion()
		{
			long tickCount = Environment.TickCount64;
			double num6 = (double)(tickCount % 110000) / 800.0;
			DateTimeOffset now = DateTimeOffset.Now;
			for (int i = 0; i < spots.Length; i++)
			{
				PondCast activeLine = pond.ActiveLine;
				(bool, double, double, double, double, double) tuple2 = PondFloatMotion(activeLine, now);
				bobbers[i].Visibility = ((!tuple2.Item1) ? Visibility.Collapsed : Visibility.Visible);
				animals[i].Opacity = tuple2.Item5;
				shadowDrift[i].X = -86.0 * (1.0 - tuple2.Item6);
				shadowDrift[i].Y = 16.0 * (1.0 - tuple2.Item6) + 1.8 * Math.Sin(tuple2.Item6 * Math.PI * 3.0) * (1.0 - tuple2.Item6);
				bob[i].Y = tuple2.Item2;
				rippleScale[i].ScaleX = 0.7 + tuple2.Item3 * 0.9;
				rippleScale[i].ScaleY = 0.75 + tuple2.Item3 * 0.7;
				ripple[i].Opacity = ((tuple2.Item3 > 0.0) ? (0.68 * (1.0 - tuple2.Item3)) : 0.0);
				spray[i].Opacity = tuple2.Item4;
				sprayLift[i].Y = (0.0 - tuple2.Item4) * 4.0;
				bool flag = (object)activeLine != null && DoulongPondCore.HookReady(activeLine) <= now;
				if (meters[i].Visibility == Visibility.Visible != flag)
				{
					Refresh();
				}
				if (flag)
				{
					drawn[i] = DoulongPondCore.Meter(DoulongPondCore.HookReady(activeLine), now);
					Canvas.SetLeft(sliders[i], 3.0 + 112.0 * drawn[i]);
				}
			}
			if (!PondAway || _pondScenePlot < 0 || _pondScenePlot >= spots.Length)
			{
				System.Windows.Controls.Image image3 = worker;
				Visibility visibility = (rod.Visibility = Visibility.Collapsed);
				Visibility visibility3 = visibility;
				image3.Visibility = visibility3;
				return;
			}
			_ = ref spots[_pondScenePlot];
			long num7 = Math.Max(0L, tickCount - _pondSceneAt);
			long num8 = _pondBackAt - tickCount;
			int num9;
			double num10;
			if (num8 > 0)
			{
				num9 = ((num8 < 2300) ? 1 : 0);
				if (num9 != 0)
				{
					num10 = (double)num8 / 2300.0;
					goto IL_035c;
				}
			}
			else
			{
				num9 = 0;
			}
			num10 = Math.Min(1.0, (double)num7 / 2300.0);
			goto IL_035c;
			IL_035c:
			double num11 = num10;
			string key = ((num9 != 0) ? "left" : "right");
			BitmapSource bitmapSource5 = ((num9 != 0 || !(num11 >= 0.999)) ? null : ((_pondReelPoseAt > 0) ? PondChorePose("reel", tickCount - _pondReelPoseAt) : PondChorePose(_pondSceneOperation, num7 - 2300)));
			BitmapSource bitmapSource6 = ResolvePondOutfitFrame(bitmapSource5);
			double? num12 = null;
			Frame[] value;
			if (bitmapSource5 != null)
			{
				if (worker.Source != bitmapSource6)
				{
					worker.Source = bitmapSource6;
				}
			}
			else if (_strips.TryGetValue(key, out value) && value.Length != 0)
			{
				Frame frame = value[(int)(num7 / 105 % value.Length)];
				System.Windows.Controls.Image image4 = worker;
				BitmapSource bitmap = frame.Bitmap;
				image4.Source = DressSceneTravel(bitmap);
				num12 = frame.AlphaBottom;
			}
			System.Windows.Point point = PondDockFoot(num11);
			bool flag2 = bitmapSource5 != null && MirrorPondChore(bitmapSource5);
			worker.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
			worker.RenderTransform = (flag2 ? pondMirrorRight : Transform.Identity);
			double num13 = worker.Width * 0.5;
			double num14 = worker.Height - 3.0;
			if (worker.Source is BitmapSource bitmapSource7)
			{
				double num15 = Math.Min(worker.Width / (double)bitmapSource7.PixelWidth, worker.Height / (double)bitmapSource7.PixelHeight);
				double num16 = (worker.Height - (double)bitmapSource7.PixelHeight * num15) * 0.5;
				double num17 = ((bitmapSource5 != null) ? ((double)(bitmapSource7.PixelHeight - 8)) : (num12 ?? ((double)bitmapSource7.PixelHeight)));
				num14 = num16 + num17 * num15;
				if (bitmapSource5 != null)
				{
					double num18 = (double)bitmapSource7.PixelWidth * num15;
					num13 = worker.Width * 0.5 + (flag2 ? (-0.08) : (-0.04)) * num18;
				}
			}
			double num19 = point.X - num13;
			double num20 = point.Y - num14;
			Canvas.SetLeft(worker, num19);
			Canvas.SetTop(worker, num20);
			worker.Visibility = Visibility.Visible;
			bool flag3 = bitmapSource5 == null && num11 >= 0.999 && num7 < 10800;
			rod.Visibility = ((!flag3) ? Visibility.Collapsed : Visibility.Visible);
			if (flag3)
			{
				Canvas.SetLeft(rod, num19 + 56.0);
				Canvas.SetTop(rod, num20 + 22.0 + Math.Sin(num6 * 4.0) * (double)((_pondSceneOperation == "reel") ? 9 : 4));
			}
		}
		void Put(UIElement e, double x, double y)
		{
			Canvas.SetLeft(e, x);
			Canvas.SetTop(e, y);
			board.Children.Add(e);
		}
		System.Windows.Media.Brush RarityColor(string key)
		{
			switch (key)
			{
			case "moonkoi":
				return Tone(165, 94, 24);
			case "bluefish":
			case "glassfish":
				return Tone(127, 58, 162);
			case "koi":
			case "trout":
				return Tone(42, 101, 160);
			default:
				return ink;
			}
		}
		void Refresh()
		{
			wallet.Text = pond.Coins.ToString(CultureInfo.InvariantCulture);
			SelectBait();
			DateTimeOffset now = DateTimeOffset.Now;
			if (!pond.Ready)
			{
				toast.Visibility = Visibility.Visible;
				note.Text = "鱼塘存档打不开，原数据未改。";
			}
			for (int i = 0; i < spots.Length; i++)
			{
				PondCast activeLine = pond.ActiveLine;
				PondSpecies pondSpecies = DoulongPondCore.Kind(activeLine?.Fish);
				bool flag = (object)activeLine != null && now >= DoulongPondCore.HookReady(activeLine);
				if (cached[i] != null)
				{
					PondCast pondCast = prior[i];
					if ((object)pondCast != null && activeLine != pondCast)
					{
						if (missed[i])
						{
							Fx(i, 8, "\ud83d\udca6", "鱼跑掉了");
						}
						else
						{
							PondSpecies pondSpecies2 = DoulongPondCore.Kind(pondCast.Fish);
							if ((object)pondSpecies2 != null)
							{
								Fx(i, pondSpecies2.Sprite + 1, pondSpecies2.Glyph, "＋1");
							}
						}
					}
				}
				missed[i] = false;
				prior[i] = activeLine;
				string text = (((object)activeLine == null) ? "empty" : (activeLine.Fish + (flag ? "/bite" : "/cast")));
				if (cached[i] != text)
				{
					cached[i] = text;
				}
				meters[i].Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
				if (flag && (object)pondSpecies != null)
				{
					double num6 = DoulongPondCore.WindowStart(activeLine.Fish);
					double num7 = DoulongPondCore.WindowEnd(activeLine.Fish);
					Canvas.SetLeft(baselines[i], 5.0 + 112.0 * num6);
					baselines[i].Width = 112.0 * (num7 - num6);
					baselines[i].Background = (pondSpecies.Rare ? Tone(250, 199, 91) : Tone(154, 233, 164));
				}
				AutomationProperties.SetHelpText(tiles[i], ((object)activeLine == null) ? "点击抛竿，消耗所选鱼饵" : (flag ? "咬钩了，指针进入色带时点击收竿" : "鱼影正在靠近"));
			}
			if (warehouse != null && warehouse.Visibility == Visibility.Visible)
			{
				RefreshWarehouse();
			}
		}
		void RefreshWarehouse()
		{
			PondSpecies[] array = DoulongPondCore.Species.Where((PondSpecies pondSpecies2) => pond.FishCount(pondSpecies2.Key) > 0).ToArray();
			if (looking == null || !array.Any((PondSpecies pondSpecies2) => pondSpecies2.Key == looking))
			{
				looking = array.FirstOrDefault()?.Key;
			}
			string text = string.Join("|", array.Select((PondSpecies pondSpecies2) => pondSpecies2.Key + ":" + pond.FishCount(pondSpecies2.Key))) + "@" + looking;
			if (text != drawnSummary)
			{
				drawnSummary = text;
				double verticalOffset = fishShelf.VerticalOffset;
				collection.Children.Clear();
				WarehouseReturnOffset(fishShelf, verticalOffset);
				if (array.Length == 0)
				{
					collection.Children.Add(Text("还没有鱼"));
					collection.Children.Add(Text("钓到的鱼会存这里。", 12));
				}
				PondSpecies[] array2 = array;
				foreach (PondSpecies species in array2)
				{
					DockPanel dockPanel2 = new DockPanel();
					FrameworkElement element5 = Icon(species.Sprite + 1, 38.0, 36.0, species.Glyph, 24);
					DockPanel.SetDock(element5, Dock.Left);
					dockPanel2.Children.Add(element5);
					StackPanel stackPanel7 = new StackPanel
					{
						Children = { (UIElement)Text($"{species.Name} ×{pond.FishCount(species.Key)}", 14) }
					};
					TextBlock textBlock2 = Text(DoulongPondCore.Rarity(species.Key), 11);
					textBlock2.Foreground = RarityColor(species.Key);
					stackPanel7.Children.Add(textBlock2);
					dockPanel2.Children.Add(stackPanel7);
					System.Windows.Controls.Button button4 = new System.Windows.Controls.Button
					{
						Template = skin,
						Content = dockPanel2,
						Foreground = ink,
						Background = ((species.Key == looking) ? paper : soft),
						BorderBrush = edge,
						Padding = new Thickness(4.0, 2.0, 8.0, 2.0),
						Margin = new Thickness(0.0, 0.0, 0.0, 5.0)
					};
					button4.Click += delegate
					{
						looking = species.Key;
						warehouseNote.Text = "";
						inspectedCount = -1;
						RefreshWarehouse();
					};
					collection.Children.Add(button4);
				}
				inspectedCount = -1;
			}
			PondSpecies pondSpecies = DoulongPondCore.Kind(looking);
			int num7 = (((object)pondSpecies != null) ? pond.FishCount(pondSpecies.Key) : 0);
			if (inspectedCount != num7 || inspectedGold != pond.Coins)
			{
				inspectedCount = num7;
				inspectedGold = pond.Coins;
				portrait.Children.Clear();
				if ((object)pondSpecies == null)
				{
					portrait.Children.Add(Icon(7, 115.0, 91.0, "\ud83e\uddfa", 54));
					fishTitle.Text = "鱼篓还是空的";
					badge.Text = "";
					estimate.Text = "到鱼塘抛一竿吧。";
					sale.Visibility = Visibility.Collapsed;
				}
				else
				{
					portrait.Children.Add(Icon(pondSpecies.Sprite + 1, 145.0, 92.0, pondSpecies.Glyph, 63));
					fishTitle.Text = pondSpecies.Name;
					badge.Text = "◆ " + DoulongPondCore.Rarity(pondSpecies.Key);
					badge.Foreground = RarityColor(pondSpecies.Key);
					estimate.Text = $"库存 ×{num7}   ·   售价 {pondSpecies.Reward} 金币／条";
					sale.Visibility = Visibility.Visible;
					sale.Content = $"卖出 1 条  ＋{pondSpecies.Reward}";
					sale.IsEnabled = pond.Ready && num7 > 0 && pond.Coins <= 1000000 - pondSpecies.Reward;
				}
			}
		}
		void SelectBait()
		{
			for (int i = 0; i < 3; i++)
			{
				string key = DoulongPondCore.Baits[i].Key;
				choices[i].Background = ((key == picked) ? soft : paper);
				if (choices[i].Content is StackPanel stackPanel7 && stackPanel7.Children[1] is TextBlock textBlock2)
				{
					TextBlock textBlock3 = textBlock2;
					textBlock3.Text = $"{(string?)(i switch
					{
						0 => "普通", 
						1 => "进阶", 
						_ => "高级", 
					})}饵 ×{FarmCore().SupplyCount(key)}";
				}
			}
		}
		TextBlock Text(string text, int font = 13)
		{
			return new TextBlock
			{
				Text = text,
				Foreground = ink,
				FontSize = font,
				FontWeight = FontWeights.SemiBold,
				VerticalAlignment = VerticalAlignment.Center
			};
		}
	}

	private void AddFarmChips(System.Windows.Controls.MenuItem entry)
	{
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "农场…"
		};
		menuItem.Click += delegate
		{
			OpenDoulongFarm();
		};
		entry.Items.Add(menuItem);
		_farmComeBack = new System.Windows.Controls.MenuItem
		{
			Header = "叫豆龙回桌面",
			IsEnabled = false
		};
		_farmComeBack.Click += delegate
		{
			long tickCount = Environment.TickCount64;
			ReturnFromFarm(tickCount);
			ReturnFromPond(tickCount);
		};
		entry.Items.Add(_farmComeBack);
		_farmClock.Tick += delegate
		{
			UpdateProactiveEvents();
		};
		base.ContentRendered += delegate
		{
			_farmClock.Start();
			if (StartFarmProbe)
			{
				DispatcherTimer start = new DispatcherTimer(DispatcherPriority.Background)
				{
					Interval = TimeSpan.FromSeconds(3L)
				};
				long deadline = Environment.TickCount64 + 90000;
				start.Tick += delegate
				{
					if (Environment.TickCount64 >= deadline || !GamePlanBridgeAvailable)
					{
						start.Stop();
					}
					else if (!FarmBusy(manual: true))
					{
						start.Stop();
						AskFarmAgent(manual: true);
					}
				};
				start.Start();
			}
		};
		base.Closed += delegate
		{
			_farmClock.Stop();
			_farmLife.Cancel();
		};
	}

	private bool FarmBusy(bool manual)
	{
		if (IsDailyActivityPlaying)
		{
			return true;
		}
		if (_desktopToyActive != null)
		{
			return true;
		}
		if (!BowlEatingActive && !ActivityAway && !_pondVisitPending && !_farmVisitPending && !NestActive && !_dragging && _play == Game.None && !_menu.IsOpen && _thinkingToken == 0 && !(_state == "dizzy") && _chatterRun == null)
		{
			Window chatPanel = _chatPanel;
			if (chatPanel == null || !chatPanel.IsVisible)
			{
				Window sizeDialog = _sizeDialog;
				if (sizeDialog == null || !sizeDialog.IsVisible)
				{
					Window chanceDialog = _chanceDialog;
					if (chanceDialog == null || !chanceDialog.IsVisible)
					{
						if (!manual)
						{
							return _notebook?.IsVisible ?? false;
						}
						return false;
					}
				}
			}
		}
		return true;
	}

	private async void AskFarmAgent(bool manual, bool asChatter = false)
	{
		int eventRevision = _activeEventRevision;
		int manualTravelSupersessionRevision = _manualTravelOutingRevision;
		if (NestActive || (!manual && !CanDoAutomaticGame()))
		{
			return;
		}
		if (!CanReceivePlan())
		{
			if (manual)
			{
				AppendPersistentBubble("先打开对话同步，我才能从这里接到农活。");
			}
		}
		else
		{
			if ((!manual && !PondHours(DateTime.Now.TimeOfDay)) || FarmBusy(manual))
			{
				return;
			}
			JsonElement farm = JsonSerializer.SerializeToElement(GetDoulongFarmPlan());
			JsonElement actions;
			bool flag = !farm.TryGetProperty("actions", out actions) || actions.ValueKind != JsonValueKind.Array;
			if (!flag)
			{
				int arrayLength = actions.GetArrayLength();
				flag = ((arrayLength < 1 || arrayLength > 20) ? true : false);
			}
			if (!flag)
			{
				_farmVisitPending = true;
				string snapshot = null;
				string plan = null;
				try
				{
					DateTimeOffset date = DateTimeOffset.UtcNow;
					DirectoryInfo dir = Directory.CreateDirectory(FarmOutbox);
					if ((dir.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None || dir.Parent == null || (dir.Parent.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
					{
						return;
					}
					CleanupOldFarmOutbox(dir, date.UtcDateTime);
					Guid id = Guid.NewGuid();
					string text = id.ToString("N");
					string text2 = System.IO.Path.Combine(dir.FullName, text + ".json");
					plan = System.IO.Path.Combine(dir.FullName, text + ".plan");
					using (FileStream fileStream = new FileStream(text2, FileMode.CreateNew, FileAccess.Write, FileShare.None))
					{
						snapshot = text2;
						JsonSerializer.Serialize(fileStream, new
						{
							id = id,
							requestedUtc = date,
							origin = (asChatter ? "chatter" : "farm"),
							farm = farm
						});
						fileStream.Flush(flushToDisk: true);
					}
					using (CancellationTokenSource wait = CancellationTokenSource.CreateLinkedTokenSource(_farmLife.Token))
					{
						wait.CancelAfter(TimeSpan.FromSeconds(145L));
						using HttpResponseMessage sent = await ChatSubmit(_chatAccess, id, "@doulong/farm/v1:" + text, wait.Token);
						if (!sent.IsSuccessStatusCode)
						{
							if (manual)
							{
								AppendPersistentBubble("这次没收到下地指令，你还是可以自己进农场。");
							}
							return;
						}
						while (CanReceivePlan() && (!asChatter || (_chatterToggle?.IsChecked ?? false)))
						{
							await Task.Delay(1000, wait.Token);
							if (!CanReceivePlan())
							{
								break;
							}
							if (asChatter)
							{
								System.Windows.Controls.MenuItem chatterToggle = _chatterToggle;
								if (chatterToggle == null || !chatterToggle.IsChecked)
								{
									break;
								}
							}
							FileInfo fileInfo = new FileInfo(plan);
							if (!fileInfo.Exists)
							{
								continue;
							}
							long length = fileInfo.Length;
							if (((length < 20 || length > 1024) ? true : false) || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None || fileInfo.LastWriteTimeUtc < date.UtcDateTime.AddSeconds(-4.0))
							{
								return;
							}
							using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(plan));
							JsonElement rootElement = jsonDocument.RootElement;
							if (!ReadFarmVisit(rootElement, id, actions, out FarmVisitStep[] steps) || (!manual && !CanDoAutomaticGame()) || _desktopToyActive != null || BowlEatingActive || !CanReceivePlan() || PondAway || _pondVisitPending || NestActive || _play != Game.None || _dragging || _thinkingToken != 0 || (_chatPanel?.IsVisible ?? false))
							{
								return;
							}
							object obj;
							if (asChatter && rootElement.TryGetProperty("line", out var value) && value.ValueKind == JsonValueKind.String)
							{
								string text3 = value.GetString();
								if (text3 != null)
								{
									int length2 = text3.Length;
									if (length2 > 0 && length2 <= 96)
									{
										obj = text3;
										goto IL_0640;
									}
								}
							}
							obj = null;
							goto IL_0640;
							IL_0640:
							string words = (string)obj;
							BeginFarmVisit(steps, manual, asChatter, dir.FullName, id, words, Environment.TickCount64);
							return;
						}
					}
					return;
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException || ex is OperationCanceledException || ex is HttpRequestException) ? 1 : 0) != 0)
				{
					if (manual && !_farmLife.IsCancellationRequested && CanReceivePlan())
					{
						AppendPersistentBubble("这次没收到下地指令；你仍可以进农场。");
					}
					return;
				}
				finally
				{
					DeleteFarmHandoff(snapshot);
					DeleteFarmHandoff(plan);
					_farmVisitPending = false;
				}
			}
			if (manual)
			{
				AppendPersistentBubble("田里现在没有要做的活，等作物再长一会儿。");
			}
		}
		bool CanReceivePlan()
		{
			if (!TravelActive && manualTravelSupersessionRevision == _manualTravelOutingRevision)
			{
				if (VisitPlanAvailable())
				{
					if (!manual)
					{
						return IsCurrentProactiveEvent(eventRevision);
					}
					return true;
				}
				return false;
			}
			return false;
		}
	}

	private static bool ReadFarmVisit(JsonElement doc, Guid id, JsonElement offers, out FarmVisitStep[] steps)
	{
		steps = Array.Empty<FarmVisitStep>();
		if (doc.ValueKind != JsonValueKind.Object || !doc.TryGetProperty("id", out var value) || value.ValueKind != JsonValueKind.String || !value.TryGetGuid(out var value2) || value2 != id || offers.ValueKind != JsonValueKind.Array)
		{
			return false;
		}
		List<FarmVisitStep> found = new List<FarmVisitStep>(4);
		HashSet<int> seen = new HashSet<int>();
		if (doc.TryGetProperty("steps", out var value3))
		{
			bool flag = value3.ValueKind != JsonValueKind.Array;
			if (!flag)
			{
				int arrayLength = value3.GetArrayLength();
				flag = ((arrayLength < 1 || arrayLength > 5) ? true : false);
			}
			if (flag || doc.TryGetProperty("operation", out var value4) || doc.TryGetProperty("plot", out value4) || doc.TryGetProperty("crop", out value4))
			{
				return false;
			}
			foreach (JsonElement item in value3.EnumerateArray())
			{
				if (!ReadStep(item))
				{
					return false;
				}
			}
		}
		else if (!ReadStep(doc))
		{
			return false;
		}
		steps = found.OrderBy(delegate(FarmVisitStep s)
		{
			string operation = s.Operation;
			if (operation == "harvest")
			{
				return 0;
			}
			return (operation == "water") ? 1 : 2;
		}).ToArray();
		return true;
		bool ReadStep(JsonElement piece)
		{
			JsonElement value5 = default(JsonElement);
			bool flag2 = piece.ValueKind != JsonValueKind.Object || !piece.TryGetProperty("operation", out value5) || value5.ValueKind != JsonValueKind.String;
			if (!flag2)
			{
				bool flag3;
				switch (value5.GetString())
				{
				case "plant":
				case "water":
				case "harvest":
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag2 = !flag3;
			}
			int i = 0;
			JsonElement value6;
			bool flag4 = flag2 || !piece.TryGetProperty("plot", out value6) || value6.ValueKind != JsonValueKind.Number || !value6.TryGetInt32(out i);
			if (!flag4)
			{
				flag4 = ((i < 0 || i > 4) ? true : false);
			}
			if (!flag4 && piece.TryGetProperty("crop", out var value7) && value7.ValueKind == JsonValueKind.String)
			{
				string crop = value7.GetString();
				if (crop != null)
				{
					int length = crop.Length;
					if (length > 0 && length < 20 && seen.Add(i))
					{
						string operation = value5.GetString();
						if (!offers.EnumerateArray().Any((JsonElement item) => item.GetProperty("operation").GetString() == operation && item.GetProperty("plot").GetInt32() == i && item.GetProperty("crop").GetString() == crop))
						{
							return false;
						}
						found.Add(new FarmVisitStep(operation, i, crop));
						return true;
					}
				}
			}
			return false;
		}
	}

	private void BeginFarmVisit(FarmVisitStep[] steps, bool manual, bool chatter, string dir, Guid id, string? words, long now)
	{
		if (!TravelActive && steps.Length != 0 && !FarmAway)
		{
			_farmAttempted.Clear();
			_farmSteps.Clear();
			foreach (FarmVisitStep item in steps)
			{
				_farmSteps.Enqueue(item);
			}
			_farmVisitManual = manual;
			_farmVisitAsChatter = chatter;
			_farmStepsApplied = 0;
			_farmScenePlot = -1;
			_farmBatchId = id;
			_farmBatchDirectory = dir;
			_farmBatchLine = words;
			BeginFarmStep(now);
			DepartForFarm(now, _farmSceneOperation);
		}
	}

	internal static FarmAction? NextFarmTask(DoulongFarmCore farm, DateTimeOffset wall, HashSet<(string Operation, int Plot)> attempted)
	{
		return (from a in farm.Allowed(wall)
			where !attempted.Contains((a.Operation, a.Plot))
			select a).OrderBy(delegate(FarmAction a)
		{
			string operation = a.Operation;
			if (operation == "harvest")
			{
				return 0;
			}
			return (operation == "water") ? 1 : 2;
		}).ThenBy((FarmAction a) => farm.State.Plots.Count((FarmPlot p) => p?.Key == a.Crop)).ThenBy((FarmAction a) => a.Plot)
			.FirstOrDefault();
	}

	private void BeginFarmStep(long now, bool finishing = false)
	{
		DateTimeOffset now2 = DateTimeOffset.Now;
		FarmVisitStep? farmVisitStep = null;
		if (!finishing)
		{
			while (true)
			{
				if (!_farmSteps.TryDequeue(out var planned))
				{
					break;
				}
				if (FarmCore().Allowed(now2).Any((FarmAction a) => a.Operation == planned.Operation && a.Plot == planned.Plot && a.Crop == planned.Crop) && !_farmAttempted.Contains((planned.Operation, planned.Plot)))
				{
					farmVisitStep = planned;
					break;
				}
			}
			if (!farmVisitStep.HasValue)
			{
				FarmAction farmAction = NextFarmTask(FarmCore(), now2, _farmAttempted);
				if ((object)farmAction != null)
				{
					farmVisitStep = new FarmVisitStep(farmAction.Operation, farmAction.Plot, farmAction.Crop);
				}
			}
		}
		if (farmVisitStep.HasValue)
		{
			FarmVisitStep valueOrDefault = farmVisitStep.GetValueOrDefault();
			_farmAttempted.Add((valueOrDefault.Operation, valueOrDefault.Plot));
			_farmCurrentStep = valueOrDefault;
			_farmSceneFromPlot = _farmScenePlot;
			_farmScenePlot = valueOrDefault.Plot;
			_farmSceneOperation = valueOrDefault.Operation;
			_farmSceneAt = now;
			_farmSceneAppliedAt = -1L;
			_farmSceneTravelMs = ((_farmSceneFromPlot < 0) ? 2600 : 1750);
			if (FarmAway)
			{
				_farmSign = ComposeFarmSign(valueOrDefault.Operation);
				SetRenderedFrame(_farmSign.Value);
			}
		}
		else
		{
			_farmCurrentStep = null;
			_farmBackAt = now + 2600;
			if (_farmVisitManual && _farmStepsApplied == 0)
			{
				AppendPersistentBubble("田里的情况变了，这趟没有重复动手。");
			}
		}
	}

	private void AdvanceFarmVisit(long now)
	{
		FarmVisitStep? farmCurrentStep = _farmCurrentStep;
		if (!farmCurrentStep.HasValue)
		{
			return;
		}
		FarmVisitStep valueOrDefault = farmCurrentStep.GetValueOrDefault();
		if (_farmSceneAppliedAt >= 0)
		{
			if (now - _farmSceneAppliedAt >= 7000)
			{
				BeginFarmStep(now);
			}
			return;
		}
		if (now - _farmSceneAt < _farmSceneTravelMs)
		{
			return;
		}
		if (GamePlanBridgeAvailable)
		{
			if (_farmVisitAsChatter)
			{
				System.Windows.Controls.MenuItem chatterToggle = _chatterToggle;
				if (chatterToggle == null || !chatterToggle.IsChecked)
				{
					goto IL_01ac;
				}
			}
			if ((_farmVisitManual || CanDoAutomaticGame()) && !BowlEatingActive && !NestActive && _play == Game.None && !_dragging && _thinkingToken == 0)
			{
				Window chatPanel = _chatPanel;
				if (chatPanel == null || !chatPanel.IsVisible)
				{
					if (!ApplyDoulongFarmPlan(valueOrDefault.Operation, valueOrDefault.Plot, valueOrDefault.Crop, out string _))
					{
						BeginFarmStep(now);
						return;
					}
					_farmSceneAppliedAt = now;
					SpendChoreNeeds();
					if (++_farmStepsApplied != 1 || !_farmVisitAsChatter)
					{
						return;
					}
					System.Windows.Controls.MenuItem chatterToggle2 = _chatterToggle;
					if (chatterToggle2 == null || !chatterToggle2.IsChecked)
					{
						return;
					}
					string farmBatchDirectory = _farmBatchDirectory;
					if (farmBatchDirectory != null)
					{
						string farmBatchLine = _farmBatchLine;
						if (farmBatchLine != null)
						{
							AppendPersistentBubble(farmBatchLine);
							WriteFarmChatterDone(farmBatchDirectory, _farmBatchId, valueOrDefault.Operation, valueOrDefault.Plot);
						}
					}
					return;
				}
			}
		}
		goto IL_01ac;
		IL_01ac:
		_farmSteps.Clear();
		BeginFarmStep(now, finishing: true);
	}

	private static void WriteFarmChatterDone(string folder, Guid id, string operation, int plot)
	{
		string text = null;
		try
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(folder);
			if (directoryInfo.Exists && (directoryInfo.Attributes & FileAttributes.ReparsePoint) == 0 && directoryInfo.Parent != null && (directoryInfo.Parent.Attributes & FileAttributes.ReparsePoint) == 0)
			{
				string text2 = id.ToString("N");
				string destFileName = System.IO.Path.Combine(folder, text2 + ".done");
				text = System.IO.Path.Combine(folder, text2 + ".done.tmp");
				using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					JsonSerializer.Serialize(fileStream, new
					{
						id = id,
						operation = operation,
						plot = plot,
						applied = true
					});
					fileStream.Flush(flushToDisk: true);
				}
				File.Move(text, destFileName, overwrite: false);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			DeleteFarmHandoff(text);
		}
	}

	private static void DeleteFarmHandoff(string? path)
	{
		if (path == null)
		{
			return;
		}
		try
		{
			if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
			{
				File.Delete(path);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	private static void CleanupOldFarmOutbox(DirectoryInfo dir, DateTime now)
	{
		foreach (FileInfo item in dir.EnumerateFiles("*", SearchOption.TopDirectoryOnly))
		{
			bool flag;
			switch (item.Extension)
			{
			case ".json":
			case ".plan":
			case ".done":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag && Guid.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(item.Name), "N", out var _) && (item.Attributes & FileAttributes.ReparsePoint) == 0 && !(now - item.LastWriteTimeUtc < TimeSpan.FromMinutes(8L)))
			{
				DeleteFarmHandoff(item.FullName);
			}
		}
	}

	private void DepartForFarm(long now, string operation)
	{
		WakeNest(now);
		EndRoam(now);
		_farmAway = true;
		_farmBackAt = long.MaxValue;
		_farmSign = ComposeFarmSign(operation);
		SetRenderedFrame(_farmSign.Value);
		AutomationProperties.SetName(_pet, "豆龙去了农场");
		if (_farmComeBack != null)
		{
			_farmComeBack.IsEnabled = true;
		}
		QueueBubblePosition();
	}

	private void ReturnFromFarm(long now)
	{
		if (_farmAway)
		{
			EndFarmSignPress(mayOpen: false);
			_farmAway = false;
			_farmSign = null;
			_farmScenePlot = -1;
			_farmSceneFromPlot = -1;
			_farmSceneOperation = "";
			_farmSceneAppliedAt = -1L;
			_farmSteps.Clear();
			_farmCurrentStep = null;
			_farmBatchDirectory = null;
			_farmBatchLine = null;
			if (_farmComeBack != null)
			{
				_farmComeBack.IsEnabled = false;
			}
			AutomationProperties.SetName(_pet, "豆龙");
			SetState("idle", now);
			_nextRoam = now + 10000;
			QueueBubblePosition();
		}
	}

	private bool UpdateFarmPresence(long now)
	{
		if (!_farmAway)
		{
			return false;
		}
		AdvanceFarmVisit(now);
		if (now >= _farmBackAt && !_signPress)
		{
			ReturnFromFarm(now);
			return false;
		}
		Frame? farmSign = _farmSign;
		if (farmSign.HasValue)
		{
			Frame valueOrDefault = farmSign.GetValueOrDefault();
			farmSign = _renderedFrame;
			if (!farmSign.HasValue || farmSign.GetValueOrDefault().Bitmap != valueOrDefault.Bitmap)
			{
				SetRenderedFrame(valueOrDefault);
			}
		}
		if (now >= _nextAnchorCheck)
		{
			_nextAnchorCheck = now + 800;
			ClampToScreen();
		}
		return true;
	}

	private bool HandleFarmSignClick(MouseButtonEventArgs e)
	{
		if (!ActivityAway)
		{
			return false;
		}
		e.Handled = true;
		if (!TryGetPetRect(out var rect) || !_pet.CaptureMouse())
		{
			return true;
		}
		_signStart = System.Windows.Forms.Cursor.Position;
		_signOffset = Math.Clamp(_signStart.X - rect.Left, 0, rect.Width - 1);
		_signPress = true;
		_signDragging = false;
		return true;
	}

	private bool HandleFarmSignMove(System.Windows.Input.MouseEventArgs e)
	{
		if (!ActivityAway)
		{
			return false;
		}
		if (!_signPress)
		{
			return true;
		}
		if (e.LeftButton != MouseButtonState.Pressed)
		{
			EndFarmSignPress(mayOpen: false);
			return true;
		}
		MoveHeldFarmSign(System.Windows.Forms.Cursor.Position);
		e.Handled = true;
		return true;
	}

	private bool HandleFarmSignRelease(MouseButtonEventArgs e)
	{
		if (!ActivityAway)
		{
			return false;
		}
		if (_signPress)
		{
			MoveHeldFarmSign(System.Windows.Forms.Cursor.Position);
		}
		EndFarmSignPress(mayOpen: true);
		e.Handled = true;
		return true;
	}

	private void MoveHeldFarmSign(System.Drawing.Point point)
	{
		if (!_signPress || !TryGetPetRect(out var rect))
		{
			return;
		}
		System.Drawing.Size dragSize = SystemInformation.DragSize;
		if (_signDragging || NestIsDrag(_signStart, point, dragSize.Width / 2, dragSize.Height / 2))
		{
			_signDragging = true;
			Screen screen = Screen.FromPoint(point);
			int? lane = GetLane(screen, rect.Width, rect.Height);
			if (lane.HasValue)
			{
				int valueOrDefault = lane.GetValueOrDefault();
				WorkArea work = AsWorkArea(screen.WorkingArea);
				MoveNative(TaskbarLane.DragX(work, point.X, _signOffset, rect.Width), valueOrDefault);
			}
		}
	}

	private void EndFarmSignPress(bool mayOpen)
	{
		if (_signPress)
		{
			bool signDragging = _signDragging;
			_signPress = false;
			_signDragging = false;
			if (_pet.IsMouseCaptured)
			{
				_pet.ReleaseMouseCapture();
			}
			if (!signDragging && mayOpen && ActivityAway)
			{
				_menu.PlacementTarget = _pet;
				_menu.Placement = PlacementMode.MousePoint;
				_menu.IsOpen = true;
			}
		}
	}

	private static Frame ComposeFarmSign(string operation, bool pond = false, string? travelDestination = null)
	{
		DrawingVisual drawingVisual = new DrawingVisual();
		DrawingContext d = drawingVisual.RenderOpen();
		try
		{
			System.Windows.Rect rectangle = new System.Windows.Rect(0.0, 0.0, 420.0, 225.0);
			BitmapSource bitmapSource = null;
			try
			{
				string path = System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "ui", "Doulong-Farm-Wood-Sign-Real.png");
				if (File.Exists(path))
				{
					using FileStream bitmapStream = File.OpenRead(path);
					bitmapSource = BitmapDecoder.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is FileFormatException) ? 1 : 0) != 0)
			{
			}
			if (bitmapSource != null)
			{
				d.DrawImage(bitmapSource, rectangle);
			}
			else
			{
				d.DrawRoundedRectangle(Tone(202, 137, 86), null, new System.Windows.Rect(198.0, 146.0, 24.0, 65.0), 8.0, 8.0);
				d.DrawRoundedRectangle(Tone(249, 209, 156), new System.Windows.Media.Pen(Tone(120, 73, 49), 4.0), new System.Windows.Rect(16.0, 35.0, 388.0, 133.0), 28.0, 28.0);
			}
			Label((travelDestination != null) ? "豆龙旅行去了" : (pond ? "豆龙在鱼塘" : "豆龙在农场"), 37.0, 49.0);
			Label((travelDestination != null) ? travelDestination : (pond ? ((operation == "cast") ? "抛竿中" : "收线中") : ((operation == "plant") ? "播种中" : ((operation == "water") ? "浇水中" : "收成中"))), 25.0, 96.0);
		}
		finally
		{
			if (d != null)
			{
				((IDisposable)d).Dispose();
			}
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(420, 225, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		int num = AlphaBottom(renderTargetBitmap);
		double num2 = Math.Min(19.0 / 21.0, 405.0 / (double)Math.Max(1, num));
		DrawingVisual drawingVisual2 = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual2.RenderOpen())
		{
			drawingContext.DrawImage(renderTargetBitmap, new System.Windows.Rect((384.0 - 420.0 * num2) / 2.0, 405.0 - (double)num * num2, 420.0 * num2, 225.0 * num2));
		}
		RenderTargetBitmap renderTargetBitmap2 = new RenderTargetBitmap(384, 416, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap2.Render(drawingVisual2);
		renderTargetBitmap2.Freeze();
		return new Frame(renderTargetBitmap2, 1000, AlphaBottom(renderTargetBitmap2));
		void Label(string value, double size, double y)
		{
			FormattedText formattedText = new FormattedText(value, CultureInfo.GetCultureInfo("zh-CN"), System.Windows.FlowDirection.LeftToRight, new Typeface(PetFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), size, Tone(83, 41, 37), 1.0);
			d.DrawText(formattedText, new System.Windows.Point((420.0 - formattedText.Width) / 2.0, y));
		}
	}

	private bool TryGetFoodBowlTarget(out System.Drawing.Rectangle bounds)
	{
		bounds = _foodBowlBounds;
		Window foodBowlWindow = _foodBowlWindow;
		if (foodBowlWindow != null && foodBowlWindow.IsVisible && bounds.Width > 0)
		{
			return bounds.Height > 0;
		}
		return false;
	}

	private bool TryConsumeBowlFood()
	{
		DoulongFarmCore doulongFarmCore = FarmCore();
		DoulongBowlServing bowl = doulongFarmCore.State.Bowl;
		if ((object)bowl == null || !bowl.Valid)
		{
			return false;
		}
		KitchenOption kitchenOption = KitchenMenu[bowl.Food];
		DoulongCareSave doulongCareSave = CareClock.State.Change(kitchenOption.Fullness, kitchenOption.Mood);
		if (!doulongFarmCore.SaveBowl(null, 0, doulongCareSave, bowl))
		{
			return false;
		}
		CareClock.State = doulongCareSave;
		RefreshBowlFood();
		_foodPlacementRefresh?.Invoke();
		return true;
	}

	private static bool BowlHit(System.Drawing.Rectangle box, System.Drawing.Point pointer)
	{
		if (box.Width > 0 && box.Height > 0)
		{
			return Math.Pow(((double)pointer.X - ((double)box.Left + (double)box.Width * 0.5)) / ((double)box.Width * 0.38), 2.0) + Math.Pow(((double)pointer.Y - ((double)box.Top + (double)box.Height * 0.54)) / ((double)box.Height * 0.28), 2.0) <= 1.0;
		}
		return false;
	}

	private static BowlPin? ValidBowlPin(BowlPin? p)
	{
		if ((object)p != null && !string.IsNullOrWhiteSpace(p.Screen) && p.Screen.Length <= 128 && !p.Screen.Any(char.IsControl) && double.IsFinite(p.Ratio))
		{
			double ratio = p.Ratio;
			if (ratio >= 0.0 && ratio <= 1.0)
			{
				return p;
			}
		}
		return null;
	}

	private void WriteBowlPin()
	{
		if ((object)ValidBowlPin(_foodBowlPin) == null)
		{
			return;
		}
		string text = null;
		try
		{
			DirectoryInfo directoryInfo = Directory.CreateDirectory(System.IO.Path.GetDirectoryName(BowlPinFile));
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) == 0 && (!File.Exists(BowlPinFile) || (File.GetAttributes(BowlPinFile) & FileAttributes.ReparsePoint) == 0))
			{
				text = System.IO.Path.Combine(directoryInfo.FullName, Guid.NewGuid().ToString("N") + ".bowl.tmp");
				using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					JsonSerializer.Serialize(fileStream, _foodBowlPin);
					fileStream.Flush(flushToDisk: true);
				}
				File.Move(text, BowlPinFile, overwrite: true);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			if (text != null)
			{
				try
				{
					File.Delete(text);
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
	}

	private void ConfigureFoodBowl()
	{
		try
		{
			FileInfo fileInfo = new FileInfo(BowlPinFile);
			if (fileInfo.Exists && fileInfo.Length < 512 && (fileInfo.Attributes & FileAttributes.ReparsePoint) == 0)
			{
				_foodBowlPin = ValidBowlPin(JsonSerializer.Deserialize<BowlPin>(File.ReadAllText(fileInfo.FullName)));
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
		_foodBowlClock.Tick += delegate
		{
			UpdateFoodBowl();
		};
		_foodCursorClock.Tick += delegate
		{
			UpdateFoodCursor();
		};
		base.ContentRendered += delegate
		{
			_foodBowlClock.Start();
			base.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(UpdateFoodBowl));
		};
		base.Closed += delegate
		{
			_foodBowlClock.Stop();
			StopFoodCursor();
			StopMilkPour();
			_foodBowlWindow?.Close();
		};
	}

	private static Window BowlOverlay(string title, double w, double h, UIElement child, bool passthrough)
	{
		Window win = new Window
		{
			Title = title,
			Width = w,
			Height = h,
			Left = -10000.0,
			Top = -10000.0,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Background = System.Windows.Media.Brushes.Transparent,
			AllowsTransparency = true,
			ShowActivated = false,
			ShowInTaskbar = false,
			Topmost = true,
			Focusable = false,
			Content = child
		};
		win.SourceInitialized += delegate
		{
			nint handle = new WindowInteropHelper(win).Handle;
			PlaySetWindowLong(handle, -20, PlayGetWindowLong(handle, -20) | 0x8000080 | (passthrough ? 32 : 0));
		};
		return win;
	}

	private FrameworkElement FoodGlyph(int i, double size)
	{
		if (_bowlIcons == null)
		{
			_bowlIcons = ReadKitchenIcons();
		}
		BitmapSource bitmapSource = _bowlIcons[i] ?? KitchenImage(KitchenMenu[i].Art);
		if (bitmapSource == null)
		{
			return new TextBlock
			{
				Text = KitchenMenu[i].Emoji,
				FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji"),
				Width = size,
				Height = size,
				FontSize = size * 0.61,
				TextAlignment = TextAlignment.Center,
				IsHitTestVisible = false
			};
		}
		return new System.Windows.Controls.Image
		{
			Source = bitmapSource,
			Width = size,
			Height = size,
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false
		};
	}

	private void CreateFoodBowl()
	{
		Grid contents = new Grid
		{
			ClipToBounds = true,
			Background = System.Windows.Media.Brushes.Transparent
		};
		_foodBowlPlate = contents;
		BitmapSource bitmapSource = KitchenImage("Doulong-Food-Bowl.png");
		TranslateTransform shift;
		System.Windows.Controls.Image image;
		if (bitmapSource != null)
		{
			shift = new TranslateTransform();
			image = new System.Windows.Controls.Image
			{
				Source = bitmapSource,
				Stretch = Stretch.Uniform,
				RenderTransform = shift,
				IsHitTestVisible = false
			};
			try
			{
				image.SizeChanged += delegate
				{
					AlignImage();
				};
			}
			catch (InvalidDataException)
			{
			}
			_foodBowlImage = image;
			_foodBowlEmpty = bitmapSource;
			_foodBowlMeals = ReadDishSprites();
			contents.Children.Add(image);
		}
		else
		{
			Canvas canvas = new Canvas
			{
				Width = 108.0,
				Height = 66.0,
				IsHitTestVisible = false
			};
			SolidColorBrush stroke = Tone(120, 74, 150);
			canvas.Children.Add(new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M8 28 L17 54 Q23 65 54 65 Q85 65 91 54 L100 28 Z"),
				Fill = Tone(223, 176, 250),
				Stroke = stroke,
				StrokeThickness = 2.0
			});
			canvas.Children.Add(new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M8 28 C8 11 100 11 100 28 C100 45 8 45 8 28Z"),
				Fill = Tone(252, 236, byte.MaxValue),
				Stroke = stroke,
				StrokeThickness = 2.0
			});
			canvas.Children.Add(new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M49 48 Q52 44 55 48 Q58 44 61 48 Q61 53 55 56 Q49 53 49 48Z"),
				Fill = Tone(238, 115, 176)
			});
			contents.Children.Add(new Viewbox
			{
				Child = canvas,
				Stretch = Stretch.Uniform,
				IsHitTestVisible = false
			});
		}
		_foodBowlHighlight = new Border
		{
			Width = 59.0,
			Height = 25.0,
			CornerRadius = new CornerRadius(13.0),
			BorderThickness = new Thickness(1.5),
			BorderBrush = Tone(251, 242, 191),
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false,
			VerticalAlignment = VerticalAlignment.Center
		};
		contents.Children.Add(_foodBowlHighlight);
		Window win = BowlOverlay("豆龙的饭盆", 76.0, 42.0, contents, passthrough: false);
		_foodBowlWindow = win;
		win.SourceInitialized += delegate
		{
			HwndSource source = HwndSource.FromHwnd(new WindowInteropHelper(win).Handle);
			source?.AddHook(FoodBowlHitTest);
			win.Closed += delegate
			{
				source?.RemoveHook(FoodBowlHitTest);
			};
		};
		win.PreviewMouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (_foodHeld < 0 && !_foodBowlPointerDown)
			{
				_foodDragStart = System.Windows.Forms.Cursor.Position;
				_foodDragOffset = Math.Clamp(_foodDragStart.X - _foodBowlBounds.Left, 0, Math.Max(0, _foodBowlBounds.Width - 1));
				if (contents.CaptureMouse())
				{
					_foodBowlPointerDown = true;
					_foodBowlDragging = false;
					_foodBowlDraft = null;
					e.Handled = true;
				}
			}
		};
		win.PreviewMouseMove += delegate(object _, System.Windows.Input.MouseEventArgs e)
		{
			if (_foodBowlPointerDown)
			{
				if (e.LeftButton != MouseButtonState.Pressed)
				{
					EndBowlDrag(contents, commit: false);
				}
				else
				{
					MoveBowlDrag(System.Windows.Forms.Cursor.Position);
					e.Handled = true;
				}
			}
		};
		win.PreviewMouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			if (_foodBowlPointerDown)
			{
				MoveBowlDrag(System.Windows.Forms.Cursor.Position);
				EndBowlDrag(contents, commit: true);
				e.Handled = true;
			}
		};
		contents.LostMouseCapture += delegate
		{
			EndBowlDrag(contents, commit: false);
		};
		win.Show();
		RefreshBowlFood();
		void AlignImage()
		{
			if (image.Source is BitmapSource bitmapSource2)
			{
				int alphaBottom = AlphaBottom(bitmapSource2);
				double displayHeight = Math.Min(image.ActualHeight, image.ActualWidth * bitmapSource2.Height / bitmapSource2.Width);
				shift.Y = TaskbarLane.FootShift(bitmapSource2.PixelHeight, alphaBottom, displayHeight);
			}
		}
	}

	private nint FoodBowlHitTest(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
	{
		if (msg != 132)
		{
			return IntPtr.Zero;
		}
		nint num = lParam;
		long num2 = ((IntPtr)num).ToInt64();
		System.Drawing.Point pointer = new System.Drawing.Point((short)(num2 & 0xFFFF), (short)((num2 >> 16) & 0xFFFF));
		System.Drawing.Rectangle foodBowlBounds = _foodBowlBounds;
		handled = true;
		if (_foodHeld >= 0)
		{
			if (!BowlHit(foodBowlBounds, pointer))
			{
				return new IntPtr(-1);
			}
			return new IntPtr(1);
		}
		if (foodBowlBounds.Width <= 0 || foodBowlBounds.Height <= 0 || !((double)pointer.X >= (double)foodBowlBounds.Left + (double)foodBowlBounds.Width * 0.07) || !((double)pointer.X <= (double)foodBowlBounds.Right - (double)foodBowlBounds.Width * 0.07) || !((double)pointer.Y >= (double)foodBowlBounds.Top + (double)foodBowlBounds.Height * 0.26) || pointer.Y >= foodBowlBounds.Bottom)
		{
			return new IntPtr(-1);
		}
		return new IntPtr(1);
	}

	private void MoveBowlDrag(System.Drawing.Point p)
	{
		if (!_foodBowlPointerDown || _foodBowlBounds.Width < 1)
		{
			return;
		}
		System.Drawing.Size dragSize = SystemInformation.DragSize;
		if (_foodBowlDragging || Math.Abs(p.X - _foodDragStart.X) >= Math.Max(2, dragSize.Width / 2) || Math.Abs(p.Y - _foodDragStart.Y) >= Math.Max(2, dragSize.Height / 2))
		{
			Screen screen = Screen.FromPoint(p);
			System.Drawing.Rectangle workingArea = screen.WorkingArea;
			if (GetLane(screen, _foodBowlBounds.Width, _foodBowlBounds.Height).HasValue)
			{
				double ratio = Math.Clamp(((double)(p.X - _foodDragOffset) - (double)workingArea.Left) / (double)Math.Max(1, workingArea.Width - _foodBowlBounds.Width), 0.0, 1.0);
				_foodBowlDragging = true;
				_foodBowlDraft = new BowlPin(screen.DeviceName, ratio);
				UpdateFoodBowl();
			}
		}
	}

	private void EndBowlDrag(UIElement target, bool commit)
	{
		if (!_foodBowlPointerDown)
		{
			return;
		}
		if (commit && _foodBowlDragging)
		{
			BowlPin foodBowlDraft = _foodBowlDraft;
			if ((object)foodBowlDraft != null)
			{
				_foodBowlPin = foodBowlDraft;
				WriteBowlPin();
			}
		}
		_foodBowlDragging = (_foodBowlPointerDown = false);
		_foodBowlDraft = null;
		if (target.IsMouseCaptured)
		{
			target.ReleaseMouseCapture();
		}
		UpdateFoodBowl();
	}

	private void UpdateFoodBowl()
	{
		UpdateFoodBowlCore();
		SyncFeederToBowl();
	}

	private void UpdateFoodBowlCore()
	{
		if (WorkShiftOpen)
		{
			return;
		}
		if (GameQuietActive)
		{
			Window? foodBowlWindow = _foodBowlWindow;
			if (foodBowlWindow != null && foodBowlWindow.IsVisible)
			{
				_foodBowlWindow.Hide();
			}
			return;
		}
		if (_foodBowlWindow == null)
		{
			CreateFoodBowl();
		}
		Window foodBowlWindow2 = _foodBowlWindow;
		nint handle = new WindowInteropHelper(foodBowlWindow2).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
		{
			return;
		}
		Screen[] allScreens = Screen.AllScreens;
		if ((object)_foodBowlPin == null)
		{
			System.Drawing.Rectangle rect2;
			Screen screen = (TryGetPetRect(out rect2) ? Screen.FromRectangle(rect2) : Screen.PrimaryScreen);
			if (screen == null)
			{
				return;
			}
			_foodBowlPin = new BowlPin(screen.DeviceName, 0.18);
			WriteBowlPin();
		}
		BowlPin pin = _foodBowlDraft ?? _foodBowlPin;
		Screen screen2 = allScreens.FirstOrDefault((Screen s) => s.DeviceName == pin.Screen) ?? Screen.PrimaryScreen ?? allScreens.FirstOrDefault();
		if (screen2 == null)
		{
			return;
		}
		int num = rect.Right - rect.Left;
		int height = rect.Bottom - rect.Top;
		int? lane = GetLane(screen2, num, height);
		if (lane.HasValue)
		{
			int valueOrDefault = lane.GetValueOrDefault();
			System.Drawing.Rectangle workingArea = screen2.WorkingArea;
			int num2 = workingArea.Left + (int)Math.Round((double)Math.Max(0, workingArea.Width - num) * pin.Ratio);
			System.Drawing.Rectangle rectangle = new System.Drawing.Rectangle(num2, valueOrDefault, num, height);
			if (!foodBowlWindow2.IsVisible)
			{
				foodBowlWindow2.Show();
			}
			if (rectangle != _foodBowlBounds)
			{
				FoodBowlRevision++;
			}
			if (rectangle != _foodBowlBounds || rect.Left != num2 || rect.Top != valueOrDefault || DesktopFixtureAbovePet(handle, _handle))
			{
				SetWindowPos(handle, (_handle == IntPtr.Zero) ? new IntPtr(-1) : _handle, num2, valueOrDefault, 0, 0, 529u);
				_foodBowlBounds = rectangle;
			}
			RefreshBowlFood();
		}
		else
		{
			if (foodBowlWindow2.IsVisible)
			{
				foodBowlWindow2.Hide();
			}
			_foodBowlBounds = default(System.Drawing.Rectangle);
		}
	}

	private static BitmapSource?[] ReadDishSprites()
	{
		BitmapSource[] array = new BitmapSource[4];
		BitmapSource bitmapSource = FarmReadArt("Doulong-Food-Bowl-Meals.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 300 || bitmapSource.PixelHeight < 200)
		{
			return array;
		}
		BitmapSource[] array2 = new BitmapSource[4];
		int num = bitmapSource.PixelWidth / 2;
		int num2 = bitmapSource.PixelHeight / 2;
		int num3 = 0;
		int num4 = 0;
		for (int i = 0; i < array2.Length; i++)
		{
			CroppedBitmap source = new CroppedBitmap(bitmapSource, new Int32Rect(i % 2 * num, i / 2 * num2, num, num2));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
			byte[] array3 = new byte[num * num2 * 4];
			formatConvertedBitmap.CopyPixels(array3, num * 4, 0);
			int num5 = num;
			int num6 = num2;
			int num7 = 0;
			int num8 = 0;
			int num9 = 0;
			for (int j = 0; j < num2; j++)
			{
				for (int k = 0; k < num; k++)
				{
					if (array3[(j * num + k) * 4 + 3] > 80)
					{
						num5 = Math.Min(num5, k);
						num6 = Math.Min(num6, j);
						num7 = Math.Max(num7, k);
						num8 = Math.Max(num8, j);
						num9++;
					}
				}
			}
			if (num5 < 5 || num6 < 5 || num7 >= num - 5 || num8 >= num2 - 5 || num9 < num * num2 / 12)
			{
				return array;
			}
			CroppedBitmap croppedBitmap = new CroppedBitmap(source, new Int32Rect(num5 - 2, num6 - 2, num7 - num5 + 5, num8 - num6 + 5));
			croppedBitmap.Freeze();
			array2[i] = croppedBitmap;
			num3 = Math.Max(num3, croppedBitmap.PixelWidth);
			num4 = Math.Max(num4, croppedBitmap.PixelHeight);
		}
		double num10 = Math.Min(237.0 / (double)num3, 116.0 / (double)num4);
		for (int l = 0; l < array2.Length; l++)
		{
			BitmapSource bitmapSource2 = array2[l];
			if (bitmapSource2 != null)
			{
				double num11 = (double)bitmapSource2.PixelWidth * num10;
				double num12 = (double)bitmapSource2.PixelHeight * num10;
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					drawingContext.DrawImage(bitmapSource2, new System.Windows.Rect((240.0 - num11) / 2.0, 119.0 - num12, num11, num12));
				}
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(240, 120, 96.0, 96.0, PixelFormats.Pbgra32);
				renderTargetBitmap.Render(drawingVisual);
				renderTargetBitmap.Freeze();
				array[l] = renderTargetBitmap;
			}
		}
		return array;
	}

	private void RefreshBowlFood()
	{
		if (_foodBowlPlate == null)
		{
			return;
		}
		DispatcherTimer milkPourClock = _milkPourClock;
		if (milkPourClock != null && milkPourClock.IsEnabled)
		{
			return;
		}
		int num = FarmCore().State.Bowl?.Food ?? (-1);
		if (_foodBowlDraw == num)
		{
			return;
		}
		_foodBowlDraw = num;
		FoodBowlRevision++;
		if (_foodBowlFood != null)
		{
			_foodBowlPlate.Children.Remove(_foodBowlFood);
		}
		_foodBowlFood = null;
		if (_foodBowlImage != null)
		{
			BitmapSource[] foodBowlMeals = _foodBowlMeals;
			BitmapSource bitmapSource = ((foodBowlMeals != null) ? foodBowlMeals[Math.Clamp(num + 1, 0, 3)] : null);
			_foodBowlImage.Source = bitmapSource ?? _foodBowlEmpty;
			if (bitmapSource != null)
			{
				return;
			}
		}
		if (num >= 0 && num < 3)
		{
			FrameworkElement frameworkElement = FoodGlyph(num, 20.0);
			frameworkElement.VerticalAlignment = VerticalAlignment.Top;
			frameworkElement.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			frameworkElement.Margin = new Thickness(0.0, 9.0, 0.0, 0.0);
			_foodBowlFood = frameworkElement;
			_foodBowlPlate.Children.Add(frameworkElement);
		}
	}

	private bool BeginFoodPlacement(int index)
	{
		if (index < 0 || index >= 3 || false || !FoodPlacementAvailable || _foodBowlPointerDown || System.Windows.Forms.Control.MouseButtons != MouseButtons.None)
		{
			return false;
		}
		UpdateFoodBowl();
		if (!TryGetFoodBowlTarget(out var _))
		{
			return false;
		}
		Window window = BowlOverlay("等着放进饭盆", 52.0, 52.0, FoodGlyph(index, 48.0), passthrough: true);
		if (!StartFoodClickShields())
		{
			return false;
		}
		try
		{
			window.Show();
		}
		catch (InvalidOperationException)
		{
			CloseFoodClickShields();
			window.Close();
			return false;
		}
		if (!FarmCore().SaveBowl(null, -KitchenMenu[index].Price, null, null))
		{
			window.Close();
			CloseFoodClickShields();
			return false;
		}
		_foodCursorWindow = window;
		_foodHeld = index;
		_foodCursorClock.Start();
		UpdateFoodCursor();
		return true;
	}

	private void StopFoodCursor()
	{
		_foodCursorClock.Stop();
		_foodHeld = -1;
		CloseFoodClickShields();
		if (_foodBowlHighlight != null)
		{
			_foodBowlHighlight.Visibility = Visibility.Collapsed;
		}
		_foodCursorWindow?.Close();
		_foodCursorWindow = null;
		_foodPlacementRefresh?.Invoke();
	}

	private void UpdateFoodCursor()
	{
		if (_foodHeld < 0 || _foodCursorWindow == null)
		{
			_foodCursorClock.Stop();
			return;
		}
		if (GameQuietActive)
		{
			if (_foodCursorWindow.IsVisible)
			{
				_foodCursorWindow.Hide();
			}
			return;
		}
		if (!_foodCursorWindow.IsVisible)
		{
			if (System.Windows.Forms.Control.MouseButtons != MouseButtons.None || !StartFoodClickShields())
			{
				return;
			}
			_foodCursorWindow.ShowActivated = false;
			_foodCursorWindow.Show();
		}
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		nint handle = new WindowInteropHelper(_foodCursorWindow).Handle;
		if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect))
		{
			int num = position.X - (rect.Right - rect.Left) / 2;
			int num2 = position.Y - (rect.Bottom - rect.Top) / 2;
			if (rect.Left != num || rect.Top != num2)
			{
				SetWindowPos(handle, IntPtr.Zero, num, num2, 0, 0, 21u);
			}
		}
		if (_foodBowlHighlight != null)
		{
			_foodBowlHighlight.Visibility = ((!TryGetFoodBowlTarget(out var bounds) || !BowlHit(bounds, position)) ? Visibility.Collapsed : Visibility.Visible);
		}
	}

	private bool StartFoodClickShields()
	{
		try
		{
			Screen[] allScreens = Screen.AllScreens;
			foreach (Screen obj in allScreens)
			{
				System.Drawing.Rectangle bounds = obj.Bounds;
				if (bounds.Width <= 0 || bounds.Height <= 0)
				{
					continue;
				}
				Grid hit = new Grid
				{
					Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0)),
					Focusable = true,
					Cursor = System.Windows.Input.Cursors.Cross
				};
				Window window = new Window
				{
					Title = "放下食物 · Esc 取消",
					Owner = this,
					Content = hit,
					Width = 100.0,
					Height = 100.0,
					Left = -10000.0,
					Top = -10000.0,
					WindowStartupLocation = WindowStartupLocation.Manual,
					WindowStyle = WindowStyle.None,
					ResizeMode = ResizeMode.NoResize,
					AllowsTransparency = true,
					Background = System.Windows.Media.Brushes.Transparent,
					ShowInTaskbar = false,
					Topmost = true,
					ShowActivated = false
				};
				_foodClickShields.Add(window);
				window.PreviewMouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
				{
					e.Handled = true;
					if (_foodHeld >= 0 && !_foodShieldPress && hit.CaptureMouse())
					{
						_foodShieldPress = true;
					}
				};
				window.PreviewMouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					e.Handled = true;
					if (_foodShieldPress)
					{
						_foodShieldPress = false;
						if (hit.IsMouseCaptured)
						{
							hit.ReleaseMouseCapture();
						}
						if (_foodShieldCancel)
						{
							StopFoodCursor();
						}
						else
						{
							CompleteFoodPlacement(System.Windows.Forms.Cursor.Position);
						}
					}
				};
				window.PreviewMouseRightButtonDown += delegate(object _, MouseButtonEventArgs e)
				{
					e.Handled = true;
				};
				window.PreviewMouseRightButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					e.Handled = true;
					CancelFoodClick();
				};
				window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
				{
					if (e.Key == Key.Escape)
					{
						e.Handled = true;
						CancelFoodClick();
					}
				};
				hit.LostMouseCapture += delegate
				{
					if (_foodShieldPress)
					{
						_foodShieldPress = false;
					}
				};
				window.PreviewMouseUp += delegate(object _, MouseButtonEventArgs e)
				{
					if (_foodShieldCancel && e.ChangedButton == MouseButton.Left && !_foodShieldPress)
					{
						e.Handled = true;
						StopFoodCursor();
					}
				};
				window.Show();
				nint handle = new WindowInteropHelper(window).Handle;
				if (handle == IntPtr.Zero || !SetWindowPos(handle, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Width, bounds.Height, 20u))
				{
					CloseFoodClickShields();
					return false;
				}
			}
			if (_foodClickShields.Count == 0)
			{
				return false;
			}
			List<Window> foodClickShields = _foodClickShields;
			foodClickShields[foodClickShields.Count - 1].Activate();
			List<Window> foodClickShields2 = _foodClickShields;
			(foodClickShields2[foodClickShields2.Count - 1].Content as UIElement)?.Focus();
			return true;
		}
		catch (Exception ex) when (((ex is InvalidOperationException || ex is ArgumentException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			CloseFoodClickShields();
			return false;
		}
	}

	private void CancelFoodClick()
	{
		if (_foodShieldPress)
		{
			_foodShieldCancel = true;
		}
		else
		{
			StopFoodCursor();
		}
	}

	private void CloseFoodClickShields()
	{
		_foodShieldPress = (_foodShieldCancel = false);
		Window[] array = _foodClickShields.ToArray();
		_foodClickShields.Clear();
		Window[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i].Close();
		}
	}

	private void CompleteFoodPlacement(System.Drawing.Point pointer)
	{
		if (_foodHeld < 0)
		{
			return;
		}
		int foodHeld = _foodHeld;
		System.Drawing.Rectangle bounds;
		bool flag = TryGetFoodBowlTarget(out bounds) && BowlHit(bounds, pointer);
		if (!flag || FarmCore().SaveBowl(new DoulongBowlServing(foodHeld), 0, null, null))
		{
			StopFoodCursor();
			if (flag && KitchenMenu[foodHeld].IsLiquid)
			{
				PlayMilkPour(bounds, foodHeld);
			}
			else
			{
				RefreshBowlFood();
			}
		}
	}

	private void StopMilkPour()
	{
		_milkPourClock?.Stop();
		_milkPourClock = null;
		Window? milkPourWindow = _milkPourWindow;
		_milkPourWindow = null;
		milkPourWindow?.Close();
	}

	private void PlayMilkPour(System.Drawing.Rectangle fixedBowl, int foodIndex)
	{
		StopMilkPour();
		Canvas canvas = new Canvas
		{
			Width = 76.0,
			Height = 57.0,
			IsHitTestVisible = false
		};
		RotateTransform tilt = new RotateTransform(0.0);
		FrameworkElement frameworkElement = FoodGlyph(foodIndex, 36.0);
		frameworkElement.RenderTransformOrigin = new System.Windows.Point(0.56, 0.5);
		frameworkElement.RenderTransform = tilt;
		Canvas.SetTop(frameworkElement, 1.0);
		Canvas.SetLeft(frameworkElement, 7.0);
		canvas.Children.Add(frameworkElement);
		System.Windows.Shapes.Path spill = new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse("M37,20 C40,26 40,28 42,35 Q44,43 40,50"),
			Stroke = Tone(byte.MaxValue, 253, 235),
			StrokeThickness = 3.4,
			StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round,
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		canvas.Children.Add(spill);
		Ellipse drops = new Ellipse
		{
			Width = 11.0,
			Height = 3.0,
			Fill = Tone(byte.MaxValue, 250, 226),
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		Canvas.SetTop(drops, 49.0);
		Canvas.SetLeft(drops, 34.0);
		canvas.Children.Add(drops);
		Window window = BowlOverlay("正在倒牛奶", 76.0, 57.0, canvas, passthrough: true);
		try
		{
			window.Show();
		}
		catch (InvalidOperationException)
		{
			RefreshBowlFood();
			return;
		}
		_milkPourWindow = window;
		nint handle = new WindowInteropHelper(window).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
		{
			StopMilkPour();
			RefreshBowlFood();
			return;
		}
		int num = rect.Right - rect.Left;
		int num2 = rect.Bottom - rect.Top;
		SetWindowPos(handle, new IntPtr(-1), fixedBowl.Left + fixedBowl.Width / 2 - num / 2, fixedBowl.Top + fixedBowl.Height / 2 - num2 * 49 / 57, 0, 0, 17u);
		long start = Environment.TickCount64;
		DispatcherTimer obj = new DispatcherTimer(DispatcherPriority.Render)
		{
			Interval = TimeSpan.FromMilliseconds(24L)
		};
		DispatcherTimer dispatcherTimer = obj;
		_milkPourClock = obj;
		dispatcherTimer.Tick += delegate
		{
			long num3 = Environment.TickCount64 - start;
			if (num3 >= 615 || !TryGetFoodBowlTarget(out var bounds) || bounds != fixedBowl)
			{
				StopMilkPour();
				RefreshBowlFood();
			}
			else
			{
				double num4 = Math.Clamp((double)num3 / 145.0, 0.0, 1.0) * Math.Clamp((double)(615 - num3) / 160.0, 0.0, 1.0);
				tilt.Angle = 65.0 * num4;
				spill.Opacity = Math.Clamp((double)(num3 - 125) / 70.0, 0.0, 1.0) * Math.Clamp((double)(495 - num3) / 90.0, 0.0, 1.0);
				drops.Opacity = 0.85 * spill.Opacity;
			}
		};
		dispatcherTimer.Start();
	}

	internal static bool CheckFoodBowlBounds()
	{
		if (BowlHit(new System.Drawing.Rectangle(-330, 954, 108, 66), new System.Drawing.Point(-276, 985)) && !BowlHit(new System.Drawing.Rectangle(-330, 954, 108, 66), new System.Drawing.Point(-325, 957)))
		{
			return !BowlHit(default(System.Drawing.Rectangle), new System.Drawing.Point(0, 0));
		}
		return false;
	}

	private static bool ScreenConsent()
	{
		return false;
	}

	private static bool TryScreenTarget(nint hwnd, out ScreenTarget target)
	{
		target = default(ScreenTarget);
		if (hwnd == IntPtr.Zero || ChatterForeground() != hwnd || ChatterProcess(hwnd, out var process) == 0 || process == 0 || process == (uint)Environment.ProcessId || !GlanceVisible(hwnd) || GlanceIconic(hwnd) || (GlanceAffinity(hwnd, out var affinity) && affinity != 0))
		{
			return false;
		}
		try
		{
			using Process process2 = Process.GetProcessById((int)process);
			if (ChatterPolicy.Scene(process2.ProcessName, wide: true) == null)
			{
				return false;
			}
			nint num = GlanceMonitor(hwnd, 2u);
			if (num == IntPtr.Zero)
			{
				return false;
			}
			System.Drawing.Rectangle bounds = Screen.FromHandle(hwnd).Bounds;
			if (bounds.Width < 128 || bounds.Height < 80 || bounds.Width > 8192 || bounds.Height > 8192 || (long)bounds.Width * (long)bounds.Height > 34000000)
			{
				return false;
			}
			target = new ScreenTarget(process, num, bounds);
			return true;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	private static bool SameScreenTarget(nint hwnd, ScreenTarget target)
	{
		if (TryScreenTarget(hwnd, out var target2))
		{
			return target == target2;
		}
		return false;
	}

	private static async Task<string?> CaptureOneMonitor(nint hwnd, ScreenTarget target, Guid id, CancellationToken ct)
	{
		await Task.CompletedTask; return null;
	}

	private static void EraseGlance(string? path)
	{
		if (path == null)
		{
			return;
		}
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	[DllImport("user32.dll", EntryPoint = "IsWindowVisible")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GlanceVisible(nint hwnd);

	[DllImport("user32.dll", EntryPoint = "IsIconic")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GlanceIconic(nint hwnd);

	[DllImport("user32.dll", EntryPoint = "GetWindowDisplayAffinity")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GlanceAffinity(nint hwnd, out uint affinity);

	[DllImport("user32.dll", EntryPoint = "MonitorFromWindow")]
	private static extern nint GlanceMonitor(nint hwnd, uint flags);

	private static string LensPath(Guid id)
	{
		return System.IO.Path.Combine(GlanceFolder, id.ToString("N") + ".lens");
	}

	private void CloseInterestLens()
	{
		_interestClock?.Stop();
		_interestLens?.Close();
		_interestLens = null;
	}

	private void MaybeShowLens(Guid id, nint hwnd, ScreenTarget target)
	{
		if (!ScreenRouteOn() || _dragging || _menu.IsOpen || !SameScreenTarget(hwnd, target))
		{
			return;
		}
		System.Drawing.Rectangle bounds = target.Bounds;
		try
		{
			FileInfo fileInfo = new FileInfo(LensPath(id));
			bool flag = !fileInfo.Exists;
			if (!flag)
			{
				long length = fileInfo.Length;
				flag = ((length < 14 || length > 384) ? true : false);
			}
			if (flag || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None || (DateTime.UtcNow - fileInfo.LastWriteTimeUtc).TotalSeconds > 100.0)
			{
				return;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(fileInfo.FullName));
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.TryGetProperty("id", out var value) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var value2) && !(value2 != id) && rootElement.TryGetProperty("x", out var value3) && value3.TryGetDouble(out var value4) && rootElement.TryGetProperty("y", out var value5) && value5.TryGetDouble(out var value6) && LensGeometry.Map(value4, value6, bounds.Left, bounds.Top, bounds.Width, bounds.Height, out (int, int) _))
			{
				ShowLens(hwnd, target, value4, value6);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
		}
	}

	private static Canvas LensArt()
	{
		SolidColorBrush stroke = Tone(75, 47, 121);
		SolidColorBrush stroke2 = Tone(224, 202, byte.MaxValue);
		SolidColorBrush stroke3 = Tone(byte.MaxValue, 253, byte.MaxValue);
		Canvas art = new Canvas
		{
			Width = 86.0,
			Height = 86.0,
			IsHitTestVisible = false,
			Background = System.Windows.Media.Brushes.Transparent
		};
		Handle(stroke, 13.0, 50.0, 50.0, 73.0, 73.0);
		Handle(stroke2, 8.0, 52.0, 52.0, 73.0, 73.0);
		Handle(stroke3, 1.6, 58.0, 56.0, 68.0, 66.0);
		Ring(52, stroke, 5.0);
		Ring(48, stroke2, 2.0);
		art.Children.Add(new System.Windows.Shapes.Path
		{
			Stroke = stroke3,
			StrokeThickness = 2.0,
			StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round,
			Data = Geometry.Parse("M15,29 C17,21 22,17 28,16")
		});
		return art;
		void Handle(System.Windows.Media.Brush stroke4, double thickness, double x1, double y1, double x2, double y2)
		{
			art.Children.Add(new Line
			{
				X1 = x1,
				Y1 = y1,
				X2 = x2,
				Y2 = y2,
				Stroke = stroke4,
				StrokeThickness = thickness,
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round
			});
		}
		void Ring(int diameter, System.Windows.Media.Brush stroke4, double weight)
		{
			Ellipse element = new Ellipse
			{
				Width = diameter,
				Height = diameter,
				Stroke = stroke4,
				StrokeThickness = weight,
				Fill = System.Windows.Media.Brushes.Transparent
			};
			Canvas.SetLeft(element, 34.0 - (double)diameter / 2.0);
			Canvas.SetTop(element, 34.0 - (double)diameter / 2.0);
			art.Children.Add(element);
		}
	}

	private void ShowLens(nint hwnd, ScreenTarget target, double u, double v)
	{
		CloseInterestLens();
		Window win = new Window
		{
			Owner = this,
			Width = 86.0,
			Height = 86.0,
			Title = "豆龙的放大镜",
			Left = -10000.0,
			Top = -10000.0,
			ShowInTaskbar = false,
			Topmost = true,
			ShowActivated = false,
			Focusable = false,
			IsHitTestVisible = false,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Content = LensArt()
		};
		win.SourceInitialized += delegate
		{
			nint handle = new WindowInteropHelper(win).Handle;
			PlaySetWindowLong(handle, -20, PlayGetWindowLong(handle, -20) | 0x8000000 | 0x20);
		};
		long start = Environment.TickCount64;
		int lastX = int.MinValue;
		int lastY = int.MinValue;
		DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromMilliseconds(50L)
		};
		timer.Tick += delegate
		{
			Tick();
		};
		win.ContentRendered += delegate
		{
			Tick();
		};
		win.Closed += delegate
		{
			timer.Stop();
			if (_interestLens == win)
			{
				_interestLens = null;
			}
		};
		_interestClock = timer;
		_interestLens = win;
		win.Show();
		timer.Start();
		Tick();
		void Tick()
		{
			if (_interestLens == win)
			{
				long num = Environment.TickCount64 - start;
				System.Drawing.Rectangle bounds = target.Bounds;
				if (num >= 6200 || !ScreenRouteOn() || !SameScreenTarget(hwnd, target) || !LensGeometry.Map(u, v, bounds.Left, bounds.Top, bounds.Width, bounds.Height, out (int, int) p))
				{
					CloseInterestLens();
				}
				else
				{
					nint handle = new WindowInteropHelper(win).Handle;
					if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect))
					{
						int num2 = p.Item1 - (int)Math.Round((double)(rect.Right - rect.Left) * 34.0 / 86.0);
						int num3 = p.Item2 - (int)Math.Round((double)(rect.Bottom - rect.Top) * 34.0 / 86.0);
						win.Opacity = LensGeometry.Fade(num);
						if (num2 != lastX || num3 != lastY)
						{
							lastX = num2;
							lastY = num3;
							SetWindowPos(handle, IntPtr.Zero, num2, num3, 0, 0, 21u);
						}
					}
				}
			}
		}
	}

	internal static int CheckLensArt()
	{
		Canvas canvas = LensArt();
		if (canvas.Children.Count != 6 || canvas.IsHitTestVisible || canvas.Background != System.Windows.Media.Brushes.Transparent)
		{
			return 71;
		}
		return 0;
	}

	[DllImport("user32.dll", EntryPoint = "ClientToScreen")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool InterestClientToScreen(nint hwnd, ref LensPoint p);

	internal static System.Drawing.Rectangle ManualRegionBox(System.Drawing.Rectangle monitor, System.Drawing.Point a, System.Drawing.Point b)
	{
		if (monitor.Width <= 0 || monitor.Height <= 0)
		{
			return System.Drawing.Rectangle.Empty;
		}
		int val = Math.Clamp(a.X, monitor.Left, monitor.Right);
		int val2 = Math.Clamp(b.X, monitor.Left, monitor.Right);
		int val3 = Math.Clamp(a.Y, monitor.Top, monitor.Bottom);
		int val4 = Math.Clamp(b.Y, monitor.Top, monitor.Bottom);
		return System.Drawing.Rectangle.FromLTRB(Math.Min(val, val2), Math.Min(val3, val4), Math.Max(val, val2), Math.Max(val3, val4));
	}

	internal static bool ValidManualRegion(ManualRegion region)
	{
		if (region.Display.Contains(region.Box) && region.Box.Width >= 6 && region.Box.Height >= 6 && region.Box.Width <= 8192 && region.Box.Height <= 8192)
		{
			return (long)region.Box.Width * (long)region.Box.Height <= 34000000;
		}
		return false;
	}

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetPhysicalCursorPos(out ManualNativePoint point);

	private Task<ManualRegion?> SelectManualRegion()
	{
		TaskCompletionSource<ManualRegion?> completion = new TaskCompletionSource<ManualRegion>(TaskCreationOptions.RunContinuationsAsynchronously);
		List<Window> windows = new List<Window>();
		Window dragging = null;
		System.Drawing.Point start = default(System.Drawing.Point);
		bool done = false;
		try
		{
			Screen[] allScreens = Screen.AllScreens;
			foreach (Screen screen in allScreens)
			{
				System.Drawing.Rectangle display = screen.Bounds;
				if (display.Width <= 0 || display.Height <= 0)
				{
					continue;
				}
				Canvas canvas = new Canvas
				{
					Background = System.Windows.Media.Brushes.Transparent,
					ClipToBounds = true,
					Cursor = System.Windows.Input.Cursors.Cross,
					Focusable = true
				};
				System.Windows.Shapes.Path veil = new System.Windows.Shapes.Path
				{
					Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(105, 16, 10, 30)),
					IsHitTestVisible = false
				};
				Border rim = new Border
				{
					BorderThickness = new Thickness(2.0),
					BorderBrush = System.Windows.Media.Brushes.White,
					IsHitTestVisible = false,
					Visibility = Visibility.Collapsed
				};
				Border hint = new Border
				{
					CornerRadius = new CornerRadius(13.0),
					Background = Tone(37, 27, 59),
					Padding = new Thickness(14.0, 8.0, 14.0, 8.0),
					IsHitTestVisible = false,
					Child = PetText("拖动框选  ·  Esc 取消", 14.0, System.Windows.Media.Brushes.White)
				};
				Canvas.SetLeft(hint, 22.0);
				Canvas.SetTop(hint, 20.0);
				canvas.Children.Add(veil);
				canvas.Children.Add(rim);
				canvas.Children.Add(hint);
				Window overlay = new Window
				{
					Owner = this,
					Title = "框选截图",
					Content = canvas,
					Background = System.Windows.Media.Brushes.Transparent,
					AllowsTransparency = true,
					WindowStyle = WindowStyle.None,
					ResizeMode = ResizeMode.NoResize,
					ShowInTaskbar = false,
					Topmost = true,
					WindowStartupLocation = WindowStartupLocation.Manual,
					Left = -10000.0,
					Top = -10000.0,
					Width = 100.0,
					Height = 100.0
				};
				windows.Add(overlay);
				overlay.SourceInitialized += delegate
				{
					Place();
				};
				overlay.SizeChanged += delegate
				{
					if (!done)
					{
						Paint();
					}
				};
				overlay.Closed += delegate
				{
					if (!done)
					{
						windows.Remove(overlay);
						Finish(null);
					}
				};
				overlay.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
				{
					if (e.Key == Key.Escape)
					{
						e.Handled = true;
						Finish(null);
					}
				};
				canvas.PreviewMouseRightButtonDown += delegate(object _, MouseButtonEventArgs e)
				{
					e.Handled = true;
					Finish(null);
				};
				canvas.PreviewMouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
				{
					if (!done && dragging == null && GetPhysicalCursorPos(out var point))
					{
						System.Drawing.Point point2 = new System.Drawing.Point(point.X, point.Y);
						if (display.Contains(point2) && canvas.CaptureMouse())
						{
							start = point2;
							dragging = overlay;
							canvas.Focus();
							hint.Visibility = Visibility.Hidden;
							e.Handled = true;
						}
					}
				};
				canvas.PreviewMouseMove += delegate(object _, System.Windows.Input.MouseEventArgs e)
				{
					if (!done && dragging == overlay && GetPhysicalCursorPos(out var point))
					{
						if (e.LeftButton != MouseButtonState.Pressed)
						{
							Finish(null);
						}
						else
						{
							Paint(ManualRegionBox(display, start, new System.Drawing.Point(point.X, point.Y)));
						}
					}
				};
				canvas.LostMouseCapture += delegate
				{
					if (!done && dragging == overlay)
					{
						Finish(null);
					}
				};
				canvas.PreviewMouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					if (!done && dragging == overlay)
					{
						e.Handled = true;
						if (!GetPhysicalCursorPos(out var point))
						{
							Finish(null);
						}
						else
						{
							ManualRegion manualRegion = new ManualRegion(screen.DeviceName, display, ManualRegionBox(display, start, new System.Drawing.Point(point.X, point.Y)));
							if (ValidManualRegion(manualRegion))
							{
								Finish(manualRegion);
							}
							else
							{
								dragging = null;
								canvas.ReleaseMouseCapture();
								hint.Visibility = Visibility.Visible;
								Paint();
							}
						}
					}
				};
				overlay.Show();
				Place();
				Paint();
				void Paint(System.Drawing.Rectangle? physical = null)
				{
					GeometryGroup geometryGroup = new GeometryGroup
					{
						FillRule = FillRule.EvenOdd
					};
					geometryGroup.Children.Add(new RectangleGeometry(new System.Windows.Rect(0.0, 0.0, Math.Max(0.0, canvas.ActualWidth), Math.Max(0.0, canvas.ActualHeight))));
					if (physical.HasValue)
					{
						System.Drawing.Rectangle valueOrDefault = physical.GetValueOrDefault();
						if (valueOrDefault.Width > 0 && valueOrDefault.Height > 0)
						{
							System.Windows.Point point = canvas.PointFromScreen(new System.Windows.Point(valueOrDefault.Left, valueOrDefault.Top));
							System.Windows.Point point2 = canvas.PointFromScreen(new System.Windows.Point(valueOrDefault.Right, valueOrDefault.Bottom));
							System.Windows.Rect rect = new System.Windows.Rect(point, point2);
							geometryGroup.Children.Add(new RectangleGeometry(rect));
							Canvas.SetLeft(rim, rect.Left);
							Canvas.SetTop(rim, rect.Top);
							rim.Width = rect.Width;
							rim.Height = rect.Height;
							rim.Visibility = Visibility.Visible;
							goto IL_0156;
						}
					}
					rim.Visibility = Visibility.Collapsed;
					goto IL_0156;
					IL_0156:
					veil.Data = geometryGroup;
				}
				void Place()
				{
					nint handle = new WindowInteropHelper(overlay).Handle;
					if (handle != IntPtr.Zero)
					{
						SetWindowPos(handle, IntPtr.Zero, display.Left, display.Top, display.Width, display.Height, 20u);
					}
				}
			}
			if (windows.Count == 0)
			{
				Finish(null);
			}
		}
		catch (Exception ex) when (((ex is InvalidOperationException || ex is ArgumentException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			Finish(null);
		}
		return completion.Task;
		void Finish(ManualRegion? value)
		{
			if (!done)
			{
				done = true;
				dragging = null;
				Window[] array = windows.ToArray();
				foreach (Window window in array)
				{
					if (window.Content is FrameworkElement { IsMouseCaptured: not false } frameworkElement)
					{
						frameworkElement.ReleaseMouseCapture();
					}
					if (window.IsLoaded || window.IsVisible)
					{
						window.Close();
					}
				}
				completion.TrySetResult(value);
			}
		}
	}

	private void ConfigureManualScreens()
	{
		DispatcherTimer cleanup = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromSeconds(40L)
		};
		cleanup.Tick += delegate
		{
			CleanManualScreens();
		};
		base.ContentRendered += delegate
		{
			CleanManualScreens();
			cleanup.Start();
		};
		base.Closed += delegate
		{
			cleanup.Stop();
		};
	}

	private static BitmapSource? ReadManualRegion(ManualRegion selection)
	{
		return null;
	}

	internal static System.Windows.Controls.Image CreateManualScreenPreview()
	{
		return new System.Windows.Controls.Image
		{
			Stretch = Stretch.Uniform,
			StretchDirection = StretchDirection.DownOnly,
			MaxHeight = 320.0,
			MinHeight = 0.0,
			Visibility = Visibility.Collapsed
		};
	}

	private void OpenManualScreenPanel(Window composer, System.Windows.Controls.TextBox input, TextBlock composerStatus, Func<bool>? checkAccess = null, Func<Task<ManualRegion?>>? select = null, Func<ManualRegion, BitmapSource?>? readRegion = null)
	{
		System.Windows.Controls.Image preview;
		Border picture;
		System.Windows.Controls.Button confirm;
		Window pane;
		bool capturing;
		bool sending;
		BitmapSource selected;
		if (!CanCapture())
		{
			composerStatus.Text = "先开启对话同步，再发送截图。";
		}
		else
		{
			if (_submitGate.IsBusy)
			{
				return;
			}
			Window manualScreenPanel = _manualScreenPanel;
			if (manualScreenPanel != null)
			{
				manualScreenPanel.Activate();
				return;
			}
			TextBlock textBlock = PetText("拖动框选要发的区域，预览后再确认。", 13.0, PetMuted);
			System.Windows.Controls.Button close = PetButton("×", primary: false);
			AutomationProperties.SetName(close, "取消截图");
			Grid grid = TitleRow("发送截图", "", close);
			grid.Background = System.Windows.Media.Brushes.Transparent;
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(15.0)
			};
			stackPanel.Children.Add(grid);
			textBlock.Margin = new Thickness(0.0, 9.0, 0.0, 9.0);
			stackPanel.Children.Add(textBlock);
			preview = CreateManualScreenPreview();
			AutomationProperties.SetName(preview, "即将发送的真实截图预览");
			picture = new Border
			{
				Child = preview,
				Background = PetWhite,
				BorderBrush = PetLine,
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(10.0),
				Padding = new Thickness(5.0),
				Visibility = Visibility.Collapsed,
				ClipToBounds = true,
				Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
			};
			stackPanel.Children.Add(picture);
			TextBlock feedback = PetText("", 12.0, PetMuted);
			feedback.Margin = new Thickness(0.0, 0.0, 0.0, 7.0);
			AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
			stackPanel.Children.Add(feedback);
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Right
			};
			System.Windows.Controls.Button cancel = PetButton("取消", primary: false);
			System.Windows.Controls.Button capture = PetButton("拉框截图", primary: false);
			confirm = PetButton("确认发送", primary: true);
			capture.Margin = new Thickness(7.0, 0.0, 7.0, 0.0);
			confirm.IsEnabled = false;
			stackPanel2.Children.Add(cancel);
			stackPanel2.Children.Add(capture);
			stackPanel2.Children.Add(confirm);
			stackPanel.Children.Add(stackPanel2);
			pane = PetChrome("截图给豆龙", 510.0, stackPanel);
			_manualScreenPanel = pane;
			UseDragHeader(pane, grid, "manual-screenshot", () => close.IsMouseOver);
			capturing = false;
			sending = false;
			bool ambiguous = false;
			bool completed = false;
			selected = null;
			pane.Closing += delegate(object? _, CancelEventArgs e)
			{
				if (capturing || sending)
				{
					e.Cancel = true;
				}
			};
			pane.Closed += delegate
			{
				Drop();
				if (_manualScreenPanel == pane)
				{
					_manualScreenPanel = null;
				}
				if (!completed && _chatPanel == composer)
				{
					if (!composer.IsVisible)
					{
						composer.Show();
					}
					composer.Activate();
					input.Focus();
				}
			};
			composer.Closed += delegate
			{
				if (_manualScreenPanel == pane)
				{
					Cancel();
				}
			};
			pane.ContentRendered += delegate
			{
				if (!RestoreUiWindowPosition(pane, "manual-screenshot"))
				{
					PinNearPet(pane, above: true);
				}
			};
			pane.SizeChanged += delegate
			{
				if (pane.IsVisible && !RestoreUiWindowPosition(pane, "manual-screenshot"))
				{
					PinNearPet(pane, above: true);
				}
			};
			pane.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
			{
				if (e.Key == Key.Escape)
				{
					e.Handled = true;
					Cancel();
				}
			};
			close.Click += delegate
			{
				Cancel();
			};
			cancel.Click += delegate
			{
				Cancel();
			};
			capture.Click += async delegate
			{
				if (!(capturing || sending || ambiguous) && !_submitGate.IsBusy && CanCapture())
				{
					capturing = true;
					System.Windows.Controls.Button button = capture;
					System.Windows.Controls.Button button2 = cancel;
					bool flag = (close.IsEnabled = false);
					bool flag3 = flag;
					flag = (button2.IsEnabled = flag3);
					bool isEnabled = flag;
					button.IsEnabled = isEnabled;
					Drop();
					bool restore = composer.IsVisible;
					try
					{
						pane.Hide();
						if (restore)
						{
							composer.Hide();
						}
						ManualRegion region = await (select ?? new Func<Task<ManualRegion>>(SelectManualRegion))();
						if ((object)region == null)
						{
							feedback.Text = "";
							return;
						}
						if (!ValidManualRegion(region))
						{
							feedback.Text = "框选区域太小或超出屏幕，请重试。";
							return;
						}
						await Task.Delay(160);
						if (_chatPanel != composer || !CanCapture())
						{
							return;
						}
						BitmapSource bitmapSource = await Task.Run(() => (readRegion ?? new Func<ManualRegion, BitmapSource>(ReadManualRegion))(region));
						selected = bitmapSource;
					}
					finally
					{
						capturing = false;
						System.Windows.Controls.Button button3 = capture;
						System.Windows.Controls.Button button4 = cancel;
						flag = (close.IsEnabled = true);
						flag3 = flag;
						flag = (button4.IsEnabled = flag3);
						isEnabled = flag;
						button3.IsEnabled = isEnabled;
						if (_chatPanel == composer)
						{
							if (restore && !composer.IsVisible)
							{
								composer.Show();
							}
							pane.Show();
							pane.Activate();
						}
						else if (_manualScreenPanel == pane)
						{
							Cancel();
						}
					}
					if (selected == null)
					{
						if (_manualScreenPanel == pane)
						{
							feedback.Text = "没截到画面，可以重试。";
						}
					}
					else
					{
						preview.Source = selected;
						System.Windows.Controls.Image image = preview;
						Visibility visibility = (picture.Visibility = Visibility.Visible);
						Visibility visibility3 = visibility;
						image.Visibility = visibility3;
						confirm.IsEnabled = true;
						capture.Content = "重新框选";
						feedback.Text = "确认这是你要发送的画面；输入框里的文字会一起发送。";
					}
				}
			};
			confirm.Click += async delegate
			{
				if (!(sending || capturing || ambiguous) && selected != null)
				{
					BitmapSource image = selected;
					if (!ManualScreenPaired)
					{
						feedback.Text = "请先开启对话同步，预览不会自动发送。";
					}
					else
					{
						int lease = _submitGate.TryStart();
						if (lease != 0)
						{
							string question = input.Text.Trim();
							sending = true;
							input.IsReadOnly = true;
							System.Windows.Controls.Button button = capture;
							System.Windows.Controls.Button button2 = confirm;
							System.Windows.Controls.Button button3 = cancel;
							bool flag = (close.IsEnabled = false);
							bool flag3 = flag;
							flag = (button3.IsEnabled = flag3);
							bool flag5 = flag;
							flag = (button2.IsEnabled = flag5);
							bool isEnabled = flag;
							button.IsEnabled = isEnabled;
							feedback.Text = "正在提交…";
							FavorFastSync();
							ManualScreenResult manualScreenResult = ManualScreenResult.Rejected;
							try
							{
								manualScreenResult = await QueueManualScreenAsync(image, question);
							}
							finally
							{
								sending = false;
								_submitGate.Release(lease);
								input.IsReadOnly = false;
								System.Windows.Controls.Button button4 = capture;
								System.Windows.Controls.Button button5 = confirm;
								System.Windows.Controls.Button button6 = cancel;
								flag = (close.IsEnabled = true);
								flag3 = flag;
								flag = (button6.IsEnabled = flag3);
								flag5 = flag;
								flag = (button5.IsEnabled = flag5);
								isEnabled = flag;
								button4.IsEnabled = isEnabled;
							}
							switch (manualScreenResult)
							{
							case ManualScreenResult.Accepted:
								completed = true;
								if (_chatPanel == composer && input.Text.Trim() == question)
								{
									input.Clear();
									composerStatus.Text = "";
									composer.Hide();
								}
								pane.Close();
								break;
							case ManualScreenResult.Unknown:
								ambiguous = true;
								Drop();
								capture.IsEnabled = false;
								feedback.Text = "没能确认是否提交。文字还在，重发前请先查看当前对话。";
								break;
							default:
								feedback.Text = "没能提交。截图还在预览里，文字没有清除。";
								break;
							}
						}
					}
				}
			};
			pane.Show();
		}
		bool CanCapture()
		{
			return checkAccess?.Invoke() ?? ManualScreenPaired;
		}
		void Cancel()
		{
			if (!(capturing || sending))
			{
				pane.Close();
			}
		}
		void Drop()
		{
			selected = null;
			preview.Source = null;
			preview.Visibility = Visibility.Collapsed;
			picture.Visibility = Visibility.Collapsed;
			confirm.IsEnabled = false;
		}
	}

	private bool MemoCanClose()
	{
		return _memoCanClose?.Invoke() ?? true;
	}

	private static void PersistMemoList(List<MemoEntry> entries)
	{
		string memoFile = MemoFile;
		Directory.CreateDirectory(System.IO.Path.GetDirectoryName(memoFile));
		string text = memoFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				JsonSerializer.Serialize(fileStream, entries);
				fileStream.Flush(flushToDisk: true);
			}
			File.Move(text, memoFile, overwrite: true);
		}
		finally
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
		}
	}

	private FrameworkElement BuildMemoPage()
	{
		_memoCanClose = null;
		List<MemoEntry> entries;
		try
		{
			FileInfo fileInfo = new FileInfo(MemoFile);
			if (fileInfo.Exists && (fileInfo.Length > 32000000 || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None))
			{
				throw new IOException();
			}
			entries = (fileInfo.Exists ? (JsonSerializer.Deserialize<List<MemoEntry>>(File.ReadAllText(fileInfo.FullName)) ?? throw new JsonException()) : new List<MemoEntry>());
			if (entries.Any((MemoEntry e) => (object)e == null || e.Title == null || e.Body == null))
			{
				throw new JsonException();
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			return new TextBlock
			{
				Text = "备忘录暂时打不开，原有笔记没有改动。",
				Margin = new Thickness(20.0),
				TextWrapping = TextWrapping.Wrap
			};
		}
		SolidColorBrush dark = Tone(91, 62, 120);
		SolidColorBrush foreground = Tone(103, 78, 137);
		System.Windows.Media.Brush line = BookRule;
		SolidColorBrush white = System.Windows.Media.Brushes.White;
		Grid grid = new Grid
		{
			Margin = new Thickness(8.0),
			UseLayoutRounding = true
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(195.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(12.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		DockPanel dockPanel = new DockPanel();
		System.Windows.Controls.TextBox search = Box(120);
		System.Windows.Controls.Button button = Btn("＋ 新建笔记", strong: true);
		TextBlock textBlock = new TextBlock
		{
			Text = "搜索笔记",
			Foreground = foreground,
			Margin = new Thickness(0.0, 6.0, 0.0, 3.0)
		};
		UIElement[] array = new UIElement[3] { button, textBlock, search };
		foreach (UIElement element in array)
		{
			DockPanel.SetDock(element, Dock.Top);
			dockPanel.Children.Add(element);
		}
		System.Windows.Controls.ListBox list = new System.Windows.Controls.ListBox
		{
			BorderThickness = new Thickness(0.0),
			Background = white,
			Foreground = dark,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
		dockPanel.Children.Add(list);
		grid.Children.Add(Card(dockPanel));
		DockPanel dockPanel2 = new DockPanel();
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
		};
		System.Windows.Controls.Button button2 = Btn("保存笔记", strong: true);
		System.Windows.Controls.Button del = Btn("删除");
		TextBlock status = new TextBlock
		{
			Foreground = foreground,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 4.0, 0.0, 2.0)
		};
		wrapPanel.Children.Add(button2);
		wrapPanel.Children.Add(del);
		DockPanel.SetDock(status, Dock.Bottom);
		dockPanel2.Children.Add(status);
		DockPanel.SetDock(wrapPanel, Dock.Bottom);
		dockPanel2.Children.Add(wrapPanel);
		System.Windows.Controls.TextBox title = Box(100);
		title.FontSize = 16.0;
		title.FontWeight = FontWeights.SemiBold;
		TextBlock textBlock2 = new TextBlock
		{
			Text = "标题",
			Foreground = foreground,
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		};
		TextBlock textBlock3 = new TextBlock
		{
			Text = "正文",
			Foreground = foreground,
			Margin = new Thickness(0.0, 9.0, 0.0, 4.0)
		};
		array = new UIElement[3] { textBlock2, title, textBlock3 };
		foreach (UIElement element2 in array)
		{
			DockPanel.SetDock(element2, Dock.Top);
			dockPanel2.Children.Add(element2);
		}
		System.Windows.Controls.TextBox body = Box(12000);
		body.AcceptsReturn = true;
		body.TextWrapping = TextWrapping.Wrap;
		body.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		dockPanel2.Children.Add(body);
		Border element3 = Card(dockPanel2);
		Grid.SetColumn(element3, 2);
		grid.Children.Add(element3);
		Guid? current = null;
		string oldTitle = "";
		string oldBody = "";
		bool syncing = false;
		search.TextChanged += delegate
		{
			Refresh();
		};
		list.SelectionChanged += delegate
		{
			if (!syncing && list.SelectedItem is ListBoxItem { Tag: var tag } && tag is Guid)
			{
				Guid id = (Guid)tag;
				Guid value = id;
				Guid? guid = current;
				if (!(value == guid))
				{
					if (!LoseDraft())
					{
						Refresh();
					}
					else
					{
						Edit(entries.FirstOrDefault((MemoEntry n) => n.Id == id));
					}
				}
			}
		};
		button.Click += delegate
		{
			if (LoseDraft())
			{
				Edit(null);
				Refresh();
				title.Focus();
			}
		};
		button2.Click += delegate
		{
			Save();
		};
		del.Click += delegate
		{
			if (current.HasValue)
			{
				Guid id = current.GetValueOrDefault();
				if (System.Windows.MessageBox.Show("确定删除这条笔记？", "删除备忘录", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes && Commit(entries.Where((MemoEntry n) => n.Id != id).ToList()))
				{
					Edit(null);
					Refresh();
					status.Text = "已经删除。";
				}
			}
		};
		grid.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.None)
			{
				e.Handled = true;
				Save();
			}
		};
		_memoCanClose = LoseDraft;
		Edit(entries.OrderByDescending((MemoEntry n) => n.Updated).FirstOrDefault());
		Refresh();
		return grid;
		System.Windows.Controls.TextBox Box(int max)
		{
			return new System.Windows.Controls.TextBox
			{
				Template = CandyTemplate("Field"),
				FontSize = 14.0,
				Foreground = dark,
				Background = white,
				BorderBrush = line,
				Padding = new Thickness(7.0),
				MaxLength = max
			};
		}
		static System.Windows.Controls.Button Btn(string text, bool strong = false)
		{
			return BookButton(text, strong);
		}
		Border Card(UIElement child)
		{
			return new Border
			{
				Background = white,
				BorderBrush = line,
				BorderThickness = new Thickness(1.5),
				CornerRadius = new CornerRadius(16.0),
				Padding = new Thickness(10.0),
				Child = child
			};
		}
		bool Commit(List<MemoEntry> next)
		{
			try
			{
				PersistMemoList(next);
				entries = next;
				return true;
			}
			catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				status.Text = "写入失败，原有笔记没改动；可稍后重试。";
				return false;
			}
		}
		bool Dirty()
		{
			if (!(title.Text != oldTitle))
			{
				return body.Text != oldBody;
			}
			return true;
		}
		void Edit(MemoEntry? item)
		{
			current = item?.Id;
			oldTitle = item?.Title ?? "";
			oldBody = item?.Body ?? "";
			title.Text = oldTitle;
			body.Text = oldBody;
			del.IsEnabled = current.HasValue;
			status.Text = (((object)item == null) ? "" : $"上次保存：{item.Updated.ToLocalTime():MM-dd HH:mm}");
		}
		bool LoseDraft()
		{
			if (Dirty())
			{
				return System.Windows.MessageBox.Show("这条笔记还没保存。要放弃更改吗？", "未保存的笔记", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
			}
			return true;
		}
		void Refresh()
		{
			syncing = true;
			try
			{
				list.Items.Clear();
				string term = search.Text.Trim();
				foreach (MemoEntry item2 in from e in entries
					where term.Length == 0 || e.Title.Contains(term, StringComparison.OrdinalIgnoreCase) || e.Body.Contains(term, StringComparison.OrdinalIgnoreCase)
					orderby e.Updated descending
					select e)
				{
					ListBoxItem listBoxItem = new ListBoxItem
					{
						Tag = item2.Id,
						Padding = new Thickness(7.0, 6.0, 7.0, 6.0),
						ToolTip = item2.Title,
						Content = new TextBlock
						{
							Text = item2.Title,
							TextTrimming = TextTrimming.CharacterEllipsis
						}
					};
					list.Items.Add(listBoxItem);
					Guid id = item2.Id;
					Guid? guid = current;
					if (id == guid)
					{
						listBoxItem.IsSelected = true;
					}
				}
				if (list.Items.Count == 0)
				{
					list.Items.Add(new ListBoxItem
					{
						Content = ((term.Length == 0) ? "还没有笔记" : "没有符合的笔记"),
						IsEnabled = false
					});
				}
			}
			finally
			{
				syncing = false;
			}
		}
		void Save()
		{
			string text = title.Text.Trim();
			string text2 = body.Text;
			if (text.Length == 0 && string.IsNullOrWhiteSpace(text2))
			{
				status.Text = "先写点内容再保存。";
			}
			else
			{
				if (text.Length == 0)
				{
					text = text2.Trim().Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];
					if (text.Length > 32)
					{
						text = text.Substring(0, 32);
					}
				}
				if (!current.HasValue && entries.Count >= 250)
				{
					status.Text = "最多能存 250 条笔记，请先删掉不需要的笔记。";
				}
				else
				{
					MemoEntry item = new MemoEntry(current ?? Guid.NewGuid(), text, text2, DateTimeOffset.Now);
					List<MemoEntry> next = entries.Where((MemoEntry n) => n.Id != item.Id).Append(item).ToList();
					if (Commit(next))
					{
						Edit(item);
						status.Text = "已保存在这台电脑上。";
						Refresh();
					}
				}
			}
		}
	}

	private static bool SafeNestMonitor(string? screen)
	{
		if (!string.IsNullOrWhiteSpace(screen) && screen.Length <= 128)
		{
			return screen.All((char c) => !char.IsControl(c));
		}
		return false;
	}

	private static bool UsableNestHome(NestHome? home)
	{
		if ((object)home != null && SafeNestMonitor(home.Monitor) && double.IsFinite(home.Ratio) && home.Ratio >= 0.0)
		{
			return home.Ratio <= 1.0;
		}
		return false;
	}

	private void ConfigureNest(System.Windows.Controls.MenuItem play)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(NestPositionFile);
			if (fileInfo.Exists && fileInfo.Length <= 64 && (fileInfo.Attributes & FileAttributes.ReparsePoint) == 0 && double.TryParse(File.ReadAllText(fileInfo.FullName), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && double.IsFinite(result))
			{
				_nestHomeRatio = Math.Clamp(result, 0.0, 1.0);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		try
		{
			FileInfo fileInfo2 = new FileInfo(NestHomeFile);
			if (fileInfo2.Exists && fileInfo2.Length <= 512 && (fileInfo2.Attributes & FileAttributes.ReparsePoint) == 0)
			{
				NestHome nestHome = JsonSerializer.Deserialize<NestHome>(File.ReadAllText(fileInfo2.FullName));
				if ((object)nestHome != null && UsableNestHome(nestHome))
				{
					_nestHomeMonitor = nestHome.Monitor;
					_nestHomeRatio = nestHome.Ratio;
				}
			}
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is JsonException) ? 1 : 0) != 0)
		{
		}
		bool isEnabled = File.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", "Doulong-Nest-Sleep-Atlas.png"));
		_nestAction = new System.Windows.Controls.MenuItem
		{
			Header = "回小窝休息",
			IsEnabled = isEnabled
		};
		_nestAction.Click += delegate
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				if (NestActive)
				{
					WakeNest(Environment.TickCount64, animate: true);
				}
				else
				{
					RequestNest(Environment.TickCount64, manual: true);
				}
			});
		};
		play.Items.Add(_nestAction);
		_autoNest = new System.Windows.Controls.MenuItem
		{
			Header = "精力低时自动回窝",
			IsCheckable = true,
			IsChecked = !File.Exists(NestAutoOff),
			IsEnabled = isEnabled
		};
		_autoNest.Click += delegate
		{
			try
			{
				if (_autoNest.IsChecked)
				{
					File.Delete(NestAutoOff);
				}
				else
				{
					Directory.CreateDirectory(System.IO.Path.GetDirectoryName(NestAutoOff));
					File.WriteAllText(NestAutoOff, "1");
				}
			}
			catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				_autoNest.IsChecked = !File.Exists(NestAutoOff);
			}
		};
		play.Items.Add(_autoNest);
		ConfigureEmptyNest();
	}

	private static int NestHomeX(WorkArea work, int width, double ratio = 0.82)
	{
		return work.Left + (int)Math.Round((double)Math.Max(0, work.Right - work.Left - width) * Math.Clamp(ratio, 0.0, 1.0));
	}

	private static double NestRatioAt(WorkArea work, int width, int x)
	{
		int num = Math.Max(0, work.Right - work.Left - width);
		if (num != 0)
		{
			return Math.Clamp(((double)x - (double)work.Left) / (double)num, 0.0, 1.0);
		}
		return 0.0;
	}

	private static bool NestIsDrag(System.Drawing.Point from, System.Drawing.Point to, int thresholdX, int thresholdY)
	{
		if (Math.Abs(to.X - from.X) < Math.Max(2, thresholdX))
		{
			return Math.Abs(to.Y - from.Y) >= Math.Max(2, thresholdY);
		}
		return true;
	}

	private bool NestBusy()
	{
		if (IsDailyActivityPlaying)
		{
			return true;
		}
		if (!BowlEatingActive && !ActivityAway && _play == Game.None && _thinkingToken == 0 && !_dragging && !_menu.IsOpen)
		{
			Window chatPanel = _chatPanel;
			if (chatPanel == null || !chatPanel.IsVisible)
			{
				Window notebook = _notebook;
				if (notebook == null || !notebook.IsVisible)
				{
					Window sizeDialog = _sizeDialog;
					if (sizeDialog == null || !sizeDialog.IsVisible)
					{
						Window chanceDialog = _chanceDialog;
						if (chanceDialog == null || !chanceDialog.IsVisible)
						{
							return _state == "dizzy";
						}
					}
				}
			}
		}
		return true;
	}

	private static Frame[]? LoadNestFrames()
	{
		try
		{
			using FileStream bitmapStream = File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", "Doulong-Nest-Sleep-Atlas.png"));
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			int num = bitmapFrame.PixelWidth / 4;
			int num2 = bitmapFrame.PixelHeight / 2;
			if (num < 80 || num2 < 80 || num > 1350 || num2 > 1350 || bitmapFrame.PixelWidth % 4 != 0 || bitmapFrame.PixelHeight % 2 != 0)
			{
				return null;
			}
			int num3 = AlphaBottom(new CroppedBitmap(bitmapFrame, new Int32Rect(0, 0, num, num2)));
			if ((double)num3 < (double)num2 * 0.45)
			{
				return null;
			}
			double num4 = Math.Min(190.0 / (double)num, 203.0 / (double)num3);
			Frame[] array = new Frame[8];
			for (int i = 0; i < 8; i++)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(i % 4 * num, i / 4 * num2, num, num2));
				if ((double)AlphaBottom(croppedBitmap) < (double)num2 * 0.45)
				{
					return null;
				}
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					drawingContext.DrawImage(croppedBitmap, new System.Windows.Rect((192.0 - (double)num * num4) / 2.0, 203.0 - (double)num3 * num4, (double)num * num4, (double)num2 * num4));
				}
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
				renderTargetBitmap.Render(drawingVisual);
				renderTargetBitmap.Freeze();
				array[i] = new Frame(renderTargetBitmap, 100, 203);
			}
			return array;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private Screen? ResolveNestHome(Screen? initial = null)
	{
		Screen[] allScreens = Screen.AllScreens;
		if (_nestHomeMonitor == null)
		{
			Screen screen = initial ?? Screen.PrimaryScreen ?? allScreens.FirstOrDefault();
			if (screen != null)
			{
				_nestHomeMonitor = screen.DeviceName;
				SaveNestPosition();
			}
			return screen;
		}
		return allScreens.FirstOrDefault((Screen x) => x.DeviceName == _nestHomeMonitor) ?? Screen.PrimaryScreen ?? allScreens.FirstOrDefault();
	}

	private static bool NestCanWalk(WorkArea a, WorkArea b, int y, int intoY, int direction)
	{
		if (TaskbarLane.AreSideNeighbors(a, b, direction))
		{
			return TaskbarLane.CanBridge(a, b, y, intoY, direction);
		}
		return false;
	}

	private static Screen? NestNextScreen(Screen source, Screen home, int width, int height)
	{
		Screen[] allScreens = Screen.AllScreens;
		HashSet<string> hashSet = new HashSet<string> { source.DeviceName };
		Queue<(Screen, Screen)> queue = new Queue<(Screen, Screen)>();
		queue.Enqueue((source, null));
		(Screen, Screen) result;
		while (queue.TryDequeue(out result))
		{
			if (result.Item1.DeviceName == home.DeviceName)
			{
				return result.Item2;
			}
			int? lane = GetLane(result.Item1, width, height);
			if (!lane.HasValue)
			{
				continue;
			}
			int valueOrDefault = lane.GetValueOrDefault();
			Screen[] array = allScreens;
			foreach (Screen screen in array)
			{
				if (hashSet.Contains(screen.DeviceName))
				{
					continue;
				}
				lane = GetLane(screen, width, height);
				if (lane.HasValue)
				{
					int valueOrDefault2 = lane.GetValueOrDefault();
					int direction = ((screen.Bounds.Left >= result.Item1.Bounds.Left) ? 1 : (-1));
					if (NestCanWalk(AsWorkArea(result.Item1.WorkingArea), AsWorkArea(screen.WorkingArea), valueOrDefault, valueOrDefault2, direction))
					{
						hashSet.Add(screen.DeviceName);
						queue.Enqueue((screen, result.Item2 ?? screen));
					}
				}
			}
		}
		return null;
	}

	private static bool AutoNestDue(int energy)
	{
		return energy < 25;
	}

	private static bool CanNestRest(int energy)
	{
		return energy < 85;
	}

	private static bool NestRestComplete(int energy)
	{
		return energy >= 100;
	}

	private void RefuseNestRest(long now)
	{
		if (now - _nestRestRefusalAt >= 3500)
		{
			_nestRestRefusalAt = now;
			AppendPersistentBubble("我还精神着呢，先不睡啦。");
		}
	}

	private void RequestNest(long now, bool manual = false)
	{
		if (!CanNestRest(DoulongEnergy()))
		{
			if (manual)
			{
				RefuseNestRest(now);
			}
		}
		else
		{
			if (NestBusy() || !TryGetPetRect(out var rect))
			{
				return;
			}
			if (_nestFrames == null)
			{
				_nestFrames = LoadNestFrames();
			}
			if (_nestFrames == null)
			{
				_nestNext = now + 720000;
				if (_nestAction != null)
				{
					_nestAction.IsEnabled = false;
				}
				if (_autoNest != null)
				{
					_autoNest.IsEnabled = false;
				}
				return;
			}
			Screen screen = Screen.FromRectangle(rect);
			Screen screen2 = ResolveNestHome(screen);
			if (screen2 == null)
			{
				return;
			}
			WorkArea workArea = AsWorkArea(screen2.WorkingArea);
			if (RoamGeometry.CanFit(workArea, rect.Width, rect.Height) && GetLane(screen2, rect.Width, rect.Height).HasValue && (!(screen2.DeviceName != screen.DeviceName) || NestNextScreen(screen, screen2, rect.Width, rect.Height) != null))
			{
				EndRoam(now);
				_nestScreen = screen2;
				_nestWalkFrom = screen.DeviceName;
				_nestWalkInto = null;
				_nestGoal = NestHomeX(workArea, rect.Width, _nestHomeRatio);
				_nestPhase = NestPhase.Walking;
				_nestPhaseAt = now;
				_nestFrame = -1;
				_nestNext = now + 20000;
				if (_nestAction != null)
				{
					_nestAction.Header = "叫醒豆龙";
				}
				SetState((_nestGoal < rect.X) ? "left" : "right", now);
			}
		}
	}

	private void WakeNest(long now, bool animate = false)
	{
		_nestDropScreen = null;
		if (!NestActive)
		{
			return;
		}
		bool flag = animate;
		if (flag)
		{
			flag = (uint)(_nestPhase - 2) <= 1u;
		}
		if (flag)
		{
			_nestPhase = NestPhase.Waking;
			_nestPhaseAt = now;
			PaintNest(7);
			return;
		}
		_nestPhase = NestPhase.Awake;
		_nestScreen = null;
		_nestWalkFrom = null;
		_nestWalkInto = null;
		_nestFrame = -1;
		_nestNext = now + 20000;
		if (_nestAction != null)
		{
			_nestAction.Header = "回小窝休息";
		}
		SaveCareIfChanged();
		EndRoam(now);
		SetState("idle", now);
		_nextRoam = now + 4500;
	}

	private void PaintNest(int frame)
	{
		if (_nestFrame != frame && _nestFrames != null)
		{
			_nestFrame = frame;
			SetRenderedFrame(_nestFrames[frame]);
		}
	}

	private static int NestSleepFrame(long elapsed)
	{
		long num = elapsed % 3200;
		if (num < 1750)
		{
			if (num < 900)
			{
				return 4;
			}
			return 5;
		}
		if (num < 2600)
		{
			return 6;
		}
		return 5;
	}

	private bool UpdateNest(long now)
	{
		if (_nestPointerDown && _nestPointerOccupied)
		{
			return true;
		}
		if (_nestPhase == NestPhase.Awake)
		{
			if (_nestDropScreen != null && TrySettleNestDrop(now))
			{
				return true;
			}
			if (_nestPointerDown)
			{
				int? goalX = _goalX;
				if (goalX.HasValue)
				{
					EndRoam(now);
				}
				return true;
			}
			System.Windows.Controls.MenuItem autoNest = _autoNest;
			if (!GameQuietActive && autoNest != null && autoNest.IsEnabled && autoNest.IsChecked && now >= _nestNext && AutoNestDue(DoulongEnergy()))
			{
				_nestNext = now + 3500;
				RequestNest(now);
			}
			return false;
		}
		if (!TryGetPetRect(out var rect) || _nestScreen == null)
		{
			WakeNest(now);
			return false;
		}
		Screen screen = Screen.FromRectangle(rect);
		Screen screen2;
		int valueOrDefault;
		bool flag;
		Screen screen4;
		int num;
		if (_nestPhase == NestPhase.Walking)
		{
			if (_menu.IsOpen)
			{
				return true;
			}
			if (NestBusy() || !CanNestRest(DoulongEnergy()) || now - _nestPhaseAt >= 180000)
			{
				WakeNest(now);
				return false;
			}
			Screen[] allScreens = Screen.AllScreens;
			screen2 = allScreens.FirstOrDefault((Screen s) => s.DeviceName == _nestScreen.DeviceName);
			Screen screen3 = allScreens.FirstOrDefault((Screen s) => s.DeviceName == _nestWalkFrom);
			if (screen2 != null && screen3 != null)
			{
				int? lane = GetLane(screen3, rect.Width, rect.Height);
				if (lane.HasValue)
				{
					valueOrDefault = lane.GetValueOrDefault();
					flag = screen3.DeviceName == screen2.DeviceName;
					screen4 = null;
					if (flag)
					{
						num = NestHomeX(AsWorkArea(screen2.WorkingArea), rect.Width, _nestHomeRatio);
						goto IL_0472;
					}
					screen4 = ((_nestWalkInto == null) ? NestNextScreen(screen3, screen2, rect.Width, rect.Height) : allScreens.FirstOrDefault((Screen s) => s.DeviceName == _nestWalkInto));
					if (screen4 != null)
					{
						lane = GetLane(screen4, rect.Width, rect.Height);
						if (lane.HasValue)
						{
							int valueOrDefault2 = lane.GetValueOrDefault();
							int direction = ((screen4.Bounds.Left >= screen3.Bounds.Left) ? 1 : (-1));
							if (!NestCanWalk(AsWorkArea(screen3.WorkingArea), AsWorkArea(screen4.WorkingArea), valueOrDefault, valueOrDefault2, direction))
							{
								WakeNest(now);
								return false;
							}
							_nestWalkInto = screen4.DeviceName;
							num = TaskbarLane.TransferEdgeX(AsWorkArea(screen4.WorkingArea), rect.Width, direction, entering: true);
							goto IL_0472;
						}
					}
					WakeNest(now);
					return false;
				}
			}
			WakeNest(now);
			return false;
		}
		if (!(screen.DeviceName != _nestScreen.DeviceName) && !(screen.Bounds != _nestScreen.Bounds))
		{
			int? lane2 = GetLane(screen, rect.Width, rect.Height);
			if (lane2.HasValue)
			{
				int valueOrDefault3 = lane2.GetValueOrDefault();
				if (_nestPhase == NestPhase.Waking)
				{
					if (now - _nestPhaseAt >= 450)
					{
						WakeNest(now);
						return false;
					}
					PaintNest(7);
					return true;
				}
				int num2 = NestHomeX(AsWorkArea(screen.WorkingArea), rect.Width, _nestHomeRatio);
				if (rect.X != num2 || rect.Y != valueOrDefault3)
				{
					MoveNative(num2, valueOrDefault3);
				}
				long num3 = now - _nestPhaseAt;
				if (_nestPhase == NestPhase.Settling)
				{
					if (num3 < 1150)
					{
						PaintNest((num3 < 350) ? 1 : ((num3 < 750) ? 2 : 3));
						return true;
					}
					_nestPhase = NestPhase.Asleep;
					_nestPhaseAt = now;
					num3 = 0L;
				}
				if (NestRestComplete(DoulongEnergy()))
				{
					WakeNest(now, animate: true);
					return true;
				}
				PaintNest(NestSleepFrame(num3));
				return true;
			}
		}
		WakeNest(now);
		return false;
		IL_0472:
		string text = ((num < rect.X) ? "left" : "right");
		if (num != rect.X && _state != text)
		{
			SetState(text, now);
		}
		int num4 = RoamGeometry.Step(rect.X, num, 6);
		MoveNative(num4, valueOrDefault);
		if (num4 == num)
		{
			if (flag)
			{
				_nestScreen = screen2;
				_nestPhase = NestPhase.Settling;
				_nestPhaseAt = now;
				PaintNest(1);
				UpdateEmptyNest();
			}
			else
			{
				_nestWalkFrom = screen4.DeviceName;
				_nestWalkInto = null;
			}
		}
		else if (now >= _frameUntil)
		{
			_index = (_index + 1) % _strips[_state].Length;
			ShowFrame(now);
		}
		return true;
	}

	private void ConfigureEmptyNest()
	{
		_emptyNestClock.Tick += delegate
		{
			UpdateEmptyNest();
		};
		base.ContentRendered += delegate
		{
			_emptyNestClock.Start();
			base.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(UpdateEmptyNest));
		};
		base.Closed += delegate
		{
			_emptyNestDraining = true;
			_emptyNestClock.Stop();
			_emptyNest?.Close();
			_emptyNest = null;
		};
	}

	private void UpdateEmptyNest()
	{
		if (WorkShiftOpen || _emptyNestDraining)
		{
			return;
		}
		if (GameQuietActive || !EmptyNestWanted || !TryGetPetRect(out var rect))
		{
			Window emptyNest = _emptyNest;
			if (emptyNest != null && emptyNest.IsVisible)
			{
				_emptyNest.Hide();
			}
			_emptyNestPlacement = null;
			return;
		}
		if (_nestFrames == null)
		{
			if (_nestArtTried)
			{
				return;
			}
			_nestArtTried = true;
			_nestFrames = LoadNestFrames();
			if (_nestFrames == null)
			{
				return;
			}
		}
		Screen screen = ((_nestPointerDown && _nestDragScreen != null) ? _nestDragScreen : ResolveNestHome(Screen.FromRectangle(rect)));
		if (screen == null)
		{
			return;
		}
		WorkArea workArea = AsWorkArea(screen.WorkingArea);
		if (RoamGeometry.CanFit(workArea, rect.Width, rect.Height))
		{
			int? lane = GetLane(screen, rect.Width, rect.Height);
			if (lane.HasValue)
			{
				int valueOrDefault = lane.GetValueOrDefault();
				System.Drawing.Rectangle rectangle = new System.Drawing.Rectangle(NestHomeX(workArea, rect.Width, _nestPointerDown ? _nestDragRatio : _nestHomeRatio), valueOrDefault, rect.Width, rect.Height);
				if (_emptyNest == null)
				{
					Frame empty = _nestFrames[0];
					FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(empty.Bitmap, PixelFormats.Bgra32, null, 0.0);
					_nestMaskWidth = formatConvertedBitmap.PixelWidth;
					_nestMaskHeight = formatConvertedBitmap.PixelHeight;
					_nestMaskBottom = empty.AlphaBottom;
					_nestMask = new byte[_nestMaskWidth * _nestMaskHeight * 4];
					formatConvertedBitmap.CopyPixels(_nestMask, formatConvertedBitmap.PixelWidth * 4, 0);
					System.Windows.Controls.Image art = new System.Windows.Controls.Image
					{
						Source = empty.Bitmap,
						Stretch = Stretch.Uniform
					};
					TranslateTransform shift = new TranslateTransform();
					art.RenderTransform = shift;
					art.SizeChanged += delegate
					{
						shift.Y = TaskbarLane.FootShift(empty.Bitmap.PixelHeight, empty.AlphaBottom, Math.Min(art.ActualHeight, art.ActualWidth * (double)empty.Bitmap.PixelHeight / (double)empty.Bitmap.PixelWidth));
					};
					Grid wrap = new Grid
					{
						ClipToBounds = true
					};
					wrap.Children.Add(art);
					Window window = new Window
					{
						Title = "豆龙的小窝",
						WindowStyle = WindowStyle.None,
						AllowsTransparency = true,
						ShowActivated = false,
						ShowInTaskbar = false,
						Focusable = false,
						Topmost = true,
						ResizeMode = ResizeMode.NoResize,
						WindowStartupLocation = WindowStartupLocation.Manual,
						Left = -10000.0,
						Top = -10000.0,
						Width = base.Width,
						Height = base.Height,
						Background = System.Windows.Media.Brushes.Transparent,
						Content = wrap
					};
					window.PreviewMouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
					{
						if (!NestActive)
						{
							System.Drawing.Rectangle? emptyNestPlacement2 = _emptyNestPlacement;
							if (emptyNestPlacement2.HasValue)
							{
								System.Drawing.Rectangle valueOrDefault2 = emptyNestPlacement2.GetValueOrDefault();
								if (BeginNestPointer(wrap, valueOrDefault2, occupied: false))
								{
									e.Handled = true;
								}
							}
						}
					};
					window.PreviewMouseMove += delegate(object _, System.Windows.Input.MouseEventArgs e)
					{
						if (_nestPointerTarget == wrap && e.LeftButton == MouseButtonState.Pressed)
						{
							UpdateNestDrag(System.Windows.Forms.Cursor.Position);
							e.Handled = true;
						}
					};
					window.PreviewMouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
					{
						if (_nestPointerTarget == wrap)
						{
							UpdateNestDrag(System.Windows.Forms.Cursor.Position);
							EndNestPointer(wrap, clickAllowed: true);
							e.Handled = true;
						}
					};
					wrap.LostMouseCapture += delegate
					{
						LostNestCapture(wrap);
					};
					window.SourceInitialized += delegate
					{
						nint handle2 = new WindowInteropHelper(window).Handle;
						PlaySetWindowLong(handle2, -20, PlayGetWindowLong(handle2, -20) | 0x8000000 | 0x80);
						_emptyNestSource = HwndSource.FromHwnd(handle2);
						_emptyNestSource?.AddHook(EmptyNestHit);
					};
					window.Closed += delegate
					{
						_emptyNestSource?.RemoveHook(EmptyNestHit);
						_emptyNestSource = null;
						_emptyNest = null;
						_emptyNestPlacement = null;
					};
					_emptyNest = window;
				}
				bool flag = !_emptyNest.IsVisible;
				if (flag)
				{
					_emptyNest.Show();
				}
				nint handle = new WindowInteropHelper(_emptyNest).Handle;
				if (handle == IntPtr.Zero)
				{
					return;
				}
				int num = PlayGetWindowLong(handle, -20);
				int num2 = num & -33;
				if (num != num2)
				{
					PlaySetWindowLong(handle, -20, num2);
				}
				if (!flag)
				{
					System.Drawing.Rectangle? emptyNestPlacement = _emptyNestPlacement;
					System.Drawing.Rectangle rectangle2 = rectangle;
					if (emptyNestPlacement.HasValue && !(emptyNestPlacement.GetValueOrDefault() != rectangle2) && !DesktopFixtureAbovePet(handle, _handle))
					{
						return;
					}
				}
				SetWindowPos(handle, (_handle == IntPtr.Zero) ? new IntPtr(-1) : _handle, rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height, 528u);
				_emptyNestPlacement = rectangle;
				return;
			}
		}
		Window emptyNest2 = _emptyNest;
		if (emptyNest2 != null && emptyNest2.IsVisible)
		{
			_emptyNest.Hide();
		}
		_emptyNestPlacement = null;
	}

	private void UpdateNestDrag(System.Drawing.Point current)
	{
		if (_nestDragScreen == null)
		{
			return;
		}
		System.Drawing.Rectangle rect;
		System.Drawing.Rectangle? rectangle = ((_nestPointerOccupied && TryGetPetRect(out rect)) ? new System.Drawing.Rectangle?(rect) : _emptyNestPlacement);
		if (!rectangle.HasValue)
		{
			return;
		}
		System.Drawing.Rectangle valueOrDefault = rectangle.GetValueOrDefault();
		System.Drawing.Size dragSize = SystemInformation.DragSize;
		if (_nestDragging || NestIsDrag(_nestPointerStart, current, dragSize.Width / 2, dragSize.Height / 2))
		{
			_nestDragging = true;
			Screen screen = Screen.FromPoint(current);
			if (screen.DeviceName != _nestDragScreen.DeviceName && TaskbarLane.PointerEntered(AsWorkArea(screen.Bounds), current.X, current.Y) && GetLane(screen, valueOrDefault.Width, valueOrDefault.Height).HasValue)
			{
				_nestDragScreen = screen;
			}
			_nestDragRatio = NestRatioAt(AsWorkArea(_nestDragScreen.WorkingArea), valueOrDefault.Width, current.X - _nestPointerOffset);
			if (_nestPointerOccupied)
			{
				MoveOccupiedNest(_nestDragScreen, _nestDragRatio);
			}
			else
			{
				UpdateEmptyNest();
			}
		}
	}

	private void EndNestPointer(UIElement target, bool clickAllowed)
	{
		if (!_nestPointerDown || _nestPointerTarget != target)
		{
			return;
		}
		bool nestDragging = _nestDragging;
		bool nestPointerOccupied = _nestPointerOccupied;
		Screen nestDragScreen = _nestDragScreen;
		_nestPointerDown = (_nestDragging = (_nestPointerOccupied = false));
		_nestPointerTarget = null;
		_nestDragScreen = null;
		if (target.IsMouseCaptured)
		{
			target.ReleaseMouseCapture();
		}
		if (nestDragging && clickAllowed && nestDragScreen != null)
		{
			_nestHomeMonitor = nestDragScreen.DeviceName;
			_nestHomeRatio = _nestDragRatio;
			if (nestPointerOccupied)
			{
				_nestScreen = nestDragScreen;
			}
			SaveNestPosition();
		}
		if (nestDragging)
		{
			if (nestPointerOccupied)
			{
				Screen nestScreen = _nestScreen;
				if (nestScreen != null)
				{
					MoveOccupiedNest(nestScreen, _nestHomeRatio);
					return;
				}
			}
			if (!nestPointerOccupied)
			{
				UpdateEmptyNest();
			}
		}
		else if (clickAllowed)
		{
			if (nestPointerOccupied)
			{
				WakeNest(Environment.TickCount64, animate: true);
			}
			else if (!ActivityAway && !NestActive)
			{
				RequestNest(Environment.TickCount64);
			}
		}
	}

	private void SaveNestPosition()
	{
		string text = null;
		try
		{
			if (!SafeNestMonitor(_nestHomeMonitor))
			{
				return;
			}
			DirectoryInfo directoryInfo = Directory.CreateDirectory(System.IO.Path.GetDirectoryName(NestHomeFile));
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) == 0 && (!File.Exists(NestHomeFile) || (File.GetAttributes(NestHomeFile) & FileAttributes.ReparsePoint) == 0))
			{
				text = System.IO.Path.Combine(directoryInfo.FullName, "nest-home-" + Guid.NewGuid().ToString("N") + ".tmp");
				using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					byte[] array = JsonSerializer.SerializeToUtf8Bytes(new NestHome(_nestHomeMonitor, _nestHomeRatio));
					fileStream.Write(array);
					fileStream.Flush(flushToDisk: true);
				}
				File.Move(text, NestHomeFile, overwrite: true);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			if (text != null)
			{
				try
				{
					File.Delete(text);
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
	}

	private static bool DesktopFixtureAbovePet(nint fixture, nint pet)
	{
		if (pet == IntPtr.Zero || fixture == IntPtr.Zero || pet == fixture)
		{
			return false;
		}
		nint num = DesktopFixtureNeighbor(pet, 3u);
		int num2 = 0;
		while (num2 < 256 && num != IntPtr.Zero)
		{
			if (num == fixture)
			{
				return true;
			}
			num2++;
			num = DesktopFixtureNeighbor(num, 3u);
		}
		return false;
	}

	private static bool PositionDesktopFixtureBehindPet(nint fixture, nint pet, int x, int y, int w, int h, bool geometryChanged)
	{
		if (fixture == IntPtr.Zero || fixture == pet)
		{
			return false;
		}
		if (!geometryChanged)
		{
			if (!DesktopFixtureAbovePet(fixture, pet))
			{
				return true;
			}
			return SetWindowPos(fixture, pet, 0, 0, 0, 0, 531u);
		}
		return SetWindowPos(fixture, (pet == IntPtr.Zero) ? new IntPtr(-1) : pet, x, y, w, h, 528u);
	}

	[DllImport("user32.dll", EntryPoint = "GetWindow")]
	private static extern nint DesktopFixtureNeighbor(nint handle, uint command);

	private nint EmptyNestHit(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
	{
		if (msg != 132)
		{
			return IntPtr.Zero;
		}
		handled = true;
		if (NestActive || _nestMask == null || !GetWindowRect(hwnd, out var rect))
		{
			return new IntPtr(-1);
		}
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		if (!NestPointerGeometry.TryProject(rect.Right - rect.Left, rect.Bottom - rect.Top, _nestMaskWidth, _nestMaskHeight, _nestMaskBottom, position.X - rect.Left, position.Y - rect.Top, out var pixelX, out var pixelY) || _nestMask[(pixelY * _nestMaskWidth + pixelX) * 4 + 3] < 24)
		{
			return new IntPtr(-1);
		}
		return new IntPtr(1);
	}

	private static bool NestDropHits(System.Drawing.Rectangle pet, System.Drawing.Rectangle bed)
	{
		if (pet.Width <= 0 || pet.Height <= 0 || bed.Width <= 0 || bed.Height <= 0)
		{
			return false;
		}
		int num = pet.Left + pet.Width / 2;
		int num2 = Math.Max(1, (int)Math.Round((double)bed.Width * 0.2));
		if (num >= bed.Left + num2 && num <= bed.Right - num2 && Math.Abs((long)pet.Bottom - (long)bed.Bottom) <= Math.Max(2, bed.Height / 18))
		{
			return (double)(Math.Min(pet.Right, bed.Right) - Math.Max(pet.Left, bed.Left)) >= (double)Math.Min(pet.Width, bed.Width) * 0.6;
		}
		return false;
	}

	private bool NestDropAnchor(Screen requested, out int x, out int y)
	{
		x = (y = 0);
		if (!NestActive && !NestBusy() && !_nestPointerDown)
		{
			Window emptyNest = _emptyNest;
			if (emptyNest != null && emptyNest.IsVisible && _nestFrames != null && TryGetPetRect(out var rect) && !(Screen.FromRectangle(rect).DeviceName != requested.DeviceName) && !(ResolveNestHome(requested)?.DeviceName != requested.DeviceName))
			{
				WorkArea workArea = AsWorkArea(requested.WorkingArea);
				if (RoamGeometry.CanFit(workArea, rect.Width, rect.Height))
				{
					int? lane = GetLane(requested, rect.Width, rect.Height);
					if (lane.HasValue)
					{
						int valueOrDefault = lane.GetValueOrDefault();
						x = NestHomeX(workArea, rect.Width, _nestHomeRatio);
						y = valueOrDefault;
						return NestDropHits(rect, new System.Drawing.Rectangle(x, y, rect.Width, rect.Height));
					}
				}
				return false;
			}
		}
		return false;
	}

	private void QueueNestDrop(Screen requested)
	{
		_nestDropScreen = (NestDropAnchor(requested, out var _, out var _) ? requested.DeviceName : null);
	}

	private bool TrySettleNestDrop(long now)
	{
		string device = _nestDropScreen;
		_nestDropScreen = null;
		Screen screen = Array.Find(Screen.AllScreens, (Screen s) => s.DeviceName == device);
		if (screen == null || !NestDropAnchor(screen, out var x, out var y))
		{
			return false;
		}
		if (!CanNestRest(DoulongEnergy()))
		{
			RefuseNestRest(now);
			return false;
		}
		EndRoam(now);
		MoveNative(x, y);
		_nestScreen = screen;
		_nestGoal = x;
		_nestFrame = -1;
		_nestPhaseAt = now;
		_nestNext = now + 720000;
		_nestPhase = NestPhase.Settling;
		if (_nestAction != null)
		{
			_nestAction.Header = "叫醒豆龙";
		}
		PaintNest(1);
		UpdateEmptyNest();
		return true;
	}

	internal static int CheckNestLogic()
	{
		if (!AutoNestDue(0) || !AutoNestDue(24) || AutoNestDue(25) || AutoNestDue(100) || !CanNestRest(84) || CanNestRest(85) || CanNestRest(100) || NestRestComplete(99) || !NestRestComplete(100))
		{
			return 90;
		}
		DoulongCareClock doulongCareClock = new DoulongCareClock(new DoulongCareSave(55, 73, 24));
		for (int i = 0; i < 228; i++)
		{
			doulongCareClock.Advance(1000L, sleeping: true);
		}
		if (doulongCareClock.State.Energy != 100 || doulongCareClock.State.Fullness != 55 || doulongCareClock.State.Mood != 73 || AutoNestDue(doulongCareClock.State.Energy))
		{
			return 91;
		}
		System.Drawing.Rectangle bed = new System.Drawing.Rectangle(-540, 800, 144, 156);
		if (!NestDropHits(new System.Drawing.Rectangle(-540, 800, 144, 156), bed) || !NestDropHits(new System.Drawing.Rectangle(-505, 800, 144, 156), bed) || NestDropHits(new System.Drawing.Rectangle(-475, 800, 144, 156), bed) || NestDropHits(new System.Drawing.Rectangle(-630, 800, 144, 156), bed) || NestDropHits(new System.Drawing.Rectangle(-540, 750, 144, 156), bed) || NestDropHits(new System.Drawing.Rectangle(-750, 800, 144, 156), bed))
		{
			return 94;
		}
		if (NestSleepFrame(0L) != 4 || NestSleepFrame(1000L) != 5 || NestSleepFrame(1800L) != 6 || NestSleepFrame(3200L) != 4)
		{
			return 98;
		}
		WorkArea work = new WorkArea(-1920, 0, 0, 1040);
		int num = NestHomeX(work, 144);
		if (num < work.Left || num + 144 > work.Right || RoamGeometry.Step(work.Left, num, 6) != work.Left + 6)
		{
			return 99;
		}
		for (int j = -2100; j <= 100; j += 7)
		{
			double ratio = NestRatioAt(work, 144, j);
			if (NestHomeX(work, 144, ratio) != Math.Clamp(j, work.Left, work.Right - 144))
			{
				return 96;
			}
		}
		if (NestIsDrag(new System.Drawing.Point(20, 20), new System.Drawing.Point(21, 21), 3, 3) || !NestIsDrag(new System.Drawing.Point(20, 20), new System.Drawing.Point(320, 20), 3, 3))
		{
			return 95;
		}
		WorkArea workArea = new WorkArea(-1920, 0, 0, 1040);
		WorkArea workArea2 = new WorkArea(0, 0, 1920, 1040);
		if (!NestCanWalk(workArea, workArea2, 882, 882, 1) || !NestCanWalk(workArea2, workArea, 882, 882, -1) || NestCanWalk(workArea, workArea2, 882, 872, 1) || NestCanWalk(workArea, new WorkArea(3, 0, 1920, 1040), 882, 882, 1) || NestCanWalk(workArea, new WorkArea(0, 1000, 1920, 2040), 882, 882, 1))
		{
			return 92;
		}
		NestHome nestHome = JsonSerializer.Deserialize<NestHome>(JsonSerializer.Serialize(new NestHome("Display-A", 0.3)));
		if (!UsableNestHome(nestHome) || nestHome.Monitor != "Display-A" || nestHome.Ratio != 0.3 || UsableNestHome(new NestHome("", 0.5)) || UsableNestHome(new NestHome("bad", 1.4)))
		{
			return 93;
		}
		Frame[] array = LoadNestFrames();
		if (array == null || array.Length != 8)
		{
			return 97;
		}
		return 0;
	}

	private void ConfigureNotebook()
	{
		_bookReminders = new BookReminders(System.IO.Path.Combine(BookFolder, "reminders.v1.json"));
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "豆龙手帐"
		};
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
		{
			Header = "提醒事项…"
		};
		System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem
		{
			Header = "备忘录…"
		};
		menuItem2.Click += delegate
		{
			OpenNotebook(memoFirst: false);
		};
		menuItem3.Click += delegate
		{
			OpenNotebook(memoFirst: true);
		};
		menuItem.Items.Add(menuItem2);
		menuItem.Items.Add(menuItem3);
		_menu.Items.Add(menuItem);
		_reminderPulse.Tick += delegate
		{
			FireBookReminders();
		};
		base.ContentRendered += delegate
		{
			_reminderPulse.Start();
			FireBookReminders();
			ClearOldReminderHandoffs();
			if (TestNotebookDelivery)
			{
				DispatcherTimer test = new DispatcherTimer(DispatcherPriority.Background)
				{
					Interval = TimeSpan.FromSeconds(3L)
				};
				test.Tick += delegate
				{
					test.Stop();
					BookReminder bookReminder = new BookReminder(Guid.NewGuid(), "这是一条手帐试提醒，确认桌宠气泡和聊天能同时收到。", DateTimeOffset.UtcNow, Shared: true, Shown: true);
					AppendPersistentBubble("到点啦！\n" + bookReminder.Text);
					SendBookReminder(bookReminder);
				};
				test.Start();
			}
		};
		base.Closed += delegate
		{
			_reminderPulse.Stop();
			_bookLife.Cancel();
		};
	}

	private void FireBookReminders()
	{
		BookReminders book = _bookReminders;
		if (book == null || !book.Ready)
		{
			return;
		}
		BookReminder[] array = book.Due(DateTimeOffset.Now);
		if (array.Length == 0)
		{
			return;
		}
		HashSet<Guid> ids = array.Select((BookReminder x) => x.Id).ToHashSet();
		if (!book.Save(book.Rows.Select((BookReminder bookReminder) => ids.Contains(bookReminder.Id) ? bookReminder with
		{
			Shown = true
		} : bookReminder).ToList()))
		{
			return;
		}
		BookReminder[] array2 = array;
		foreach (BookReminder r in array2)
		{
			bool failureShown = false;
			AppendPersistentBubble("到点啦！\n" + r.Text, null, "10 分钟后再叫我", delegate
			{
				switch (book.SnoozeShown(r.Id, DateTimeOffset.Now))
				{
				case BookSnoozeResult.Saved:
					_refreshReminderSheet?.Invoke();
					return true;
				case BookSnoozeResult.Missing:
					return false;
				default:
					if (!failureShown)
					{
						failureShown = true;
						AppendPersistentBubble("没能改到 10 分钟后，原提醒没变。可以再试一次。");
					}
					return false;
				}
			});
			if (r.Shared)
			{
				SendBookReminder(r);
			}
		}
		_refreshReminderSheet?.Invoke();
	}

	private static void ClearOldReminderHandoffs()
	{
		try
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(ReminderOutbox);
			if (!directoryInfo.Exists || (directoryInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return;
			}
			foreach (FileInfo item in directoryInfo.EnumerateFiles("*.json", SearchOption.TopDirectoryOnly))
			{
				if (Guid.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(item.Name), "N", out var _) && (item.Attributes & FileAttributes.ReparsePoint) == 0 && DateTime.UtcNow - item.LastWriteTimeUtc > TimeSpan.FromMinutes(8L))
				{
					File.Delete(item.FullName);
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	private async Task SendBookReminder(BookReminder r)
	{
		if (string.IsNullOrWhiteSpace(_chatAccess))
		{
			return;
		}
		System.Windows.Controls.MenuItem syncToggle = _syncToggle;
		if (syncToggle == null || !syncToggle.IsChecked)
		{
			return;
		}
		string file = null;
		try
		{
			ClearOldReminderHandoffs();
			DirectoryInfo directoryInfo = Directory.CreateDirectory(ReminderOutbox);
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return;
			}
			string text = r.Id.ToString("N");
			string text2 = System.IO.Path.Combine(directoryInfo.FullName, text + ".json");
			using (FileStream utf8Json = new FileStream(text2, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				file = text2;
				JsonSerializer.Serialize(utf8Json, new
				{
					id = r.Id,
					message = r.Text,
					requestedUtc = DateTimeOffset.UtcNow,
					shared = true
				});
			}
			using CancellationTokenSource job = CancellationTokenSource.CreateLinkedTokenSource(_bookLife.Token);
			job.CancelAfter(TimeSpan.FromMinutes(5L));
			using HttpResponseMessage sent = await ChatSubmit(_chatAccess, r.Id, "@doulong/reminder/v1:" + text, job.Token);
			if (!sent.IsSuccessStatusCode)
			{
				return;
			}
			while (_syncToggle?.IsChecked ?? false)
			{
				await Task.Delay(3000, job.Token);
				using HttpRequestMessage req = PetChatRequest(HttpMethod.Get, "desktop/v1/messages/" + r.Id.ToString("D"));
				using HttpResponseMessage response = await ChatHttp.SendAsync(req, job.Token);
				HttpStatusCode statusCode = response.StatusCode;
				if ((statusCode == HttpStatusCode.Forbidden || statusCode == HttpStatusCode.Gone) ? true : false)
				{
					return;
				}
				if (!response.IsSuccessStatusCode)
				{
					continue;
				}
				using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync(job.Token));
				JsonElement rootElement = jsonDocument.RootElement;
				if (rootElement.TryGetProperty("id", out var value) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var value2) && value2 == r.Id && rootElement.TryGetProperty("state", out var value3) && value3.ValueEquals("replied") && rootElement.TryGetProperty("room_verified", out var value4) && value4.ValueKind == JsonValueKind.True)
				{
					return;
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			if (file != null)
			{
				try
				{
					File.Delete(file);
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
	}

	private static TextBlock BookText(string text, double size, System.Windows.Media.Brush brush, bool strong = false)
	{
		TextBlock textBlock = PetText(text, size, brush);
		if (strong)
		{
			textBlock.FontWeight = FontWeights.SemiBold;
		}
		return textBlock;
	}

	private static System.Windows.Controls.Button BookButton(string label, bool primary = false)
	{
		System.Windows.Controls.Button obj = new System.Windows.Controls.Button
		{
			Content = label,
			Template = CandyTemplate("Candy"),
			FontFamily = PetFont,
			FontSize = 13.0,
			FontWeight = FontWeights.SemiBold,
			MinHeight = 35.0,
			MinWidth = 34.0,
			Padding = new Thickness(14.0, 5.0, 14.0, 4.0),
			Cursor = System.Windows.Input.Cursors.Hand
		};
		PaintCandy(obj, primary);
		obj.Margin = new Thickness(0.0, 0.0, 7.0, 0.0);
		AutomationProperties.SetName(obj, label);
		return obj;
	}

	private void OpenNotebook(bool memoFirst)
	{
		if (_notebook != null)
		{
			if (_notebook.Tag is Action<bool> action)
			{
				action(memoFirst);
			}
			_notebook.Activate();
			return;
		}
		Grid grid = new Grid
		{
			Background = CandyBrush("Sky"),
			Margin = new Thickness(0.0)
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(64.0)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		Grid grid2 = new Grid
		{
			Margin = new Thickness(21.0, 7.0, 14.0, 7.0),
			Background = System.Windows.Media.Brushes.Transparent
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(49.0)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		System.Windows.Controls.Image image = new System.Windows.Controls.Image();
		Doulong03.Visual.MenuPortrait(image, _strips["idle"][0].Bitmap, this);
		image.Width = 39.0;
		image.Height = 39.0;
		image.Stretch = Stretch.Uniform;
		System.Windows.Controls.Image child = image;
		Border element = new Border
		{
			Background = System.Windows.Media.Brushes.White,
			Width = 46.0,
			Height = 46.0,
			CornerRadius = new CornerRadius(23.0),
			Child = child
		};
		grid2.Children.Add(element);
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(7.0, 0.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(BookText("豆龙手帐  ✦", 22.0, BookCover, strong: true));
		Grid.SetColumn(stackPanel, 1);
		grid2.Children.Add(stackPanel);
		System.Windows.Controls.Button close = BookButton("×");
		close.Width = 34.0;
		close.Height = 34.0;
		close.MinWidth = 34.0;
		close.FontSize = 19.0;
		close.Padding = new Thickness(0.0);
		close.Margin = new Thickness(0.0);
		close.VerticalAlignment = VerticalAlignment.Center;
		AutomationProperties.SetName(close, "合上手帐");
		Grid.SetColumn(close, 2);
		grid2.Children.Add(close);
		grid.Children.Add(grid2);
		Grid grid3 = new Grid
		{
			Background = Tone(251, 246, byte.MaxValue),
			Margin = new Thickness(9.0, 0.0, 9.0, 9.0)
		};
		grid3.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(49.0)
		});
		grid3.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		Border element2 = new Border
		{
			Width = 5.0,
			Background = BookBookmark,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
			Margin = new Thickness(7.0, 0.0, 0.0, 0.0),
			IsHitTestVisible = false
		};
		Grid.SetRowSpan(element2, 2);
		grid3.Children.Add(element2);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			Margin = new Thickness(24.0, 10.0, 8.0, 4.0)
		};
		System.Windows.Controls.Button rem = BookButton("提醒事项");
		System.Windows.Controls.Button memo = BookButton("备忘录");
		stackPanel2.Children.Add(rem);
		stackPanel2.Children.Add(memo);
		grid3.Children.Add(stackPanel2);
		ContentControl body = new ContentControl
		{
			Margin = new Thickness(23.0, 6.0, 15.0, 12.0),
			HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch,
			VerticalContentAlignment = VerticalAlignment.Stretch
		};
		Grid.SetRow(body, 1);
		grid3.Children.Add(body);
		Grid.SetRow(grid3, 1);
		grid.Children.Add(grid3);
		Border content = new Border
		{
			Background = CandyBrush("Sky"),
			BorderBrush = Tone(181, 148, 218),
			BorderThickness = new Thickness(3.0),
			CornerRadius = new CornerRadius(13.0),
			Child = grid
		};
		Window window = new Window
		{
			Owner = this,
			Title = "豆龙手帐",
			Width = 776.0,
			Height = 592.0,
			MinWidth = 692.0,
			MinHeight = 525.0,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			ShowInTaskbar = false,
			Topmost = true,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.CanResize,
			Content = content,
			FontFamily = PetFont,
			UseLayoutRounding = true,
			Background = BookCover
		};
		WindowChrome.SetWindowChrome(window, new WindowChrome
		{
			CaptionHeight = 0.0,
			UseAeroCaptionButtons = false,
			GlassFrameThickness = new Thickness(0.0),
			ResizeBorderThickness = new Thickness(6.0),
			CornerRadius = new CornerRadius(13.0)
		});
		WindowChrome.SetIsHitTestVisibleInChrome(close, hitTestVisible: true);
		UseDragHeader(window, grid2, "notebook", () => close.IsMouseOver);
		FrameworkElement reminderSheet = null;
		FrameworkElement memoSheet = null;
		window.Tag = new Action<bool>(Show);
		rem.Click += delegate
		{
			Show(wantMemo: false);
		};
		memo.Click += delegate
		{
			Show(wantMemo: true);
		};
		close.Click += delegate
		{
			window.Close();
		};
		window.Closing += delegate(object? _, CancelEventArgs e)
		{
			if (memoSheet != null && !MemoCanClose())
			{
				e.Cancel = true;
			}
		};
		window.Closed += delegate
		{
			_notebook = null;
			_refreshReminderSheet = null;
		};
		window.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				window.Close();
				e.Handled = true;
			}
		};
		_notebook = window;
		Show(memoFirst);
		window.Show();
		void Show(bool wantMemo)
		{
			body.Content = (wantMemo ? (memoSheet ?? (memoSheet = BuildMemoPage())) : (reminderSheet ?? (reminderSheet = BuildReminderPage())));
			PaintCandy(memo, wantMemo);
			PaintCandy(rem, !wantMemo);
		}
	}

	private FrameworkElement BuildReminderPage()
	{
		BookReminders book = _bookReminders;
		Grid obj = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				},
				new ColumnDefinition
				{
					Width = new GridLength(338.0)
				}
			}
		};
		Border border = new Border
		{
			Background = System.Windows.Media.Brushes.White,
			BorderBrush = BookRule,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(13.0, 10.0, 13.0, 9.0),
			Margin = new Thickness(0.0, 0.0, 12.0, 0.0)
		};
		Grid grid = new Grid
		{
			RowDefinitions = 
			{
				new RowDefinition
				{
					Height = GridLength.Auto
				},
				new RowDefinition
				{
					Height = new GridLength(1.0, GridUnitType.Star)
				}
			}
		};
		TextBlock textBlock = BookText("待办清单", 16.0, BookCover, strong: true);
		textBlock.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
		grid.Children.Add(textBlock);
		System.Windows.Controls.ListBox list = new System.Windows.Controls.ListBox
		{
			Background = System.Windows.Media.Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch
		};
		AutomationProperties.SetName(list, "提醒清单");
		Grid.SetRow(list, 1);
		grid.Children.Add(list);
		border.Child = grid;
		obj.Children.Add(border);
		StackPanel form = new StackPanel
		{
			Margin = new Thickness(8.0, 4.0, 3.0, 0.0)
		};
		ScrollViewer child = new ScrollViewer
		{
			Content = form,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		Border element = new Border
		{
			Child = child,
			Background = System.Windows.Media.Brushes.White,
			BorderBrush = BookRule,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(9.0)
		};
		Grid.SetColumn(element, 1);
		obj.Children.Add(element);
		TextBlock heading = BookText("写下一件事", 17.0, BookCover, strong: true);
		form.Children.Add(heading);
		Label("要做什么");
		System.Windows.Controls.TextBox title = Field("要做什么", 180);
		title.AcceptsReturn = true;
		title.Height = 55.0;
		title.TextWrapping = TextWrapping.Wrap;
		title.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		form.Children.Add(title);
		Label("什么时候提醒");
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		form.Children.Add(stackPanel);
		DatePicker day = new DatePicker
		{
			Width = 148.0,
			BorderBrush = BookRule,
			Background = System.Windows.Media.Brushes.White,
			FontSize = 14.0,
			Language = XmlLanguage.GetLanguage("zh-CN"),
			Foreground = BookCover
		};
		AutomationProperties.SetName(day, "提醒日期");
		stackPanel.Children.Add(day);
		System.Windows.Controls.TextBox time = Field("时间，使用 24 小时制", 5);
		time.Width = 72.0;
		time.Margin = new Thickness(7.0, 0.0, 0.0, 0.0);
		stackPanel.Children.Add(time);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 7.0, 0.0, 0.0)
		};
		form.Children.Add(wrapPanel);
		System.Windows.Controls.Button button = BookButton("10分钟");
		System.Windows.Controls.Button button2 = BookButton("30分钟");
		System.Windows.Controls.Button button3 = BookButton("明早9点");
		wrapPanel.Children.Add(button);
		wrapPanel.Children.Add(button2);
		wrapPanel.Children.Add(button3);
		System.Windows.Controls.CheckBox share = new System.Windows.Controls.CheckBox
		{
			Content = "也发到豆龙对话",
			IsEnabled = !string.IsNullOrWhiteSpace(_chatAccess),
			Foreground = BookCover,
			Margin = new Thickness(1.0, 14.0, 0.0, 5.0)
		};
		form.Children.Add(share);
		TextBlock status = BookText("", 12.0, BookSepia);
		status.Margin = new Thickness(0.0, 5.0, 0.0, 8.0);
		AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
		form.Children.Add(status);
		WrapPanel wrapPanel2 = new WrapPanel();
		System.Windows.Controls.Button add = BookButton("记下来", primary: true);
		System.Windows.Controls.Button button4 = BookButton("新建");
		System.Windows.Controls.Button del = BookButton("删除");
		wrapPanel2.Children.Add(add);
		wrapPanel2.Children.Add(button4);
		wrapPanel2.Children.Add(del);
		form.Children.Add(wrapPanel2);
		Guid? edit = null;
		bool rebuilding = false;
		_refreshReminderSheet = Refresh;
		list.SelectionChanged += delegate
		{
			if (!rebuilding && list.SelectedItem is ListBoxItem { Tag: var tag } && tag is Guid)
			{
				Guid i = (Guid)tag;
				BookReminder bookReminder = book.Rows.FirstOrDefault((BookReminder x) => x.Id == i);
				if ((object)bookReminder != null)
				{
					edit = i;
					title.Text = bookReminder.Text;
					Time(bookReminder.Due.LocalDateTime);
					share.IsChecked = bookReminder.Shared;
					heading.Text = (bookReminder.Shown ? "已提醒的事项" : "修改提醒");
					add.Content = (bookReminder.Shown ? "另存为新提醒" : "保存修改");
					del.IsEnabled = book.Ready;
				}
			}
		};
		button.Click += delegate
		{
			Time(DateTime.Now.AddMinutes(10.0));
		};
		button2.Click += delegate
		{
			Time(DateTime.Now.AddMinutes(30.0));
		};
		button3.Click += delegate
		{
			Time(DateTime.Today.AddDays(1.0).AddHours(9.0));
		};
		button4.Click += delegate
		{
			Reset();
			title.Focus();
		};
		day.DateValidationError += delegate(object? _, DatePickerDateValidationErrorEventArgs e)
		{
			e.ThrowException = false;
			status.Text = "请从日历选择有效日期。";
		};
		add.Click += delegate
		{
			string text = title.Text.Trim();
			DateTime result;
			DateTimeOffset due;
			if (text.Length == 0)
			{
				status.Text = "先写下要做什么。";
				title.Focus();
			}
			else if (!DateTime.TryParse(day.Text, BookCulture, DateTimeStyles.None, out result) || !BookReminders.TryTime(result, time.Text, TimeZoneInfo.Local, out due))
			{
				status.Text = "请选日期并输入 24 小时制时间，例如 16:30。";
			}
			else if (due <= DateTimeOffset.Now)
			{
				status.Text = "请选择一个还没到的时间。";
			}
			else
			{
				BookReminder bookReminder = book.Rows.FirstOrDefault(delegate(BookReminder x)
				{
					Guid id2 = x.Id;
					Guid? guid = edit;
					return id2 == guid;
				});
				Guid id = (((object)bookReminder != null && !bookReminder.Shown) ? bookReminder.Id : Guid.NewGuid());
				List<BookReminder> list2 = book.Rows.Where((BookReminder x) => x.Id != id).ToList();
				list2.Add(new BookReminder(id, text, due, share.IsEnabled && share.IsChecked == true));
				if (!book.Save(list2))
				{
					status.Text = ((list2.Count > 150) ? "手帐暂时写满了，先清理一些旧提醒。" : "没有保存成功，原提醒未改。");
				}
				else
				{
					Reset();
					Refresh();
					status.Text = "记好啦，到点来叫你。";
				}
			}
		};
		del.Click += delegate
		{
			if (edit.HasValue)
			{
				Guid id = edit.GetValueOrDefault();
				if (System.Windows.MessageBox.Show(_notebook, "划掉这条提醒？", "豆龙手帐", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
				{
					if (!book.Save(book.Rows.Where((BookReminder r) => r.Id != id).ToList()))
					{
						status.Text = "删除失败，提醒仍然保留。";
					}
					else
					{
						Reset();
						Refresh();
						status.Text = "已经划掉了。";
					}
				}
			}
		};
		Reset();
		Refresh();
		if (!book.Ready)
		{
			status.Text = "提醒文件打不开。为了保留旧数据，本次不覆盖。";
			add.IsEnabled = false;
			button4.IsEnabled = false;
		}
		return obj;
		static System.Windows.Controls.TextBox Field(string name, int max)
		{
			System.Windows.Controls.TextBox obj2 = new System.Windows.Controls.TextBox
			{
				Template = CandyTemplate("Field"),
				FontSize = 14.0,
				FontFamily = PetFont,
				Foreground = BookCover,
				Background = Tone(byte.MaxValue, 253, 245),
				BorderBrush = BookRule,
				BorderThickness = new Thickness(1.0),
				Padding = new Thickness(8.0, 5.0, 8.0, 5.0),
				MaxLength = max
			};
			AutomationProperties.SetName(obj2, name);
			return obj2;
		}
		void Label(string caption)
		{
			TextBlock textBlock2 = BookText(caption, 12.0, BookSepia, strong: true);
			textBlock2.Margin = new Thickness(0.0, 10.0, 0.0, 4.0);
			form.Children.Add(textBlock2);
		}
		void Refresh()
		{
			Guid? guid = edit;
			rebuilding = true;
			list.Items.Clear();
			if (book.Rows.Count == 0)
			{
				StackPanel stackPanel2 = new StackPanel
				{
					Margin = new Thickness(0.0, 36.0, 0.0, 0.0),
					HorizontalAlignment = System.Windows.HorizontalAlignment.Center
				};
				UIElementCollection children = stackPanel2.Children;
				System.Windows.Controls.Image image = new System.Windows.Controls.Image();
				Doulong03.Visual.MenuPortrait(image, _strips["idle"][0].Bitmap, this);
				image.Width = 90.0;
				image.Height = 90.0;
				image.Margin = new Thickness(0.0, 0.0, 0.0, 12.0);
				children.Add(image);
				stackPanel2.Children.Add(BookText("还没有提醒，右边写一条吧。", 13.0, BookSepia));
				list.Items.Add(new ListBoxItem
				{
					Content = stackPanel2,
					IsEnabled = false
				});
			}
			else
			{
				foreach (BookReminder item in from x in book.Rows
					orderby x.Shown, x.Shown ? (-x.Due.UtcTicks) : x.Due.UtcTicks
					select x)
				{
					StackPanel stackPanel3 = new StackPanel
					{
						Margin = new Thickness(6.0, 3.0, 5.0, 4.0)
					};
					string text = item.Due.ToLocalTime().ToString("M月d日 HH:mm", BookCulture);
					stackPanel3.Children.Add(BookText(text + (item.Shown ? "  ·  已提醒" : (item.Shared ? "  ·  同步到对话" : "")), 11.0, BookSepia));
					stackPanel3.Children.Add(BookText(item.Text, 14.0, BookCover, strong: true));
					ListBoxItem listBoxItem = new ListBoxItem
					{
						Tag = item.Id,
						Content = stackPanel3
					};
					list.Items.Add(listBoxItem);
					if (guid == item.Id)
					{
						list.SelectedItem = listBoxItem;
					}
				}
			}
			rebuilding = false;
		}
		void Reset()
		{
			list.SelectedItem = null;
			edit = null;
			title.Clear();
			Time(DateTime.Now.AddMinutes(10.0));
			share.IsChecked = share.IsEnabled;
			heading.Text = "写下一件事";
			add.Content = "记下来";
			del.IsEnabled = false;
		}
		void Time(DateTime dt)
		{
			day.SelectedDate = dt.Date;
			time.Text = dt.ToString("HH:mm", CultureInfo.InvariantCulture);
		}
	}

	internal static int CheckBookReminderStore(string folder)
	{
		string path = System.IO.Path.Combine(folder, "reminder-smoke.json");
		BookReminders bookReminders = new BookReminders(path);
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		BookReminder first = new BookReminder(Guid.NewGuid(), "植物浇水", utcNow.AddSeconds(-1.0), Shared: false);
		BookReminder second = new BookReminder(Guid.NewGuid(), "收拾书桌", utcNow.AddMinutes(30.0), Shared: true);
		if (!bookReminders.Save(new List<BookReminder> { first, second }))
		{
			return 80;
		}
		BookReminders bookReminders2 = new BookReminders(path);
		if (!bookReminders2.Ready || bookReminders2.Rows.Count != 2 || bookReminders2.Due(utcNow).Single().Id != first.Id)
		{
			return 81;
		}
		if (!bookReminders2.Save(bookReminders2.Rows.Select((BookReminder r) => (r.Id == first.Id) ? r with
		{
			Shown = true
		} : r).ToList()) || new BookReminders(path).Due(utcNow).Length != 0)
		{
			return 82;
		}
		BookReminder third = new BookReminder(Guid.NewGuid(), "并行试提醒", utcNow.AddSeconds(-2.0), Shared: true, Shown: true);
		if (!bookReminders2.Save(bookReminders2.Rows.Append(third).ToList()))
		{
			return 85;
		}
		if (bookReminders2.SnoozeShown(first.Id, utcNow) != BookSnoozeResult.Saved || bookReminders2.SnoozeShown(first.Id, utcNow) != BookSnoozeResult.Missing)
		{
			return 86;
		}
		BookReminder bookReminder = bookReminders2.Rows.Single((BookReminder r) => r.Text == first.Text);
		if ((object)bookReminder == null || bookReminder.Shown || bookReminder.Shared || bookReminder.Id == first.Id || bookReminder.Due != utcNow.AddMinutes(10.0))
		{
			return 87;
		}
		if (bookReminders2.SnoozeShown(second.Id, utcNow) != BookSnoozeResult.Missing || bookReminders2.SnoozeShown(third.Id, utcNow) != BookSnoozeResult.Saved)
		{
			return 88;
		}
		BookReminders bookReminders3 = new BookReminders(path);
		if (bookReminders3.Rows.Count == 3 && !(bookReminders3.Rows.Single((BookReminder r) => r.Id == second.Id) != second))
		{
			DateTimeOffset due = utcNow.AddMinutes(10.0);
			if (bookReminders3.Due(due.AddTicks(-1L)).Length == 0)
			{
				BookReminder[] array = bookReminders3.Due(utcNow.AddMinutes(10.0));
				if (array.Length == 2)
				{
					BookReminder bookReminder2 = array.Single((BookReminder r) => r.Text == third.Text);
					if ((object)bookReminder2 != null && !bookReminder2.Shown && bookReminder2.Shared && !(bookReminder2.Id == third.Id))
					{
						if (!BookReminders.TryTime(new DateTime(2026, 12, 14), "9:05", TimeZoneInfo.Utc, out var due2) || due2.Hour != 9 || due2.Minute != 5 || !BookReminders.TryTime(new DateTime(2026, 12, 14), "19:30", TimeZoneInfo.Utc, out due) || BookReminders.TryTime(utcNow.Date, "24:00", TimeZoneInfo.Utc, out due))
						{
							return 83;
						}
						File.WriteAllText(path, "{");
						if (new BookReminders(path).Ready)
						{
							return 84;
						}
						File.Delete(path);
						return 0;
					}
				}
				return 91;
			}
		}
		return 89;
	}

	private static int CheckInstantPondAndFarm()
	{
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		string text = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "doulong-outing-test-" + Guid.NewGuid().ToString("N") + ".json");
		try
		{
			File.WriteAllText(text, JsonSerializer.Serialize(new FarmSave(9, new FarmPlot[5], null, null, null, null, null, null, new Dictionary<string, int>
			{
				["goldfish"] = 3,
				["carrot"] = 6
			})));
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(text);
			DoulongPondCore doulongPondCore = new DoulongPondCore(doulongFarmCore);
			if (doulongPondCore.Apply("cast", 0, "goldfish", utcNow, out string label) && doulongPondCore.Coins == 9)
			{
				PondCast activeLine = doulongPondCore.ActiveLine;
				if ((object)activeLine != null)
				{
					if (doulongPondCore.Apply("cast", 0, "goldfish", utcNow, out label) || doulongPondCore.Apply("reel", 0, activeLine.Fish, utcNow, out label))
					{
						return 212;
					}
					(bool, double, double, double, double, double) tuple = PondFloatMotion(activeLine, utcNow.AddMilliseconds(100.0));
					(bool, double, double, double, double, double) tuple2 = PondFloatMotion(activeLine, utcNow.AddMilliseconds(600.0));
					(bool, double, double, double, double, double) tuple3 = PondFloatMotion(activeLine, utcNow.AddMilliseconds(945.0));
					(bool, double, double, double, double, double) tuple4 = PondFloatMotion(activeLine, utcNow.AddMilliseconds(1650.0));
					if (!tuple.Item1 || !(tuple.Item2 < 0.0) || tuple.Item5 != 0.0 || !(tuple2.Item5 > 0.3) || !(tuple2.Item6 < 1.0) || !(tuple3.Item2 > 7.0) || !(tuple3.Item4 > 0.3) || tuple3.Item6 != 1.0 || tuple4.Item5 != 0.0 || tuple4.Item4 != 0.0)
					{
						return 213;
					}
					if (!doulongPondCore.Apply("reel", 0, activeLine.Fish, utcNow.AddMilliseconds(1580.0), out label) || doulongPondCore.FishCount(activeLine.Fish) != 1 || doulongPondCore.Coins != 9 || doulongPondCore.Apply("reel", 0, activeLine.Fish, utcNow.AddMilliseconds(1900.0), out label))
					{
						return 214;
					}
					if (doulongPondCore.Apply("cast", 0, "goldfish", utcNow, out label, 3900))
					{
						PondCast activeLine2 = doulongPondCore.ActiveLine;
						if ((object)activeLine2 != null && !PondFloatMotion(activeLine2, utcNow.AddMilliseconds(2000.0)).Visible && !doulongPondCore.Apply("reel", 0, activeLine2.Fish, utcNow.AddMilliseconds(5300.0), out label) && doulongPondCore.Apply("reel", 0, activeLine2.Fish, utcNow.AddMilliseconds(5480.0), out label) && DoulongPondCore.Species.Sum((PondSpecies s) => doulongPondCore.FishCount(s.Key)) == 2 && doulongPondCore.Coins == 9)
						{
							if (doulongPondCore.Apply("cast", 0, "goldfish", utcNow, out label))
							{
								PondCast activeLine3 = doulongPondCore.ActiveLine;
								if ((object)activeLine3 != null && doulongPondCore.MissReel(0, activeLine3, utcNow.AddSeconds(2.0), out label) && DoulongPondCore.Species.Sum((PondSpecies s) => doulongPondCore.FishCount(s.Key)) == 2 && doulongPondCore.Coins == 9)
								{
									if (!doulongFarmCore.Work(0, "carrot", utcNow.AddMinutes(-3.0), out label))
									{
										return 217;
									}
									HashSet<(string, int)> hashSet = new HashSet<(string, int)>();
									while (true)
									{
										FarmAction farmAction = NextFarmTask(doulongFarmCore, utcNow, hashSet);
										if ((object)farmAction == null)
										{
											break;
										}
										if (hashSet.Count >= 15 || !hashSet.Add((farmAction.Operation, farmAction.Plot)) || !doulongFarmCore.Apply(farmAction.Operation, farmAction.Plot, farmAction.Crop, utcNow, out label))
										{
											return 218;
										}
									}
									return (hashSet.Count != 11 || !Array.TrueForAll(doulongFarmCore.State.Plots, (FarmPlot p) => p?.Watered ?? false)) ? 219 : 0;
								}
							}
							return 216;
						}
					}
					return 215;
				}
			}
			return 211;
		}
		finally
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
		}
	}

	private void AddPetPlay(Grid host)
	{
		host.Children.Add(_playLayer);
		ConfigurePlayArt();
	}

	private void StartPetPlay(Game game)
	{
		long tickCount = Environment.TickCount64;
		StopPetPlay(tickCount);
		_dizzyUntil = 0L;
		_reactionLayer.Visibility = Visibility.Collapsed;
		WakeNest(tickCount);
		EndRoam(tickCount);
		_mouseShake.Clear();
		_play = game;
		_playStart = tickCount;
		_playEnds = tickCount + 1610;
		if (game == Game.Ball)
		{
			if (_state == "think")
			{
				SetState("idle", tickCount);
			}
			if (_thinkingToken != 0)
			{
				_thinkingCloud?.Hide();
			}
			_lastYarnTick = tickCount + 130;
		}
		else
		{
			_playLayer.Visibility = Visibility.Visible;
		}
	}

	private void StopPetPlay(long now)
	{
		if (_play != Game.None)
		{
			PreserveInterruptedYarn(now);
			_yarnMouthPickup = false;
			_play = Game.None;
			_playScreen = (_hunterScreen = (_crossTo = null));
			_laneCrossing = null;
			_yarn = null;
			_hunter = null;
			_ballArena = null;
			_oldBallX = (_oldBallY = null);
			_kickAt = 0L;
			_playLayer.Visibility = Visibility.Collapsed;
			CloseYarnWindow();
			ResetBodyPlay();
			EndRoam(now);
			SetState("idle", now);
			_nextRoam = now + 2500;
		}
	}

	private void CloseYarnWindow()
	{
		HideYarnStorageZone();
		Window? yarnBall = _yarnBall;
		_yarnBall = null;
		yarnBall?.Close();
		_rollingYarn = null;
		_kickRing = null;
	}

	private bool UpdatePetPlay(long now)
	{
		if (_play == Game.None)
		{
			return false;
		}
		if (_dragging)
		{
			StopPetPlay(now);
			return false;
		}
		if (_play == Game.Pat)
		{
			if (now < _playEnds && !_menu.IsOpen && _sizeDialog == null)
			{
				Window chatPanel = _chatPanel;
				if (chatPanel == null || !chatPanel.IsVisible)
				{
					PaintPlayBody(now);
					PaintPlayArt(now);
					return true;
				}
			}
			if (now >= _playEnds)
			{
				RewardPlayMood(9, now);
			}
			StopPetPlay(now);
			return false;
		}
		if (now < _lastYarnTick)
		{
			return true;
		}
		double num = Math.Clamp((double)(now - _lastYarnTick) / 1000.0, 0.0, 0.06);
		_lastYarnTick = now;
		System.Drawing.Rectangle rect;
		int valueOrDefault2;
		YarnFlight.Arena bounds;
		YarnFlight ball;
		YarnHunter hunter;
		bool sameScreen;
		int num4;
		bool flag;
		if (!_menu.IsOpen && _sizeDialog == null)
		{
			Window chatPanel2 = _chatPanel;
			if (chatPanel2 == null || !chatPanel2.IsVisible)
			{
				if (!TryGetPetRect(out rect))
				{
					StopPetPlay(now);
					return false;
				}
				System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
				Screen screen = Screen.FromRectangle(rect);
				Screen screen2 = ((_hunterScreen == null) ? screen : (Array.Find(Screen.AllScreens, (Screen s) => s.DeviceName == _hunterScreen) ?? screen));
				System.Drawing.Point? point = ((_yarn == null) ? _yarnResumePoint : ((System.Drawing.Point?)null));
				Screen screen3 = Screen.FromPoint(point ?? position);
				Screen screen4 = ((_playScreen == null) ? screen3 : (Array.Find(Screen.AllScreens, (Screen s) => s.DeviceName == _playScreen) ?? screen2));
				if (!GetLane(screen4, rect.Width, rect.Height).HasValue)
				{
					screen4 = screen2;
				}
				flag = _yarn == null && !point.HasValue;
				if (!flag && _yarn != null)
				{
					flag = (uint)_yarn.State <= 2u;
				}
				if (flag)
				{
					Screen screen5 = Screen.FromPoint(position);
					WorkArea screen6 = AsWorkArea(screen5.Bounds);
					if ((_playScreen == null || screen5.DeviceName == _playScreen || TaskbarLane.PointerEntered(screen6, position.X, position.Y)) && GetLane(screen5, rect.Width, rect.Height).HasValue)
					{
						screen4 = screen5;
					}
				}
				int? lane = GetLane(screen4, rect.Width, rect.Height);
				if (lane.HasValue)
				{
					int valueOrDefault = lane.GetValueOrDefault();
					lane = GetLane(screen2, rect.Width, rect.Height);
					if (lane.HasValue)
					{
						valueOrDefault2 = lane.GetValueOrDefault();
						System.Drawing.Rectangle workingArea = screen4.WorkingArea;
						System.Drawing.Rectangle workingArea2 = screen2.WorkingArea;
						DpiScale dpi = VisualTreeHelper.GetDpi(this);
						_yarnUnit = Math.Clamp((double)rect.Width / 150.0, 0.62, 2.25);
						bounds = new YarnFlight.Arena(workingArea.Left, workingArea.Top, workingArea.Right, valueOrDefault + rect.Height, Math.Min((double)(workingArea.Width - rect.Width) / 2.0, Math.Max(8.0, PlayBallSize * 0.5 * dpi.DpiScaleX)));
						if (bounds.Radius < 7.0 || bounds.Right - bounds.Left <= (double)rect.Width || bounds.Floor - bounds.Top < (double)rect.Height)
						{
							StopPetPlay(now);
							return false;
						}
						_ballArena = bounds;
						bool flag2 = _playScreen != screen4.DeviceName;
						if (flag2)
						{
							_playScreen = screen4.DeviceName;
							_ballScreenSince = now;
							_oldBallX = (_oldBallY = null);
						}
						if (_yarn == null)
						{
							YarnFlight yarn;
							if (point.HasValue)
							{
								System.Drawing.Point valueOrDefault3 = point.GetValueOrDefault();
								yarn = YarnFlight.RestoreLoose(valueOrDefault3.X, valueOrDefault3.Y, bounds);
							}
							else
							{
								yarn = new YarnFlight(position.X, position.Y, bounds);
							}
							_yarn = yarn;
							_yarnResumePoint = null;
							_hunter = new YarnHunter();
							_hunterScreen = screen2.DeviceName;
							_petPosition = rect.X;
						}
						if (_play == Game.Ball && _yarnBall == null)
						{
							OpenYarnBall();
						}
						FinishMouthYarnPickup(now, position, bounds);
						ball = _yarn;
						hunter = _hunter;
						if (ball.State == YarnFlight.Phase.Follow)
						{
							ball.Follow(position.X, position.Y, bounds);
						}
						else if ((uint)(ball.State - 1) <= 1u)
						{
							if ((PlayGetMouseState(1) & 0x8000) == 0)
							{
								ReleaseBall(now, position);
								if (_yarn == null)
								{
									return false;
								}
							}
							else
							{
								ball.Track(now, position.X, position.Y, bounds, _yarnUnit);
								PaintYarnStorageZone(position);
							}
						}
						ball.Step(num, bounds, _yarnUnit);
						if (_play == Game.Caught)
						{
							double num2 = hunter.AdvanceCaughtLanding(num);
							MoveNative((int)Math.Round(_petPosition), valueOrDefault2 - (int)Math.Round(num2));
							if (num2 > 0.0)
							{
								return true;
							}
							if (ball.Play(num))
							{
								StopPetPlay(now);
								if (YarnCarryMouth)
								{
									if (!UpdateYarnInvitation(now))
									{
										return TryShowStandingMouth();
									}
									return true;
								}
								return false;
							}
							if (YarnFlight.ShowMouthDuringCatch(ball.PlayTime) && TryPaintMouthFrame())
							{
								_playLayer.Visibility = Visibility.Collapsed;
								return true;
							}
							_playLayer.Visibility = Visibility.Visible;
							PaintPlayBody(now);
							PaintPlayArt(now);
							return true;
						}
						sameScreen = screen2.DeviceName == screen4.DeviceName;
						YarnLaneCrossing? laneCrossing = _laneCrossing;
						if (laneCrossing.HasValue)
						{
							YarnLaneCrossing valueOrDefault4 = laneCrossing.GetValueOrDefault();
							(double, int, bool) tuple = valueOrDefault4.Advance(_petPosition, num, rect.Width);
							(_petPosition, _, _) = tuple;
							MoveNative((int)Math.Round(tuple.Item1), tuple.Item2);
							PlayWalk(valueOrDefault4.Direction, now);
							if (tuple.Item3)
							{
								_hunterScreen = _crossTo;
								_crossTo = null;
								_laneCrossing = null;
								_oldBallX = (_oldBallY = null);
							}
							PaintYarnWindow(now);
							return true;
						}
						if (!sameScreen && !hunter.IsJumping && ball.State != YarnFlight.Phase.Follow && now - _ballScreenSince >= 115)
						{
							laneCrossing = YarnLaneCrossing.Between(AsWorkArea(screen2.Bounds), AsWorkArea(screen4.Bounds), AsWorkArea(workingArea2), AsWorkArea(workingArea), valueOrDefault2, valueOrDefault, rect.Width, rect.Height);
							if (laneCrossing.HasValue)
							{
								YarnLaneCrossing valueOrDefault5 = laneCrossing.GetValueOrDefault();
								double num3 = Math.Clamp(190.0 + (double)rect.Width * 0.43, 205.0, 337.0) * num;
								_petPosition += Math.Clamp(valueOrDefault5.FromX - _petPosition, 0.0 - num3, num3);
								MoveNative((int)Math.Round(_petPosition), valueOrDefault2);
								PlayWalk(valueOrDefault5.Direction, now);
								if (_petPosition == valueOrDefault5.FromX)
								{
									_laneCrossing = valueOrDefault5;
									_crossTo = screen4.DeviceName;
								}
								PaintYarnWindow(now);
								return true;
							}
						}
						if (sameScreen && !flag2)
						{
							double? oldBallX = _oldBallX;
							if (oldBallX.HasValue)
							{
								double valueOrDefault6 = oldBallX.GetValueOrDefault();
								oldBallX = _oldBallY;
								if (oldBallX.HasValue)
								{
									double valueOrDefault7 = oldBallX.GetValueOrDefault();
									num4 = ((Math.Abs(valueOrDefault6 - ball.X) + Math.Abs(valueOrDefault7 - ball.Y) < 200.0 * _yarnUnit) ? 1 : 0);
									goto IL_0aa1;
								}
							}
						}
						num4 = 0;
						goto IL_0aa1;
					}
				}
				StopPetPlay(now);
				return false;
			}
		}
		return true;
		IL_0a94:
		Frame renderedFrame;
		SetRenderedFrame(renderedFrame);
		goto IL_0df4;
		IL_0df4:
		PaintYarnWindow(now);
		return true;
		IL_0aa1:
		bool sweeping = (byte)num4 != 0;
		if (Touches() && FinishCatch())
		{
			return true;
		}
		double petPosition = _petPosition;
		YarnHunter yarnHunter = hunter;
		double dt = num;
		double petPosition2 = _petPosition;
		int width = rect.Width;
		int height = rect.Height;
		YarnFlight.Arena a = bounds;
		YarnFlight b = ball;
		flag = sameScreen;
		if (flag)
		{
			flag = (uint)(ball.State - 1) <= 2u;
		}
		_petPosition = yarnHunter.Step(dt, petPosition2, width, height, a, b, flag);
		MoveNative((int)Math.Round(_petPosition), valueOrDefault2 - (int)Math.Round(hunter.Offset(rect.Height)));
		if (Touches() && FinishCatch())
		{
			return true;
		}
		_oldBallX = ball.X;
		_oldBallY = ball.Y;
		if (hunter.IsJumping)
		{
			ShowBallJumpPose(hunter, now);
		}
		else if (Math.Abs(petPosition - _petPosition) > 1.25)
		{
			PlayWalk((!(_petPosition < petPosition)) ? 1 : (-1), now);
		}
		else
		{
			if (_playingBody)
			{
				ResetBodyPlay();
				SetState("idle", now);
			}
			if (_state != "idle")
			{
				SetState("idle", now);
			}
			Frame[] array = _strips["look"];
			int? num5 = ((ball.Y < (double)valueOrDefault2 + (double)rect.Height * 0.45 && Math.Abs(ball.X - (_petPosition + (double)rect.Width * 0.5)) <= (double)rect.Width * 0.155) ? new int?(0) : CursorGaze.SelectFrame(ball.X - (_petPosition + (double)rect.Width * 0.44), ball.Y - ((double)valueOrDefault2 + (double)rect.Height * 0.42), _gazeFrame));
			if (num5 != _gazeFrame)
			{
				_gazeFrame = num5;
				if (num5.HasValue)
				{
					int valueOrDefault8 = num5.GetValueOrDefault();
					if (valueOrDefault8 < array.Length)
					{
						renderedFrame = array[valueOrDefault8];
						goto IL_0a94;
					}
				}
				renderedFrame = _strips["idle"][_index];
				goto IL_0a94;
			}
		}
		goto IL_0df4;
		bool FinishCatch()
		{
			if (!ball.Catch(hunter.Facing))
			{
				return false;
			}
			hunter.CatchAtCurrentHeight(rect.Height);
			MarkYarnMouth(hunter.Facing);
			CloseYarnWindow();
			_play = Game.Caught;
			_playLayer.Visibility = Visibility.Collapsed;
			RewardPlayMood(20, now);
			return true;
		}
		bool Touches()
		{
			if (sameScreen && ball.CanCatch)
			{
				if (!hunter.Touches(_petPosition, rect.Width, rect.Height, bounds.Floor, ball.X, ball.Y, bounds.Radius))
				{
					if (sweeping)
					{
						return hunter.TouchesPath(_petPosition, rect.Width, rect.Height, bounds.Floor, _oldBallX.Value, _oldBallY.Value, ball.X, ball.Y, bounds.Radius);
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	private void PlayWalk(int direction, long now)
	{
		if (_playingBody)
		{
			ResetBodyPlay();
		}
		string text = ((direction < 0) ? "left" : "right");
		if (_state != text)
		{
			SetState(text, now);
		}
	}

	private void ReleaseBall(long now, System.Drawing.Point pointer)
	{
		if (TryStoreReleasedBall(now, pointer))
		{
			return;
		}
		HideYarnStorageZone();
		System.Drawing.Rectangle rect;
		double num = (TryGetPetRect(out rect) ? ((double)rect.Left + (double)rect.Width * 0.5) : ((double)pointer.X));
		YarnFlight.Arena? ballArena = _ballArena;
		if (ballArena.HasValue)
		{
			YarnFlight.Arena valueOrDefault = ballArena.GetValueOrDefault();
			YarnFlight yarn = _yarn;
			if (yarn != null && yarn.Release(now, pointer.X, pointer.Y, valueOrDefault, _yarnUnit, (!((double)pointer.X < num)) ? 1 : (-1)))
			{
				_kickAt = now;
			}
		}
	}

	private void ShowBallJumpPose(YarnHunter hunter, long now)
	{
		int frame = hunter.Frame;
		bool flag = CareClock.State.Mood < 30;
		int num = (flag ? 5 : 4);
		if (!_playingBody || _lastStrip != num || _lastPose != frame)
		{
			_playingBody = true;
			_lastStrip = num;
			_lastPose = frame;
			SetRenderedFrame(PouncePose(frame, flag));
		}
	}

	private void OpenYarnBall()
	{
		double playBallSize = PlayBallSize;
		System.Windows.Controls.Image image = new System.Windows.Controls.Image
		{
			Source = _playArt[3],
			Width = playBallSize / 0.89,
			Height = playBallSize / 0.89,
			Margin = new Thickness(playBallSize * 0.112, 0.0, 0.0, 0.0),
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false,
			RenderTransformOrigin = new System.Windows.Point(0.45, 0.5),
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		_rollingYarn = new RotateTransform();
		image.RenderTransform = _rollingYarn;
		Grid grid = new Grid
		{
			Cursor = System.Windows.Input.Cursors.Hand
		};
		Ellipse ellipse = new Ellipse
		{
			Width = playBallSize + 4.0,
			Height = playBallSize + 4.0,
			Fill = System.Windows.Media.Brushes.Transparent
		};
		AutomationProperties.SetName(ellipse, "毛球：点击放下，轻点弹跳和滚动，按住拖，松手甩出");
		grid.Children.Add(ellipse);
		if (image.Source != null)
		{
			grid.Children.Add(image);
		}
		else
		{
			grid.Children.Add(new Ellipse
			{
				Width = playBallSize,
				Height = playBallSize,
				Fill = Tone(137, 87, 180),
				IsHitTestVisible = false
			});
		}
		_kickRing = new Ellipse
		{
			Width = playBallSize + 5.0,
			Height = playBallSize + 5.0,
			Stroke = Tone(236, 196, byte.MaxValue),
			StrokeThickness = 1.6,
			Opacity = 0.0,
			RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
			IsHitTestVisible = false
		};
		grid.Children.Add(_kickRing);
		ellipse.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
			long tickCount = Environment.TickCount64;
			YarnFlight yarn = _yarn;
			if (yarn != null && yarn.Press(tickCount, position.X, position.Y))
			{
				_kickAt = tickCount;
			}
			e.Handled = true;
		};
		ellipse.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			ReleaseBall(Environment.TickCount64, System.Windows.Forms.Cursor.Position);
			e.Handled = true;
		};
		ellipse.MouseRightButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			e.Handled = true;
			YarnFlight yarn = _yarn;
			if (yarn != null)
			{
				YarnFlight.Arena? ballArena = _ballArena;
				if (ballArena.HasValue)
				{
					YarnFlight.Arena valueOrDefault = ballArena.GetValueOrDefault();
					_yarn = YarnFlight.RestoreLoose(yarn.X, yarn.Y, valueOrDefault);
					_oldBallX = (_oldBallY = null);
					HideYarnStorageZone();
				}
			}
		};
		Window win = new Window
		{
			Owner = this,
			Width = playBallSize + 14.0,
			Height = playBallSize + 10.0,
			ShowInTaskbar = false,
			ShowActivated = false,
			Topmost = true,
			AllowsTransparency = true,
			Background = System.Windows.Media.Brushes.Transparent,
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Content = grid,
			Left = -10000.0,
			Top = -10000.0,
			Focusable = false
		};
		win.SourceInitialized += delegate
		{
			nint handle = new WindowInteropHelper(win).Handle;
			int num = PlayGetWindowLong(handle, -20);
			PlaySetWindowLong(handle, -20, (num | 0x8000000) & -33);
		};
		_yarnBall = win;
		win.Closed += delegate
		{
			if (_yarnBall == win)
			{
				_yarnBall = null;
				_rollingYarn = null;
				_kickRing = null;
				HideYarnStorageZone();
			}
		};
		win.Show();
	}

	private void PaintYarnWindow(long now)
	{
		if (_yarnBall == null || _yarn == null)
		{
			return;
		}
		nint handle = new WindowInteropHelper(_yarnBall).Handle;
		if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect))
		{
			int num = rect.Right - rect.Left;
			int num2 = rect.Bottom - rect.Top;
			int x = (int)Math.Round(_yarn.X) - num / 2;
			int y = (int)Math.Round(_yarn.Y) - num2 / 2;
			if (_rollingYarn != null)
			{
				_rollingYarn.Angle = _yarn.Angle;
			}
			if (_kickRing != null)
			{
				double num3 = ((_kickAt == 0L) ? 1.0 : Math.Clamp((double)(now - _kickAt) / 235.0, 0.0, 1.0));
				_kickRing.Opacity = 0.85 * (1.0 - num3);
				_kickRing.RenderTransform = new ScaleTransform(1.0 + 0.34 * num3, 1.0 + 0.34 * num3);
			}
			SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0, 21u);
		}
	}

	[DllImport("user32.dll", EntryPoint = "GetAsyncKeyState")]
	private static extern short PlayGetMouseState(int key);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
	private static extern int PlayGetWindowLong(nint hwnd, int kind);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
	private static extern int PlaySetWindowLong(nint hwnd, int kind, int value);

	private static BitmapSource?[] ReadPlayArt()
	{
		return ReadPlayAtlas("Doulong-Interaction-Art.png");
	}

	private static BitmapSource?[] ReadPlayAtlas(string atlasName)
	{
		string path = System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", atlasName);
		try
		{
			using FileStream bitmapStream = File.OpenRead(path);
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad), PixelFormats.Bgra32, null, 0.0);
			int num = formatConvertedBitmap.PixelWidth / 2;
			int num2 = formatConvertedBitmap.PixelHeight / 2;
			if (num < 100 || num2 < 100 || num > 1100 || num2 > 1100)
			{
				return new BitmapSource[4];
			}
			BitmapSource[] array = new BitmapSource[4];
			int num3 = num * 4;
			byte[] array2 = new byte[num3 * num2];
			int[] array3 = new int[2] { 0, 3 };
			foreach (int num4 in array3)
			{
				int num5 = num4 % 2 * num;
				int num6 = num4 / 2 * num2;
				int num7 = num;
				int num8 = -1;
				int num9 = num2;
				int num10 = -1;
				formatConvertedBitmap.CopyPixels(new Int32Rect(num5, num6, num, num2), array2, num3, 0);
				for (int j = 0; j < num2; j++)
				{
					for (int k = 0; k < num; k++)
					{
						if (array2[j * num3 + k * 4 + 3] > 35)
						{
							num7 = Math.Min(num7, k);
							num9 = Math.Min(num9, j);
							num8 = Math.Max(num8, k);
							num10 = Math.Max(num10, j);
						}
					}
				}
				if (num8 - num7 >= 45 && num10 - num9 >= 45 && num7 >= 4 && num9 >= 4 && num8 <= num - 5 && num10 <= num2 - 5)
				{
					num7 -= 3;
					num9 -= 3;
					num8 += 3;
					num10 += 3;
					CroppedBitmap croppedBitmap = new CroppedBitmap(formatConvertedBitmap, new Int32Rect(num5 + num7, num6 + num9, num8 - num7 + 1, num10 - num9 + 1));
					croppedBitmap.Freeze();
					array[num4] = croppedBitmap;
				}
			}
			return array;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is FileFormatException) ? 1 : 0) != 0)
		{
			return new BitmapSource[4];
		}
	}

	private void ConfigurePlayArt()
	{
		_playArt = ReadPlayArt();
		_playLayer.Children.Add(_playMarker);
		System.Windows.Controls.Image[] playSprites = _playSprites;
		foreach (System.Windows.Controls.Image image in playSprites)
		{
			image.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			_playLayer.Children.Add(image);
		}
	}

	private static double Smooth(double t)
	{
		t = Math.Clamp(t, 0.0, 1.0);
		return t * t * (3.0 - 2.0 * t);
	}

	private void Sprite(int slot, int asset, double cx, double cy, double size, double alpha, double angle)
	{
		System.Windows.Controls.Image obj = _playSprites[slot];
		obj.Source = _playArt[asset];
		obj.Width = size;
		obj.Height = size;
		obj.Opacity = Math.Clamp(alpha, 0.0, 1.0);
		obj.Visibility = ((obj.Source == null) ? Visibility.Collapsed : Visibility.Visible);
		obj.RenderTransform = new RotateTransform(angle);
		Canvas.SetLeft(obj, cx - size / 2.0);
		Canvas.SetTop(obj, cy - size / 2.0);
	}

	private void PaintPlayArt(long now)
	{
		double num = Math.Clamp((double)(now - _playStart) / (double)Math.Max(1L, _playEnds - _playStart), 0.0, 1.0);
		double num2 = Math.Clamp(base.ActualWidth * 0.3, 19.0, 55.0);
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		System.Windows.Controls.Image obj = _playSprites[0];
		Visibility visibility = (_playSprites[1].Visibility = Visibility.Collapsed);
		Visibility visibility3 = visibility;
		obj.Visibility = visibility3;
		_playMarker.Visibility = Visibility.Collapsed;
		if (_play == Game.Caught)
		{
			double num3 = _yarn?.PlayTime ?? 0.0;
			YarnFlight yarn = _yarn;
			double num4 = ((yarn != null && yarn.Facing > 0) ? 1 : (-1));
			double num5 = 0.0;
			for (int i = 0; i < 3; i++)
			{
				double num6 = (num3 - (0.72 + (double)i * 0.36)) / 0.26;
				if (num6 >= 0.0 && num6 <= 1.0)
				{
					num5 = Math.Sin(Math.PI * num6);
				}
			}
			double cx = actualWidth * (0.5 + num4 * 0.217) + num4 * num5 * actualWidth * 0.1;
			double cy = actualHeight - PlayBallSize * 0.55 - 6.0 * Math.Abs(num5);
			Sprite(0, 3, cx, cy, PlayBallSize, 1.0, num4 * (20.0 + 100.0 * num5));
			if (num3 > 0.25)
			{
				Sprite(1, 0, actualWidth * (0.46 - num4 * 0.06), actualHeight * (0.31 - 0.12 * Smooth((num3 - 0.25) / 1.5)), num2 * 0.47, Math.Sin(Math.PI * Math.Clamp((num3 - 0.25) / 1.8, 0.0, 1.0)) * 0.84, (0.0 - num4) * 13.0);
			}
		}
		else
		{
			double num7 = Smooth(num);
			double num8 = 1.0 + 0.14 * Math.Sin(8.0 * num) * Math.Exp(-2.0 * num);
			Sprite(0, 0, actualWidth * (0.41 - 0.075 * num7), actualHeight * (0.31 - 0.22 * num7), num2 * num8, Math.Min(1.0, num * 8.0) * (1.0 - Smooth((num - 0.64) / 0.35)), -12.0 + 20.0 * num7);
			if (num > 0.18)
			{
				Sprite(1, 0, actualWidth * (0.6 + 0.04 * num7), actualHeight * (0.34 - 0.25 * num7), num2 * 0.53, Math.Sin(Math.PI * Math.Clamp((num - 0.18) / 0.82, 0.0, 1.0)) * 0.8, 16.0);
			}
			if (_playArt[0] == null)
			{
				_playMarker.Visibility = Visibility.Visible;
				_playMarker.Text = "♥";
				_playMarker.Foreground = Tone(211, 75, 141);
				_playMarker.FontSize = num2 * 0.62;
				_playMarker.Opacity = 1.0 - num;
				Canvas.SetLeft(_playMarker, actualWidth * 0.4);
				Canvas.SetTop(_playMarker, actualHeight * (0.24 - 0.14 * num));
			}
		}
	}

	internal static int CheckPlayArt()
	{
		BitmapSource[] array = ReadPlayArt();
		int[] array2 = new int[2] { 0, 3 };
		foreach (int num in array2)
		{
			BitmapSource bitmapSource = array[num];
			if (bitmapSource == null || !bitmapSource.IsFrozen || bitmapSource.PixelWidth < 75 || bitmapSource.PixelHeight < 75)
			{
				return 25;
			}
		}
		return 0;
	}

	private static Frame?[] ReadBodyStrip(string file, bool faceRight = false, int[]? registrationX = null, int maxHeight = 192, bool drawWorriedPounce = false)
	{
		Frame?[] array = new Frame?[6];
		int[] array2 = new int[6];
		int[] array3 = new int[6];
		BitmapSource[] array4 = ReadBodyPoseCrops(file, array2, array3);
		if (!array4.Any((BitmapSource p) => p != null))
		{
			return array;
		}
		IEnumerable<int> source = from p in array4.OfType<BitmapSource>()
			select p.PixelWidth;
		IEnumerable<int> source2 = from p in array4.OfType<BitmapSource>()
			select p.PixelHeight;
		double num = Math.Min(178.0 / (double)source.Max(), (double)maxHeight / (double)source2.Max());
		for (int num2 = 0; num2 < array4.Length; num2++)
		{
			BitmapSource bitmapSource = array4[num2];
			if (bitmapSource == null)
			{
				continue;
			}
			DrawingVisual drawingVisual = new DrawingVisual();
			double num3 = (double)bitmapSource.PixelWidth * num;
			double num4 = (double)bitmapSource.PixelHeight * num;
			using (DrawingContext drawingContext = drawingVisual.RenderOpen())
			{
				if (faceRight)
				{
					drawingContext.PushTransform(new MatrixTransform(-1.0, 0.0, 0.0, 1.0, 192.0, 0.0));
				}
				double num5 = ((registrationX == null) ? ((192.0 - num3) * 0.5) : (97.92 - (double)(registrationX[num2] - array2[num2]) * num));
				double num6 = 203.0 - num4;
				drawingContext.DrawImage(bitmapSource, new System.Windows.Rect(num5, num6, num3, num4));
				if (drawWorriedPounce)
				{
					DrawWorriedPounceMouth(drawingContext, bitmapSource, array2[num2], array3[num2], num2, num5, num6, num, file);
				}
				if (faceRight)
				{
					drawingContext.Pop();
				}
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			renderTargetBitmap.Freeze();
			array[num2] = new Frame(renderTargetBitmap, 100, AlphaBottom(renderTargetBitmap));
		}
		Doulong03.Visual.Track(array, file, faceRight, registrationX, maxHeight, wet: false, walking: false, drawWorriedPounce);
		return array;
	}

	private static BitmapSource?[] ReadBodyPoseCrops(string filename, int[] cellLeft, int[] cellTop)
	{
		BitmapSource[] array = new BitmapSource[6];
		try
		{
			using FileStream bitmapStream = File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", filename));
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad), PixelFormats.Bgra32, null, 0.0);
			int num = formatConvertedBitmap.PixelWidth / 3;
			int num2 = formatConvertedBitmap.PixelHeight / 2;
			if (num < 100 || num2 < 100 || num > 1100 || num2 > 1100)
			{
				return array;
			}
			int stride = num * 4;
			int num3 = num * num2;
			for (int i = 0; i < 6; i++)
			{
				byte[] array2 = new byte[num3 * 4];
				bool[] array3 = new bool[num3];
				int[] array4 = new int[num3];
				int[] array5 = Array.Empty<int>();
				formatConvertedBitmap.CopyPixels(new Int32Rect(i % 3 * num, i / 3 * num2, num, num2), array2, stride, 0);
				for (int j = 0; j < num3; j++)
				{
					if (array3[j] || array2[j * 4 + 3] < 94)
					{
						continue;
					}
					int num4 = 0;
					int num5 = 0;
					array4[num5++] = j;
					array3[j] = true;
					while (num4 < num5)
					{
						int num6 = array4[num4++];
						int num7 = num6 % num;
						int num8 = num6 / num;
						for (int k = Math.Max(0, num8 - 1); k <= Math.Min(num2 - 1, num8 + 1); k++)
						{
							for (int l = Math.Max(0, num7 - 1); l <= Math.Min(num - 1, num7 + 1); l++)
							{
								int num9 = k * num + l;
								if (!array3[num9] && array2[num9 * 4 + 3] >= 94)
								{
									array3[num9] = true;
									array4[num5++] = num9;
								}
							}
						}
					}
					if (num5 > array5.Length)
					{
						array5 = array4.AsSpan(0, num5).ToArray();
					}
				}
				if ((double)array5.Length < (double)num3 * 0.13)
				{
					continue;
				}
				bool[] array6 = new bool[num3];
				int num10 = num - 1;
				int num11 = 0;
				int num12 = num2 - 1;
				int num13 = 0;
				int[] array7 = array5;
				foreach (int num14 in array7)
				{
					int num15 = num14 % num;
					int num16 = num14 / num;
					int num17 = Math.Max(0, num15 - 2);
					int num18 = Math.Min(num - 1, num15 + 2);
					int num19 = Math.Max(0, num16 - 2);
					int num20 = Math.Min(num2 - 1, num16 + 2);
					num10 = Math.Min(num10, num17);
					num11 = Math.Max(num11, num18);
					num12 = Math.Min(num12, num19);
					num13 = Math.Max(num13, num20);
					for (int n = num19; n <= num20; n++)
					{
						for (int num21 = num17; num21 <= num18; num21++)
						{
							array6[n * num + num21] = true;
						}
					}
				}
				for (int num22 = 0; num22 < num3; num22++)
				{
					if (!array6[num22])
					{
						array2[num22 * 4 + 3] = 0;
					}
				}
				CroppedBitmap croppedBitmap = new CroppedBitmap(BitmapSource.Create(num, num2, 96.0, 96.0, PixelFormats.Bgra32, null, array2, stride), new Int32Rect(num10, num12, num11 - num10 + 1, num13 - num12 + 1));
				croppedBitmap.Freeze();
				array[i] = croppedBitmap;
				cellLeft[i] = num10;
				cellTop[i] = num12;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is FileFormatException) ? 1 : 0) != 0)
		{
		}
		return array;
	}

	private static int FrameAt(PoseCue[] sequence, int elapsed)
	{
		for (int i = 0; i < sequence.Length; i++)
		{
			PoseCue poseCue = sequence[i];
			if (elapsed < poseCue.Until)
			{
				return poseCue.Frame;
			}
		}
		return -1;
	}

	internal static int CheckNewBodyArt()
	{
		byte[] array = new byte[159744];
		byte[] array2 = new byte[159744];
		for (int i = 0; i < BodyAtlases.Length; i++)
		{
			Frame?[] array3 = ReadBodyStrip(BodyAtlases[i]);
			HashSet<string> hashSet = new HashSet<string>();
			Frame?[] array4 = array3;
			int num = 0;
			while (num < array4.Length)
			{
				Frame? frame = array4[num];
				if (frame.HasValue)
				{
					Frame valueOrDefault = frame.GetValueOrDefault();
					if (valueOrDefault.AlphaBottom >= 197 && valueOrDefault.AlphaBottom <= 207 && valueOrDefault.Bitmap.IsFrozen)
					{
						valueOrDefault.Bitmap.CopyPixels(array, 768, 0);
						hashSet.Add(Convert.ToHexString(SHA256.HashData(array)));
						num++;
						continue;
					}
				}
				return 28 + i;
			}
			if (hashSet.Count != 6)
			{
				return 32 + i;
			}
			HashSet<int> hashSet2 = new HashSet<int>();
			for (int j = 0; j < BodyTiming[i][^1].Until; j += 32)
			{
				hashSet2.Add(FrameAt(BodyTiming[i], j));
			}
			if (!Enumerable.Range(0, 6).All(hashSet2.Contains) || FrameAt(BodyTiming[i], 0) != 0 || FrameAt(BodyTiming[i], BodyTiming[i][^1].Until) != -1)
			{
				return 36 + i;
			}
			if (i != 1)
			{
				continue;
			}
			Frame?[] array5 = ReadBodyStrip(BodyAtlases[i], faceRight: true);
			int num2 = 0;
			while (num2 < 6)
			{
				Frame? frame2 = array5[num2];
				if (frame2.HasValue)
				{
					Frame valueOrDefault2 = frame2.GetValueOrDefault();
					if (valueOrDefault2.AlphaBottom == array3[num2].Value.AlphaBottom)
					{
						array3[num2].Value.Bitmap.CopyPixels(array, 768, 0);
						valueOrDefault2.Bitmap.CopyPixels(array2, 768, 0);
						int num3 = 0;
						for (int k = 0; k < 208; k++)
						{
							for (int l = 0; l < 192; l++)
							{
								num3 += Math.Abs(array[(k * 192 + l) * 4 + 3] - array2[(k * 192 + 191 - l) * 4 + 3]);
							}
						}
						if (num3 > 79872)
						{
							return 41;
						}
						num2++;
						continue;
					}
				}
				return 40;
			}
		}
		Frame?[] array6 = ReadBodyStrip("Doulong-Up-Jump-Frames.png", faceRight: false, new int[6] { 267, 243, 239, 272, 251, 239 });
		HashSet<string> hashSet3 = new HashSet<string>();
		int[] array7 = new int[6];
		int num4 = 0;
		while (num4 < 6)
		{
			Frame? frame3 = array6[num4];
			if (frame3.HasValue)
			{
				Frame valueOrDefault3 = frame3.GetValueOrDefault();
				if (valueOrDefault3.Bitmap.IsFrozen && valueOrDefault3.AlphaBottom >= 197 && valueOrDefault3.AlphaBottom <= 207)
				{
					valueOrDefault3.Bitmap.CopyPixels(array, 768, 0);
					hashSet3.Add(Convert.ToHexString(SHA256.HashData(array)));
					for (int m = 0; m < array.Length; m += 4)
					{
						if (array[m + 3] > 210 && array[m + 2] > 220 && array[m + 1] < 205 && array[m + 2] - array[m] > 29 && array[m + 2] - array[m + 1] > 40)
						{
							array7[num4]++;
						}
					}
					num4++;
					continue;
				}
			}
			return 45;
		}
		if (hashSet3.Count != 6 || array7[3] < 45 || array7[4] < 45)
		{
			return 46;
		}
		return CheckWorriedPounceArt();
	}

	private void ConfigurePlayBody()
	{
		_poseStrips = new Frame?[3][]
		{
			ReadBodyStrip(BodyAtlases[0]),
			ReadBodyStrip(BodyAtlases[1]),
			ReadBodyStrip(BodyAtlases[1], faceRight: true)
		};
		_jumpFrames = ReadPounceStrip(worried: false);
		RenderOptions.SetBitmapScalingMode(_pet, BitmapScalingMode.HighQuality);
		_carryArt = ReadBodyStrip("Doulong-Carry-Frames.png", faceRight: false, null, 178);
		_thinkFrames = ReadBodyStrip("Doulong-Think-Frames.png");
		_pet.RenderTransform = _footShift;
	}

	private void PaintPlayBody(long now)
	{
		int num;
		switch (_play)
		{
		case Game.Pat:
			num = 0;
			break;
		case Game.Caught:
		{
			YarnFlight yarn = _yarn;
			num = ((yarn == null || yarn.Facing <= 0) ? 1 : 2);
			break;
		}
		default:
			num = -1;
			break;
		}
		int num2 = num;
		int elapsed = ((_play == Game.Caught) ? ((int)((_yarn?.PlayTime ?? 0.0) * 1000.0)) : Math.Max(0, (int)(now - _playStart)));
		int num3 = ((num2 >= 0) ? FrameAt(BodyTiming[Math.Min(num2, 1)], elapsed) : (-1));
		if (!_playingBody || _lastPose != num3 || _lastStrip != num2)
		{
			_playingBody = true;
			_lastPose = num3;
			_lastStrip = num2;
			SetRenderedFrame(((num3 >= 0) ? _poseStrips[num2][num3] : ((Frame?)null)) ?? _strips["idle"][0]);
		}
	}

	private void ResetBodyPlay()
	{
		_playingBody = false;
		_lastPose = (_lastStrip = -1);
	}

	private void PetPress(MouseButtonEventArgs e)
	{
		if (_bowlVisit == BowlVisitPhase.Travel || _nestPhase == NestPhase.Walking)
		{
			e.Handled = true;
			return;
		}
		CancelDesktopToyActivity(Environment.TickCount64);
		Window chatPanel = _chatPanel;
		if ((chatPanel != null && chatPanel.IsVisible) || _menu.IsOpen || _sizeDialog != null)
		{
			return;
		}
		if (TryBeginOccupiedNestPointer())
		{
			_petClicks.Clear();
			e.Handled = true;
			return;
		}
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		WakeNest(Environment.TickCount64);
		System.Drawing.Size doubleClickSize = SystemInformation.DoubleClickSize;
		long tickCount = Environment.TickCount64;
		AbortBowlEating(tickCount);
		if (TryPressInvitationYarn(tickCount, position))
		{
			_petClicks.Clear();
			e.Handled = true;
			return;
		}
		if (_petClicks.Press(tickCount, position.X, position.Y, SystemInformation.DoubleClickTime, doubleClickSize.Width, doubleClickSize.Height))
		{
			FinishDrag();
			e.Handled = true;
			UpdateYarnInvitationPreflight(tickCount);
			OpenChatPanel();
			return;
		}
		int? goalX = _goalX;
		if (goalX.HasValue || _bridgeDestination != null)
		{
			EndRoam(tickCount);
		}
		_pet.CaptureMouse();
		e.Handled = true;
	}

	private void PetPointerMoved(System.Windows.Input.MouseEventArgs e)
	{
		if (_nestPointerOccupied)
		{
			if (e.LeftButton == MouseButtonState.Pressed)
			{
				UpdateNestDrag(System.Windows.Forms.Cursor.Position);
			}
			e.Handled = true;
		}
		else if (_dragging)
		{
			DragAlongTaskbar(e);
		}
		else
		{
			if (!_petClicks.IsPressed)
			{
				return;
			}
			if (e.LeftButton != MouseButtonState.Pressed)
			{
				_petClicks.Clear();
				return;
			}
			System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
			System.Drawing.Size dragSize = SystemInformation.DragSize;
			int startX = _petClicks.StartX;
			if (_petClicks.DragStarted(position.X, position.Y, Math.Max(3, dragSize.Width / 2), Math.Max(3, dragSize.Height / 2)) && StartDrag(startX))
			{
				DragAlongTaskbar(e);
				e.Handled = true;
			}
		}
	}

	private void PetRelease(MouseButtonEventArgs e)
	{
		if (_nestPointerOccupied)
		{
			UpdateNestDrag(System.Windows.Forms.Cursor.Position);
			EndNestPointer(_pet, clickAllowed: true);
			e.Handled = true;
		}
		else if (_dragging)
		{
			e.Handled = true;
			FinishDrag(dropped: true);
		}
		else if (_yarnInvite.Pressed)
		{
			_yarnInvite.Release();
			if (_pet.IsMouseCaptured)
			{
				_pet.ReleaseMouseCapture();
			}
			e.Handled = true;
		}
		else if (_petClicks.IsPressed)
		{
			System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
			System.Drawing.Size dragSize = SystemInformation.DragSize;
			_petClicks.Release(position.X, position.Y, Math.Max(3, dragSize.Width / 2), Math.Max(3, dragSize.Height / 2));
			if (_pet.IsMouseCaptured)
			{
				_pet.ReleaseMouseCapture();
			}
			e.Handled = true;
		}
	}

	private void UpdatePetClick(long now)
	{
		if (_bowlVisit == BowlVisitPhase.Travel || _nestPhase == NestPhase.Walking)
		{
			_petClicks.Clear();
		}
		else if (_petClicks.Pop(now) && !_menu.IsOpen && !_dragging && _sizeDialog == null)
		{
			Window chatPanel = _chatPanel;
			if (chatPanel == null || !chatPanel.IsVisible)
			{
				StartPetPlay(Game.Pat);
			}
		}
	}

	private void ConfigurePondMenu(System.Windows.Controls.MenuItem game)
	{
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "鱼塘…"
		};
		menuItem.Click += delegate
		{
			OpenDoulongPond();
		};
		game.Items.Add(menuItem);
		base.Closed += delegate
		{
			_pondLife.Cancel();
		};
	}

	internal static bool PondHours(TimeSpan local)
	{
		if (local >= TimeSpan.FromHours(8))
		{
			return local < TimeSpan.FromHours(22.5);
		}
		return false;
	}

	private bool PondBusy()
	{
		if (IsDailyActivityPlaying)
		{
			return true;
		}
		if (_desktopToyActive != null)
		{
			return true;
		}
		if (!BowlEatingActive && !ActivityAway && !_farmVisitPending && !NestActive && !_dragging && _play == Game.None && !_menu.IsOpen && !_submitGate.IsBusy && _thinkingToken == 0 && !(_state == "dizzy") && _chatterRun == null)
		{
			Window chatPanel = _chatPanel;
			if (chatPanel == null || !chatPanel.IsVisible)
			{
				Window sizeDialog = _sizeDialog;
				if (sizeDialog == null || !sizeDialog.IsVisible)
				{
					Window chanceDialog = _chanceDialog;
					if (chanceDialog == null || !chanceDialog.IsVisible)
					{
						Window notebook = _notebook;
						if (notebook == null || !notebook.IsVisible)
						{
							return _manualScreenPanel?.IsVisible ?? false;
						}
					}
				}
			}
		}
		return true;
	}

	private static GameOuting PickGameOuting(bool farm, bool pond, bool coin)
	{
		if (farm)
		{
			if (pond)
			{
				if (!coin)
				{
					return GameOuting.Pond;
				}
				return GameOuting.Farm;
			}
			return GameOuting.Farm;
		}
		if (pond)
		{
			return GameOuting.Pond;
		}
		return GameOuting.None;
	}

	internal static int CheckPondSchedule()
	{
		if (PickGameOuting(farm: true, pond: true, coin: true) != GameOuting.Farm || PickGameOuting(farm: true, pond: true, coin: false) != GameOuting.Pond || PickGameOuting(farm: false, pond: true, coin: true) != GameOuting.Pond || PickGameOuting(farm: true, pond: false, coin: false) != GameOuting.Farm || PickGameOuting(farm: false, pond: false, coin: true) != GameOuting.None)
		{
			return 201;
		}
		if (PondHours(TimeSpan.FromHours(7.99)) || !PondHours(TimeSpan.FromHours(8)) || !PondHours(TimeSpan.FromHours(22.49)) || PondHours(TimeSpan.FromHours(22.5)))
		{
			return 202;
		}
		System.Windows.Point point = PondDockFoot(1.0);
		System.Windows.Point point2 = PondDockFoot(0.48);
		if (point.X != 162.0 || point.Y != 321.0 || point2.X != 67.0 || point2.Y != 356.0 || PondDockFoot(0.0).Y <= point2.Y || point.X >= 295.0)
		{
			return 249;
		}
		int num = DoulongPondCore.CheckSharedPool();
		if (num != 0)
		{
			return num;
		}
		return CheckInstantPondAndFarm();
	}

	internal static bool TryReadPondPlan(JsonElement cmd, Guid id, JsonElement actions, out string operation, out int plot, out string fish)
	{
		operation = (fish = "");
		plot = -1;
		JsonElement value = default(JsonElement);
		int i = 0;
		JsonElement value2;
		Guid value3;
		JsonElement value4;
		bool flag = cmd.ValueKind != JsonValueKind.Object || cmd.EnumerateObject().Count() != 4 || !cmd.TryGetProperty("id", out value2) || value2.ValueKind != JsonValueKind.String || !value2.TryGetGuid(out value3) || value3 != id || !cmd.TryGetProperty("operation", out value) || value.ValueKind != JsonValueKind.String || !cmd.TryGetProperty("plot", out value4) || value4.ValueKind != JsonValueKind.Number || !value4.TryGetInt32(out i);
		if (!flag)
		{
			flag = ((i < 0 || i > 3) ? true : false);
		}
		JsonElement value5 = default(JsonElement);
		bool flag2 = flag || !cmd.TryGetProperty("fish", out value5) || value5.ValueKind != JsonValueKind.String;
		string text;
		if (!flag2)
		{
			text = value.GetString();
			flag2 = (!(text == "cast") && !(text == "reel")) || 1 == 0;
		}
		if (flag2)
		{
			return false;
		}
		string selectedOp = value.GetString();
		string selectedFish = value5.GetString();
		if ((object)DoulongPondCore.Kind(selectedFish) == null || (selectedOp == "cast" && !DoulongPondCore.Baits.Any((PondSpecies b) => b.Key == selectedFish)))
		{
			return false;
		}
		if (actions.ValueKind != JsonValueKind.Array || !actions.EnumerateArray().Any((JsonElement a) => a.GetProperty("operation").GetString() == selectedOp && a.GetProperty("plot").GetInt32() == i && a.GetProperty("fish").GetString() == selectedFish))
		{
			return false;
		}
		text = selectedOp;
		int num = i;
		string text2 = selectedFish;
		operation = text;
		plot = num;
		fish = text2;
		return true;
	}

	private async void AskPondAgent()
	{
		int eventRevision = _activeEventRevision;
		int manualTravelSupersessionRevision = _manualTravelOutingRevision;
		if (!CanDoAutomaticGame() || _pondVisitPending || !PondHours(DateTime.Now.TimeOfDay) || !CanReceivePlan() || PondBusy())
		{
			return;
		}
		string snapshot = null;
		string plan = null;
		try
		{
			JsonElement pond = JsonSerializer.SerializeToElement(GetDoulongPondPlan());
			JsonElement actions = default(JsonElement);
			JsonElement value;
			bool flag = !pond.TryGetProperty("ready", out value) || value.ValueKind != JsonValueKind.True || !pond.TryGetProperty("actions", out actions) || actions.ValueKind != JsonValueKind.Array;
			if (!flag)
			{
				int arrayLength = actions.GetArrayLength();
				flag = ((arrayLength < 1 || arrayLength > 16) ? true : false);
			}
			if (flag)
			{
				return;
			}
			_pondVisitPending = true;
			DateTimeOffset date = DateTimeOffset.UtcNow;
			DirectoryInfo directoryInfo = Directory.CreateDirectory(PondOutbox);
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None || directoryInfo.Parent == null || (directoryInfo.Parent.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return;
			}
			CleanupOldFarmOutbox(directoryInfo, date.UtcDateTime);
			Guid id = Guid.NewGuid();
			string text = id.ToString("N");
			string text2 = System.IO.Path.Combine(directoryInfo.FullName, text + ".json");
			using (FileStream fileStream = new FileStream(text2, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				snapshot = text2;
				JsonSerializer.Serialize(fileStream, new
				{
					id = id,
					requestedUtc = date,
					pond = pond
				});
				fileStream.Flush(flushToDisk: true);
			}
			plan = System.IO.Path.Combine(directoryInfo.FullName, text + ".plan");
			using CancellationTokenSource wait = CancellationTokenSource.CreateLinkedTokenSource(_pondLife.Token);
			wait.CancelAfter(TimeSpan.FromSeconds(145L));
			using HttpResponseMessage sent = await ChatSubmit(_chatAccess, id, "@doulong/pond/v1:" + text, wait.Token);
			if (!sent.IsSuccessStatusCode)
			{
				return;
			}
			while (CanReceivePlan() && PondHours(DateTime.Now.TimeOfDay))
			{
				await Task.Delay(1000, wait.Token);
				if (!CanDoAutomaticGame() || !CanReceivePlan() || !PondHours(DateTime.Now.TimeOfDay))
				{
					return;
				}
				FileInfo fileInfo = new FileInfo(plan);
				if (!fileInfo.Exists)
				{
					continue;
				}
				long length = fileInfo.Length;
				if (((length < 20 || length > 512) ? true : false) || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None || fileInfo.LastWriteTimeUtc < date.UtcDateTime.AddSeconds(-4.0))
				{
					return;
				}
				using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(plan));
				if (!TryReadPondPlan(jsonDocument.RootElement, id, actions, out string operation, out int plot, out string fish) || PondBusy())
				{
					return;
				}
				if (operation == "cast" && ApplyDoulongPondPlan(operation, plot, fish, out string _, 3900))
				{
					_pondScenePlot = plot;
					_pondSceneOperation = operation;
					_pondSceneAt = Environment.TickCount64;
					_pondReelPoseAt = 0L;
					_pondAutoLine = PondCore().ActiveLine;
					SpendChoreNeeds();
					DepartForPond(_pondSceneAt, operation);
				}
				else if (operation == "reel")
				{
					PondCast activeLine = PondCore().ActiveLine;
					if ((object)activeLine != null)
					{
						_pondScenePlot = plot;
						_pondSceneOperation = operation;
						_pondSceneAt = Environment.TickCount64;
						_pondReelPoseAt = 0L;
						_pondAutoLine = activeLine;
						SpendChoreNeeds();
						DepartForPond(_pondSceneAt, operation);
					}
				}
				return;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException || ex is OperationCanceledException || ex is HttpRequestException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			DeleteFarmHandoff(snapshot);
			DeleteFarmHandoff(plan);
			_pondVisitPending = false;
		}
		bool CanReceivePlan()
		{
			if (!TravelActive && manualTravelSupersessionRevision == _manualTravelOutingRevision)
			{
				if (VisitPlanAvailable())
				{
					return IsCurrentProactiveEvent(eventRevision);
				}
				return false;
			}
			return false;
		}
	}

	private void DepartForPond(long now, string operation)
	{
		if (!TravelActive)
		{
			EndRoam(now);
			_pondAway = true;
			_pondBackAt = now + 13500;
			_pondSign = ComposeFarmSign(operation, pond: true);
			SetRenderedFrame(_pondSign.Value);
			AutomationProperties.SetName(_pet, "豆龙去了鱼塘");
			if (_farmComeBack != null)
			{
				_farmComeBack.IsEnabled = true;
			}
			QueueBubblePosition();
		}
	}

	private void ReturnFromPond(long now)
	{
		if (_pondAway)
		{
			EndFarmSignPress(mayOpen: false);
			_pondAway = false;
			_pondAutoLine = null;
			_pondReelPoseAt = 0L;
			_pondSign = null;
			_pondScenePlot = -1;
			_pondSceneOperation = "";
			if (_farmComeBack != null)
			{
				_farmComeBack.IsEnabled = false;
			}
			AutomationProperties.SetName(_pet, "豆龙");
			SetState("idle", now);
			_nextRoam = now + 10000;
			QueueBubblePosition();
		}
	}

	private bool UpdatePondPresence(long now)
	{
		if (!_pondAway)
		{
			return false;
		}
		PondCast pondAutoLine = _pondAutoLine;
		if ((object)pondAutoLine != null && now >= _pondSceneAt + 2300)
		{
			DateTimeOffset now2 = DateTimeOffset.Now;
			if (PondCore().ActiveLine != pondAutoLine)
			{
				_pondAutoLine = null;
				_pondBackAt = now + 2400;
			}
			else if (now2 >= DoulongPondCore.HookReady(pondAutoLine))
			{
				_pondAutoLine = null;
				_pondReelPoseAt = now;
				if (GamePlanBridgeAvailable)
				{
					ApplyDoulongPondPlan("reel", 0, pondAutoLine.Fish, out string _);
				}
				_pondBackAt = now + 4750;
			}
		}
		if (now >= _pondBackAt && !_signPress)
		{
			ReturnFromPond(now);
			return false;
		}
		Frame? pondSign = _pondSign;
		if (pondSign.HasValue)
		{
			Frame valueOrDefault = pondSign.GetValueOrDefault();
			pondSign = _renderedFrame;
			if (!pondSign.HasValue || pondSign.GetValueOrDefault().Bitmap != valueOrDefault.Bitmap)
			{
				SetRenderedFrame(valueOrDefault);
			}
		}
		if (now >= _nextAnchorCheck)
		{
			_nextAnchorCheck = now + 800;
			ClampToScreen();
		}
		return true;
	}

	private void ConfigureMouseReaction(Grid host)
	{
		host.Children.Add(_reactionLayer);
		SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 241, 163));
		solidColorBrush.Freeze();
		SolidColorBrush solidColorBrush2 = new SolidColorBrush(System.Windows.Media.Color.FromRgb(166, 100, 61));
		solidColorBrush2.Freeze();
		for (int i = 0; i < _stars.Length; i++)
		{
			PointCollection pointCollection = new PointCollection(10);
			for (int j = 0; j < 10; j++)
			{
				double num = -Math.PI / 2.0 + (double)j * Math.PI / 5.0;
				double num2 = ((j % 2 == 0) ? 7.0 : 3.0);
				pointCollection.Add(new System.Windows.Point(8.0 + num2 * Math.Cos(num), 8.0 + num2 * Math.Sin(num)));
			}
			Polygon polygon = new Polygon
			{
				Points = pointCollection,
				Fill = solidColorBrush,
				Stroke = solidColorBrush2,
				StrokeThickness = 1.05,
				RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
			};
			_stars[i] = polygon;
			_reactionLayer.Children.Add(polygon);
		}
	}

	private bool UpdateMouseReaction(long now)
	{
		int num;
		if (_thinkingToken == 0 && _gazeToggle.IsChecked && !_dragging && !_menu.IsOpen && _sizeDialog == null)
		{
			Window chatPanel = _chatPanel;
			if (chatPanel == null || !chatPanel.IsVisible)
			{
				num = ((System.Windows.Forms.Control.MouseButtons != MouseButtons.None) ? 1 : 0);
				goto IL_006c;
			}
		}
		num = 1;
		goto IL_006c;
		IL_006c:
		bool flag = (byte)num != 0;
		if (_dizzyUntil != 0L)
		{
			if (!flag && now < _dizzyUntil)
			{
				PaintDizzy(now);
				return true;
			}
			_dizzyUntil = 0L;
			_reactionLayer.Visibility = Visibility.Collapsed;
			if (_state == "dizzy")
			{
				SetState("idle", now);
			}
		}
		if (flag || _state != "idle" || !TryGetPetRect(out var rect))
		{
			_mouseShake.Clear();
			return false;
		}
		if (rect.Left != _lastReactionLeft || rect.Top != _lastReactionTop)
		{
			_mouseShake.Clear();
			_lastReactionLeft = rect.Left;
			_lastReactionTop = rect.Top;
		}
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		double radius = Math.Clamp((double)Math.Max(rect.Width, rect.Height) * 1.18, 125.0, 255.0);
		if (!_mouseShake.Observe(now, (double)position.X - ((double)rect.Left + (double)rect.Width * 0.38), (double)position.Y - ((double)rect.Top + (double)rect.Height * 0.42), radius))
		{
			return false;
		}
		EndRoam(now);
		SetState("dizzy", now);
		_dizzyStarted = now;
		CareClock.State = CareClock.State.Change(0, -8);
		SaveCareIfChanged();
		_dizzyUntil = now + 1915;
		_reactionLayer.Visibility = Visibility.Visible;
		PaintDizzy(now);
		return true;
	}

	private void PaintDizzy(long now)
	{
		long num = now - _dizzyStarted;
		int num2 = DizzyPlayback.FrameAt(num);
		if (num2 >= 0 && num2 != _index)
		{
			_index = num2;
			SetRenderedFrame(_strips["dizzy"][num2]);
		}
		double num3 = ((_index == 2) ? 0.22 : ((_index == 1 || _index == 3) ? 0.18 : 0.15));
		double num4 = (double)num / 1000.0 * 5.4;
		double num5 = Math.Clamp(base.ActualWidth / 144.0, 0.55, 1.6);
		double num6 = Math.Min(1.0, Math.Max(0.0, (double)(_dizzyUntil - now) / 430.0));
		for (int i = 0; i < _stars.Length; i++)
		{
			double num7 = num4 + (double)(i * 2) * Math.PI / (double)_stars.Length;
			double num8 = base.ActualWidth * 0.43 + Math.Cos(num7) * base.ActualWidth * 0.21;
			double num9 = base.ActualHeight * num3 + Math.Sin(num7) * base.ActualHeight * 0.055;
			Canvas.SetLeft(_stars[i], num8 - 8.0);
			Canvas.SetTop(_stars[i], num9 - 8.0);
			_stars[i].Opacity = num6 * (0.77 + 0.19 * Math.Sin(num7));
			TransformGroup transformGroup = _stars[i].RenderTransform as TransformGroup;
			if (transformGroup == null)
			{
				transformGroup = new TransformGroup();
				transformGroup.Children.Add(new ScaleTransform(num5, num5));
				transformGroup.Children.Add(new RotateTransform());
				_stars[i].RenderTransform = transformGroup;
			}
			((ScaleTransform)transformGroup.Children[0]).ScaleX = num5;
			((ScaleTransform)transformGroup.Children[0]).ScaleY = num5;
			((RotateTransform)transformGroup.Children[1]).Angle = num7 * 180.0 / Math.PI * 0.28;
		}
	}

	private static bool FromTitleHandle(Grid title, System.Windows.Controls.Button exclusion, System.Windows.Point point)
	{
		if (point.X < 0.0 || point.Y < 0.0 || point.X > title.ActualWidth || point.Y > title.ActualHeight)
		{
			return false;
		}
		if (exclusion.Visibility != Visibility.Visible || exclusion.ActualWidth <= 0.0 || exclusion.ActualHeight <= 0.0)
		{
			return true;
		}
		return !new System.Windows.Rect(exclusion.TranslatePoint(default(System.Windows.Point), title), new System.Windows.Size(exclusion.ActualWidth, exclusion.ActualHeight)).Contains(point);
	}

	private static void WireReplyDrag(Grid title, System.Windows.Controls.Button close, Window host, ReplyDragState state, Action changed)
	{
		Grid grid = title;
		if (grid.Background == null)
		{
			System.Windows.Media.Brush brush = (grid.Background = System.Windows.Media.Brushes.Transparent);
		}
		title.Cursor = System.Windows.Input.Cursors.SizeAll;
		close.Cursor = System.Windows.Input.Cursors.Arrow;
		title.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (e.LeftButton == MouseButtonState.Pressed && FromTitleHandle(title, close, e.GetPosition(title)))
			{
				nint handle = new WindowInteropHelper(host).Handle;
				if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect))
				{
					e.Handled = true;
					state.Moving = true;
					try
					{
						host.DragMove();
					}
					catch (InvalidOperationException)
					{
					}
					finally
					{
						state.Moving = false;
						if (GetWindowRect(handle, out var rect2) && (rect2.Left != rect.Left || rect2.Top != rect.Top))
						{
							state.Manual = true;
						}
						if (state.Manual)
						{
							ClampManualReplyWindow(host);
						}
						changed();
					}
				}
			}
		};
	}

	private static Screen? ReplyWindowScreen(Window host)
	{
		nint handle = new WindowInteropHelper(host).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
		{
			return null;
		}
		return Screen.FromRectangle(System.Drawing.Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom));
	}

	private static int ClampReplyAxis(int min, int max, int start, int size)
	{
		return Math.Clamp(start, min, Math.Max(min, max - size));
	}

	private static void ClampManualReplyWindow(Window host)
	{
		nint handle = new WindowInteropHelper(host).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
		{
			return;
		}
		Screen screen = ReplyWindowScreen(host);
		if (screen != null)
		{
			System.Drawing.Rectangle workingArea = screen.WorkingArea;
			(int, int) tuple = (ClampReplyAxis(workingArea.Left, workingArea.Right, rect.Left, rect.Right - rect.Left), ClampReplyAxis(workingArea.Top, workingArea.Bottom, rect.Top, rect.Bottom - rect.Top));
			if (tuple.Item1 != rect.Left || tuple.Item2 != rect.Top)
			{
				SetWindowPos(handle, IntPtr.Zero, tuple.Item1, tuple.Item2, 0, 0, 21u);
			}
		}
	}

	private void AddReplyInboxMenu(System.Windows.Controls.MenuItem root)
	{
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "收件夹…"
		};
		menuItem.Click += delegate
		{
			OpenReplyInbox();
		};
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
		{
			Header = "收起全部回复"
		};
		menuItem2.Click += delegate
		{
			ArchiveAllVisibleReplies();
		};
		root.Items.Add(menuItem);
		System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem
		{
			Header = "恢复回复窗口位置"
		};
		menuItem3.Click += delegate
		{
			_bubbleDrag.Manual = false;
			_inboxDrag.Manual = false;
			QueueBubblePosition();
			Window replyInbox = _replyInbox;
			if (replyInbox != null)
			{
				PlaceReplyInbox(replyInbox);
			}
		};
		root.Items.Add(menuItem2);
		root.Items.Add(menuItem3);
	}

	private bool ArchiveVisibleReply(Border card, bool refresh = true)
	{
		int num = _visibleReplies.FindIndex(((Border Card, ReplyInboxEntry Entry) item) => item.Card == card);
		if (num < 0)
		{
			return false;
		}
		if (ReferenceEquals(card, _dotSubscriptionHint))
		{
			DismissVisibleReply(card);
			return true;
		}
		if (!_replyStore.TryWrite(_visibleReplies[num].Entry, out string error))
		{
			if (!_archiveErrors.TryGetValue(card, out TextBlock value) && card.Child is StackPanel stackPanel)
			{
				value = PetText("", 12.0, PetPurple);
				value.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
				stackPanel.Children.Add(value);
				AutomationProperties.SetLiveSetting(value, AutomationLiveSetting.Polite);
				_archiveErrors.Add(card, value);
			}
			if (value != null)
			{
				value.Text = error;
			}
			QueueBubblePosition();
			return false;
		}
		DismissVisibleReply(card);
		if (refresh)
		{
			_inboxPage = 0;
			_inboxNotice = "";
			RefreshReplyInbox();
		}
		return true;
	}

	private void DismissVisibleReply(Border card)
	{
		if (ReferenceEquals(card, _dotSubscriptionHint)) _dotSubscriptionHint = null;
		int num = _visibleReplies.FindIndex(((Border Card, ReplyInboxEntry Entry) item) => item.Card == card);
		if (num >= 0)
		{
			_archiveErrors.Remove(card);
			_visibleReplies.RemoveAt(num);
			_replyCards?.Children.Remove(card);
			if (_visibleReplies.Count == 0)
			{
				_bubble?.Close();
			}
			else
			{
				QueueBubblePosition();
			}
		}
	}

	private void ArchiveAllVisibleReplies()
	{
		int num = 0;
		(Border, ReplyInboxEntry)[] array = _visibleReplies.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			Border item = array[i].Item1;
			if (!ArchiveVisibleReply(item, refresh: false))
			{
				num++;
			}
		}
		_inboxPage = 0;
		_inboxNotice = ((num == 0) ? "" : ("有 " + num + " 条没有收起，仍留在气泡中。"));
		RefreshReplyInbox();
	}

	private void OpenReplyInbox()
	{
		if (_replyInbox != null)
		{
			_replyInbox.Activate();
			return;
		}
		EndRoam(Environment.TickCount64);
		_inboxPage = 0;
		_inboxNotice = "";
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(15.0)
		};
		System.Windows.Controls.Button button = PetButton("×", primary: false);
		AutomationProperties.SetName(button, "关闭收件夹");
		Grid grid = TitleRow("收件夹", "", button);
		stackPanel.Children.Add(grid);
		TextBlock textBlock = PetText("", 12.0, PetMuted);
		textBlock.Margin = new Thickness(4.0, 8.0, 0.0, 3.0);
		stackPanel.Children.Add(textBlock);
		System.Windows.Controls.Button button2 = PetButton("收起全部回复", primary: false);
		button2.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		button2.Margin = new Thickness(4.0, 3.0, 0.0, 4.0);
		button2.Click += delegate
		{
			ArchiveAllVisibleReplies();
		};
		stackPanel.Children.Add(button2);
		StackPanel stackPanel2 = new StackPanel();
		ScrollViewer element = new ScrollViewer
		{
			Content = stackPanel2,
			MaxHeight = 380.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		AutomationProperties.SetName(element, "已收起的回复");
		stackPanel.Children.Add(element);
		Window host = PetChrome("豆龙收件夹", 370.0, stackPanel);
		_replyInbox = host;
		_inboxRows = stackPanel2;
		_inboxCount = textBlock;
		WireReplyDrag(grid, button, host, _inboxDrag, delegate
		{
			PlaceReplyInbox(host);
		});
		button.Click += delegate
		{
			host.Close();
		};
		host.Closed += delegate
		{
			_replyInbox = null;
			_inboxRows = null;
			_inboxCount = null;
			_inboxDrag.Manual = false;
		};
		host.ContentRendered += delegate
		{
			PlaceReplyInbox(host);
		};
		host.SizeChanged += delegate
		{
			if (host.IsVisible)
			{
				PlaceReplyInbox(host);
			}
		};
		RefreshReplyInbox();
		host.Show();
		PlaceReplyInbox(host);
	}

	private void PlaceReplyInbox(Window host)
	{
		if (_inboxDrag.Moving)
		{
			return;
		}
		if (_inboxDrag.Manual)
		{
			Screen screen = ReplyWindowScreen(host);
			if (screen != null && _inboxRows?.Parent is ScrollViewer scrollViewer)
			{
				double num = Math.Clamp((double)screen.WorkingArea.Height / VisualTreeHelper.GetDpi(host).DpiScaleY - 175.0, 100.0, 380.0);
				if (Math.Abs(scrollViewer.MaxHeight - num) > 0.5)
				{
					scrollViewer.MaxHeight = num;
				}
			}
			ClampManualReplyWindow(host);
		}
		else
		{
			PinNearPet(host, above: true);
		}
	}

	private void RefreshReplyInbox()
	{
		StackPanel rows = _inboxRows;
		if (rows == null)
		{
			return;
		}
		TextBlock inboxCount = _inboxCount;
		if (inboxCount == null)
		{
			return;
		}
		rows.Children.Clear();
		if (!_replyStore.TryList(out string[] ids))
		{
			inboxCount.Text = "暂时无法读取收件夹，记录没有删除。";
			return;
		}
		inboxCount.Text = "已收起 " + ids.Length + " 条 · 仅在本机加密保存" + ((_inboxNotice.Length == 0) ? "" : ("\n" + _inboxNotice));
		if (ids.Length == 0)
		{
			TextBlock textBlock = PetText("收起的回复和图片会放在这里。", 14.0, PetMuted);
			textBlock.Margin = new Thickness(7.0, 11.0, 7.0, 9.0);
			rows.Children.Add(textBlock);
			return;
		}
		_inboxPage = Math.Clamp(_inboxPage, 0, (ids.Length - 1) / 12);
		for (int i = _inboxPage * 12; i < Math.Min(ids.Length, (_inboxPage + 1) * 12); i++)
		{
			string id = ids[i];
			ReplyInboxEntry replyInboxEntry = _replyStore.Read(id);
			(Border Card, System.Windows.Controls.Button Close) tuple = ComposePetReplyCard(replyInboxEntry?.Text ?? "这条记录无法读取，没有被删除。", replyInboxEntry?.Image);
			Border item = tuple.Card;
			System.Windows.Controls.Button item2 = tuple.Close;
			item2.ToolTip = "删除这条记录";
			AutomationProperties.SetName(item2, "删除这条收件夹记录");
			item2.Click += delegate
			{
				if (_replyInbox != null)
				{
					_inboxNotice = (_replyStore.Delete(id) ? "" : "删除失败，记录未更改。");
					RefreshReplyInbox();
				}
			};
			if ((object)replyInboxEntry != null && item.Child is StackPanel stackPanel)
			{
				TextBlock textBlock2 = PetText(replyInboxEntry.When.ToString("MM-dd HH:mm"), 11.0, PetMuted);
				textBlock2.Margin = new Thickness(0.0, 5.0, 0.0, 0.0);
				stackPanel.Children.Add(textBlock2);
			}
			rows.Children.Add(item);
		}
		StackPanel nav = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			Margin = new Thickness(7.0)
		};
		if (ids.Length > 12)
		{
			AddPage("较新的回复", -1, _inboxPage > 0);
			AddPage("更早的回复", 1, (_inboxPage + 1) * 12 < ids.Length);
			rows.Children.Add(nav);
		}
		void AddPage(string label, int increment, bool enabled)
		{
			System.Windows.Controls.Button button = PetButton(label, primary: false);
			button.IsEnabled = enabled;
			button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
			button.Click += delegate
			{
				_inboxPage += increment;
				_inboxNotice = "";
				RefreshReplyInbox();
				if (rows.Parent is ScrollViewer scrollViewer)
				{
					scrollViewer.ScrollToTop();
				}
			};
			nav.Children.Add(button);
		}
	}

	private void ConfigureReplyMedia()
	{
		if (!string.IsNullOrWhiteSpace(_chatAccess))
		{
			_replyMediaClock.Tick += delegate
			{
				CheckReplyMedia();
			};
			base.ContentRendered += delegate
			{
				_replyMediaClock.Start();
				CheckReplyMedia();
			};
			base.Closed += delegate
			{
				_replyMediaClock.Stop();
			};
		}
	}

	private static bool PlainFile(FileSystemInfo item)
	{
		if (item.Exists)
		{
			return (item.Attributes & FileAttributes.ReparsePoint) == 0;
		}
		return false;
	}

	private void CheckReplyMedia()
	{
		System.Windows.Controls.MenuItem syncToggle = _syncToggle;
		if (syncToggle == null || !syncToggle.IsChecked)
		{
			return;
		}
		try
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(ReplyMediaPath);
			if (!PlainFile(directoryInfo))
			{
				return;
			}
			Guid result;
			foreach (FileInfo item in (from f in directoryInfo.EnumerateFiles("*.ready", SearchOption.TopDirectoryOnly)
				where Guid.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(f.Name), "N", out result)
				orderby f.LastWriteTimeUtc
				select f).Take(5))
			{
				if (!PlainFile(item))
				{
					continue;
				}
				FileInfo fileInfo = new FileInfo(System.IO.Path.ChangeExtension(item.FullName, ".png"));
				if (!PlainFile(fileInfo) || item.Length > 14000 || fileInfo.Length > 12582912)
				{
					continue;
				}
				try
				{
					using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(item.FullName));
					JsonElement rootElement = jsonDocument.RootElement;
					if (rootElement.ValueKind != JsonValueKind.Object || !rootElement.TryGetProperty("caption", out var value) || value.ValueKind != JsonValueKind.String)
					{
						continue;
					}
					string text = value.GetString();
					if (text == null || text.Length > 3600)
					{
						continue;
					}
					byte[] array = File.ReadAllBytes(fileInfo.FullName);
					if (ReplyImageEnvelope.ValidPng(array))
					{
						using MemoryStream streamSource = new MemoryStream(array, writable: false);
						BitmapImage bitmapImage = new BitmapImage();
						bitmapImage.BeginInit();
						bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
						bitmapImage.StreamSource = streamSource;
						bitmapImage.DecodePixelWidth = 780;
						bitmapImage.EndInit();
						bitmapImage.Freeze();
						item.Delete();
						AppendPersistentBubble(text, bitmapImage);
						fileInfo.Delete();
					}
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is NotSupportedException || ex is FileFormatException) ? 1 : 0) != 0)
				{
				}
			}
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	private void AppendPersistentBubble(string value, BitmapSource? image = null, string? actionLabel = null, Func<bool>? action = null, bool setupHint = false)
	{
		if ((!setupHint && QueueGameNoticeIfQuiet(delegate
		{
			AppendPersistentBubble(value, image, actionLabel, action);
		})) || (string.IsNullOrWhiteSpace(value) && image == null))
		{
			return;
		}
		if (_bubble == null)
		{
			StackPanel stackPanel = new StackPanel();
			ScrollViewer scrollViewer = new ScrollViewer
			{
				Content = stackPanel,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
				Background = System.Windows.Media.Brushes.Transparent,
				MaxHeight = 520.0,
				CanContentScroll = false,
				UseLayoutRounding = true,
				SnapsToDevicePixels = true
			};
			DockPanel dockPanel = new DockPanel
			{
				LastChildFill = true,
				Background = System.Windows.Media.Brushes.Transparent
			};
			_replyTail = new System.Windows.Shapes.Path
			{
				Fill = Tone(251, 220, 235),
				Stroke = Tone(177, 143, 210),
				StrokeThickness = 1.65,
				StrokeLineJoin = PenLineJoin.Round,
				IsHitTestVisible = false
			};
			_replyTailArea = new Canvas
			{
				Height = 19.0,
				Margin = new Thickness(0.0, -8.0, 0.0, 0.0),
				IsHitTestVisible = false
			};
			_replyTailArea.Children.Add(_replyTail);
			DockPanel.SetDock(_replyTailArea, Dock.Bottom);
			System.Windows.Controls.Panel.SetZIndex(_replyTailArea, 1);
			dockPanel.Children.Add(_replyTailArea);
			dockPanel.Children.Add(scrollViewer);
			Window host = new Window
			{
				Owner = this,
				Title = "豆龙的回复",
				Width = 327.0,
				SizeToContent = SizeToContent.Height,
				ShowInTaskbar = false,
				ShowActivated = false,
				Topmost = true,
				AllowsTransparency = true,
				Background = System.Windows.Media.Brushes.Transparent,
				WindowStyle = WindowStyle.None,
				ResizeMode = ResizeMode.NoResize,
				UseLayoutRounding = true,
				SnapsToDevicePixels = true,
				Content = dockPanel,
				Left = -10000.0,
				Top = -10000.0
			};
			_bubble = host;
			_replyCards = stackPanel;
			_replyScroll = scrollViewer;
			host.ContentRendered += delegate
			{
				QueueBubblePosition();
			};
			host.LocationChanged += delegate
			{
				if (_bubbleDrag.Manual || _bubbleDrag.Moving)
				{
					PointReplyTail(host);
				}
			};
			host.SizeChanged += delegate
			{
				QueueBubblePosition();
			};
			host.Closing += delegate(object? _, CancelEventArgs e)
			{
				if (_visibleReplies.Count > 0)
				{
					e.Cancel = true;
				}
			};
			host.Closed += delegate
			{
				if (_bubble == host)
				{
					_bubble = null;
					_replyScroll = null;
					_replyCards = null;
					_replyTail = null;
					_replyTailArea = null;
					_scrollToNewest = false;
					_visibleReplies.Clear();
					_archiveErrors.Clear();
					_bubbleDrag.Manual = false;
				}
			};
		}
		ReplyInboxEntry item = new ReplyInboxEntry(value, image, DateTimeOffset.Now);
		var (card, button) = ComposePetReplyCard(value, image, setupHint ? "豆龙的小提示" : "豆龙的回复");
		if (setupHint) _dotSubscriptionHint = card;
		_visibleReplies.Add((card, item));
		if (card.Child is StackPanel stackPanel2 && stackPanel2.Children[0] is Grid title)
		{
			Window bubble = _bubble;
			if (bubble != null)
			{
				WireReplyDrag(title, button, bubble, _bubbleDrag, QueueBubblePosition);
			}
		}
		AutomationProperties.SetName(button, setupHint ? "关闭订阅提示" : "收起这条回复到收件夹");
		button.ToolTip = setupHint ? "关闭订阅提示" : "收起到收件夹";
		button.Click += delegate
		{
			ArchiveVisibleReply(card);
		};
		if (action != null && !string.IsNullOrWhiteSpace(actionLabel) && card.Child is StackPanel stackPanel3)
		{
			System.Windows.Controls.Button actionButton = PetButton(actionLabel, primary: true);
			actionButton.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			actionButton.Margin = new Thickness(0.0, 9.0, 0.0, 0.0);
			TextBlock actionStatus = PetText("", 12.0, PetMuted);
			actionStatus.Margin = new Thickness(0.0, 5.0, 0.0, 0.0);
			actionStatus.Visibility = Visibility.Collapsed;
			AutomationProperties.SetLiveSetting(actionStatus, AutomationLiveSetting.Polite);
			bool actionRunning = false;
			bool actionSucceeded = false;
			actionButton.Click += delegate
			{
				if (!(actionRunning || actionSucceeded))
				{
					actionRunning = true;
					try
					{
						if (action())
						{
							actionSucceeded = true;
							actionButton.IsEnabled = false;
							DismissVisibleReply(card);
							return;
						}
					}
					catch (Exception ex) when (!(ex is OutOfMemoryException) && !(ex is StackOverflowException) && !(ex is AccessViolationException))
					{
					}
					finally
					{
						actionRunning = false;
					}
					actionStatus.Text = "没能保存，请重试。";
					actionStatus.Visibility = Visibility.Visible;
					QueueBubblePosition();
				}
			};
			stackPanel3.Children.Add(actionButton);
			stackPanel3.Children.Add(actionStatus);
		}
		_replyCards.Children.Add(card);
		_scrollToNewest = true;
		Window bubble2 = _bubble;
		if (bubble2 != null && !bubble2.IsVisible)
		{
			_bubble.Show();
		}
		QueueBubblePosition();
		if (!setupHint && image == null)
		{
			CheckMirrorReceipt(value, card);
		}
	}

	private void PointReplyTail(Window stack)
	{
		System.Windows.Shapes.Path replyTail = _replyTail;
		if (replyTail == null)
		{
			return;
		}
		Canvas replyTailArea = _replyTailArea;
		if (replyTailArea == null || !TryGetThinkingAnchorRect(out var rectangle))
		{
			return;
		}
		nint handle = new WindowInteropHelper(stack).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
		{
			return;
		}
		double dpiScaleX = VisualTreeHelper.GetDpi(stack).DpiScaleX;
		double actualWidth = stack.ActualWidth;
		double? num = _replyScroll?.ViewportWidth;
		double num2;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			if (valueOrDefault > 0.0 && double.IsFinite(valueOrDefault))
			{
				num2 = Math.Min(actualWidth, valueOrDefault);
				goto IL_00d4;
			}
		}
		num2 = actualWidth;
		goto IL_00d4;
		IL_00d4:
		double cardWidth = num2;
		if (ReplyTailGeometry.TryCreate(actualWidth, cardWidth, ((double)rectangle.Left + (double)rectangle.Width * 0.39 - (double)rect.Left) / dpiScaleX, out (double, double, double) geometry))
		{
			bool flag = (double)rectangle.Top + (double)rectangle.Height * 0.49 >= (double)(rect.Top + rect.Bottom) * 0.5;
			Dock dock = ((!flag) ? Dock.Top : Dock.Bottom);
			if (DockPanel.GetDock(replyTailArea) != dock)
			{
				DockPanel.SetDock(replyTailArea, dock);
				replyTailArea.Margin = (flag ? new Thickness(0.0, -8.0, 0.0, 0.0) : new Thickness(0.0, 0.0, 0.0, -8.0));
			}
			double num3 = (flag ? 2 : 17);
			double num4 = (flag ? 17 : 2);
			double num5 = num4 - num3;
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new System.Windows.Point(geometry.Item1, num3), isFilled: true, isClosed: false);
				streamGeometryContext.BezierTo(new System.Windows.Point(geometry.Item1, num3 + num5 * 0.28), new System.Windows.Point(geometry.Item3, num3 + num5 * 0.72), new System.Windows.Point(geometry.Item3, num4), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.BezierTo(new System.Windows.Point(geometry.Item3, num3 + num5 * 0.72), new System.Windows.Point(geometry.Item2, num3 + num5 * 0.28), new System.Windows.Point(geometry.Item2, num3), isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			replyTail.Data = streamGeometry;
		}
	}

	private void QueueBubblePosition()
	{
		if (_bubble == null || _repinScheduled)
		{
			return;
		}
		_repinScheduled = true;
		base.Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)delegate
		{
			_repinScheduled = false;
			Window bubble = _bubble;
			if (bubble == null || !bubble.IsVisible)
			{
				return;
			}
			ScrollViewer replyScroll = _replyScroll;
			if (replyScroll == null)
			{
				return;
			}
			double? num;
			if (!_bubbleDrag.Moving)
			{
				num = null;
				if (_bubbleDrag.Manual)
				{
					Screen screen = ReplyWindowScreen(bubble);
					if (screen != null)
					{
						num = (double)screen.WorkingArea.Height / VisualTreeHelper.GetDpi(bubble).DpiScaleY - 32.0;
						goto IL_00db;
					}
				}
				if (TryGetThinkingAnchorRect(out var rectangle))
				{
					WorkArea workArea = AreaFor(rectangle);
					num = (double)(rectangle.Top - workArea.Top - 24) / VisualTreeHelper.GetDpi(this).DpiScaleY;
				}
				goto IL_00db;
			}
			goto IL_014e;
			IL_00db:
			if (num.HasValue)
			{
				double num2 = Math.Clamp(num.GetValueOrDefault(), 110.0, 520.0);
				if (Math.Abs(replyScroll.MaxHeight - num2) > 0.5)
				{
					replyScroll.MaxHeight = num2;
				}
			}
			if (_bubbleDrag.Manual)
			{
				ClampManualReplyWindow(bubble);
			}
			else
			{
				PinReplyNearDisplayedPet(bubble, above: true);
			}
			goto IL_014e;
			IL_014e:
			PointReplyTail(bubble);
			if (_scrollToNewest)
			{
				_scrollToNewest = false;
				replyScroll.ScrollToEnd();
				string environmentVariable = Environment.GetEnvironmentVariable("DOULONG_BUBBLE_VERIFY");
				if (_bubbleProbeWrites < 3 && !string.IsNullOrWhiteSpace(environmentVariable))
				{
					try
					{
						File.AppendAllText(environmentVariable, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + " " + (_replyCards?.Children.Count ?? 0) + Environment.NewLine);
						_bubbleProbeWrites++;
					}
					catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
					{
					}
				}
			}
		});
	}

	internal static int CheckSadActivity()
	{
		Frame?[][] array = new Frame?[4][]
		{
			LoadSadWalk(mirror: false),
			LoadSadWalk(mirror: true),
			LoadCompleteSadStrip("Doulong-Sad-Carry-Frames.png", mirror: false, 178),
			LoadCompleteSadStrip("Doulong-Sad-Think-Frames.png", mirror: false, 192)
		};
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Length != 6 || array[i].Any((Frame? x) => !x.HasValue))
			{
				return 185 + i;
			}
			HashSet<string> hashSet = new HashSet<string>();
			Frame?[] array2 = array[i];
			for (int num = 0; num < array2.Length; num++)
			{
				Frame? frame = array2[num];
				byte[] array3 = new byte[159744];
				frame.Value.Bitmap.CopyPixels(array3, 768, 0);
				hashSet.Add(Convert.ToHexString(SHA256.HashData(array3)));
				if (frame.Value.AlphaBottom < 175)
				{
					return 189 + i;
				}
			}
			if (hashSet.Count != 6)
			{
				return 193 + i;
			}
		}
		for (int num2 = 0; num2 < 18; num2++)
		{
			(int, long) tuple = SadWalkPhase(1000 + num2 * 96, 1000L);
			if (tuple.Item1 != num2 % 6 || tuple.Item2 != 1000 + (num2 + 1) * 96)
			{
				return 197;
			}
			if (SadWalkPhase(tuple.Item2 - 1, 1000L).Index != num2 % 6)
			{
				return 198;
			}
		}
		return 0;
	}

	private static (int Index, long Next) SadWalkPhase(long now, long started)
	{
		long num = Math.Max(0L, now - started);
		return (Index: (int)(num / 96 % 6), Next: now + 96 - num % 96);
	}

	private Frame? SadWalk(string pose, long now, out long next)
	{
		next = 0L;
		if ((!(pose == "left") && !(pose == "right")) || CareClock.State.Mood >= 30)
		{
			_sadWalkStarted = null;
			return null;
		}
		Frame?[] array = ((pose == "right") ? (_sadWalkRight ?? (_sadWalkRight = LoadSadWalk(mirror: true))) : (_sadWalkLeft ?? (_sadWalkLeft = LoadSadWalk(mirror: false))));
		if (array.Length == 0)
		{
			_sadWalkStarted = null;
			return null;
		}
		long valueOrDefault = _sadWalkStarted.GetValueOrDefault();
		long started;
		if (!_sadWalkStarted.HasValue)
		{
			valueOrDefault = now;
			_sadWalkStarted = valueOrDefault;
			started = valueOrDefault;
		}
		else
		{
			started = valueOrDefault;
		}
		(int, long) tuple = SadWalkPhase(now, started);
		next = tuple.Item2;
		return SadSlot(array, tuple.Item1);
	}

	private static Frame?[] LoadSadWalk(bool mirror)
	{
		Frame?[] array = ReadBodyStrip("Doulong-Sad-Walk-Frames.png", mirror, SadWalkRegistration);
		if (array.Length != 6 || !array.All((Frame? f) => f.HasValue))
		{
			return Array.Empty<Frame?>();
		}
		return array;
	}

	private Frame? SadCarry(int pose)
	{
		if (CareClock.State.Mood < 30)
		{
			return SadSlot(_sadCarry ?? (_sadCarry = LoadCompleteSadStrip("Doulong-Sad-Carry-Frames.png", mirror: false, 178)), pose);
		}
		return null;
	}

	private Frame? SadThink(int pose)
	{
		if (CareClock.State.Mood < 30)
		{
			return SadSlot(_sadThink ?? (_sadThink = LoadCompleteSadStrip("Doulong-Sad-Think-Frames.png", mirror: false, 192)), pose);
		}
		return null;
	}

	private static Frame? SadSlot(Frame?[] strip, int index)
	{
		if (index < 0 || index >= strip.Length)
		{
			return null;
		}
		return strip[index];
	}

	private static Frame?[] LoadCompleteSadStrip(string name, bool mirror, int maxHeight)
	{
		Frame?[] array = ReadBodyStrip(name, mirror, null, maxHeight);
		if (array.Length != 6 || !array.All((Frame? f) => f.HasValue))
		{
			return Array.Empty<Frame?>();
		}
		return array;
	}

	private int BeginReplyThinking()
	{
		if (ActivityAway)
		{
			return 0;
		}
		WakeNest(Environment.TickCount64);
		int num = _pendingThoughts.Start();
		if (_thinkingToken != 0)
		{
			return num;
		}
		_thinkingToken = num;
		_thinkingStarted = Environment.TickCount64;
		_thinkingPose = -1;
		if (_play == Game.None && !_dragging && _state != "dizzy")
		{
			EndRoam(_thinkingStarted);
		}
		if (_thinkingCloud == null)
		{
			SolidColorBrush solidColorBrush = Tone(86, 55, 131);
			SolidColorBrush fill = Tone(byte.MaxValue, 252, byte.MaxValue);
			Canvas canvas = new Canvas
			{
				Width = 83.0,
				Height = 51.0,
				IsHitTestVisible = false
			};
			System.Windows.Shapes.Path element = new System.Windows.Shapes.Path
			{
				Stroke = solidColorBrush,
				StrokeThickness = 1.7,
				StrokeLineJoin = PenLineJoin.Round,
				Fill = fill,
				Data = Geometry.Parse("M12,32 C4,31 4,21 10,18 C8,11 16,6 23,8 C28,2 39,2 45,7 C54,3 66,6 68,13 C76,13 80,23 75,29 C74,36 65,39 57,37 C51,42 41,41 35,37 C27,41 18,39 12,32 Z")
			};
			canvas.Children.Add(element);
			Ellipse element2 = new Ellipse
			{
				Width = 9.0,
				Height = 6.0,
				Stroke = solidColorBrush,
				StrokeThickness = 1.35,
				Fill = fill
			};
			Canvas.SetLeft(element2, 27.0);
			Canvas.SetTop(element2, 41.0);
			canvas.Children.Add(element2);
			Ellipse element3 = new Ellipse
			{
				Width = 4.0,
				Height = 3.0,
				Stroke = solidColorBrush,
				StrokeThickness = 1.0,
				Fill = fill
			};
			Canvas.SetLeft(element3, 21.0);
			Canvas.SetTop(element3, 48.0);
			canvas.Children.Add(element3);
			for (int i = 0; i < 3; i++)
			{
				Ellipse ellipse = new Ellipse
				{
					Width = 7.0,
					Height = 7.0,
					Fill = solidColorBrush,
					Opacity = 0.0
				};
				Canvas.SetLeft(ellipse, 25.0 + (double)i * 12.5);
				Canvas.SetTop(ellipse, 19.0);
				canvas.Children.Add(ellipse);
				_thinkDots[i] = ellipse;
			}
			Window window = new Window
			{
				Owner = this,
				Title = "豆龙正在思考",
				Width = 83.0,
				Height = 51.0,
				Left = -10000.0,
				Top = -10000.0,
				ShowInTaskbar = false,
				ShowActivated = false,
				Topmost = true,
				Focusable = false,
				IsHitTestVisible = false,
				AllowsTransparency = true,
				Background = System.Windows.Media.Brushes.Transparent,
				WindowStyle = WindowStyle.None,
				ResizeMode = ResizeMode.NoResize,
				Content = canvas
			};
			AutomationProperties.SetName(window, "豆龙正在思考");
			window.SourceInitialized += delegate
			{
				nint handle = new WindowInteropHelper(window).Handle;
				int num2 = PlayGetWindowLong(handle, -20);
				PlaySetWindowLong(handle, -20, num2 | 0x8000000 | 0x20);
			};
			window.ContentRendered += delegate
			{
				PaintThinkingCloud();
			};
			window.Closed += delegate
			{
				if (_thinkingCloud == window)
				{
					_thinkingCloud = null;
					_thinkClock?.Stop();
				}
			};
			_placedThoughtX = (_placedThoughtY = int.MinValue);
			_thinkingCloud = window;
			try
			{
				if (!YarnOwnsPlayVisual)
				{
					window.Show();
				}
			}
			catch (InvalidOperationException)
			{
				_thinkingCloud = null;
				EndReplyThinking(num);
				return 0;
			}
			if (_thinkClock == null)
			{
				_thinkClock = new DispatcherTimer(DispatcherPriority.Render)
				{
					Interval = TimeSpan.FromMilliseconds(35L)
				};
				_thinkClock.Tick += delegate
				{
					PaintThinkingCloud();
				};
			}
			_thinkClock.Start();
		}
		PaintThinkingCloud();
		return num;
	}

	private int CheckYarnThoughtVisual()
	{
		_yarnFurniture = YarnFurnitureMode.Legacy;
		int num = BeginReplyThinking();
		int num2 = BeginReplyThinking();
		if (num != 0 && num2 != num)
		{
			Window? thinkingCloud = _thinkingCloud;
			if (thinkingCloud != null && thinkingCloud.IsVisible)
			{
				StartPetPlay(Game.Ball);
				PaintThinkingCloud();
				if (_thinkingToken != 0)
				{
					Window? thinkingCloud2 = _thinkingCloud;
					if (thinkingCloud2 != null && !thinkingCloud2.IsVisible && !UpdateThinkingPose(Environment.TickCount64))
					{
						EndReplyThinking(num);
						if (_thinkingToken == 0)
						{
							return 181;
						}
						_play = Game.Caught;
						PaintThinkingCloud();
						Window? thinkingCloud3 = _thinkingCloud;
						if (thinkingCloud3 == null || thinkingCloud3.IsVisible)
						{
							return 182;
						}
						StopPetPlay(Environment.TickCount64);
						PaintThinkingCloud();
						Window? thinkingCloud4 = _thinkingCloud;
						if (thinkingCloud4 == null || !thinkingCloud4.IsVisible || !UpdateThinkingPose(Environment.TickCount64) || _state != "think")
						{
							return 183;
						}
						_yarnFurniture = YarnFurnitureMode.Mouth;
						SetState("idle", Environment.TickCount64);
						PaintThinkingCloud();
						if (_thinkingToken != 0)
						{
							Window? thinkingCloud5 = _thinkingCloud;
							if (thinkingCloud5 != null && !thinkingCloud5.IsVisible && !UpdateThinkingPose(Environment.TickCount64) && TryShowStandingMouth() && YarnFlight.ShowMouthDuringCatch(1.875) && !YarnFlight.ShowMouthDuringCatch(1.8))
							{
								_yarnFurniture = YarnFurnitureMode.Legacy;
								PaintThinkingCloud();
								Window? thinkingCloud6 = _thinkingCloud;
								if (thinkingCloud6 == null || !thinkingCloud6.IsVisible || !UpdateThinkingPose(Environment.TickCount64))
								{
									return 188;
								}
								EndReplyThinking(num2);
								if (_thinkingToken != 0 || _thinkingCloud != null)
								{
									return 184;
								}
								StartPetPlay(Game.Ball);
								int num3 = BeginReplyThinking();
								if (num3 != 0)
								{
									Window? thinkingCloud7 = _thinkingCloud;
									if (thinkingCloud7 != null && !thinkingCloud7.IsVisible)
									{
										EndReplyThinking(num3);
										StopPetPlay(Environment.TickCount64);
										PaintThinkingCloud();
										if (_thinkingToken != 0 || _thinkingCloud != null || !(_state == "idle"))
										{
											return 186;
										}
										return 0;
									}
								}
								return 185;
							}
						}
						return 187;
					}
				}
				return 180;
			}
		}
		return 179;
	}

	private void EndReplyThinking(int token)
	{
		if (token != 0 && _pendingThoughts.FinishAndWasLast(token))
		{
			_thinkingToken = 0;
			_thinkingPose = -1;
			_thinkClock?.Stop();
			_thinkingCloud?.Close();
			if (_state == "think")
			{
				SetState("idle", Environment.TickCount64);
			}
		}
	}

	private bool UpdateThinkingPose(long now)
	{
		if (YarnOwnsPlayVisual || (YarnCarryMouth && TryShowStandingMouth()))
		{
			return false;
		}
		if (_thinkingToken != 0 && !(_state == "dizzy") && !_menu.IsOpen)
		{
			Window sizeDialog = _sizeDialog;
			if (sizeDialog == null || !sizeDialog.IsVisible)
			{
				if (_state != "think")
				{
					_state = "think";
					_gazeFrame = null;
					_thinkingPose = -1;
				}
				int num = ThinkingPlayback.Frame(now - _thinkingStarted);
				Frame? frame = SadThink(num);
				Frame frame2;
				if (!frame.HasValue)
				{
					Frame?[] thinkFrames = _thinkFrames;
					frame2 = ((thinkFrames != null) ? thinkFrames[num] : ((Frame?)null)) ?? _strips["idle"][0];
				}
				else
				{
					frame2 = frame.GetValueOrDefault();
				}
				Frame renderedFrame = frame2;
				if (_thinkingPose == num)
				{
					frame = _renderedFrame;
					if (frame.HasValue && frame.GetValueOrDefault().Bitmap == renderedFrame.Bitmap)
					{
						goto IL_0178;
					}
				}
				_thinkingPose = num;
				SetRenderedFrame(renderedFrame);
				goto IL_0178;
			}
		}
		return false;
		IL_0178:
		return true;
	}

	private void PaintThinkingCloud()
	{
		Window thinkingCloud = _thinkingCloud;
		if (thinkingCloud == null || _thinkingToken == 0)
		{
			return;
		}
		if (YarnOwnsPlayVisual)
		{
			if (thinkingCloud.IsVisible)
			{
				thinkingCloud.Hide();
			}
			return;
		}
		if (!thinkingCloud.IsVisible)
		{
			try
			{
				thinkingCloud.Show();
			}
			catch (InvalidOperationException)
			{
				return;
			}
		}
		long elapsed = Environment.TickCount64 - _thinkingStarted;
		for (int i = 0; i < 3; i++)
		{
			_thinkDots[i].Opacity = ThinkingPlayback.Dot(elapsed, i);
		}
		nint handle = new WindowInteropHelper(thinkingCloud).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect) || !TryGetThinkingAnchorRect(out var rectangle))
		{
			return;
		}
		WorkArea area = AreaFor(rectangle);
		int num = rect.Right - rect.Left;
		int num2 = rect.Bottom - rect.Top;
		int num3 = rectangle.Left + (int)((double)rectangle.Width * 0.52);
		int num4 = rectangle.Top - num2 + 19;
		Window bubble = _bubble;
		if (bubble != null && bubble.IsVisible)
		{
			(int, int)[] array = new(int, int)[3]
			{
				(rectangle.Right - 20, rectangle.Top - 28),
				(rectangle.Left - num + 23, rectangle.Top - 28),
				(num3, num4)
			};
			if (GetWindowRect(new WindowInteropHelper(_bubble).Handle, out var rect2))
			{
				int num5 = int.MaxValue;
				(int, int)[] array2 = array;
				for (int j = 0; j < array2.Length; j++)
				{
					(int, int) tuple = array2[j];
					(int, int) tuple2 = RoamGeometry.Clamp(area, tuple.Item1, tuple.Item2, num, num2);
					int num6 = Math.Max(0, Math.Min(tuple2.Item1 + num, rect2.Right) - Math.Max(tuple2.Item1, rect2.Left)) * Math.Max(0, Math.Min(tuple2.Item2 + num2, rect2.Bottom) - Math.Max(tuple2.Item2, rect2.Top)) * 4 + Math.Abs(tuple2.Item1 - tuple.Item1) + Math.Abs(tuple2.Item2 - tuple.Item2);
					if (num6 < num5)
					{
						num5 = num6;
						(num3, num4) = tuple2;
					}
					if (num6 == 0)
					{
						break;
					}
				}
			}
		}
		(int, int) tuple4 = RoamGeometry.Clamp(area, num3, num4, num, num2);
		if (tuple4.Item1 != _placedThoughtX || tuple4.Item2 != _placedThoughtY)
		{
			(_placedThoughtX, _placedThoughtY) = tuple4;
			SetWindowPos(handle, IntPtr.Zero, tuple4.Item1, tuple4.Item2, 0, 0, 21u);
		}
	}

	internal static int CheckThinkingArt()
	{
		Frame?[] array = ReadBodyStrip("Doulong-Think-Frames.png");
		HashSet<string> hashSet = new HashSet<string>();
		byte[] array2 = new byte[159744];
		Frame?[] array3 = array;
		int num = 0;
		while (num < array3.Length)
		{
			Frame? frame = array3[num];
			if (frame.HasValue)
			{
				Frame valueOrDefault = frame.GetValueOrDefault();
				if (valueOrDefault.AlphaBottom >= 197 && valueOrDefault.AlphaBottom <= 207 && valueOrDefault.Bitmap.IsFrozen)
				{
					valueOrDefault.Bitmap.CopyPixels(array2, 768, 0);
					hashSet.Add(Convert.ToHexString(SHA256.HashData(array2)));
					num++;
					continue;
				}
			}
			return 64;
		}
		if (hashSet.Count != 6)
		{
			return 65;
		}
		return 0;
	}

	private void RestylePetToolbar()
	{
		ResourceDictionary resourceDictionary = (ResourceDictionary)XamlReader.Parse("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">\n  <SolidColorBrush x:Key=\"ToolOutline\" Color=\"#9C77C4\"/>\n  <SolidColorBrush x:Key=\"ToolText\" Color=\"#4B2D6A\"/>\n  <ItemsPanelTemplate x:Key=\"ToolbarPanel\">\n    <StackPanel Orientation=\"Horizontal\" KeyboardNavigation.DirectionalNavigation=\"Cycle\"/>\n  </ItemsPanelTemplate>\n  <ControlTemplate x:Key=\"ToolbarShell\" TargetType=\"{x:Type ContextMenu}\">\n    <Border BorderBrush=\"{StaticResource ToolOutline}\" BorderThickness=\"1.5\" CornerRadius=\"26\" Padding=\"9,8\"\n            SnapsToDevicePixels=\"True\">\n      <Border.Background>\n        <LinearGradientBrush StartPoint=\"0,0\" EndPoint=\"1,.6\">\n          <GradientStop Color=\"#E4D3FF\" Offset=\"0\"/><GradientStop Color=\"#FFEAFA\" Offset=\".6\"/><GradientStop Color=\"#FFE3DF\" Offset=\"1\"/>\n        </LinearGradientBrush>\n      </Border.Background>\n      <StackPanel Orientation=\"Vertical\">\n        <StackPanel Orientation=\"Horizontal\">\n          <ContentPresenter Content=\"{TemplateBinding Tag}\" VerticalAlignment=\"Center\"/>\n          <ItemsPresenter VerticalAlignment=\"Center\" KeyboardNavigation.TabNavigation=\"Cycle\"/>\n        </StackPanel>\n        <ContentPresenter Content=\"{Binding RelativeSource={RelativeSource TemplatedParent}, Path=DataContext}\"\n            HorizontalAlignment=\"Center\" Margin=\"0,5,0,0\"/>\n      </StackPanel>\n    </Border>\n  </ControlTemplate>\n  <Style x:Key=\"ToolbarDivider\" TargetType=\"{x:Type Separator}\">\n    <Setter Property=\"Height\" Value=\"9\"/>\n    <Setter Property=\"Template\">\n      <Setter.Value><ControlTemplate TargetType=\"{x:Type Separator}\">\n        <Border Height=\"1\" Margin=\"7,0\" Background=\"#EAD9F4\" VerticalAlignment=\"Center\"/>\n      </ControlTemplate></Setter.Value>\n    </Setter>\n  </Style>\n  <Style x:Key=\"ToolbarEntry\" TargetType=\"{x:Type MenuItem}\">\n    <Setter Property=\"FontFamily\" Value=\"Microsoft YaHei UI, Segoe UI\"/>\n    <Setter Property=\"FontSize\" Value=\"13\"/>\n    <Setter Property=\"Foreground\" Value=\"{StaticResource ToolText}\"/>\n    <Setter Property=\"Padding\" Value=\"8,6,10,6\"/>\n    <Setter Property=\"MinHeight\" Value=\"32\"/>\n    <Setter Property=\"Margin\" Value=\"1,1\"/>\n    <Setter Property=\"Template\">\n      <Setter.Value>\n        <ControlTemplate TargetType=\"{x:Type MenuItem}\">\n          <Grid>\n            <Border x:Name=\"Hot\" CornerRadius=\"9\" Background=\"Transparent\" Padding=\"{TemplateBinding Padding}\">\n              <Grid>\n                <Grid.ColumnDefinitions><ColumnDefinition Width=\"20\"/><ColumnDefinition Width=\"*\"/><ColumnDefinition Width=\"12\"/></Grid.ColumnDefinitions>\n                <Border x:Name=\"Box\" Width=\"12\" Height=\"12\" Background=\"#F6EBFF\" BorderBrush=\"#B195CF\" BorderThickness=\"1\" CornerRadius=\"4\"\n                        HorizontalAlignment=\"Left\" VerticalAlignment=\"Center\" Visibility=\"Collapsed\"/>\n                <Path x:Name=\"Tick\" Data=\"M1,6 L4,9 L10,2\" Stroke=\"#6D4898\" StrokeThickness=\"1.65\" StrokeStartLineCap=\"Round\" StrokeEndLineCap=\"Round\"\n                      HorizontalAlignment=\"Left\" VerticalAlignment=\"Center\" Margin=\"0,0,1,1\" Visibility=\"Collapsed\"/>\n                <ContentPresenter Grid.Column=\"1\" ContentSource=\"Header\" RecognizesAccessKey=\"True\" VerticalAlignment=\"Center\"/>\n                <Path x:Name=\"Arrow\" Grid.Column=\"2\" Data=\"M1,1 L5,5 L1,9\" Stroke=\"#8F6BAE\" StrokeThickness=\"1.5\" HorizontalAlignment=\"Center\"\n                      VerticalAlignment=\"Center\" Visibility=\"Collapsed\"/>\n              </Grid>\n            </Border>\n            <Popup x:Name=\"PART_Popup\" IsOpen=\"{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}\" AllowsTransparency=\"True\"\n                   Placement=\"Right\" PlacementTarget=\"{Binding ElementName=Hot}\" HorizontalOffset=\"4\" Focusable=\"False\">\n              <Border Background=\"#FFF9FD\" BorderBrush=\"{StaticResource ToolOutline}\" BorderThickness=\"1.5\" CornerRadius=\"15\" Padding=\"5\">\n                <ItemsPresenter KeyboardNavigation.DirectionalNavigation=\"Cycle\"/>\n              </Border>\n            </Popup>\n          </Grid>\n          <ControlTemplate.Triggers>\n            <Trigger Property=\"IsHighlighted\" Value=\"True\"><Setter TargetName=\"Hot\" Property=\"Background\" Value=\"#F0E1FF\"/></Trigger>\n            <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"Hot\" Property=\"Background\" Value=\"#F0E1FF\"/></Trigger>\n            <Trigger Property=\"IsSubmenuOpen\" Value=\"True\"><Setter TargetName=\"Hot\" Property=\"Background\" Value=\"#F0E1FF\"/></Trigger>\n            <Trigger Property=\"IsCheckable\" Value=\"True\"><Setter TargetName=\"Box\" Property=\"Visibility\" Value=\"Visible\"/></Trigger>\n            <Trigger Property=\"IsChecked\" Value=\"True\"><Setter TargetName=\"Tick\" Property=\"Visibility\" Value=\"Visible\"/></Trigger>\n            <Trigger Property=\"HasItems\" Value=\"True\"><Setter TargetName=\"Arrow\" Property=\"Visibility\" Value=\"Visible\"/></Trigger>\n            <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter TargetName=\"Hot\" Property=\"Opacity\" Value=\".42\"/></Trigger>\n          </ControlTemplate.Triggers>\n        </ControlTemplate>\n      </Setter.Value>\n    </Setter>\n  </Style>\n  <Style x:Key=\"ToolbarChip\" TargetType=\"{x:Type MenuItem}\">\n    <Setter Property=\"Margin\" Value=\"3,0\"/>\n    <Setter Property=\"Padding\" Value=\"9,6,10,6\"/>\n    <Setter Property=\"MinHeight\" Value=\"37\"/>\n    <Setter Property=\"MinWidth\" Value=\"63\"/>\n    <Setter Property=\"Template\">\n      <Setter.Value>\n        <ControlTemplate TargetType=\"{x:Type MenuItem}\">\n          <Grid>\n            <Border CornerRadius=\"18\" Background=\"#B497CF\" Margin=\"0,3,0,0\"/>\n            <Grid x:Name=\"Cap\" Margin=\"0,0,0,3\">\n              <Border x:Name=\"Pill\" CornerRadius=\"18\" Background=\"{TemplateBinding Background}\" BorderBrush=\"#BFA1DC\" BorderThickness=\"1\"\n                      Padding=\"12,8,12,6\" MinHeight=\"39\" MinWidth=\"{TemplateBinding MinWidth}\">\n                <ContentPresenter ContentSource=\"Header\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" RecognizesAccessKey=\"True\"/>\n              </Border>\n              <Border IsHitTestVisible=\"False\" CornerRadius=\"16\" Margin=\"2\" BorderBrush=\"#CFFFFFFF\" BorderThickness=\"1\"/>\n              <Ellipse Width=\"9\" Height=\"4\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Margin=\"8,5,0,0\" Fill=\"White\" IsHitTestVisible=\"False\">\n                <Ellipse.RenderTransform><RotateTransform Angle=\"-20\" CenterX=\"4\" CenterY=\"2\"/></Ellipse.RenderTransform>\n              </Ellipse>\n              <Ellipse Width=\"3.5\" Height=\"3.5\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Margin=\"19,4,0,0\" Fill=\"White\" IsHitTestVisible=\"False\"/>\n            </Grid>\n            <Popup x:Name=\"PART_Popup\" IsOpen=\"{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}\" AllowsTransparency=\"True\"\n                   Placement=\"Top\" PlacementTarget=\"{Binding ElementName=Pill}\" VerticalOffset=\"-8\" Focusable=\"False\">\n              <Border Background=\"#FFF9FD\" BorderBrush=\"{StaticResource ToolOutline}\" BorderThickness=\"1.5\" CornerRadius=\"15\" Padding=\"5\" MinWidth=\"142\">\n                <ItemsPresenter KeyboardNavigation.DirectionalNavigation=\"Cycle\"/>\n              </Border>\n            </Popup>\n          </Grid>\n          <ControlTemplate.Triggers>\n            <Trigger Property=\"IsHighlighted\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#AC81CC\"/><Setter TargetName=\"Pill\" Property=\"Background\" Value=\"#EDDAFF\"/></Trigger>\n            <Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#AC81CC\"/></Trigger>\n            <Trigger Property=\"IsSubmenuOpen\" Value=\"True\"><Setter TargetName=\"Cap\" Property=\"Margin\" Value=\"0,2,0,1\"/><Setter TargetName=\"Pill\" Property=\"BorderBrush\" Value=\"#9666BD\"/><Setter TargetName=\"Pill\" Property=\"Background\" Value=\"#EDDAFF\"/></Trigger>\n            <Trigger Property=\"IsEnabled\" Value=\"False\"><Setter TargetName=\"Pill\" Property=\"Opacity\" Value=\".42\"/></Trigger>\n          </ControlTemplate.Triggers>\n        </ControlTemplate>\n      </Setter.Value>\n    </Setter>\n  </Style>\n</ResourceDictionary>");
		ControlTemplate template = (ControlTemplate)resourceDictionary["ToolbarShell"];
		ItemsPanelTemplate itemsPanel = (ItemsPanelTemplate)resourceDictionary["ToolbarPanel"];
		Style chipStyle = (Style)resourceDictionary["ToolbarChip"];
		Style entryStyle = (Style)resourceDictionary["ToolbarEntry"];
		Style dividerStyle = (Style)resourceDictionary["ToolbarDivider"];
		_menu.Resources.MergedDictionaries.Add(resourceDictionary);
		_menu.Template = template;
		_menu.ItemsPanel = itemsPanel;
		_menu.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI");
		_menu.FontSize = 13.0;
		_menu.UseLayoutRounding = true;
		_menu.SnapsToDevicePixels = true;
		AutomationProperties.SetName(_menu, "豆龙工具条");
		List<System.Windows.Controls.MenuItem> originals = _menu.Items.OfType<System.Windows.Controls.MenuItem>().ToList();
		Dictionary<string, System.Windows.Controls.MenuItem> byName = originals.ToDictionary<System.Windows.Controls.MenuItem, string>((System.Windows.Controls.MenuItem i) => (i.Header as string) ?? "", StringComparer.Ordinal);
		_menu.Items.Clear();
		System.Windows.Controls.Image image = new System.Windows.Controls.Image();
		Doulong03.Visual.MenuPortrait(image, _strips["idle"][0].Bitmap, this);
		image.Width = 31.0;
		image.Height = 31.0;
		image.Stretch = Stretch.Uniform;
		image.Opacity = 0.98;
		System.Windows.Controls.Image child = image;
		_menu.Tag = new Border
		{
			Background = Tone(235, 218, 253),
			BorderThickness = new Thickness(1.0),
			BorderBrush = Tone(220, 198, 242),
			CornerRadius = new CornerRadius(13.0),
			Width = 39.0,
			Height = 39.0,
			Child = child,
			Margin = new Thickness(0.0, 0.0, 4.0, 0.0)
		};
		if (_menu.Tag is Border grip)
		{
			EnableToolbarDrag(grip);
		}
		_menu.DataContext = BuildToolbarCareStrip();
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
		Add(menuItem, Take("和豆龙聊天…"));
		AddReplyInboxMenu(menuItem);
		Add(menuItem, Take("豆龙手帐"));
		Root(menuItem, "聊天", Tone(240, 223, byte.MaxValue), "M3,4 H18 Q20,4 20,6 V14 Q20,16 18,16 H10 L5,20 V16 H3 Q1,16 1,14 V6 Q1,4 3,4 M6,10 H6.1 M10.5,10 H10.6 M15,10 H15.1");
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem();
		AddDesktopToysMenu(menuItem2);
		Root(menuItem2, "互动", Tone(byte.MaxValue, 221, 237), "M16,15 C22,15 21,20 18,20 H13 M15,4 C18,6 18,12 14,16 C10,20 4,18 2,14 C0,10 3,4 8,3 C11,2 13,3 15,4 M5,4 C6,8 10,12 15,15 M3,6 C4,11 8,15 11,17 M10,3 C10,6 14,9 17,10");
		System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem();
		System.Windows.Controls.MenuItem menuItem4 = new System.Windows.Controls.MenuItem
		{
			Header = "休息"
		};
		ConfigureNest(menuItem4);
		System.Windows.Controls.MenuItem restStatus = new System.Windows.Controls.MenuItem
		{
			IsEnabled = false
		};
		menuItem4.Items.Insert(0, restStatus);
		_menu.Opened += delegate
		{
			DoulongCareSave state = CareClock.State;
			restStatus.Header = $"精力 {state.Energy}/100";
		};
		System.Windows.Controls.MenuItem menuItem5 = new System.Windows.Controls.MenuItem
		{
			Header = "打开小厨房"
		};
		menuItem5.Click += delegate
		{
			OpenDoulongKitchen();
		};
		Add(menuItem3, menuItem5);
		Add(menuItem3, menuItem4);
		Root(menuItem3, "生活", Tone(byte.MaxValue, 234, 209), "M5,2 H18 V20 H4 Q2,20 2,18 V4 Q2,2 5,2 M5,2 V17 M5,17 H18 M9,7 H15 M9,11 H13 M14,2 V7 L15.5,6 L17,7 V2");
		System.Windows.Controls.MenuItem menuItem6 = new System.Windows.Controls.MenuItem();
		AddFarmChips(menuItem6);
		ConfigurePondMenu(menuItem6);
		ConfigureTravelMenu(menuItem6);
		System.Windows.Controls.MenuItem[] array = menuItem6.Items.OfType<System.Windows.Controls.MenuItem>().Where(delegate(System.Windows.Controls.MenuItem m)
		{
			string text = m.Header as string;
			bool flag = text != null;
			if (flag)
			{
				bool flag2;
				switch (text)
				{
				case "农场…":
				case "鱼塘…":
				case "旅行手帐…":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			return flag;
		}).ToArray();
		foreach (System.Windows.Controls.MenuItem removeItem in array)
		{
			menuItem6.Items.Remove(removeItem);
		}
		System.Windows.Controls.MenuItem farmComeBack = _farmComeBack;
		if (farmComeBack != null && menuItem6.Items.Contains(farmComeBack))
		{
			menuItem6.Items.Remove(farmComeBack);
			Add(menuItem2, farmComeBack);
			Decorate(farmComeBack);
		}
		System.Windows.Controls.MenuItem menuItem7 = new System.Windows.Controls.MenuItem
		{
			Header = "打开游戏地图…"
		};
		menuItem7.Click += delegate
		{
			OpenDoulongGameMap();
		};
		base.ContentRendered += delegate
		{
			QueueGameMapWarmup();
		};
		base.Closed += delegate
		{
			_gameMap?.Close();
		};
		menuItem6.Items.Insert(0, menuItem7);
		menuItem6.Items.Insert(1, BuildFriendVisitMenu());
		base.Closed += (_,_) => _friendVisitPanel?.Dispose();
		Root(menuItem6, "游戏", Tone(248, 236, 197), "M7,5 H15 C17.6,5 19.5,7 20,9.3 L21,15.4 C21.45,18.35 18.6,19.4 16.7,17.5 L14.5,15.1 H7.5 L5.3,17.5 C3.4,19.4 .55,18.35 1,15.4 L2,9.3 C2.5,7 4.4,5 7,5 Z M7,8.7 V12.9 M4.9,10.8 H9.1 M14.4,10.8 H14.5 M17.2,8.9 H17.3");
		System.Windows.Controls.MenuItem menuItem8 = new System.Windows.Controls.MenuItem();
		Add(menuItem8, Take("大小…"));
		Add(menuItem8, Take("跟随鼠标视线"));
		Add(menuItem8, Take("自动巡游"));
		menuItem8.Header = "外观";
		System.Windows.Controls.MenuItem menuItem9 = new System.Windows.Controls.MenuItem();
		System.Windows.Controls.MenuItem menuItem10 = originals.FirstOrDefault((System.Windows.Controls.MenuItem x) => x == _chatterToggle);
		if (menuItem10 != null)
		{
			originals.Remove(menuItem10);
			Add(menuItem9, menuItem10);
		}
		System.Windows.Controls.MenuItem menuItem11 = originals.FirstOrDefault((System.Windows.Controls.MenuItem i) => i.Header is string text && text.StartsWith("主动搭话概率", StringComparison.Ordinal));
		if (menuItem11 != null)
		{
			originals.Remove(menuItem11);
			Add(menuItem9, menuItem11);
		}
		string[] array2 = new string[4] { "允许偶尔看一眼前台窗口", "截图范围：不限创作软件", "测试主动搭话（前台窗口截图）", "测试文字搭话（不截图）" };
		foreach (string key in array2)
		{
			Take(key);
		}
		menuItem9.Header = "主动搭话";
		System.Windows.Controls.MenuItem menuItem12 = new System.Windows.Controls.MenuItem();
		Add(menuItem12, Take("主动事件"));
		System.Windows.Controls.MenuItem menuItem13 = originals.FirstOrDefault((System.Windows.Controls.MenuItem i) => i.Header is string text && text.StartsWith("主动事件概率", StringComparison.Ordinal));
		if (menuItem13 != null)
		{
			originals.Remove(menuItem13);
			Add(menuItem12, menuItem13);
		}
		menuItem12.Header = "主动事件";
		System.Windows.Controls.MenuItem menuItem14 = new System.Windows.Controls.MenuItem();
		Add(menuItem14, menuItem8);
		Add(menuItem14, menuItem9);
		Add(menuItem14, menuItem12);
		ConfigureGameFocus(menuItem14);
		OnGameFocusTransition = ApplyGameQuiet;
		Add(menuItem14, Take("同步对话到气泡"));
		Add(menuItem14, Take(ChatGptBanners.MenuTitle));
		System.Windows.Controls.MenuItem menuItem15 = Take("退出豆龙");
		array = originals.ToArray();
		foreach (System.Windows.Controls.MenuItem newItem in array)
		{
			menuItem14.Items.Add(newItem);
		}
		if (menuItem15 != null)
		{
			menuItem14.Items.Add(new Separator());
			menuItem14.Items.Add(menuItem15);
		}
		foreach (var entry in DotSubscriptionSetup.SettingsEntries(OpenDotIntegrationHelp, OpenDotSubscriptionGuide))
			Add(menuItem14, entry);
		Root(menuItem14, "设置", Tone(236, 226, 248), "M9,2 H13 L14,5 L17,4 L19,7 L17,10 V12 L19,15 L17,18 L14,17 L13,20 H9 L8,17 L5,18 L3,15 L5,12 V10 L3,7 L5,4 L8,5 Z M14,11 A3,3 0 1 1 8,11 A3,3 0 0 1 14,11");
		static void Add(System.Windows.Controls.MenuItem parent, System.Windows.Controls.MenuItem? item)
		{
			if (item != null)
			{
				parent.Items.Add(item);
			}
		}
		void Decorate(System.Windows.Controls.MenuItem entry)
		{
			entry.Style = entryStyle;
			entry.ToolTip = null;
			foreach (System.Windows.Controls.MenuItem item in entry.Items.OfType<System.Windows.Controls.MenuItem>())
			{
				Decorate(item);
			}
			foreach (Separator item2 in entry.Items.OfType<Separator>())
			{
				item2.Style = dividerStyle;
			}
		}
		void Root(System.Windows.Controls.MenuItem item, string label, System.Windows.Media.Brush pastel, string path)
		{
			foreach (System.Windows.Controls.MenuItem item3 in item.Items.OfType<System.Windows.Controls.MenuItem>())
			{
				Decorate(item3);
			}
			foreach (Separator item4 in item.Items.OfType<Separator>())
			{
				item4.Style = dividerStyle;
			}
			item.Style = chipStyle;
			item.ToolTip = null;
			item.Background = new System.Windows.Media.LinearGradientBrush(((SolidColorBrush)pastel).Color, Colors.White, 90.0);
			AutomationProperties.SetName(item, label);
			StackPanel stackPanel = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				IsHitTestVisible = false
			};
			BitmapSource bitmapSource;
			int index;
			switch (label)
			{
			case "游戏":
				bitmapSource = null;
				break;
			case "休息":
				bitmapSource = ReadKitchenIcons()[3];
				break;
			case "厨房":
				bitmapSource = ReadKitchenIcons()[5];
				break;
			case "聊天":
				index = 0;
				goto IL_02f2;
			case "生活":
			case "手帐":
				index = 1;
				goto IL_02f2;
			case "玩耍":
			case "互动":
				index = 2;
				goto IL_02f2;
			case "农场":
				index = 1;
				goto IL_02f2;
			case "外观":
				index = 3;
				goto IL_02f2;
			case "搭话":
				index = 4;
				goto IL_02f2;
			default:
				{
					index = 5;
					goto IL_02f2;
				}
				IL_02f2:
				bitmapSource = DoulongUiArt.Icon(index);
				break;
			}
			BitmapSource bitmapSource2 = bitmapSource;
			System.Windows.Shapes.Path path2 = new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse(path),
				Width = 19.0,
				Height = 19.0,
				Stretch = Stretch.Uniform,
				Stroke = Tone(98, 62, 136),
				StrokeThickness = 1.65,
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round,
				StrokeLineJoin = PenLineJoin.Round
			};
			FrameworkElement frameworkElement = ((bitmapSource2 == null) ? ((FrameworkElement)path2) : ((FrameworkElement)new System.Windows.Controls.Image
			{
				Source = bitmapSource2,
				Width = 21.0,
				Height = 21.0,
				Stretch = Stretch.Uniform
			}));
			if (label == "游戏")
			{
				AutomationProperties.SetName(frameworkElement, "游戏手柄图标");
			}
			RenderOptions.SetBitmapScalingMode(frameworkElement, BitmapScalingMode.HighQuality);
			stackPanel.Children.Add(frameworkElement);
			stackPanel.Children.Add(new TextBlock
			{
				Text = label,
				FontSize = 13.0,
				FontWeight = FontWeights.SemiBold,
				Foreground = Tone(67, 39, 95),
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(5.0, 0.0, 0.0, 1.0)
			});
			item.Header = stackPanel;
			_menu.Items.Add(item);
		}
		System.Windows.Controls.MenuItem? Take(string key2)
		{
			if (!byName.TryGetValue(key2, out System.Windows.Controls.MenuItem value))
			{
				return null;
			}
			originals.Remove(value);
			return value;
		}
	}

	private void EnableToolbarDrag(Border grip)
	{
		grip.Cursor = System.Windows.Input.Cursors.SizeAll;
		DispatcherTimer pulse = new DispatcherTimer(DispatcherPriority.Input)
		{
			Interval = TimeSpan.FromMilliseconds(20L)
		};
		grip.PreviewMouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			nint num = MenuHandle();
			if (num != IntPtr.Zero && GetWindowRect(num, out var rect))
			{
				System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
				_toolbarDragPointer = position;
				_toolbarDragOffset = new System.Drawing.Point(position.X - rect.Left, position.Y - rect.Top);
				_toolbarPress = true;
				_toolbarMoving = false;
				e.Handled = true;
				pulse.Start();
			}
		};
		_menu.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, (MouseButtonEventHandler)delegate(object _, MouseButtonEventArgs e)
		{
			if (_toolbarPress)
			{
				e.Handled = true;
				End();
			}
		}, handledEventsToo: true);
		pulse.Tick += delegate
		{
			Move();
		};
		_menu.Closed += delegate
		{
			End();
		};
		_menu.Opened += delegate
		{
			base.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
			{
				if (_menu.IsOpen && !_toolbarMoving)
				{
					System.Drawing.Point? toolbarPinned = _toolbarPinned;
					if (toolbarPinned.HasValue)
					{
						System.Drawing.Point valueOrDefault = toolbarPinned.GetValueOrDefault();
						nint num = MenuHandle();
						if (num != IntPtr.Zero && GetWindowRect(num, out var rect))
						{
							System.Drawing.Point value = ClampToolbarPoint(valueOrDefault, Screen.FromPoint(valueOrDefault).WorkingArea, rect.Right - rect.Left, rect.Bottom - rect.Top);
							SetWindowPos(num, IntPtr.Zero, value.X, value.Y, 0, 0, 21u);
							_toolbarPinned = value;
						}
					}
				}
			});
		};
		base.Closed += delegate
		{
			End();
		};
		void End()
		{
			_toolbarPress = false;
			_toolbarMoving = false;
			pulse.Stop();
		}
		nint MenuHandle()
		{
			if (!(PresentationSource.FromVisual(_menu) is HwndSource hwndSource))
			{
				return IntPtr.Zero;
			}
			return hwndSource.Handle;
		}
		void Move()
		{
			if (!_toolbarPress || !_menu.IsOpen || !System.Windows.Forms.Control.MouseButtons.HasFlag(MouseButtons.Left))
			{
				End();
			}
			else
			{
				System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
				if (!_toolbarMoving)
				{
					System.Drawing.Size dragSize = SystemInformation.DragSize;
					if (Math.Abs(position.X - _toolbarDragPointer.X) < Math.Max(2, dragSize.Width / 2) && Math.Abs(position.Y - _toolbarDragPointer.Y) < Math.Max(2, dragSize.Height / 2))
					{
						return;
					}
					_toolbarMoving = true;
					foreach (System.Windows.Controls.MenuItem item in _menu.Items.OfType<System.Windows.Controls.MenuItem>())
					{
						item.IsSubmenuOpen = false;
					}
				}
				nint num = MenuHandle();
				if (num != IntPtr.Zero && GetWindowRect(num, out var rect))
				{
					System.Drawing.Point point = ClampToolbarPoint(new System.Drawing.Point(position.X - _toolbarDragOffset.X, position.Y - _toolbarDragOffset.Y), Screen.FromPoint(position).WorkingArea, rect.Right - rect.Left, rect.Bottom - rect.Top);
					System.Drawing.Point point2 = point;
					System.Drawing.Point? toolbarPinned = _toolbarPinned;
					if (!toolbarPinned.HasValue || !(point2 == toolbarPinned.GetValueOrDefault()) || rect.Left != point.X || rect.Top != point.Y)
					{
						SetWindowPos(num, IntPtr.Zero, point.X, point.Y, 0, 0, 21u);
						_toolbarPinned = point;
					}
				}
			}
		}
	}

	private static System.Drawing.Point ClampToolbarPoint(System.Drawing.Point point, System.Drawing.Rectangle work, int width, int height)
	{
		return new System.Drawing.Point(Math.Clamp(point.X, work.Left, Math.Max(work.Left, work.Right - Math.Max(0, width))), Math.Clamp(point.Y, work.Top, Math.Max(work.Top, work.Bottom - Math.Max(0, height))));
	}

	private void UseDragHeader(Window window, FrameworkElement header, string key, Func<bool>? blocked = null)
	{
		header.Cursor = System.Windows.Input.Cursors.SizeAll;
		header.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (!e.Handled && e.LeftButton == MouseButtonState.Pressed)
			{
				Func<bool> func = blocked;
				if (func == null || !func())
				{
					nint handle = new WindowInteropHelper(window).Handle;
					if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect))
					{
						e.Handled = true;
						try
						{
							window.DragMove();
						}
						catch (InvalidOperationException)
						{
							return;
						}
						if (GetWindowRect(handle, out var rect2) && (rect2.Left != rect.Left || rect2.Top != rect.Top))
						{
							_uiWindowPositions[key] = new System.Drawing.Point(rect2.Left, rect2.Top);
							RestoreUiWindowPosition(window, key);
						}
					}
				}
			}
		};
		window.ContentRendered += delegate
		{
			RestoreUiWindowPosition(window, key);
		};
	}

	private bool RestoreUiWindowPosition(Window window, string key)
	{
		if (!_uiWindowPositions.TryGetValue(key, out var value))
		{
			return false;
		}
		nint handle = new WindowInteropHelper(window).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
		{
			return false;
		}
		int num = rect.Right - rect.Left;
		int height = rect.Bottom - rect.Top;
		System.Drawing.Point point = ClampDraggedPanel(Screen.FromPoint(new System.Drawing.Point(value.X + Math.Max(0, num / 2), value.Y + 18)).WorkingArea, value, num, height);
		SetWindowPos(handle, IntPtr.Zero, point.X, point.Y, 0, 0, 21u);
		return true;
	}

	private static System.Drawing.Point ClampDraggedPanel(System.Drawing.Rectangle work, System.Drawing.Point requested, int width, int height)
	{
		return new System.Drawing.Point(Math.Clamp(requested.X, work.Left, Math.Max(work.Left, work.Right - width)), Math.Clamp(requested.Y, work.Top, Math.Max(work.Top, work.Bottom - height)));
	}

	private static void DrawWorriedPounceMouth(DrawingContext dc, BitmapSource crop, int cellLeft, int cellTop, int slot, double left, double top, double scale, string atlas)
	{
		(int, int) tuple = Doulong03.Visual.SelectMouths(PounceMouths, atlas)[slot];
		double num = tuple.Item1 - cellLeft;
		double num2 = tuple.Item2 - cellTop;
		if (num < 32.0 || num2 < 16.0 || num + 32.0 >= (double)crop.PixelWidth || num2 + 17.0 >= (double)crop.PixelHeight)
		{
			return;
		}
		byte[] array = new byte[4];
		crop.CopyPixels(new Int32Rect((int)num, (int)num2 + 15, 1, 1), array, 4, 0);
		if (array[3] < 245 || array[2] < 220)
		{
			return;
		}
		System.Windows.Media.Color color = System.Windows.Media.Color.FromRgb(array[2], array[1], array[0]);
		RadialGradientBrush brush = new RadialGradientBrush
		{
			MappingMode = BrushMappingMode.RelativeToBoundingBox,
			Center = new System.Windows.Point(0.5, 0.5),
			GradientOrigin = new System.Windows.Point(0.5, 0.5),
			RadiusX = 0.5,
			RadiusY = 0.5,
			GradientStops = new GradientStopCollection
			{
				new GradientStop(color, 0.0),
				new GradientStop(color, 0.8),
				new GradientStop(System.Windows.Media.Color.FromArgb(0, color.R, color.G, color.B), 1.0)
			}
		};
		System.Windows.Media.Pen pen = new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromRgb(62, 47, 59)), 3.0)
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round,
			LineJoin = PenLineJoin.Round
		};
		dc.PushTransform(new MatrixTransform(scale, 0.0, 0.0, scale, left + num * scale, top + num2 * scale));
		dc.DrawEllipse(brush, null, new System.Windows.Point(0.0, 0.0), 33.0, 12.8);
		if ((uint)(slot - 2) <= 2u)
		{
			double num3 = ((slot == 3) ? 9.0 : 7.3);
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new System.Windows.Point(0.0 - num3, 3.0), isFilled: true, isClosed: true);
				streamGeometryContext.BezierTo(new System.Windows.Point((0.0 - num3) * 0.58, -5.5), new System.Windows.Point(num3 * 0.54, -6.8), new System.Windows.Point(num3, 2.0), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.QuadraticBezierTo(new System.Windows.Point(num3 * 0.14, 8.0), new System.Windows.Point(0.0 - num3, 3.0), isStroked: true, isSmoothJoin: false);
			}
			dc.DrawGeometry(new SolidColorBrush(System.Windows.Media.Color.FromRgb(112, 72, 91)), pen, streamGeometry);
		}
		else
		{
			StreamGeometry streamGeometry2 = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
			{
				streamGeometryContext2.BeginFigure(new System.Windows.Point(-12.0, 3.1), isFilled: false, isClosed: false);
				streamGeometryContext2.BezierTo(new System.Windows.Point(-8.0, -1.4), new System.Windows.Point(-3.0, -1.6), new System.Windows.Point(0.0, -0.5), isStroked: true, isSmoothJoin: false);
				streamGeometryContext2.BezierTo(new System.Windows.Point(4.0, -1.8), new System.Windows.Point(8.0, -0.9), new System.Windows.Point(12.0, 3.1), isStroked: true, isSmoothJoin: false);
			}
			dc.DrawGeometry(null, pen, streamGeometry2);
		}
		dc.Pop();
	}

	private static Frame?[] ReadPounceStrip(bool worried)
	{
		return ReadBodyStrip("Doulong-Up-Jump-Frames.png", faceRight: false, UpPounceRegistration, 192, worried);
	}

	private Frame PouncePose(int frame, bool worried)
	{
		Frame?[] array = (worried ? (_sadPounceFrames ?? (_sadPounceFrames = ReadPounceStrip(worried: true))) : _jumpFrames);
		return ((frame >= 0 && frame < array.Length) ? array[frame] : ((Frame?)null)) ?? _strips["look"][0];
	}

	internal static int CheckWorriedPounceArt()
	{
		Frame?[] array = ReadPounceStrip(worried: false);
		Frame?[] array2 = ReadPounceStrip(worried: true);
		byte[] array3 = new byte[159744];
		byte[] array4 = new byte[array3.Length];
		int num = 0;
		while (num < 6)
		{
			Frame? frame = array[num];
			if (frame.HasValue)
			{
				Frame valueOrDefault = frame.GetValueOrDefault();
				frame = array2[num];
				if (frame.HasValue)
				{
					Frame valueOrDefault2 = frame.GetValueOrDefault();
					if (valueOrDefault.AlphaBottom == valueOrDefault2.AlphaBottom)
					{
						valueOrDefault.Bitmap.CopyPixels(array3, 768, 0);
						valueOrDefault2.Bitmap.CopyPixels(array4, 768, 0);
						int num2 = 0;
						int num3 = 192;
						int num4 = 208;
						int num5 = -1;
						int num6 = -1;
						for (int i = 0; i < array3.Length; i += 4)
						{
							if (Math.Abs(array3[i + 3] - array4[i + 3]) > 18)
							{
								return 233;
							}
							if (array3[i] != array4[i] || array3[i + 1] != array4[i + 1] || array3[i + 2] != array4[i + 2])
							{
								int val = i / 4 % 192;
								int val2 = i / 4 / 192;
								num2++;
								num3 = Math.Min(num3, val);
								num4 = Math.Min(num4, val2);
								num5 = Math.Max(num5, val);
								num6 = Math.Max(num6, val2);
							}
						}
						if (num2 < 35 || num2 > 550 || false || num5 - num3 > 42 || num6 - num4 > 20)
						{
							return 234 + num;
						}
						num++;
						continue;
					}
				}
			}
			return 232;
		}
		return 0;
	}

	private void ConfigureYarnInvitation(Grid host)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 236, 172));
		solidColorBrush.Freeze();
		_inviteRing.Stroke = solidColorBrush;
		_inviteRing.StrokeThickness = 1.2;
		_inviteRing.StrokeDashArray = new DoubleCollection { 2.0, 2.5 };
		_inviteLayer.Children.Add(_inviteRing);
		host.Children.Add(_inviteLayer);
	}

	private bool YarnInviteBlocked(bool continuing = false)
	{
		if (base.IsVisible && !ActivityAway && !_farmVisitPending && !_pondVisitPending && !NestActive && !_dragging && _carryPose < 0 && _play == Game.None && !_playingBody && !(_state != "idle"))
		{
			int? goalX = _goalX;
			if (!goalX.HasValue && !_menu.IsOpen && _sizeDialog == null)
			{
				Window chatPanel = _chatPanel;
				if ((chatPanel == null || !chatPanel.IsVisible) && (continuing || !_submitGate.IsBusy))
				{
					Window bubble = _bubble;
					if (continuing || ((bubble == null || !bubble.IsVisible) && _thinkingToken == 0 && _chatterRun == null))
					{
						return BowlEatingActive;
					}
				}
			}
		}
		return true;
	}

	private void UpdateYarnInvitationPreflight(long now)
	{
		if (!_yarnInvite.Active)
		{
			return;
		}
		bool num;
		if (!YarnCarryMouth)
		{
			if (YarnInviteBlocked(continuing: true))
			{
				goto IL_0054;
			}
			num = CareClock.State.Mood >= 30;
		}
		else
		{
			num = YarnMouthBlocked();
		}
		if (!num)
		{
			return;
		}
		goto IL_0054;
		IL_0054:
		FinishYarnInvite(now, 30000);
	}

	private bool UpdateYarnInvitation(long now)
	{
		if (YarnFurnitureStored)
		{
			return false;
		}
		bool flag = CareClock.State.Mood < 30;
		if (!_yarnInvite.Active)
		{
			bool flag2 = now < _inviteBootDelay || _petClicks.IsPressed || System.Windows.Forms.Control.MouseButtons != MouseButtons.None || (YarnCarryMouth ? YarnMouthBlocked() : YarnInviteBlocked());
			if (YarnCarryMouth ? flag2 : (!_yarnInvite.CanStart(now, CareClock.State.Mood, flag2)))
			{
				return false;
			}
			if (Array.Exists(YarnInviteFrames(flag), (Frame? f) => !f.HasValue))
			{
				_yarnInvite.Finish(now, 75000);
				return false;
			}
			EndRoam(now);
			_mouseShake.Clear();
			_careDraw = -1;
			System.Windows.Controls.Image careIcon = _careIcon;
			Visibility visibility = (_careRef.Visibility = Visibility.Collapsed);
			Visibility visibility3 = visibility;
			careIcon.Visibility = visibility3;
			_yarnInvite.Start(YarnCarryMouth ? YarnFurnitureLifecycle.MouthRevealStart(now) : now);
			_inviteTick = now;
			_inviteMoving = false;
			_inviteFacingRight = YarnCarryMouth && _yarnMouthDirection > 0;
			_inviteFrame = -1;
		}
		if (YarnCarryMouth ? YarnMouthBlocked() : YarnInviteBlocked(continuing: true))
		{
			FinishYarnInvite(now, 30000);
			return false;
		}
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		bool flag3 = FollowInvitationCursor(now, position);
		long age = _yarnInvite.Age(now);
		int num = Array.FindIndex(InvitePoseAt, (int t) => age < t);
		if (num < 0)
		{
			num = 5;
		}
		Frame?[] array = YarnInviteFrames(flag, _inviteFacingRight);
		bool flag4 = false;
		if (_yarnInvite.TargetReady(now))
		{
			Frame?[] array2 = YarnInviteFrames(flag, _inviteFacingRight, walking: true);
			if (Array.TrueForAll(array2, (Frame? f) => f.HasValue))
			{
				array = array2;
				flag4 = true;
				num = (int)(flag3 ? ((now - _inviteMoveAt) / 100 % 6) : 0);
			}
		}
		int num2 = num + (_inviteFacingRight ? 6 : 0) + (flag4 ? 12 : 0) + (flag ? 24 : 0);
		if (_inviteFrame != num2 && !_yarnInvite.Pressed)
		{
			_inviteFrame = num2;
			SetRenderedFrame(array[num].Value);
		}
		bool flag5 = PointerOnInvitationYarn(position);
		bool mouseDown = System.Windows.Forms.Control.MouseButtons.HasFlag(MouseButtons.Left) && _pet.IsMouseCaptured;
		if (_yarnInvite.Poll(now, flag5, mouseDown))
		{
			ClearYarnInviteArt();
			_petClicks.Clear();
			if (_pet.IsMouseCaptured)
			{
				_pet.ReleaseMouseCapture();
			}
			BeginMouthYarnDrag(now);
			return true;
		}
		DrawYarnInviteTarget(now, flag5);
		return true;
	}

	private bool FollowInvitationCursor(long now, System.Drawing.Point p)
	{
		double num = (double)Math.Clamp(now - _inviteTick, 0L, 65L) / 1000.0;
		_inviteTick = now;
		bool flag = false;
		if (_yarnInvite.TargetReady(now) && !_yarnInvite.Pressed && !_petClicks.IsPressed && System.Windows.Forms.Control.MouseButtons == MouseButtons.None && !PointerOnInvitationYarn(p) && TryGetPetRect(out var rect))
		{
			Screen screen = Screen.FromRectangle(rect);
			Screen screen2 = Screen.AllScreens.FirstOrDefault((Screen s) => s.Bounds.Contains(p));
			if (_invitePointerScreen != screen2?.DeviceName)
			{
				_invitePointerScreen = screen2?.DeviceName;
				_invitePointerSince = now;
			}
			YarnLaneCrossing? inviteCrossing = _inviteCrossing;
			if (inviteCrossing.HasValue)
			{
				YarnLaneCrossing valueOrDefault = inviteCrossing.GetValueOrDefault();
				if (num > 0.0)
				{
					(double, int, bool) tuple = valueOrDefault.Advance(rect.X, num, rect.Width);
					int num2 = (int)Math.Round(tuple.Item1);
					if (num2 == rect.X && !tuple.Item3)
					{
						num2 += valueOrDefault.Direction;
					}
					flag = MoveInviting(rect.X, num2, tuple.Item2, now);
					if (tuple.Item3 || (double)num2 == valueOrDefault.ToX)
					{
						_inviteCrossing = null;
					}
					goto IL_02ee;
				}
			}
			if (screen2 != null)
			{
				int? lane = GetLane(screen, rect.Width, rect.Height);
				if (lane.HasValue)
				{
					int valueOrDefault2 = lane.GetValueOrDefault();
					System.Drawing.Rectangle workingArea = screen.WorkingArea;
					if (screen2.DeviceName == screen.DeviceName)
					{
						int after = YarnInvitationGate.FollowX(rect.X, rect.Width, p.X, workingArea.Left, workingArea.Right, num, _inviteMoving);
						flag = MoveInviting(rect.X, after, valueOrDefault2, now);
					}
					else if (now - _invitePointerSince >= 190 && num > 0.0)
					{
						inviteCrossing = NextInviteCrossing(screen, screen2, rect.Width, rect.Height);
						if (inviteCrossing.HasValue)
						{
							YarnLaneCrossing valueOrDefault3 = inviteCrossing.GetValueOrDefault();
							int num3 = YarnInvitationGate.StepToward(rect.X, (int)valueOrDefault3.FromX, rect.Width, num);
							flag = MoveInviting(rect.X, num3, valueOrDefault2, now);
							if ((double)num3 == valueOrDefault3.FromX)
							{
								_inviteCrossing = valueOrDefault3;
							}
						}
					}
				}
			}
		}
		goto IL_02ee;
		IL_02ee:
		_inviteMoving = flag;
		return flag;
	}

	private bool MoveInviting(int before, int after, int lane, long now)
	{
		if (before == after)
		{
			return false;
		}
		_inviteFacingRight = after > before;
		if (!_inviteMoving)
		{
			_inviteMoveAt = now;
		}
		MoveNative(after, lane);
		return true;
	}

	private static YarnLaneCrossing? NextInviteCrossing(Screen source, Screen target, int width, int height)
	{
		Queue<(Screen, YarnLaneCrossing?)> queue = new Queue<(Screen, YarnLaneCrossing?)>();
		HashSet<string> hashSet = new HashSet<string> { source.DeviceName };
		Screen[] allScreens = Screen.AllScreens;
		queue.Enqueue((source, null));
		(Screen, YarnLaneCrossing?) result;
		while (queue.TryDequeue(out result))
		{
			if (result.Item1.DeviceName == target.DeviceName)
			{
				return result.Item2;
			}
			int? lane = GetLane(result.Item1, width, height);
			if (!lane.HasValue)
			{
				continue;
			}
			int valueOrDefault = lane.GetValueOrDefault();
			Screen[] array = allScreens;
			foreach (Screen screen in array)
			{
				if (hashSet.Contains(screen.DeviceName))
				{
					continue;
				}
				lane = GetLane(screen, width, height);
				if (lane.HasValue)
				{
					int valueOrDefault2 = lane.GetValueOrDefault();
					YarnLaneCrossing? yarnLaneCrossing = YarnLaneCrossing.Between(AsWorkArea(result.Item1.Bounds), AsWorkArea(screen.Bounds), AsWorkArea(result.Item1.WorkingArea), AsWorkArea(screen.WorkingArea), valueOrDefault, valueOrDefault2, width, height);
					if (yarnLaneCrossing.HasValue)
					{
						hashSet.Add(screen.DeviceName);
						queue.Enqueue((screen, result.Item2 ?? yarnLaneCrossing));
					}
				}
			}
		}
		return null;
	}

	private double InviteX(double x)
	{
		if (!_inviteFacingRight)
		{
			return x;
		}
		return 1.0 - x;
	}

	private bool PointerOnInvitationYarn(System.Drawing.Point screen)
	{
		if (_yarnInvite.Active)
		{
			int num = YarnTarget.Hit(_pet, screen);
			if (num >= 0)
			{
				return (byte)num != 0;
			}
			if (TryGetPetRect(out var rect))
			{
				Frame? renderedFrame = _renderedFrame;
				if (renderedFrame.HasValue)
				{
					Frame valueOrDefault = renderedFrame.GetValueOrDefault();
					double x = (double)screen.X - ((double)rect.Left + (double)rect.Width * InviteX(PaintedYarnX));
					double y = (double)screen.Y - ((double)rect.Top + (double)rect.Height * (0.648 + (double)(208 - valueOrDefault.AlphaBottom) / 208.0));
					return YarnInvitationGate.InsideTarget(x, y, 0.0, 0.0, Math.Clamp((double)rect.Width * 0.145, 10.0, 38.0), Math.Clamp((double)rect.Height * 0.124, 10.0, 35.0));
				}
			}
		}
		return false;
	}

	private void DrawYarnInviteTarget(long now, bool hovered)
	{
		if (_yarnInvite.TargetReady(now))
		{
			Frame? renderedFrame = _renderedFrame;
			if (renderedFrame.HasValue)
			{
				Frame valueOrDefault = renderedFrame.GetValueOrDefault();
				_inviteLayer.Visibility = Visibility.Visible;
				double num = Math.Clamp(base.ActualWidth * 0.122, 9.0, 31.0);
				Ellipse inviteRing = _inviteRing;
				double num2 = (_inviteRing.Height = num * 2.0);
				double width = num2;
				inviteRing.Width = width;
				Canvas.SetLeft(_inviteRing, base.ActualWidth * InviteX(PaintedYarnX) - num);
				Canvas.SetTop(_inviteRing, base.ActualHeight * (0.648 + (double)(208 - valueOrDefault.AlphaBottom) / 208.0) - num);
				YarnTarget.Ring(_pet, _inviteLayer, _inviteRing);
				_inviteRing.Opacity = (_yarnInvite.Pressed ? 0.77 : (0.25 + (hovered ? 0.2 : 0.0) + 0.1 * Math.Sin((double)now / 240.0)));
				_inviteRing.StrokeThickness = 1.2 + _yarnInvite.Progress(now) * 1.8;
				return;
			}
		}
		_inviteLayer.Visibility = Visibility.Collapsed;
	}

	private bool TryPressInvitationYarn(long now, System.Drawing.Point p)
	{
		if (!_yarnInvite.Press(now, PointerOnInvitationYarn(p)))
		{
			return false;
		}
		if (_pet.CaptureMouse())
		{
			return true;
		}
		_yarnInvite.Release();
		return true;
	}

	private void ClearYarnInviteArt()
	{
		_inviteFrame = -1;
		_inviteCrossing = null;
		_invitePointerScreen = null;
		_inviteLayer.Visibility = Visibility.Collapsed;
	}

	private void FinishYarnInvite(long now, int cooldown)
	{
		_yarnInvite.Finish(now, cooldown);
		ClearYarnInviteArt();
		if (_state == "idle" && _play == Game.None && !ActivityAway && !NestActive && !_playingBody)
		{
			SetState("idle", now);
		}
	}

	internal static int CheckYarnInviteArt()
	{
		bool[] array = new bool[2] { false, true };
		Frame valueOrDefault = default(Frame);
		Frame valueOrDefault2 = default(Frame);
		foreach (bool flag in array)
		{
			bool[] array2 = new bool[2] { false, true };
			foreach (bool flag2 in array2)
			{
				string obj = (flag ? "Doulong-Yarn-Walk-Frames.png" : "Doulong-Yarn-Invite-Frames.png");
				Frame?[] array3 = ReadBodyStrip(obj, flag2, null, 187);
				Frame?[] array4 = ReadWetYarnInvitation(obj, flag2, flag);
				if (array3.Length != 6 || array4.Length != 6)
				{
					return 185;
				}
				HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
				byte[] array5 = new byte[159744];
				byte[] array6 = new byte[159744];
				for (int num = 0; num < 6; num++)
				{
					Frame? frame = array3[num];
					int num2;
					if (frame.HasValue)
					{
						valueOrDefault = frame.GetValueOrDefault();
						frame = array4[num];
						if (frame.HasValue)
						{
							valueOrDefault2 = frame.GetValueOrDefault();
							if (valueOrDefault.Bitmap.IsFrozen && valueOrDefault2.Bitmap.IsFrozen)
							{
								num2 = ((valueOrDefault.AlphaBottom != valueOrDefault2.AlphaBottom) ? 1 : 0);
								goto IL_0120;
							}
						}
					}
					num2 = 1;
					goto IL_0120;
					IL_0120:
					bool flag3 = (byte)num2 != 0;
					if (!flag3)
					{
						int alphaBottom = valueOrDefault.AlphaBottom;
						bool flag4 = ((alphaBottom < 197 || alphaBottom > 207) ? true : false);
						flag3 = flag4;
					}
					if (flag3)
					{
						return 185;
					}
					valueOrDefault.Bitmap.CopyPixels(array5, 768, 0);
					valueOrDefault2.Bitmap.CopyPixels(array6, 768, 0);
					if (array5.SequenceEqual(array6) == (flag || num >= 2))
					{
						return 187;
					}
					hashSet.Add(Convert.ToHexString(SHA256.HashData(array5)));
				}
				if (hashSet.Count != 6)
				{
					return 186;
				}
			}
		}
		return 0;
	}

	private static Frame?[] ReadWetYarnInvitation(string atlas, bool right = false, bool walking = false)
	{
		Frame?[] array = ReadBodyStrip(atlas, right, null, 187);
		Doulong03.Visual.Track(array, atlas, right, null, 0, wet: true, walking, worried: false);
		return array;
	}

	private static void YarnEyePool(DrawingContext d, System.Windows.Point at, double w, int outer)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new System.Windows.Point(at.X - w, at.Y - 2.1), isFilled: true, isClosed: true);
			streamGeometryContext.QuadraticBezierTo(new System.Windows.Point(at.X - 1.0, at.Y + 1.6), new System.Windows.Point(at.X + w, at.Y - 3.2), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.QuadraticBezierTo(new System.Windows.Point(at.X + w - 0.1, at.Y + 0.8), new System.Windows.Point(at.X + 2.1, at.Y + 2.2), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.QuadraticBezierTo(new System.Windows.Point(at.X - w + 1.7, at.Y + 3.1), new System.Windows.Point(at.X - w, at.Y - 2.1), isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromArgb(230, 249, 253, byte.MaxValue), System.Windows.Media.Color.FromArgb(225, 129, 203, byte.MaxValue), 90.0);
		linearGradientBrush.Freeze();
		d.DrawGeometry(linearGradientBrush, new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromArgb(178, 117, 91, 159)), 0.72), streamGeometry);
		d.DrawEllipse(System.Windows.Media.Brushes.White, null, new System.Windows.Point(at.X + (double)outer * (w - 2.2), at.Y - 0.8), 1.35, 1.05);
		YarnTearDrop(d, new System.Windows.Point(at.X + (double)outer * (w - 0.65), at.Y + 1.4), outer, 0.65);
	}

	private static void YarnTearDrop(DrawingContext d, System.Windows.Point p, int outward, double scale)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(p, isFilled: true, isClosed: true);
			streamGeometryContext.BezierTo(new System.Windows.Point(p.X + (double)outward * 1.4 * scale, p.Y - 0.25 * scale), new System.Windows.Point(p.X + (double)outward * 5.5 * scale, p.Y + 3.5 * scale), new System.Windows.Point(p.X + (double)outward * 4.0 * scale, p.Y + 5.9 * scale), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.BezierTo(new System.Windows.Point(p.X + (double)outward * 2.3 * scale, p.Y + 7.4 * scale), new System.Windows.Point(p.X - (double)outward * 0.8 * scale, p.Y + 4.1 * scale), p, isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		d.DrawGeometry(new SolidColorBrush(System.Windows.Media.Color.FromArgb(228, 172, 221, byte.MaxValue)), new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 125, 106, 169)), 0.7), streamGeometry);
		d.DrawEllipse(System.Windows.Media.Brushes.White, null, new System.Windows.Point(p.X + (double)outward * 2.2 * scale, p.Y + 2.5 * scale), 0.8 * scale, 1.15 * scale);
	}

	internal PetWindow(bool shopSmoke = false)
	{
		_shopSmoke = shopSmoke;
		if (shopSmoke)
		{
			return;
		}
		base.Title = "豆龙桌宠";
		base.WindowStyle = WindowStyle.None;
		base.ResizeMode = ResizeMode.NoResize;
		base.AllowsTransparency = true;
		base.Background = System.Windows.Media.Brushes.Transparent;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.Width = PetSize.Width(_sizePercent);
		base.Height = PetSize.Height(_sizePercent);
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		Grid grid = new Grid
		{
			ClipToBounds = true
		};
		grid.Children.Add(_pet);
		grid.Children.Add(_swingFront);
		ConfigureMouseReaction(grid);
		ConfigureCare(grid);
		ConfigureFoodBowl();
		ConfigureFeeder();
		ConfigureYarnInvitation(grid);
		base.Content = grid;
		ConfigurePlayBody();
		_pet.SizeChanged += delegate
		{
			ApplyFootBaseline();
		};
		base.ContextMenu = _menu;
		_pet.Focusable = false;
		string[] array = new string[5] { "idle", "left", "right", "look", "dizzy" };
		foreach (string key in array)
		{
			_strips[key] = LoadStrip(key);
		}
		SetState("idle", Environment.TickCount64);
		_roamToggle.Click += delegate
		{
			if (!_roamToggle.IsChecked)
			{
				EndRoam(Environment.TickCount64);
			}
			else
			{
				_nextRoam = Environment.TickCount64 + 2500;
			}
		};
		_menu.Items.Add(_roamToggle);
		_menu.Items.Add(_gazeToggle);
		_gazeToggle.Click += delegate
		{
			RefreshGaze();
		};
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "大小…"
		};
		menuItem.Click += delegate
		{
			OpenSizeSlider();
		};
		_menu.Items.Add(menuItem);
		AddChatMenu();
		AddChatGptBannerSwitch();
		AddPetPlay(grid);
		ConfigureYarnFurniture();
		ConfigureNotebook();
		_menu.Items.Add(new Separator());
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
		{
			Header = "退出豆龙"
		};
		menuItem2.Click += delegate
		{
			Close();
		};
		_menu.Items.Add(menuItem2);
		RestylePetToolbar();
		_menu.Opened += delegate
		{
			_petClicks.Clear();
			EndRoam(Environment.TickCount64);
		};
		_pet.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			if (!HandleFarmSignClick(e))
			{
				PetPress(e);
			}
		};
		_pet.MouseMove += delegate(object _, System.Windows.Input.MouseEventArgs e)
		{
			if (!HandleFarmSignMove(e))
			{
				PetPointerMoved(e);
			}
		};
		_pet.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			if (!HandleFarmSignRelease(e))
			{
				PetRelease(e);
			}
		};
		_pet.LostMouseCapture += delegate
		{
			LostNestCapture(_pet);
			EndFarmSignPress(mayOpen: false);
			_petClicks.LostPress();
			_yarnInvite.Release();
			FinishDrag();
		};
		base.SourceInitialized += delegate
		{
			_handle = new WindowInteropHelper(this).Handle;
		};
		base.ContentRendered += delegate
		{
			if (!_timer.IsEnabled)
			{
				PlaceInitially();
				_timer.Start();
			}
		};
		base.DpiChanged += delegate
		{
			base.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
			{
				if ((uint)(_play - 2) > 1u && _desktopToyActive == null && _nestPhase != NestPhase.Walking && !OccupiedNestVisible && !BowlEatingActive)
				{
					YarnLaneCrossing? inviteCrossing = _inviteCrossing;
					if (!inviteCrossing.HasValue)
					{
						if (!_dragging)
						{
							int? goalX = _goalX;
							if (goalX.HasValue)
							{
								EndRoam(Environment.TickCount64);
							}
						}
						ClampToScreen();
					}
				}
			});
		};
		base.Closed += delegate
		{
			_timer.Stop();
		};
		_timer.Tick += delegate
		{
			Update();
		};
		DesktopMemoPanel.Attach(this, MemoFile, OpenNotebook);
		CommunityBrowserBubble.Attach(this, (value, image, label, action) => AppendPersistentBubble(value, image, label, action), () => NestActive, BeginReplyThinking, EndReplyThinking);
	}

	private bool StartDrag(int initialX)
	{
		if (!TryGetPetRect(out var rect))
		{
			return false;
		}
		if (!_pet.IsMouseCaptured && !_pet.CaptureMouse())
		{
			return false;
		}
		if (_play != Game.None)
		{
			StopPetPlay(Environment.TickCount64);
		}
		Screen screen = Screen.FromRectangle(rect);
		EndRoam(Environment.TickCount64);
		_dragging = true;
		_dragScreen = screen;
		_dragOffsetX = Math.Clamp(initialX - rect.Left, 0, Math.Max(0, rect.Width - 1));
		AnchorToTaskbar(screen);
		BeginCarry(Environment.TickCount64);
		return true;
	}

	private void DragAlongTaskbar(System.Windows.Input.MouseEventArgs e)
	{
		if (!_dragging || !TryGetPetRect(out var rect) || _dragScreen == null)
		{
			return;
		}
		if (e.LeftButton != MouseButtonState.Pressed)
		{
			FinishDrag(dropped: true);
			return;
		}
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		Screen screen = Screen.FromPoint(position);
		Screen screen2 = _dragScreen;
		if (screen.DeviceName != screen2.DeviceName && TaskbarLane.PointerEntered(AsWorkArea(screen.Bounds), position.X, position.Y) && GetLane(screen, rect.Width, rect.Height).HasValue)
		{
			screen2 = screen;
			_dragScreen = screen;
		}
		WorkArea work = AsWorkArea(screen2.WorkingArea);
		int? lane = GetLane(screen2, rect.Width, rect.Height);
		if (lane.HasValue)
		{
			int valueOrDefault = lane.GetValueOrDefault();
			int x = TaskbarLane.DragX(work, position.X, _dragOffsetX, rect.Width);
			MoveNative(x, valueOrDefault);
		}
	}

	private void FinishDrag(bool dropped = false)
	{
		if (_dragging)
		{
			_dragging = false;
			Screen dragScreen = _dragScreen;
			_dragScreen = null;
			if (_pet.IsMouseCaptured)
			{
				_pet.ReleaseMouseCapture();
			}
			EndRoam(Environment.TickCount64);
			if (dragScreen != null)
			{
				AnchorToTaskbar(dragScreen);
			}
			ReleaseCarry(Environment.TickCount64);
			if (dropped && dragScreen != null)
			{
				QueueNestDrop(dragScreen);
			}
			_nextRoam = Environment.TickCount64 + 12000;
		}
	}

	private bool TryGetPetRect(out System.Drawing.Rectangle rect)
	{
		rect = default(System.Drawing.Rectangle);
		if (_handle == IntPtr.Zero || !GetWindowRect(_handle, out var rect2))
		{
			return false;
		}
		rect = System.Drawing.Rectangle.FromLTRB(rect2.Left, rect2.Top, rect2.Right, rect2.Bottom);
		if (rect.Width > 0)
		{
			return rect.Height > 0;
		}
		return false;
	}

	private static int AlphaBottom(BitmapSource source)
	{
		BitmapSource bitmapSource = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0);
		int num = 4 * bitmapSource.PixelWidth;
		byte[] array = new byte[num * bitmapSource.PixelHeight];
		bitmapSource.CopyPixels(array, num, 0);
		for (int num2 = bitmapSource.PixelHeight - 1; num2 >= 0; num2--)
		{
			int num3 = 0;
			for (int i = 0; i < bitmapSource.PixelWidth; i++)
			{
				if (array[num2 * num + i * 4 + 3] >= 128 && ++num3 >= 4)
				{
					return num2 + 1;
				}
			}
		}
		throw new InvalidDataException("A pet frame has no visible pixels.");
	}

	private void SetRenderedFrame(Frame frame)
	{
		_renderedFrame = frame;
		_pet.Source = DressDisplayedPet(frame);
		ApplyFootBaseline();
	}

	private void ApplyFootBaseline()
	{
		Frame? renderedFrame = _renderedFrame;
		if (renderedFrame.HasValue)
		{
			Frame valueOrDefault = renderedFrame.GetValueOrDefault();
			_footShift.Y = TaskbarLane.FootShift(valueOrDefault.Bitmap.PixelHeight, valueOrDefault.AlphaBottom, _pet.ActualHeight) - CarryPlayback.Lift(_carryPose, _pet.ActualHeight);
		}
	}

	private void OpenSizeSlider()
	{
		if (_sizeDialog != null)
		{
			_sizeDialog.Activate();
			return;
		}
		EndRoam(Environment.TickCount64);
		Slider slider = new Slider
		{
			Minimum = 50.0,
			Maximum = 200.0,
			Value = _sizePercent,
			TickFrequency = 1.0,
			SmallChange = 1.0,
			LargeChange = 10.0,
			IsSnapToTickEnabled = true,
			IsMoveToPointEnabled = true,
			AutoToolTipPlacement = AutoToolTipPlacement.TopLeft,
			Margin = new Thickness(0.0, 6.0, 0.0, 12.0)
		};
		AutomationProperties.SetName(slider, "豆龙大小百分比");
		TextBlock caption = new TextBlock
		{
			Text = $"豆龙大小：{_sizePercent}%",
			FontSize = 15.0
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Right
		};
		System.Windows.Controls.Button button = BookButton("恢复 100%");
		System.Windows.Controls.Button button2 = BookButton("完成", primary: true);
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(16.0)
		};
		stackPanel2.Children.Add(caption);
		stackPanel2.Children.Add(slider);
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(button2);
		stackPanel2.Children.Add(stackPanel);
		Window dialog = new Window
		{
			Title = "豆龙大小",
			Width = 300.0,
			SizeToContent = SizeToContent.Height,
			Owner = this,
			Topmost = true,
			ShowInTaskbar = false,
			ResizeMode = ResizeMode.NoResize,
			WindowStyle = WindowStyle.ToolWindow,
			WindowStartupLocation = WindowStartupLocation.CenterOwner,
			Content = stackPanel2,
			Background = PetPaper,
			Foreground = PetInk,
			FontFamily = PetFont
		};
		StyleAdjustment(dialog, stackPanel2, caption, slider);
		_sizeDialog = dialog;
		int previous = _sizePercent;
		slider.ValueChanged += delegate(object _, RoutedPropertyChangedEventArgs<double> e)
		{
			_sizePercent = PetSize.Clamp((int)Math.Round(e.NewValue));
			caption.Text = $"豆龙大小：{_sizePercent}%";
			base.Width = PetSize.Width(_sizePercent);
			base.Height = PetSize.Height(_sizePercent);
			base.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
			{
				ClampToScreen();
			});
		};
		button.Click += delegate
		{
			slider.Value = 100.0;
		};
		button2.Click += delegate
		{
			dialog.Close();
		};
		dialog.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;
				dialog.Close();
			}
		};
		dialog.Loaded += delegate
		{
			slider.Focus();
		};
		dialog.ContentRendered += delegate
		{
			nint handle = new WindowInteropHelper(dialog).Handle;
			if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect))
			{
				System.Drawing.Rectangle rect2 = System.Drawing.Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
				(int, int) tuple = RoamGeometry.Clamp(AreaFor(rect2), rect.Left, rect.Top, rect2.Width, rect2.Height);
				SetWindowPos(handle, IntPtr.Zero, tuple.Item1, tuple.Item2, 0, 0, 21u);
			}
		};
		dialog.Closed += delegate
		{
			_sizeDialog = null;
			if (previous != _sizePercent)
			{
				PetSize.Save(_sizePercent);
			}
			_nextRoam = Environment.TickCount64 + 5000;
		};
		dialog.Show();
	}

	private static Frame[] LoadStrip(string key)
	{
		Frame[] array = Directory.EnumerateFiles(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", key), "*.png").OrderBy<string, string>((string p) => p, StringComparer.Ordinal).Select(delegate(string path)
		{
			string[] array2 = System.IO.Path.GetFileNameWithoutExtension(path).Split('_');
			int result;
			int durationMs = ((array2.Length > 1 && int.TryParse(array2[^1], out result)) ? Math.Clamp(result, 45, 2500) : 110);
			using FileStream bitmapStream = File.OpenRead(path);
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			bitmapFrame.Freeze();
			return new Frame(bitmapFrame, durationMs, AlphaBottom(bitmapFrame));
		})
			.ToArray();
		if (array.Length == 0)
		{
			throw new InvalidDataException("Missing animation frames: " + key);
		}
		return array;
	}

	private void SetState(string state, long now)
	{
		_state = state;
		_gazeFrame = null;
		_index = 0;
		ShowFrame(now);
	}

	private void ShowFrame(long now)
	{
		if (_state == "idle" && !_yarnInvite.Active && TryShowStandingMouth())
		{
			_frameUntil = now + 100;
			return;
		}
		Frame frame = _strips[_state][_index];
		long next;
		Frame? frame2 = SadWalk(_state, now, out next);
		if (!(_state != "idle"))
		{
			int? gazeFrame = _gazeFrame;
			if (gazeFrame.HasValue || _careDraw >= 0)
			{
				goto IL_00ab;
			}
		}
		SetRenderedFrame(frame2 ?? frame);
		goto IL_00ab;
		IL_00ab:
		_frameUntil = (frame2.HasValue ? next : (now + frame.DurationMs));
	}

	private void RefreshGaze()
	{
		if (_state != "idle" || YarnCarryMouth || _careDraw >= 0 || _playingBody || NestActive || ActivityAway || BowlEatingActive)
		{
			return;
		}
		int? num = null;
		if (!GameQuietActive && _gazeToggle.IsChecked && !_dragging && !_menu.IsOpen && _sizeDialog == null && _handle != IntPtr.Zero && GetWindowRect(_handle, out var rect))
		{
			System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
			double num2 = (double)rect.Left + (double)(rect.Right - rect.Left) * 0.38;
			double num3 = (double)rect.Top + (double)(rect.Bottom - rect.Top) * 0.42;
			num = CursorGaze.SelectFrame((double)position.X - num2, (double)position.Y - num3, _gazeFrame);
		}
		if (num != _gazeFrame)
		{
			_gazeFrame = num;
			Frame renderedFrame;
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				renderedFrame = _strips["look"][valueOrDefault];
			}
			else
			{
				renderedFrame = _strips["idle"][_index];
			}
			SetRenderedFrame(renderedFrame);
		}
	}

	private void Update()
	{
		long tickCount = Environment.TickCount64;
		UpdateCareClock(tickCount);
		UpdateSupplyRestock(tickCount);
		if (_friendVisitAway || IsDailyActivityPlaying || WorkShiftOpen)
		{
			return;
		}
		UpdateYarnFurniturePresence(tickCount);
		if (TickDesktopToys(tickCount))
		{
			return;
		}
		UpdateYarnInvitationPreflight(tickCount);
		PollNestPointer();
		if (UpdateTravelPresence(tickCount) || UpdateFarmPresence(tickCount) || UpdatePondPresence(tickCount) || UpdateCarry(tickCount) || UpdateNest(tickCount) || (!GameQuietActive && UpdateBowlEating(tickCount)))
		{
			return;
		}
		bool flag = !_playingBody && !_yarnInvite.Active;
		if (flag)
		{
			string state = _state;
			flag = (!(state == "dizzy") && !(state == "think")) || 1 == 0;
		}
		if (flag && tickCount >= _frameUntil)
		{
			_index = (_index + 1) % _strips[_state].Length;
			ShowFrame(tickCount);
		}
		int? goalX;
		if (_play == Game.None && !_dragging)
		{
			goalX = _goalX;
			if (!goalX.HasValue)
			{
				YarnLaneCrossing? inviteCrossing = _inviteCrossing;
				if (!inviteCrossing.HasValue && tickCount >= _nextAnchorCheck)
				{
					_nextAnchorCheck = tickCount + 800;
					ClampToScreen();
				}
			}
		}
		UpdatePetClick(tickCount);
		if ((!GameQuietActive && (UpdatePetPlay(tickCount) || UpdateYarnInvitation(tickCount) || UpdateMouseReaction(tickCount))) || UpdateThinkingPose(tickCount))
		{
			return;
		}
		if (_state != "idle" || YarnCarryMouth || !ShowCarePose(tickCount))
		{
			RefreshGaze();
		}
		if (GameQuietActive)
		{
			int? goalX2 = _goalX;
			if (goalX2.HasValue || _bridgeDestination != null)
			{
				EndRoam(tickCount);
			}
			return;
		}
		if (_roamToggle.IsChecked && !_dragging && !_menu.IsOpen && _sizeDialog == null)
		{
			Window chatPanel = _chatPanel;
			if ((chatPanel == null || !chatPanel.IsVisible) && System.Windows.Forms.Control.MouseButtons == MouseButtons.None)
			{
				if (_handle == IntPtr.Zero || !GetWindowRect(_handle, out var rect))
				{
					return;
				}
				System.Drawing.Rectangle rect2 = System.Drawing.Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
				if (rect2.Contains(System.Windows.Forms.Cursor.Position))
				{
					goalX = _goalX;
					if (goalX.HasValue)
					{
						EndRoam(tickCount);
					}
					return;
				}
				if (_bridgeDestination != null)
				{
					AdvanceBridge(tickCount, rect2);
					return;
				}
				Screen screen = Screen.FromRectangle(rect2);
				WorkArea workArea = AsWorkArea(screen.WorkingArea);
				WorkArea workArea2 = AsWorkArea(screen.Bounds);
				goalX = _goalX;
				if (!goalX.HasValue)
				{
					if (tickCount < _nextRoam)
					{
						return;
					}
					int? lane = GetLane(screen, rect2.Width, rect2.Height);
					if (lane.HasValue)
					{
						int valueOrDefault = lane.GetValueOrDefault();
						int item = RoamGeometry.Clamp(workArea, rect2.X, rect2.Y, rect2.Width, rect2.Height).x;
						if (!InterestPlanner.ClearOfPointer(item, valueOrDefault, rect2.Width, rect2.Height, System.Windows.Forms.Cursor.Position.X, System.Windows.Forms.Cursor.Position.Y))
						{
							EndRoam(tickCount);
							return;
						}
						int num = ((Random.Shared.Next(2) != 0) ? 1 : (-1));
						int num2 = Random.Shared.Next(85, 171);
						int num3 = TaskbarLane.TransferEdgeX(workArea, rect2.Width, num, entering: false);
						_roamDestination = ((Math.Abs(item - num3) <= num2) ? FindSideMonitor(screen, rect2.Width, rect2.Height, num) : null);
						_roamDirection = num;
						if (TaskbarLane.AutoSwitchDue(_roamsUntilSwitch, Screen.AllScreens.Length))
						{
							Screen screen2 = FindSideMonitor(screen, rect2.Width, rect2.Height, -num);
							if (_roamDestination == null)
							{
								_roamDestination = FindSideMonitor(screen, rect2.Width, rect2.Height, num) ?? screen2;
							}
							if (_roamDestination != null)
							{
								_roamDirection = ((AsWorkArea(_roamDestination.Bounds).Left >= workArea2.Left) ? 1 : (-1));
								num3 = TaskbarLane.TransferEdgeX(workArea, rect2.Width, _roamDirection, entering: false);
							}
							else
							{
								Screen screen3 = Screen.AllScreens.FirstOrDefault((Screen other) => other.DeviceName != screen.DeviceName && GetLane(other, rect2.Width, rect2.Height).HasValue);
								if (screen3 != null)
								{
									_roamDestination = screen3;
									_roamDirection = ((screen3.Bounds.Left >= screen.Bounds.Left) ? 1 : (-1));
									if (TransferRoam(tickCount, rect2.Width, rect2.Height, null))
									{
										return;
									}
								}
							}
						}
						if (_roamDestination == null)
						{
							_roamsUntilSwitch = Math.Max(0, _roamsUntilSwitch - 1);
						}
						int num4 = ((_roamDestination != null) ? num3 : RoamGeometry.TargetX(workArea, item, rect2.Width, num, num2));
						if (num4 == item && _roamDestination == null)
						{
							EndRoam(tickCount);
							return;
						}
						MoveNative(item, valueOrDefault);
						_lane = valueOrDefault;
						_laneScreen = workArea2;
						_goalX = num4;
						_moveUntil = tickCount + ((_roamDestination == null) ? 5500 : Math.Clamp(Math.Abs(num4 - item) * 10 + 2500, 5500, 60000));
						SetState(((num4 == item) ? (_roamDirection < 0) : (num4 < item)) ? "left" : "right", tickCount);
					}
					else
					{
						EndRoam(tickCount);
					}
					return;
				}
				if (tickCount >= _moveUntil || _laneScreen != workArea2 || rect2.Y != _lane || !RoamGeometry.CanFit(workArea, rect2.Width, rect2.Height) || _lane + rect2.Height > workArea.Bottom)
				{
					EndRoam(tickCount);
					return;
				}
				int num5 = Math.Clamp(_goalX.Value, workArea.Left, workArea.Right - rect2.Width);
				int num6 = RoamGeometry.Step(rect2.X, num5, (_roamDestination != null && Math.Abs(rect2.X - num5) > 200) ? 6 : 3);
				System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
				if (!InterestPlanner.ClearOfPointer(num6, _lane, rect2.Width, rect2.Height, position.X, position.Y))
				{
					EndRoam(tickCount);
					return;
				}
				MoveNative(num6, _lane);
				RecordLaneProbe(rect2.X, rect2.Y);
				if (num6 == num5 && !TransferRoam(tickCount, rect2.Width, rect2.Height, screen))
				{
					EndRoam(tickCount);
				}
				return;
			}
		}
		goalX = _goalX;
		if (goalX.HasValue)
		{
			EndRoam(tickCount);
		}
	}

	private static Screen? FindSideMonitor(Screen screen, int width, int height, int direction)
	{
		WorkArea from = AsWorkArea(screen.Bounds);
		return (from candidate in Screen.AllScreens
			where candidate.DeviceName != screen.DeviceName
			where TaskbarLane.AreSideNeighbors(@from, AsWorkArea(candidate.Bounds), direction)
			where GetLane(candidate, width, height).HasValue
			orderby Math.Min(@from.Bottom, candidate.Bounds.Bottom) - Math.Max(@from.Top, candidate.Bounds.Top) descending
			select candidate).FirstOrDefault();
	}

	private bool TransferRoam(long now, int width, int height, Screen? from)
	{
		Screen to = _roamDestination;
		_roamDestination = null;
		if (to != null && Screen.AllScreens.Any((Screen screen) => screen.DeviceName == to.DeviceName))
		{
			int? lane = GetLane(to, width, height);
			if (lane.HasValue)
			{
				int valueOrDefault = lane.GetValueOrDefault();
				WorkArea workArea = AsWorkArea(to.WorkingArea);
				int num = TaskbarLane.TransferEdgeX(workArea, width, _roamDirection, entering: true);
				System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
				if (!InterestPlanner.ClearOfPointer(num, valueOrDefault, width, height, position.X, position.Y))
				{
					return false;
				}
				if (from != null && TaskbarLane.CanBridge(AsWorkArea(from.WorkingArea), workArea, _lane, valueOrDefault, _roamDirection))
				{
					_bridgeDestination = to;
					_bridgeEntryX = num;
					_moveUntil = now + 5500;
					return true;
				}
				MoveNative(num, valueOrDefault);
				return ContinueOnDestination(to, now, num, valueOrDefault, width);
			}
		}
		return false;
	}

	private void AdvanceBridge(long now, System.Drawing.Rectangle rect)
	{
		Screen bridgeDestination = _bridgeDestination;
		if (bridgeDestination == null || now >= _moveUntil || rect.Y != _lane || GetLane(bridgeDestination, rect.Width, rect.Height) != _lane)
		{
			EndRoam(now);
			return;
		}
		int num = RoamGeometry.Step(rect.X, _bridgeEntryX, 4);
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		if (!InterestPlanner.ClearOfPointer(num, _lane, rect.Width, rect.Height, position.X, position.Y))
		{
			EndRoam(now);
			return;
		}
		MoveNative(num, _lane);
		if (num == _bridgeEntryX && !ContinueOnDestination(bridgeDestination, now, num, _lane, rect.Width))
		{
			EndRoam(now);
		}
	}

	private bool ContinueOnDestination(Screen to, long now, int x, int y, int width)
	{
		_bridgeDestination = null;
		_roamsUntilSwitch = 4;
		string environmentVariable = Environment.GetEnvironmentVariable("DOULONG_MONITOR_VERIFY");
		if (!string.IsNullOrWhiteSpace(environmentVariable) && TryGetPetRect(out var rect) && Screen.FromRectangle(rect).DeviceName == to.DeviceName && rect.Y == y)
		{
			try
			{
				if (!File.Exists(environmentVariable))
				{
					File.WriteAllText(environmentVariable, $"pid={Environment.ProcessId}; detectedScreens={Screen.AllScreens.Length}; destination={to.DeviceName}; at={rect.X},{rect.Y},{rect.Width},{rect.Height}; footY={rect.Bottom}");
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
		WorkArea workArea = AsWorkArea(to.WorkingArea);
		int num = Math.Clamp(x + _roamDirection * 100, workArea.Left, workArea.Right - width);
		if (num == x)
		{
			return false;
		}
		_lane = y;
		_laneScreen = AsWorkArea(to.Bounds);
		_goalX = num;
		_moveUntil = now + 3000;
		string text = ((_roamDirection < 0) ? "left" : "right");
		if (_state != text)
		{
			SetState(text, now);
		}
		return true;
	}

	private void EndRoam(long now)
	{
		_goalX = null;
		_bridgeDestination = null;
		_roamDestination = null;
		_nextRoam = now + Random.Shared.Next(22000, 48001);
		if (_state != "idle")
		{
			SetState("idle", now);
		}
	}

	private void PlaceInitially()
	{
		if (TryGetPetRect(out var rect))
		{
			Screen screen = Screen.FromPoint(System.Windows.Forms.Cursor.Position);
			AnchorToTaskbar(screen, screen.WorkingArea.Right - rect.Width - 22);
		}
	}

	private void ClampToScreen()
	{
		if (TryGetPetRect(out var rect))
		{
			AnchorToTaskbar(_dragScreen ?? Screen.FromRectangle(rect));
		}
	}

	private static int? GetLane(Screen screen, int width, int height)
	{
		WorkArea screen2 = AsWorkArea(screen.Bounds);
		return TaskbarLane.Top(screen2, AsWorkArea(screen.WorkingArea), FindBottomTaskbar(screen2), width, height);
	}

	private void AnchorToTaskbar(Screen screen, int? preferredX = null)
	{
		if (!TryGetPetRect(out var rect))
		{
			return;
		}
		WorkArea workArea = AsWorkArea(screen.WorkingArea);
		int? lane = GetLane(screen, rect.Width, rect.Height);
		if (!lane.HasValue)
		{
			return;
		}
		int valueOrDefault = lane.GetValueOrDefault();
		int num = Math.Clamp(preferredX ?? rect.X, workArea.Left, workArea.Right - rect.Width);
		if (num != rect.X || valueOrDefault != rect.Y)
		{
			MoveNative(num, valueOrDefault);
		}
		string environmentVariable = Environment.GetEnvironmentVariable("DOULONG_ANCHOR_VERIFY");
		if (_anchorProbeRecorded || string.IsNullOrWhiteSpace(environmentVariable) || !TryGetPetRect(out var rect2) || rect2.X != num || rect2.Y != valueOrDefault)
		{
			return;
		}
		try
		{
			File.WriteAllText(environmentVariable, $"pid={Environment.ProcessId}; window={rect2.X},{rect2.Y},{rect2.Width},{rect2.Height}; footLane={valueOrDefault + rect.Height}; active={_state}");
			_anchorProbeRecorded = true;
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
	}

	private static WorkArea AreaFor(System.Drawing.Rectangle rect)
	{
		System.Drawing.Rectangle workingArea = Screen.FromRectangle(rect).WorkingArea;
		return new WorkArea(workingArea.Left, workingArea.Top, workingArea.Right, workingArea.Bottom);
	}

	private static WorkArea AsWorkArea(System.Drawing.Rectangle r)
	{
		return new WorkArea(r.Left, r.Top, r.Right, r.Bottom);
	}

	private static WorkArea? FindBottomTaskbar(WorkArea screen)
	{
		WorkArea? workArea = Read(FindWindow("Shell_TrayWnd", null));
		if (workArea.HasValue)
		{
			return workArea.GetValueOrDefault();
		}
		nint num = IntPtr.Zero;
		while ((num = FindWindowEx(IntPtr.Zero, num, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
		{
			workArea = Read(num);
			if (workArea.HasValue)
			{
				return workArea.GetValueOrDefault();
			}
		}
		return null;
		WorkArea? Read(nint window)
		{
			if (window == IntPtr.Zero || !IsWindowVisible(window) || !GetWindowRect(window, out var rect))
			{
				return null;
			}
			WorkArea value = new WorkArea(rect.Left, rect.Top, rect.Right, rect.Bottom);
			if (TaskbarLane.Top(screen, screen, value, 1, 1) == screen.Bottom - 1)
			{
				return null;
			}
			return value;
		}
	}

	private void RecordLaneProbe(int oldX, int oldY)
	{
		string environmentVariable = Environment.GetEnvironmentVariable("DOULONG_LANE_VERIFY");
		if (_laneProbeRecorded || string.IsNullOrWhiteSpace(environmentVariable) || !GetWindowRect(_handle, out var rect) || rect.Left == oldX || rect.Top != oldY)
		{
			return;
		}
		_laneProbeRecorded = true;
		try
		{
			File.WriteAllText(environmentVariable, $"pid={Environment.ProcessId}; previous={oldX},{oldY}; current={rect.Left},{rect.Top}; bottom={rect.Bottom}; lane={_lane}; running={_state}");
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint FindWindow(string className, string? title);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint FindWindowEx(nint parent, nint childAfter, string className, string? title);

	private void MoveNative(int x, int y)
	{
		SetWindowPos(_handle, IntPtr.Zero, x, y, 0, 0, 21u);
		QueueBubblePosition();
	}

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(nint window);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint window, out Rect rect);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int cx, int cy, uint flags);

	private static BitmapSource? ReadFeederArt(string name, int width)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "ui", name));
			bool flag = !fileInfo.Exists;
			if (!flag)
			{
				long length = fileInfo.Length;
				bool flag2 = ((length < 1 || length > 12000000) ? true : false);
				flag = flag2;
			}
			if (flag || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return null;
			}
			using FileStream streamSource = fileInfo.OpenRead();
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.DecodePixelWidth = width;
			bitmapImage.StreamSource = streamSource;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern uint GetDpiForWindow(nint hwnd);

	private double FeederBowlScale(nint bowl)
	{
		try
		{
			uint dpiForWindow = GetDpiForWindow(bowl);
			if (dpiForWindow != 0)
			{
				return (double)dpiForWindow / 96.0;
			}
		}
		catch (EntryPointNotFoundException)
		{
		}
		if (_foodBowlWindow != null)
		{
			return VisualTreeHelper.GetDpi(_foodBowlWindow).DpiScaleX;
		}
		return 1.0;
	}

	private void ConfigureFeeder()
	{
		DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background)
		{
			Interval = TimeSpan.FromMilliseconds(40L)
		};
		timer.Tick += delegate
		{
			UpdateFeeder();
		};
		base.ContentRendered += delegate
		{
			timer.Start();
		};
		base.Closed += delegate
		{
			timer.Stop();
			_feederConfig?.Close();
			_feederEntity?.Close();
			_feederLanding?.Close();
		};
	}

	private bool ToggleFeederPlacement()
	{
		if (!ToyShopOwns("feeder"))
		{
			return false;
		}
		DoulongFarmCore doulongFarmCore = FarmCore();
		FeederSave feeder = doulongFarmCore.Feeder;
		if (!doulongFarmCore.PlaceFeeder(!feeder.Placed))
		{
			return false;
		}
		UpdateFeeder();
		_feederRefresh?.Invoke();
		return true;
	}

	private void AddFeederMenu(System.Windows.Controls.MenuItem menu)
	{
		System.Windows.Controls.MenuItem item = new System.Windows.Controls.MenuItem
		{
			Header = "自动喂食器…"
		};
		menu.SubmenuOpened += delegate
		{
			item.IsEnabled = ToyShopOwns("feeder");
		};
		item.Click += delegate
		{
			OpenFeederControls();
		};
		menu.Items.Add(item);
	}

	private void OpenFeederControls()
	{
		if (!ToyShopOwns("feeder") || GameQuietActive)
		{
			return;
		}
		Window feederConfig = _feederConfig;
		if (feederConfig != null && feederConfig.IsVisible)
		{
			feederConfig.Activate();
			return;
		}
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(16.0)
		};
		System.Windows.Controls.Button close = PetButton("×", primary: false);
		Grid grid = TitleRow("自动喂食器", "", close);
		stackPanel.Children.Add(grid);
		Grid grid2 = new Grid
		{
			Height = 124.0,
			ClipToBounds = true
		};
		BitmapSource value = FeederPanelArt.Value;
		if (value != null)
		{
			grid2.Children.Add(new System.Windows.Controls.Image
			{
				Source = value,
				Stretch = Stretch.UniformToFill,
				Opacity = 0.94,
				IsHitTestVisible = false
			});
		}
		BitmapSource value2 = FeederBodyArt.Value;
		if (value2 != null)
		{
			grid2.Children.Add(new System.Windows.Controls.Image
			{
				Source = value2,
				Height = 114.0,
				Stretch = Stretch.Uniform,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Bottom,
				Margin = new Thickness(23.0, 0.0, 0.0, 3.0),
				IsHitTestVisible = false
			});
		}
		StackPanel stackPanel2 = new StackPanel
		{
			HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(8.0, 6.0, 18.0, 5.0)
		};
		TextBlock stockText = PetText("", 15.0, PetPurple);
		stockText.FontWeight = FontWeights.SemiBold;
		stackPanel2.Children.Add(stockText);
		Border fill = new Border
		{
			Background = Tone(203, 157, 231),
			Width = 88.0,
			Height = 5.0,
			CornerRadius = new CornerRadius(3.0),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Left
		};
		Grid grid3 = new Grid
		{
			Width = 88.0,
			Height = 5.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
			Margin = new Thickness(0.0, 5.0, 0.0, 7.0)
		};
		grid3.Children.Add(new Border
		{
			Background = PetLavender,
			CornerRadius = new CornerRadius(3.0)
		});
		grid3.Children.Add(fill);
		stackPanel2.Children.Add(grid3);
		TextBlock balanceText = PetText("", 13.0, PetPurple);
		stackPanel2.Children.Add(balanceText);
		grid2.Children.Add(new Border
		{
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(211, byte.MaxValue, 249, 245)),
			Child = stackPanel2,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			CornerRadius = new CornerRadius(18.0),
			Margin = new Thickness(0.0, 0.0, 18.0, 0.0),
			BorderThickness = new Thickness(1.0),
			BorderBrush = PetWhite
		});
		stackPanel.Children.Add(new Border
		{
			Child = grid2,
			CornerRadius = new CornerRadius(16.0),
			BorderThickness = new Thickness(1.0),
			BorderBrush = PetWhite,
			Background = CandyBrush("Milk"),
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		});
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 9.0, 0.0, 9.0)
		};
		stackPanel.Children.Add(stackPanel3);
		System.Windows.Controls.Button[] buttons = new System.Windows.Controls.Button[KitchenMenu.Length];
		TextBlock status = PetText("", 13.0, PetMuted);
		status.Visibility = Visibility.Collapsed;
		stackPanel.Children.Add(status);
		StackPanel stackPanel4 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		System.Windows.Controls.Button place = PetButton("摆到桌面", primary: false);
		place.Margin = new Thickness(0.0, 0.0, 9.0, 0.0);
		System.Windows.Controls.Button load = PetButton("补一份", primary: true);
		stackPanel4.Children.Add(place);
		stackPanel4.Children.Add(load);
		stackPanel.Children.Add(stackPanel4);
		for (int i = 0; i < buttons.Length; i++)
		{
			int index = i;
			System.Windows.Controls.Button button = PetButton("", primary: false);
			button.Width = 117.0;
			button.Padding = new Thickness(7.0);
			button.Margin = new Thickness(2.0);
			StackPanel stackPanel5 = new StackPanel();
			stackPanel5.Children.Add(FoodGlyph(i, 37.0));
			TextBlock textBlock = PetText(KitchenMenu[i].Name, 13.0, PetInk);
			textBlock.TextAlignment = TextAlignment.Center;
			stackPanel5.Children.Add(textBlock);
			button.Content = stackPanel5;
			buttons[i] = button;
			stackPanel3.Children.Add(button);
			button.Click += delegate
			{
				if (!FarmCore().SelectFeederFood(index))
				{
					status.Text = "未能保存";
					status.Visibility = Visibility.Visible;
				}
				else
				{
					_feederRefresh?.Invoke();
				}
			};
		}
		Window win = PetChrome("自动喂食器", 416.0, stackPanel);
		UseDragHeader(win, grid, "feeder", () => close.IsMouseOver);
		win.ContentRendered += delegate
		{
			if (!RestoreUiWindowPosition(win, "feeder"))
			{
				PinNearPet(win, above: true);
			}
		};
		_feederConfig = win;
		_feederRefresh = delegate
		{
			DoulongFarmCore doulongFarmCore = FarmCore();
			FeederSave feeder = doulongFarmCore.Feeder;
			int price = KitchenMenu[feeder.Food].Price;
			status.Visibility = Visibility.Collapsed;
			stockText.Text = $"库存 {feeder.Stock}/{12}";
			balanceText.Text = $"金币 {doulongFarmCore.State.Coins}";
			fill.Width = 88.0 * (double)feeder.Stock / 12.0;
			for (int j = 0; j < buttons.Length; j++)
			{
				PaintCandy(buttons[j], j == feeder.Food);
				buttons[j].IsEnabled = doulongFarmCore.Ready && (feeder.Stock == 0 || j == feeder.Food);
			}
			place.Content = (feeder.Placed ? "收起" : "摆到桌面");
			place.IsEnabled = doulongFarmCore.Ready;
			load.Content = $"补一份 · {price} 金币";
			load.IsEnabled = doulongFarmCore.Ready && feeder.Stock < 12 && doulongFarmCore.State.Coins >= price;
		};
		place.Click += delegate
		{
			if (!ToggleFeederPlacement())
			{
				status.Text = "未能保存";
				status.Visibility = Visibility.Visible;
			}
		};
		load.Click += delegate
		{
			DoulongFarmCore doulongFarmCore = FarmCore();
			int food = doulongFarmCore.Feeder.Food;
			if (!doulongFarmCore.LoadFeeder(food, KitchenMenu[food].Price))
			{
				status.Text = "未能补货";
				status.Visibility = Visibility.Visible;
			}
			else
			{
				_feederRefresh?.Invoke();
			}
		};
		close.Click += delegate
		{
			win.Close();
		};
		win.Closed += delegate
		{
			_feederConfig = null;
			_feederRefresh = null;
		};
		_feederRefresh();
		win.Show();
	}

	private void CreateFeeder()
	{
		Canvas obj = new Canvas
		{
			Width = 76.0,
			Height = 79.0,
			Background = System.Windows.Media.Brushes.Transparent
		};
		Canvas canvas = obj;
		_feederCanvas = obj;
		Canvas c = canvas;
		BitmapSource value = FeederBodyArt.Value;
		if (value != null)
		{
			System.Windows.Controls.Image e = new System.Windows.Controls.Image
			{
				Source = value,
				Width = 76.0,
				Height = 77.0,
				Stretch = Stretch.Uniform,
				VerticalAlignment = VerticalAlignment.Bottom,
				IsHitTestVisible = false
			};
			At(e, 0.0, 2.0);
		}
		else
		{
			At(Shell(61.0, 56.0, 17.0, CandyBrush("Peach")), 7.0, 18.0);
			At(Shell(51.0, 30.0, 12.0, CandyBrush("Milk")), 12.0, 9.0);
			At(Shell(32.0, 22.0, 7.0, Tone(111, 72, 137)), 21.0, 47.0);
		}
		_feederGate = new Ellipse
		{
			Width = 15.0,
			Height = 5.0,
			Fill = Tone(byte.MaxValue, 226, 164),
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		At(_feederGate, 30.5, 60.0);
		_feederCount = PetText("0", 8.0, PetPurple);
		_feederCount.FontWeight = FontWeights.Bold;
		At(new Border
		{
			Width = 18.0,
			Height = 13.0,
			CornerRadius = new CornerRadius(6.0),
			Background = Tone(byte.MaxValue, 246, 231),
			Child = _feederCount,
			BorderThickness = new Thickness(0.7),
			BorderBrush = Tone(175, 126, 182),
			IsHitTestVisible = false
		}, 54.0, 22.0);
		_feederCount.TextAlignment = TextAlignment.Center;
		System.Windows.Shapes.Path path = new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse($"M 38,{58} C 36,{65} 40,{71} 37,77"),
			Stroke = Tone(byte.MaxValue, 251, 222),
			StrokeThickness = 3.0,
			StrokeEndLineCap = PenLineCap.Round,
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		At(path, 0.0, 0.0);
		_feederStream = path;
		_feederDrops = Enumerable.Range(0, 3).Select((Func<int, FrameworkElement>)((int _) => new Ellipse
		{
			Width = 5.0,
			Height = 4.0,
			Fill = Tone(byte.MaxValue, 216, 151),
			Stroke = Tone(145, 89, 113),
			StrokeThickness = 0.6,
			Opacity = 0.0,
			IsHitTestVisible = false
		})).ToArray();
		FrameworkElement[] feederDrops = _feederDrops;
		foreach (FrameworkElement e2 in feederDrops)
		{
			At(e2, 30.0, 58.0);
		}
		Window? window = (_feederEntity = BowlOverlay("豆龙桌面喂食器", 76.0, 79.0, c, passthrough: false));
		c.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e3)
		{
			if (!GameQuietActive && _foodHeld < 0 && !_feederPress)
			{
				_feederPress = true;
				c.CaptureMouse();
				e3.Handled = true;
			}
		};
		c.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e3)
		{
			if (_feederPress)
			{
				_feederPress = false;
				c.ReleaseMouseCapture();
				if (c.IsMouseOver && !GameQuietActive)
				{
					OpenFeederControls();
				}
				e3.Handled = true;
			}
		};
		c.LostMouseCapture += delegate
		{
			_feederPress = false;
		};
		c.MouseRightButtonUp += delegate(object _, MouseButtonEventArgs e3)
		{
			if (!GameQuietActive)
			{
				OpenFeederControls();
			}
			e3.Handled = true;
		};
		window.Show();
		void At(FrameworkElement element, double x, double y)
		{
			Canvas.SetLeft(element, x);
			Canvas.SetTop(element, y);
			c.Children.Add(element);
		}
		static Border Shell(double w, double h, double r, System.Windows.Media.Brush color)
		{
			return new Border
			{
				Width = w,
				Height = h,
				CornerRadius = new CornerRadius(r),
				Background = color,
				BorderBrush = Tone(153, 105, 181),
				BorderThickness = new Thickness(1.3)
			};
		}
	}

	private void PaintFeeder(FeederSave f, double frame)
	{
		if (_feederCanvas == null)
		{
			return;
		}
		if (_feederVisualFood != f.Food)
		{
			if (_feederGlyph != null)
			{
				_feederCanvas.Children.Remove(_feederGlyph);
			}
			_feederGlyph = FoodGlyph(f.Food, 12.0);
			_feederGlyph.IsHitTestVisible = false;
			Canvas.SetLeft(_feederGlyph, 31.5);
			Canvas.SetTop(_feederGlyph, 29.0);
			_feederCanvas.Children.Add(_feederGlyph);
			_feederVisualFood = f.Food;
		}
		_feederCount.Text = f.Stock.ToString();
		double num = ((frame < 0.0) ? 0.0 : Math.Clamp(Math.Min(frame * 5.0, (1.0 - frame) * 5.0), 0.0, 1.0));
		_feederGate.Opacity = 0.55 * num;
		bool isLiquid = KitchenMenu[f.Food].IsLiquid;
		_feederStream.Opacity = ((isLiquid && frame > 0.21 && frame < 0.82) ? (0.65 + 0.34 * Math.Sin(frame * 50.0)) : 0.0);
		for (int i = 0; i < _feederDrops.Length; i++)
		{
			FrameworkElement obj = _feederDrops[i];
			double num2 = (frame - 0.2 - (double)i * 0.12) / 0.37;
			obj.Opacity = ((!isLiquid && num2 > 0.0 && num2 < 1.0) ? 1 : 0);
			Canvas.SetLeft(obj, (double)(34 + i * 3) + 3.0 * num2);
			Canvas.SetTop(obj, 59.0 + 18.0 * num2 * num2);
		}
	}

	private void PlayFeederLanding(System.Drawing.Rectangle bowl, int food)
	{
		if (_feederLanding != null)
		{
			_feederLanding.Close();
		}
		Canvas canvas = new Canvas
		{
			Width = 45.0,
			Height = 44.0,
			IsHitTestVisible = false
		};
		FrameworkElement glyph = FoodGlyph(food, 17.0);
		Canvas.SetLeft(glyph, 14.0);
		canvas.Children.Add(glyph);
		Ellipse shimmer = new Ellipse
		{
			Width = 10.0,
			Height = 3.0,
			Fill = Tone(byte.MaxValue, 232, 161),
			Opacity = 0.0
		};
		Canvas.SetLeft(shimmer, 17.0);
		Canvas.SetTop(shimmer, 34.0);
		canvas.Children.Add(shimmer);
		Window win = BowlOverlay("豆龙投食动画", 45.0, 44.0, canvas, passthrough: true);
		try
		{
			win.Show();
		}
		catch (InvalidOperationException)
		{
			return;
		}
		_feederLanding = win;
		nint handle = new WindowInteropHelper(win).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
		{
			win.Close();
			_feederLanding = null;
			return;
		}
		SetWindowPos(handle, new IntPtr(-1), bowl.Left + bowl.Width / 2 - (rect.Right - rect.Left) / 2, bowl.Top + bowl.Height / 2 - (int)((double)(rect.Bottom - rect.Top) * 0.82), 0, 0, 17u);
		long started = Environment.TickCount64;
		DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render)
		{
			Interval = TimeSpan.FromMilliseconds(20L)
		};
		win.Closed += delegate
		{
			timer.Stop();
			if (_feederLanding == win)
			{
				_feederLanding = null;
			}
		};
		timer.Tick += delegate
		{
			double num = Math.Clamp((double)(Environment.TickCount64 - started) / 360.0, 0.0, 1.0);
			if (GameQuietActive || num >= 1.0 || !TryGetFoodBowlTarget(out var bounds) || bounds != bowl)
			{
				win.Close();
			}
			else
			{
				double num2 = Math.Min(1.0, num / 0.66);
				Canvas.SetTop(glyph, 21.0 * num2 * num2);
				glyph.Opacity = ((num <= 0.57) ? 1.0 : Math.Clamp((0.8 - num) / 0.23, 0.0, 1.0));
				shimmer.Opacity = ((num > 0.56) ? (Math.Sin((num - 0.56) / 0.44 * Math.PI) * 0.8) : 0.0);
			}
		};
		timer.Start();
	}

	private bool SyncFeederToBowl()
	{
		if (WorkShiftOpen)
		{
			return false;
		}
		PetWindow petWindow = this;
		double scale;
		if (IsFeederPlaced && !GameQuietActive)
		{
			Window? foodBowlWindow = _foodBowlWindow;
			if (foodBowlWindow != null && foodBowlWindow.IsVisible)
			{
				nint handle = new WindowInteropHelper(_foodBowlWindow).Handle;
				if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect))
				{
					return Hide();
				}
				System.Drawing.Rectangle rectangle = System.Drawing.Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
				Screen screen = Screen.FromRectangle(rectangle);
				scale = FeederBowlScale(handle);
				(System.Drawing.Rectangle, bool)? tuple = FeederBowlDock.Locate(screen.WorkingArea, rectangle, Px(76.0), Px(79.0), Px(6.0), Px(12.0), _feederDockMonitor == screen.DeviceName && _feederLeft);
				if (tuple.HasValue)
				{
					(System.Drawing.Rectangle, bool) valueOrDefault = tuple.GetValueOrDefault();
					if (_feederEntity == null)
					{
						CreateFeeder();
					}
					Window feederEntity = _feederEntity;
					nint handle2 = new WindowInteropHelper(feederEntity).Handle;
					if (handle2 == IntPtr.Zero || !GetWindowRect(handle2, out var rect2))
					{
						return Hide();
					}
					_feederDockMonitor = screen.DeviceName;
					_feederLeft = valueOrDefault.Item2;
					var (rectangle2, _) = valueOrDefault;
					if (!feederEntity.IsVisible)
					{
						feederEntity.Show();
					}
					bool geometryChanged = rect2.Left != rectangle2.Left || rect2.Top != rectangle2.Top || rect2.Right != rectangle2.Right || rect2.Bottom != rectangle2.Bottom;
					if (!PositionDesktopFixtureBehindPet(handle2, _handle, rectangle2.Left, rectangle2.Top, rectangle2.Width, rectangle2.Height, geometryChanged))
					{
						return Hide();
					}
					return true;
				}
				return Hide();
			}
		}
		return Hide();
		bool Hide()
		{
			_feederPress = false;
			Canvas? feederCanvas = _feederCanvas;
			if (feederCanvas != null && feederCanvas.IsMouseCaptured)
			{
				_feederCanvas.ReleaseMouseCapture();
			}
			Window? feederEntity2 = _feederEntity;
			if (feederEntity2 != null && feederEntity2.IsVisible)
			{
				_feederEntity.Hide();
			}
			_feederFood = -1;
			return false;
		}
		int Px(double dip)
		{
			return (int)Math.Round(dip * scale);
		}
	}

	private void UpdateFeeder()
	{
		if (!SyncFeederToBowl())
		{
			return;
		}
		DoulongFarmCore doulongFarmCore = FarmCore();
		FeederSave feeder = doulongFarmCore.Feeder;
		long tickCount = Environment.TickCount64;
		if (NestActive || ActivityAway || _feederPress || _foodBowlPointerDown || BowlEatingActive || _milkPourWindow != null || feeder.Stock <= 0 || !FoodPlacementAvailable || !TryGetFoodBowlTarget(out var _))
		{
			_feederFood = -1;
			PaintFeeder(feeder, -1.0);
			return;
		}
		if (_feederFood < 0 && tickCount >= _feederRetry)
		{
			_feederFood = feeder.Food;
			_feederStart = tickCount;
		}
		if (_feederFood >= 0 && (_feederFood != feeder.Food || tickCount - _feederStart >= 760))
		{
			int feederFood = _feederFood;
			_feederFood = -1;
			_feederRetry = tickCount + 1500;
			if (feederFood == feeder.Food && TryGetFoodBowlTarget(out var bounds2) && doulongFarmCore.DispenseFeeder(feederFood))
			{
				if (KitchenMenu[feederFood].IsLiquid)
				{
					PlayMilkPour(bounds2, feederFood);
				}
				else
				{
					RefreshBowlFood();
					PlayFeederLanding(bounds2, feederFood);
				}
				_feederRefresh?.Invoke();
			}
			feeder = doulongFarmCore.Feeder;
		}
		PaintFeeder(feeder, (_feederFood < 0) ? (-1.0) : ((double)(tickCount - _feederStart) / 760.0));
	}

	private static string? WorkKeyLabel(Key key)
	{
		if (key >= Key.A && key <= Key.Z)
		{
			return ((char)(65 + key - 44)).ToString();
		}
		if (key >= Key.D0 && key <= Key.D9)
		{
			return ((char)(48 + key - 34)).ToString();
		}
		if (key >= Key.NumPad0 && key <= Key.NumPad9)
		{
			return "N" + (char)(48 + key - 74);
		}
		return null;
	}

	private void OpenWorkShift()
	{
		Window workShift = _workShift;
		System.Drawing.Rectangle bounds;
		SolidColorBrush ink;
		TextBlock stats;
		ContentControl host;
		Window panel;
		WorkMinuteClock clock;
		WorkDeskControls desk;
		Dictionary<Key, Border> buttons;
		int paid;
		bool atDesk;
		long patAt;
		string status;
		SolidColorBrush down;
		System.Windows.Media.LinearGradientBrush up;
		BitmapSource[] pawFrames;
		Border?[] activePaws;
		TranslateTransform mouseShift;
		WorkMouseMotion motion;
		bool leftHeld;
		bool rightHeld;
		if (workShift != null)
		{
			workShift.Activate();
		}
		else if (!ManualShiftReady())
		{
			if (!GameQuietActive)
			{
				ShowChatBubble("豆龙一下走不开，等我忙完再出发。");
			}
		}
		else if (!FarmCore().Ready)
		{
			ShowChatBubble("今天的工位暂时开不了。");
		}
		else if (!DoulongFarmCore.CanWorkMinute(CareClock.State))
		{
			ShowChatBubble("先休息一下，状态够了再去上班。");
		}
		else
		{
			if (!TryGetPetRect(out var rect))
			{
				return;
			}
			bounds = WorkTaskbarBounds(rect, Screen.FromRectangle(rect).WorkingArea);
			ink = Tone(78, 48, 108);
			System.Windows.Controls.Button exit = TravelCandyButton("下班");
			exit.Width = 78.0;
			exit.Height = 44.0;
			exit.Margin = new Thickness(0.0);
			exit.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			exit.VerticalAlignment = VerticalAlignment.Top;
			stats = PetText("", 19.0, ink);
			stats.FontWeight = FontWeights.SemiBold;
			stats.Margin = new Thickness(12.0, 7.0, 12.0, 7.0);
			Border element = new Border
			{
				Background = Tone(byte.MaxValue, 246, 252),
				BorderBrush = Tone(194, 151, 209),
				BorderThickness = new Thickness(1.5),
				CornerRadius = new CornerRadius(16.0),
				Child = stats,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top
			};
			StackPanel stackPanel = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			stackPanel.Children.Add(exit);
			stackPanel.Children.Add(element);
			host = new ContentControl
			{
				HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch,
				VerticalContentAlignment = VerticalAlignment.Stretch,
				Focusable = true
			};
			Grid stage = new Grid
			{
				Width = 820.0,
				Height = 456.0,
				ClipToBounds = true
			};
			stage.Children.Add(host);
			stage.Children.Add(stackPanel);
			stackPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			stackPanel.VerticalAlignment = VerticalAlignment.Top;
			stackPanel.Margin = new Thickness(28.0, 50.0, 0.0, 0.0);
			panel = new Window
			{
				Owner = this,
				Title = "豆龙任务栏打工",
				Width = 100.0,
				Height = 100.0,
				Left = -30000.0,
				Top = -30000.0,
				ShowInTaskbar = false,
				Topmost = true,
				ShowActivated = false,
				WindowStartupLocation = WindowStartupLocation.Manual,
				WindowStyle = WindowStyle.None,
				ResizeMode = ResizeMode.NoResize,
				AllowsTransparency = true,
				Background = System.Windows.Media.Brushes.Transparent,
				Content = new Viewbox
				{
					Child = stage,
					Stretch = Stretch.Fill
				}
			};
			Visibility petPrevious = _pet.Visibility;
			_workShift = panel;
			TrackWorkReplyWindow(_workShift);
			EndRoam(Environment.TickCount64);
			_pet.Visibility = Visibility.Hidden;
			TextBlock careRef = _careRef;
			Visibility visibility = (_careIcon.Visibility = Visibility.Collapsed);
			careRef.Visibility = visibility;
			_careDraw = -1;
			clock = new WorkMinuteClock();
			DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background)
			{
				Interval = TimeSpan.FromMilliseconds(90L)
			};
			WorkTaskbarCommute commute = null;
			desk = null;
			buttons = new Dictionary<Key, Border>();
			paid = 0;
			atDesk = false;
			patAt = -1L;
			status = "";
			down = new SolidColorBrush(System.Windows.Media.Color.FromRgb(101, 60, 154));
			down.Freeze();
			up = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 249, 253), System.Windows.Media.Color.FromRgb(221, 202, 241), 90.0);
			up.Freeze();
			pawFrames = LoadWorkPaws();
			activePaws = new Border[2];
			mouseShift = new TranslateTransform();
			motion = new WorkMouseMotion();
			leftHeld = false;
			rightHeld = false;
			commute = new WorkTaskbarCommute(_strips["idle"], _strips["right"], ReachDesk);
			UpdateStats(Environment.TickCount64);
			host.Focusable = true;
			host.Content = commute;
			exit.Click += delegate
			{
				Settle(Environment.TickCount64);
				if (panel.IsVisible)
				{
					panel.Close();
				}
			};
			panel.Activated += delegate
			{
				if (atDesk)
				{
					WorkMinuteClock workMinuteClock = clock;
					long tickCount = Environment.TickCount64;
					_ = 1;
					workMinuteClock.Focus(tickCount, active: true);
					Keyboard.Focus(host);
				}
			};
			panel.Deactivated += delegate
			{
				WorkMinuteClock workMinuteClock = clock;
				long tickCount = Environment.TickCount64;
				_ = 0;
				workMinuteClock.Focus(tickCount, active: true);
				Clear();
			};
			panel.PreviewKeyDown += delegate(object _, System.Windows.Input.KeyEventArgs e)
			{
				Border value;
				if (e.Key == Key.Escape)
				{
					e.Handled = true;
					Settle(Environment.TickCount64);
					if (panel.IsVisible)
					{
						panel.Close();
					}
				}
				else if (atDesk && panel.IsActive && e.Key != Key.System && buttons.TryGetValue(e.Key, out value))
				{
					Tint(value, pressed: true);
					ReachPaw(value, 1, pressing: true);
					e.Handled = true;
				}
			};
			panel.PreviewKeyUp += delegate(object _, System.Windows.Input.KeyEventArgs e)
			{
				if (atDesk && buttons.TryGetValue(e.Key, out Border value))
				{
					Tint(value, pressed: false);
					ReleasePaw(value, 1);
					e.Handled = true;
				}
			};
			panel.PreviewMouseMove += delegate(object _, System.Windows.Input.MouseEventArgs e)
			{
				if (atDesk && panel.IsActive && (object)desk != null)
				{
					System.Windows.Point position = e.GetPosition(stage);
					motion.Track(position);
					mouseShift.X = motion.X;
					mouseShift.Y = motion.Y;
				}
			};
			panel.PreviewMouseDown += delegate(object _, MouseButtonEventArgs e)
			{
				if (atDesk && panel.IsActive && (object)desk != null && !exit.IsMouseOver && !desk.PatTarget.IsMouseOver)
				{
					if (e.ChangedButton == MouseButton.Left)
					{
						leftHeld = true;
					}
					if (e.ChangedButton == MouseButton.Right)
					{
						rightHeld = true;
					}
					MouseButtons();
				}
			};
			panel.PreviewMouseUp += delegate(object _, MouseButtonEventArgs e)
			{
				if (atDesk && (object)desk != null)
				{
					if (e.ChangedButton == MouseButton.Left)
					{
						leftHeld = false;
					}
					if (e.ChangedButton == MouseButton.Right)
					{
						rightHeld = false;
					}
					MouseButtons();
				}
			};
			panel.MouseLeave += delegate
			{
				leftHeld = (rightHeld = false);
				MouseButtons();
				motion.ForgetPoint();
			};
			timer.Tick += delegate
			{
				long tickCount = Environment.TickCount64;
				if (GameQuietActive)
				{
					panel.Close();
				}
				else if (atDesk)
				{
					if (patAt >= 0 && (object)desk != null)
					{
						long num = tickCount - patAt;
						if (num >= 760)
						{
							desk.Touch.Visibility = Visibility.Collapsed;
							desk.Face.Source = _strips["idle"][0].Bitmap;
							patAt = -1L;
						}
						else
						{
							Frame?[] array = _poseStrips[0];
							if (array.Length != 0)
							{
								Frame? frame = array[Math.Min(array.Length - 1, (int)(num * array.Length / 760))];
								if (frame.HasValue)
								{
									Frame valueOrDefault = frame.GetValueOrDefault();
									desk.Face.Source = valueOrDefault.Bitmap;
								}
							}
						}
					}
					if (!DoulongFarmCore.CanWorkMinute(CareClock.State))
					{
						status = "豆龙累啦，先下班。";
						panel.Close();
					}
					else
					{
						Settle(tickCount);
						if (panel.IsVisible)
						{
							UpdateStats(tickCount);
						}
					}
				}
			};
			panel.Closed += delegate
			{
				timer.Stop();
				commute.Stop();
				atDesk = false;
				Clear();
				if (_workShift == panel)
				{
					_workShift = null;
				}
				_pet.Visibility = petPrevious;
				_careDraw = -1;
				_nextRoam = Environment.TickCount64 + 1600;
				if (status.Length > 0 && !GameQuietActive)
				{
					ShowChatBubble(status);
				}
			};
			try
			{
				Anchor();
				Desk.Commute(panel);
				Anchor();
				timer.Start();
			}
			catch
			{
				panel.Close();
				throw;
			}
		}
		void Anchor()
		{
			SetWindowPos(new WindowInteropHelper(panel).EnsureHandle(), new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 16u);
		}
		void Clear()
		{
			foreach (Border value2 in buttons.Values)
			{
				Tint(value2, pressed: false);
			}
			if ((object)desk != null)
			{
				Tint(desk.Left, pressed: false);
				Tint(desk.Right, pressed: false);
				leftHeld = (rightHeld = false);
				motion.Reset();
				TranslateTransform translateTransform = mouseShift;
				double x = (mouseShift.Y = 0.0);
				translateTransform.X = x;
				desk.Touch.Visibility = Visibility.Collapsed;
				desk.Face.Source = _strips["idle"][0].Bitmap;
				patAt = -1L;
				RestPaw(0);
				RestPaw(1);
			}
		}
		void MouseButtons()
		{
			if ((object)desk != null)
			{
				Tint(desk.Left, leftHeld);
				Tint(desk.Right, rightHeld);
				if (leftHeld || rightHeld)
				{
					ReachPaw(rightHeld ? desk.Right : desk.Left, 0, pressing: true);
				}
				else
				{
					RestPaw(0);
				}
			}
		}
		void ReachDesk()
		{
			if (!(!panel.IsVisible || atDesk))
			{
				desk = BuildWorkDesk(ink, buttons, up);
				FrameworkElement[] mouseParts = desk.MouseParts;
				for (int i = 0; i < mouseParts.Length; i++)
				{
					mouseParts[i].RenderTransform = mouseShift;
				}
				RestPaw(0);
				RestPaw(1);
				atDesk = true;
				desk.PatTarget.Click += delegate
				{
					if (atDesk && panel.IsActive)
					{
						patAt = Environment.TickCount64;
						desk.Touch.Visibility = Visibility.Visible;
					}
				};
				host.Content = desk.Root;
				WorkMinuteClock workMinuteClock = clock;
				long tickCount = Environment.TickCount64;
				_ = panel.IsActive;
				workMinuteClock.Focus(tickCount, active: true);
				UpdateStats(Environment.TickCount64);
				if (panel.IsActive)
				{
					Keyboard.Focus(host);
				}
			}
		}
		void ReachPaw(Border cap, int side, bool pressing)
		{
			if ((object)desk != null && pawFrames != null)
			{
				System.Windows.Controls.Image image = ((side == 0) ? desk.LeftPaw : desk.RightPaw);
				activePaws[side] = cap;
				image.Source = pawFrames[side * 2 + (pressing ? 1 : 0)];
				bool flag = cap == desk.Left || cap == desk.Right;
				image.RenderTransform = (flag ? mouseShift : Transform.Identity);
				Canvas.SetLeft(image, Canvas.GetLeft(cap) + cap.Width / 2.0 - image.Width / 2.0);
				Canvas.SetTop(image, Canvas.GetTop(cap) + cap.Height * 0.2 - image.Height * 0.76);
				image.Visibility = Visibility.Visible;
			}
		}
		void ReleasePaw(Border cap, int side)
		{
			if ((object)desk != null && activePaws[side] == cap)
			{
				RestPaw(side);
			}
		}
		void RestPaw(int side)
		{
			activePaws[side] = null;
			if ((object)desk != null && pawFrames != null)
			{
				System.Windows.Controls.Image obj2 = ((side == 0) ? desk.LeftPaw : desk.RightPaw);
				obj2.Source = pawFrames[side * 2];
				obj2.RenderTransform = ((side == 0) ? mouseShift : Transform.Identity);
				Canvas.SetLeft(obj2, (side == 0) ? 117 : 566);
				Canvas.SetTop(obj2, (side == 0) ? 225 : 163);
				obj2.Visibility = Visibility.Visible;
			}
		}
		void Settle(long now)
		{
			if (atDesk)
			{
				for (; paid < clock.At(now) / 60000; paid++)
				{
					if (!FarmCore().TryWorkMinute(CareClock.State, out DoulongCareSave after))
					{
						status = (DoulongFarmCore.CanWorkMinute(CareClock.State) ? "工资没存成功，已停止这班。" : "豆龙累啦，先下班。");
						panel.Close();
						break;
					}
					CareClock.State = after;
				}
			}
		}
		void Tint(Border cap, bool pressed)
		{
			cap.Background = (pressed ? ((System.Windows.Media.Brush)down) : ((System.Windows.Media.Brush)up));
			if (cap.Child is TextBlock textBlock)
			{
				textBlock.Foreground = (pressed ? System.Windows.Media.Brushes.White : ink);
			}
		}
		void UpdateStats(long now)
		{
			long num = clock.At(now) / 1000;
			Desk.DisplayStats(stats, atDesk ? $"{num / 60:00}:{num % 60:00} · +{paid * 12}" : "通勤中");
		}
	}

	private static BitmapSource[]? LoadWorkPaws()
	{
		BitmapSource bitmapSource = FarmReadArt("Doulong-Work-Paws.png");
		if (bitmapSource == null || bitmapSource.PixelWidth % 2 != 0 || bitmapSource.PixelHeight % 2 != 0)
		{
			return null;
		}
		int num = bitmapSource.PixelWidth / 2;
		int num2 = bitmapSource.PixelHeight / 2;
		BitmapSource[] array = new BitmapSource[4];
		for (int i = 0; i < 4; i++)
		{
			CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapSource, new Int32Rect(i % 2 * num, i / 2 * num2, num, num2));
			croppedBitmap.Freeze();
			array[i] = croppedBitmap;
		}
		return array;
	}

	private WorkDeskControls BuildWorkDesk(System.Windows.Media.Brush ink, Dictionary<Key, Border> keys, System.Windows.Media.Brush normal)
	{
		Grid grid = new Grid
		{
			ClipToBounds = true
		};
		Canvas desk = new Canvas
		{
			Width = 820.0,
			Height = 456.0
		};
		grid.Children.Add(desk);
		System.Windows.Controls.Image image = new System.Windows.Controls.Image
		{
			Source = _strips["idle"][0].Bitmap,
			Width = 275.0,
			Height = 265.0,
			Stretch = Stretch.Uniform,
			IsHitTestVisible = false
		};
		System.Windows.Controls.Button button = new System.Windows.Controls.Button
		{
			Width = 275.0,
			Height = 265.0,
			Content = image,
			Padding = new Thickness(0.0),
			Margin = new Thickness(0.0),
			Cursor = System.Windows.Input.Cursors.Hand,
			BorderThickness = new Thickness(0.0),
			Background = System.Windows.Media.Brushes.Transparent
		};
		FrameworkElementFactory visualTree = new FrameworkElementFactory(typeof(ContentPresenter));
		button.Template = new ControlTemplate(typeof(System.Windows.Controls.Button))
		{
			VisualTree = visualTree
		};
		AutomationProperties.SetName(button, "摸摸豆龙的头");
		At(button, 496.0, 4.0);
		At(new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse("M40,212 Q40,201 54,202 L761,273 Q779,275 779,293 L779,436 Q779,451 765,451 L55,451 Q40,451 40,436 Z"),
			Fill = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 247, 234), System.Windows.Media.Color.FromRgb(243, 218, 246), 96.0),
			Stroke = Tone(135, 94, 158),
			StrokeThickness = 6.0
		}, 0.0, 0.0);
		At(new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse("M43,425 L777,425 777,435 Q777,449 763,449 L58,449 Q44,449 43,435 Z"),
			Fill = Tone(211, 168, 223),
			IsHitTestVisible = false
		}, 0.0, 0.0);
		At(new Border
		{
			Width = 213.0,
			Height = 146.0,
			CornerRadius = new CornerRadius(20.0),
			BorderThickness = new Thickness(3.0),
			BorderBrush = Tone(162, 126, 194),
			Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(219, 207, 243), System.Windows.Media.Color.FromRgb(186, 169, 218), 90.0),
			RenderTransform = new RotateTransform(6.0, 100.0, 70.0),
			IsHitTestVisible = false
		}, 71.0, 237.0);
		Border border = new Border
		{
			Width = 454.0,
			Height = 145.0,
			CornerRadius = new CornerRadius(18.0),
			BorderBrush = Tone(160, 112, 180),
			BorderThickness = new Thickness(2.0, 2.0, 2.0, 6.0),
			Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(247, 219, 250), System.Windows.Media.Color.FromRgb(194, 162, 221), 90.0),
			RenderTransform = new SkewTransform(-14.0, 6.0),
			IsHitTestVisible = false
		};
		At(border, 308.0, 245.0);
		for (int i = 0; i < WorkRows.Length; i++)
		{
			string text = WorkRows[i];
			double num = 13 + (10 - text.Length) * 13;
			for (int j = 0; j < text.Length; j++)
			{
				char c = text[j];
				Key key = (Key)((c >= 'A') ? (44 + c - 65) : (34 + c - 48));
				Border border2 = Cap(c.ToString(), 30.0, 27.0);
				keys.Add(key, border2);
				KeyAt(border2, num + (double)(j * 33), 9 + i * 32);
			}
		}
		for (int k = 0; k <= 9; k++)
		{
			int num2 = ((k == 0) ? 3 : (2 - (k - 1) / 3));
			int num3 = ((k == 0) ? 1 : ((k - 1) % 3));
			Border border3 = Cap(k.ToString(), 28.0, 27.0);
			keys.Add((Key)(74 + k), border3);
			KeyAt(border3, 351 + num3 * 30, 9 + num2 * 32);
		}
		Border border4 = new Border
		{
			Width = 90.0,
			Height = 108.0,
			CornerRadius = new CornerRadius(42.0),
			BorderBrush = Tone(152, 112, 177),
			BorderThickness = new Thickness(2.0, 2.0, 2.0, 6.0),
			Background = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(254, 226, 238), System.Windows.Media.Color.FromRgb(204, 174, 230), 90.0),
			IsHitTestVisible = false
		};
		At(border4, 131.0, 256.0);
		Border border5 = Cap("左键", 36.0, 42.0);
		Border border6 = Cap("右键", 36.0, 42.0);
		border5.CornerRadius = new CornerRadius(22.0, 5.0, 6.0, 6.0);
		border6.CornerRadius = new CornerRadius(5.0, 22.0, 6.0, 6.0);
		At(border5, 139.0, 263.0);
		At(border6, 178.0, 263.0);
		TextBlock textBlock = PetText("♥  ♥", 38.0, Tone(196, 77, 153));
		textBlock.IsHitTestVisible = false;
		textBlock.Visibility = Visibility.Collapsed;
		At(textBlock, 711.0, 24.0);
		System.Windows.Controls.Image image2 = new System.Windows.Controls.Image
		{
			Width = 103.0,
			Height = 103.0,
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false
		};
		System.Windows.Controls.Image image3 = new System.Windows.Controls.Image
		{
			Width = 106.0,
			Height = 106.0,
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false
		};
		desk.Children.Add(image2);
		desk.Children.Add(image3);
		WorkDeskControls workDeskControls = new WorkDeskControls(grid, border5, border6, button, image, textBlock, image2, image3, new FrameworkElement[3] { border4, border5, border6 }, border);
		Desk.Attach(workDeskControls, keys);
		Grid root = workDeskControls.Root;
		WardrobeSave wardrobe = FarmCore().Wardrobe;
		SailorSceneVisual.ApplyWorkWithMoon(root, Doulong03.Visual.MoonScopedActive(wardrobe.Head), Doulong03.Visual.MoonScopedActive(wardrobe.Body));
		return workDeskControls;
		void At(FrameworkElement control, double x, double y)
		{
			Canvas.SetLeft(control, x);
			Canvas.SetTop(control, y);
			desk.Children.Add(control);
		}
		Border Cap(string label, double width, double height)
		{
			TextBlock textBlock2 = PetText(label, (label.Length > 1) ? 13 : 18, ink);
			textBlock2.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			textBlock2.VerticalAlignment = VerticalAlignment.Center;
			textBlock2.FontWeight = FontWeights.SemiBold;
			return new Border
			{
				Width = width,
				Height = height,
				CornerRadius = new CornerRadius(10.0),
				Background = normal,
				BorderBrush = Tone(166, 125, 190),
				BorderThickness = new Thickness(1.0, 1.0, 1.0, 3.0),
				Child = textBlock2,
				IsHitTestVisible = false
			};
		}
		void KeyAt(Border cap, double x, double y)
		{
			cap.RenderTransform = new SkewTransform(-14.0, 6.0);
			At(cap, 308.0 + x - y * 0.2493, 245.0 + y + x * 0.1051);
		}
	}

	private static System.Drawing.Rectangle WorkTaskbarBounds(System.Drawing.Rectangle pet, System.Drawing.Rectangle work)
	{
		int val = Math.Min(Math.Max(1, work.Width), Math.Clamp((int)Math.Round((double)pet.Width * 3.25), 300, 500));
		val = Math.Min(val, Math.Max(1, (int)Math.Floor((double)work.Height * 820.0 / 456.0)));
		int num = Math.Max(1, (int)Math.Round((double)val * 456.0 / 820.0));
		return new System.Drawing.Rectangle(Math.Clamp(pet.Right - val, work.Left, work.Right - val), work.Bottom - num, val, num);
	}

	internal static int CheckWorkShift()
	{
		int num = DoulongFarmCore.CheckWorkWallet();
		if (num != 0)
		{
			return num;
		}
		WorkMinuteClock workMinuteClock = new WorkMinuteClock();
		workMinuteClock.Focus(100L, active: true);
		workMinuteClock.Focus(700L, active: false);
		if (workMinuteClock.At(1800L) != 600)
		{
			return 235;
		}
		workMinuteClock.Focus(2000L, active: true);
		if (workMinuteClock.At(61500L) != 60100)
		{
			return 236;
		}
		string[] workRows = WorkRows;
		foreach (string text in workRows)
		{
			for (int j = 0; j < text.Length; j++)
			{
				char c = text[j];
				if (WorkKeyLabel((Key)((c >= 'A') ? (44 + c - 65) : (34 + c - 48))) != c.ToString())
				{
					return 237;
				}
			}
		}
		if (WorkKeyLabel(Key.NumPad0) != "N0" || WorkKeyLabel(Key.NumPad9) != "N9" || WorkKeyLabel(Key.Escape) != null)
		{
			return 238;
		}
		BitmapSource[] array = LoadWorkPaws();
		if (array == null || array.Length != 4 || !WorkTaskbarCommute.HasTrainArt())
		{
			return 239;
		}
		BitmapSource bitmap = array[0];
		System.Drawing.Rectangle rectangle = WorkTaskbarBounds(new System.Drawing.Rectangle(-140, 810, 100, 100), new System.Drawing.Rectangle(-1920, 0, 1920, 910));
		if (rectangle.Bottom != 910 || rectangle.Right > 0 || rectangle.Left < -1920)
		{
			return 241;
		}
		WorkMouseMotion workMouseMotion = new WorkMouseMotion();
		workMouseMotion.Track(new System.Windows.Point(10.0, 20.0));
		workMouseMotion.Track(new System.Windows.Point(110.0, 0.0));
		if (workMouseMotion.X <= 0.0 || workMouseMotion.Y >= 0.0)
		{
			return 242;
		}
		workMouseMotion.Track(new System.Windows.Point(20000.0, -20000.0));
		if (workMouseMotion.X != 34.0 || workMouseMotion.Y != -19.0)
		{
			return 243;
		}
		workMouseMotion.ForgetPoint();
		workMouseMotion.Track(new System.Windows.Point(0.0, 0.0));
		if (workMouseMotion.X != 34.0)
		{
			return 244;
		}
		workMouseMotion.Reset();
		if (workMouseMotion.X != 0.0 || workMouseMotion.Y != 0.0)
		{
			return 245;
		}
		PetWindow petWindow = new PetWindow(shopSmoke: true);
		try
		{
			petWindow._strips["idle"] = new Frame[1]
			{
				new Frame(bitmap, 100, 208)
			};
			Dictionary<Key, Border> dictionary = new Dictionary<Key, Border>();
			WorkDeskControls workDeskControls = petWindow.BuildWorkDesk(System.Windows.Media.Brushes.Purple, dictionary, System.Windows.Media.Brushes.White);
			if (dictionary.Count != 46 || !(workDeskControls.Left.Child is TextBlock textBlock) || !(workDeskControls.Right.Child is TextBlock textBlock2) || textBlock.Text != "左键" || textBlock2.Text != "右键" || workDeskControls.PatTarget.Content != workDeskControls.Face || workDeskControls.LeftPaw.IsHitTestVisible || workDeskControls.RightPaw.IsHitTestVisible || Canvas.GetLeft(workDeskControls.Left) >= Canvas.GetLeft(workDeskControls.Keyboard) || Canvas.GetTop(workDeskControls.PatTarget) >= Canvas.GetTop(workDeskControls.Keyboard) || workDeskControls.MouseParts.Length != 3)
			{
				return 240;
			}
		}
		finally
		{
			petWindow.Close();
		}
		return 0;
	}

	private BitmapSource? YarnFurnitureIcon()
	{
		if (_playArt.Length <= 3)
		{
			return null;
		}
		return _playArt[3];
	}

	private void ConfigureYarnFurniture()
	{
		try
		{
			FileInfo fileInfo = new FileInfo(YarnStateFile);
			if (fileInfo != null && fileInfo.Exists && fileInfo.Length < 32 && Enum.TryParse<YarnFurnitureMode>(File.ReadAllText(fileInfo.FullName), ignoreCase: false, out var result) && Enum.IsDefined(result))
			{
				_yarnFurniture = result;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		base.Closed += delegate
		{
			_yarnStorageZone?.Close();
			_yarnStorageZone = null;
		};
	}

	private bool SaveYarnFurniture(YarnFurnitureMode mode)
	{
		if (_yarnFurniture == mode && File.Exists(YarnStateFile))
		{
			return true;
		}
		string yarnStateFile = YarnStateFile;
		string text = yarnStateFile + "." + Environment.ProcessId + ".tmp";
		try
		{
			Directory.CreateDirectory(BookFolder);
			File.WriteAllText(text, mode.ToString());
			File.Move(text, yarnStateFile, overwrite: true);
			_yarnFurniture = mode;
			return true;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return false;
		}
		finally
		{
			try
			{
				File.Delete(text);
			}
			catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
	}

	private bool ToggleYarnFurniturePlacement()
	{
		long tickCount = Environment.TickCount64;
		if (IsYarnFurniturePlaced)
		{
			return StoreFurnitureYarn(tickCount);
		}
		if (!SaveYarnFurniture(YarnFurnitureMode.Ready))
		{
			return false;
		}
		_yarnResumePoint = null;
		_yarnRestoreAfter = tickCount;
		_yarnPlacementRequested = true;
		base.Dispatcher.BeginInvoke(DispatcherPriority.Input, (Action)delegate
		{
			UpdateYarnFurniturePresence(Environment.TickCount64);
		});
		return true;
	}

	private bool StoreFurnitureYarn(long now)
	{
		if (!SaveYarnFurniture(YarnFurnitureMode.Stored))
		{
			return false;
		}
		_yarnMouthPickup = false;
		_yarnPlacementRequested = false;
		_yarnSessionSuspended = false;
		_yarnResumePoint = null;
		_yarnRestoreAfter = 0L;
		FinishYarnInvite(now, 30000);
		if (_play == Game.Ball || _play == Game.Caught)
		{
			StopPetPlay(now);
		}
		HideYarnStorageZone();
		return true;
	}

	private void MarkYarnMouth(int facing)
	{
		if (!SaveYarnFurniture(YarnFurnitureMode.Mouth))
		{
			_yarnFurniture = YarnFurnitureMode.Mouth;
		}
		_yarnMouthDirection = facing;
		_yarnPlacementRequested = false;
		_yarnSessionSuspended = false;
		_yarnResumePoint = null;
	}

	private void BeginMouthYarnDrag(long now)
	{
		if (!YarnCarryMouth)
		{
			MarkYarnMouth(_inviteFacingRight ? 1 : (-1));
		}
		StartPetPlay(Game.Ball);
		_yarnMouthPickup = true;
		_lastYarnTick = now;
	}

	private void FinishMouthYarnPickup(long now, System.Drawing.Point position, YarnFlight.Arena arena)
	{
		if (!_yarnMouthPickup || _yarn == null)
		{
			return;
		}
		_yarnMouthPickup = false;
		if (_yarn.BeginHeld(now, position.X, position.Y, arena))
		{
			if (!SaveYarnFurniture(YarnFurnitureMode.Ready))
			{
				_yarnFurniture = YarnFurnitureMode.Ready;
			}
			_yarnResumePoint = null;
			PaintYarnStorageZone(position);
		}
	}

	private void PreserveInterruptedYarn(long now)
	{
		if (_play == Game.Ball && YarnFurnitureReady)
		{
			if (_yarn != null)
			{
				_yarnSessionSuspended = true;
			}
			(_yarnResumePoint, _yarnRestoreAfter) = YarnFurnitureLifecycle.KeepLooseBall(_yarn, _yarnResumePoint, now);
		}
	}

	private bool YarnMouthBlocked()
	{
		if (base.IsVisible && !GameQuietActive && !ActivityAway && !NestActive && !BowlEatingActive && !_farmVisitPending && !_pondVisitPending && _desktopToyActive == null && !_dragging && _carryPose < 0 && _play == Game.None && !_playingBody && !(_state == "dizzy") && !_menu.IsOpen)
		{
			Window? sizeDialog = _sizeDialog;
			if (sizeDialog == null || !sizeDialog.IsVisible)
			{
				return _chatPanel?.IsVisible ?? false;
			}
		}
		return true;
	}

	private bool TryShowStandingMouth()
	{
		if (!YarnCarryMouth || _play != Game.None || _playingBody || _carryPose >= 0 || _dragging || GameQuietActive || ActivityAway || NestActive || BowlEatingActive || IsDailyActivityPlaying || _desktopToyActive != null)
		{
			return false;
		}
		return TryPaintMouthFrame();
	}

	private bool TryPaintMouthFrame()
	{
		if (!YarnCarryMouth)
		{
			return false;
		}
		bool wet = CareClock.State.Mood < 30;
		Frame?[] array = YarnInviteFrames(wet, _yarnMouthDirection > 0);
		if (array.Length != 0)
		{
			Frame? frame = array[^1];
			if (frame.HasValue)
			{
				Frame valueOrDefault = frame.GetValueOrDefault();
				if (_renderedFrame != valueOrDefault)
				{
					SetRenderedFrame(valueOrDefault);
				}
				return true;
			}
		}
		return false;
	}

	private void UpdateYarnFurniturePresence(long now)
	{
		if (WorkShiftOpen)
		{
			return;
		}
		if (base.IsVisible && !IsDailyActivityPlaying && !GameQuietActive && !ActivityAway && !NestActive && !_menu.IsOpen)
		{
			Window? sizeDialog = _sizeDialog;
			if (sizeDialog == null || !sizeDialog.IsVisible)
			{
				Window? chatPanel = _chatPanel;
				if ((chatPanel == null || !chatPanel.IsVisible) && !_dragging && _desktopToyActive == null)
				{
					bool physicalBlocked = _play != Game.None || _playingBody || BowlEatingActive || _farmVisitPending || _pondVisitPending || _carryPose >= 0 || _state == "dizzy" || System.Windows.Forms.Control.MouseButtons != MouseButtons.None;
					bool backgroundBusy = _thinkingToken != 0 || _submitGate.IsBusy || _chatterRun != null;
					if (!YarnFurnitureLifecycle.CanLaunch(_yarnFurniture, now, _yarnRestoreAfter, _yarnPlacementRequested || _yarnSessionSuspended, physicalBlocked, backgroundBusy))
					{
						return;
					}
					if (_yarnInvite.Active)
					{
						FinishYarnInvite(now, 0);
					}
					_yarnSessionSuspended = false;
					bool yarnPlacementRequested = _yarnPlacementRequested;
					if (yarnPlacementRequested)
					{
						_petClicks.Clear();
					}
					StartPetPlay(Game.Ball);
					if (!yarnPlacementRequested)
					{
						return;
					}
					UpdatePetPlay(_lastYarnTick = Environment.TickCount64);
					if (YarnFurnitureReady && _play == Game.Ball && _yarnBall != null)
					{
						_yarnPlacementRequested = false;
						nint handle = new WindowInteropHelper(_yarnBall).Handle;
						if (handle != IntPtr.Zero)
						{
							SetWindowPos(handle, new IntPtr(-1), 0, 0, 0, 0, 19u);
						}
					}
					return;
				}
			}
		}
		HideYarnStorageZone();
	}

	private void HideYarnStorageZone()
	{
		Window? yarnStorageZone = _yarnStorageZone;
		if (yarnStorageZone != null && yarnStorageZone.IsVisible)
		{
			_yarnStorageZone.Hide();
		}
		_yarnStorageBounds = System.Drawing.Rectangle.Empty;
		_yarnStorageDevice = null;
	}

	private void PaintYarnStorageZone(System.Drawing.Point pointer)
	{
		if (!GameQuietActive && !ActivityAway && !NestActive)
		{
			YarnFlight? yarn = _yarn;
			if (yarn != null && yarn.State == YarnFlight.Phase.Held)
			{
				if (_yarnStorageZone == null)
				{
					Grid grid = new Grid();
					BitmapSource value = DoulongFurnitureArt.YarnBasket.Value;
					if (value != null)
					{
						_yarnStorageImage = new System.Windows.Controls.Image
						{
							Source = value,
							Stretch = Stretch.Uniform,
							IsHitTestVisible = false,
							Margin = new Thickness(0.0, 4.0, 0.0, 2.0)
						};
						RenderOptions.SetBitmapScalingMode(_yarnStorageImage, BitmapScalingMode.HighQuality);
						grid.Children.Add(_yarnStorageImage);
					}
					BitmapSource bitmapSource = ((value == null) ? YarnFurnitureIcon() : null);
					if (bitmapSource != null)
					{
						grid.Children.Add(new System.Windows.Controls.Image
						{
							Source = bitmapSource,
							Width = 31.0,
							Height = 31.0,
							Opacity = 0.83,
							HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
							VerticalAlignment = VerticalAlignment.Top,
							Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
						});
					}
					if (value == null)
					{
						grid.Children.Add(new TextBlock
						{
							Text = "收纳毛球",
							HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
							VerticalAlignment = VerticalAlignment.Bottom,
							Margin = new Thickness(0.0, 0.0, 0.0, 7.0),
							FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
							FontWeight = FontWeights.SemiBold,
							FontSize = 13.0,
							Foreground = Tone(95, 65, 125)
						});
					}
					Border border = new Border
					{
						CornerRadius = new CornerRadius(17.0),
						BorderThickness = new Thickness((value == null) ? 2 : 0),
						BorderBrush = Tone(190, 147, 224),
						Padding = new Thickness((value == null) ? 2 : 0),
						Child = grid,
						Background = ((value == null) ? CandyBrush("Milk") : System.Windows.Media.Brushes.Transparent)
					};
					AutomationProperties.SetName(border, "收纳毛球");
					Window win = new Window
					{
						Owner = this,
						Title = "收纳毛球",
						Width = 130.0,
						Height = ((value == null) ? 67 : 91),
						WindowStyle = WindowStyle.None,
						ResizeMode = ResizeMode.NoResize,
						AllowsTransparency = true,
						Background = System.Windows.Media.Brushes.Transparent,
						ShowInTaskbar = false,
						ShowActivated = false,
						Focusable = false,
						Topmost = true,
						Left = -10000.0,
						Top = -10000.0,
						Content = border
					};
					win.SourceInitialized += delegate
					{
						nint handle2 = new WindowInteropHelper(win).Handle;
						PlaySetWindowLong(handle2, -20, PlayGetWindowLong(handle2, -20) | 0x80000A0);
					};
					_yarnStorageOutline = border;
					_yarnStorageZone = win;
					win.Closed += delegate
					{
						if (_yarnStorageZone == win)
						{
							_yarnStorageZone = null;
							_yarnStorageOutline = null;
							_yarnStorageImage = null;
						}
					};
				}
				Window yarnStorageZone = _yarnStorageZone;
				if (!yarnStorageZone.IsVisible)
				{
					yarnStorageZone.Show();
				}
				Screen screen = Screen.FromPoint(pointer);
				nint handle = new WindowInteropHelper(yarnStorageZone).Handle;
				DpiScale dpi = VisualTreeHelper.GetDpi(yarnStorageZone);
				System.Drawing.Rectangle rectangle = YarnStorageRegion.Place(screen.WorkingArea, (int)Math.Round(yarnStorageZone.Width * dpi.DpiScaleX), (int)Math.Round(yarnStorageZone.Height * dpi.DpiScaleY));
				if (rectangle != _yarnStorageBounds || _yarnStorageDevice != screen.DeviceName)
				{
					nint num = ((_yarnBall == null) ? IntPtr.Zero : new WindowInteropHelper(_yarnBall).Handle);
					SetWindowPos(handle, num, rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height, (num == IntPtr.Zero) ? 21u : 17u);
					_yarnStorageBounds = rectangle;
					_yarnStorageDevice = screen.DeviceName;
				}
				bool flag = YarnStorageRegion.Accept(rectangle, pointer, held: true);
				System.Windows.Controls.Image yarnStorageImage = _yarnStorageImage;
				if (yarnStorageImage != null)
				{
					if (flag && yarnStorageImage.Effect == null)
					{
						yarnStorageImage.Effect = new DropShadowEffect
						{
							Color = System.Windows.Media.Color.FromRgb(202, 141, 244),
							ShadowDepth = 0.0,
							BlurRadius = 14.0,
							Opacity = 0.95
						};
					}
					else if (!flag && yarnStorageImage.Effect != null)
					{
						yarnStorageImage.Effect = null;
					}
				}
				else
				{
					_yarnStorageOutline.BorderBrush = (flag ? Tone(158, 105, 203) : Tone(190, 147, 224));
					_yarnStorageOutline.Background = CandyBrush(flag ? "Peach" : "Milk");
				}
				return;
			}
		}
		HideYarnStorageZone();
	}

	private bool TryStoreReleasedBall(long now, System.Drawing.Point pointer)
	{
		Window? yarnStorageZone = _yarnStorageZone;
		if (yarnStorageZone != null && yarnStorageZone.IsVisible && Screen.FromPoint(pointer).DeviceName == _yarnStorageDevice)
		{
			System.Drawing.Rectangle yarnStorageBounds = _yarnStorageBounds;
			YarnFlight? yarn = _yarn;
			if (YarnStorageRegion.Accept(yarnStorageBounds, pointer, yarn != null && yarn.State == YarnFlight.Phase.Held))
			{
				return StoreFurnitureYarn(now);
			}
		}
		return false;
	}

	private bool ManualShiftReady()
	{
		if (base.IsVisible && !IsDailyActivityPlaying && !ActivityAway && !NestActive && !BowlEatingActive && !GameQuietActive && _state != "dizzy" && !_dragging && !_playingBody && _play == Game.None && _desktopToyActive == null && !_farmVisitPending && !_pondVisitPending && 0 == 0)
		{
			_ = _submitGate;
			if (0 == 0 && null == null && !_petClicks.IsPressed)
			{
				if (null == null || !((UIElement)null).IsVisible)
				{
					Window? sizeDialog = _sizeDialog;
					if (sizeDialog == null || !sizeDialog.IsVisible)
					{
						Window? foodCursorWindow = _foodCursorWindow;
						if (foodCursorWindow == null)
						{
							return true;
						}
						return !foodCursorWindow.IsVisible;
					}
				}
			}
		}
		return false;
	}

	internal bool VisitPlanAvailable()
	{
		if (WorkShiftOpen)
		{
			return false;
		}
		return GamePlanBridgeAvailable;
	}

	private static System.Drawing.Rectangle WorkThinkingHeadBounds(int left, int top, int right, int bottom)
	{
		return System.Drawing.Rectangle.FromLTRB(left + (right - left) * 48 / 100, top + (bottom - top) * 17 / 100, left + (right - left) * 73 / 100, top + (bottom - top) * 52 / 100);
	}

	private bool TryGetThinkingAnchorRect(out System.Drawing.Rectangle rectangle)
	{
		Window workShift = _workShift;
		if (workShift != null && workShift.IsVisible && GetWindowRect(new WindowInteropHelper(workShift).Handle, out var rect) && rect.Right > rect.Left && rect.Bottom > rect.Top)
		{
			rectangle = WorkThinkingHeadBounds(rect.Left, rect.Top, rect.Right, rect.Bottom);
			return true;
		}
		return TryGetPetRect(out rectangle);
	}

	private void PinReplyNearDisplayedPet(Window window, bool above)
	{
		if (!above && window == _chatPanel && RestoreUiWindowPosition(window, "chat"))
		{
			return;
		}
		nint handle = new WindowInteropHelper(window).Handle;
		if (handle == IntPtr.Zero || !GetWindowRect(handle, out var rect) || !TryGetReplyAnchorNativeRect(out var native))
		{
			return;
		}
		WorkArea area = AreaFor(System.Drawing.Rectangle.FromLTRB(native.Left, native.Top, native.Right, native.Bottom));
		int num = rect.Right - rect.Left;
		int num2 = rect.Bottom - rect.Top;
		int item = native.Left + (native.Right - native.Left - num) / 2;
		(int, int) tuple = (item, above ? (native.Top - num2 - 9) : (native.Bottom + 9));
		(int, int) tuple2 = (item, above ? (native.Bottom + 9) : (native.Top - num2 - 9));
		(int, int) tuple3 = RoamGeometry.Clamp(area, tuple.Item1, tuple.Item2, num, num2);
		if (tuple.Item2 < area.Top || tuple.Item2 + num2 > area.Bottom)
		{
			tuple3 = RoamGeometry.Clamp(area, tuple2.Item1, tuple2.Item2, num, num2);
		}
		if (above)
		{
			Window chatPanel = _chatPanel;
			if (chatPanel != null && chatPanel.IsVisible && GetWindowRect(new WindowInteropHelper(_chatPanel).Handle, out var rect2))
			{
				(int, int)[] obj = new(int, int)[4]
				{
					tuple3,
					(rect2.Left - num - 12, rect2.Bottom - num2),
					(rect2.Right + 12, rect2.Bottom - num2),
					(item, rect2.Top - num2 - 10)
				};
				int num3 = int.MaxValue;
				(int, int)[] array = obj;
				for (int i = 0; i < array.Length; i++)
				{
					(int, int) tuple4 = array[i];
					(int, int) tuple5 = RoamGeometry.Clamp(area, tuple4.Item1, tuple4.Item2, num, num2);
					int num4 = Math.Max(0, Math.Min(tuple5.Item1 + num, rect2.Right) - Math.Max(tuple5.Item1, rect2.Left)) * Math.Max(0, Math.Min(tuple5.Item2 + num2, rect2.Bottom) - Math.Max(tuple5.Item2, rect2.Top));
					if (num4 < num3)
					{
						num3 = num4;
						tuple3 = tuple5;
					}
					if (num3 == 0)
					{
						break;
					}
				}
			}
		}
		SetWindowPos(handle, IntPtr.Zero, tuple3.Item1, tuple3.Item2, 0, 0, 21u);
	}

	private bool TryGetReplyAnchorNativeRect(out Rect native)
	{
		native = default;
		if (TryGetThinkingAnchorRect(out var rectangle))
		{
			native.Left = rectangle.Left;
			native.Top = rectangle.Top;
			native.Right = rectangle.Right;
			native.Bottom = rectangle.Bottom;
			return true;
		}
		return false;
	}

	private void WorkReplyWindowMoved(object sender, EventArgs args)
	{
		QueueBubblePosition();
	}

	private void TrackWorkReplyWindow(Window panel)
	{
		panel.LocationChanged += WorkReplyWindowMoved;
		panel.Closed += WorkReplyWindowMoved;
	}

	private static Frame[] LoadSailorNestFrames()
	{
		try
		{
			using FileStream bitmapStream = File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", "Doulong-Nest-Sailor-Atlas.png"));
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			int num = bitmapFrame.PixelWidth / 4;
			int num2 = bitmapFrame.PixelHeight / 2;
			if (num < 80 || num2 < 80 || num > 1350 || num2 > 1350 || bitmapFrame.PixelWidth % 4 != 0 || bitmapFrame.PixelHeight % 2 != 0)
			{
				return null;
			}
			int num3 = AlphaBottom(new CroppedBitmap(bitmapFrame, new Int32Rect(0, 0, num, num2)));
			if ((double)num3 < (double)num2 * 0.45)
			{
				return null;
			}
			double num4 = Math.Min(190.0 / (double)num, 203.0 / (double)num3);
			Frame[] array = new Frame[8];
			for (int i = 0; i < 8; i++)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(i % 4 * num, i / 4 * num2, num, num2));
				if ((double)AlphaBottom(croppedBitmap) < (double)num2 * 0.45)
				{
					return null;
				}
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					drawingContext.DrawImage(croppedBitmap, new System.Windows.Rect((192.0 - (double)num * num4) / 2.0, 203.0 - (double)num3 * num4, (double)num * num4, (double)num2 * num4));
				}
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
				renderTargetBitmap.Render(drawingVisual);
				renderTargetBitmap.Freeze();
				array[i] = new Frame(renderTargetBitmap, 100, 203);
			}
			return array;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private static Frame[] LoadSailorHatOnlyNestFrames()
	{
		try
		{
			using FileStream bitmapStream = File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Art", "interactions", "Doulong-Nest-SailorHatOnly-Atlas.png"));
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			int num = bitmapFrame.PixelWidth / 4;
			int num2 = bitmapFrame.PixelHeight / 2;
			if (num < 80 || num2 < 80 || num > 1350 || num2 > 1350 || bitmapFrame.PixelWidth % 4 != 0 || bitmapFrame.PixelHeight % 2 != 0)
			{
				return null;
			}
			int num3 = AlphaBottom(new CroppedBitmap(bitmapFrame, new Int32Rect(0, 0, num, num2)));
			if ((double)num3 < (double)num2 * 0.45)
			{
				return null;
			}
			double num4 = Math.Min(190.0 / (double)num, 203.0 / (double)num3);
			Frame[] array = new Frame[8];
			for (int i = 0; i < 8; i++)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(i % 4 * num, i / 4 * num2, num, num2));
				if ((double)AlphaBottom(croppedBitmap) < (double)num2 * 0.45)
				{
					return null;
				}
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					drawingContext.DrawImage(croppedBitmap, new System.Windows.Rect((192.0 - (double)num * num4) / 2.0, 203.0 - (double)num3 * num4, (double)num * num4, (double)num2 * num4));
				}
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
				renderTargetBitmap.Render(drawingVisual);
				renderTargetBitmap.Freeze();
				array[i] = new Frame(renderTargetBitmap, 100, 203);
			}
			return array;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private BitmapSource ResolvePondOutfitFrame(BitmapSource original)
	{
		return Doulong03.Visual.Resolve(this, original, FarmCore().Wardrobe.Head, FarmCore().Wardrobe.Body) ?? original;
	}

	private BitmapSource DressSceneTravel(BitmapSource P_0)
	{
		bool? face = default(bool?);
		return DressPortrait(P_0, face);
	}

	private string ManualTravelConflict()
	{
		if (_friendVisitAway) return "豆龙去好友桌面串门了，等它回来再出发吧。";
		if (TravelActive)
		{
			return "豆龙已经在旅行了，等她回来再出发吧。";
		}
		if (FarmAway)
		{
			return "豆龙正在农场忙，等她回来再出发吧。";
		}
		if (PondAway)
		{
			return "豆龙正在鱼塘钓鱼，等她回来再出发吧。";
		}
		if (WorkShiftOpen)
		{
			return "豆龙正在上班，先下班再出发吧。";
		}
		if (IsDailyActivityPlaying)
		{
			return "豆龙正在做日常活动，结束后再出发吧。";
		}
		if (_desktopToyActive != null)
		{
			return "豆龙正在玩家具，等她玩完再出发吧。";
		}
		if (NestActive)
		{
			return "豆龙正在小窝休息，醒了再出发吧。";
		}
		if (BowlEatingActive)
		{
			return "豆龙正在吃饭，等她吃完再出发吧。";
		}
		if (_dragging)
		{
			return "先把豆龙放下来，再出发吧。";
		}
		if (_play != Game.None)
		{
			return "豆龙正在玩耍，结束后再出发吧。";
		}
		if (_playingBody)
		{
			return "豆龙正在做交互动作，等她做完再出发吧。";
		}
		return null;
	}

	private static double WardrobeShelfLimit(double usableDips)
	{
		return Math.Clamp(usableDips - 285.0, 90.0, 207.0);
	}

	private static ScrollViewer WrapWardrobeShelf(FrameworkElement shelf, Window owner)
	{
		double usableDips;
		if (owner != null)
		{
			Screen screen = ReplyWindowScreen(owner);
			if (screen != null)
			{
				System.Drawing.Rectangle workingArea = screen.WorkingArea;
				DpiScale dpi = VisualTreeHelper.GetDpi(owner);
				usableDips = (double)workingArea.Height / dpi.DpiScaleY;
				goto IL_005c;
			}
		}
		usableDips = SystemParameters.WorkArea.Height;
		goto IL_005c;
		IL_005c:
		ScrollViewer scrollViewer = WarehouseScroller(shelf, WardrobeShelfLimit(usableDips));
		scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		AutomationProperties.SetName(scrollViewer, "衣柜套装列表");
		return scrollViewer;
	}

	private static ScrollViewer WrapGrowingShelf(FrameworkElement shelf, Window owner, string accessName, double limit)
	{
		ScrollViewer scrollViewer = WrapWardrobeShelf(shelf, owner);
		scrollViewer.MaxHeight = Math.Min(scrollViewer.MaxHeight, limit);
		AutomationProperties.SetName(scrollViewer, accessName);
		return scrollViewer;
	}

	internal static bool CheckDotSubscriptionHintBubble()
	{
		var pet = new PetWindow(shopSmoke: true)
		{
			Width = 80, Height = 80, Left = -9000, Top = -9000, ShowInTaskbar = false,
			ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual
		};
		var pixel = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Pbgra32, null, new byte[4], 4);
		pet._strips["idle"] = new[] { new Frame(pixel, 1, 1) };
		pet.Show();
		try
		{
			pet.ShowDotSubscriptionHint("订阅步骤一（测试）");
			if (pet._bubble is not { IsVisible: true } || pet._visibleReplies.Count != 1
				|| pet._dotSubscriptionHint is not { } first) return false;
			pet.ShowDotSubscriptionHint("订阅步骤二（测试）");
			if (pet._visibleReplies.Count != 1 || pet._dotSubscriptionHint is not { } second
				|| ReferenceEquals(first, second) || !pet.ArchiveVisibleReply(second, refresh: false)
				|| pet._dotSubscriptionHint is not null || pet._visibleReplies.Count != 0) return false;
			pet.ShowDotSubscriptionHint("订阅步骤三（测试）");
			pet.ShowDotSubscriptionHint(null);
			return pet._dotSubscriptionHint is null && pet._visibleReplies.Count == 0 && pet._bubble is null;
		}
		finally { pet.Close(); }
	}

	private void ShowDotSubscriptionHint(string? message)
	{
		Border? previous = _dotSubscriptionHint;
		if (!string.IsNullOrWhiteSpace(message))
			AppendPersistentBubble(message, setupHint: true);
		if (previous is not null) DismissVisibleReply(previous);
	}

	private void OpenDotIntegrationHelp()
	{
		if (_dotIntegrationHelp is { } existing)
		{
			if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
			existing.Activate();
			return;
		}
		var help = DotSubscriptionSetup.BuildHelp(this);
		_dotIntegrationHelp = help;
		help.Closed += (_, _) => _dotIntegrationHelp = null;
		help.Show();
	}

	internal void OpenDotSubscriptionGuide()
	{
		if (_dotSubscriptionWindow is { } existing)
		{
			if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
			existing.Activate();
			return;
		}
		var guide = DotSubscriptionSetup.Build(this, ShowDotSubscriptionHint);
		_dotSubscriptionWindow = guide;
		guide.Closed += (_, _) => _dotSubscriptionWindow = null;
		guide.Show();
	}

	private void ShowLocalDotPilotBubble(string message)
	{
		AppendPersistentBubble(message);
	}

	private bool TryAbortTravel(Guid expectedId, out string status)
	{
		DoulongFarmCore doulongFarmCore = FarmCore();
		TravelSave travel = doulongFarmCore.State.Travel;
		if ((object)travel != null)
		{
			TravelTicket active = travel.Active;
			if ((object)active != null && active.Id == expectedId && !(active.DueUtc <= DateTimeOffset.UtcNow))
			{
				if (doulongFarmCore.SaveTravel(new TravelSave(null, travel.Visits, travel.Pending, travel.Latest, travel.Packed), 0))
				{
					_travelAbortClickUntil = Environment.TickCount64 + 1250;
					UpdateTravelPresence(Environment.TickCount64);
					DiscardAbortedTravelPrep(expectedId);
					_farmRefresh?.Invoke();
					_wardrobeRefresh?.Invoke();
					status = "豆龙回来了。此次旅行已中止。";
					return true;
				}
				status = "暂时无法保存返程，请再试一次。";
				return false;
			}
		}
		status = "这趟旅行已经结束。";
		return false;
	}

	private void DiscardAbortedTravelPrep(Guid id)
	{
		try
		{
			DirectoryInfo directoryInfo = OpenTravelMediaFolder(TravelPhotoPrepOutbox, create: false);
			if (directoryInfo != null)
			{
				Guid guid = TravelPhotoEnvelope.PrepId(id);
				string text = System.IO.Path.Combine(directoryInfo.FullName, guid.ToString("N"));
				TryRemoveTravelMediaFile(text + ".json");
				TryRemoveTravelMediaFile(text + ".sent");
				TryRemoveTravelMediaFile(text + ".cloud-done");
			}
			directoryInfo = OpenTravelMediaFolder(TravelPhotoOutbox, create: false);
			if (directoryInfo != null)
			{
				Guid guid = id;
				string text = System.IO.Path.Combine(directoryInfo.FullName, guid.ToString("N"));
				TryRemoveTravelMediaFile(text + ".advance.ready");
				TryRemoveTravelMediaFile(text + ".advance.png");
				TryRemoveTravelMediaFile(text + ".cloud-prepared");
			}
		}
		catch (IOException)
		{
		}
	}
}
