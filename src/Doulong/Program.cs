using System;
using System.IO;
using System.Windows;

namespace Doulong;

internal static class Program
{
	[STAThread]
	public static void Main(string[] args)
	{
		if (args is ["--chatgpt-banner-lease", var pid, var ticks]) { Environment.ExitCode = ChatGptBanners.Guard(pid, ticks); return; }
		if (args is ["--check-friend-visit"])
		{
			var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
			app.Dispatcher.InvokeAsync(async()=>{
				try{int result=PetWindow.CheckFriendVisitPanel();if(result==0)await FriendVisit.DirectTest.Run();app.Shutdown(result);}
				catch(Exception e){File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"friend-visit-check.txt"),e.ToString());app.Shutdown(74);}
			});
			Environment.ExitCode=app.Run();
			return;
		}
		if (args is ["--check-chatgpt-banners"]) { Environment.ExitCode = ChatGptBanners.Check(); return; }
		if (args is ["--check-community-integration"]) { Environment.ExitCode = PetWindow.CheckCommunityIntegration(); return; }
		if (args is ["--check-dot-subscription-setup"]) { Environment.ExitCode = DotSubscriptionSetup.CheckUi(); return; }
		if (args is ["--check-desktop-memos"])
		{
			string temp = Path.Combine(Path.GetTempPath(), "Doulong-DesktopMemo-Test-" + Guid.NewGuid().ToString("N"));
			try { Environment.ExitCode = DesktopMemoPanel.Verify(temp); }
			finally
			{
				foreach (string file in new[] { "synthetic-memos.json", "memo-desktop.v1.json", "memo-panel-preview.png" })
					File.Delete(Path.Combine(temp, file));
				if (Directory.Exists(temp)) Directory.Delete(temp);
			}
			return;
		}
		if (args.Length == 1 && args[0] == "--check-interaction-art")
		{
			Environment.ExitCode = PetWindow.CheckPlayArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-body-art")
		{
			Environment.ExitCode = PetWindow.CheckNewBodyArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-carry-art")
		{
			Environment.ExitCode = PetWindow.CheckCarryArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-thinking-art")
		{
			Environment.ExitCode = PetWindow.CheckThinkingArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-lens")
		{
			Environment.ExitCode = PetWindow.CheckLensArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-notebook-store")
		{
			string text = Path.Combine(Path.GetTempPath(), "Doulong-Notebook-Test-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(text);
			try
			{
				Environment.ExitCode = PetWindow.CheckBookReminderStore(text);
				return;
			}
			finally
			{
				File.Delete(Path.Combine(text, "reminder-smoke.json"));
				Directory.Delete(text, recursive: false);
			}
		}
		if (args.Length == 1 && args[0] == "--check-nest")
		{
			Environment.ExitCode = PetWindow.CheckNestLogic();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-chores")
		{
			Environment.ExitCode = PetWindow.CheckChores();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-care")
		{
			Environment.ExitCode = PetWindow.CheckCare();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-yarn-invite-art")
		{
			Environment.ExitCode = PetWindow.CheckYarnInviteArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-bowl-art")
		{
			Environment.ExitCode = PetWindow.CheckBowlAssets();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-region-thinking")
		{
			Environment.ExitCode = PetWindow.CheckRegionThinking();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-toolbar-care")
		{
			Environment.ExitCode = PetWindow.CheckToolbarCare();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-sad-activity")
		{
			Environment.ExitCode = PetWindow.CheckSadActivity();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-pond-scheduling")
		{
			Environment.ExitCode = PetWindow.CheckPondSchedule();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-travel-status-sign")
		{
			Environment.ExitCode = PetWindow.CheckTravelStatusAndSign();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-daily-desktop-scene")
		{
			Environment.ExitCode = PetWindow.CheckDailyDesktopScene();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-daily-completion-events")
		{
			Environment.ExitCode = PetWindow.CheckDailyCompletionEvents();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-travel-album")
		{
			Environment.ExitCode = PetWindow.CheckTravelAlbumArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-bonus-games")
		{
			Environment.ExitCode = PetWindow.CheckBonusGames();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-plain-pond-water")
		{
			Environment.ExitCode = PetWindow.CheckPlainPondWater();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-scene-nav")
		{
			Environment.ExitCode = PetWindow.CheckSceneNav();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-work-shift")
		{
			Environment.ExitCode = PetWindow.CheckWorkShift();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-map-shop-routes")
		{
			Environment.ExitCode = PetWindow.CheckMapShopRoutes();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-game-map-reuse")
		{
			Environment.ExitCode = PetWindow.CheckGameMapReuse();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-game-map-latency")
		{
			Environment.ExitCode = PetWindow.CheckGameMapLatency();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-game-map-art")
		{
			Environment.ExitCode = PetWindow.CheckGameMapArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-crop-produce")
		{
			Environment.ExitCode = PetWindow.CheckCropProduce();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-travel-outfit")
		{
			Environment.ExitCode = DoulongFarmCore.CheckTravelOutfit();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-travel-advance")
		{
			Environment.ExitCode = PetWindow.CheckTravelAdvance();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-auto-supply-shop")
		{
			int num = DoulongFarmCore.CheckAutoSupplyShop();
			Environment.ExitCode = ((num == 0) ? PetWindow.CheckAutoSupplyUi() : num);
			return;
		}
		if (args.Length == 1 && args[0] == "--check-shop-icons")
		{
			Environment.ExitCode = PetWindow.CheckShopIcons();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-warehouse-scroll")
		{
			Environment.ExitCode = PetWindow.CheckWarehouseScroll();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-feeder-dock")
		{
			Environment.ExitCode = FeederBowlDock.CheckDock();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-yarn-furniture-recovery")
		{
			Environment.ExitCode = YarnFurnitureLifecycle.CheckRecovery();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-desktop-fixture-stack")
		{
			Environment.ExitCode = PetWindow.CheckDesktopFixtureStack();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-swing-depth")
		{
			Environment.ExitCode = PetWindow.CheckSwingDepthLayer();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-desktop-toy-routing")
		{
			Environment.ExitCode = PetWindow.CheckDesktopToyRouting();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-swing-input")
		{
			Environment.ExitCode = PetWindow.CheckSwingInput();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-seesaw-input")
		{
			Environment.ExitCode = PetWindow.CheckSeesawInput();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-daily-activity-art")
		{
			Environment.ExitCode = PetWindow.CheckDailyActivityArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-furniture-ride-art")
		{
			Environment.ExitCode = PetWindow.CheckFurnitureRideArt();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-painted-furniture")
		{
			Environment.ExitCode = PetWindow.CheckPaintedFurniture();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-toy-wallet")
		{
			Environment.ExitCode = DoulongFarmCore.CheckToyShopWallet();
			return;
		}
		if (args.Length == 1 && args[0] == "--check-added-travel")
		{
			Environment.ExitCode = TravelJournal.CheckAddedTravel();
			return;
		}
		Application application = new Application();
		application.ShutdownMode = ShutdownMode.OnMainWindowClose;
		var pet = new PetWindow
		{
			StartWithManualGlance = (args.Length == 1 && args[0] == "--test-creative-glance"),
			TestNotebookDelivery = (args.Length == 1 && args[0] == "--test-notebook-delivery"),
			StartFarmProbe = (args.Length == 1 && args[0] == "--test-farm-visit")
		};
		if (args is ["--open-dot-subscription"])
			application.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(pet.OpenDotSubscriptionGuide));
		application.Run(pet);
	}
}
