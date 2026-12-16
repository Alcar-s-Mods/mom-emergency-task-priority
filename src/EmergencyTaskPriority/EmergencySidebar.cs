using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KleiWidgets;
using Model;
using UnityEngine;
using View;

namespace EmergencyTaskPriority
{
    /// <summary>
    /// The emergency task list above the alerts in the sidebar (HUDPanel_Feed): a title row, a row
    /// per task type that opens and closes, and a row per task. Click a task to select it and move
    /// the camera there; right-click it to take it off emergency.
    /// </summary>
    internal static class EmergencySidebar
    {
        private const string RootName = "EmergencyTaskPriority.Sidebar";
        private const uint UrgentColor = 15614470u;      // feed: urgent text
        private const uint UrgentBackColor = 5900039u;   // feed: urgent entry backing
        private const float UrgentBackAlpha = 0.6f;
        private const uint HoverColor = 16762983u;       // priority buttons: hover text
        private const float TitleFontSize = 32f;         // feed: urgent entries
        private const float RowFontSize = 28f;           // feed: notice entries
        private const float CharacterSpacing = 10f;      // feed: all entries
        private const float GroupIndent = 24f;
        private const float TaskIndent = 60f;
        private const float ArrowSize = 22f;
        private const float ArrowSpace = 30f;            // space left of a title or group row's text for its arrow
        private const string ArrowKey = "arrow";
        private const string RowKey = "row";
        private const float Padding = 10f;

        private enum RowKind { Title, Group, Task }

        private struct Row
        {
            public RowKind Kind;
            public EmergencyGroup Group;
            public EmergencyTask Task;
        }

        private static HUDPanel_Feed _feed;
        private static VerticalLayoutContainer _root;
        private static WidgetCache<LabelWidget> _labels;
        private static readonly List<Row> Rows = new List<Row>();
        private static string _shown;
        private static int _shownVersion = -1;
        private static bool _redraw = true;
        private static HashSet<string> _collapsed;
        private static bool _failed;

        /// <summary>Called once per frame: builds the list when needed and redraws it when the tasks change.</summary>
        public static void Sync(HUDPanel_Feed feed)
        {
            if (_failed)
                return;
            if (_root != null && (feed != _feed || !IsAlive(_root)))
                Forget();

            bool visible = Settings.Enabled.Value && Settings.ShowSidebarList.Value && EmergencyTracker.Count > 0;

            if (!visible)
            {
                if (_root != null && _root.ActiveSelf)
                    _root.SetActive(false);
                return;
            }

            if (_root == null)
            {
                try
                {
                    Build(feed);
                }
                catch (Exception e)
                {
                    _failed = true;
                    Remove();
                    Plugin.ReportErrorOnce("Adding the emergency list to the sidebar", e);
                    return;
                }
            }

            if (!_root.ActiveSelf)
                _root.SetActive(true);
            Refresh();
        }

        /// <summary>Removes the list from the sidebar.</summary>
        public static void Remove()
        {
            if (_root != null && IsAlive(_root))
                _root.DestroyWidget();
            Forget();
        }

        /// <summary>Drops the references to the list without destroying it.</summary>
        private static void Forget()
        {
            _root = null;
            _labels = null;
            _feed = null;
            _shown = null;
            _redraw = true;
            Rows.Clear();
        }

        /// <summary>False once the widget's GameObject is destroyed.</summary>
        private static bool IsAlive(Widget widget) => widget.GameObject != null;

        private static void Build(HUDPanel_Feed feed)
        {
            Remove();
            feed.FindDescendant<VerticalLayoutContainer>(RootName)?.DestroyWidget();
            var entries = feed.FindDescendant<VerticalLayoutContainer>("entryLayout")
                ?? throw new InvalidOperationException("The sidebar's alert list was not found.");

            _feed = feed;
            _root = feed.AddChild(new VerticalLayoutContainer(Widget.Alignment.Top, 2f, Padding));
            _root.SetName(RootName);
            _root.StretchX();
            _root.SetAutofit(Widget.Axis.Vertical);
            _root.SetSiblingIndex(feed.Children.IndexOf(entries));

            var back = _root.AddChild(new ImageWidget());
            back.SetName("back");
            back.SetColor(UrgentBackColor, UrgentBackAlpha);
            back.Stretch();
            back.SetIgnoreInLayout(true);
            back.SetIgnoreInFitContent(Widget.Axis.All);
            back.SetRaycastTarget(false);

            _labels = new WidgetCache<LabelWidget>(_root, _ => CreateLabel());
        }

