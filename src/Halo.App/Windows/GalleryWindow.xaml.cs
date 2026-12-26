using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Halo.App.Windows;

/// <summary>
/// A hidden debug window (opened with <c>--gallery</c>) that shows every colour
/// token, font, icon and control style so the theme (H-07) can be checked by eye
/// against PRD section 5 and Appendix A. It is not part of the shipping UI.
/// </summary>
public partial class GalleryWindow : Window
{
    // (label, token key) pairs. Order roughly follows the PRD 5 colour table.
    private static readonly (string Label, string Key)[] Colors =
    {
        ("Navy", "NavyBrush"),
        ("Ink", "InkBrush"),
        ("Accent", "AccentBrush"),
        ("Text", "TextBrush"),
        ("Muted text", "MutedTextBrush"),
        ("Wheel plate", "WheelPlateBrush"),
        ("Slot fill", "SlotFillBrush"),
        ("Slot border", "SlotBorderBrush"),
        ("Slot selected", "SlotSelectedFillBrush"),
        ("Panel glass", "PanelGlassBrush"),
        ("Panel border", "PanelBorderBrush"),
        ("Panel highlight", "PanelHighlightBrush"),
        ("Glass fallback", "GlassFallbackBrush"),
        ("Tooltip bg", "TooltipBackBrush"),
        ("Tooltip border", "TooltipBorderBrush"),
        ("Pill bg", "PillBackBrush"),
        ("Pill text", "PillTextBrush"),
        ("Pill border", "PillBorderBrush"),
        ("Field bg", "FieldBackBrush"),
        ("Field border", "FieldBorderBrush"),
        ("Chip bg", "ChipBackBrush"),
        ("Chip border", "ChipBorderBrush"),
        ("Chip selected", "ChipSelectedBackBrush"),
        ("Row bg", "RowBackBrush"),
        ("Row border", "RowBorderBrush"),
        ("Outline", "OutlineBorderBrush"),
        ("Link", "TileLinkBrush"),
        ("Link tint", "TileLinkTintBrush"),
        ("Text tile", "TileTextBrush"),
        ("Text tint", "TileTextTintBrush"),
        ("Code", "TileCodeBrush"),
        ("Code tint", "TileCodeTintBrush"),
        ("Layer 1", "Layer1Brush"),
        ("Layer 2", "Layer2Brush"),
        ("Layer 3", "Layer3Brush"),
        ("Layer 4", "Layer4Brush"),
        ("Rank 1", "Rank1Brush"),
        ("Rank 2", "Rank2Brush"),
        ("Rank 3", "Rank3Brush"),
        ("Rank 4", "Rank4Brush"),
        ("Rank others", "RankOtherBrush"),
        ("Focus ring", "FocusRingBrush"),
        ("Ring track", "FocusRingTrackBrush"),
        ("Focus inner", "FocusInnerBrush"),
        ("Progress", "ProgressGradientBrush"),
    };

    // (label, icon key, filled) — filled icons are drawn with a fill, not a stroke.
    private static readonly (string Label, string Key, bool Filled)[] Icons =
    {
        ("Focus", "IconFocus", false),
        ("To-do", "IconTodo", false),
        ("Clipboard", "IconClipboard", false),
        ("Sounds", "IconSounds", false),
        ("Wellbeing", "IconWellbeing", false),
        ("Close", "IconClose", false),
        ("Plus", "IconPlus", false),
        ("Pin", "IconPin", false),
        ("Play", "IconPlay", true),
        ("Pause", "IconPause", true),
        ("Volume", "IconVolume", false),
        ("Delete", "IconDelete", false),
        ("Tick", "IconTick", false),
        ("Waves", "IconWaves", false),
        ("Wind", "IconWind", false),
        ("Leaf", "IconLeaf", false),
        ("Drop", "IconDrop", false),
        ("Thunder", "IconThunder", false),
        ("Umbrella", "IconUmbrella", false),
        ("Bird", "IconBird", false),
        ("Campfire", "IconCampfire", false),
        ("Owl", "IconOwl", false),
    };

    public GalleryWindow()
    {
        InitializeComponent();
        BuildColors();
        BuildIcons();

        // Make sure the debug window comes up visible and in front, even when
        // launched from a background console (which can minimise a new GUI).
        Loaded += (_, _) =>
        {
            WindowState = WindowState.Normal;
            Activate();
        };
    }

    private void BuildColors()
    {
        // A faint two-tone backdrop so translucent and white tokens are visible.
        var backdrop = new LinearGradientBrush(
            Color.FromRgb(0x16, 0x1C, 0x38), Color.FromRgb(0x8A, 0x90, 0xB0), 0);

        foreach (var (label, key) in Colors)
        {
            if (FindResource(key) is not Brush brush)
            {
                continue;
            }

            var swatch = new Grid { Height = 56 };
            swatch.Children.Add(new Border
            {
                Background = backdrop,
                CornerRadius = new CornerRadius(8),
            });
            swatch.Children.Add(new Border
            {
                Background = brush,
                CornerRadius = new CornerRadius(8),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)),
                BorderThickness = new Thickness(1),
            });

            var panel = new StackPanel
            {
                Width = 168,
                Margin = new Thickness(0, 0, 12, 12),
            };
            panel.Children.Add(swatch);
            panel.Children.Add(Text(label, "BodyText", new Thickness(2, 6, 0, 0)));
            panel.Children.Add(Text(key, "MetaText", new Thickness(2, 0, 0, 0)));
            ColorPanel.Children.Add(panel);
        }
    }

    private void BuildIcons()
    {
        var white = Brushes.White;

        foreach (var (label, key, filled) in Icons)
        {
            if (FindResource(key) is not Geometry geom)
            {
                continue;
            }

            var path = new Path { Data = geom };
            if (filled)
            {
                path.Fill = white;
            }
            else
            {
                path.Stroke = white;
                path.StrokeThickness = 1.6;
                path.StrokeStartLineCap = PenLineCap.Round;
                path.StrokeEndLineCap = PenLineCap.Round;
                path.StrokeLineJoin = PenLineJoin.Round;
            }

            var box = new Viewbox
            {
                Width = 40,
                Height = 40,
                Stretch = Stretch.Uniform,
                Child = path,
            };

            var panel = new StackPanel
            {
                Width = 96,
                Margin = new Thickness(0, 0, 8, 16),
            };
            var tile = new Border
            {
                Height = 64,
                CornerRadius = new CornerRadius(14),
                Background = (Brush)FindResource("SlotFillBrush"),
                BorderBrush = (Brush)FindResource("SlotBorderBrush"),
                BorderThickness = new Thickness(1),
                Child = box,
            };
            panel.Children.Add(tile);
            var caption = Text(label, "MetaText", new Thickness(0, 6, 0, 0));
            caption.HorizontalAlignment = HorizontalAlignment.Center;
            panel.Children.Add(caption);
            IconPanel.Children.Add(panel);
        }
    }

    private TextBlock Text(string text, string styleKey, Thickness margin)
    {
        return new TextBlock
        {
            Text = text,
            Style = (Style)FindResource(styleKey),
            Margin = margin,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
    }
}
