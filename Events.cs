using System;
using System.Collections.Generic;
using InfinityScript;

namespace InfectedServer
{
    /// <summary>
    /// In-process message bus between scripts of this assembly.
    /// Replaces level Notify/OnNotify used in IS 1.0 for script-to-script messages.
    /// Delivery is deferred to the next frame (like the old notify queue).
    /// </summary>
    public static class ScriptEvents
    {
        private static readonly Dictionary<string, List<Action<object[]>>> Handlers = new Dictionary<string, List<Action<object[]>>>();

        public static void On(string name, Action<object[]> handler)
        {
            if (!Handlers.TryGetValue(name, out List<Action<object[]>> list))
            {
                list = new List<Action<object[]>>();
                Handlers[name] = list;
            }

            list.Add(handler);
        }

        public static void Raise(string name, params object[] args)
        {
            BaseScript.AfterDelay(0, () =>
            {
                if (!Handlers.TryGetValue(name, out List<Action<object[]>> list))
                    return;

                foreach (Action<object[]> handler in list.ToArray())
                {
                    try
                    {
                        handler(args);
                    }
                    catch (Exception ex)
                    {
                        InfinityScript.Log.Error("[INFECTED] Error in event '{0}': {1}", name, ex.ToString());
                    }
                }
            });
        }
    }

    /// <summary>
    /// Subscription to game (engine) notifies through Notifiable.Notified.
    /// </summary>
    public static class GameNotify
    {
        private sealed class Subscription : IDisposable
        {
            public string Notify;
            public int EntRef;              // -1 = any entity
            public Action<Entity, Parameter[]> Handler;
            public bool Disposed;

            public void Dispose()
            {
                Disposed = true;
            }
        }

        private static readonly Dictionary<string, List<Subscription>> Subscriptions = new Dictionary<string, List<Subscription>>();
        private static bool _hooked;

        private static void EnsureHooked()
        {
            if (_hooked)
                return;

            Notifiable.Notified += Dispatch;
            _hooked = true;
        }

        private static IDisposable Add(string notify, int entRef, Action<Entity, Parameter[]> handler)
        {
            EnsureHooked();

            if (!Subscriptions.TryGetValue(notify, out List<Subscription> list))
            {
                list = new List<Subscription>();
                Subscriptions[notify] = list;
            }

            Subscription sub = new Subscription() { Notify = notify, EntRef = entRef, Handler = handler };
            list.Add(sub);
            return sub;
        }

        /// <summary>
        /// Handler for a notify on any entity (level notifies, player notifies etc.), like the
        /// script-wide BaseScript.OnNotify of IS 1.0. Receives the notified entity and the notify arguments.
        /// </summary>
        public static IDisposable On(string notify, Action<Entity, Parameter[]> handler) =>
            Add(notify, -1, handler);

        /// <summary>
        /// Handler for a notify on this entity only. Receives the notify arguments.
        /// Removed automatically when the entity gets "disconnect".
        /// </summary>
        public static IDisposable OnNotify(this Entity entity, string notify, Action<Parameter[]> handler) =>
            Add(notify, entity.EntRef, (ent, paras) => handler(paras));

        /// <summary>
        /// Tracks the current connection of a player. <see cref="Connection.Active"/> turns false on
        /// "disconnect", so timers/delays started for this player don't act on whoever takes the slot next
        /// (Entity objects are cached per entref).
        /// </summary>
        public static Connection TrackConnection(this Entity player)
        {
            Connection connection = new Connection(player);
            player.OnNotify("disconnect", p => connection.Closed = true);
            return connection;
        }

        private static void Dispatch(int entRef, string notify, Parameter[] paras)
        {
            if (Subscriptions.TryGetValue(notify, out List<Subscription> list))
            {
                list.RemoveAll(s => s.Disposed);

                Entity entity = null;

                foreach (Subscription sub in list.ToArray())
                {
                    if (sub.Disposed || (sub.EntRef != -1 && sub.EntRef != entRef))
                        continue;

                    try
                    {
                        if (entity == null)
                            entity = Entity.GetEntity(entRef);

                        sub.Handler(entity, paras);
                    }
                    catch (Exception ex)
                    {
                        InfinityScript.Log.Error("[INFECTED] Error in notify '{0}' handler: {1}", notify, ex.ToString());
                    }
                }
            }

            if (notify == "disconnect")
            {
                foreach (List<Subscription> subs in Subscriptions.Values)
                {
                    foreach (Subscription sub in subs)
                    {
                        if (sub.EntRef == entRef)
                            sub.Disposed = true;
                    }
                }
            }
        }
    }

    public sealed class Connection
    {
        private readonly Entity _player;

        internal bool Closed;

        internal Connection(Entity player)
        {
            _player = player;
        }

        /// <summary>True while the player this object was created for is still on the server.</summary>
        public bool Active => !Closed && _player.IsPlayer;
    }

    public static class EntityFields
    {
        /// <summary>
        /// The new InfinityScript caches Entity objects per entref, so script fields outlive a deleted
        /// entity and would leak into the next entity that reuses the same entref. Call this right
        /// after spawning an entity to drop such stale fields.
        /// </summary>
        public static void ClearFields(this Entity entity, params string[] names)
        {
            foreach (string name in names)
                entity.ClearField(name);
        }

        /// <summary>Script field or a default when it was never set (GetField throws in the new IS).</summary>
        public static T GetFieldOr<T>(this Entity entity, string name, T defaultValue)
        {
            return entity.HasField(name) ? entity.GetField<T>(name) : defaultValue;
        }
    }
}
