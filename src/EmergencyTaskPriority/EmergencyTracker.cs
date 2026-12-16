using System;
using System.Collections.Generic;
using System.Linq;
using Model;
using UnityEngine;
using View;

namespace EmergencyTaskPriority
{
    /// <summary>One task the player set to "!!", as the sidebar shows it.</summary>
    internal sealed class EmergencyTask
    {
        public Entity Entity;
        public string Name;
        /// <summary>Names of the mages working on it; empty when nobody is.</summary>
        public string Workers;
        /// <summary>Why it can't be started yet, or null.</summary>
        public string Blocked;
    }

    /// <summary>The emergency tasks of one task type.</summary>
    internal sealed class EmergencyGroup
    {
        /// <summary>The JobType name, used to remember whether the group is open.</summary>
        public string Key;
        public string Name;
        public readonly List<EmergencyTask> Tasks = new List<EmergencyTask>();
    }

    /// <summary>The set of entities with the "!!" priority, and the player's emergency tasks grouped by task type.</summary>
    internal static class EmergencyTracker
    {
        public const string WaitingForSupport = "waiting for support";
        public const string NotSupported = "not supported";
        public const string Unreachable = "unreachable";

        private const float RefreshSeconds = 2f;
        private const int DoneAfterSimFrames = 150;

        private static readonly object SetLock = new object();
        private static readonly HashSet<Entity> s_emergencies = new HashSet<Entity>();
        private static readonly List<Entity> s_snapshot = new List<Entity>();
        private static volatile int s_entityCount;
        private static volatile bool s_dirty = true;
        private static volatile bool s_clearRequested;

        private static Simulation s_simulation;
        private static int s_refreshedFrame;
        private static float s_refreshedTime = float.NegativeInfinity;
        private static readonly Dictionary<uint, int> s_idleSinceFrame = new Dictionary<uint, int>();

        private static List<EmergencyGroup> s_groups = new List<EmergencyGroup>();
        private static int s_count;

        public static List<EmergencyGroup> Groups => s_groups;

        /// <summary>True when any entity has the "!!" priority (monster hunts included). Safe to read from any thread.</summary>
        public static bool AnyEmergencies => s_entityCount > 0;

        public static int Count => s_count;

        /// <summary>Increases each time the groups are rebuilt.</summary>
        public static int Version { get; private set; }

        /// <summary>Records a priority change on an entity. Called from any thread.</summary>
        public static void OnPriorityChanged(Entity entity, int priority)
        {
            if (entity == null)
                return;
            lock (SetLock)
            {
                if (priority == EmergencyRules.Emergency)
                    s_emergencies.Add(entity);
                else
                    s_emergencies.Remove(entity);
                s_entityCount = s_emergencies.Count;
            }
            s_dirty = true;
        }

        /// <summary>Rebuilds the groups on the next refresh.</summary>
        public static void MarkDirty()
        {
            s_dirty = true;
        }

        /// <summary>Sets every player emergency to <see cref="EmergencyRules.ClearedPriority"/> on the next refresh.</summary>
        public static void RequestClear()
        {
            s_clearRequested = true;
        }

        /// <summary>Forgets everything (mod unloaded).</summary>
        public static void Reset()
        {
            lock (SetLock)
            {
                s_emergencies.Clear();
                s_entityCount = 0;
            }
            s_simulation = null;
            s_idleSinceFrame.Clear();
            s_dirty = true;
            SetGroups(new List<EmergencyGroup>());
        }

        /// <summary>
        /// Called once per frame from the main thread. Rebuilds the groups when the set changed, or
        /// when the game has moved on and <see cref="RefreshSeconds"/> have passed.
        /// </summary>
        public static void Update()
        {
            var simulation = Simulation.Instance;
            if (simulation == null)
            {
                if (s_simulation != null)
                    Reset();
                return;
            }
            if (!ReferenceEquals(simulation, s_simulation))
                LoadFrom(simulation);

            if (s_clearRequested)
                ClearAll(simulation);

            int frame = simulation.SimulationFrame;
            bool due = frame != s_refreshedFrame && Time.unscaledTime - s_refreshedTime >= RefreshSeconds
                && (s_entityCount > 0 || s_count > 0);
            if (!s_dirty && !due)
                return;
            s_dirty = false;
            s_refreshedFrame = frame;
            s_refreshedTime = Time.unscaledTime;
            Rebuild(simulation);
        }

        /// <summary>Takes a task off the list at once.</summary>
        public static void Forget(Entity entity)
        {
            var groups = new List<EmergencyGroup>();
            foreach (var group in s_groups)
            {
                var copy = new EmergencyGroup { Key = group.Key, Name = group.Name };
                copy.Tasks.AddRange(group.Tasks.Where(t => t.Entity != entity));
                if (copy.Tasks.Count > 0)
                    groups.Add(copy);
            }
            SetGroups(groups);
        }

        /// <summary>Sets a task's priority through the game's queued sim command.</summary>
        public static void SetPriority(Entity entity, int priority)
        {
            if (entity == null || entity.IsDestroyed)
                return;
            Simulation.Instance.ViewToSimEventHandler.OnSetEntityPriority(entity, priority, null);
        }

        /// <summary>Fills the set from a newly loaded save.</summary>
        private static void LoadFrom(Simulation simulation)
        {
            s_idleSinceFrame.Clear();
            lock (SetLock)
            {
                s_emergencies.Clear();
                foreach (var priority in simulation.ComponentManager.InSchoolEnumerator<PriorityComponent>())
                {
                    if (priority.Priority == EmergencyRules.Emergency && priority.Entity != null)
                        s_emergencies.Add(priority.Entity);
                }
                s_entityCount = s_emergencies.Count;
            }
            s_simulation = simulation;
            s_dirty = true;
        }

