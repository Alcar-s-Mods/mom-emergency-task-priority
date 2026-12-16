using System;
using System.Collections.Generic;
using Model;

namespace EmergencyTaskPriority
{
    /// <summary>
    /// What counts as a player emergency task, what can be given one, and which mages are resting.
    /// Called from the sim thread and the main thread.
    /// </summary>
    internal static class EmergencyRules
    {
        /// <summary>The game's emergency priority ("!!").</summary>
        public static int Emergency => PriorityComponent.EmergencyPriority;

        /// <summary>The priority "Clear all emergencies" and right-click in the sidebar set a task to.</summary>
        public static int ClearedPriority => PriorityComponent.HighPriority;

        private const int HoursPerDay = 24;
        private const int MaxCacheEntries = 4096;

        private struct CachedRest
        {
            public int Frame;
            public bool Resting;
        }

        [ThreadStatic] private static Dictionary<uint, CachedRest> t_restCache;
        [ThreadStatic] private static Simulation t_restCacheSimulation;

        public static bool IsMage(Entity entity)
        {
            return entity != null && (entity.HasComponent<StaffComponent>() || entity.HasComponent<StudentComponent>());
        }

        /// <summary>True for a monster hunt, the game's own emergency.</summary>
        public static bool IsHunt(Entity entity)
        {
            return entity.HasComponent<HuntFogMonsterErrand>() || entity.HasComponent<HuntBramblespawnErrand>();
        }

        /// <summary>The entity whose priority applies to this errand: its placemarker, or the errand's own entity.</summary>
        public static Entity PriorityTarget(BaseErrandComponent errand)
        {
            if (errand is IPlacemarkerCreator creator && creator.Placemarker?.Entity != null)
                return creator.Placemarker.Entity;
            return errand.Entity;
        }

        /// <summary>True when the entity's priority is "!!".</summary>
        public static bool HasEmergencyPriority(Entity entity)
        {
            return entity != null && !entity.IsDestroyed
                && entity.TryGetComponent<PriorityComponent>(out var priority)
                && priority.Priority == Emergency;
        }

        /// <summary>True for an entity set to "!!" that is not a monster hunt.</summary>
        public static bool IsPlayerEmergency(Entity entity)
        {
            return HasEmergencyPriority(entity) && !IsHunt(entity);
        }

        /// <summary>True for an entity that has a priority and provides a task.</summary>
        public static bool CanBeEmergency(Entity entity)
        {
            if (entity == null || entity.IsDestroyed || !entity.HasComponent<PriorityComponent>())
                return false;
            foreach (var entry in entity.GetComponents())
            {
                if (typeof(BaseErrandComponent).IsAssignableFrom(entry.Key))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// True when this "!!" errand must not pull this mage away from rest. False for the
        /// right-click Emergency order and for monster hunts.
        /// </summary>
        public static bool ShouldHold(BaseErrandComponent errand, Entity worker)
        {
            if (!Settings.Enabled.Value || errand == null || worker == null || errand.Emergency)
                return false;
            if (!IsResting(worker))
                return false;
            var target = PriorityTarget(errand);
            return target != null && !IsHunt(target);
        }

        /// <summary>
        /// True for a mage who is asleep or going to bed, in a scheduled Sleeping hour, or critically
        /// tired, as the settings allow. Cached per mage for the current sim frame, per thread.
        /// </summary>
        public static bool IsResting(Entity mage)
        {
            var simulation = Simulation.Instance;
            if (simulation == null || !IsMage(mage))
                return false;

            var cache = t_restCache ?? (t_restCache = new Dictionary<uint, CachedRest>());
            if (!ReferenceEquals(simulation, t_restCacheSimulation) || cache.Count >= MaxCacheEntries)
            {
                cache.Clear();
                t_restCacheSimulation = simulation;
            }

            int frame = simulation.SimulationFrame;
            if (cache.TryGetValue(mage.EntityId, out var cached) && cached.Frame == frame)
                return cached.Resting;

            bool resting = IsSleeping(mage)
                || (Settings.WaitOutSleepHours.Value && InScheduledSleep(simulation, mage))
                || (Settings.LetExhaustedMagesSleep.Value && IsExhausted(mage));
            cache[mage.EntityId] = new CachedRest { Frame = frame, Resting = resting };
            return resting;
        }

        private static bool IsSleeping(Entity mage)
        {
            if (!mage.TryGetComponent<BehaviorStackComponent>(out var stack))
                return false;
            var current = stack.CurrentErrand();
            if (current == null)
                return false;
            if (current is SleepErrand)
                return true;
            var properties = current.GetBaseProperties();
            return properties != null && properties.SatisfiesNeed == NeedsType.Sleep;
        }

        private static bool InScheduledSleep(Simulation simulation, Entity mage)
        {
            var hours = ScheduledUtils.GetCurrentSchedule(mage)?.Hours;
            if (hours == null || hours.Length != HoursPerDay)
                return false;
            return hours[TimeUtils.HourFromSimTime(simulation.CurrentTime)] == ScheduleType.Sleeping;
        }

        private static bool IsExhausted(Entity mage)
        {
            return mage.TryGetComponent((NeedsComponent n) => n.Config.NeedsType == NeedsType.Sleep, out var sleep)
                && sleep.GetLevel().LevelType == NeedsConfig.LevelType.Critical;
        }
    }
}
