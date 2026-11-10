using System;
using UnityEngine;

namespace TuanziArena
{
    public enum GameSound { Button, Charge, UnitCollision, WallCollision, Relay, Victory, Defeat, Death }

    [Serializable]
    public sealed class GameSoundSlot
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = .7f;
    }

    [CreateAssetMenu(menuName = "Tuanzi/Game Audio Settings")]
    public sealed class GameAudioSettings : ScriptableObject
    {
        [Header("总音量")]
        [Range(0f, 1f)] public float masterVolume = .8f;
        public bool mute;
        [Header("操作音效")]
        public GameSoundSlot button = new GameSoundSlot();
        public GameSoundSlot charge = new GameSoundSlot();
        public GameSoundSlot unitCollision = new GameSoundSlot();
        public GameSoundSlot wallCollision = new GameSoundSlot();
        public GameSoundSlot relay = new GameSoundSlot();
        public GameSoundSlot victory = new GameSoundSlot();
        public GameSoundSlot defeat = new GameSoundSlot();
        [Header("角色死亡语音")]
        public GameSoundSlot death = new GameSoundSlot();
        [Header("碰撞音控制")]
        [Min(0f)] public float minimumCollisionSpeed = .4f;
        [Min(.1f)] public float fullCollisionSpeed = 8f;
        [Tooltip("同类碰撞音的最短播放间隔，使用真实时间；不影响伤害计算。")]
        [Min(0f)] public float collisionCooldown = .065f;
        [Header("蓄力")]
        [Range(.5f, 2f)] public float chargeMinPitch = 1f;
        [Range(.5f, 2f)] public float chargeMaxPitch = 1.12f;

        public GameSoundSlot Get(GameSound sound)
        {
            switch (sound)
            {
                case GameSound.Button: return button;
                case GameSound.Charge: return charge;
                case GameSound.UnitCollision: return unitCollision;
                case GameSound.WallCollision: return wallCollision;
                case GameSound.Relay: return relay;
                case GameSound.Victory: return victory;
                case GameSound.Defeat: return defeat;
                case GameSound.Death: return death;
                default: return null;
            }
        }
    }
}
