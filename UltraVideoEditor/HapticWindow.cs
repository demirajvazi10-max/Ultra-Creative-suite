using System.Windows;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — Tools → Feel the montage: switch it on, choose what is felt (cuts, beats, markers,
    /// loudness) and how strongly, and try it with the Test button. Says whether a game
    /// controller was found.
    /// </summary>
    public class HapticWindow : Window
    {
        private static string L(string k) => UiKit.L(k);

        /// <summary>Whether the user wants it on after OK.</summary>
        public bool TurnOn { get; private set; }

        public HapticWindow(Window owner, bool isOn, Action test)
        {
            Owner = owner;
            Title = L("hap_title");
            Width = 560;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");
            var s = UserSettings.Current;
            TurnOn = isOn;
            var before = (s.HapticCuts, s.HapticBeats, s.HapticMarkers, s.HapticLoudness, s.HapticStrength);
            Closing += (_, _) =>
            {
                if (DialogResult == true) return;   // Cancel: put back what Test may have changed
                (s.HapticCuts, s.HapticBeats, s.HapticMarkers, s.HapticLoudness, s.HapticStrength) = before;
            };

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(UiKit.Text(L("hap_intro")));
            var status = UiKit.Status();
            panel.Children.Add(status);

            var on = UiKit.Check(L("hap_chk_on"), isOn);
            var cuts = UiKit.Check(L("hap_chk_cuts"), s.HapticCuts);
            var beats = UiKit.Check(L("hap_chk_beats"), s.HapticBeats);
            var marks = UiKit.Check(L("hap_chk_markers"), s.HapticMarkers);
            var loud = UiKit.Check(L("hap_chk_loud"), s.HapticLoudness);
            foreach (var c in new[] { on, cuts, beats, marks, loud }) panel.Children.Add(c);

            var strength = UiKit.Slider(10, 100, Math.Clamp(s.HapticStrength, 10, 100), 10);
            panel.Children.Add(UiKit.Labelled(L("hap_lbl_strength"), strength));

            var buttons = new WControls.WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            var testBtn = UiKit.Btn(L("hap_btn_test"));
            var ok = UiKit.Btn(L("hap_btn_ok"));
            var cancel = UiKit.Btn(L("ppc_btn_cancel"));
            ok.IsDefault = true; cancel.IsCancel = true;
            buttons.Children.Add(testBtn); buttons.Children.Add(ok); buttons.Children.Add(cancel);
            panel.Children.Add(buttons);
            Content = panel;

            void Apply()
            {
                s.HapticCuts = cuts.IsChecked == true;
                s.HapticBeats = beats.IsChecked == true;
                s.HapticMarkers = marks.IsChecked == true;
                s.HapticLoudness = loud.IsChecked == true;
                s.HapticStrength = (int)strength.Value;
            }
            testBtn.Click += (_, _) =>
            {
                Apply();
                UiKit.Announce(status, GamepadRumble.Find() ? L("hap_testing") : L("hap_no_controller"));
                test();
            };
            ok.Click += (_, _) => { Apply(); TurnOn = on.IsChecked == true; DialogResult = true; };
            Loaded += (_, _) =>
            {
                UiKit.Announce(status, GamepadRumble.Find() ? L("hap_found") : L("hap_no_controller"));
                on.Focus();
            };
        }
    }
}