        private static LabelWidget CreateLabel()
        {
            var label = new LabelWidget(UIGameStyles.NewsFeed);
            label.SetFont(UIResources.Instance.Fonts_SourceSansPro_Feed);
            label.SetCharacterSpacing(CharacterSpacing);
            label.SetAutofit(Widget.Axis.Vertical);
            label.SetWordWrap(true);
            label.SetRaycastTarget(true);
            label.AddOnClick(w => OnClick(w, rightClick: false));
            label.AddOnRightClick(w => OnClick(w, rightClick: true));
            label.AddOnMouseEnter(w => ((LabelWidget)w).SetTextColor(HoverColor));
            label.AddOnMouseExit(w => ((LabelWidget)w).SetTextColor(UrgentColor));
            label.SetTooltip(Tooltip);

            var arrow = label.AddChild(new ImageWidget(UIResources.Instance.Icons_Triangle_Down));
            arrow.SetName(ArrowKey);
            arrow.SetSize(ArrowSize, ArrowSize);
            arrow.SetPivot(Widget.Alignment.MiddleLeft);
            arrow.Left(-ArrowSpace + (ArrowSpace - ArrowSize) / 2f);
            arrow.CenterY();
            arrow.SetColor(UrgentColor);
            arrow.SetRaycastTarget(false);
            arrow.SetIgnoreInFitContent(Widget.Axis.All);
            label.SetContextData(ArrowKey, arrow);
            return label;
        }

        /// <summary>Redraws the rows when the tasks or the open groups have changed.</summary>
        private static void Refresh()
        {
            if (!_redraw && EmergencyTracker.Version == _shownVersion)
                return;
            _redraw = false;
            _shownVersion = EmergencyTracker.Version;
            var collapsed = Collapsed();
            var groups = EmergencyTracker.Groups;
            var text = new StringBuilder();
            Rows.Clear();
            Rows.Add(new Row { Kind = RowKind.Title });
            text.Append(Settings.SidebarCollapsed.Value).Append('|');
            if (!Settings.SidebarCollapsed.Value)
            {
                foreach (var group in groups)
                {
                    Rows.Add(new Row { Kind = RowKind.Group, Group = group });
                    bool open = !collapsed.Contains(group.Key);
                    text.Append(group.Key).Append(open).Append(group.Tasks.Count).Append('|');
                    if (!open)
                        continue;
                    foreach (var task in group.Tasks)
                    {
                        Rows.Add(new Row { Kind = RowKind.Task, Group = group, Task = task });
                        text.Append(task.Entity.EntityId).Append(task.Name).Append(task.Workers).Append(task.Blocked).Append('|');
                    }
                }
            }
            text.Append(EmergencyTracker.Count);

            string shown = text.ToString();
            if (shown == _shown)
                return;
            _shown = shown;

            _labels.Begin();
            for (int i = 0; i < Rows.Count; i++)
            {
                var label = _labels.GetWidget();
                label.SetContextData(RowKey, i);
                label.SetTextColor(UrgentColor);
                switch (Rows[i].Kind)
                {
                    case RowKind.Title:
                        SetRow(label, TitleFontSize, ArrowSpace, !Settings.SidebarCollapsed.Value,
                            $"Emergency tasks ({EmergencyTracker.Count})");
                        break;
                    case RowKind.Group:
                        SetRow(label, RowFontSize, GroupIndent + ArrowSpace, !collapsed.Contains(Rows[i].Group.Key),
                            $"{Rows[i].Group.Name} ({Rows[i].Group.Tasks.Count})");
                        break;
                    default:
                        SetRow(label, RowFontSize, TaskIndent, null, RowText(Rows[i].Task));
                        break;
                }
            }
            _labels.End();
            _root.NeedsLayoutUpdate = true;
        }

