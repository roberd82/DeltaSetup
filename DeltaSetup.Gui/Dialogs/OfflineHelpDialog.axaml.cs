using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using DeltaSetup.Core;
using DeltaSetup.Shared;

namespace DeltaSetup.Gui.Dialogs;

public partial class OfflineHelpDialog : Window {
    public OfflineHelpDialog() {
        InitializeComponent();

        Title = Strings.OfflineHelpTitle;
        IntroText.Text = Strings.OfflineHelpIntro;
        FolderText.Text = InstallEnvironment.IsTranslocated
            ? Strings.Translocated
            : InstallEnvironment.FindOfflineFolder();
        OkButton.Content = Strings.Ok;
        LinkPreviewText.TextTrimming = TextTrimming.PathSegmentEllipsis;

        // The addresses come from Sources and Platforms, so they only need changing there.
        AddFile(Strings.OfflineHelpLang, Sources.Lang.FileName, Sources.Lang.Url);
        AddFile(Strings.OfflineHelpScripts, Sources.Scripts.FileName, Sources.Scripts.Url);
        AddFile(Strings.OfflineHelpBorders, Sources.Borders.FileName, Sources.Borders.Url);

        foreach (var platform in Platforms.EnabledPlatforms) {
            for (var i = 0; i < platform.OverrideUrls.Count; i++) {
                var url = platform.OverrideUrls[i];
                var description = Strings.OfflineHelpOverride(
                    Strings.PlatformName(platform.Kind), Sources.Override(i, url).FileName);
                AddFile(description, url[(url.LastIndexOf('/') + 1)..], url);
            }
        }

        if (Platforms.EnabledPlatforms.Contains(Platforms.Android))
            AddFile(Strings.OfflineHelpApktool, PatcherFiles.ApktoolFileName, Strings.OfflineHelpApktoolUrl);
    }

    public static Task ShowAsync(Window owner) {
        var dialog = new OfflineHelpDialog { Icon = owner.Icon };
        return dialog.ShowDialog(owner);
    }

    // One "filename: description" entry, wrapping like an ordinary paragraph.
    private void AddFile(string description, string fileName, string url) {
        var link = new HyperlinkButton {
            Content = fileName,
            NavigateUri = new Uri(url),
            Padding = new Thickness(0),
            MinWidth = 0,
            MinHeight = 0,
            BorderThickness = new Thickness(0),
            ContextMenu = new ContextMenu {
                ItemsSource = new[] {
                    CopyItem(Strings.CopyLinkAddress, url),
                    CopyItem(Strings.CopyText, fileName)
                },
                Padding = new Thickness(2)
            }
        };
        link.PointerEntered += (_, _) => {
            LinkPreviewText.Text = url;
            LinkPreview.IsVisible = true;
        };
        link.PointerExited += (_, _) => LinkPreview.IsVisible = false;

        // The link stays an ordinary control. Laying out the description word by word after it
        // makes the entry wrap like a paragraph.
        var start = new StackPanel { Orientation = Orientation.Horizontal };
        start.Children.Add(link);
        start.Children.Add(new TextBlock { Text = ":" });

        var entry = new WrapPanel { ItemSpacing = 3 };
        entry.Children.Add(start);

        foreach (var word in description.Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
            entry.Children.Add(new TextBlock { Text = word });
        }

        FilePanel.Children.Add(entry);
    }

    private MenuItem CopyItem(string header, string value) {
        var item = new MenuItem { Header = header };
        item.Click += async (_, _) => await Errors.RunAsync(async () => {
            if (Clipboard is { } clipboard) {
                await clipboard.SetTextAsync(value);
            }
        });
        return item;
    }

    private void OnOk(object? sender, RoutedEventArgs e) => Close();
}
