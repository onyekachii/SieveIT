using Microsoft.Maui.Handlers;

namespace SeiveIT.Controls
{
    public static class FlatInputs
    {
        public static void Apply()
        {
#if IOS || MACCATALYST
            EntryHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
            {
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                if (OperatingSystem.IsIOSVersionAtLeast(15) || OperatingSystem.IsMacCatalystVersionAtLeast(15))
                    handler.PlatformView.FocusEffect = null;
            });
            EntryHandler.Mapper.AppendToMapping(nameof(IEntry.Keyboard), (handler, view) =>
            {
                if (view is SignedEntry)
                    handler.PlatformView.KeyboardType = UIKit.UIKeyboardType.NumbersAndPunctuation;
            });
#endif
#if IOS || MACCATALYST
            PickerHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None);
#endif
#if IOS && !MACCATALYST
            DatePickerHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None);
#endif
#if ANDROID
            var clear = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
            EntryHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BackgroundTintList = clear);
            EditorHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BackgroundTintList = clear);
            DatePickerHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BackgroundTintList = clear);
            PickerHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BackgroundTintList = clear);
#endif
#if WINDOWS
            EntryHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0));
            EditorHandler.Mapper.AppendToMapping(nameof(FlatInputs), (handler, _) =>
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0));
#endif
        }
    }
}
