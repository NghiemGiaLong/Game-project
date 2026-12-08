using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrestesGame.Core
{
    public class StoryStateManager : MonoBehaviour
    {
        public static StoryStateManager Instance { get; private set; }

        [Header("Persistence")]
        [Tooltip("Keep this manager alive across Scene loads via DontDestroyOnLoad.")]
        [SerializeField] private bool _persistAcrossScenes = true;

        [Header("Hidden Stats (Master Bible)")]
        [Tooltip("Maps to STAT_COMPASSION in Master_Bible.")]
        [SerializeField] private int _goodness;

        [Tooltip("Maps to STAT_APATHY in Master_Bible.")]
        [SerializeField] private int _apathy;

        [Header("Debug")]
        [SerializeField] private bool _logStateChanges = true;

        private readonly HashSet<string> _flags = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _readChoiceIds = new HashSet<string>(StringComparer.Ordinal);

        public int Goodness => _goodness;
        public int Apathy => _apathy;
        public int FlagCount => _flags.Count;
        public int ReadChoiceCount => _readChoiceIds.Count;

        public event Action<string> OnFlagAdded;
        public event Action<string> OnChoiceMarkedRead;
        public event Action<int, int> OnStatsChanged;

        private void Awake()
        {
            if (_persistAcrossScenes)
            {
                if (Instance != null && Instance != this)
                {
                    Destroy(gameObject);
                    return;
                }

                Instance = this;

                // DontDestroyOnLoad only works on root GameObjects
                if (transform.parent != null)
                {
                    transform.SetParent(null);
                }

                DontDestroyOnLoad(gameObject);
            }
            else if (Instance == null)
            {
                Instance = this;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool AddFlag(string flagId)
        {
            if (string.IsNullOrWhiteSpace(flagId))
            {
                return false;
            }

            string normalizedFlag = flagId.Trim();
            bool isNewlyAdded = _flags.Add(normalizedFlag);

            if (isNewlyAdded)
            {
                OnFlagAdded?.Invoke(normalizedFlag);

                if (_logStateChanges)
                {
                    Debug.Log($"[StoryState] Flag added: '{normalizedFlag}' (Total flags: {_flags.Count})");
                }
            }
            else if (_logStateChanges)
            {
                Debug.Log($"[StoryState] Flag already exists: '{normalizedFlag}'");
            }

            return isNewlyAdded;
        }

        public bool HasFlag(string flagId)
        {
            if (string.IsNullOrWhiteSpace(flagId))
            {
                return false;
            }

            return _flags.Contains(flagId.Trim());
        }

        public bool MarkChoiceRead(string choiceId)
        {
            if (string.IsNullOrWhiteSpace(choiceId))
            {
                return false;
            }

            string normalizedId = choiceId.Trim();
            bool isNewlyRead = _readChoiceIds.Add(normalizedId);

            if (isNewlyRead)
            {
                OnChoiceMarkedRead?.Invoke(normalizedId);

                if (_logStateChanges)
                {
                    Debug.Log($"[StoryState] Choice marked read: '{normalizedId}'");
                }
            }

            return isNewlyRead;
        }

        public bool IsChoiceRead(string choiceId)
        {
            if (string.IsNullOrWhiteSpace(choiceId))
            {
                return false;
            }

            return _readChoiceIds.Contains(choiceId.Trim());
        }

        public void AddGoodness(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            _goodness += delta;
            OnStatsChanged?.Invoke(_goodness, _apathy);

            if (_logStateChanges)
            {
                Debug.Log($"[StoryState] Goodness (STAT_COMPASSION): {_goodness} ({FormatDelta(delta)})");
            }
        }

        public void AddApathy(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            _apathy += delta;
            OnStatsChanged?.Invoke(_goodness, _apathy);

            if (_logStateChanges)
            {
                Debug.Log($"[StoryState] Apathy (STAT_APATHY): {_apathy} ({FormatDelta(delta)})");
            }
        }

        public void ApplyChoiceEffects(string flagToSet, int goodnessDelta, int apathyDelta)
        {
            if (!string.IsNullOrWhiteSpace(flagToSet))
            {
                AddFlag(flagToSet);
            }

            if (goodnessDelta != 0)
            {
                AddGoodness(goodnessDelta);
            }

            if (apathyDelta != 0)
            {
                AddApathy(apathyDelta);
            }
        }

        public void LogStateSummary(string context = "State Check")
        {
            string flagsText = _flags.Count > 0 ? string.Join(", ", _flags) : "(none)";
            Debug.Log($"[StoryState - {context}] Goodness: {_goodness} | Apathy: {_apathy} | Flags ({_flags.Count}): {flagsText}");
        }

        private static string FormatDelta(int delta)
        {
            return delta > 0 ? $"+{delta}" : delta.ToString();
        }
    }
}