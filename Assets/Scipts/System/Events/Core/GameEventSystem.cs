using System.Collections.Generic;
using UnityEngine;
using System;


namespace Just4Fun.Events
{
    public sealed class GameEventSystem : MonoBehaviour
    {
        private readonly Dictionary<Type, Delegate> eventHandlers = new();

        public static GameEventSystem Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"Duplicate {nameof(GameEventSystem)} found. Destroying {name}.", this);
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
                    Debug.LogException(exception, this);
                }
            }
        }
    }
}