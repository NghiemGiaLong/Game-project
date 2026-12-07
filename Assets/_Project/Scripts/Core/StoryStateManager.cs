using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrestesGame.Core
{
    public class StoryStateManager : MonoBehaviour
    {
        [Header("Hidden Stats (Master Bible)")]
        [Tooltip("Maps to STAT_COMPASSION in Master_Bible.")]
        [SerializeField] private int _goodness;

        [Tooltip("Maps to STAT_APATHY in Master_Bible.")]
        [SerializeField] private int _apathy;

        [Header("Debug")]
        [SerializeField] private bool _logStateChanges = true;

        private readonly HashSet<string> _flags = new HashSet<string>(StringComparer.Ordinal);

        public int Goodness => _goodness;
        public int Apathy => _apathy;
        public int FlagCount => _flags.Count;

        public event Action<string> OnFlagAdded;
        public event Action<int, int> OnStatsChanged;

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

        private static string FormatDelta(int delta)
        {
            return delta > 0 ? $"+{delta}" : delta.ToString();
        }
    }
}