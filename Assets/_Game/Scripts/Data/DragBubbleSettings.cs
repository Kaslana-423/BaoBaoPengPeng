using UnityEngine;

namespace TuanziArena
{
    [CreateAssetMenu(menuName = "Tuanzi/Drag Bubble Settings")]
    public sealed class DragBubbleSettings : ScriptableObject
    {
        public bool enableEffect = true;
        [Header("大透明圆（相对最大拖拽距离）")]
        [Min(0.5f)] public float rangeRadiusScale = 1.05f;
        public Color rangeFill = new Color(0.40f, 0.78f, 1f, 0.085f);
        public Color rangeRim = new Color(0.72f, 0.94f, 1f, 0.25f);
        [Header("拉伸泡泡（只影响表现，不改变发射力度）")]
        [Min(1f)] public float bubbleRadiusScale = 1.35f;
        [Tooltip("末端收窄程度，越小越圆润。")]
        [Range(0f, 0.7f)] public float tipNarrowing = 0.12f;
        [Min(0.001f)] public float rimWidth = 0.018f;
        public Color bubbleFill = new Color(0.38f, 0.92f, 1f, 0.16f);
        public Color bubbleRim = new Color(0.78f, 0.98f, 1f, 0.83f);
    }
}
