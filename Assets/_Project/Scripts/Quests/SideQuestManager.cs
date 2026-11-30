using System;
using System.Collections.Generic;
using PulauKabut.Core;
using PulauKabut.UI;
using UnityEngine;

namespace PulauKabut.Quests
{
    /// <summary>
    /// Mengelola daftar Side Quest aktif & selesai, sinkron dengan SaveSystem,
    /// dan menampilkan kartu progres Side Quest ringkas di sisi kanan layar.
    /// </summary>
    public class SideQuestManager : MonoBehaviour
    {
        public static SideQuestManager Instance { get; private set; }

        public struct ActiveQuestEntry
        {
            public string Id;
            public string Title;
            public string ObjectiveText;
        }

        private readonly List<ActiveQuestEntry> _activeQuests = new List<ActiveQuestEntry>(4);
        private readonly HashSet<string> _completedQuestIds = new HashSet<string>();

        public event Action<string> OnSideQuestCompleted;

        private GUIStyle _headerStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _objStyle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool IsCompleted(string questId)
        {
            return !string.IsNullOrEmpty(questId) && _completedQuestIds.Contains(questId);
        }

        public bool IsActive(string questId)
        {
            for (int i = 0; i < _activeQuests.Count; i++)
            {
                if (_activeQuests[i].Id == questId) return true;
            }
            return false;
        }

        public void SetActiveQuest(string questId, string title, string objectiveText)
        {
            if (string.IsNullOrEmpty(questId) || _completedQuestIds.Contains(questId)) return;

            for (int i = 0; i < _activeQuests.Count; i++)
            {
                if (_activeQuests[i].Id == questId)
                {
                    _activeQuests[i] = new ActiveQuestEntry { Id = questId, Title = title, ObjectiveText = objectiveText };
                    return;
                }
            }

            _activeQuests.Add(new ActiveQuestEntry { Id = questId, Title = title, ObjectiveText = objectiveText });
        }

        public void CompleteQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            _completedQuestIds.Add(questId);

            for (int i = _activeQuests.Count - 1; i >= 0; i--)
            {
                if (_activeQuests[i].Id == questId)
                {
                    _activeQuests.RemoveAt(i);
                }
            }

            OnSideQuestCompleted?.Invoke(questId);
            SaveLoadBridge.Instance?.SaveNow();
        }

        public void CopyCompletedIds(List<string> target)
        {
            if (target == null) return;
            target.Clear();
            foreach (string id in _completedQuestIds)
            {
                target.Add(id);
            }
        }

        public void RestoreCompletedIds(List<string> savedIds)
        {
            _completedQuestIds.Clear();
            if (savedIds == null) return;
            for (int i = 0; i < savedIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(savedIds[i]))
                {
                    _completedQuestIds.Add(savedIds[i]);
                }
            }
        }

        private void EnsureStyles()
        {
            if (_headerStyle != null) return;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.HeadingFont,
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _headerStyle.normal.textColor = StylizedUITheme.MintAccent;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.HeadingFont,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft
            };
            _titleStyle.normal.textColor = StylizedUITheme.GoldAccent;

            _objStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.BodyFont,
                fontSize = 12,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            _objStyle.normal.textColor = StylizedUITheme.CreamText;
        }

        private void OnGUI()
        {
            if (Time.timeScale <= 0f || _activeQuests.Count == 0) return;
            EnsureStyles();

            float cardW = 264f;
            float x = Screen.width - cardW - 18f;
            float y = 216f;

            for (int i = 0; i < _activeQuests.Count; i++)
            {
                ActiveQuestEntry entry = _activeQuests[i];
                float cardH = 74f;
                Rect rect = new Rect(x, y, cardW, cardH);
                GUI.DrawTexture(rect, StylizedUITheme.MintPanelTex);

                GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, cardW - 24f, 16f), "MISI SAMPINGAN", _headerStyle);
                GUI.Label(new Rect(rect.x + 12f, rect.y + 21f, cardW - 24f, 18f), entry.Title, _titleStyle);
                GUI.Label(new Rect(rect.x + 12f, rect.y + 39f, cardW - 24f, 32f), entry.ObjectiveText, _objStyle);

                y += cardH + 8f;
            }
        }
    }
}
