using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanziArena
{
    [Serializable]
    public sealed class SceneMusicEntry
    {
        [Tooltip("场景的完整项目路径；同时用于开始按钮随机选图。")]
        public string scenePath;
        [Tooltip("拖入这个场景的背景音乐，留空表示安静。")]
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [CreateAssetMenu(menuName = "Tuanzi/Game Music Settings")]
    public sealed class GameMusicSettings : ScriptableObject
    {
        [Header("背景音乐（独立于操作音效）")]
        [Range(0f, 1f)] public float masterVolume = .5f;
        public bool mute;
        [Tooltip("切换音乐时的交叉淡入淡出时间；不受时停和结算暂停影响。")]
        [Min(0f)] public float crossfadeSeconds = 1f;
        [Header("开始界面 BGM")]
        public SceneMusicEntry startMenu = new SceneMusicEntry { scenePath = "Assets/Scenes/SC_Start.unity" };
        [Header("随机战斗场景及各自 BGM")]
        public SceneMusicEntry[] battles = new SceneMusicEntry[0];

        public SceneMusicEntry FindScene(string scenePath)
        {
            if (startMenu != null && startMenu.scenePath == scenePath) return startMenu;
            if (battles != null)
                foreach (var entry in battles)
                    if (entry != null && entry.scenePath == scenePath) return entry;
            return null;
        }

        // The menu may choose any map; rematches exclude the scene being left.
        public bool TryPickBattle(out string scenePath, string excludedScenePath = null)
        {
            var available = new List<string>();
            if (battles != null)
                foreach (var entry in battles)
                    if (entry != null && !string.IsNullOrEmpty(entry.scenePath)
                        && !string.Equals(entry.scenePath, excludedScenePath, StringComparison.OrdinalIgnoreCase)
                        && Application.CanStreamedLevelBeLoaded(entry.scenePath)
                        && !available.Contains(entry.scenePath))
                        available.Add(entry.scenePath);
            scenePath = available.Count == 0 ? null : available[UnityEngine.Random.Range(0, available.Count)];
            return scenePath != null;
        }
    }
}
