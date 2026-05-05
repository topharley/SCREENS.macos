using Foundation;
using ObjCRuntime;
using UIKit;

namespace Screens.Maui;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	private static readonly Selector PerformNativeCaptureSelector = new("performNativeCapture:");
	private static readonly Selector PerformNativeSaveSelector = new("performNativeSave:");
	private static readonly Selector PerformNativeCopySelector = new("performNativeCopy:");

	protected override MauiApp CreateMauiApp()
	{
		return MauiProgram.CreateMauiApp();
	}

	public override void BuildMenu(IUIMenuBuilder builder)
	{
		base.BuildMenu(builder);

		if (!builder.System.Equals(UIMenuSystem.MainSystem))
		{
			return;
		}

		var fileMenuIdentifier = UIMenuIdentifier.File.GetConstant()?.ToString();
		var editMenuIdentifier = UIMenuIdentifier.Edit.GetConstant()?.ToString();
		if (string.IsNullOrEmpty(fileMenuIdentifier) || string.IsNullOrEmpty(editMenuIdentifier))
		{
			return;
		}

		builder.ReplaceChildrenOfMenu(
			fileMenuIdentifier,
			_ =>
			[
				CreateMenuCommand("Capture Area", "N", UIKeyModifierFlags.Command, PerformNativeCaptureSelector),
				CreateMenuCommand("Save", "S", UIKeyModifierFlags.Command, PerformNativeSaveSelector)
			]);

		builder.ReplaceChildrenOfMenu(
			editMenuIdentifier,
			_ =>
			[
				CreateMenuCommand("Copy", "C", UIKeyModifierFlags.Command, PerformNativeCopySelector)
			]);
	}

	private static UIKeyCommand CreateMenuCommand(string title, string input, UIKeyModifierFlags modifierFlags, Selector action)
	{
		var command = UIKeyCommand.Create(new NSString(input), modifierFlags, action);
		command.Title = title;
		return command;
	}

	[Export("performNativeCapture:")]
	private void PerformNativeCapture(NSObject? sender)
	{
		var page = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page as MainPage;
		if (page is null)
		{
			return;
		}

		MainThread.BeginInvokeOnMainThread(async () => await page.ExecuteCaptureAsync());
	}

	[Export("performNativeSave:")]
	private void PerformNativeSave(NSObject? sender)
	{
		var page = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page as MainPage;
		if (page is null)
		{
			return;
		}

		MainThread.BeginInvokeOnMainThread(async () => await page.ExecuteSaveAsync());
	}

	[Export("performNativeCopy:")]
	private void PerformNativeCopy(NSObject? sender)
	{
		var page = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page as MainPage;
		if (page is null)
		{
			return;
		}

		MainThread.BeginInvokeOnMainThread(async () => await page.ExecuteCopyAsync());
	}
}
