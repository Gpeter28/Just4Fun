using System.Collections.Generic;
using Just4Fun.Utils;
using UnityEngine;
using System;


namespace Just4Fun.Events
{
    public sealed class EventKey<TPayload>
    {
    }

    public sealed class GameEventSystem : MonoBehaviour
    {
        private readonly Dictionary<Type, Delegate> eventHandlers = new();

        public static GameEventSystem Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                DebugLogger.UnityWarning($"Duplicate {nameof(GameEventSystem)} found. Destroying {name}.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            eventHandlers.Clear();
            Instance = null;
        }

        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IGameEvent
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            Type eventType = typeof(TEvent);
            if (eventHandlers.TryGetValue(eventType, out Delegate existingHandlers))
            {
                eventHandlers[eventType] = Delegate.Combine(existingHandlers, handler);
                return;
            }

            eventHandlers.Add(eventType, handler);
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : IGameEvent
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            Type eventType = typeof(TEvent);
            if (!eventHandlers.TryGetValue(eventType, out Delegate existingHandlers))
            {
                return;
            }

            Delegate remainingHandlers = Delegate.Remove(existingHandlers, handler);
            if (remainingHandlers == null)
            {
                eventHandlers.Remove(eventType);
                return;
            }

            eventHandlers[eventType] = remainingHandlers;
        }

        public void Publish<TEvent>(TEvent eventData) where TEvent : IGameEvent
        {
            Type eventType = typeof(TEvent);
            if (!eventHandlers.TryGetValue(eventType, out Delegate handlers))
            {
                return;
            }

            Delegate[] invocationList = handlers.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                try
                {
                    ((Action<TEvent>)invocationList[i]).Invoke(eventData);
                }
                catch (Exception exception)
                {
                    DebugLogger.UnityException(exception, this);
                }
            }
        }
    }

    public sealed class TestGameEventSystem : MonoBehaviour
    {
        private readonly Dictionary<object, Delegate> eventHandlers = new();

        private static readonly EventKey<(
            GameObject attacker,
            GameObject target,
            float damage,
            Vector3 hitPoint)> DamageReceived = new();

        public void Subscribe<TPayload>(EventKey<TPayload> eventKey, Action<TPayload> handler)
        {
            if (eventKey == null)
                throw new ArgumentNullException(nameof(eventKey));

            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            if (eventHandlers.TryGetValue(eventKey, out Delegate existingHandlers))
            {
                eventHandlers[eventKey] = Delegate.Combine(existingHandlers, handler);
                return;
            }

            eventHandlers.Add(eventKey, handler);
        }

        public void Unsubscribe<TPayload>(EventKey<TPayload> eventKey, Action<TPayload> handler)
        {
            if (eventKey == null)
                throw new ArgumentNullException(nameof(eventKey));

            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            if (!eventHandlers.TryGetValue(eventKey, out Delegate existingHandlers))
                return;

            Delegate remainingHandlers = Delegate.Remove(existingHandlers, handler);
            if (remainingHandlers == null)
            {
                eventHandlers.Remove(eventKey);
                return;
            }

            eventHandlers[eventKey] = remainingHandlers;
        }

        public void Publish<TPayload>(EventKey<TPayload> eventKey, TPayload eventData)
        {
            if (eventKey == null)
                throw new ArgumentNullException(nameof(eventKey));

            if (!eventHandlers.TryGetValue(eventKey, out Delegate handlers))
                return;

            Delegate[] invocationList = handlers.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                try
                {
                    ((Action<TPayload>)invocationList[i]).Invoke(eventData);
                }
                catch (Exception exception)
                {
                    DebugLogger.UnityException(exception, this);
                }
            }
        }

        [ContextMenu(nameof(TestFunc))]
        public void TestFunc()
        {
            Action<(GameObject attacker, GameObject target, float damage, Vector3 hitPoint)> handler =
                OnDamageReceived;

            Action<(GameObject attacker, GameObject target, float damage)> handler2 =
                OnDamageReceived2;

            Subscribe(DamageReceived, handler);

            Publish(
                DamageReceived,
                (
                    attacker: gameObject,
                    target: gameObject,
                    damage: 25f,
                    hitPoint: transform.position));

            Unsubscribe(DamageReceived, handler);
        }

        private void OnDamageReceived(
            (GameObject attacker, GameObject target, float damage, Vector3 hitPoint) eventData)
        {
            DebugLogger.UnityLog(
                $"{eventData.attacker.name} dealt {eventData.damage} damage to " +
                $"{eventData.target.name} at {eventData.hitPoint}.",
                this);
        }

        private void OnDamageReceived2(
            (GameObject attacker, GameObject target, float damage) eventData)
        {
            DebugLogger.UnityLog(
                $"{eventData.attacker.name} dealt {eventData.damage} damage to " +
                $"{eventData.target.name}",
                this);
        }

        private void OnDestroy()
        {
            eventHandlers.Clear();
        }
    }
}
