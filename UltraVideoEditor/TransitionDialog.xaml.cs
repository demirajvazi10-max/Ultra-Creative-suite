using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    public partial class TransitionDialog : Window
    {
        private static string L(string key) => UiKit.L(key);
        private static string LF(string key, params object[] args) => UiKit.LF(key, args);

        private readonly int _totalClips;
        private readonly IList<TimelineItem> _allClips;
        private readonly IList<TimelineItem> _selectedClips;

        private WControls.ComboBox _categoryCombo;
        private WControls.TextBox _searchBox;
        private WControls.Label _listLabel;
        private WControls.ListBox _transitionList;
        private WControls.TextBlock _descBlock;
        private WControls.Button _favBtn;
        private WControls.TextBox _durationBox;
        private WControls.TextBox _clipNumBox;
        private WControls.Button _applyCutBtn;
        private WControls.Button _applySelBtn;
        private WControls.Button _applyAllBtn;
        private WControls.TextBlock _status;
        private HashSet<string> _supported;

        public int ClipIndex { get; private set; }
        public string SelectedXfadeName { get; private set; } = "fade";
        public string SelectedDisplayName { get; private set; } = "";
        public double SelectedDuration { get; private set; } = 1.0;
        public TransitionApplyMode ApplyMode { get; private set; } = TransitionApplyMode.SpecificCut;
        public int AppliedCutCount { get; private set; }

        public TransitionDialog(int totalClips)
            : this(totalClips, null, null, 1.0)
        {
        }

        public TransitionDialog(IList<TimelineItem> allClips, IList<TimelineItem> selectedClips = null, double initialDuration = 1.0)
            : this(allClips?.Count ?? 0, allClips, selectedClips, initialDuration)
        {
        }

        private TransitionDialog(int totalClips, IList<TimelineItem> allClips, IList<TimelineItem> selectedClips, double initialDuration)
        {
            InitializeComponent();
            _totalClips = Math.Max(0, totalClips);
            _allClips = allClips;
            _selectedClips = selectedClips;
            SelectedDuration = Math.Clamp(initialDuration > 0 ? initialDuration : 1.0, 0.1, 30.0);

            Title = L("trl_title");
            UiScaling.Register(this);

            _supported = TransitionLibrary.GetSupportedXfadeNames();
            BuildUi();
            RefreshList(announceCount: false);
            Loaded += (s, e) => _categoryCombo.Focus();
        }

        private void BuildUi()
        {
            RootGrid.RowDefinitions.Clear();
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = GridLength.Auto });
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = GridLength.Auto });
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = GridLength.Auto });
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = GridLength.Auto });
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = GridLength.Auto });
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = GridLength.Auto });
            RootGrid.RowDefinitions.Add(new WControls.RowDefinition { Height = GridLength.Auto });

            var intro = UiKit.Text(L("trl_intro"));
            WControls.Grid.SetRow(intro, 0);
            RootGrid.Children.Add(intro);

            var filterRow = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            var catItems = new List<(string Text, object Tag)>
            {
                (L("trl_cat_all"), TransitionLibrary.CategoryAll),
                (L("trl_cat_favorites"), TransitionLibrary.CategoryFavorites)
            };
            foreach (string key in TransitionLibrary.CategoryKeys)
                catItems.Add((L(key), key));

            _categoryCombo = UiKit.Combo(catItems.ToArray());
            _categoryCombo.MinWidth = 240;
            _categoryCombo.SelectionChanged += (s, e) => RefreshList(announceCount: true);
            var catPanel = UiKit.Labelled(L("trl_lbl_category"), _categoryCombo);
            catPanel.Margin = new Thickness(0, 0, 14, 0);
            filterRow.Children.Add(catPanel);

            _searchBox = new WControls.TextBox { MinWidth = 260, Padding = new Thickness(6, 4, 6, 4) };
            _searchBox.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _searchBox.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            _searchBox.TextChanged += (s, e) => RefreshList(announceCount: true);
            filterRow.Children.Add(UiKit.Labelled(L("trl_lbl_search"), _searchBox));
            WControls.Grid.SetRow(filterRow, 1);
            RootGrid.Children.Add(filterRow);

            _listLabel = new WControls.Label { Padding = new Thickness(0, 8, 0, 3) };
            _listLabel.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            WControls.Grid.SetRow(_listLabel, 2);
            RootGrid.Children.Add(_listLabel);

            _transitionList = new WControls.ListBox { MinHeight = 180 };
            _transitionList.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _transitionList.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            _listLabel.Target = _transitionList;
            AutomationProperties.SetName(_transitionList, L("trl_title"));
            _transitionList.SelectionChanged += TransitionList_SelectionChanged;
            _transitionList.KeyDown += TransitionList_KeyDown;
            WControls.Grid.SetRow(_transitionList, 3);
            RootGrid.Children.Add(_transitionList);

            var detailPanel = new WControls.StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            _descBlock = UiKit.Text("", 0);
            _descBlock.FontStyle = FontStyles.Italic;
            detailPanel.Children.Add(_descBlock);

            _favBtn = UiKit.Btn(L("trl_btn_fav_add"));
            _favBtn.Click += (s, e) => ToggleSelectedFavorite();
            detailPanel.Children.Add(_favBtn);
            WControls.Grid.SetRow(detailPanel, 4);
            RootGrid.Children.Add(detailPanel);

            var paramRow = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            _durationBox = new WControls.TextBox
            {
                Text = SelectedDuration.ToString("0.##", CultureInfo.InvariantCulture),
                Width = 110,
                Padding = new Thickness(6, 4, 6, 4)
            };
            _durationBox.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _durationBox.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            var durPanel = UiKit.Labelled(L("trl_lbl_duration"), _durationBox);
            durPanel.Margin = new Thickness(0, 0, 18, 0);
            paramRow.Children.Add(durPanel);

            int maxFirst = Math.Max(1, _totalClips - 1);
            _clipNumBox = new WControls.TextBox
            {
                Text = "1",
                Width = 110,
                Padding = new Thickness(6, 4, 6, 4),
                IsEnabled = _totalClips >= 2
            };
            _clipNumBox.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _clipNumBox.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            paramRow.Children.Add(UiKit.Labelled(LF("trl_lbl_clip_num", maxFirst), _clipNumBox));
            WControls.Grid.SetRow(paramRow, 5);
            RootGrid.Children.Add(paramRow);

            _status = UiKit.Status();
            WControls.Grid.SetRow(_status, 6);
            RootGrid.Children.Add(_status);

            var buttons = new WControls.WrapPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            _applyCutBtn = UiKit.Btn(L("trl_btn_apply_cut"));
            _applyCutBtn.IsDefault = true;
            _applyCutBtn.SetResourceReference(WControls.Control.BackgroundProperty, "ApplyBrush");
            _applyCutBtn.SetResourceReference(WControls.Control.ForegroundProperty, "ButtonTextBrush");
            _applyCutBtn.Click += ApplyCut_Click;

            bool hasTimeline = _allClips != null;
            _applySelBtn = UiKit.Btn(L("trl_btn_apply_sel"));
            _applySelBtn.IsEnabled = hasTimeline && _selectedClips != null && _selectedClips.Count > 0;
            _applySelBtn.Click += ApplySelected_Click;

            _applyAllBtn = UiKit.Btn(L("trl_btn_apply_all"));
            _applyAllBtn.IsEnabled = hasTimeline && _allClips.Count(c => c != null && (c.IsVideo || c.IsImage)) >= 2;
            _applyAllBtn.Click += ApplyAll_Click;

            var cancelBtn = UiKit.Btn(L("trl_btn_cancel"));
            cancelBtn.IsCancel = true;
            cancelBtn.SetResourceReference(WControls.Control.BackgroundProperty, "CancelBrush");
            cancelBtn.SetResourceReference(WControls.Control.ForegroundProperty, "ButtonTextBrush");
            cancelBtn.Click += (s, e) => { DialogResult = false; Close(); };

            buttons.Children.Add(_applyCutBtn);
            buttons.Children.Add(_applySelBtn);
            buttons.Children.Add(_applyAllBtn);
            buttons.Children.Add(cancelBtn);
            WControls.Grid.SetRow(buttons, 7);
            RootGrid.Children.Add(buttons);
        }

        private void RefreshList(bool announceCount)
        {
            string prevName = (_transitionList.SelectedItem as TransitionInfo)?.Name;
            string cat = UiKit.Tag(_categoryCombo) as string ?? TransitionLibrary.CategoryAll;
            var items = TransitionLibrary.Filter(cat, _searchBox.Text, _supported);

            _transitionList.Items.Clear();
            foreach (var info in items)
                _transitionList.Items.Add(info);

            string hdr = LF("trl_lbl_list", items.Count);
            _listLabel.Content = hdr;
            AutomationProperties.SetName(_transitionList, hdr.Replace("_", ""));

            int reselect = prevName != null ? items.FindIndex(i => i.Name == prevName) : -1;
            if (reselect >= 0) _transitionList.SelectedIndex = reselect;
            else if (items.Count > 0) _transitionList.SelectedIndex = 0;
            else UpdateSelectionDetails(announce: false);

            if (announceCount)
                UiKit.Announce(_status, LF("trl_filter_count", items.Count));
        }

        private void TransitionList_SelectionChanged(object sender, WControls.SelectionChangedEventArgs e)
        {
            UpdateSelectionDetails(announce: true);
        }

        private void UpdateSelectionDetails(bool announce)
        {
            if (_transitionList.SelectedItem is TransitionInfo info)
            {
                _descBlock.Text = info.Description;
                string favTxt = info.IsFavorite ? L("trl_btn_fav_rem") : L("trl_btn_fav_add");
                _favBtn.Content = favTxt;
                AutomationProperties.SetName(_favBtn, favTxt.Replace("_", ""));
                _favBtn.IsEnabled = true;
                if (announce)
                    UiKit.Announce(_status, LF("trl_selected_msg", info.DisplayName, info.Description));
            }
            else
            {
                _descBlock.Text = "";
                _favBtn.IsEnabled = false;
            }
        }

        private void TransitionList_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.None)
            {
                ToggleSelectedFavorite();
                e.Handled = true;
            }
        }

        private void ToggleSelectedFavorite()
        {
            if (_transitionList.SelectedItem is not TransitionInfo info)
            {
                UiKit.Announce(_status, L("trl_none_selected"));
                return;
            }
            bool added = TransitionLibrary.ToggleFavorite(info.Name);
            RefreshList(announceCount: false);
            UiKit.Announce(_status, LF(added ? "trl_fav_added" : "trl_fav_removed", info.DisplayName));
        }

        private bool TryValidateCommon(out TransitionInfo info, out double duration)
        {
            info = _transitionList.SelectedItem as TransitionInfo;
            duration = 1.0;
            if (info == null)
            {
                UiKit.Announce(_status, L("trl_none_selected"));
                _transitionList.Focus();
                return false;
            }
            if (!TransitionLibrary.TryParseDuration(_durationBox.Text, out duration))
            {
                UiKit.Announce(_status, L("trl_invalid_duration"));
                _durationBox.Focus();
                return false;
            }
            SelectedXfadeName = info.Name;
            SelectedDisplayName = info.DisplayName;
            SelectedDuration = duration;
            return true;
        }

        private void ApplyCut_Click(object sender, RoutedEventArgs e)
        {
            if (!TryValidateCommon(out var info, out double duration)) return;
            if (_totalClips < 2)
            {
                UiKit.Announce(_status, L("trl_no_cuts"));
                return;
            }
            int maxClip = _totalClips - 1;
            if (!int.TryParse(_clipNumBox.Text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int clipNum) ||
                clipNum < 1 || clipNum > maxClip)
            {
                UiKit.Announce(_status, LF("trl_invalid_clip", maxClip));
                _clipNumBox.Focus();
                return;
            }

            ClipIndex = clipNum;
            ApplyMode = TransitionApplyMode.SpecificCut;
            if (_allClips != null && clipNum - 1 < _allClips.Count)
            {
                TransitionLibrary.ApplyToCut(_allClips[clipNum - 1], info.Name, duration);
                AppliedCutCount = 1;
            }
            DialogResult = true;
            Close();
        }

        private void ApplySelected_Click(object sender, RoutedEventArgs e)
        {
            if (!TryValidateCommon(out var info, out double duration)) return;
            ApplyMode = TransitionApplyMode.SelectedClips;
            AppliedCutCount = TransitionLibrary.ApplyToSelected(_allClips, _selectedClips, info.Name, duration);
            if (AppliedCutCount == 0)
            {
                UiKit.Announce(_status, L("trl_no_cuts"));
                return;
            }
            DialogResult = true;
            Close();
        }

        private void ApplyAll_Click(object sender, RoutedEventArgs e)
        {
            if (!TryValidateCommon(out var info, out double duration)) return;
            ApplyMode = TransitionApplyMode.AllCuts;
            AppliedCutCount = TransitionLibrary.ApplyToAllCuts(_allClips, info.Name, duration);
            if (AppliedCutCount == 0)
            {
                UiKit.Announce(_status, L("trl_no_cuts"));
                return;
            }
            DialogResult = true;
            Close();
        }
    }
}