        private static void ClearAll(Simulation simulation)
        {
            s_clearRequested = false;
            int cleared = 0;
            foreach (var entity in Snapshot())
            {
                if (!EmergencyRules.IsPlayerEmergency(entity))
                    continue;
                SetPriority(entity, EmergencyRules.ClearedPriority);
                cleared++;
            }
            SetGroups(new List<EmergencyGroup>());
            Plugin.Log.LogInfo($"Cleared {cleared} emergency task(s).");
            Settings.ClearAllEmergencies.Value = false;
        }

        private static List<Entity> Snapshot()
        {
            s_snapshot.Clear();
            lock (SetLock)
                s_snapshot.AddRange(s_emergencies);
            return s_snapshot;
        }

        private static void Rebuild(Simulation simulation)
        {
            if (!Settings.Enabled.Value)
            {
                SetGroups(new List<EmergencyGroup>());
                return;
            }

            var byKey = new Dictionary<string, EmergencyGroup>();
            var stillIdle = new HashSet<uint>();
            foreach (var entity in Snapshot())
            {
                if (entity.IsDestroyed || !EmergencyRules.HasEmergencyPriority(entity))
                {
                    lock (SetLock)
                    {
                        s_emergencies.Remove(entity);
                        s_entityCount = s_emergencies.Count;
                    }
                    continue;
                }
                if (!EmergencyRules.IsPlayerEmergency(entity))
                    continue;

                var errands = entity.AllComponentsForBaseClass<BaseErrandComponent>()
                    .Where(e => !e.IsDestroyed)
                    .ToList();
                if (errands.Count == 0)
                {
                    if (!IsPlacemarker(entity) && !IsStored(entity))
                    {
                        stillIdle.Add(entity.EntityId);
                        ClearIfDone(simulation, entity);
                    }
                    continue;
                }

                var main = errands.FirstOrDefault(e => !e.IsSelfErrand()) ?? errands[0];
                string key = main.GetJobType().ToString();
                if (!byKey.TryGetValue(key, out var group))
                {
                    group = new EmergencyGroup { Key = key, Name = JobTypeName(main.GetJobType()) };
                    byKey[key] = group;
                }

                var workers = errands
                    .Select(e => e.Behavior?.AssignedWorker)
                    .Where(w => w != null && !w.IsDestroyed)
                    .Distinct()
                    .Select(w => EntityUtils.GetDisplayName(w));
                group.Tasks.Add(new EmergencyTask
                {
                    Entity = entity,
                    Name = EntityUtils.GetDisplayName(entity),
                    Workers = string.Join(", ", workers),
                    Blocked = BlockedReason(simulation, entity, errands),
                });
            }
            foreach (var id in s_idleSinceFrame.Keys.Where(id => !stillIdle.Contains(id)).ToList())
                s_idleSinceFrame.Remove(id);

            var groups = byKey.Values.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            foreach (var group in groups)
                group.Tasks.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            SetGroups(groups);
        }

        /// <summary>True for a placemarker, whose priority belongs to the errand that created it.</summary>
        private static bool IsPlacemarker(Entity entity)
        {
            return entity.HasComponent<PlacemarkerComponent>();
        }

        /// <summary>True for an item in storage, whose priority the game doesn't change.</summary>
        private static bool IsStored(Entity entity)
        {
            return entity.TryGetComponent<StorableComponent>(out var storable)
                && storable.CurrentStorage != null && !storable.CurrentStorage.IsDestroyed;
        }

        private static void SetGroups(List<EmergencyGroup> groups)
        {
            s_groups = groups;
            s_count = groups.Sum(g => g.Tasks.Count);
            Version++;
        }

        /// <summary>The reason a task can't be started: its support isn't built, it has no support, or no mage can reach it.</summary>
        private static string BlockedReason(Simulation simulation, Entity entity, List<BaseErrandComponent> errands)
        {
            foreach (var construct in errands.OfType<ConstructErrand>())
            {
                var block = construct.Block;
                if (block == null)
                    continue;
                if (block.Supported == ConstructionBlockComponent.SupportedState.SupportedByPlaced)
                    return WaitingForSupport;
                if (!block.IsPlaced() || block.Supported == ConstructionBlockComponent.SupportedState.Unsupported)
                    return NotSupported;
            }
            if (simulation.UnreachableEntities != null && simulation.UnreachableEntities.ContainsKey(entity))
                return Unreachable;
            return null;
        }

        /// <summary>Sets a "!!" entity with no task left to the default priority after <see cref="DoneAfterSimFrames"/>.</summary>
        private static void ClearIfDone(Simulation simulation, Entity entity)
        {
            if (!Settings.ClearWhenDone.Value)
                return;
            int frame = simulation.SimulationFrame;
            if (!s_idleSinceFrame.TryGetValue(entity.EntityId, out int since))
            {
                s_idleSinceFrame[entity.EntityId] = frame;
                return;
            }
            if (frame - since < DoneAfterSimFrames)
                return;
            s_idleSinceFrame.Remove(entity.EntityId);
            SetPriority(entity, PriorityComponent.DefaultPriority);
        }

        private static string JobTypeName(JobType jobType)
        {
            try
            {
                var name = EnumNames.JobType.Definition((int)jobType)?.DisplayName?.ToString();
                if (!string.IsNullOrEmpty(name))
                    return name;
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce("Looking up a task type name", e);
            }
            return jobType.ToString();
        }
    }
}