        private static string RowText(EmergencyTask task)
        {
            if (task.Blocked != null)
                return $"{task.Name} ({task.Blocked})";
            return string.IsNullOrEmpty(task.Workers) ? task.Name : $"{task.Name}: {task.Workers}";
        }

        /// <summary>Sets a row's size, indent, text and arrow (down when open, right when closed, none when null).</summary>
        private static void SetRow(LabelWidget label, float fontSize, float indent, bool? open, string text)
        {
            label.SetFontSize(fontSize);
            label.StretchX(indent, 0f);
            if (label.Text != text)
                label.SetText(text);
            var arrow = label.GetContextData<ImageWidget>(ArrowKey);
            if (arrow == null)
                return;
            arrow.SetActive(open.HasValue);
            if (open.HasValue)
                arrow.SetImage(open.Value ? UIResources.Instance.Icons_Triangle_Down : UIResources.Instance.Icons_Triangle_Right);
        }

        private static bool TryGetRow(Widget widget, out Row row)
        {
            int index = widget.GetContextData<int>(RowKey);
            if (index >= 0 && index < Rows.Count)
            {
                row = Rows[index];
                return true;
            }
            row = default;
            return false;
        }

        private static void OnClick(Widget widget, bool rightClick)
        {
            try
            {
                if (!TryGetRow(widget, out var row))
                    return;
                switch (row.Kind)
                {
                    case RowKind.Title:
                        if (!rightClick)
                            Settings.SidebarCollapsed.Value = !Settings.SidebarCollapsed.Value;
                        break;
                    case RowKind.Group:
                        if (!rightClick)
                            ToggleGroup(row.Group.Key);
                        break;
                    default:
                        var entity = row.Task.Entity;
                        if (entity == null || entity.IsDestroyed)
                            break;
                        if (rightClick)
                        {
                            EmergencyTracker.SetPriority(entity, EmergencyRules.ClearedPriority);
                            EmergencyTracker.Forget(entity);
                            AudioSystem.Instance.UI_Play(AudioEvent.PLAY_SELECT_TAB_DECREASE);
                        }
                        else
                        {
                            DefaultMousePickerHandler.Instance.SetSelectedManually(entity, centerOnTarget: true);
                        }
                        break;
                }
                _redraw = true;
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce("Clicking the emergency list", e);
            }
        }

        private static string Tooltip(Widget widget)
        {
            if (!TryGetRow(widget, out var row))
                return null;
            switch (row.Kind)
            {
                case RowKind.Title:
                    return "Tasks set to Emergency (!!). Every Mage who is allowed does these first, " +
                           "but sleeping Mages are not woken for them. Click to show or hide the list.";
                case RowKind.Group:
                    return "Click to show or hide these tasks.";
                default:
                    string who;
                    if (row.Task.Blocked == EmergencyTracker.WaitingForSupport)
                        who = "It can't be built until the block holding it up is built. Mages may bring the materials first.";
                    else if (row.Task.Blocked == EmergencyTracker.NotSupported)
                        who = "Nothing holds it up, so it can't be built. Plan a wall or floor under it.";
                    else if (row.Task.Blocked == EmergencyTracker.Unreachable)
                        who = "No Mage can reach it.";
                    else if (string.IsNullOrEmpty(row.Task.Workers))
                        who = "Nobody is working on it yet.";
                    else
                        who = $"Being done by {row.Task.Workers}.";
                    return $"{row.Task.Name}\n{who}\n\nClick to go to it. Right-click to take it off Emergency (back to priority 5).";
            }
        }

        private static HashSet<string> Collapsed()
        {
            if (_collapsed == null)
            {
                _collapsed = new HashSet<string>(Settings.CollapsedGroups.Value
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim()));
            }
            return _collapsed;
        }

        private static void ToggleGroup(string key)
        {
            var collapsed = Collapsed();
            if (!collapsed.Remove(key))
                collapsed.Add(key);
            Settings.CollapsedGroups.Value = string.Join(",", collapsed.OrderBy(k => k));
        }
    }
}
